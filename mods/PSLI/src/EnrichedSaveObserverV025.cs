using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace PSLivestockIdentifier
{
    // v0.2.5: one read-only copy of the selected loaded save, followed by
    // copies of stable completed slot saves. Does not depend on debug logging.
    // This is deliberately a separate class so that a v0.2.4 source overlay
    // cannot silently replace unrelated changes to its old observer.
    internal sealed class EnrichedSaveObserverV025
    {
        private readonly ModLog _log;
        private readonly RatIdentityService _identities;
        private readonly FishIdentityService _fish;
        private EnrichedSavePollDriver _driver;
        private bool _active;
        private bool _busy;
        private string _context;
        private string _pendingLoadedPath;
        private int _pendingLoadedDay = -1;
        private string _lastPolledPath;
        private long _lastPolledLength = -1;
        private long _lastPolledWriteTicks = -1;
        private int _lastPolledDay = -1;
        private float _nextPollAt;
        private readonly HashSet<string> _warnings = new HashSet<string>();

        internal EnrichedSaveObserverV025(ModLog log, RatIdentityService identities, FishIdentityService fish = null)
        {
            _log = log;
            _identities = identities;
            _fish = fish;
        }

        internal void Enable()
        {
            if (_active) return;
            _active = true;
            var host = new GameObject("PSLI.EnrichedSavePoll");
            _driver = host.AddComponent<EnrichedSavePollDriver>();
            _driver.Owner = this;
            UnityEngine.Object.DontDestroyOnLoad(host);
            _nextPollAt = 0f;
            // A mod toggle is not a game-load event. Wait for the official
            // OnGameLoadedLate callback before copying a loaded file.
        }

        internal void Disable()
        {
            _active = false;
            if (_driver != null)
            {
                _driver.Owner = null;
                UnityEngine.Object.Destroy(_driver.gameObject);
                _driver = null;
            }
            _context = null;
            _pendingLoadedPath = null;
            _pendingLoadedDay = -1;
            ForgetPoll();
            _warnings.Clear();
        }

        // Called AFTER RatIdentityService.Reload() from ModEntry.OnGameLoaded.
        internal void OnGameLoaded()
        {
            _pendingLoadedPath = null;
            _pendingLoadedDay = -1;
            ForgetPoll();
            if (!_active || !Ready()) return;
            var store = PlayerStore.Instance;
            _context = Key(store);
            _warnings.Clear();
            // The latest slot may differ from the selected history file even
            // when BOTH represent the same day. Don't interpret its existing
            // contents as a fresh save. Only a later physical slot write can
            // trigger the post-load snapshot path.
            BaselineCurrentSlot();
            try
            {
                // Match the game's own PlayerStore.LoadGame selection. This is
                // the history file if the player chose an earlier day, NOT an
                // assumed latest save_#.es3. In 0.46D PlayerStore.LoadGame
                // calls SaveFiles.ResolveLoadFile(NewGameData.Instance).
                if (NewGameData.Instance == null || NewGameData.Instance.saveSlot != store.saveSlotId)
                    throw new InvalidOperationException("The selected save slot is unavailable.");
                string selected = SaveFiles.ResolveLoadFile(NewGameData.Instance);
                if (String.IsNullOrWhiteSpace(selected))
                    throw new InvalidOperationException("No selected save file was resolved.");
                _pendingLoadedPath = SaveFiles.AbsolutePath(selected);
                _pendingLoadedDay = StoreStation.GetDayCounter();
            }
            catch (Exception ex)
            {
                WarnOnce("selected-path", "Could not resolve the exact loaded save; no potentially wrong copy was made: " + ex.Message);
            }
            // Try immediately while the loaded source and identity registry are
            // fresh. If data/IO is momentarily unavailable, Tick will retry.
            TryLoaded();
        }

        internal void Tick()
        {
            if (!_active || _busy || Time.unscaledTime < _nextPollAt) return;
            _nextPollAt = Time.unscaledTime + 0.75f;
            if (!Ready()) return;
            var store = PlayerStore.Instance;
            if (_context != Key(store))
            {
                // A slot/run changed without the usual load event. Don't
                // guess the loaded file; wait for the actual load callback.
                _context = Key(store);
                _pendingLoadedPath = null;
                _pendingLoadedDay = -1;
                BaselineCurrentSlot();
                WarnOnce("missing-load-event", "Save context changed without the load callback; loaded-file copy was skipped.");
            }
            TryLoaded();
            TryCurrentSlot();
        }

        private void TryLoaded()
        {
            if (!_active || _busy || String.IsNullOrEmpty(_pendingLoadedPath) || !Ready()) return;
            if (StoreStation.GetDayCounter() != _pendingLoadedDay)
            {
                // Never attach today's identity snapshot to an old save after
                // the world has advanced since its load callback.
                WarnOnce("load-day-changed", "Loaded-save copy was not ready before the day advanced; wrong-day copy was prevented.");
                _pendingLoadedPath = null;
                return;
            }
            try
            {
                _busy = true;
                if (!TryCapture(_pendingLoadedPath, _pendingLoadedDay, "load")) return;
                _pendingLoadedPath = null;
            }
            catch (Exception ex)
            {
                WarnOnce("load-error:" + ex.Message, "Loaded-save copy not yet available: " + ex.Message);
            }
            finally { _busy = false; }
        }

        private void TryCurrentSlot()
        {
            if (!_active || _busy || !Ready()) return;
            PlayerStore store = PlayerStore.Instance;
            string path = SaveFiles.AbsolutePath(SaveFiles.Slot(store.saveSlotId));
            if (!File.Exists(path)) return;
            int day = StoreStation.GetDayCounter();
            try
            {
                var metadata = new FileInfo(path);
                if (String.Equals(_lastPolledPath, path, StringComparison.OrdinalIgnoreCase) &&
                    metadata.Length == _lastPolledLength && metadata.LastWriteTimeUtc.Ticks == _lastPolledWriteTicks &&
                    day == _lastPolledDay) return;
                _busy = true;
                if (TryCapture(path, day, "completed-save"))
                    RememberPoll(path, metadata, day);
                else
                {
                    // This could be an older slot file while a selected
                    // history save is loaded, or a write still in progress.
                    // Keep polling when the file/day changes.
                    RememberPoll(path, metadata, day);
                }
            }
            catch (Exception ex)
            {
                WarnOnce("slot-error:" + ex.Message, "Enriched save observer could not read the active slot: " + ex.Message);
            }
            finally { _busy = false; }
        }

        // Returns false if the file is not a complete, stable save for the
        // supplied day. Returns true when the same snapshot is already present
        // or when a new copy has been published. Never writes to source paths.
        private bool TryCapture(string path, int expectedDay, string trigger)
        {
            if (!Ready() || !File.Exists(path)) return false;
            PlayerStore store = PlayerStore.Instance;
            CompletedSaveFile source = CompletedSaveFile.Read(path);
            NativeSaveJson native = source.Parse();
            if (native.Slot != store.saveSlotId || native.RunId != store.runID || native.Day != expectedDay)
            {
                WarnOnce("context-mismatch:" + trigger,
                    "Enriched " + trigger + " copy skipped: source save slot/run/day differs from the loaded game.");
                return false;
            }
            RatIdentityData names = _identities.CopyData();
            if (names == null)
            {
                WarnOnce("names-unavailable", "Enriched copy skipped until rat names are available; original save was untouched.");
                return false;
            }
            string modRoot = ModHelper.GetModFolder(RatIdentityService.ModId);
            FishIdentityData fish = null;
            try { fish = _fish?.CopyData(); }
            catch (Exception ex) { WarnOnce("fish-export", "Fish snapshot unavailable: " + ex.Message); }
            if (AlreadyExported(modRoot, source, native, names, fish)) return true;
            string output = EnrichedSaveFile.Write(modRoot, source, native, names, DateTime.UtcNow, fish);
            _log.Log("Enriched " + trigger + " copy written: " + output);
            return true;
        }

        private void BaselineCurrentSlot()
        {
            ForgetPoll();
            if (!Ready()) return;
            try
            {
                string path = SaveFiles.AbsolutePath(SaveFiles.Slot(PlayerStore.Instance.saveSlotId));
                if (File.Exists(path))
                {
                    var metadata = new FileInfo(path);
                    RememberPoll(path, metadata, StoreStation.GetDayCounter());
                }
            }
            catch (Exception ex)
            {
                WarnOnce("baseline-error", "Could not baseline current slot metadata: " + ex.Message);
            }
        }

        private void RememberPoll(string path, FileInfo metadata, int day)
        {
            _lastPolledPath = path;
            _lastPolledLength = metadata.Length;
            _lastPolledWriteTicks = metadata.LastWriteTimeUtc.Ticks;
            _lastPolledDay = day;
        }
        private void ForgetPoll()
        {
            _lastPolledPath = null; _lastPolledLength = -1; _lastPolledWriteTicks = -1; _lastPolledDay = -1;
        }
        private static bool Ready()
        {
            return PlayerStore.HasInstance && PlayerStore.Instance != null &&
                   PlayerStore.Instance.saveSlotId >= 0 && !String.IsNullOrEmpty(PlayerStore.Instance.runID) &&
                   StoreStation.Instance != null;
        }
        private static string Key(PlayerStore store)
        {
            return store.saveSlotId.ToString(CultureInfo.InvariantCulture) + ":" + store.runID;
        }
        private void WarnOnce(string key, string message)
        {
            if (_warnings.Add(key)) _log.Warning(message);
        }

        // Only scan existing enriched JSON files under this run's output folder.
        // The psli block is appended at the end, so bounded tail reads can
        // compare native bytes + complete registry without parsing game saves.
        private static bool AlreadyExported(string modRoot, CompletedSaveFile source, NativeSaveJson native, RatIdentityData names, FishIdentityData fish)
        {
            string identityPath = RatIdentityFileStore.PathFor(modRoot, native.Slot, native.RunId);
            string saves = Path.Combine(Path.GetDirectoryName(identityPath), "Saves");
            if (!System.IO.Directory.Exists(saves)) return false;
            string nativeMarker = "\"nativeSaveSha256\":\"" + source.Fingerprint.Sha256 + "\"";
            string namesMarker = "\"ratIdentities\":" + RatIdentityFileStore.Encode(names);
            string fishMarker = fish == null ? null : "\"fishIdentities\":" + RatIdentityFileStore.Encode(fish);
            foreach (string file in System.IO.Directory.EnumerateFiles(saves, "*.json", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    string tail = ReadTail(file, Math.Max(1048576, Encoding.UTF8.GetByteCount(namesMarker) + Encoding.UTF8.GetByteCount(fishMarker ?? "") + 4096));
                    if (tail.IndexOf(nativeMarker, StringComparison.Ordinal) >= 0 &&
                        tail.IndexOf(namesMarker, StringComparison.Ordinal) >= 0 && (fishMarker == null || tail.IndexOf(fishMarker, StringComparison.Ordinal) >= 0))
                        return true;
                }
                catch (IOException) { /* one unreadable old export is not a reason to block saving */ }
                catch (UnauthorizedAccessException) { /* likewise */ }
            }
            return false;
        }

        private static string ReadTail(string path, int maxBytes)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                long length = stream.Length;
                int size = (int)Math.Min(length, maxBytes);
                if (size == 0) return "";
                stream.Seek(length - size, SeekOrigin.Begin);
                byte[] bytes = new byte[size];
                int n = 0;
                while (n < size)
                {
                    int read = stream.Read(bytes, n, size - n);
                    if (read == 0) break;
                    n += read;
                }
                // A tail can begin mid-character; UTF8 replacement at the
                // start cannot affect the ASCII psli metadata at the end.
                return Encoding.UTF8.GetString(bytes, 0, n);
            }
        }
    }
}

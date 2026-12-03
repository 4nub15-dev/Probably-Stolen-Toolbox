using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace PSLivestockIdentifier
{
    // SaveGame's final notification is only an attempt signal. Require a new,
    // stable, complete slot file and matching registry before publishing a copy.
    internal sealed class EnrichedSaveObserver
    {
        private const string SavedPrefix = "Game Saved in Slot: ";
        private readonly ModLog _log;
        private readonly RatIdentityService _identities;
        private bool _active, _busy;
        private string _context;
        private SaveFileFingerprint _lastSeen;
        private int _skippedSlot = -1, _skippedFrame = -1;

        internal EnrichedSaveObserver(ModLog log, RatIdentityService identities) { _log = log; _identities = identities; }
        internal void Enable()
        {
            if (_active) return;
            _active = true;
            Application.logMessageReceived += OnLog;
            ResetBaseline();
        }
        internal void Disable()
        {
            if (!_active) return;
            _active = false;
            Application.logMessageReceived -= OnLog;
            _context = null; _lastSeen = null; _skippedSlot = _skippedFrame = -1;
        }
        internal void ResetBaseline()
        {
            _lastSeen = null; _context = null; _skippedSlot = _skippedFrame = -1;
            if (!_active || !Ready()) return;
            PlayerStore store = PlayerStore.Instance;
            _context = Key(store);
            try
            {
                string path = SavePath(store.saveSlotId);
                if (File.Exists(path)) _lastSeen = CompletedSaveFile.Read(path).Fingerprint;
            }
            catch (Exception ex) { _log.Warning("Could not establish enriched-save baseline: " + ex.Message); }
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (!_active || _busy || String.IsNullOrEmpty(message)) return;
            if (message.StartsWith("[SaveGame]", StringComparison.Ordinal) && message.IndexOf("save skipped", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (Ready()) { _skippedSlot = PlayerStore.Instance.saveSlotId; _skippedFrame = Time.frameCount; }
                return;
            }
            if (type != LogType.Log || !message.StartsWith(SavedPrefix, StringComparison.Ordinal) ||
                !Int32.TryParse(message.Substring(SavedPrefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out int slot)) return;
            _busy = true;
            try
            {
                if (!Ready() || PlayerStore.Instance.saveSlotId != slot) return;
                if (_skippedSlot == slot && _skippedFrame == Time.frameCount)
                {
                    _log.Warning("Enriched copy skipped because the vanilla slot write was reported as skipped.");
                    return;
                }
                PlayerStore store = PlayerStore.Instance;
                if (_context != Key(store)) { _context = Key(store); _lastSeen = null; }
                CompletedSaveFile file = CompletedSaveFile.Read(SavePath(slot));
                if (file.Fingerprint.Same(_lastSeen)) return;
                NativeSaveJson native = file.Parse();
                if (native.Slot != slot || native.RunId != store.runID)
                    throw new InvalidOperationException("Completed file belongs to a different slot or playthrough.");
                if (StoreStation.Instance == null || native.Day != StoreStation.GetDayCounter())
                    throw new InvalidOperationException("Completed file does not match the current game day.");
                RatIdentityData identities = _identities.CopyData();
                if (identities == null) throw new InvalidOperationException("Rat identity data is unavailable; no incomplete enriched copy was written.");
                string destination = EnrichedSaveFile.Write(ModHelper.GetModFolder(RatIdentityService.ModId), file, native, identities, DateTime.UtcNow);
                _lastSeen = file.Fingerprint;
                _log.Log("Enriched save copy written: " + destination);
            }
            catch (Exception ex) { _log.Warning("Could not create enriched save copy; vanilla save was left alone: " + ex.Message); }
            finally { _busy = false; _skippedSlot = _skippedFrame = -1; }
        }
        private static bool Ready()
        {
            return PlayerStore.HasInstance && PlayerStore.Instance != null && PlayerStore.Instance.saveSlotId >= 0 && !String.IsNullOrEmpty(PlayerStore.Instance.runID);
        }
        private static string Key(PlayerStore store) { return store.saveSlotId.ToString(CultureInfo.InvariantCulture) + ":" + store.runID; }
        private static string SavePath(int slot) { return SaveFiles.AbsolutePath(SaveFiles.Slot(slot)); }
    }
}

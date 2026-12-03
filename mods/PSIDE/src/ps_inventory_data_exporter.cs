using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;

// Probably Stolen Inventory Data Exporter (ps_inventory_data_exporter) v0.1.17
// Manual-only read-only snapshots. No save writes, network, polling, or background sync.
namespace ps_inventory_data_exporter
{
    public sealed class ModEntry : IMod
    {
        internal const string ModId = "ps_inventory_data_exporter";
        internal const string Version = "0.1.17";
        private const int MaxItems = 10000;
        private const int MaxJsonChars = 64000000;
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private ModLog log;
        private ConfigEntry<string> exportRoot;
        private GameObject host;
        private ExportHotkey hotkeyDriver;
        private KeyCode exportKey = KeyCode.L;
        private bool loaded;
        private bool exporting;
        private string lastExportPath;

        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
            exportRoot = ModHelper.GetConfig(ModId).Define("export_root", "", "ps_inventory_data_exporter",
                () => "Export folder (blank = mod folder)",
                tooltip: () => "All exports go into GameSlot#/Saves under this folder. Paste an absolute directory or leave blank.");
            var saved = PlayerPrefs.GetInt("ps_inventory_data_exporter.export_key",
                PlayerPrefs.GetInt("pside.export_key_v015",
                    PlayerPrefs.GetInt("ps_ranching_telemetry.profile_save_key_v014", (int)KeyCode.L)));
            if (ExportShortcut.IsBaseKey((KeyCode)saved))
                exportKey = (KeyCode)saved;
            log.Log("ps_inventory_data_exporter v0.1.17 raw exporter initialized. Press Ctrl + " + exportKey + " after loading a save to export once. Export is blocked while typing.");
        }

        public void OnEnable()
        {
            ModHook.OnGameLoadedLate += OnGameLoaded;
            ModHook.OnNewGameStarted += OnNewGameStarted;
            ModHelper.AddGameOptionKeyBind(ModId, ModHelper.OPTION_SECTION_KEYBIND, "ps_inventory_data_exporter_export",
                () => "PSIDE export snapshot (hold Ctrl + selected key)", () => exportKey,
                key => { if (ExportShortcut.IsBaseKey(key)) { exportKey = key; PlayerPrefs.SetInt("ps_inventory_data_exporter.export_key", (int)key); } });
            if (hotkeyDriver == null)
            {
                host = new GameObject("ps_inventory_data_exporter_Hotkey");
                UnityEngine.Object.DontDestroyOnLoad(host);
                hotkeyDriver = host.AddComponent<ExportHotkey>();
                hotkeyDriver.Owner = this;
            }
            log.Log("Manual ps_inventory_data_exporter enabled. No automatic snapshots or timed polling.");
        }
        public void OnDisable()
        {
            ModHook.OnGameLoadedLate -= OnGameLoaded;
            ModHook.OnNewGameStarted -= OnNewGameStarted;
            ModHelper.RemoveGameOptions(ModId);
            loaded = false;
            if (host != null) UnityEngine.Object.Destroy(host);
            host = null;
            hotkeyDriver = null;
        }
        private void OnGameLoaded() { loaded = true; log.Log("Save loaded; ps_inventory_data_exporter shortcut: Ctrl + " + exportKey); }
        private void OnNewGameStarted(string scenarioId) { loaded = true; }
        internal KeyCode Hotkey { get { return exportKey; } }
        internal bool CanExport { get { return loaded && !exporting; } }

        internal void Export()
        {
            if (!CanExport) return;
            exporting = true;
            bool published = false;
            try
            {
                PlayerStore store = PlayerStore.Instance;
                if (store == null) { log.Warning("ps_inventory_data_exporter: No active PlayerStore; load a save first."); return; }

                // Reflect only on known game types; no runtime code loading or engine reflection.
                int? slot = ReadIntMember(typeof(PlayerStore), store, "saveSlotId");
                int? day = ReadDay(store);
                if (!slot.HasValue || slot.Value < 0)
                { log.Error("ps_inventory_data_exporter: Active save slot is unavailable; no file written."); return; }
                if (!day.HasValue || day.Value < 0)
                { log.Error("ps_inventory_data_exporter: Game day could not be read from the active game. No file written. Send the F8 log for API compatibility fixes."); return; }

                List<GameItem> items = store.FindAllItem(true);
                if (items == null) { log.Error("ps_inventory_data_exporter: Inventory enumeration returned null."); return; }
                if (items.Count > MaxItems) { log.Error("ps_inventory_data_exporter: Inventory exceeds 10,000 items, refusing an incomplete export."); return; }

                var snapshot = new RawInventoryCapture().Capture(store, items, EmporiumEntry.Instance, slot.Value, day.Value);
                // Optional, read-only lookup against the tooltip mod's external, per-slot/run registry.
                // No naming write, item mutation, forced native save or fallback to another playthrough.
                PsliNames.Attach(snapshot, TooltipFolder());
                PsliFishNames.Attach(snapshot, TooltipFolder());
                // Optional convenience metadata must not prevent the raw export.
                try
                {
                    AquacultureInputs.Attach(snapshot);
                    snapshot["aquacultureInputsStatus"] = "available";
                }
                catch (Exception ex)
                {
                    snapshot["aquacultureInputsStatus"] = "unavailable";
                    snapshot["aquacultureInputsError"] = ex.Message;
                    log.Warning("Aquaculture convenience fields unavailable: " + ex.Message);
                }
                var aquacultureContext = snapshot["aquacultureContext"] as Dictionary<string, object>;
                if (aquacultureContext != null && !(bool)aquacultureContext["extractionComplete"])
                    log.Warning("Aquaculture context has unavailable fields; inspect aquacultureContext.errors.");
                string json = JsonCodec.Encode(snapshot);
                if (json.Length > MaxJsonChars) throw new InvalidOperationException("Raw export exceeds 64 million characters; no truncated file written.");
                var counts = (Dictionary<string, object>)snapshot["counts"];
                var quality = (Dictionary<string, object>)snapshot["dataQuality"];
                DateTime local = DateTimeOffset.Parse((string)snapshot["exportedLocal"], CultureInfo.InvariantCulture).LocalDateTime;

                string root = exportRoot.Value == null ? "" : exportRoot.Value.Trim().Trim('"');
                if (string.IsNullOrWhiteSpace(root)) root = ModHelper.GetModFolder(ModId);
                if (string.IsNullOrWhiteSpace(root)) { log.Error("ps_inventory_data_exporter export root could not be resolved."); return; }
                // Root must be absolute and writeable, no silent fallback to AppData.
                if (!Path.IsPathRooted(root)) { log.Error("ps_inventory_data_exporter export root must be an absolute path."); return; }
                string slotFolder = Path.Combine(Path.GetFullPath(root), "GameSlot" + slot.Value, "Saves");
                global::System.IO.Directory.CreateDirectory(slotFolder);
                string prefix = local.ToString("MM_dd_HH-mm-ss", CultureInfo.InvariantCulture) + "-GameDay" + day.Value;
                string saved = SnapshotFiles.Write(slotFolder, prefix, json);
                published = true;
                lastExportPath = saved;
                ShowExportNotice(saved, !(bool)quality["captureComplete"]);
                if (!(bool)quality["captureComplete"]) log.Warning("Snapshot written with field-read errors. Inspect dataQuality.errors before using it.");
                var naming = (Dictionary<string, object>)snapshot["psli"];
                log.Log("PSLI naming: " + naming["status"] + "; " + naming["matchedCurrentRats"] + " current rats matched" +
                    (naming["reason"] == null ? "." : "; " + naming["reason"] + ". Raw inventory export retained."));
                log.Log("PSLI fish naming: " + naming["fishRegistryStatus"] + "; " + naming["matchedCurrentFish"] + " current fish matched" +
                    (naming["fishRegistryReason"] == null ? "." : "; " + naming["fishRegistryReason"] + ". Raw inventory export retained."));
                log.Log("ps_inventory_data_exporter SUCCESS: " + counts["rats"] + " rats, " + counts["cages"] + " cages, " + snapshot["itemCount"] + " total items. File: " + saved);
            }
            catch (Exception e) { log.Error("ps_inventory_data_exporter FAILED: " + e.Message); }
            finally
            {
                exporting = false;
                if (!published) ShowExportNotice(null, false);
            }
        }

        // The UI is best-effort: a notification failure must never turn a
        // completed export into a reported write failure.
        private void ShowExportNotice(string savedPath, bool captureWarnings)
        {
            try { if (hotkeyDriver != null) hotkeyDriver.ShowNotice(savedPath, captureWarnings); }
            catch (Exception e) { log.Warning("PSIDE notification unavailable: " + e.Message); }
        }

        // Resolve the installed PSLI folder by mod ID. If it is unavailable to the
        // game helper, use only the known sibling folder under the same Mods root.
        // Never search other runs, backups, arbitrary paths or PSIDE export roots.
        private static string TooltipFolder()
        {
            string byId = null;
            try { byId = ModHelper.GetModFolder(PsliNames.ModId); }
            catch { /* Naming is optional, raw capture must still succeed. */ }
            if (!String.IsNullOrWhiteSpace(byId) && global::System.IO.Directory.Exists(byId)) return byId;
            try
            {
                string own = ModHelper.GetModFolder(ModId);
                if (String.IsNullOrWhiteSpace(own) || !Path.IsPathRooted(own)) return byId;
                string mods = Path.GetDirectoryName(Path.GetFullPath(own).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (!String.IsNullOrEmpty(mods) && String.Equals(Path.GetFileName(mods), "Mods", StringComparison.OrdinalIgnoreCase))
                {
                    string sibling = Path.Combine(mods, "PS_Livestock_Identifier");
                    if (global::System.IO.Directory.Exists(sibling)) return sibling;
                }
            }
            catch { /* Never obstruct the raw snapshot for optional names. */ }
            return byId;
        }

        // NOTE: StoreStation is a serialized game type in the save. If this game build
        // exposes dayCounter somewhere else, we log a clear failure instead of writing
        // an incorrectly named file. Do not substitute the real-world day.
        private static int? ReadDay(PlayerStore store)
        {
            int? onStore = ReadIntMember(typeof(PlayerStore), store, "dayCounter");
            if (onStore.HasValue) return onStore;
            var type = typeof(StoreStation);
            object instance = ReadMember(type, null, "Instance")
                ?? ReadMember(type, null, "instance")
                ?? ReadMember(type, null, "Current")
                ?? ReadMember(typeof(PlayerStore), store, "storeStation")
                ?? ReadMember(typeof(PlayerStore), store, "station");
            if (instance == null && typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                try { instance = UnityEngine.Object.FindObjectOfType(type); }
                catch { /* Some game data types are not scene components. */ }
            }
            return ReadIntMember(type, instance, "dayCounter");
        }

        private static object ReadMember(Type knownGameType, object instance, string name)
        {
            try
            {
                var field = knownGameType.GetField(name, Members);
                if (field != null && (instance != null || field.IsStatic)) return field.GetValue(instance);
                var property = knownGameType.GetProperty(name, Members);
                if (property != null && (instance != null || property.GetGetMethod(true).IsStatic))
                    return property.GetValue(instance, null);
            }
            catch { }
            return null;
        }
        private static int? ReadIntMember(Type knownGameType, object instance, string name)
        {
            object value = ReadMember(knownGameType, instance, name);
            int n;
            return TryInt(value, out n) ? (int?)n : null;
        }
        private static bool TryInt(object v, out int n)
        {
            n = 0;
            if (v == null) return false;
            try { n = Convert.ToInt32(v, CultureInfo.InvariantCulture); return true; }
            catch { return false; }
        }
    }

    public sealed class ExportHotkey : MonoBehaviour
    {
        public ModEntry Owner;
        private readonly ExportNotice notice = new ExportNotice();
        private GUIStyle noticeStyle;

        internal void ShowNotice(string savedPath, bool captureWarnings)
        {
            notice.Show(savedPath, captureWarnings, Time.realtimeSinceStartup);
        }

        private void OnGUI()
        {
            // Only draw during repaint: no buttons, windows, input consumption,
            // focus changes or event handlers. The clock is independent of timeScale.
            if (!notice.IsVisible(Time.realtimeSinceStartup) || Event.current.type != EventType.Repaint) return;
            Color oldColor = GUI.color;
            Color oldContentColor = GUI.contentColor;
            int oldDepth = GUI.depth;
            Matrix4x4 oldMatrix = GUI.matrix;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.depth = -1000;
                float scale = Mathf.Clamp(Screen.height / 1080f, 0.8f, 2f);
                float margin = 12f * scale;
                float pad = 12f * scale;
                float available = Screen.width - 2f * margin;
                if (available <= 2f * pad + 1f) return;
                if (noticeStyle == null)
                {
                    noticeStyle = new GUIStyle(GUI.skin.label);
                    noticeStyle.wordWrap = true;
                    noticeStyle.richText = false;
                    noticeStyle.alignment = TextAnchor.UpperLeft;
                    noticeStyle.normal.textColor = Color.white;
                }
                noticeStyle.fontSize = Mathf.RoundToInt(15f * scale);
                var content = new GUIContent(notice.Text);
                float width = Mathf.Min(available, Mathf.Max(300f * scale,
                    noticeStyle.CalcSize(content).x + 2f * pad));
                float textWidth = width - 2f * pad;
                float height = noticeStyle.CalcHeight(content, textWidth) + 2f * pad;
                GUI.color = new Color(0.19f, 0.20f, 0.22f, 0.96f);
                GUI.DrawTexture(new Rect(margin, margin, width, height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.contentColor = Color.white;
                GUI.Label(new Rect(margin + pad, margin + pad, textWidth, height - 2f * pad), content, noticeStyle);
            }
            catch (Exception e)
            {
                notice.Clear();
                Debug.LogWarning("PSIDE notification unavailable: " + e.Message);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.depth = oldDepth;
                GUI.color = oldColor;
                GUI.contentColor = oldContentColor;
            }
        }

        private void Update()
        {
            if (Owner == null || !Owner.CanExport) return;
            ExportShortcut.Poll(Owner.Hotkey, Application.isFocused, KeyBindHelper.SuppressHotkeys,
                UnityEngine.Input.GetKey, UnityEngine.Input.GetKeyDown,
                StoreUIManager.IsAnyTyping, Owner.Export);
        }
    }

    // Deterministic JSON writer supports plain dictionaries and lists, unlike Unity
    // JsonUtility's serialization of some nested List<T> fields on the game's build.
    // No third-party dependency or runtime code generation.
    internal static class JsonCodec
    {
        public static string Encode(object value)
        {
            var s = new StringBuilder(32768);
            Append(s, value, 0);
            return s.ToString();
        }
        private static void Append(StringBuilder s, object value, int depth)
        {
            if (depth > 32) throw new InvalidOperationException("JSON depth limit exceeded");
            if (value == null) { s.Append("null"); return; }
            if (value is string) { Quote(s, (string)value); return; }
            if (value.GetType().IsEnum) { Quote(s, value.ToString()); return; }
            if (value is char) { Quote(s, value.ToString()); return; }
            if (value is bool) { s.Append((bool)value ? "true" : "false"); return; }
            var dict = value as IDictionary;
            if (dict != null)
            {
                s.Append('{'); bool first = true;
                foreach (DictionaryEntry e in dict)
                {
                    if (!first) s.Append(','); first = false;
                    Quote(s, Convert.ToString(e.Key, CultureInfo.InvariantCulture)); s.Append(':');
                    Append(s, e.Value, depth + 1);
                }
                s.Append('}'); return;
            }
            var collection = value as IEnumerable;
            if (collection != null)
            {
                s.Append('['); bool first = true;
                foreach (object entry in collection)
                { if (!first) s.Append(','); first = false; Append(s, entry, depth + 1); }
                s.Append(']'); return;
            }
            TypeCode code = Type.GetTypeCode(value.GetType());
            if (code >= TypeCode.SByte && code <= TypeCode.Decimal)
            {
                string format = value is float || value is double ? "R" : null;
                string number = ((IFormattable)value).ToString(format, CultureInfo.InvariantCulture);
                if (number == "NaN" || number == "Infinity" || number == "-Infinity")
                {
                    s.Append("{\"$number\":"); Quote(s, number);
                    s.Append(",\"$type\":"); Quote(s, value.GetType().FullName); s.Append('}');
                }
                else s.Append(number);
                return;
            }
            throw new InvalidOperationException("Unsupported JSON value type: " + value.GetType().FullName);
        }
        private static void Quote(StringBuilder s, string str)
        {
            s.Append('"');
            if (str != null) foreach (char c in str)
            {
                switch (c)
                {
                    case '"': s.Append("\\\""); break;
                    case '\\': s.Append("\\\\"); break;
                    case '\b': s.Append("\\b"); break;
                    case '\f': s.Append("\\f"); break;
                    case '\n': s.Append("\\n"); break;
                    case '\r': s.Append("\\r"); break;
                    case '\t': s.Append("\\t"); break;
                    default:
                        if (c < 32 || char.IsSurrogate(c)) s.Append("\\u").Append(((int)c).ToString("x4"));
                        else s.Append(c);
                        break;
                }
            }
            s.Append('"');
        }
    }
}

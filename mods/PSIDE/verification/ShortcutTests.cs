using System;
using System.Collections.Generic;
using ps_inventory_data_exporter;
using UnityEngine;

internal static class ShortcutTests
{
    internal static void Run(Action<bool, string> check)
    {
        var held = new HashSet<KeyCode>(); var down = new HashSet<KeyCode>();
        bool typing = false, focused = true, suppressed = false, brokenGuard = false;
        int writes = 0, typingReads = 0;
        Func<bool> guard = () => { typingReads++; if (brokenGuard) throw new InvalidOperationException("Simulated focus-reader failure"); return typing; };
        bool Poll(KeyCode key = KeyCode.L) => ExportShortcut.Poll(key, focused, suppressed, held.Contains, down.Contains, guard, () => writes++);
        void Frame(params KeyCode[] keys) { held.Clear(); down.Clear(); foreach (KeyCode key in keys) held.Add(key); down.Add(KeyCode.L); }
        Frame(); check(!Poll() && writes == 0 && typingReads == 0, "plain L does not export or query typing focus");
        Frame(KeyCode.LeftControl); check(Poll() && writes == 1, "left Ctrl plus fresh L exports once");
        down.Clear(); check(!Poll() && writes == 1, "holding Ctrl and L does not repeat snapshots on later frames");
        Frame(KeyCode.RightControl); check(Poll() && writes == 2, "right Ctrl also activates the shortcut");
        Frame(KeyCode.LeftControl, KeyCode.RightControl); check(Poll() && writes == 3, "both Control keys still create one snapshot");
        Frame(KeyCode.LeftShift); check(!Poll(), "Shift plus L is not the export shortcut");
        Frame(KeyCode.LeftAlt); check(!Poll(), "Alt plus L is not the export shortcut");
        Frame(KeyCode.LeftControl, KeyCode.LeftShift); check(!Poll(), "Ctrl+Shift+L does not export");
        Frame(KeyCode.LeftControl, KeyCode.RightShift); check(!Poll(), "right Shift prevents accidental modified export");
        Frame(KeyCode.LeftControl, KeyCode.LeftAlt); check(!Poll(), "Ctrl+Alt+L does not export");
        Frame(KeyCode.LeftControl, KeyCode.RightAlt); check(!Poll(), "AltGr-style Ctrl plus right Alt does not export");
        Frame(KeyCode.LeftControl); typing = true; int before = writes;
        check(!Poll() && writes == before, "focused text entry suppresses Ctrl+L");
        typing = false; down.Clear(); check(!Poll() && writes == before, "leaving text entry with L held does not replay a blocked export");
        down.Add(KeyCode.L); check(Poll() && writes == before + 1, "a fresh chord works after text entry ends");
        suppressed = true; before = writes; check(!Poll() && writes == before, "game keybind-capture suppression blocks export");
        suppressed = false; focused = false; check(!Poll(), "unfocused game window cannot export");
        focused = true; brokenGuard = true; before = writes;
        check(!Poll() && writes == before, "typing guard errors suppress export instead of writing a snapshot");
        brokenGuard = false; down.Clear(); down.Add(KeyCode.F10);
        check(Poll(KeyCode.F10), "a saved custom base key still requires Control and can export");
        held.Clear(); check(!Poll(KeyCode.F10), "rebound base key alone cannot export");
        foreach (KeyCode key in new[] { KeyCode.None, KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftShift, KeyCode.RightShift,
            KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.LeftCommand, KeyCode.RightCommand, KeyCode.LeftWindows, KeyCode.RightWindows, KeyCode.AltGr, (KeyCode)99999 })
            check(!ExportShortcut.IsBaseKey(key), "invalid or modifier-only base key rejected: " + key);
        check(ExportShortcut.IsBaseKey(KeyCode.L) && ExportShortcut.IsBaseKey(KeyCode.F10), "ordinary base keys remain configurable");
        held.Add(KeyCode.LeftControl); down.Clear(); down.Add(KeyCode.L); before = writes;
        ExportShortcut.Poll(KeyCode.L, true, false, held.Contains, down.Contains, () => false, () => writes++);
        check(writes == before + 1, "production input path invokes only one export action for an accepted key-down edge");
    }
}

using System;
using UnityEngine;

namespace ps_inventory_data_exporter
{
    // Shared production/test input path. The picker configures the base key;
    // Control is always required and text-entry/capture suppress this shortcut.
    internal static class ExportShortcut
    {
        internal static bool Poll(KeyCode key, bool focused, bool suppressed,
            Func<KeyCode, bool> held, Func<KeyCode, bool> pressed,
            Func<bool> isTyping, Action export)
        {
            if (!focused || suppressed || !IsBaseKey(key)) return false;
            if (!(held(KeyCode.LeftControl) || held(KeyCode.RightControl))) return false;
            // Do not treat AltGr or Ctrl+Shift shortcuts as the export chord.
            if (held(KeyCode.LeftAlt) || held(KeyCode.RightAlt) || held(KeyCode.LeftShift) || held(KeyCode.RightShift)) return false;
            if (!pressed(key)) return false;
            // A guard failure must suppress export, not fall through to saving.
            try { if (isTyping()) return false; }
            catch { return false; }
            export(); return true;
        }

        internal static bool IsBaseKey(KeyCode key)
        {
            return Enum.IsDefined(typeof(KeyCode), key) && key != KeyCode.None &&
                key != KeyCode.LeftControl && key != KeyCode.RightControl &&
                key != KeyCode.LeftShift && key != KeyCode.RightShift &&
                key != KeyCode.LeftAlt && key != KeyCode.RightAlt &&
                key != KeyCode.LeftCommand && key != KeyCode.RightCommand &&
                key != KeyCode.LeftWindows && key != KeyCode.RightWindows &&
                key != KeyCode.AltGr;
        }
    }
}

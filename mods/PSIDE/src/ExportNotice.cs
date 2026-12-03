using System;
using System.IO;

namespace ps_inventory_data_exporter
{
    // UI-independent notification state, shared by production and managed checks.
    internal sealed class ExportNotice
    {
        internal const double DurationSeconds = 5.0;
        private double expiresAt;
        internal string Text { get; private set; }

        internal void Show(string savedPath, bool captureWarnings, double now)
        {
            if (String.IsNullOrEmpty(savedPath))
                Text = "PSIDE - Export Failed\nNo snapshot saved. See the F8 log.";
            else
                Text = (captureWarnings ? "PSIDE - Export Saved (capture warnings)" : "PSIDE - Export Successful")
                    + "\nLocation: " + Path.GetDirectoryName(savedPath)
                    + "\nFilename: " + Path.GetFileName(savedPath)
                    + (captureWarnings ? "\nSee the F8 log or dataQuality.errors." : "");
            expiresAt = now + DurationSeconds;
        }

        internal bool IsVisible(double now) { return Text != null && now < expiresAt; }
        internal void Clear() { Text = null; expiresAt = 0; }
    }
}

using System;
using System.IO;
using System.Text;

namespace ps_inventory_data_exporter
{
    internal static class SnapshotFiles
    {
        // Publish only a completed file. Existing snapshots are never overwritten.
        internal static string Write(string folder, string prefix, string json)
        {
            global::System.IO.Directory.CreateDirectory(folder);
            string temporary = Path.Combine(folder, ".ps_inventory_data_exporter-" + Guid.NewGuid().ToString("N") + ".partial");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true)) { writer.Write(json); writer.Flush(); }
                    stream.Flush(true);
                }
                for (int suffix = 0; suffix < 1000; suffix++)
                {
                    string destination = Path.Combine(folder, prefix + (suffix == 0 ? "" : "-" + suffix) + ".json");
                    try { File.Move(temporary, destination); return destination; }
                    catch (IOException) { if (!File.Exists(destination)) throw; }
                }
                throw new IOException("No free snapshot filename found; existing files preserved.");
            }
            finally
            {
                // Only this operation's own unfinished temporary file is removed.
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}

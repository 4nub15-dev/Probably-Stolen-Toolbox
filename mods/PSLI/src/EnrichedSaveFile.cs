using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.Serialization;

namespace PSLivestockIdentifier
{
    internal sealed class SaveFileFingerprint
    {
        internal long Length, WriteTicks;
        internal string Sha256;
        internal bool Same(SaveFileFingerprint other)
        {
            return other != null && Length == other.Length && WriteTicks == other.WriteTicks && Sha256 == other.Sha256;
        }
    }

    internal sealed class CompletedSaveFile
    {
        internal SaveFileFingerprint Fingerprint;
        internal byte[] Bytes;
        internal string Path;

        // Share read/write/delete so this observer never takes an exclusive lock
        // that could prevent the game's own write or history rotation.
        internal static CompletedSaveFile Read(string path)
        {
            var before = new FileInfo(path);
            long length = before.Length, ticks = before.LastWriteTimeUtc.Ticks;
            byte[] bytes;
            using (var stream = OpenRead(path))
            using (var memory = new MemoryStream()) { stream.CopyTo(memory); bytes = memory.ToArray(); }
            string first;
            using (SHA256 hash = SHA256.Create()) first = Hex(hash.ComputeHash(bytes));
            string second;
            using (var stream = OpenRead(path))
            using (SHA256 hash = SHA256.Create()) second = Hex(hash.ComputeHash(stream));
            var after = new FileInfo(path);
            if (bytes.LongLength != length || after.Length != length || after.LastWriteTimeUtc.Ticks != ticks || first != second)
                throw new IOException("Vanilla save changed while reading it; no enriched copy was created.");
            return new CompletedSaveFile { Path = path, Bytes = bytes,
                Fingerprint = new SaveFileFingerprint { Length = length, WriteTicks = ticks, Sha256 = first } };
        }

        private static FileStream OpenRead(string path)
        {
            return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        }
        private static string Hex(byte[] bytes) { return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant(); }
        internal NativeSaveJson Parse() { return NativeSaveJson.Parse(new UTF8Encoding(false, true).GetString(Bytes)); }
    }

    [Serializable, DataContract]
    internal sealed class EnrichedSaveInfo
    {
        [DataMember] public string schema = "ps_livestock_identifier/enriched-save/1";
        [DataMember] public string modVersion = "0.4.0";
        [DataMember] public string createdAtUtc;
        [DataMember] public string nativeSaveFile;
        [DataMember] public string nativeSaveSha256;
        [DataMember] public long nativeSaveSizeBytes;
        [DataMember] public string nativeSaveWrittenAtUtc;
        [DataMember] public string normalization = "Unquoted numeric object keys are quoted outside strings; saved values are preserved.";
        [DataMember] public bool includesReservedHistoricalNames = true;
        [DataMember] public RatIdentityData ratIdentities;
        [DataMember(EmitDefaultValue = false)] public FishIdentityData fishIdentities;
    }

    internal static class EnrichedSaveFile
    {
        internal static string Write(string modRoot, CompletedSaveFile original, NativeSaveJson native,
            RatIdentityData identities, DateTime nowUtc, FishIdentityData fish = null)
        {
            if (identities == null || identities.slot != native.Slot || identities.runId != native.RunId)
                throw new InvalidOperationException("Rat registry does not match the completed save.");
            new RatIdentityRegistry(identities);
            if (fish != null && fish.slot == native.Slot && fish.runId == native.RunId)
            {
                try { new FishIdentityRegistry(fish); }
                catch { fish = null; }
            }
            else fish = null;
            var info = new EnrichedSaveInfo {
                createdAtUtc = nowUtc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture),
                nativeSaveFile = System.IO.Path.GetFileName(original.Path),
                nativeSaveSha256 = original.Fingerprint.Sha256,
                nativeSaveSizeBytes = original.Fingerprint.Length,
                nativeSaveWrittenAtUtc = new DateTime(original.Fingerprint.WriteTicks, DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture),
                fishIdentities = fish,
                ratIdentities = identities
            };
            int close = native.Json.LastIndexOf('}');
            string enriched = native.Json.Substring(0, close) + ",\"psli\":" + RatIdentityFileStore.Encode(info) + native.Json.Substring(close);
            string folder = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(RatIdentityFileStore.PathFor(modRoot, native.Slot, native.RunId)), "Saves");
            System.IO.Directory.CreateDirectory(folder);
            string temporary = System.IO.Path.Combine(folder, ".enriched-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true)) { writer.Write(enriched); writer.Flush(); }
                    stream.Flush(true);
                }
                string stem = nowUtc.ToLocalTime().ToString("MM_dd_HH-mm-ss", CultureInfo.InvariantCulture) + "-GameDay" + native.Day.ToString(CultureInfo.InvariantCulture);
                for (int n = 0; n < 10000; n++)
                {
                    string destination = System.IO.Path.Combine(folder, stem + (n == 0 ? "" : "-" + (n + 1).ToString("D2", CultureInfo.InvariantCulture)) + ".json");
                    try { File.Move(temporary, destination); return destination; }
                    catch (IOException) { if (!File.Exists(destination)) throw; }
                }
                throw new IOException("Could not choose a unique enriched-save filename.");
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}

using System;
using System.IO;

using System.Text;
using System.Runtime.Serialization.Json;

namespace PSLivestockIdentifier
{
    // Identity-registry persistence. All destinations are beneath the
    // installed mod's GameSlot# directory.
    internal sealed class FishIdentityFileStore
    {
        internal const string FileName = "fish-identities.json";


        private readonly string _runId;
        private readonly int _slot;
        internal readonly string RegistryPath;

        internal FishIdentityFileStore(string modRoot, int slot, string runId)
        {
            if (String.IsNullOrWhiteSpace(modRoot)) throw new IOException("Installed mod folder is unavailable.");
            if (slot < 0 || String.IsNullOrEmpty(runId)) throw new ArgumentException("Save slot and run identity are required.");

            _slot = slot;
            _runId = runId;
            RegistryPath = PathFor(modRoot, slot, runId);
        }

        internal static string PathFor(string root, int slot, string runId)
        {
            return Path.Combine(Path.GetDirectoryName(RatIdentityFileStore.PathFor(root, slot, runId)), FileName);
        }

        internal FishIdentityData LoadOrCreate()
        {
            if (File.Exists(RegistryPath)) return Read(RegistryPath);
            if (File.Exists(RegistryPath + ".bak"))
                throw new IOException("Fish registry is missing but a backup exists. Restore it before assigning names.");
            return new FishIdentityData { runId = _runId, slot = _slot };
        }
        private FishIdentityData Read(string path) { return Parse(File.ReadAllText(path)); }
        private FishIdentityData Parse(string json)
        {
            FishIdentityData data;
            using (var input = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                data = (FishIdentityData)new DataContractJsonSerializer(typeof(FishIdentityData)).ReadObject(input);
            Validate(data);
            return data;
        }

        private void Validate(FishIdentityData data)
        {
            if (data == null || data.runId != _runId || data.slot != _slot)
                throw new InvalidOperationException("Identity file does not match this save slot and playthrough.");
            new FishIdentityRegistry(data);
        }

        internal void Save(FishIdentityData data)
        {
            Validate(data);
            string json = RatIdentityFileStore.Encode(data);
            string directory = Path.GetDirectoryName(RegistryPath);
            System.IO.Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, ".fish-identities-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    using (var writer = new StreamWriter(stream, new UTF8Encoding(false), 4096, true))
                    {
                        writer.Write(json);
                        writer.Flush();
                    }
                    stream.Flush(true);
                }
                var verified = Read(temporary);
                if (verified.fish.Count != data.fish.Count)
                    throw new IOException("Identity record count changed during verification.");
                for (int i = 0; i < data.fish.Count; i++)
                {
                    var expected = data.fish[i];
                    var actual = verified.fish[i];
                    if (actual.uid != expected.uid || actual.name != expected.name || actual.origin != expected.origin ||
                        actual.birthDay != expected.birthDay || actual.firstSeenDay != expected.firstSeenDay ||
                        actual.speciesTag != expected.speciesTag || actual.sex != expected.sex ||
                        actual.kind != expected.kind || actual.batchCount != expected.batchCount ||
                        actual.birthDayEstimated != expected.birthDayEstimated || actual.birthDayUncertain != expected.birthDayUncertain)
                        throw new IOException("Identity record changed during verification.");
                }
                // No delete-and-rewrite fallback: a failure must retain the last good file.
                if (File.Exists(RegistryPath)) File.Replace(temporary, RegistryPath, RegistryPath + ".bak");
                else File.Move(temporary, RegistryPath);
            }
            finally
            {
                if (File.Exists(temporary)) File.Delete(temporary);
            }
        }
    }
}

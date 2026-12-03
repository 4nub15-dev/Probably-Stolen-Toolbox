using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.Serialization.Json;

namespace PSLivestockIdentifier
{
    // Identity-registry persistence. All destinations are beneath the
    // installed mod's GameSlot# directory. Registries are scoped to this installation.
    internal sealed class RatIdentityFileStore
    {
        internal const string FileName = "rat-identities.json";

        private readonly string _root;
        private readonly string _runId;
        private readonly int _slot;
        internal readonly string RegistryPath;

        internal RatIdentityFileStore(string modRoot, int slot, string runId)
        {
            if (String.IsNullOrWhiteSpace(modRoot)) throw new IOException("Installed mod folder is unavailable.");
            if (slot < 0 || String.IsNullOrEmpty(runId)) throw new ArgumentException("Save slot and run identity are required.");
            _root = Path.GetFullPath(modRoot);
            _slot = slot;
            _runId = runId;
            RegistryPath = PathFor(_root, slot, runId);
        }

        internal static string PathFor(string root, int slot, string runId)
        {
            Guid guid;
            string token;
            if (Guid.TryParse(runId, out guid)) token = guid.ToString("N");
            else
            {
                using (SHA256 hash = SHA256.Create())
                    token = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(runId))).Replace("-", "").ToLowerInvariant();
            }
            return Path.Combine(Path.GetFullPath(root), "GameSlot" + slot, "Run-" + token, FileName);
        }

        internal RatIdentityData LoadOrCreate(out string source)
        {
            if (File.Exists(RegistryPath))
            {
                source = "external slot file";
                return Read(RegistryPath);
            }
            if (File.Exists(RegistryPath + ".bak"))
                throw new IOException("The registry is missing but a backup exists. Restore it before assigning new names.");

            source = "new external registry";
            return new RatIdentityData { runId = _runId, slot = _slot };
        }

        private RatIdentityData Read(string path) { return Parse(File.ReadAllText(path)); }
        private RatIdentityData Parse(string json)
        {
            RatIdentityData data;
            using (var input = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                data = (RatIdentityData)new DataContractJsonSerializer(typeof(RatIdentityData)).ReadObject(input);
            Validate(data);
            return data;
        }

        private void Validate(RatIdentityData data)
        {
            if (data == null || data.runId != _runId || data.slot != _slot)
                throw new InvalidOperationException("Identity file does not match this save slot and playthrough.");
            new RatIdentityRegistry(data);
        }

        internal static string Encode<T>(T value)
        {
            using (var buffer = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(T)).WriteObject(buffer, value);
                return Encoding.UTF8.GetString(buffer.ToArray());
            }
        }

        internal void Save(RatIdentityData data)
        {
            Validate(data);
            string json = Encode(data);
            string directory = Path.GetDirectoryName(RegistryPath);
            System.IO.Directory.CreateDirectory(directory);
            string temporary = Path.Combine(directory, ".rat-identities-" + Guid.NewGuid().ToString("N") + ".tmp");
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
                if (verified.rats.Count != data.rats.Count)
                    throw new IOException("Identity record count changed during verification.");
                for (int i = 0; i < data.rats.Count; i++)
                {
                    var expected = data.rats[i];
                    var actual = verified.rats[i];
                    if (actual.uid != expected.uid || actual.name != expected.name || actual.origin != expected.origin ||
                        actual.birthDay != expected.birthDay || actual.firstSeenDay != expected.firstSeenDay)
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

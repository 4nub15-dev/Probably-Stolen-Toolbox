using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;

namespace PSLivestockIdentifier
{
    [Serializable, DataContract]
    public sealed class RatIdentityRecord
    {
        [DataMember(IsRequired = true)] public int uid;
        [DataMember(IsRequired = true)] public string name;
        [DataMember(IsRequired = true)] public string origin;
        [DataMember(IsRequired = true)] public int birthDay;
        [DataMember(IsRequired = true)] public int firstSeenDay;
    }

    [Serializable, DataContract]
    public sealed class RatIdentityData
    {
        [DataMember(IsRequired = true)] public int schema = 1;
        [DataMember(IsRequired = true)] public string runId;
        [DataMember(IsRequired = true)] public int slot;
        // Keep departed animals: their names must never be recycled in this run.
        [DataMember(IsRequired = true)] public List<RatIdentityRecord> rats = new List<RatIdentityRecord>();
    }

    public sealed class RatIdentityRegistry
    {
        public const string Homebred = "homebred";
        public const string Purchased = "purchased";
        public const string Caught = "caught";
        public const string Unknown = "unknown";
        public readonly RatIdentityData Data;
        private readonly Dictionary<int, RatIdentityRecord> _byUid = new Dictionary<int, RatIdentityRecord>();
        private readonly HashSet<string> _reserved = new HashSet<string>(StringComparer.Ordinal);

        public RatIdentityRegistry(RatIdentityData data)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            if (data.schema != 1 || data.rats == null)
                throw new InvalidOperationException("Unsupported or incomplete identity registry.");
            foreach (RatIdentityRecord rat in data.rats)
            {
                if (rat == null || rat.uid <= 0 || String.IsNullOrEmpty(rat.name) ||
                    _byUid.ContainsKey(rat.uid) || !_reserved.Add(rat.name))
                    throw new InvalidOperationException("Invalid or duplicate saved rat identity. Registry retained without modification.");
                _byUid.Add(rat.uid, rat);
            }
        }

        public RatIdentityRecord Find(int uid)
        {
            RatIdentityRecord record;
            return _byUid.TryGetValue(uid, out record) ? record : null;
        }

        public RatIdentityRecord Assign(int uid, string sex, int day, int age, string origin)
        {
            RatIdentityRecord existing = Find(uid);
            if (existing != null) return existing;
            if (uid <= 0 || day < 0 || age < 0 || age > day)
                throw new ArgumentException("Cannot calculate a valid birth day from this rat's data.");
            string prefix = sex == "MALE" ? "m." : sex == "FEMALE" ? "f." : null;
            if (prefix == null) throw new ArgumentException("Rat sex is unavailable.");
            if (origin != Homebred && origin != Purchased && origin != Caught && origin != Unknown)
                throw new ArgumentException("Invalid rat origin.");
            int birth = day - age;
            string stem = prefix + birth.ToString(CultureInfo.InvariantCulture) + (origin == Purchased ? "$" : "");
            bool backwards = origin == Caught || origin == Unknown;
            string name;
            int suffix = 0;
            do { name = stem + Letters(suffix++, backwards); } while (_reserved.Contains(name));
            var record = new RatIdentityRecord { uid = uid, name = name, origin = origin, birthDay = birth, firstSeenDay = day };
            _byUid.Add(uid, record);
            _reserved.Add(name);
            Data.rats.Add(record);
            return record;
        }

        public static string Letters(int index, bool backwards)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            string result = "";
            long n = (long)index + 1;
            while (n > 0)
            {
                int digit = (int)((n - 1) % 26);
                result = (char)(backwards ? 'z' - digit : 'a' + digit) + result;
                n = (n - 1) / 26;
            }
            return result;
        }
    }
}

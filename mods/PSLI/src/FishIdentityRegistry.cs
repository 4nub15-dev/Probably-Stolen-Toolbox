using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.Serialization;

namespace PSLivestockIdentifier
{
    [Serializable, DataContract]
    public sealed class FishIdentityRecord
    {
        [DataMember(IsRequired = true)] public int uid;
        [DataMember(IsRequired = true)] public string name;
        [DataMember(IsRequired = true)] public string origin;
        [DataMember(IsRequired = true)] public string speciesTag;
        [DataMember(IsRequired = true)] public string sex;
        [DataMember(IsRequired = true)] public string kind;
        [DataMember(IsRequired = true)] public int batchCount;
        [DataMember(IsRequired = true)] public int birthDay;
        [DataMember(IsRequired = true)] public bool birthDayEstimated;
        [DataMember(IsRequired = true)] public bool birthDayUncertain;
        [DataMember(IsRequired = true)] public int firstSeenDay;
    }

    [Serializable, DataContract]
    public sealed class FishIdentityData
    {
        [DataMember(IsRequired = true)] public int schema = 1;
        [DataMember(IsRequired = true)] public string runId;
        [DataMember(IsRequired = true)] public int slot;
        // Historical records reserve names for the entire run.
        [DataMember(IsRequired = true)] public List<FishIdentityRecord> fish = new List<FishIdentityRecord>();
    }

    public sealed class FishIdentityRegistry
    {
        public readonly FishIdentityData Data;
        private readonly Dictionary<int, FishIdentityRecord> _byUid = new Dictionary<int, FishIdentityRecord>();
        private readonly HashSet<string> _reserved = new HashSet<string>(StringComparer.Ordinal);

        public FishIdentityRegistry(FishIdentityData data)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
            if (data.schema != 1 || data.fish == null)
                throw new InvalidOperationException("Unsupported or incomplete fish registry.");
            foreach (FishIdentityRecord record in data.fish)
            {
                if (record == null || record.uid <= 0 || String.IsNullOrEmpty(record.name) ||
                    _byUid.ContainsKey(record.uid) || !_reserved.Add(record.name))
                    throw new InvalidOperationException("Invalid or duplicate saved fish identity.");
                _byUid.Add(record.uid, record);
            }
        }

        public FishIdentityRecord Find(int uid)
        {
            FishIdentityRecord record;
            return _byUid.TryGetValue(uid, out record) ? record : null;
        }

        public FishIdentityRecord Assign(int uid, string species, string sex, string kind,
            int count, int day, int? age, string origin)
        {
            FishIdentityRecord existing = Find(uid);
            if (existing != null) return existing;
            if (uid <= 0 || day < 0) throw new ArgumentException("Fish UID and game day are required.");
            string prefix;
            switch (species)
            {
                case "FISH_TILAPIA": prefix = "T"; break;
                case "FISH_GUTTER_TILAPIA": prefix = "GuT"; break;
                case "FISH_GRAFT_TILAPIA": prefix = "GrT"; break;
                case "FISH_EEL": prefix = "E"; break;
                case "FISH_ELECTRIC_EEL": prefix = "EE"; break;
                case "FISH_STURGEON": prefix = "S"; break;
                default: throw new ArgumentException("Unrecognized canonical fish species tag: " + species);
            }
            string sexCode = kind != "individual" ? "u" : sex == "MALE" ? "m" : sex == "FEMALE" ? "f" : "u";
            bool estimated = age.HasValue && age.Value >= 0 && age.Value <= day;
            int birth = estimated ? day - age.Value : day;
            string stem = prefix + "." + sexCode + "." + birth.ToString(CultureInfo.InvariantCulture);
            int suffix = 0;
            string name;
            do { name = stem + RatIdentityRegistry.Letters(suffix++, origin != RatIdentityRegistry.Homebred); }
            while (_reserved.Contains(name));
            var record = new FishIdentityRecord { uid = uid, name = name, origin = origin,
                speciesTag = species, sex = sexCode, kind = kind, batchCount = count,
                birthDay = birth, birthDayEstimated = estimated, birthDayUncertain = !estimated, firstSeenDay = day };
            _byUid.Add(uid, record);
            _reserved.Add(name);
            Data.fish.Add(record);
            return record;
        }
    }
}

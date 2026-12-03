using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ps_inventory_data_exporter
{
    // Optional read-only bridge. No PSLI assembly reference, registry writes,
    // name assignments, tag mutations or game save operations.
    internal static class PsliFishNames
    {
        // A present modified entry overrides the original even when disabled.
        internal static Dictionary<string, object> Tag(Dictionary<string, object> record, string key)
        {
            object value;
            var modified = Get(record, "modifiedState") as Dictionary<string, object>;
            if (modified != null && modified.TryGetValue(key, out value)) return value as Dictionary<string, object>;
            var original = Get(record, "state") as Dictionary<string, object>;
            return original != null && original.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        }
        internal static bool Enabled(Dictionary<string, object> record, string key)
        {
            var tag = Tag(record, key);
            return tag != null && Get(tag, "valueEnabled") is bool && (bool)tag["valueEnabled"];
        }
        private static object Value(Dictionary<string, object> record, string key, string field)
        {
            return Enabled(record, key) ? Get(Tag(record, key), field) : null;
        }
        internal static bool IsFish(Dictionary<string, object> record)
        {
            return Enabled(record, "FISH_ITEM_TAG") || (Enabled(record, "FISH_GROUP_TAG") &&
                (Enabled(record, "FISH_ROE_TAG") || Enabled(record, "FISH_FRY_TAG")));
        }
        internal static string Kind(Dictionary<string, object> record)
        {
            if (Enabled(record, "FISH_GROUP_TAG"))
            {
                if (Enabled(record, "FISH_ROE_TAG")) return "roe";
                if (Enabled(record, "FISH_FRY_TAG")) return "fry";
            }
            return "individual";
        }
        internal static bool IsRas(Dictionary<string, object> record)
        {
            return (string)Get(record, "identifier") == "ras" || Enabled(record, "RAS_TAG");
        }
        internal static bool IsTank(Dictionary<string, object> record)
        {
            return (string)Get(record, "identifier") == "ras_water_tank" || Enabled(record, "RAS_WATER_TANK_TAG");
        }
        internal static int? GroupSize(Dictionary<string, object> record)
        {
            object value = Value(record, "FISH_GROUP_COUNT_TAG", "valueInt");
            return value is int && (int)value >= 0 ? (int?)value : null;
        }
        private static Dictionary<string, object> Reference(Dictionary<string, object> record)
        {
            return RawInventoryCapture.Obj("recordId", record["recordId"], "uniqueId", record["uniqueId"],
                "parentRecordIds", record["parentRecordIds"], "childRecordIds", record["childRecordIds"],
                "inventoryDisposition", record["inventoryDisposition"]);
        }
        private static object Number(Dictionary<string, object> record, string key, string field)
        {
            object value = Value(record, key, field);
            return value is int || value is long || value is float || value is double || value is decimal ? value : null;
        }
        // Preserve typed value channels when the handoff does not specify which
        // channel holds a measurement. Do not guess a unit or reinterpret it.
        private static object NativeValues(Dictionary<string, object> record, string key)
        {
            if (!Enabled(record, key)) return null;
            var tag = Tag(record, key);
            var values = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (string field in new[] { "valueEnabled", "internalValueString", "valueInt", "valueLong", "valueFloat", "valueDouble", "valueBool" })
                if (tag.ContainsKey(field)) values[field] = tag[field];
            return values;
        }
        private static Dictionary<string, object> Summary(List<object> records)
        {
            var fish = new List<object>(); var ras = new List<object>(); var tanks = new List<object>();
            foreach (Dictionary<string, object> record in records)
            {
                if (IsFish(record))
                {
                    var entry = Reference(record);
                    entry["kind"] = Kind(record);
                    foreach (string key in new[] { "FISH_SPECIES_TAG", "FISH_SEX_TAG" })
                        entry[key] = Value(record, key, "internalValueString") as string;
                    entry["FISH_AGE_TAG"] = Value(record, "FISH_AGE_TAG", "valueInt") is int ? Value(record, "FISH_AGE_TAG", "valueInt") : null;
                    entry["FISH_GROUP_COUNT_TAG"] = GroupSize(record);
                    foreach (string key in new[] { "FISH_HEALTH_TAG", "FISH_HUNGER_TAG", "FISH_GROWTH_PROGRESS_TAG",
                        "FISH_KCAL_EATEN_TAG", "FISH_KCAL_GROWN_TAG", "FISH_KCAL_PELLET_TAG", "FISH_KCAL_INDUSTRIAL_TAG",
                        "FISH_RECENT_KCAL_TAG", "FISH_RECENT_INDUSTRIAL_TAG", "FISH_RECENT_MEAT_TAG", "FISH_INDUSTRIAL_DIET_TAG", "FISH_MEAT_DIET_TAG" })
                        entry[key] = Number(record, key, "valueFloat");
                    entry["psliName"] = Get(record, "psliName");
                    entry["psliIdentityStatus"] = Get(record, "psliIdentityStatus");
                    fish.Add(entry);
                }
                if (IsRas(record))
                {
                    var entry = Reference(record);
                    foreach (string key in new[] { "RAS_WIDTH_UPGRADE_COUNT_TAG", "RAS_HEIGHT_UPGRADE_COUNT_TAG", "RAS_POWER_UPGRADE_COUNT_TAG" })
                        entry[key] = Value(record, key, "valueInt") is int ? Value(record, key, "valueInt") : null;
                    var fields = Get(record, "additionalScalarFields") as Dictionary<string, object>;
                    foreach (string key in new[] { "machinery_drawn_power", "machinery_received_power", "is_machinery_powered" })
                        entry[key] = fields != null && fields.ContainsKey(key) ? fields[key] : NativeValues(record, key);
                    ras.Add(entry);
                }
                if (IsTank(record))
                {
                    var entry = Reference(record);
                    entry["LIQUID_CONTAINER_CAPACITY"] = NativeValues(record, "LIQUID_CONTAINER_CAPACITY");
                    entry["CONTAINER_TEMP_TAG"] = NativeValues(record, "CONTAINER_TEMP_TAG");
                    var keys = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string state in new[] { "state", "modifiedState" })
                    {
                        var tags = Get(record, state) as Dictionary<string, object>;
                        if (tags != null) foreach (string key in tags.Keys) keys.Add(key);
                    }
                    foreach (string key in keys)
                        if (key.StartsWith("CURRENT_PART_", StringComparison.Ordinal) && Enabled(record, key))
                            entry[key] = NativeValues(record, key);
                    tanks.Add(entry);
                }
            }
            return RawInventoryCapture.Obj("fish", fish, "ras", ras, "tanks", tanks);
        }

        internal const int MaxRegistryBytes = PsliNames.MaxRegistryBytes;
        internal static string RegistryRelativePath(int slot, string runId)
        {
            return Path.Combine(Path.GetDirectoryName(PsliNames.RegistryRelativePath(slot, runId)), "fish-identities.json");
        }
        private static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
        private static int Int(object value, string field)
        {
            if (!(value is long) || (long)value < Int32.MinValue || (long)value > Int32.MaxValue) throw new FormatException("Invalid integer field: " + field);
            return (int)(long)value;
        }
        private static object Get(Dictionary<string, object> map, string key) { object value; return map.TryGetValue(key, out value) ? value : null; }
        internal static Dictionary<string, object> ReadRegistry(string root, int slot, string runId)
        {
            var result = RawInventoryCapture.Obj("schema", "ps_inventory_data_exporter/psli-identities/1",
                "source", "PSLI_external_registry", "status", "unavailable", "reason", null,
                "slotId", slot, "runId", runId, "readUtc", DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                "registryRelativePath", null, "sourceRegistrySha256", null, "fishIdentities", null,
                "includesHistoricalNameReservations", false, "registryRecordCount", 0);
            if (slot < 0 || String.IsNullOrEmpty(runId)) { result["reason"] = "context_unavailable"; return result; }
            if (String.IsNullOrWhiteSpace(root) || !Path.IsPathRooted(root)) { result["reason"] = "tooltip_folder_unavailable"; return result; }
            try
            {
                string relative = RegistryRelativePath(slot, runId); result["registryRelativePath"] = relative.Replace('\\', '/');
                string path = Path.Combine(Path.GetFullPath(root), relative); byte[] bytes;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (stream.Length > MaxRegistryBytes) throw new FormatException("Registry exceeds 8 MiB.");
                    using (var memory = new MemoryStream())
                    {
                        var buffer = new byte[8192]; int read;
                        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (memory.Length + read > MaxRegistryBytes) throw new FormatException("Registry exceeds 8 MiB.");
                            memory.Write(buffer, 0, read);
                        }
                        bytes = memory.ToArray();
                    }
                }
                var data = RegistryJson.Parse(new UTF8Encoding(false, true).GetString(bytes)) as Dictionary<string, object>;
                if (data == null || Int(Get(data, "schema"), "schema") != 1) throw new FormatException("Unsupported identity registry schema.");
                if (!(Get(data, "runId") is string) || String.IsNullOrEmpty((string)data["runId"])) throw new FormatException("Registry run is missing.");
                int registrySlot = Int(Get(data, "slot"), "slot"); if (registrySlot < 0) throw new FormatException("Registry slot is invalid.");
                if ((string)data["runId"] != runId || registrySlot != slot)
                { result["reason"] = "context_mismatch"; return result; }
                var fish = Get(data, "fish") as List<object>; if (fish == null) throw new FormatException("Registry fish array is missing.");
                var ids = new HashSet<int>(); var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (object value in fish)
                {
                    var identityRecord = value as Dictionary<string, object>; if (identityRecord == null) throw new FormatException("Invalid fish identity record.");
                    int uid = Int(Get(identityRecord, "uid"), "uid"); string name = Get(identityRecord, "name") as string;
                    if (uid <= 0 || String.IsNullOrEmpty(name) || !ids.Add(uid) || !names.Add(name)) throw new FormatException("Invalid or duplicate fish identity.");
                    foreach (string field in new[] { "origin", "speciesTag", "sex", "kind" })
                        if (!(Get(identityRecord, field) is string)) throw new FormatException("Invalid string field: " + field);
                    foreach (string field in new[] { "birthDayEstimated", "birthDayUncertain" })
                        if (!(Get(identityRecord, field) is bool)) throw new FormatException("Invalid boolean field: " + field);
                    foreach (string field in new[] { "batchCount", "birthDay", "firstSeenDay" }) Int(Get(identityRecord, field), field);
                }
                using (SHA256 hash = SHA256.Create()) result["sourceRegistrySha256"] = Hex(hash.ComputeHash(bytes));
                result["status"] = "available"; result["fishIdentities"] = data; result["registryRecordCount"] = fish.Count;
                result["includesHistoricalNameReservations"] = true;
            }
            catch (FileNotFoundException) { result["reason"] = "registry_missing"; }
            catch (DirectoryNotFoundException) { result["reason"] = "registry_missing"; }
            catch (FormatException ex) { result["reason"] = "registry_invalid: " + ex.Message; }
            catch (Exception) { result["reason"] = "registry_read_error"; }
            return result;
        }
        internal static void Attach(Dictionary<string, object> snapshot, string tooltipFolder)
        {
            int slot = snapshot["slotId"] is int ? (int)snapshot["slotId"] : -1;
            string run = snapshot["runId"] as string;
            Dictionary<string, object> info = ReadRegistry(tooltipFolder, slot, run);
            var records = (List<object>)snapshot["inventoryItems"];
            var currentIds = new Dictionary<int, int>();
            foreach (Dictionary<string, object> record in records)
                if ((string)record["inventoryDisposition"] == "current" && record["uniqueId"] is int)
                { int uid = (int)record["uniqueId"], n; currentIds.TryGetValue(uid, out n); currentIds[uid] = n + 1; }
            var byUid = new Dictionary<int, Dictionary<string, object>>();
            if ((string)info["status"] == "available")
                foreach (Dictionary<string, object> identityRecord in (List<object>)((Dictionary<string, object>)info["fishIdentities"])["fish"])
                    byUid.Add((int)(long)identityRecord["uid"], identityRecord);
            int matched = 0, unassigned = 0, ambiguous = 0, noncurrent = 0, missingId = 0;
            foreach (Dictionary<string, object> record in records)
            {
                if (!IsFish(record)) continue;
                string status; Dictionary<string, object> identity = null;
                int uid = record["uniqueId"] is int ? (int)record["uniqueId"] : 0;
                if ((string)record["inventoryDisposition"] != "current") { status = "not_current"; noncurrent++; }
                else if (uid <= 0) { status = "unique_id_unavailable"; missingId++; }
                else if (currentIds[uid] != 1) { status = "ambiguous_unique_id"; ambiguous++; }
                else if ((string)info["status"] != "available") status = "registry_unavailable";
                else if (!byUid.TryGetValue(uid, out identity)) { status = "not_registered"; unassigned++; }
                else { status = "matched"; matched++; }
                record["psliIdentityStatus"] = status; record["psliIdentity"] = identity;
                record["psliName"] = identity == null ? null : identity["name"];
            }
            info["matchedCurrentFish"] = matched; info["unregisteredCurrentFish"] = unassigned;
            info["ambiguousCurrentFish"] = ambiguous; info["missingUniqueIdCurrentFish"] = missingId;
            info["nonCurrentFishRecords"] = noncurrent;
            info["currentNameCoverageComplete"] = (string)info["status"] == "available" && unassigned == 0 && ambiguous == 0 && missingId == 0;
            info["matchingPolicy"] = "same_slot_and_exact_run_id_plus_positive_unambiguous_current_UniqueId; registry_reservations_do_not_imply_current_presence";
            var psli = (Dictionary<string, object>)snapshot["psli"];
            psli["fishIdentities"] = info["fishIdentities"];
            psli["fishRegistryStatus"] = info["status"];
            psli["fishRegistryReason"] = info["reason"];
            psli["fishRegistryRelativePath"] = info["registryRelativePath"];
            psli["fishRegistrySha256"] = info["sourceRegistrySha256"];
            psli["fishRegistryRecordCount"] = info["registryRecordCount"];
            foreach (string key in new[] { "matchedCurrentFish", "unregisteredCurrentFish", "ambiguousCurrentFish", "missingUniqueIdCurrentFish", "nonCurrentFishRecords" })
                psli[key] = info[key];
            psli["fishMatchingPolicy"] = info["matchingPolicy"];
            snapshot["aquaculture"] = Summary(records);
        }
    }
}

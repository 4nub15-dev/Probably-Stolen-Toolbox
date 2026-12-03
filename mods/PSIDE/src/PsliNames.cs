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
    internal static class PsliNames
    {
        internal const string ModId = "ps_livestock_identifier";
        internal const int MaxRegistryBytes = 8 * 1024 * 1024;
        internal static string RegistryRelativePath(int slot, string runId)
        {
            if (slot < 0 || String.IsNullOrEmpty(runId)) throw new ArgumentException("Run and slot are required.");
            Guid guid; string token;
            if (Guid.TryParse(runId, out guid)) token = guid.ToString("N");
            else using (SHA256 hash = SHA256.Create()) token = Hex(hash.ComputeHash(Encoding.UTF8.GetBytes(runId)));
            return Path.Combine("GameSlot" + slot.ToString(CultureInfo.InvariantCulture), "Run-" + token, "rat-identities.json");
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
                "registryRelativePath", null, "sourceRegistrySha256", null, "ratIdentities", null,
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
                var rats = Get(data, "rats") as List<object>; if (rats == null) throw new FormatException("Registry rats array is missing.");
                var ids = new HashSet<int>(); var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (object value in rats)
                {
                    var rat = value as Dictionary<string, object>; if (rat == null) throw new FormatException("Invalid rat identity record.");
                    int uid = Int(Get(rat, "uid"), "uid"); string name = Get(rat, "name") as string;
                    if (uid <= 0 || String.IsNullOrEmpty(name) || !ids.Add(uid) || !names.Add(name)) throw new FormatException("Invalid or duplicate rat identity.");
                    if (rat.ContainsKey("origin") && Get(rat, "origin") != null && !(rat["origin"] is string)) throw new FormatException("Invalid origin field.");
                    foreach (string field in new[] { "birthDay", "firstSeenDay" }) if (rat.ContainsKey(field)) Int(rat[field], field);
                }
                result["status"] = "available"; result["ratIdentities"] = data; result["registryRecordCount"] = rats.Count;
                result["includesHistoricalNameReservations"] = true;
                using (SHA256 hash = SHA256.Create()) result["sourceRegistrySha256"] = Hex(hash.ComputeHash(bytes));
            }
            catch (FileNotFoundException) { result["reason"] = "registry_missing"; }
            catch (DirectoryNotFoundException) { result["reason"] = "registry_missing"; }
            catch (FormatException) { result["reason"] = "registry_invalid"; }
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
                foreach (Dictionary<string, object> rat in (List<object>)((Dictionary<string, object>)info["ratIdentities"])["rats"])
                    byUid.Add((int)(long)rat["uid"], rat);
            int matched = 0, unassigned = 0, ambiguous = 0, noncurrent = 0, missingId = 0;
            foreach (Dictionary<string, object> record in records)
            {
                if ((string)record["identifier"] != "rat") continue;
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
            info["matchedCurrentRats"] = matched; info["unregisteredCurrentRats"] = unassigned;
            info["ambiguousCurrentRats"] = ambiguous; info["missingUniqueIdCurrentRats"] = missingId;
            info["nonCurrentRatRecords"] = noncurrent;
            info["currentNameCoverageComplete"] = (string)info["status"] == "available" && unassigned == 0 && ambiguous == 0 && missingId == 0;
            info["matchingPolicy"] = "same_slot_and_exact_run_id_plus_positive_unambiguous_current_UniqueId; registry_reservations_do_not_imply_current_presence";
            snapshot["psli"] = info;
        }
    }
}

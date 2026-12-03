using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ps_inventory_data_exporter;

internal static class PsliBridgeTests
{
    private static Dictionary<string, object> Obj(params object[] fields) => RawInventoryCapture.Obj(fields);
    private static Dictionary<string, object> Name(int uid, string name, string origin = "homebred") =>
        Obj("uid", uid, "name", name, "origin", origin, "birthDay", 45, "firstSeenDay", 48);
    private static Dictionary<string, object> Registry(params object[] rats) => Obj("schema", 1, "runId", "test-run", "slot", 4, "rats", rats);
    private static Dictionary<string, object> Item(int uid, string state = "current", string identifier = "rat") =>
        Obj("identifier", identifier, "uniqueId", uid, "inventoryDisposition", state, "name", "Personal name",
            "state", Obj("CUSTOM_NAME_TAG", Obj("valueEnabled", true, "internalValueString", "Personal name")),
            "modifiedState", Obj("FUTURE_TAG", Obj("valueEnabled", false, "valueLong", 9223372036854775000L)), "saveUuid", 81001L);
    private static Dictionary<string, object> Snapshot(params object[] records) => Obj("slotId", 4, "runId", "test-run", "inventoryItems", records.ToList());
    private static Dictionary<string, object> Info(Dictionary<string, object> snapshot) => (Dictionary<string, object>)snapshot["psli"];
    private static string Status(Dictionary<string, object> snapshot, int index = 0) =>
        (string)((Dictionary<string, object>)((List<object>)snapshot["inventoryItems"])[index])["psliIdentityStatus"];
    internal static void Run(Action<bool, string> check, Dictionary<string, object> graphSnapshot)
    {
        string folder = Path.Combine(Path.GetTempPath(), "pside-psli-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(folder, PsliNames.RegistryRelativePath(4, "test-run"));
        void Write(object registry) { System.IO.Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, JsonCodec.Encode(registry), new UTF8Encoding(false)); }
        string Reason() => (string)PsliNames.ReadRegistry(folder, 4, "test-run")["reason"];
        try
        {
            check(PsliNames.RegistryRelativePath(4, "AABBCCDD-1234-5678-ABCD-1234567890AB").Replace('\\', '/') == "GameSlot4/Run-aabbccdd12345678abcd1234567890ab/rat-identities.json", "registry path follows PSLI GUID normalization");
            check(PsliNames.RegistryRelativePath(4, "test-run").Replace('\\', '/') == "GameSlot4/Run-34acbbe8db0a82923de8dadbdcdf7a76a97740d83c2d9a3e25d328871840ba60/rat-identities.json", "non-GUID runs follow PSLI SHA-256 path mapping");
            check(PsliNames.RegistryRelativePath(4, "12345678-9abc-4def-8123-456789abcdef").Replace('\\', '/') == "GameSlot4/Run-123456789abc4def8123456789abcdef/rat-identities.json", "synthetic run folder resolves exactly");
            var empty = Snapshot(Item(1)); PsliNames.Attach(empty, folder);
            check((string)Info(empty)["reason"] == "registry_missing" && !System.IO.Directory.Exists(folder), "missing registry does not create folders or block inventory capture");
            check(Status(empty) == "registry_unavailable" && (int)Info(empty)["matchedCurrentRats"] == 0, "missing registry leaves explicit unmatched metadata");
            check((string)PsliNames.ReadRegistry(null, 4, "test-run")["reason"] == "tooltip_folder_unavailable", "tooltip mod is optional");
            check((string)PsliNames.ReadRegistry(folder, 4, null)["reason"] == "context_unavailable", "missing run never searches another registry");
            Write(Registry(Name(51001, "f.45a"), Name(7000, "m.48$a", "purchased"), Name(8000, "f.41z", "caught"), Name(9000, "m.40z", "unknown")));
            byte[] source = File.ReadAllBytes(path); DateTime written = File.GetLastWriteTimeUtc(path);
            var rat = Item(51001); string before = JsonCodec.Encode(rat);
            var newborn = Item(7000); var snapshot = Snapshot(rat, newborn, Item(8000, "historical"), Item(5555));
            PsliNames.Attach(snapshot, folder); var info = Info(snapshot);
            check((string)info["status"] == "available" && (int)info["matchedCurrentRats"] == 2, "valid external registry matches both present current rat IDs");
            check((string)rat["psliName"] == "f.45a" && (string)newborn["psliName"] == "m.48$a", "assigned homebred and purchased labels copied exactly");
            check((string)((Dictionary<string, object>)newborn["psliIdentity"])["origin"] == "purchased" && (long)((Dictionary<string, object>)rat["psliIdentity"])["birthDay"] == 45, "origin and assigned birth-day metadata retained");
            check(Status(snapshot, 2) == "not_current" && Status(snapshot, 3) == "not_registered", "sold history is not matched and missing assignments are not invented");
            check((int)info["registryRecordCount"] == 4 && ((List<object>)((Dictionary<string, object>)info["ratIdentities"])["rats"]).Count == 4, "full registry retains departed rat reservations without adding inventory records");
            check(((List<object>)snapshot["inventoryItems"]).Count == 4 && (string)info["matchingPolicy"] != null, "name reservations do not change inventory counts");
            check(((string)info["sourceRegistrySha256"]).Length == 64 && !((string)info["registryRelativePath"]).Contains(folder), "naming provenance records hash and relative path");
            rat.Remove("psliName"); rat.Remove("psliIdentity"); rat.Remove("psliIdentityStatus");
            check(JsonCodec.Encode(rat) == before, "raw names, tags, 64-bit values and saved IDs are unchanged");
            check(File.ReadAllBytes(path).SequenceEqual(source) && File.GetLastWriteTimeUtc(path) == written && System.IO.Directory.GetFiles(folder, "*", SearchOption.AllDirectories).Length == 1, "bridge never writes registry bytes, backups or other tooltip files");
            var moved = Snapshot(Item(51001)); ((Dictionary<string, object>)((List<object>)moved["inventoryItems"])[0])["saveUuid"] = 99999L; PsliNames.Attach(moved, folder);
            check(Status(moved) == "matched", "saved UUID renumbering does not change rat-name matching");
            var duplicates = Snapshot(Item(51001), Item(51001)); PsliNames.Attach(duplicates, folder);
            check(Status(duplicates) == "ambiguous_unique_id" && Status(duplicates, 1) == "ambiguous_unique_id", "duplicate current native IDs do not receive an arbitrary name");
            var history = Snapshot(Item(51001), Item(51001, "historical")); PsliNames.Attach(history, folder);
            check(Status(history) == "matched" && Status(history, 1) == "not_current", "historical duplicate ID does not suppress an unambiguous current rat");
            var zero = Snapshot(Item(0), Item(-1), Item(51001, "ambiguous")); PsliNames.Attach(zero, folder);
            check(Status(zero) == "unique_id_unavailable" && Status(zero, 1) == "unique_id_unavailable" && Status(zero, 2) == "not_current", "zero, negative and unresolved rat identities remain explicit");
            var collision = Snapshot(Item(51001), Item(51001, "current", "animal_cage")); PsliNames.Attach(collision, folder);
            check(Status(collision) == "ambiguous_unique_id", "native ID collision with another current item also blocks a name match");
            var mismatch = Registry(Name(51001, "f.45a")); mismatch["runId"] = "wrong-run"; Write(mismatch);
            check(Reason() == "context_mismatch", "wrong-run registry is rejected even at the expected path");
            mismatch["runId"] = "test-run"; mismatch["slot"] = 9; Write(mismatch);
            check(Reason() == "context_mismatch", "wrong-slot registry is rejected");
            mismatch["slot"] = 4; mismatch["schema"] = 2; Write(mismatch);
            check(Reason() == "registry_invalid", "unsupported registry schemas are rejected");
            Write(Registry(Name(1, "f.45a"), Name(1, "f.45b"))); check(Reason() == "registry_invalid", "duplicate registry native IDs invalidate the registry");
            Write(Registry(Name(1, "f.45a"), Name(2, "f.45a"))); check(Reason() == "registry_invalid", "duplicate reserved names invalidate the registry");
            Write(Registry(Name(0, "f.45a"))); check(Reason() == "registry_invalid", "unassigned registry UID is rejected");
            Write(Registry(Name(1, ""))); check(Reason() == "registry_invalid", "empty saved identity is rejected");
            File.WriteAllText(path, "{\"schema\":1,\"schema\":1,\"runId\":\"test-run\",\"slot\":4,\"rats\":[]}"); check(Reason() == "registry_invalid", "ambiguous duplicate JSON fields are rejected");
            File.WriteAllText(path, "{\"schema\":1}"); check(Reason() == "registry_invalid", "incomplete registry cannot masquerade as an empty mapping");
            File.WriteAllText(path, "{broken"); var corrupt = Snapshot(Item(51001)); PsliNames.Attach(corrupt, folder);
            check((string)Info(corrupt)["reason"] == "registry_invalid" && Status(corrupt) == "registry_unavailable", "malformed naming data leaves raw export available");
            File.WriteAllBytes(path, new byte[] { 0xc0, 0xaf }); check(Reason() == "registry_invalid" || Reason() == "registry_read_error", "invalid UTF-8 registry is rejected without lossy decoding");
            using (var stream = File.Create(path)) stream.SetLength(PsliNames.MaxRegistryBytes + 1);
            check(Reason() == "registry_invalid", "oversized registry is bounded before reading");
            Write(Registry(Name(51001, "f.45a \"<x>\" 🧀\nline"))); var special = Snapshot(Item(51001)); PsliNames.Attach(special, folder);
            check((string)((Dictionary<string, object>)((List<object>)special["inventoryItems"])[0])["psliName"] == "f.45a \"<x>\" 🧀\nline", "quoted unicode labels preserve exact text without reconstruction");
            Write(Registry()); check((string)PsliNames.ReadRegistry(folder, 4, "test-run")["status"] == "available", "valid empty registry remains distinct from an unavailable registry");
            foreach (string invalid in new[] { "{\"a\":01}", "{\"a\":1.}", "{\"a\":1e}", "{\"a\":true,}", "[1,]", "{\"a\":\"\\q\"}", "{\"a\":\"\\uQQQQ\"}", "{} trailing", "{\"a\":NaN}", "{\"a\":\"line\nfeed\"}" })
            {
                bool rejected = false; try { RegistryJson.Parse(invalid); } catch (FormatException) { rejected = true; }
                check(rejected, "strict registry JSON rejects " + invalid.Replace("\n", "\\n"));
            }
            Write(Registry(Name(51001, "f.45a"), Name(7000, "m.48$a", "purchased"), Name(8000, "f.41z", "caught")));
            graphSnapshot["runId"] = "test-run"; PsliNames.Attach(graphSnapshot, folder);
            File.WriteAllText("verification/results/fixture-names.json", JsonCodec.Encode(graphSnapshot));
            check((int)Info(graphSnapshot)["matchedCurrentRats"] == 2, "synthetic capture graph fixture accepts naming metadata without changing raw schema");
        }
        finally { if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true); }
    }
}

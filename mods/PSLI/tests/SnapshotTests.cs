using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PSLivestockIdentifier;
using UnityEngine;

static class SnapshotTests
{
    static int checks;
    static ModEntry mod;
    static string nativePath;
    static string folder;

    static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception(what); }
    static string Native(int marker = 0, int slot = 4, string run = "test-run", int day = 48) =>
        "{\"playerStore\":{\"__type\":\"PlayerStore,Assembly-CSharp\",\"value\":{\"saveSlotId\":" + slot + ",\"runID\":" + JsonSerializer.Serialize(run) +
        ",\"marker\":" + marker + ",\"dict\":{12:{\"precise\":0.1234567890123456789,\"literal\":\"text {12: value,7: value}\"},-8:false},\"mainInvJSON\":\"{\\\"example\\\":{99:1}}\"}},\"storeStation\":{\"value\":{\"dayCounter\":" + day + "}}}";
    static string Hash(byte[] b) => Convert.ToHexString(SHA256.HashData(b)).ToLowerInvariant();
    static int writeNumber;
    static void WriteNative(string path, byte[] bytes)
    {
        File.WriteAllBytes(path, bytes);
        // Make test file change detection deterministic even on filesystems
        // with coarser timestamp resolution than the game's NTFS target.
        File.SetLastWriteTimeUtc(path, new DateTime(2026, 11, 7, 0, 0, 0, DateTimeKind.Utc).AddSeconds(++writeNumber * 10));
    }
    static void WriteNative(string path, string text) => WriteNative(path, Encoding.UTF8.GetBytes(text));
    static void Tick() { Time.unscaledTime += 1.0f; GameObject.TickAll(); }
    static string[] Copies() => Directory.Exists(folder) ? Directory.GetFiles(folder, "*.json") : Array.Empty<string>();
    static void Reject(string text, string reason)
    {
        bool failed = false;
        try { NativeSaveJson.Parse(text); } catch (FormatException) { failed = true; }
        Check(failed, reason);
    }
    static void Setup()
    {
        mod?.OnDisable();
        var root = Path.Combine(Path.GetTempPath(), "PSLI-copy-tests", Guid.NewGuid().ToString("N"));
        Application.persistentDataPath = Path.Combine(root, "NativeSaves");
        Directory.CreateDirectory(Application.persistentDataPath);
        ModHelper.ModFolder = Path.Combine(root, "Mods", "PS_Livestock_Identifier");
        ModHelper.Config = new();
        NewGameData.Instance = new() { saveSlot = 4, saveFile = null };
        PlayerStore.Instance = new() { saveSlotId = 4, runID = "test-run" };
        StoreStation.Instance = new() { dayCounter = 48 };
        var rat = new GameItem { uniqueId = 111, onCycleEndSlotItemFunc = (i, g, s) => { } };
        rat.ModifyTag("ANIMAL_SEXE_TAG", t => t.SetString("MALE"));
        rat.ModifyTag("ANIMAL_AGE_TAG", t => t.SetInt(5));
        PlayerStore.Instance.items.Add(rat);
        nativePath = SaveFiles.AbsolutePath(SaveFiles.Slot(4));
        WriteNative(nativePath, Native());
        mod = new(); mod.Init(new()); mod.OnEnable(); ModHook.Load();
        folder = Path.Combine(Path.GetDirectoryName(RatIdentityFileStore.PathFor(ModHelper.ModFolder, 4, "test-run")), "Saves");
    }
    static void ValidateCopy(string path, int day, string sourceFilename, string expectedHash)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var top = doc.RootElement;
        var extra = top.GetProperty("psli");
        Check(top.GetProperty("storeStation").GetProperty("value").GetProperty("dayCounter").GetInt32() == day,
            "copy belongs to selected day " + day);
        Check(extra.GetProperty("schema").GetString() == "ps_livestock_identifier/enriched-save/1",
            "enriched schema retained");
        Check(extra.GetProperty("modVersion").GetString() == "0.4.0", "current version embedded in JSON");
        Check(extra.GetProperty("nativeSaveFile").GetString() == sourceFilename, "actual source filename recorded");
        Check(extra.GetProperty("nativeSaveSha256").GetString() == expectedHash, "source hash recorded");
        Check(extra.GetProperty("ratIdentities").GetProperty("rats").GetArrayLength() >= 1,
            "rat name ledger retained in copy");
    }
    internal static int Run(string actualFixture)
    {
        // Parser and preservation regressions retained from 0.2.4.
        var parsed = NativeSaveJson.Parse(Native());
        using (var doc = JsonDocument.Parse(parsed.Json))
        {
            Check(parsed.Slot == 4 && parsed.RunId == "test-run" && parsed.Day == 48, "native header parsed");
            Check(doc.RootElement.GetProperty("playerStore").GetProperty("value").GetProperty("dict")
                .GetProperty("12").GetProperty("literal").GetString() == "text {12: value,7: value}",
                "numeric-looking keys inside strings preserved");
            Check(doc.RootElement.GetProperty("playerStore").GetProperty("value").GetProperty("mainInvJSON")
                .GetString() == "{\"example\":{99:1}}", "nested inventory JSON preserved verbatim");
            Check(parsed.Json.Contains("0.1234567890123456789"), "decimal lexical precision preserved");
        }
        Reject(Native()[..^1], "truncated JSON rejected");
        Reject(Native() + "broken", "trailing content rejected");
        Reject(Native().Replace("\"marker\":0", "\"marker\":01"), "invalid number rejected");
        Reject(Native().Replace("\"marker\":0", "\"marker\":NaN"), "NaN rejected");
        Reject(Native().Replace("\"runID\":\"test-run\"", "\"runID\":\"test-run\",\"runID\":\"other\""), "duplicate run rejected");
        Reject(Native().Replace("\"saveSlotId\":4", "\"saveSlotId\":null"), "invalid slot rejected");
        Reject(Native().Replace("\"dict\":{12:", "\"dict\":{bad:"), "unsupported unquoted key rejected");
        Reject(Native()[..^1] + ",\"psli\":{}}", "existing psli block rejected");
        Reject(Native().Replace("\"saveSlotId\":4", "\"saveSlotId\":\"4\""), "string slot rejected");
        Reject(Native().Replace("\"marker\":0", "\"marker\":0,\"marker\":1"), "duplicate field rejected");

        // A loaded current-day file creates a copy right away, without a log message.
        Setup();
        Check(Copies().Length == 1, "loading a valid morning save creates one copy");
        var first = Copies().Single();
        byte[] nativeBefore = File.ReadAllBytes(nativePath);
        ValidateCopy(first, 48, "save_4.es3", Hash(nativeBefore));
        using (var copy = JsonDocument.Parse(File.ReadAllText(first)))
        using (var normalized = JsonDocument.Parse(NativeSaveJson.Parse(Encoding.UTF8.GetString(nativeBefore)).Json))
        {
            Check(copy.RootElement.GetProperty("playerStore").GetRawText() ==
                  normalized.RootElement.GetProperty("playerStore").GetRawText(),
                  "enriched copy leaves saved player data unchanged");
            Check(copy.RootElement.GetProperty("psli").GetProperty("ratIdentities")
                 .GetProperty("rats")[0].GetProperty("name").GetString() == "m.43z", "known rat identity embedded");
        }
        Check(File.ReadAllBytes(nativePath).SequenceEqual(nativeBefore), "native source remains byte-identical");
        Check(Path.GetFileName(first).Contains("-GameDay48"), "timestamp names include correct game day");
        Application.Emit("Game Saved in Slot: 4");
        Check(Copies().Length == 1, "verbose save log alone has no effect");
        Tick(); Tick();
        Check(Copies().Length == 1, "repeated polls do not duplicate unchanged load snapshot");
        ModHook.Load();
        Check(Copies().Length == 1, "same loaded contents and names deduplicate");

        // An actual new write is detected without a console signal.
        var changed = Encoding.UTF8.GetBytes(Native(marker: 1));
        WriteNative(nativePath, changed);
        Tick();
        Check(Copies().Length == 2, "completed same-day write creates a second copy without logs");
        Check(Copies().Any(f => {
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            return doc.RootElement.GetProperty("psli").GetProperty("nativeSaveSha256").GetString() == Hash(changed);
        }), "new write's exact hash appears in copy");
        File.SetLastWriteTimeUtc(nativePath, File.GetLastWriteTimeUtc(nativePath).AddSeconds(1));
        Tick();
        Check(Copies().Length == 2, "mtime-only rewrite with same data/names is deduplicated");

        // Next-day content, rejected incomplete/wrong-context saves and recovery.
        StoreStation.Instance.dayCounter = 49;
        WriteNative(nativePath, Native(marker: 2, day: 49));
        Tick();
        Check(Copies().Length == 3, "next-day save produces Day49 enriched copy");
        Check(Copies().Any(f => Path.GetFileName(f).Contains("-GameDay49")), "Day49 filename generated");
        WriteNative(nativePath, Native(marker: 3, day: 49)[..^1]);
        Tick(); Check(Copies().Length == 3, "incomplete slot write not published");
        WriteNative(nativePath, Native(marker: 4, day: 49, run: "other"));
        Tick(); Check(Copies().Length == 3, "wrong run rejected");
        WriteNative(nativePath, Native(marker: 5, day: 48));
        Tick(); Check(Copies().Length == 3, "wrong day rejected");
        WriteNative(nativePath, Native(marker: 6, day: 49));
        Tick(); Check(Copies().Length == 4, "next valid save after invalid attempts succeeds");

        // Selecting a history file uses EXACT history contents, not the newer
        // latest slot file. No wrong-day Day54 copy may slip through.
        var archiveName = "history_4_morning47.es3";
        var archivePath = SaveFiles.AbsolutePath(archiveName);
        var archiveBytes = Encoding.UTF8.GetBytes(Native(marker: 77, day: 47));
        WriteNative(archivePath, archiveBytes);
        var newestBytes = Encoding.UTF8.GetBytes(Native(marker: 54, day: 54));
        WriteNative(nativePath, newestBytes);
        NewGameData.Instance.saveFile = archiveName;
        StoreStation.Instance.dayCounter = 47;
        ModHook.Load();
        Check(Copies().Length == 5, "loading an archived morning day creates separate enriched copy");
        var archivedCopy = Copies().FirstOrDefault(f => Path.GetFileName(f).Contains("-GameDay47"));
        Check(archivedCopy != null, "archive generated a Day47, not a Day54 copy");
        ValidateCopy(archivedCopy, 47, archiveName, Hash(archiveBytes));
        Tick();
        Check(Copies().Length == 5, "newer latest slot is ignored while older archive is active");
        Check(File.ReadAllBytes(archivePath).SequenceEqual(archiveBytes) && File.ReadAllBytes(nativePath).SequenceEqual(newestBytes),
            "load-only export does not modify original archive or latest slot");

        // A different CURRENT SLOT file may have the SAME DAY as the chosen
        // archive. It must not be treated as a newly completed save on load.
        var otherSameDay = Encoding.UTF8.GetBytes(Native(marker: 55, day: 47));
        WriteNative(nativePath, otherSameDay);
        ModHook.Load(); Tick();
        Check(Copies().Length == 5, "same-day latest slot not falsely exported when archive was selected");
        Check(File.ReadAllBytes(nativePath).SequenceEqual(otherSameDay), "same-day latest file remains untouched");

        // After loading the archive, progressing to Day48 writes the active
        // slot. This must be captured even without the verbose save message.
        NewGameData.Instance.saveFile = null;
        StoreStation.Instance.dayCounter = 48;
        var day48Bytes = Encoding.UTF8.GetBytes(Native(marker: 88, day: 48));
        WriteNative(nativePath, day48Bytes);
        Tick();
        Check(Copies().Length == 6, "post-archive next-day save creates a Day48 copy");
        Check(Copies().Any(f => {
            using var doc = JsonDocument.Parse(File.ReadAllText(f));
            return doc.RootElement.GetProperty("psli").GetProperty("nativeSaveSha256").GetString() == Hash(day48Bytes);
        }), "post-archive next-day copy contains correct bytes");

        // Reloading the same data after an app restart must not duplicate it.
        mod.OnDisable();
        mod = new(); mod.Init(new()); mod.OnEnable(); ModHook.Load();
        Check(Copies().Length == 6, "dedup survives restart with the same save and registry");
        mod.OnDisable();
        WriteNative(nativePath, Native(marker: 99, day: 48)); Tick();
        Check(Copies().Length == 6, "disabling mod stops polling and export");
        Check(!Directory.GetFiles(folder, "*.tmp").Any(), "temporary outputs cleaned up");

        // Existing direct-write collision handling remains available.
        var otherRoot = Path.Combine(Path.GetTempPath(), "PSLI-copy-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(otherRoot);
        string otherSave = Path.Combine(otherRoot, "save_4.es3");
        File.WriteAllText(otherSave, Native());
        var original = CompletedSaveFile.Read(otherSave);
        var header = original.Parse();
        var ids = new RatIdentityData { runId = "test-run", slot = 4 };
        var timestamp = new DateTime(2026, 11, 6, 19, 0, 0, DateTimeKind.Utc);
        var outputRoot = Path.Combine(otherRoot, "Mods", "PS_Livestock_Identifier");
        string c1 = EnrichedSaveFile.Write(outputRoot, original, header, ids, timestamp);
        string c2 = EnrichedSaveFile.Write(outputRoot, original, header, ids, timestamp);
        Check(c1 != c2 && c2.EndsWith("-02.json") && File.Exists(c1), "same-second output is collision-safe");
        bool mismatch = false;
        try { EnrichedSaveFile.Write(outputRoot, original, header, new() { runId = "wrong", slot = 4 }, timestamp); }
        catch (InvalidOperationException) { mismatch = true; }
        Check(mismatch, "mismatched identity registry cannot be embedded");

        if (!String.IsNullOrEmpty(actualFixture))
        {
            var realBefore = File.ReadAllBytes(actualFixture);
            var real = CompletedSaveFile.Read(actualFixture);
            var actual = real.Parse();
            using var strict = JsonDocument.Parse(actual.Json);
            var storeHeader = strict.RootElement.GetProperty("playerStore").GetProperty("value");
            var stationHeader = strict.RootElement.GetProperty("storeStation").GetProperty("value");
            Check(actual.Slot == storeHeader.GetProperty("saveSlotId").GetInt32() &&
                actual.Day == stationHeader.GetProperty("dayCounter").GetInt32() &&
                actual.RunId == storeHeader.GetProperty("runID").GetString(),
                "optional local native save header matches parsed fields");
            var actualIds = new RatIdentityData { slot = actual.Slot, runId = actual.RunId };
            string realOutput = EnrichedSaveFile.Write(outputRoot, real, actual, actualIds, timestamp);
            using var realCopy = JsonDocument.Parse(File.ReadAllText(realOutput));
            Check(realCopy.RootElement.GetProperty("playerStore").GetRawText() ==
                  strict.RootElement.GetProperty("playerStore").GetRawText(),
                  "actual player data is unchanged in enriched output");
            Check(realBefore.SequenceEqual(File.ReadAllBytes(actualFixture)), "native source bytes untouched");
        }
        Console.WriteLine($"PASS: {checks} enriched-save assertions. Unity runtime still needs in-game testing.");
        return checks;
    }
}

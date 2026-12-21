using System.Globalization;
using System.Text;
using SbgRulePresets;

var testRoot = Path.Combine(Path.GetTempPath(), "sbg-rulepresets-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testRoot);

var tests = new List<(string Name, Action Run)>
{
    ("missing file returns eight empty slots", MissingFileReturnsEightEmptySlots),
    ("save/load round-trip preserves slots, order and values", SaveLoadRoundTrip),
    ("schema v1 presets migrate to v2 without losing rules", SchemaV1PresetsMigrate),
    ("second save rotates the previous file into .bak", SecondSaveCreatesBackup),
    ("corrupt JSON is quarantined with its bytes preserved", CorruptJsonIsQuarantined),
    ("a corrupt main file recovers from a valid .bak", CorruptMainRecoversFromBackup),
    ("missing main file falls back to a valid .bak", MissingMainRecoversFromBackup),
    ("unsupported schema is quarantined rather than silently overwritten", UnsupportedSchemaIsQuarantined),
    ("oversized files are rejected", OversizedFileIsRejected),
    ("normalizer repairs shape, invalid data, duplicates and occupied flags", NormalizerRepairsUntrustedData),
    ("preset names are trimmed, bounded, filtered, and omitted when empty", PresetNamesAreNormalized),
    ("empty slot and selected slot are persisted", EmptySlotAndSelectionPersist),
    ("writing uses UTF-8 without a BOM and does not leave .tmp", SavedFileIsCleanUtf8),
    ("a failed save keeps the previous main file and removes .tmp", FailedSaveKeepsPreviousFile),
};

var failures = 0;
foreach (var (name, run) in tests)
{
    try
    {
        run();
        Console.WriteLine("PASS  " + name);
    }
    catch (Exception exception)
    {
        failures++;
        Console.WriteLine("FAIL  " + name + Environment.NewLine + exception);
    }
}

try
{
    Directory.Delete(testRoot, recursive: true);
}
catch
{
    // A failed cleanup must not hide test results.
}

Console.WriteLine();
Console.WriteLine(failures == 0 ? $"All {tests.Count} tests passed." : $"{failures} of {tests.Count} tests failed.");
return failures == 0 ? 0 : 1;

string NewTempPath()
{
    var directory = Path.Combine(testRoot, Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(directory);
    return Path.Combine(directory, "RulePresets.json");
}

static RulePresetFile SampleFile()
{
    var file = RulePresetFile.CreateEmpty();
    file.SelectedSlot = 2;
    file.Slots[2] = new RulePresetSlot
    {
        Occupied = true,
        Name = "Speedrun",
        SavedAtUtcUnix = 1_900_000_000,
        Rules =
        {
            new RuleValueEntry { Rule = "Countdown", Value = 90f },
            new RuleValueEntry { Rule = "Wind", Value = 4f },
            new RuleValueEntry { Rule = "HitOtherPlayers", Value = 0f }
        },
        ItemWeights =
        {
            new ItemWeightEntry { Pool = 1, Item = "Landmine", Value = 20.5f },
            new ItemWeightEntry { Pool = 5, Item = "Coffee", Value = 100f }
        }
    };
    file.Slots[7] = new RulePresetSlot
    {
        Occupied = true,
        Name = "White Flag?",
        SavedAtUtcUnix = 1_900_000_001,
        Rules = { new RuleValueEntry { Rule = "WhiteFlag", Value = 1f } }
    };
    return file;
}

void MissingFileReturnsEightEmptySlots()
{
    var path = NewTempPath();
    var warnings = new List<string>();
    var result = new PresetRepository(path, warnings.Add).Load();
    Check(result.Status == PresetLoadStatus.MissingFile, "status");
    Check(result.File.Slots.Count == 8, "slot count");
    Check(result.File.SelectedSlot == 0, "selected slot");
    Check(result.File.Slots.All(s => !s.Occupied), "all slots start empty");
    Check(!File.Exists(path), "Load must not create the config file");
    Check(warnings.Count == 0, "missing file is not an error");
}

void SaveLoadRoundTrip()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    var expected = SampleFile();
    repository.Save(expected);
    var result = repository.Load();
    Check(result.Status == PresetLoadStatus.Loaded, "status");
    Check(result.File.SelectedSlot == 2, "selected slot");
    Check(result.File.Slots.Count == 8, "slot count");
    var slot = result.File.Slots[2];
    Check(slot.Occupied && slot.Rules.Count == 3 && slot.ItemWeights.Count == 2, "slot content");
    Check(slot.Name == "Speedrun", "slot name");
    Check(slot.Rules[0].Rule == "Countdown" && slot.Rules[0].Value == 90f, "first rule");
    Check(slot.ItemWeights[0].Pool == 1 && slot.ItemWeights[0].Item == "Landmine" && slot.ItemWeights[0].Value == 20.5f, "weight");
    Check(result.File.Slots[7].Rules[0].Rule == "WhiteFlag", "second occupied slot");
    Check(result.File.Slots[7].Name == "White Flag?", "second slot name");
    Check(!result.File.Slots[0].Occupied, "other slots remain empty");
}

void SchemaV1PresetsMigrate()
{
    var path = NewTempPath();
    File.WriteAllText(path,
        "{\"SchemaVersion\":1,\"SelectedSlot\":1,\"Slots\":[" +
        "{\"Occupied\":false}," +
        "{\"Occupied\":true,\"SavedAtUtcUnix\":123,\"Rules\":[{\"Rule\":\"Wind\",\"Value\":3.0}]," +
        "\"ItemWeights\":[{\"Pool\":1,\"Item\":\"Landmine\",\"Value\":12.0}]}]}");
    var result = new PresetRepository(path).Load();
    Check(result.Status == PresetLoadStatus.Loaded, "v1 documents remain loadable");
    Check(result.File.SchemaVersion == PresetConstants.CurrentSchemaVersion, "version upgraded in memory");
    Check(result.File.SelectedSlot == 1 && result.File.Slots.Count == 8, "selection and slot shape preserved");
    Check(result.File.Slots[1].Occupied && result.File.Slots[1].Name == string.Empty, "v1 slot defaults to unnamed");
    Check(result.File.Slots[1].Rules.Single().Rule == "Wind" && result.File.Slots[1].Rules.Single().Value == 3f, "v1 rule preserved");
    Check(result.File.Slots[1].ItemWeights.Single().Item == "Landmine", "v1 weight preserved");
    new PresetRepository(path).Save(result.File);
    Check(File.ReadAllText(path).Contains("\"SchemaVersion\": 2", StringComparison.Ordinal), "next save writes v2");
}

void SecondSaveCreatesBackup()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    var file = SampleFile();
    repository.Save(file);
    var first = File.ReadAllText(path);
    file.SelectedSlot = 4;
    repository.Save(file);
    Check(File.Exists(repository.BackupPath), "backup exists");
    Check(File.ReadAllText(repository.BackupPath) == first, "backup is the previous main file");
    Check(repository.Load().File.SelectedSlot == 4, "new main file loaded");
}

void CorruptJsonIsQuarantined()
{
    var path = NewTempPath();
    const string corrupt = "{ this is not valid json";
    File.WriteAllText(path, corrupt, Encoding.UTF8);
    var warnings = new List<string>();
    var repository = new PresetRepository(path, warnings.Add, () => new DateTime(2026, 12, 20, 23, 1, 2, DateTimeKind.Utc));
    var result = repository.Load();
    Check(result.Status == PresetLoadStatus.CorruptFileQuarantined, "status");
    Check(result.File.Slots.Count == 8 && result.File.Slots.All(s => !s.Occupied), "fresh file returned");
    var preserved = path + ".corrupt-20261220T230102000Z";
    Check(File.Exists(preserved), "quarantine file exists");
    Check(File.ReadAllText(preserved) == corrupt, "quarantine preserves original bytes");
    Check(!File.Exists(path), "bad file was moved away");
    Check(warnings.Count >= 2, "warnings explain the quarantine");
}

void CorruptMainRecoversFromBackup()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    var file = SampleFile();
    repository.Save(file);
    file.SelectedSlot = 5;
    repository.Save(file);
    Check(File.Exists(repository.BackupPath), "backup created");
    File.WriteAllText(path, "null");
    var warnings = new List<string>();
    repository = new PresetRepository(path, warnings.Add, () => new DateTime(2026, 12, 20, 23, 1, 2, DateTimeKind.Utc));
    var result = repository.Load();
    Check(result.Status == PresetLoadStatus.RecoveredFromBackup, "status");
    Check(result.File.SelectedSlot == 2, "backup contents restored");
    Check(result.File.Slots[2].Rules[0].Rule == "Countdown", "backup rule restored");
    Check(File.Exists(path + ".corrupt-20261220T230102000Z"), "corrupt main preserved");
    Check(File.Exists(path), "recovered presets are rewritten to the main file");
    var secondLoad = new PresetRepository(path).Load();
    Check(secondLoad.Status == PresetLoadStatus.Loaded && secondLoad.File.SelectedSlot == 2,
        "a subsequent load uses the rewritten main file");
    Check(warnings.Any(w => w.Contains("restored presets", StringComparison.Ordinal)), "warning reports restore");
}

void UnsupportedSchemaIsQuarantined()
{
    var path = NewTempPath();
    File.WriteAllText(path, "{\"SchemaVersion\":999,\"SelectedSlot\":3,\"Slots\":[]}");
    var warnings = new List<string>();
    var repository = new PresetRepository(path, warnings.Add, () => new DateTime(2026, 12, 20, 23, 1, 2, DateTimeKind.Utc));
    var result = repository.Load();
    Check(result.Status == PresetLoadStatus.UnsupportedSchemaQuarantined, "status");
    Check(result.File.SchemaVersion == PresetConstants.CurrentSchemaVersion, "new model uses current schema");
    Check(File.Exists(path + ".unsupported-20261220T230102000Z"), "newer file preserved");
    Check(warnings.Any(w => w.Contains("schema version 999", StringComparison.Ordinal)), "warning mentions version");
}

void MissingMainRecoversFromBackup()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    var file = SampleFile();
    repository.Save(file);
    file.SelectedSlot = 5;
    repository.Save(file);
    var backup = File.ReadAllText(repository.BackupPath);
    File.Delete(path);
    var warnings = new List<string>();
    repository = new PresetRepository(path, warnings.Add);
    var result = repository.Load();
    Check(result.Status == PresetLoadStatus.RecoveredFromBackup, "status");
    Check(result.File.SelectedSlot == 2, "backup selected slot loaded");
    Check(File.Exists(path), "main file restored");
    Check(warnings.Any(w => w.Contains("was missing", StringComparison.Ordinal)), "warning explains missing main");
    Check(new PresetRepository(path).Load().Status == PresetLoadStatus.Loaded, "main is loadable again");
}

void OversizedFileIsRejected()
{
    var path = NewTempPath();
    File.WriteAllBytes(path, new byte[PresetConstants.MaxFileSizeBytes + 1]);
    var warnings = new List<string>();
    var repository = new PresetRepository(path, warnings.Add, () => new DateTime(2026, 12, 20, 23, 1, 2, DateTimeKind.Utc));
    var result = repository.Load();
    Check(result.Status == PresetLoadStatus.CorruptFileQuarantined, "status");
    Check(File.Exists(path + ".corrupt-20261220T230102000Z"), "oversized file quarantined");
    Check(warnings.Any(w => w.Contains("1 MiB", StringComparison.Ordinal)), "warning mentions limit");
}

void NormalizerRepairsUntrustedData()
{
    var file = new RulePresetFile
    {
        SchemaVersion = 0,
        SelectedSlot = 99,
        Slots = new List<RulePresetSlot>
        {
            null,
            new RulePresetSlot
            {
                Occupied = true,
                Name = "  My   <Bad>_Run!!  ",
                Rules = new List<RuleValueEntry>
                {
                    null,
                    new RuleValueEntry { Rule = " ", Value = 2f },
                    new RuleValueEntry { Rule = "Wind", Value = 1f },
                    new RuleValueEntry { Rule = "Wind", Value = 4f },
                    new RuleValueEntry { Rule = "BadNaN", Value = float.NaN },
                    new RuleValueEntry { Rule = " BadInfinity ", Value = float.PositiveInfinity }
                },
                ItemWeights = new List<ItemWeightEntry>
                {
                    null,
                    new ItemWeightEntry { Pool = -1, Item = "Landmine", Value = 1f },
                    new ItemWeightEntry { Pool = 1, Item = " Landmine ", Value = 150f },
                    new ItemWeightEntry { Pool = 1, Item = "Landmine", Value = 25f },
                    new ItemWeightEntry { Pool = 2, Item = "Coffee", Value = -5f }
                }
            },
            new RulePresetSlot { Occupied = true },
            new RulePresetSlot { Occupied = false, Name = "Should Vanish", Rules = { new RuleValueEntry { Rule = "Wind", Value = 4f } } }
        }
    };

    var changed = PresetNormalizer.Normalize(file);
    Check(changed, "normalization reports changes");
    Check(file.SchemaVersion == PresetConstants.CurrentSchemaVersion, "schema repaired");
    Check(file.SelectedSlot == 7, "selected slot clamped");
    Check(file.Slots.Count == 8, "missing slots appended");
    Check(file.Slots[0] != null && !file.Slots[0].Occupied, "null slot replaced");
    var repaired = file.Slots[1];
    Check(repaired.Name == "My Bad_Run!!", "name trimmed, whitespace collapsed, unsupported glyphs removed");
    Check(repaired.Rules.Count == 1 && repaired.Rules[0].Rule == "Wind" && repaired.Rules[0].Value == 4f, "invalid and duplicate rules removed, last wins");
    Check(repaired.ItemWeights.Count == 2, "invalid and duplicate weights removed");
    Check(repaired.ItemWeights[0].Item == "Landmine" && repaired.ItemWeights[0].Value == 25f, "last duplicate weight wins");
    Check(repaired.ItemWeights[1].Item == "Coffee" && repaired.ItemWeights[1].Value == 0f, "negative weight clamped");
    Check(repaired.ItemWeights.All(w => w.Value >= 0f && w.Value <= 100f), "all weights bounded");
    Check(!file.Slots[2].Occupied, "empty occupied slot becomes empty");
    Check(!file.Slots[3].Occupied && file.Slots[3].Rules.Count == 0, "empty slot payload cleared");
    Check(file.Slots[3].Name == string.Empty, "empty slot name cleared");
}

void PresetNamesAreNormalized()
{
    Check(PresetNames.Normalize(null) == string.Empty, "null name");
    Check(PresetNames.Normalize("   ") == string.Empty, "whitespace-only name");
    Check(PresetNames.Normalize("  Team   Rush  ") == "Team Rush", "trim and collapse spaces");
    Check(PresetNames.Normalize("Tee-Time_2 & Co.!!?+") == "Tee-Time_2 & Co.!!?+", "allowed punctuation");
    Check(PresetNames.Normalize("Bad\tName\r\nNext") == "Bad Name Next", "control characters and line breaks become spacing");
    Check(PresetNames.Normalize("Café 🏌 <b>Name</b>") == "Caf bNameb", "unsupported glyphs removed");
    var longName = PresetNames.Normalize(new string('a', 30) + " tail");
    Check(longName.Length == PresetNames.MaxLength && longName.All(c => c == 'a'), "name capped at 24 characters");
}

void EmptySlotAndSelectionPersist()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    var file = RulePresetFile.CreateEmpty();
    file.SelectedSlot = 6;
    repository.Save(file);
    var loaded = repository.Load().File;
    Check(loaded.SelectedSlot == 6, "selected slot persisted");
    Check(loaded.Slots.All(s => !s.Occupied), "all slots still empty");
    Check(loaded.Slots[6].Rules.Count == 0 && loaded.Slots[6].ItemWeights.Count == 0 && loaded.Slots[6].Name == string.Empty, "empty slot has no payload");
}

void SavedFileIsCleanUtf8()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    repository.Save(SampleFile());
    var bytes = File.ReadAllBytes(path);
    Check(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "no UTF-8 BOM");
    var text = Encoding.UTF8.GetString(bytes);
    Check(text.Contains("\"SchemaVersion\": 2", StringComparison.Ordinal), "schema serialized");
    Check(text.Contains("\"Name\": \"Speedrun\"", StringComparison.Ordinal), "name serialized");
    Check(text.Contains("\"Rule\": \"Countdown\"", StringComparison.Ordinal), "rule enum name serialized");
    Check(!File.Exists(path + ".tmp"), "temporary file cleaned up");
    var parsed = Newtonsoft.Json.Linq.JObject.Parse(text);
    Check(parsed["Slots"] is Newtonsoft.Json.Linq.JArray, "stable top-level shape");
}

void FailedSaveKeepsPreviousFile()
{
    var path = NewTempPath();
    var repository = new PresetRepository(path);
    repository.Save(SampleFile());
    var original = File.ReadAllText(path);
    Directory.CreateDirectory(repository.BackupPath);
    var threw = false;
    try
    {
        repository.Save(SampleFile());
    }
    catch (IOException)
    {
        threw = true;
    }

    Check(threw, "the obstructed save reports failure");
    Check(File.ReadAllText(path) == original, "the previous main file is untouched");
    Check(!File.Exists(path + ".tmp"), "the failed save removes its temporary file");
}

static void Check(bool condition, string name)
{
    if (!condition)
    {
        throw new Exception("Check failed: " + name);
    }
}

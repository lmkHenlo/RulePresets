using System;
using System.Collections.Generic;

namespace SbgRulePresets
{
    /// <summary>Constants shared by the store, game adapter, and tests.</summary>
    public static class PresetConstants
    {
        public const int CurrentSchemaVersion = 2;
        public const int SlotCount = 8;
        public const int MaxFileSizeBytes = 1024 * 1024;
        public const string ConfigDirectoryName = "lmkHenlo.SbgRulePresets";
        public const string FileName = "RulePresets.json";
    }

    /// <summary>The complete on-disk rule preset document.</summary>
    public sealed class RulePresetFile
    {
        public int SchemaVersion { get; set; } = PresetConstants.CurrentSchemaVersion;

        public int SelectedSlot { get; set; }

        public List<RulePresetSlot> Slots { get; set; } = new List<RulePresetSlot>();

        public static RulePresetFile CreateEmpty()
        {
            var result = new RulePresetFile();
            for (var i = 0; i < PresetConstants.SlotCount; i++)
            {
                result.Slots.Add(new RulePresetSlot());
            }

            return result;
        }
    }

    /// <summary>A single numbered rule preset.</summary>
    public sealed class RulePresetSlot
    {
        public bool Occupied { get; set; }

        public string Name { get; set; } = string.Empty;

        public long SavedAtUtcUnix { get; set; }

        public List<RuleValueEntry> Rules { get; set; } = new List<RuleValueEntry>();

        public List<ItemWeightEntry> ItemWeights { get; set; } = new List<ItemWeightEntry>();
    }

    /// <summary>A rule name (enum name) and its effective numeric value.</summary>
    public sealed class RuleValueEntry
    {
        public string Rule { get; set; }

        public float Value { get; set; }
    }

    /// <summary>An item-pool probability weight, identified by pool and item enum name.</summary>
    public sealed class ItemWeightEntry
    {
        public int Pool { get; set; }

        public string Item { get; set; }

        public float Value { get; set; }
    }

    public enum PresetLoadStatus
    {
        Loaded,
        MissingFile,
        RecoveredFromBackup,
        CorruptFileQuarantined,
        UnsupportedSchemaQuarantined,
        FileUnreadable
    }

    public sealed class PresetLoadResult
    {
        public RulePresetFile File { get; set; }

        public PresetLoadStatus Status { get; set; }

        public string Message { get; set; } = string.Empty;
    }
}

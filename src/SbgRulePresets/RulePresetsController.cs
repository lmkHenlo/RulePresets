using System;
using System.Collections.Generic;

namespace SbgRulePresets
{
    internal sealed class PresetActionResult
    {
        public bool Success { get; set; }

        public string Message { get; set; }

        public int Skipped { get; set; }
    }

    /// <summary>Coordinates the local store with the active game's rule editor.</summary>
    internal sealed class RulePresetsController
    {
        private readonly PresetRepository _repository;
        private readonly GameRuleBridge _bridge;
        private readonly Action<string> _warn;
        private MatchSetupRules _rules;

        public RulePresetsController(
            RulePresetFile data,
            PresetRepository repository,
            GameRuleBridge bridge,
            Action<string> warn)
        {
            Data = data ?? RulePresetFile.CreateEmpty();
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _bridge = bridge ?? throw new ArgumentNullException(nameof(bridge));
            _warn = warn ?? (_ => { });
        }

        public RulePresetFile Data { get; }

        public int SelectedSlot => Data.SelectedSlot;

        public RulePresetSlot Selected => Data.Slots[Data.SelectedSlot];

        public void Bind(MatchSetupRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public PresetActionResult Select(int slotIndex)
        {
            slotIndex = ClampSlot(slotIndex);
            Data.SelectedSlot = slotIndex;

            try
            {
                _repository.Save(Data);
            }
            catch (Exception exception)
            {
                _warn("Rule Presets: Could not remember the selected slot: " + exception.Message);
            }

            var slot = Data.Slots[slotIndex];
            var slotName = GetDisplayName(slotIndex);
            if (!slot.Occupied)
            {
                return new PresetActionResult { Success = true, Message = "Slot " + (slotIndex + 1) + ": Empty" };
            }

            if (!GameRuleBridge.IsHost(_rules))
            {
                return new PresetActionResult { Success = false, Message = "Only the Host Can Load Presets" };
            }

            try
            {
                var outcome = _bridge.Apply(_rules, slot);
                var message = "Loaded " + slotName;
                if (outcome.Skipped > 0)
                {
                    message += " (" + outcome.Skipped + " Skipped)";
                }

                return new PresetActionResult
                {
                    Success = true,
                    Message = message,
                    Skipped = outcome.Skipped
                };
            }
            catch (Exception exception)
            {
                _warn("Rule Presets: Could not load " + slotName + ": " + exception);
                return new PresetActionResult { Success = false, Message = "Could Not Load Preset " + (slotIndex + 1) };
            }
        }

        public PresetActionResult SaveSelected()
        {
            var slotIndex = ClampSlot(Data.SelectedSlot);
            if (!GameRuleBridge.IsHost(_rules))
            {
                return new PresetActionResult { Success = false, Message = "Only the Host Can Save Presets" };
            }

            var previousSlot = Data.Slots[slotIndex];
            try
            {
                var existingName = previousSlot.Name ?? string.Empty;
                var snapshot = _bridge.Capture(_rules);
                snapshot.Name = existingName;
                Data.Slots[slotIndex] = snapshot;
                _repository.Save(Data);
                return new PresetActionResult { Success = true, Message = "Saved " + GetDisplayName(slotIndex) };
            }
            catch (Exception exception)
            {
                Data.Slots[slotIndex] = previousSlot;
                _warn("Rule Presets: Could not save preset " + (slotIndex + 1) + ": " + exception);
                return new PresetActionResult { Success = false, Message = "Could Not Save Preset" };
            }
        }

        /// <summary>Renames a saved slot. Naming is local metadata and never changes the rules.</summary>
        public PresetActionResult RenameSlot(int slotIndex, string rawName)
        {
            slotIndex = ClampSlot(slotIndex);
            var slot = Data.Slots[slotIndex];
            if (!slot.Occupied)
            {
                return new PresetActionResult { Success = false, Message = "Only a Saved Preset Can Be Renamed" };
            }

            var normalizedName = PresetNames.Normalize(rawName);
            if (string.Equals(slot.Name ?? string.Empty, normalizedName, StringComparison.Ordinal))
            {
                return new PresetActionResult { Success = true, Message = "Name Unchanged" };
            }

            var previousName = slot.Name;
            slot.Name = normalizedName;
            try
            {
                _repository.Save(Data);
            }
            catch (Exception exception)
            {
                slot.Name = previousName;
                _warn("Rule Presets: Could not save the preset name: " + exception);
                return new PresetActionResult { Success = false, Message = "Could Not Save Preset Name" };
            }

            return new PresetActionResult
            {
                Success = true,
                Message = normalizedName.Length == 0 ? "Name Cleared" : "Renamed to " + normalizedName
            };
        }

        /// <summary>Clears only the stored slot; the active Rules page and all other slots stay intact.</summary>
        public PresetActionResult ClearSlot(int slotIndex)
        {
            slotIndex = ClampSlot(slotIndex);
            var previousSlot = Data.Slots[slotIndex];
            if (!previousSlot.Occupied)
            {
                return new PresetActionResult { Success = true, Message = "Slot " + (slotIndex + 1) + ": Empty" };
            }

            Data.Slots[slotIndex] = new RulePresetSlot();
            try
            {
                _repository.Save(Data);
            }
            catch (Exception exception)
            {
                Data.Slots[slotIndex] = previousSlot;
                _warn("Rule Presets: Could not clear preset " + (slotIndex + 1) + ": " + exception);
                return new PresetActionResult { Success = false, Message = "Could Not Clear Preset" };
            }

            return new PresetActionResult { Success = true, Message = "Slot " + (slotIndex + 1) + ": Empty" };
        }

        public string GetName(int slotIndex)
        {
            return Data.Slots[ClampSlot(slotIndex)].Name ?? string.Empty;
        }

        public string GetDisplayName(int slotIndex)
        {
            slotIndex = ClampSlot(slotIndex);
            var name = Data.Slots[slotIndex].Name;
            return string.IsNullOrEmpty(name) ? "Preset " + (slotIndex + 1) : name;
        }

        public string DescribeSelectedSlot()
        {
            var slotIndex = ClampSlot(Data.SelectedSlot);
            var slot = Data.Slots[slotIndex];
            if (!slot.Occupied)
            {
                return "Slot " + (slotIndex + 1) + ": Empty";
            }

            return string.IsNullOrEmpty(slot.Name) ? "Preset " + (slotIndex + 1) + " Saved" : slot.Name;
        }

        public bool IsSlotOccupied(int index)
        {
            return Data.Slots[ClampSlot(index)].Occupied;
        }

        public static int ClampSlot(int slotIndex)
        {
            if (slotIndex < 0)
            {
                return 0;
            }

            return slotIndex >= PresetConstants.SlotCount ? PresetConstants.SlotCount - 1 : slotIndex;
        }
    }
}

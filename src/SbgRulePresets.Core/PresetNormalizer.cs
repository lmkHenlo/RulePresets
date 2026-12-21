using System;
using System.Collections.Generic;

namespace SbgRulePresets
{
    /// <summary>Sanitises untrusted or older JSON before it reaches gameplay code.</summary>
    public static class PresetNormalizer
    {
        public static bool Normalize(RulePresetFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            var changed = false;
            if (file.SchemaVersion != PresetConstants.CurrentSchemaVersion)
            {
                file.SchemaVersion = PresetConstants.CurrentSchemaVersion;
                changed = true;
            }

            if (file.Slots == null)
            {
                file.Slots = new List<RulePresetSlot>();
                changed = true;
            }

            if (file.Slots.Count > PresetConstants.SlotCount)
            {
                file.Slots.RemoveRange(PresetConstants.SlotCount, file.Slots.Count - PresetConstants.SlotCount);
                changed = true;
            }

            while (file.Slots.Count < PresetConstants.SlotCount)
            {
                file.Slots.Add(new RulePresetSlot());
                changed = true;
            }

            var selected = file.SelectedSlot;
            file.SelectedSlot = Clamp(selected, 0, PresetConstants.SlotCount - 1);
            changed |= selected != file.SelectedSlot;

            for (var slotIndex = 0; slotIndex < file.Slots.Count; slotIndex++)
            {
                var slot = file.Slots[slotIndex];
                if (slot == null)
                {
                    file.Slots[slotIndex] = new RulePresetSlot();
                    changed = true;
                    continue;
                }

                changed |= NormalizeSlot(slot);
            }

            return changed;
        }

        public static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool NormalizeSlot(RulePresetSlot slot)
        {
            var changed = false;
            var normalizedName = PresetNames.Normalize(slot.Name);
            if (!string.Equals(normalizedName, slot.Name, StringComparison.Ordinal))
            {
                slot.Name = normalizedName;
                changed = true;
            }

            if (slot.Rules == null)
            {
                slot.Rules = new List<RuleValueEntry>();
                changed = true;
            }

            var rules = new List<RuleValueEntry>();
            var ruleIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var rule in slot.Rules)
            {
                if (rule == null || string.IsNullOrWhiteSpace(rule.Rule) || !IsFinite(rule.Value))
                {
                    changed = true;
                    continue;
                }

                if (ruleIndexes.TryGetValue(rule.Rule, out var existingIndex))
                {
                    rules[existingIndex] = new RuleValueEntry { Rule = rule.Rule, Value = rule.Value };
                    changed = true;
                }
                else
                {
                    ruleIndexes.Add(rule.Rule, rules.Count);
                    rules.Add(rule);
                }
            }

            if (rules.Count != slot.Rules.Count)
            {
                slot.Rules = rules;
                changed = true;
            }
            else
            {
                for (var i = 0; i < rules.Count; i++)
                {
                    if (!ReferenceEquals(rules[i], slot.Rules[i]))
                    {
                        slot.Rules = rules;
                        changed = true;
                        break;
                    }
                }
            }

            if (slot.ItemWeights == null)
            {
                slot.ItemWeights = new List<ItemWeightEntry>();
                changed = true;
            }

            var weights = new List<ItemWeightEntry>();
            var weightIndexes = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var weight in slot.ItemWeights)
            {
                if (weight == null || weight.Pool < 0 || string.IsNullOrWhiteSpace(weight.Item) || !IsFinite(weight.Value))
                {
                    changed = true;
                    continue;
                }

                var trimmedItem = weight.Item.Trim();
                if (trimmedItem != weight.Item)
                {
                    weight.Item = trimmedItem;
                    changed = true;
                }

                var clamped = Clamp(weight.Value, 0f, 100f);
                var key = weight.Pool.ToString() + "|" + weight.Item;
                if (weightIndexes.TryGetValue(key, out var existingIndex))
                {
                    weights[existingIndex] = new ItemWeightEntry { Pool = weight.Pool, Item = trimmedItem, Value = clamped };
                    changed = true;
                }
                else
                {
                    weightIndexes.Add(key, weights.Count);
                    weights.Add(weight);
                }

                if (clamped != weight.Value)
                {
                    weights[weightIndexes[key]].Value = clamped;
                    changed = true;
                }
            }

            if (weights.Count != slot.ItemWeights.Count)
            {
                slot.ItemWeights = weights;
                changed = true;
            }
            else
            {
                for (var i = 0; i < weights.Count; i++)
                {
                    if (!ReferenceEquals(weights[i], slot.ItemWeights[i]))
                    {
                        slot.ItemWeights = weights;
                        changed = true;
                        break;
                    }
                }
            }

            if (slot.Occupied && slot.Rules.Count == 0)
            {
                slot.Occupied = false;
                changed = true;
            }

            if (!slot.Occupied && (slot.SavedAtUtcUnix != 0 || slot.Rules.Count != 0 || slot.ItemWeights.Count != 0 ||
                                   !string.IsNullOrEmpty(slot.Name)))
            {
                slot.SavedAtUtcUnix = 0;
                slot.Name = string.Empty;
                slot.Rules = new List<RuleValueEntry>();
                slot.ItemWeights = new List<ItemWeightEntry>();
                changed = true;
            }
            else if (slot.Occupied && slot.SavedAtUtcUnix < 0)
            {
                slot.SavedAtUtcUnix = 0;
                changed = true;
            }

            return changed;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }
    }
}

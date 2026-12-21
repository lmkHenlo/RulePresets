using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Mirror;
using UnityEngine;

namespace SbgRulePresets
{
    internal sealed class PresetApplyOutcome
    {
        public int RulesApplied { get; set; }

        public int WeightsApplied { get; set; }

        public int Skipped { get; set; }
    }

    /// <summary>
    /// The only code that touches game internals. Values are applied through the same UI option
    /// callbacks the Rules page uses, so the server-side sync dictionaries update normally.
    /// </summary>
    internal sealed class GameRuleBridge
    {
        private static readonly FieldInfo SpawnChanceWeightsField =
            AccessTools.Field(typeof(MatchSetupRules), "spawnChanceWeights");

        private static readonly FieldInfo SliderLookupField =
            AccessTools.Field(typeof(MatchSetupRules), "sliderLookup");

        private static readonly FieldInfo OnOffDropdownLookupField =
            AccessTools.Field(typeof(MatchSetupRules), "onOffDropdownLookup");

        private static readonly FieldInfo ToggleLookupField =
            AccessTools.Field(typeof(MatchSetupRules), "toggleLookup");

        private static readonly FieldInfo DropdownLookupField =
            AccessTools.Field(typeof(MatchSetupRules), "dropdownLookup");

        private static readonly FieldInfo CurrentItemPoolIndexField =
            AccessTools.Field(typeof(MatchSetupRules), "currentItemPoolIndex");

        private static readonly MethodInfo GetValueInternalMethod =
            AccessTools.Method(typeof(MatchSetupRules), "GetValueInternal");

        private static readonly MethodInfo ResetRulesMethod =
            AccessTools.Method(typeof(MatchSetupRules), "ResetRules", new[] { typeof(bool) });

        private static readonly MethodInfo SetSpawnChanceMethod =
            AccessTools.Method(typeof(MatchSetupRules), "SetSpawnChance",
                new[] { typeof(int), typeof(ItemType), typeof(float) });

        private static readonly MethodInfo ServerUpdateSpawnChanceValueMethod =
            AccessTools.Method(typeof(MatchSetupRules), "ServerUpdateSpawnChanceValue");

        private static readonly MethodInfo UpdateCurrentItemPoolMethod =
            AccessTools.Method(typeof(MatchSetupRules), "UpdateCurrentItemPool");

        public GameRuleBridge()
        {
            Require(SpawnChanceWeightsField, "spawnChanceWeights");
            Require(SliderLookupField, "sliderLookup");
            Require(OnOffDropdownLookupField, "onOffDropdownLookup");
            Require(ToggleLookupField, "toggleLookup");
            Require(DropdownLookupField, "dropdownLookup");
            Require(CurrentItemPoolIndexField, "currentItemPoolIndex");
            Require(GetValueInternalMethod, "GetValueInternal");
            Require(ResetRulesMethod, "ResetRules");
            Require(SetSpawnChanceMethod, "SetSpawnChance");
            Require(ServerUpdateSpawnChanceValueMethod, "ServerUpdateSpawnChanceValue");
            Require(UpdateCurrentItemPoolMethod, "UpdateCurrentItemPool");
        }

        public static bool IsHost(MatchSetupRules rules)
        {
            return rules != null && rules.isServer && NetworkServer.active;
        }

        public RulePresetSlot Capture(MatchSetupRules rules)
        {
            var snapshot = new RulePresetSlot
            {
                Occupied = true,
                SavedAtUtcUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            foreach (MatchSetupRules.Rule rule in Enum.GetValues(typeof(MatchSetupRules.Rule)))
            {
                var raw = (float)GetValueInternalMethod.Invoke(rules, new object[] { rule, true });
                snapshot.Rules.Add(new RuleValueEntry { Rule = rule.ToString(), Value = raw });
            }

            var weights = (IDictionary<MatchSetupRules.ItemPoolId, float>)SpawnChanceWeightsField.GetValue(rules);
            if (weights == null)
            {
                throw new InvalidOperationException("The game's item probability dictionary is unavailable.");
            }

            foreach (var pair in weights)
            {
                snapshot.ItemWeights.Add(new ItemWeightEntry
                {
                    Pool = pair.Key.itemPoolIndex,
                    Item = pair.Key.itemType.ToString(),
                    Value = pair.Value
                });
            }

            snapshot.ItemWeights.Sort((left, right) =>
            {
                var pool = left.Pool.CompareTo(right.Pool);
                return pool != 0 ? pool : string.CompareOrdinal(left.Item, right.Item);
            });
            return snapshot;
        }

        public PresetApplyOutcome Apply(MatchSetupRules rules, RulePresetSlot slot)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (!IsHost(rules))
            {
                throw new InvalidOperationException("Only the host can apply rule presets.");
            }

            var outcome = new PresetApplyOutcome();
            rules.SetPreset(MatchSetupRules.Preset.Custom);
            ResetRulesMethod.Invoke(rules, new object[] { true });

            var sliders = (Dictionary<MatchSetupRules.Rule, SliderOption>)SliderLookupField.GetValue(rules);
            var onOffDropdowns = (Dictionary<MatchSetupRules.Rule, DropdownOption>)OnOffDropdownLookupField.GetValue(rules);
            var toggles = (Dictionary<MatchSetupRules.Rule, ToggleOption>)ToggleLookupField.GetValue(rules);
            var dropdowns = (Dictionary<MatchSetupRules.Rule, DropdownOption>)DropdownLookupField.GetValue(rules);

            var orderedRules = new List<RuleValueEntry>(slot.Rules ?? new List<RuleValueEntry>());
            orderedRules.Sort((left, right) =>
            {
                var leftValid = TryParseRule(left == null ? null : left.Rule, out var leftRule);
                var rightValid = TryParseRule(right == null ? null : right.Rule, out var rightRule);
                if (!leftValid || !rightValid)
                {
                    return leftValid.CompareTo(rightValid);
                }

                return ((int)leftRule).CompareTo((int)rightRule);
            });

            foreach (var entry in orderedRules)
            {
                if (entry == null || !TryParseRule(entry.Rule, out var rule) || !PresetNormalizer.IsFinite(entry.Value))
                {
                    outcome.Skipped++;
                    continue;
                }

                try
                {
                    if (sliders != null && sliders.TryGetValue(rule, out var slider))
                    {
                        slider.SetValue(entry.Value);
                        outcome.RulesApplied++;
                    }
                    else if (onOffDropdowns != null && onOffDropdowns.TryGetValue(rule, out var onOff))
                    {
                        onOff.SetValue(entry.Value > 0f ? 0 : 1);
                        outcome.RulesApplied++;
                    }
                    else if (toggles != null && toggles.TryGetValue(rule, out var toggle))
                    {
                        toggle.SetIsOn(entry.Value > 0f);
                        outcome.RulesApplied++;
                    }
                    else if (dropdowns != null && dropdowns.TryGetValue(rule, out var dropdown))
                    {
                        var index = Mathf.Clamp(Mathf.RoundToInt(entry.Value), 0, Math.Max(0, dropdown.OptionsCount - 1));
                        dropdown.SetValue(index);
                        outcome.RulesApplied++;
                    }
                    else
                    {
                        outcome.Skipped++;
                    }
                }
                catch (Exception exception)
                {
                    outcome.Skipped++;
                    Debug.LogWarning("[Rule Presets] Skipped rule " + entry.Rule + ": " + exception.Message);
                }
            }

            ApplyItemWeights(rules, slot.ItemWeights, outcome);
            rules.SetPreset(MatchSetupRules.Preset.Custom);

            var currentPool = (int)CurrentItemPoolIndexField.GetValue(rules);
            UpdateCurrentItemPoolMethod.Invoke(rules, new object[] { currentPool, false });
            return outcome;
        }

        private static void ApplyItemWeights(
            MatchSetupRules rules,
            List<ItemWeightEntry> entries,
            PresetApplyOutcome outcome)
        {
            var weights = (IDictionary<MatchSetupRules.ItemPoolId, float>)SpawnChanceWeightsField.GetValue(rules);
            if (weights == null)
            {
                throw new InvalidOperationException("The game's item probability dictionary is unavailable.");
            }

            var changedPools = new HashSet<MatchSetupRules.ItemPoolId>();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    if (entry == null || entry.Pool < 0 ||
                        !TryParseItem(entry.Item, out var item) || !PresetNormalizer.IsFinite(entry.Value))
                    {
                        outcome.Skipped++;
                        continue;
                    }

                    var id = MatchSetupRules.ItemPoolId.Get(entry.Pool, item);
                    if (!weights.ContainsKey(id))
                    {
                        outcome.Skipped++;
                        continue;
                    }

                    var value = Mathf.Clamp(entry.Value, 0f, 100f);
                    SetSpawnChanceMethod.Invoke(rules, new object[] { entry.Pool, item, value });
                    changedPools.Add(id);
                    outcome.WeightsApplied++;
                }
            }

            foreach (var id in changedPools)
            {
                ServerUpdateSpawnChanceValueMethod.Invoke(rules, new object[] { id });
            }
        }

        private static bool TryParseRule(string value, out MatchSetupRules.Rule rule)
        {
            if (Enum.TryParse(value, ignoreCase: false, out rule))
            {
                return Enum.IsDefined(typeof(MatchSetupRules.Rule), rule);
            }

            rule = default;
            return false;
        }

        private static bool TryParseItem(string value, out ItemType item)
        {
            if (Enum.TryParse(value, ignoreCase: false, out item))
            {
                return Enum.IsDefined(typeof(ItemType), item);
            }

            item = default;
            return false;
        }

        private static void Require(MemberInfo member, string name)
        {
            if (member == null)
            {
                throw new MissingMemberException("Super Battle Golf 1.5.1 game member was not found: " + name);
            }
        }
    }
}

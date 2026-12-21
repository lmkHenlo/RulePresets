using HarmonyLib;

namespace SbgRulePresets
{
    internal static class RulePresetsPatches
    {
        [HarmonyPatch(typeof(MatchSetupRules), nameof(MatchSetupRules.Initialize))]
        internal static class MatchSetupRulesInitializePatch
        {
            [HarmonyPostfix]
            private static void Postfix(MatchSetupRules __instance)
            {
                RulePresetsPlugin.OnRulesInitialized(__instance);
            }
        }
    }
}

using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SbgRulePresets
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("Super Battle Golf.exe")]
    public sealed class RulePresetsPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "lmkHenlo.SbgRulePresets";
        public const string PluginName = "Rule Presets";
        public const string PluginVersion = "1.0.1";

        private Harmony _harmony;
        private RulePresetsController _controller;

        internal static RulePresetsPlugin Instance { get; private set; }

        internal ManualLogSource Log => Logger;

        private void Awake()
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            var filePath = Path.Combine(
                Paths.ConfigPath,
                PresetConstants.ConfigDirectoryName,
                PresetConstants.FileName);
            var repository = new PresetRepository(filePath, message => Logger.LogWarning(message));
            var load = repository.Load();
            LogPresetLoad(load);

            var bridge = new GameRuleBridge();
            _controller = new RulePresetsController(load.File, repository, bridge, message => Logger.LogWarning(message));
            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();
            Logger.LogInfo("Rule Presets " + PluginVersion + " ready. " + DescribeLoad(load));
        }

        private void OnDestroy()
        {
            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
                _harmony = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        internal static void OnRulesInitialized(MatchSetupRules rules)
        {
            var plugin = Instance;
            if (plugin == null || rules == null)
            {
                return;
            }

            try
            {
                if (!SingletonNetworkBehaviour<MatchSetupMenu>.HasInstance)
                {
                    plugin.Logger.LogWarning("Rule Presets: MatchSetupMenu was not available after rule initialization.");
                    return;
                }

                var menu = SingletonNetworkBehaviour<MatchSetupMenu>.Instance;
                if (menu == null || menu.rulesTab == null)
                {
                    plugin.Logger.LogWarning("Rule Presets: the Rules tab was not available for the preset controls.");
                    return;
                }

                plugin._controller.Bind(rules);
                var root = menu.rulesTab.transform;
                var panel = root.GetComponentInChildren<RulePresetsPanel>(includeInactive: true);
                if (panel == null)
                {
                    panel = RulePresetsPanel.Create(root, plugin._controller, plugin.Logger);
                }
                else
                {
                    panel.Refresh(plugin._controller.DescribeSelectedSlot());
                }

                if (panel != null)
                {
                    plugin.Logger.LogInfo("Rule Presets: numbered controls attached to the Rules page (host=" +
                                          GameRuleBridge.IsHost(rules) + ").");
                }
            }
            catch (Exception exception)
            {
                plugin.Logger.LogError("Rule Presets: failed to add the numbered controls to the Rules page: " + exception);
            }
        }

        private void LogPresetLoad(PresetLoadResult load)
        {
            var occupied = 0;
            for (var i = 0; i < load.File.Slots.Count; i++)
            {
                if (load.File.Slots[i].Occupied)
                {
                    occupied++;
                }
            }

            Logger.LogInfo("Rule Presets: " + DescribeLoad(load) + " (" + occupied + "/" + PresetConstants.SlotCount + " slots saved).");
        }

        private static string DescribeLoad(PresetLoadResult load)
        {
            switch (load.Status)
            {
                case PresetLoadStatus.Loaded:
                    return "loaded local presets";
                case PresetLoadStatus.MissingFile:
                    return "no saved presets yet; starting with eight empty slots";
                case PresetLoadStatus.RecoveredFromBackup:
                    return "recovered presets from the backup file";
                case PresetLoadStatus.CorruptFileQuarantined:
                    return "the preset file was unreadable and was quarantined";
                case PresetLoadStatus.UnsupportedSchemaQuarantined:
                    return "the preset file came from a newer schema and was quarantined";
                default:
                    return "the preset file could not be read";
            }
        }
    }
}

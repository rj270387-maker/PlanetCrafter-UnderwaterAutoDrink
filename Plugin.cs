using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;
using UnityEngine;

namespace UnderwaterAutoDrink
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.yourname.planetcrafter.underwaterautodrink";
        public const string PluginName = "Underwater Auto-Drink";
        public const string PluginVersion = "1.0.1";

        internal static ManualLogSource Log;

        public static ConfigEntry<bool> ModEnabled;
        public static ConfigEntry<bool> RequireWaterFilterChip;
        public static ConfigEntry<float> ThirstThresholdPercent;
        public static ConfigEntry<int> DrinkRestoreAmount;
        public static ConfigEntry<float> CheckIntervalSeconds;
        public static ConfigEntry<bool> DebugLogging;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;

            ModEnabled = Config.Bind(
                "General",
                "Enabled",
                true,
                "Enable or disable automatic drinking while underwater.");

            RequireWaterFilterChip = Config.Bind(
                "General",
                "RequireWaterFilterChip",
                true,
                "If true, the Water Filter microchip must be equipped to drink underwater.");

            ThirstThresholdPercent = Config.Bind(
                "General",
                "ThirstThresholdPercent",
                80f,
                new ConfigDescription(
                    "Automatically drink when thirst drops below this percentage (e.g. 80 means drink when water < 80%).",
                    new AcceptableValueRange<float>(5f, 95f)));

            DrinkRestoreAmount = Config.Bind(
                "General",
                "DrinkRestoreAmount",
                25,
                new ConfigDescription(
                    "Amount of thirst restored per automatic sip (vanilla lake drink is usually 25).",
                    new AcceptableValueRange<int>(1, 100)));

            CheckIntervalSeconds = Config.Bind(
                "General",
                "CheckIntervalSeconds",
                1.0f,
                new ConfigDescription(
                    "How often (in seconds) to check underwater status and thirst level.",
                    new AcceptableValueRange<float>(0.2f, 5.0f)));

            DebugLogging = Config.Bind(
                "General",
                "DebugLogging",
                true,
                "Log underwater state and equipped item IDs for troubleshooting.");

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll();

            Log.LogInfo($"{PluginName} v{PluginVersion} loaded.");
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }
    }

    [HarmonyPatch(typeof(PlayerGaugesHandler))]
    internal static class PlayerGaugesHandlerPatch
    {
        private static readonly AccessTools.FieldRef<PlayerGaugesHandler, NetworkVariable<bool>> PlayerIsUnderWaterRef =
            AccessTools.FieldRefAccess<PlayerGaugesHandler, NetworkVariable<bool>>("_playerIsUnderWater");

        private static readonly AccessTools.FieldRef<PlayerGaugesHandler, NetworkVariable<float>> ThirstMaxValueRef =
            AccessTools.FieldRefAccess<PlayerGaugesHandler, NetworkVariable<float>>("_thirstMaxValue");

        private static readonly HashSet<int> StartedHandlers = new HashSet<int>();

        [HarmonyPatch(nameof(PlayerGaugesHandler.StartGaugesConsumption))]
        [HarmonyPostfix]
        private static void StartGaugesConsumption_Postfix(PlayerGaugesHandler __instance)
        {
            if (__instance == null || !__instance.IsOwner)
            {
                return;
            }

            int instanceId = __instance.GetInstanceID();
            if (StartedHandlers.Contains(instanceId))
            {
                return;
            }

            StartedHandlers.Add(instanceId);
            __instance.StartCoroutine(AutoDrinkRoutine(__instance));
        }

        private static IEnumerator AutoDrinkRoutine(PlayerGaugesHandler gauges)
        {
            while (gauges != null)
            {
                float interval = Mathf.Max(0.2f, Plugin.CheckIntervalSeconds.Value);
                yield return new WaitForSeconds(interval);

                if (!Plugin.ModEnabled.Value)
                {
                    continue;
                }

                if (!gauges.IsSpawned || !gauges.IsOwner || gauges.GetPauseConsumption() || gauges.GetPlayerIsDying())
                {
                    continue;
                }

                NetworkVariable<bool> isUnderWaterVar = PlayerIsUnderWaterRef(gauges);
                bool isUnderWater = isUnderWaterVar != null && isUnderWaterVar.Value;

                if (!isUnderWater)
                {
                    continue;
                }

                bool hasFilter = HasWaterFilterEquipped(gauges, out string equippedDebug);

                if (Plugin.DebugLogging.Value)
                {
                    Plugin.Log.LogInfo($"[Check] UnderWater={isUnderWater}, HasFilter={hasFilter}, Thirst={gauges.GetPlayerThirstValue():F1}, Equipped=[{equippedDebug}]");
                }

                if (Plugin.RequireWaterFilterChip.Value && !hasFilter)
                {
                    continue;
                }

                float maxThirst = 100f;
                NetworkVariable<float> maxThirstVar = ThirstMaxValueRef(gauges);
                if (maxThirstVar != null && maxThirstVar.Value > 0.01f)
                {
                    maxThirst = maxThirstVar.Value;
                }

                float currentThirst = gauges.GetPlayerThirstValue();
                float currentPercent = (currentThirst / maxThirst) * 100f;

                if (currentPercent < Plugin.ThirstThresholdPercent.Value && !gauges.IsFullWater(5f))
                {
                    if (Plugin.DebugLogging.Value)
                    {
                        Plugin.Log.LogInfo($"[Drink] Drinking {Plugin.DrinkRestoreAmount.Value} water!");
                    }
                    gauges.Drink(Plugin.DrinkRestoreAmount.Value);
                }
            }

            if (gauges != null)
            {
                StartedHandlers.Remove(gauges.GetInstanceID());
            }
        }

        private static bool HasWaterFilterEquipped(PlayerGaugesHandler gauges, out string equippedIds)
        {
            equippedIds = "";
            PlayerEquipment equipment = gauges.GetComponent<PlayerEquipment>();
            if (equipment == null)
            {
                return false;
            }

            Inventory equipInventory = equipment.GetInventory();
            if (equipInventory == null)
            {
                return false;
            }

            List<string> ids = new List<string>();
            bool found = false;

            foreach (WorldObject obj in equipInventory.GetInsideWorldObjects())
            {
                Group group = obj?.GetGroup();
                if (group == null)
                {
                    continue;
                }

                ids.Add(group.id);

                bool hasWater = group.id.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0;
                bool hasFilter = group.id.IndexOf("Filter", StringComparison.OrdinalIgnoreCase) >= 0;

                if (hasWater && hasFilter)
                {
                    found = true;
                }
            }

            equippedIds = string.Join(", ", ids);
            return found;
        }
    }
}

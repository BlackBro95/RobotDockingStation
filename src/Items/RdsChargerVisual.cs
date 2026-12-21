using System;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Configure the native symbol override system before the building is spawned.
    [HarmonyPatch(typeof(ElectrobankChargerConfig), nameof(ElectrobankChargerConfig.DoPostConfigureComplete))]
    internal static class RdsChargerVisualConfig
    {
        private static void Postfix(GameObject __0)
        {
            var anim = __0.GetComponent<KBatchedAnimController>();
            if (anim != null && __0.GetComponent<SymbolOverrideController>() == null)
                anim.SetupSymbolOverriding();
        }
    }

    internal static class RdsChargerVisual
    {
        private static readonly HashedString Large = new HashedString("electrobank_l");
        private static readonly HashedString Small = new HashedString("electrobank_s");
        private const int Priority = 67;
        private static bool warned;

        internal static void Refresh(ElectrobankCharger.Instance instance)
        {
            if (instance == null) return;
            var controller = instance.GetComponent<SymbolOverrideController>();
            if (controller == null) return;
            try
            {
                var target = instance.targetElectrobank;
                float capacity = target != null ? RdsBatteryCapacity.Model(target.PrefabID()) : 0f;
                if (capacity <= 0f)
                {
                    controller.RemoveSymbolOverride(Large, Priority);
                    controller.RemoveSymbolOverride(Small, Priority);
                    return;
                }
                int model = capacity == 240000f ? 3 : capacity == 180000f ? 2 : 1;
                var asset = Assets.GetAnim("rds_electrobank_" + model + "_empty_kanim");
                var symbol = asset != null ? asset.GetData().build.GetSymbol(Large) : null;
                if (symbol == null)
                {
                    controller.RemoveSymbolOverride(Large, Priority);
                    controller.RemoveSymbolOverride(Small, Priority);
                    return;
                }
                controller.AddSymbolOverride(Large, symbol, Priority);
                controller.AddSymbolOverride(Small, symbol, Priority);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Charger visual: model=" + model);
            }
            catch (Exception e)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogWarning("[RobotDockingStation] Charger visual failed: " + e);
                }
            }
        }
    }

    [HarmonyPatch(typeof(ElectrobankCharger.Instance), nameof(ElectrobankCharger.Instance.QueueElectrobank))]
    internal static class RdsChargerVisualQueue
    {
        private static void Postfix(ElectrobankCharger.Instance __instance) => RdsChargerVisual.Refresh(__instance);
    }

    [HarmonyPatch(typeof(ElectrobankCharger.Instance), nameof(ElectrobankCharger.Instance.DequeueElectrobank))]
    internal static class RdsChargerVisualDequeue
    {
        private static void Postfix(ElectrobankCharger.Instance __instance) => RdsChargerVisual.Refresh(__instance);
    }
}

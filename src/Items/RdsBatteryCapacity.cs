using HarmonyLib;
using UnityEngine;
using System.Reflection;

namespace RobotDockingStation
{
    // IDs are the model identity; no global capacity mutation or extra save fields.
    internal static class RdsBatteryCapacity
    {
        private static readonly FieldInfo VanillaCapacity = AccessTools.Field(typeof(Electrobank), "capacity");
        internal static float Model(Tag id)
        {
            if (id == RdsElectrobank.ChargedId || id == RdsElectrobank.EmptyId) return 120000f;
            if (id == "RDSElectrobank2" || id == "RDSElectrobank2Empty") return 180000f;
            if (id == "RDSElectrobank3" || id == "RDSElectrobank3Empty") return 240000f;
            return 0f;
        }
        internal static float Get(Electrobank bank)
        {
            if (bank == null) return 0f;
            float model = Model(bank.gameObject.PrefabID());
            if (model > 0f) return model;
            return VanillaCapacity != null && VanillaCapacity.IsStatic && VanillaCapacity.FieldType == typeof(float)
                ? (float)VanillaCapacity.GetValue(null) : 0f;
        }
    }

    // Keep the native one-bank threshold semantics (sum of installed charge,
    // compared against a fraction of the active bank). Only advanced RDS banks
    // on FetchDrones change the threshold; no change for other robots/mods.
    [HarmonyPatch(typeof(RobotElectroBankMonitor), nameof(RobotElectroBankMonitor.ChargeDecent))]
    internal static class RdsFlydoChargeDecent
    {
        private static bool Prefix(RobotElectroBankMonitor.Instance smi, ref bool __result)
        {
            if (smi == null || smi.gameObject == null || smi.electrobank == null ||
                smi.electroBankStorage == null) return true;
            float capacity = RdsBatteryCapacity.Model(smi.electrobank.gameObject.PrefabID());
            if (capacity <= 120000f || smi.gameObject.GetComponent<FetchDrone>() == null) return true;
            float charge = 0f;
            foreach (var item in smi.electroBankStorage.items)
            {
                if (item == null) continue;
                var bank = item.GetComponent<Electrobank>();
                if (bank != null) charge += Mathf.Max(0f, bank.Charge);
            }
            __result = charge >= smi.def.lowBatteryWarningPercent * capacity;
            return false;
        }
    }

    // Initialize new instances before their serialized charge is restored.
    // Never refill in OnSpawn, which also runs when loading an existing save.
    [HarmonyPatch(typeof(Electrobank), "OnPrefabInit")]
    internal static class RdsInitialCharge
    {
        private static void Postfix(Electrobank __instance, ref float ___charge)
        {
            float cap = RdsBatteryCapacity.Model(__instance.gameObject.PrefabID());
            if (cap > 120000f) ___charge = cap;
        }
    }

    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.AddPower))]
    internal static class RdsBankAddPower
    {
        private static bool Prefix(Electrobank __instance, float __0, ref float ___charge, ref float __result)
        {
            float cap = RdsBatteryCapacity.Model(__instance.gameObject.PrefabID());
            if (cap <= 0f) return true;
            __result = Mathf.Min(Mathf.Max(0f, __0), Mathf.Max(0f, cap - ___charge));
            ___charge += __result;
            return false;
        }
    }
    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.FullyCharge))]
    internal static class RdsBankFullyCharge
    {
        private static bool Prefix(Electrobank __instance, ref float ___charge)
        {
            float cap = RdsBatteryCapacity.Model(__instance.gameObject.PrefabID());
            if (cap <= 0f) return true;
            ___charge = cap;
            return false;
        }
    }
    [HarmonyPatch(typeof(Electrobank), "get_IsFullyCharged")]
    internal static class RdsBankFullCheck
    {
        private static bool Prefix(Electrobank __instance, ref bool __result)
        {
            float cap = RdsBatteryCapacity.Model(__instance.gameObject.PrefabID());
            if (cap <= 0f) return true;
            __result = __instance.Charge >= cap;
            return false;
        }
    }
    // Keep the native charger's serialized meter in its original 0..120000 range.
    // Only scale time for our models; actual input remains 400 J/s before normalization.
    [HarmonyPatch(typeof(ElectrobankCharger.Instance), nameof(ElectrobankCharger.Instance.ChargeInternal))]
    internal static class RdsChargerProgress
    {
        private static void Prefix(ElectrobankCharger.Instance __0, ref float __1)
        {
            if (__0 == null || __0.targetElectrobank == null) return;
            float cap = RdsBatteryCapacity.Model(__0.targetElectrobank.PrefabID());
            if (cap > 0f && cap != 120000f) __1 *= 120000f / cap;
        }
    }
}

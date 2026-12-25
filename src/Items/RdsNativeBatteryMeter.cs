using System.Runtime.CompilerServices;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace RobotDockingStation
{
    // Vanilla's InternalElectroBank amount describes the active bank, not
    // the sum of the storage. Preserve its delta and the physical bank charge.
    // FetchDroneBaseTrait supplies a native maximum of 120000 J.
    [HarmonyPatch(typeof(RobotElectroBankMonitor.Instance),
        nameof(RobotElectroBankMonitor.Instance.ElectroBankStorageChange))]
    internal static class RdsNativeBatteryMeter
    {
        private const float NativeMaximum = 120000f;
        private sealed class Adjustment
        {
            internal AttributeModifier Modifier;
            internal float Extra;
        }
        private static readonly ConditionalWeakTable<AmountInstance, Adjustment> Adjustments =
            new ConditionalWeakTable<AmountInstance, Adjustment>();

        // The native constructor and storage-change events call this method.
        // No periodic polling, global attribute changes or save fields.
        private static void Postfix(RobotElectroBankMonitor.Instance __instance)
        {
            if (__instance == null || __instance.gameObject == null ||
                __instance.bankAmount == null || __instance.bankAmount.maxAttribute == null ||
                __instance.gameObject.GetComponent<FetchDrone>() == null) return;

            var amount = __instance.bankAmount;
            var bank = __instance.electrobank;
            float model = bank != null ? RdsBatteryCapacity.Model(bank.gameObject.PrefabID()) : 0f;
            float extra = model > NativeMaximum ? model - NativeMaximum : 0f;
            Adjustment adjustment;
            if (Adjustments.TryGetValue(amount, out adjustment))
            {
                if (adjustment.Extra == extra) return;
                amount.maxAttribute.Remove(adjustment.Modifier);
                Adjustments.Remove(amount);
            }
            else if (extra == 0f) return;

            if (extra > 0f)
            {
                // Add only the difference from the native trait. Preserve any
                // unrelated modifiers, including those from optional mods.
                var modifier = new AttributeModifier(amount.maxAttribute.Id, extra,
                    RdsLocalization.Get("battery.meter.active_capacity", "FDS active battery capacity"));
                amount.maxAttribute.Add(modifier);
                Adjustments.Add(amount, new Adjustment { Modifier = modifier, Extra = extra });
            }
            // Read the physical battery, never refill or clamp its charge.
            amount.value = bank != null ? bank.Charge : 0f;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Native battery meter robot=" +
                    __instance.gameObject.GetInstanceID() + " maxJ=" + amount.GetMax() +
                    " activeJ=" + amount.value);
        }
    }
}

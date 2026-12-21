using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    internal static class SuspensionDiagnostics
    {
        private sealed class Sample { internal float Next; }
        private static readonly ConditionalWeakTable<Electrobank, Sample> Samples = new ConditionalWeakTable<Electrobank, Sample>();
        internal static void Log(RobotElectroBankMonitor.Instance smi, string source)
        {
            if (!GlobalOptions.Current.VerboseDiagnostics || smi == null || smi.electrobank == null) return;
            var sample = Samples.GetValue(smi.electrobank, _ => new Sample());
            if (Time.time < sample.Next) return;
            sample.Next = Time.time + 30f;
            Debug.Log("[RobotDockingStation] ECO diagnostic robot=" + smi.gameObject.GetInstanceID() +
                " source=" + source + " actualJ=" + smi.electrobank.Charge.ToString("F2") +
                " meterJ=" + smi.bankAmount.value.ToString("F2"));
        }
    }

    [HarmonyPatch(typeof(RobotElectroBankMonitor), nameof(RobotElectroBankMonitor.ConsumePower))]
    internal static class ParkedBatterySuspension
    {
        private static bool Prefix(RobotElectroBankMonitor.Instance smi, float dt)
        {
            RescueActivity.AwardExperience(smi, dt);
            if (smi == null || smi.electrobank == null || smi.electrobank.Charge <= 0f ||
                !Parking.IsParked(smi.gameObject)) return true;
            SuspensionDiagnostics.Log(smi, "monitor-block");
            smi.bankAmount.value = smi.electrobank.Charge;
            return false;
        }
    }

    // Secondary guard at the actual battery, including callers that inline ConsumePower.
    // Only an installed battery of a currently parked robot qualifies.
    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.RemovePower), new[] { typeof(float), typeof(bool) })]
    internal static class ParkedElectrobankGuard
    {
        private static void Prefix(Electrobank __instance, ref float __0, bool __1)
        {
            if (__instance == null || __0 <= 0f || !__1 || __instance.Charge <= 0f) return;
            var pickup = __instance.GetComponent<Pickupable>();
            var storage = pickup != null ? pickup.storage : null;
            if (storage == null || storage.storageID != GameTags.ChargedPortableBattery ) return;
            var smi = storage.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (smi == null || smi.electrobank != __instance || smi.electroBankStorage != storage) return;
            if (Parking.IsParked(storage.gameObject))
            {
                SuspensionDiagnostics.Log(smi, "battery-guard");
                __0 = 0f;
                return;
            }
            var rate = ActivityPower.Read(smi);
            float original = __0;
            float requested = original * rate.Activity * (1f + rate.Load) * rate.Efficiency;
            __0 = Mathf.Min(__instance.Charge, requested);
            var robot = storage.gameObject.GetComponent<BoosterInstallation>();
            if (robot != null && robot.Alive) robot.RecordEnergyDrain(original, requested, __0);
        }
    }

    // Inspect only the native Flydo asset, once per process. This lets us
    // identify a separate low-battery display symbol before changing it.
    internal static class FlydoVisualDiagnostics
    {
        private static bool reported;
        internal static void Report()
        {
            if (reported) return;
            reported = true;
            try
            {
                var asset = Assets.GetAnim("swoopy_bot_kanim");
                var data = asset == null ? null : asset.GetData();
                if (data == null) return;
                var names = new System.Collections.Generic.List<string>();
                for (int i = 0; i < data.animCount; i++)
                {
                    var anim = data.GetAnim(i);
                    if (anim != null) names.Add(anim.name);
                }
                Debug.Log("[RobotDockingStation] FlydoVisual clips=" + string.Join(",", names));
                var batch = KAnimBatchManager.Instance().GetBatchGroupData(data.animBatchTag);
                if (batch == null) return;
                foreach (string clip in new[] { "dead_battery", "idle_loop", "power_down_pre", "power_down_loop", "power_down_pst", "idle_dead" })
                {
                    var anim = data.GetAnim(clip);
                    if (anim == null) continue;
                    var symbols = new System.Collections.Generic.SortedDictionary<string, System.Collections.Generic.SortedSet<int>>();
                    for (int i = 0; i < anim.numFrames; i++)
                    {
                        if (!anim.TryGetFrame(data.animBatchTag, i, out var frame)) continue;
                        for (int j = 0; j < frame.numElements; j++)
                        {
                            var element = batch.GetFrameElement(frame.firstElementIdx + j);
                            string name = HashCache.Get().Get(element.symbol);
                            if (string.IsNullOrEmpty(name)) name = element.symbol.ToString();
                            if (!symbols.TryGetValue(name, out var frames))
                                symbols.Add(name, frames = new System.Collections.Generic.SortedSet<int>());
                            frames.Add(element.frame);
                        }
                    }
                    var parts = new System.Collections.Generic.List<string>();
                    foreach (var pair in symbols)
                        parts.Add(pair.Key + "=" + string.Join("/", pair.Value));
                    Debug.Log("[RobotDockingStation] FlydoVisual clip=" + clip + " symbols=" + string.Join(";", parts));
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[RobotDockingStation] FlydoVisual diagnostic failed: " + ex.Message);
            }
        }
    }

    [HarmonyPatch(typeof(IdleStates), "PlayIdle")]
    internal static class ParkedIdleAnimation
    {
        private static void Postfix(IdleStates.Instance smi)
        {
            if (!Parking.IsParked(smi) || smi.kac == null) return;
            FlydoVisualDiagnostics.Report();
            Parking.ApplyRestPose(smi);
            if (GlobalOptions.Current.VerboseDiagnostics)
            {
                var monitor = smi.kpid.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
                SuspensionDiagnostics.Log(monitor, "parked-idle");
            }
        }
    }
}

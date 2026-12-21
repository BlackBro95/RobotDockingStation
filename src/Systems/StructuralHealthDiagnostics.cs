using System;
using System.Globalization;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Diagnostic only. Observe native health notifications and explicit HP writes.
    // Never patch AmountInstance.SetValue: the simulator also calls it on workers.
    internal static class StructuralHealthDiagnostics
    {
        private sealed class Snapshot { internal float Hp; }
        private static readonly ConditionalWeakTable<Health, Snapshot> History = new ConditionalWeakTable<Health, Snapshot>();
        internal static bool Enabled => GlobalOptions.Current.VerboseDiagnostics;
        internal static bool IsRobot(Health health) => health != null && health.GetComponent<FetchDrone>() != null && health.GetAmountInstance != null;
        private static string Number(float value) => value.ToString("F3", CultureInfo.InvariantCulture);
        internal static void Baseline(Health health)
        {
            if (!Enabled || !IsRobot(health)) return;
            try
            {
                var snapshot = History.GetValue(health, _ => new Snapshot());
                snapshot.Hp = health.hitPoints;
                Debug.Log("[RobotDockingStation] StructuralHealth baseline robot=" + health.gameObject.GetInstanceID() + " hp=" + Number(snapshot.Hp) + " maxHP=" + Number(health.maxHitPoints));
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] StructuralHealth diagnostic: " + ex.Message); }
        }
        internal static void Observe(Health health, float? previous, string channel, float? reportedDelta)
        {
            if (!Enabled || !IsRobot(health)) return;
            try
            {
                float now = health.hitPoints;
                bool known = History.TryGetValue(health, out var snapshot);
                float before = previous ?? (known ? snapshot.Hp : now);
                if (!known) snapshot = History.GetValue(health, _ => new Snapshot());
                snapshot.Hp = now;
                if (before == now && (known || previous.HasValue || !reportedDelta.HasValue || reportedDelta.Value == 0f)) return;
                var go = health.gameObject;
                var primary = go.GetComponent<PrimaryElement>();
                var chore = go.GetComponent<ChoreDriver>()?.GetCurrentChore();
                int cell = Grid.PosToCell(go);
                string material = primary != null && primary.Element != null ? primary.Element.tag.ToString() : "unknown";
                string temperature = primary != null ? Number(primary.Temperature - 273.15f) : "unknown";
                Debug.Log("[RobotDockingStation] StructuralHealth change robot=" + go.GetInstanceID() +
                    " channel=" + channel + " before=" + (known || previous.HasValue ? Number(before) : "unknown") +
                    " after=" + Number(now) + " delta=" + (known || previous.HasValue ? Number(now - before) : "unknown") +
                    " reportedDelta=" + (reportedDelta.HasValue ? Number(reportedDelta.Value) : "n/a") +
                    " maxHP=" + Number(health.maxHitPoints) + " material=" + material + " temperatureC=" + temperature +
                    " cell=" + cell + " substantialLiquid=" + (Grid.IsValidCell(cell) && Grid.IsSubstantialLiquid(cell)) +
                    " chore=" + (chore == null ? "none" : chore.GetType().Name) +
                    " stack=" + new System.Diagnostics.StackTrace(1, false).ToString().Replace("\r", "").Replace("\n", " | "));
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] StructuralHealth diagnostic: " + ex.Message); }
        }
    }

    [HarmonyPatch(typeof(Health), "OnSpawn")]
    internal static class StructuralHealthSpawnPatch
    {
        // GlobalOptions is loaded before PatchAll; changing it requires a restart.
        private static bool Prepare() => StructuralHealthDiagnostics.Enabled;
        private static void Postfix(Health __instance) => StructuralHealthDiagnostics.Baseline(__instance);
    }

    [HarmonyPatch(typeof(Health), "hitPoints", MethodType.Setter)]
    internal static class StructuralHealthWritePatch
    {
        // GlobalOptions is loaded before PatchAll; changing it requires a restart.
        private static bool Prepare() => StructuralHealthDiagnostics.Enabled;
        private static void Prefix(Health __instance, out float? __state)
        {
            __state = StructuralHealthDiagnostics.Enabled && StructuralHealthDiagnostics.IsRobot(__instance) ? (float?)__instance.hitPoints : null;
        }
        private static void Postfix(Health __instance, float? __state)
        {
            if (__state.HasValue) StructuralHealthDiagnostics.Observe(__instance, __state, "HPWrite", null);
        }
    }

    [HarmonyPatch(typeof(Health), nameof(Health.OnHealthChanged))]
    internal static class StructuralHealthNotificationPatch
    {
        // GlobalOptions is loaded before PatchAll; changing it requires a restart.
        private static bool Prepare() => StructuralHealthDiagnostics.Enabled;
        private static void Prefix(Health __instance, float __0)
        {
            StructuralHealthDiagnostics.Observe(__instance, null, "HealthChanged", __0);
        }
    }
}

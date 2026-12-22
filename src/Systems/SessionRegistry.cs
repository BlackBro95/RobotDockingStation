using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Only managed RDS runtime ownership. No gameplay operations, native
    // object destruction, scheduler cancellation, serialized data or forced GC.
    internal static class SessionRegistry
    {
        internal static int Forget<T>(HashSet<T> set, bool all) where T : UnityEngine.Object
        {
            if (!all) return set.RemoveWhere(item => (UnityEngine.Object)item == null);
            int count = set.Count;
            set.Clear();
            return count;
        }

        internal static int ForgetKeys<T, TValue>(Dictionary<T, TValue> map, bool all) where T : UnityEngine.Object
        {
            if (all)
            {
                int count = map.Count;
                map.Clear();
                return count;
            }
            var expired = new List<T>();
            foreach (var key in map.Keys)
                if ((UnityEngine.Object)key == null) expired.Add(key);
            foreach (var key in expired) map.Remove(key);
            return expired.Count;
        }

        private static void ForgetRuntime(bool all, string reason)
        {
            int removed = Parking.ForgetSession(all);
            foreach (var dock in DockingStation.All)
                if (!ReferenceEquals(dock, null) && (all || dock == null))
                    dock.Reservations.Clear();
            removed += all ? DockingStation.All.Count : DockingStation.All.RemoveAll(dock => dock == null);
            if (all) DockingStation.All.Clear();
            removed += Forget(BoosterInstallation.Live, all);
            removed += FlydoBatteryPolicy.ForgetSession(all);
            removed += RescueDetection.ForgetSession(all);
            removed += Forget(LocalBatteryRequests.Pending, all);
            removed += AquaticNavigation.ForgetSession(all);
            removed += AquaticProbeReady.ForgetSession(all);
            removed += FleetMenu.ForgetSession(all);
            removed += DockAnimationPreview.ForgetSession(all);
            if (!ReferenceEquals(GlobalBatteryPolicy.Current, null) && (all || GlobalBatteryPolicy.Current == null))
            {
                GlobalBatteryPolicy.Current = null;
                removed++;
            }
            // Slot count, not number of distinct objects or released bytes.
            if (removed != 0 || PerformanceProbe.CompletedWindow >= 0)
                Debug.Log("[RobotDockingStation] SaveLifecycle SessionCleanup reason=" + reason + " registry_slots_removed=" + removed);
        }

        internal static void PruneAtSaveSpawn() => TryForget(false, "save_spawn_prune");
        internal static void EndGame() => TryForget(true, "game_cleanup");

        private static void TryForget(bool all, string reason)
        {
            try
            {
                ForgetRuntime(all, reason);
                if (all) LifecycleProbe.Boundary("game_cleanup_after");
            }
            catch (Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] SaveLifecycle SessionCleanup failed reason=" + reason + " " + error);
            }
        }
    }

    // KMonoBehaviour skips ordinary OnCleanUp during scene transitions.
    // Native Game.DestroyInstances is reached independently by Game.OnDestroy.
    // Wait until the native async path prober and scheduler have been torn down.
    [HarmonyPatch(typeof(Game), "DestroyInstances")]
    internal static class EndGameRegistryPatch
    {
        private static bool Prepare()
        {
            if (AccessTools.Method(typeof(Game), "DestroyInstances") != null) return true;
            Debug.LogWarning("[RobotDockingStation] SaveLifecycle native game cleanup unavailable; save-spawn pruning remains active");
            return false;
        }

        private static void Prefix(Game __instance, out bool __state)
        {
            var current = Game.Instance;
            __state = ReferenceEquals(current, null) || ReferenceEquals(current, __instance) || current == null;
        }

        private static void Postfix(bool __state)
        {
            // The native method can execute twice. Cleanup is idempotent.
            if (__state && Game.Instance == null) SessionRegistry.EndGame();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Klei.AI;
using Newtonsoft.Json;
using UnityEngine;

namespace RobotDockingStation
{
    // Explicit, opt-in checkpoint at native manual save request. No game-side
    // mutation, no extra saves, no new periodic sampling, no retained entities.
    internal static class PersistenceProbe
    {
        private static int sequence;

        internal static string TagName(Tag tag) => tag.IsValid ? tag.ToString() : null;
        internal static string[] Tags(IEnumerable<Tag> tags) => tags == null ? null :
            tags.Select(TagName).OrderBy(t => t, StringComparer.Ordinal).ToArray();

        internal static object[] StorageItems(Storage storage)
        {
            if (storage == null || storage.items == null) return null;
            var result = new List<object>();
            foreach (var item in storage.items)
            {
                if (item == null) continue;
                var element = item.GetComponent<PrimaryElement>();
                var bank = item.GetComponent<Electrobank>();
                result.Add(new
                {
                    tag = TagName(item.PrefabID()),
                    massKg = element == null ? (float?)null : element.Mass,
                    charge = bank == null ? (float?)null : bank.Charge,
                    rechargeable = bank == null ? (bool?)null : bank.rechargeable
                });
            }
            return result.ToArray();
        }

        private static void Write(int checkpoint, string kind, object state)
        {
            Debug.Log("[RobotDockingStation] RDSIntegrity checkpoint=" + checkpoint +
                " session=" + LifecycleProbe.Session + " kind=" + kind + " data=" +
                JsonConvert.SerializeObject(state, Formatting.None));
        }

        internal static void Capture(string filename)
        {
            if (PerformanceProbe.CompletedWindow < 0 || Game.Instance == null) return;
            int checkpoint = ++sequence;
            try
            {
                // Do not log the full home-directory path.
                Write(checkpoint, "begin", new { save = System.IO.Path.GetFileName(filename), reason = "manual_save_request" });
                var policy = GlobalBatteryPolicy.Current;
                Write(checkpoint, "global", new { policy = policy == null ? null : policy.IntegrityState() });
                int robots = 0, docks = 0;
                foreach (var robot in BoosterInstallation.Live)
                {
                    if (robot == null || !robot.Alive) continue;
                    var go = robot.gameObject;
                    var health = robot.GetComponent<Health>();
                    var policyComponent = robot.GetComponent<FlydoBatteryPolicy>();
                    var rescue = robot.GetComponent<RescueDetection>();
                    var monitor = go.GetSMI<RobotElectroBankMonitor.Instance>();
                    Write(checkpoint, "robot", new
                    {
                        world = go.GetMyWorldId(),
                        name = (string)go.GetProperName(),
                        hp = health == null ? (float?)null : health.hitPoints,
                        maxHp = health == null ? (float?)null : health.maxHitPoints,
                        state = robot.IntegrityState(),
                        batteryPolicy = policyComponent == null ? null : policyComponent.IntegrityState(),
                        batteries = StorageItems(monitor == null ? null : monitor.electroBankStorage),
                        rescue = rescue == null ? null : rescue.IntegrityState()
                    });
                    robots++;
                }
                foreach (var dock in DockingStation.All)
                {
                    if (dock == null) continue;
                    var reserve = dock.GetComponent<BatteryReserve>();
                    var supply = dock.GetComponent<BatteryReplacement>();
                    Storage staged = null;
                    foreach (var storage in dock.GetComponents<Storage>())
                        if (storage != null && storage.storageID == DockBoosterStorage.Id) { staged = storage; break; }
                    Write(checkpoint, "dock", new
                    {
                        world = dock.gameObject.GetMyWorldId(), cell = dock.Cell,
                        chargeLimit = dock.ChargeLimitPercent,
                        reserveEnabled = reserve == null ? (bool?)null : reserve.ReserveEnabled,
                        preventiveEnabled = supply == null ? (bool?)null : supply.PreventiveEnabled,
                        reserve = StorageItems(reserve == null ? null : reserve.Inventory),
                        staged = StorageItems(staged)
                    });
                    docks++;
                }
                Write(checkpoint, "end", new { robots, docks });
            }
            catch (Exception error)
            {
                // Audit failure must not interfere with the actual native save.
                Debug.LogWarning("[RobotDockingStation] RDSIntegrity checkpoint=" + checkpoint +
                    " session=" + LifecycleProbe.Session + " kind=failed " + error);
            }
        }
    }

    [HarmonyPatch(typeof(SaveLoader), "Save", new Type[] { typeof(string), typeof(bool), typeof(bool) })]
    internal static class PersistenceSavePatch
    {
        private static bool Prepare()
        {
            bool available = AccessTools.Method(typeof(SaveLoader), "Save",
                new[] { typeof(string), typeof(bool), typeof(bool) }) != null;
            if (!available)
                Debug.LogWarning("[RobotDockingStation] RDSIntegrity native manual save checkpoint unavailable");
            // Options require restart; do not attach a diagnostic-only save
            // interceptor in ordinary play. Preserve the ABI warning above.
            return available && GlobalOptions.Current.PerformanceDiagnostics;
        }

        // Native signature verified in Douglas's A071 SaveLoader.cs.
        // Snapshot is a save REQUEST, not proof the file was written.
        private static void Prefix(string __0, bool __1)
        {
            if (!__1) PersistenceProbe.Capture(__0);
        }
    }
}

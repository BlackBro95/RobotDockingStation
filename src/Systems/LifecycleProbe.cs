using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace RobotDockingStation
{
    // Read-only diagnostic snapshots on existing Unity simulation/UI/save
    // callbacks. Never inspect Unity objects in the profiler's worker scopes.
    internal static class LifecycleProbe
    {
        private static int lastWindow = -1;
        private static int session;
        private static bool failed;

        internal static int Session => session;

        internal static void Observe()
        {
            int window = PerformanceProbe.CompletedWindow;
            if (window < 0 || window == lastWindow || failed) return;
            lastWindow = window;
            Report("sim_window", window);
        }

        internal static void SaveSpawn()
        {
            if (PerformanceProbe.CompletedWindow < 0) return;
            session++;
            lastWindow = -1;
            Boundary("save_spawn");
        }

        internal static void Boundary(string reason)
        {
            int window = PerformanceProbe.CompletedWindow;
            if (window >= 0 && !failed) Report(reason, window);
        }

        internal static void AppendRegistry<T>(StringBuilder output, string name,
            ICollection<T> items) where T : UnityEngine.Object
        {
            int missing = 0;
            foreach (var item in items)
                if ((UnityEngine.Object)item == null) missing++;
            output.Append(' ').Append(name).Append('=').Append(items.Count);
            output.Append(' ').Append(name).Append("_missing=").Append(missing);
        }

        private static void Report(string reason, int window)
        {
            try
            {
                var output = new StringBuilder(768);
                output.Append("[RobotDockingStation] RDSLife session=").Append(session)
                    .Append(" window=").Append(window).Append(" reason=").Append(reason)
                    .Append(" heap_bytes=").Append(GC.GetTotalMemory(false))
                    .Append(" gc0=").Append(GC.CollectionCount(0));
                AppendRegistry(output, "robots", BoosterInstallation.Live);
                AppendRegistry(output, "docks", DockingStation.All);
                AppendRegistry(output, "battery_pending", LocalBatteryRequests.Pending);
                FlydoBatteryPolicy.AppendLifecycle(output);
                RescueDetection.AppendLifecycle(output);
                AppendRegistry(output, "aquatic_pending", AquaticNavigation.Pending);
                AppendRegistry(output, "aquatic_original", AquaticNavigation.OriginalGrids.Keys);
                AquaticProbeReady.AppendLifecycle(output);
                Parking.AppendLifecycle(output);
                int dockReservations = 0, proxies = 0, hidden = 0;
                foreach (var dock in DockingStation.All)
                {
                    if (dock == null) continue;
                    dockReservations += dock.Reservations.Count;
                    var visual = dock.GetComponent<MaintenanceVisual>();
                    if (visual == null) continue;
                    if (visual.HasRuntimeProxy) proxies++;
                    if (visual.OwnsHiddenSource) hidden++;
                }
                output.Append(" dock_reservations=").Append(dockReservations)
                    .Append(" maintenance_proxies=").Append(proxies)
                    .Append(" hidden_sources=").Append(hidden)
                    .Append(" policy_alive=").Append(GlobalBatteryPolicy.Current != null ? 1 : 0);
                FleetMenu.AppendLifecycle(output);
                Debug.Log(output.ToString());
            }
            catch (Exception error)
            {
                failed = true;
                Debug.LogWarning("[RobotDockingStation] RDSLife disabled after snapshot failure: " + error);
            }
        }
    }
}

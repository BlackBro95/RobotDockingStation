using System;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace RobotDockingStation
{
    // A03: optional inclusive timing and managed allocations on the calling thread.
    internal enum PerfMetric
    {
        FleetSelection, FleetRefresh, FleetCore, FleetSignature, FleetRebuild,
        FleetRows, FleetTelemetry, FleetTree, FleetBoosters, CanvasUpdate,
        Stock, HasDock, ReachableDock, Reachable, RepairDockCost, DockTarget,
        FindDock, ServePending, MaintenanceTick, DockServiceTick, EcoTick,
        BatteryReserveTick, BatteryReplacementTick, BatterySearch, RescueTick,
        RescueSearch, ArmVisual, ServicePose, ConsoleGesture, FleetListBuild, FleetListReuse, FleetTreeReuse, FleetTreeBind,
        SkillClickSealing, SkillClickOther, SkillLearnSealing, SkillLearnOther,
        AquaticRequest, AquaticLockWait, AquaticHandover, AquaticResetCells, AquaticWake,
        StockInstalledSet, StockItemScan, StockPendingCount,
        BatteryReserveReconcile, BatteryReserveScan, BatteryReplacementScan,
        BatterySupply, BatteryTopUp, BatteryPolicyAllowed, BatteryPolicyCompatible, BatteryPolicyEffective,
        EcoChargePass, EcoVisualTick,
        EcoSpaceScan, ServiceBayScan, DockReservationPrune, LocalServiceReach,
        RescueRemoteInspect, RescueWorkerScan, HospitalAirAssign, HospitalAirReach,
        HospitalRoute, EvacuationEvaluate, EvacuationNativePath,
        FlydoPolicyTick, DockPolicyTick, FlydoPolicyChanged, DockPolicyChanged,
        RescuePoll, MaintenanceIdle, MaintenanceActive, ServiceReconcile,
        EcoEmptyTick, EcoReservedTick, EcoDemandScan,
        ArmVisible, ArmNotVisible, ServicePoseVisible, ServicePoseNotVisible,
        ConsoleVisible, ConsoleNotVisible, EcoVisualVisible, EcoVisualNotVisible,
        EcoLoopCallback, EcoLoopWriteVisible, EcoLoopWriteNotVisible,
        ParkingVisualRefresh, MaintenanceVisualVerify, PipeVisualRefresh, EcoPilotRefresh,
        MaintenanceVisualBegin, MaintenanceVisualEnd, Count
    }

    internal static class PerformanceProbe
    {
        private struct Aggregate
        {
            internal long Calls, Total, Max, AllocationCalls, AllocationTotal, AllocationMax;
        }

        // Each metric has a separate bucket for selection and non-selection.
        private static readonly Aggregate[] samples = new Aggregate[(int)PerfMetric.Count * 2];
        private static readonly object gate = new object();
        private static readonly string[] names = Enum.GetNames(typeof(PerfMetric));
        private static volatile bool enabled;
        private static long windowStart;
        private static int windowId;
        internal static int CompletedWindow => enabled ? System.Threading.Volatile.Read(ref windowId) : -1;
        // Discovered at runtime: older Mono/.NET implementations may not expose
        // this API. Never substitute heap size for per-thread allocated bytes.
        private static Func<long> allocationCounter;
        private static bool gcAvailable = true;
        private static long gcHeapStart;
        private static int gc0Start, gc1Start, gc2Start;
        private static bool gcWindowStarted;
        [ThreadStatic] private static int depth;
        [ThreadStatic] private static int selectionDepth;

        internal static void Configure(bool active)
        {
            enabled = active;
            allocationCounter = null;
            if (!active) return;
            try
            {
                var method = typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread", BindingFlags.Public | BindingFlags.Static,
                    null, Type.EmptyTypes, null);
                if (method != null && method.ReturnType == typeof(long))
                {
                    var reader = (Func<long>)Delegate.CreateDelegate(typeof(Func<long>), method);
                    // Reject runtimes exposing a stub/counter that never advances.
                    // One small calibration object at startup; no forced GC.
                    long before = reader();
                    var calibration = new byte[4096];
                    long after = reader();
                    GC.KeepAlive(calibration);
                    if (before >= 0 && after > before) allocationCounter = reader;
                }
            }
            catch (Exception error)
            {
                allocationCounter = null;
                UnityEngine.Debug.LogWarning("[RobotDockingStation] RDSPerf allocation counter unavailable: " + error.Message);
            }
            UnityEngine.Debug.Log("[RobotDockingStation] RDSPerf enabled 1.0.3 interval=60s units=ms inclusive=true alloc_thread=" +
                (allocationCounter != null ? "available" : "unavailable"));
        }

        // Disabled path: one flag read and a default value type; no timestamp,
        // allocation, lock, formatting, or callback.
        internal static Scope Begin(PerfMetric metric)
        {
            if (!enabled) return default(Scope);
            return new Scope(metric);
        }

        // Native visibility is a diagnostic classification only; it may reflect
        // broad chunks or an Always policy rather than exact on-screen pixels.
        // Do not query Unity or add a timestamp when diagnostics are disabled.
        internal static Scope BeginVisual(KBatchedAnimController controller, PerfMetric visible, PerfMetric notVisible)
        {
            if (!enabled || controller == null) return default(Scope);
            return new Scope(controller.IsVisible() ? visible : notVisible);
        }

        private static bool MeasureAllocation(PerfMetric metric)
        {
            switch (metric)
            {
                case PerfMetric.Stock:
                case PerfMetric.StockInstalledSet:
                case PerfMetric.StockItemScan:
                case PerfMetric.StockPendingCount:
                case PerfMetric.BatteryReserveTick:
                case PerfMetric.BatteryReserveReconcile:
                case PerfMetric.BatteryReserveScan:
                case PerfMetric.BatteryReplacementTick:
                case PerfMetric.BatteryReplacementScan:
                case PerfMetric.BatterySupply:
                case PerfMetric.BatteryTopUp:
                case PerfMetric.BatterySearch:
                case PerfMetric.BatteryPolicyAllowed:
                case PerfMetric.BatteryPolicyCompatible:
                case PerfMetric.BatteryPolicyEffective:
                case PerfMetric.EcoTick:
                case PerfMetric.EcoChargePass:
                case PerfMetric.EcoVisualTick:
                case PerfMetric.MaintenanceTick:
                case PerfMetric.DockServiceTick:
                    return true;
                default:
                    return false;
            }
        }

        private static long ReadAllocation()
        {
            var reader = allocationCounter;
            if (reader == null) return -1;
            try { return reader(); }
            catch (Exception error)
            {
                allocationCounter = null;
                UnityEngine.Debug.LogWarning("[RobotDockingStation] RDSPerf allocation counter disabled: " + error.Message);
                return -1;
            }
        }

        // GC heap estimate and collections are process-wide, not attributable
        // to the mod; capture only at window boundaries, never force a GC.
        private static void StartGcWindow()
        {
            if (!gcAvailable) return;
            try
            {
                gcHeapStart = GC.GetTotalMemory(false);
                gc0Start = GC.CollectionCount(0);
                gc1Start = GC.MaxGeneration >= 1 ? GC.CollectionCount(1) : 0;
                gc2Start = GC.MaxGeneration >= 2 ? GC.CollectionCount(2) : 0;
                gcWindowStarted = true;
            }
            catch (Exception error)
            {
                gcAvailable = false;
                gcWindowStarted = false;
                UnityEngine.Debug.LogWarning("[RobotDockingStation] RDSPerf GC window unavailable: " + error.Message);
            }
        }

        private static void AppendGcWindow(StringBuilder output, int id)
        {
            if (!gcAvailable || !gcWindowStarted) return;
            try
            {
                long heap = GC.GetTotalMemory(false);
                int g0 = GC.CollectionCount(0), g1 = GC.MaxGeneration >= 1 ? GC.CollectionCount(1) : 0;
                int g2 = GC.MaxGeneration >= 2 ? GC.CollectionCount(2) : 0;
                output.AppendFormat(CultureInfo.InvariantCulture,
                    "\n[RobotDockingStation] RDSPerf window={0} gc_scope=process heap_start_bytes={1} heap_end_bytes={2} gen0_collections={3} gen1_collections={4} gen2_collections={5} max_generation={6}",
                    id, gcHeapStart, heap, g0-gc0Start, g1-gc1Start, g2-gc2Start, GC.MaxGeneration);
                gcHeapStart = heap;
                gc0Start = g0; gc1Start = g1; gc2Start = g2;
            }
            catch (Exception error)
            {
                gcAvailable = false;
                gcWindowStarted = false;
                UnityEngine.Debug.LogWarning("[RobotDockingStation] RDSPerf GC window unavailable: " + error.Message);
            }
        }

        internal readonly struct Scope : IDisposable
        {
            private readonly long start, allocatedStart;
            private readonly int bucket;
            private readonly bool active, selection;

            internal Scope(PerfMetric metric)
            {
                active = true;
                selection = metric == PerfMetric.FleetSelection;
                if (selection) selectionDepth++;
                depth++;
                bucket = (int)metric * 2 + (selectionDepth > 0 ? 1 : 0);
                allocatedStart = allocationCounter != null && MeasureAllocation(metric) ? ReadAllocation() : -1;
                start = Stopwatch.GetTimestamp();
            }

            public void Dispose()
            {
                if (!active) return;
                long end = Stopwatch.GetTimestamp();
                if (selection) selectionDepth--;
                depth--;
                if (!enabled) return;
                try
                {
                    long allocatedEnd = allocatedStart >= 0 ? ReadAllocation() : -1;
                    long allocation = allocatedEnd >= allocatedStart && allocatedStart >= 0 ? allocatedEnd - allocatedStart : -1;
                    Complete(bucket, start, end, depth == 0, allocation);
                }
                catch (Exception error)
                {
                    // A profiler failure must not change gameplay or repeat per call.
                    enabled = false;
                    UnityEngine.Debug.LogWarning("[RobotDockingStation] RDSPerf disabled after diagnostic failure: " + error);
                }
            }
        }

        private static void Complete(int bucket, long start, long end, bool outermost, long allocation)
        {
            string report = null;
            lock (gate)
            {
                if (!enabled) return;
                if (windowStart == 0)
                {
                    windowStart = start;
                    StartGcWindow();
                }
                long elapsed = Math.Max(0L, end - start);
                ref Aggregate stat = ref samples[bucket];
                stat.Calls++;
                stat.Total += elapsed;
                if (elapsed > stat.Max) stat.Max = elapsed;
                if (allocation >= 0)
                {
                    stat.AllocationCalls++;
                    stat.AllocationTotal += allocation;
                    if (allocation > stat.AllocationMax) stat.AllocationMax = allocation;
                }

                // No new timer or per-frame loop: emit on completion of an
                // existing outer measured call, once >=60 real seconds elapsed.
                if (outermost && end - windowStart >= Stopwatch.Frequency * 60L)
                {
                    double scale = 1000.0 / Stopwatch.Frequency;
                    int id = ++windowId;
                    var output = new StringBuilder(4096);
                    output.AppendFormat(CultureInfo.InvariantCulture,
                        "[RobotDockingStation] RDSPerf window={0} seconds={1:F3} inclusive=true",
                        id, (end - windowStart) / (double)Stopwatch.Frequency);
                    for (int i = 0; i < samples.Length; i++)
                    {
                        var sample = samples[i];
                        if (sample.Calls == 0) continue;
                        output.AppendFormat(CultureInfo.InvariantCulture,
                            "\n[RobotDockingStation] RDSPerf window={0} method={1} context={2} calls={3} total_ms={4:F3} avg_ms={5:F4} max_ms={6:F3}",
                            id, names[i / 2], i % 2 == 1 ? "selection" : "other",
                            sample.Calls, sample.Total * scale, sample.Total * scale / sample.Calls, sample.Max * scale);
                        if (sample.AllocationCalls > 0)
                            output.AppendFormat(CultureInfo.InvariantCulture,
                                " alloc_calls={0} alloc_total_bytes={1} alloc_avg_bytes={2:F1} alloc_max_bytes={3}",
                                sample.AllocationCalls, sample.AllocationTotal, sample.AllocationTotal / (double)sample.AllocationCalls, sample.AllocationMax);
                    }
                    AppendGcWindow(output,id);
                    Array.Clear(samples, 0, samples.Length);
                    windowStart = end;
                    report = output.ToString();
                }
            }
            if (report != null) UnityEngine.Debug.Log(report);
        }

        // Preserve the exact native Canvas call; measure only explicit forces.
        internal static void ForceCanvasUpdate()
        {
            using (Begin(PerfMetric.CanvasUpdate))
                UnityEngine.Canvas.ForceUpdateCanvases();
        }
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    [HarmonyPatch(typeof(DrowningMonitor), "OnSpawn")]
    internal static class RestoreSealingBeforeDrowning
    {
        private static void Prefix(DrowningMonitor __instance)
        {
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot != null) robot.ApplySealingProtection(__instance);
        }
    }

    internal static class AquaticNavigation
    {
        internal const string GridName = "RDS_AmphibiousFlyer1x1";
        internal const string NativeName = "RobotFlyerGrid1x1";
        internal const float InitialSpeedFactor = 0.25f;
        internal static float SpeedFactor(BoosterInstallation robot) =>
            robot == null || !robot.HasSkill(10) ? 1f :
            !robot.HasSkill(12) ? InitialSpeedFactor : robot.HasSkill(13) ? 1f : 0.60f;
        internal static bool TryGetWetMovement(Navigator nav, NavGrid.Transition transition, out BoosterInstallation robot)
        {
            robot = null;
            if (nav == null || !transition.isLooping || (transition.x == 0 && transition.y == 0)) return false;
            if (nav.GetComponent<FetchDrone>() == null) return false;
            robot = nav.GetComponent<BoosterInstallation>();
            if (robot == null || !robot.HasSkill(10)) return false;
            int from = Grid.PosToCell(nav);
            if (!Grid.IsValidCell(from)) return false;
            int to = Grid.OffsetCell(from, transition.x, transition.y);
            if (!Grid.IsValidCell(to)) return false;
            return Grid.IsSubstantialLiquid(from) || Grid.IsSubstantialLiquid(to);
        }

        internal static MethodInfo FlyingValidatorUpdate()
        {
            var type = AccessTools.TypeByName("GameNavGrids+FlyingValidator");
            return type == null ? null : AccessTools.Method(type, "UpdateCell", new[] { typeof(int), typeof(NavTable), typeof(CellOffset[]) });
        }
        internal static bool ExternalNavigation()
        {
            var method = FlyingValidatorUpdate();
            var patches = method == null ? null : Harmony.GetPatchInfo(method);
            return patches != null && patches.Prefixes.Any(p => p.PatchMethod?.DeclaringType?.FullName == "FlydoEnhanced.FlydoLiquidNavigationPatch");
        }
        internal static bool Active(Navigator nav) => nav != null && nav.NavGrid != null && nav.NavGrid.id == GridName;
        internal static readonly HashSet<Navigator> Pending = new HashSet<Navigator>();
        internal static readonly Dictionary<Navigator, NavGrid> OriginalGrids = new Dictionary<Navigator, NavGrid>();
        internal static int ForgetSession(bool all) =>
            SessionRegistry.Forget(Pending, all) + SessionRegistry.ForgetKeys(OriginalGrids, all);
        internal static void CancelPending(Navigator nav) { if (!ReferenceEquals(nav, null)) Pending.Remove(nav); }
        internal static void ReportRequest(BoosterInstallation robot)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.AquaticRequest);
            var nav = robot.GetComponent<Navigator>();
            if (nav == null || Active(nav)) return;
            bool external = ExternalNavigation();
            if (!external && !Pending.Add(nav)) return;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Environmental navigation robot=" + robot.gameObject.GetInstanceID() +
                (external ? " mode=external-preserved" : " mode=queued-live"));
        }
        internal static void Forget(Navigator nav)
        {
            // Unity fake-null still identifies the managed dictionary key.
            if (ReferenceEquals(nav, null)) return;
            Pending.Remove(nav);
            OriginalGrids.Remove(nav);
        }

    }

    // The native manager uses lock(this) in NextTask, WorkCompleted and TickFrame.
    // Keep that same lock through the native tick and the one-time handover, so
    // a queued old-grid order cannot be picked up between completion and switching.
    [HarmonyPatch(typeof(AsyncPathProber.Manager), "TickFrame")]
    internal static class ApplyAquaticNavigationLive
    {
        private static readonly FieldInfo Navigators = AccessTools.Field(typeof(AsyncPathProber.Manager), "navigators");
        private static readonly FieldInfo WorkQueue = AccessTools.Field(typeof(AsyncPathProber.Manager), "workQueue");
        private static void Prefix(AsyncPathProber.Manager __instance, out bool __state)
        {
            __state = AquaticNavigation.Pending.Count != 0;
            if (__state)
                using (PerformanceProbe.Begin(PerfMetric.AquaticLockWait))
                    Monitor.Enter(__instance);
        }
        private static void Postfix(AsyncPathProber.Manager __instance, bool __state)
        {
            if (!__state) return;
            var registered = Navigators?.GetValue(__instance) as Dictionary<Navigator, int>;
            var queue = WorkQueue?.GetValue(__instance) as List<AsyncPathProber.WorkOrder>;
            if (registered == null || queue == null)
            {
                Debug.LogWarning("[RobotDockingStation] Environmental live navigation manager fields unavailable");
                foreach (var nav in AquaticNavigation.Pending.ToArray())
                    if (nav != null)
                    {
                        var robot = nav.GetComponent<BoosterInstallation>();
                        if (robot != null && robot.ResetAwaitingNavigation) robot.AbortResetNavigation(true);
                    }
                AquaticNavigation.Pending.Clear();
                return;
            }
            foreach (var nav in AquaticNavigation.Pending.ToArray())
            {
                if (ReferenceEquals(nav, null)) { AquaticNavigation.Pending.Remove(nav); continue; }
                if (nav == null)
                {
                    AquaticNavigation.Forget(nav);
                    AquaticProbeReady.Forget(nav);
                    continue;
                }
                if (!registered.TryGetValue(nav, out int state)) continue;
                if (state == -1) continue; // worker still owns an old-grid request
                AquaticNavigation.Pending.Remove(nav);
                var robot = nav.GetComponent<BoosterInstallation>();
                if (robot == null || !robot.Alive) continue;
                bool reversing = robot.ResetAwaitingNavigation;
                if (reversing && !robot.CanFinishResetNavigation)
                {
                    robot.AbortResetNavigation(false);
                    continue;
                }
                if (reversing && !AquaticNavigation.Active(nav))
                {
                    robot.CommitSkillReset();
                    continue;
                }
                if (!reversing && (!robot.HasSkill(10) || AquaticNavigation.Active(nav))) continue;
                try
                {
                    using var perfScope = PerformanceProbe.Begin(PerfMetric.AquaticHandover);
                    NavGrid grid;
                    if (reversing)
                    {
                        if (!AquaticNavigation.OriginalGrids.TryGetValue(nav, out grid) || grid == null)
                            grid = Pathfinding.Instance.GetNavGrid(AquaticNavigation.NativeName);
                    }
                    else grid = Pathfinding.Instance.GetNavGrid(AquaticNavigation.GridName);
                    var setter = AccessTools.PropertySetter(typeof(Navigator), "NavGrid");
                    if (grid == null || setter == null || !grid.ValidNavTypes.SequenceEqual(nav.NavGrid.ValidNavTypes))
                        throw new InvalidOperationException("Aquatic grid unavailable or incompatible");
                    for (int i = queue.Count - 1; i >= 0; --i)
                    {
                        if (queue[i].navigator != nav) continue;
                        queue[i].abilities.RecycleClone();
                        queue.RemoveAt(i);
                    }
                    if (nav.IsMoving()) nav.Stop(false, false);
                    if (!reversing) AquaticNavigation.OriginalGrids[nav] = nav.NavGrid;
                    setter.Invoke(nav, new object[] { grid });
                    nav.SetCurrentNavType(NavType.Hover);
                    using (PerformanceProbe.Begin(PerfMetric.AquaticResetCells))
                        nav.PathGrid.ResetProberCells();
                    registered[nav] = 10000; // native novel-prober priority
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] Environmental navigation robot=" + robot.gameObject.GetInstanceID() +
                        (reversing ? " mode=reset-native grid=" : " mode=live-active grid=") + grid.id + " abilities=" + nav.GetCurrentAbilities().GetType().FullName);
                    if (reversing)
                    {
                        AquaticNavigation.OriginalGrids.Remove(nav);
                        AquaticProbeReady.ExpectNative(nav);
                        robot.CommitSkillReset();
                    }
                }
                catch (Exception error)
                {
                    Debug.LogWarning("[RobotDockingStation] Environmental live navigation unavailable: " + error);
                    if (reversing)
                    {
                        robot.AbortResetNavigation(true);
                        // If the grid changed before a later operation failed, restore the still-learned skill.
                        if (robot.HasSkill(10) && !AquaticNavigation.Active(nav)) AquaticNavigation.ReportRequest(robot);
                    }
                }
            }
        }
        private static Exception Finalizer(AsyncPathProber.Manager __instance, bool __state, Exception __exception)
        {
            if (__state) Monitor.Exit(__instance);
            return __exception;
        }
    }

    // Wake task selection again after the first fresh native async result.
    [HarmonyPatch(typeof(Navigator), "TakeResult")]
    internal static class AquaticProbeReady
    {
        private static readonly HashSet<Navigator> Reported = new HashSet<Navigator>();
        private static readonly HashSet<Navigator> NativeWake = new HashSet<Navigator>();
        internal static int ForgetSession(bool all) =>
            SessionRegistry.Forget(Reported, all) + SessionRegistry.Forget(NativeWake, all);
        internal static void AppendLifecycle(System.Text.StringBuilder output)
        {
            LifecycleProbe.AppendRegistry(output, "aquatic_reported", Reported);
            LifecycleProbe.AppendRegistry(output, "aquatic_native_wake", NativeWake);
        }
        internal static void ExpectNative(Navigator nav) { Reported.Remove(nav); NativeWake.Add(nav); }
        internal static void Forget(Navigator nav) { if (ReferenceEquals(nav, null)) return; Reported.Remove(nav); NativeWake.Remove(nav); }
        private static void Postfix(Navigator __instance)
        {
            if (!AquaticNavigation.Active(__instance) && NativeWake.Remove(__instance))
            {
                __instance.GetComponent<BoosterInstallation>()?.WakeEnvironmentalChoreSearch();
                return;
            }
            if (!AquaticNavigation.Active(__instance) || !Reported.Add(__instance)) return;
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null) return;
            robot.WakeEnvironmentalChoreSearch();
            // The reachability scan is diagnostic only; never gate the chore wake-up.
            if (!GlobalOptions.Current.VerboseDiagnostics) return;
            int wet = 0;
            int example = -1;
            foreach (int cell in __instance.occupiedCells)
            {
                if (!Grid.IsValidCell(cell) || !Grid.IsSubstantialLiquid(cell) || !__instance.CanReach(cell)) continue;
                wet++;
                if (example == -1) example = cell;
            }
            Debug.Log("[RobotDockingStation] Environmental probe ready robot=" + robot.gameObject.GetInstanceID() +
                " grid=" + __instance.NavGrid.id + " wetReachable=" + wet + " exampleCell=" + example +
                " abilities=" + __instance.GetCurrentAbilities().GetType().FullName);
        }
    }

    // Register through the native factory during world initialization, not during a running path probe.
    [HarmonyPatch]
    internal static class RegisterAquaticGrid
    {
        private static MethodBase TargetMethod() => AccessTools.Constructor(typeof(GameNavGrids), new[] { typeof(Pathfinding) });
        private static void Postfix(GameNavGrids __instance, Pathfinding __0)
        {
            if (AquaticNavigation.ExternalNavigation()) return;
            try
            {
                var factory = AccessTools.Method(typeof(GameNavGrids), "CreateFlyerNavigation", new[] { typeof(Pathfinding), typeof(string), typeof(CellOffset[]), typeof(bool) });
                if (factory == null) throw new MissingMethodException("CreateFlyerNavigation");
                factory.Invoke(__instance, new object[] { __0, AquaticNavigation.GridName, new[] { CellOffset.none }, true });
                Debug.Log("[RobotDockingStation] Environmental grid registered id=" + AquaticNavigation.GridName);
            }
            catch (Exception error) { Debug.LogWarning("[RobotDockingStation] Environmental grid unavailable: " + error); }
        }
    }

    // The vanilla factory budgets for mutually restricted Hover/Swim cells.
    // Our grid can expose both sets of links. Reserve space before the native
    // constructor allocates Links and its pathfinding scratch pad.
    [HarmonyPatch]
    internal static class AquaticGridLinkCapacity
    {
        private static MethodBase TargetMethod() => AccessTools.Constructor(typeof(NavGrid), new[] {
            typeof(string), typeof(NavGrid.Transition[]), typeof(NavGrid.NavTypeData[]),
            typeof(CellOffset[]), typeof(NavTableValidator[]), typeof(int), typeof(int), typeof(int)
        });
        private static void Prefix(string __0, NavGrid.Transition[] __1, ref int __7)
        {
            if (__0 != AquaticNavigation.GridName || __1 == null) return;
            int previous = __7;
            __7 = Math.Max(__7, __1.Length + 4);
            Debug.Log("[RobotDockingStation] Environmental grid capacity id=" + __0 +
                " transitions=" + __1.Length + " previous=" + (previous + 1) +
                " maxLinksPerCell=" + (__7 + 1));
        }
    }

    [HarmonyPatch]
    internal static class AquaticCellValidation
    {
        private sealed class Validator : NavTableValidator
        {
            internal void Validate(int cell, NavTable table, CellOffset[] offsets)
            {
                table.SetValid(cell, NavType.Hover, Grid.IsWorldValidCell(Grid.CellAbove(cell)) && IsClear(cell, offsets, true));
            }
        }
        private static readonly Validator validator = new Validator();
        private static MethodBase TargetMethod() => AquaticNavigation.FlyingValidatorUpdate();
        private static bool Prefix(int cell, NavTable nav_table, CellOffset[] bounding_offsets)
        {
            if (nav_table.NavGridId != AquaticNavigation.GridName) return true;
            validator.Validate(cell, nav_table, bounding_offsets);
            return false;
        }
    }

    // Hover animations and locomotion are retained in liquids only on the exclusive grid.
    [HarmonyPatch(typeof(SubmergedMonitor.Instance), "IsSubmerged")]
    internal static class AquaticSubmergedState
    {
        private static void Postfix(SubmergedMonitor.Instance __instance, ref bool __result)
        {
            if (AquaticNavigation.Active(__instance.GetComponent<Navigator>())) __result = false;
        }
    }

    [HarmonyPatch(typeof(DrowningMonitor), "IsCellSafe")]
    internal static class AquaticDrowningState
    {
        private static void Postfix(DrowningMonitor __instance, int cell, ref bool __result)
        {
            if (Grid.IsValidCell(cell) && AquaticNavigation.Active(__instance.GetComponent<Navigator>())) __result = true;
        }
    }

    // Only the technical workables already supported by RDS are restricted.
    // Logistics and both medical chores remain under their existing native rules.
    internal static class AquaticWorkPermission
    {
        internal static bool Restricted(Workable work) => work is Diggable || work is Constructable ||
            work is Deconstructable || work is Demolishable || work is Moppable ||
            work is EmptyConduitWorkable || work is BoosterServiceWorkable;

        internal const float AmphibiousWorkFactor = 0.5f;
        internal static bool CanWorkSubmerged(BoosterInstallation robot) => robot != null && robot.HasSkill(10) && robot.HasSkill(14);

        internal static bool Wet(int cell) => Grid.IsValidCell(cell) && Grid.IsSubstantialLiquid(cell);

        // Shared condition for the actual work tick and read-only fleet telemetry.
        internal static bool IsSubmergedTechnicalWork(StandardWorker worker, Workable work, BoosterInstallation robot)
        {
            return worker != null && Restricted(work) && CanWorkSubmerged(robot) && Wet(Grid.PosToCell(worker));
        }

        internal static float WorkFactor(BoosterInstallation robot, bool submerged) =>
            submerged && !(CanWorkSubmerged(robot) && robot.HasSkill(11)) ? AmphibiousWorkFactor : 1f;

        internal static float WorkMultiplier(BoosterInstallation robot, bool submerged) =>
            robot.IndustrialWorkMultiplier * WorkFactor(robot, submerged);

        internal static Workable Target(Chore chore)
        {
            var go = chore?.gameObject;
            if (go == null) return null;
            if (chore is WorkChore<Diggable>) return go.GetComponent<Diggable>();
            if (chore is WorkChore<Constructable>) return go.GetComponent<Constructable>();
            if (chore is WorkChore<Deconstructable>) return go.GetComponent<Deconstructable>();
            if (chore is WorkChore<Demolishable>) return go.GetComponent<Demolishable>();
            if (chore is WorkChore<Moppable>) return go.GetComponent<Moppable>();
            if (chore is WorkChore<EmptyConduitWorkable>) return go.GetComponent<EmptyConduitWorkable>();
            if (chore is WorkChore<BoosterServiceWorkable>) return go.GetComponent<BoosterServiceWorkable>();
            return null;
        }

        internal static bool HasDryReachableApproach(Workable work, Navigator nav)
        {
            int cell = work.GetCell();
            if (!Grid.IsValidCell(cell)) return false;
            int current = Grid.PosToCell(nav);
            foreach (var offset in work.GetOffsets(cell))
            {
                int approach = Grid.OffsetCell(cell, offset);
                if (!Grid.IsValidCell(approach) || Wet(approach)) continue;
                if (approach == current || nav.CanReach(approach)) return true;
            }
            return false;
        }

        internal static bool IsWorkDestination(Workable work, KMonoBehaviour target)
        {
            if (work == null || target == null) return false;
            int cell = work.GetCell();
            return Grid.IsValidCell(cell) && Grid.PosToCell(target) == cell;
        }
    }

    // ChooseChore runs after native collection and sorting, on the main thread.
    // Use the live Workable offsets, including extensions from other mods.
    [HarmonyPatch(typeof(ChoreConsumer), "ChooseChore")]
    internal static class AquaticTechnicalSelection
    {
        private static void Prefix(ChoreConsumer __instance, List<Chore.Precondition.Context> succeeded_contexts)
        {
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null || __instance.GetComponent<FetchDrone>() == null || AquaticWorkPermission.CanWorkSubmerged(robot)) return;
            var nav = __instance.GetComponent<Navigator>();
            if (nav == null) return;
            succeeded_contexts.RemoveAll(context =>
            {
                var work = AquaticWorkPermission.Target(context.chore);
                return work != null && !AquaticWorkPermission.HasDryReachableApproach(work, nav);
            });
        }
    }

    // Filter only the actual destination of an active technical Flydo chore.
    // The native GoTo copies the supplied list to its own destination buffer.
    // Never mutate the Workable's shared offset tracker or global reach tables.
    [HarmonyPatch(typeof(Navigator), nameof(Navigator.GoTo), new[] { typeof(KMonoBehaviour), typeof(IReadOnlyList<CellOffset>), typeof(NavTactic) })]
    internal static class AquaticTechnicalDestination
    {
        private static void Prefix(Navigator __instance, KMonoBehaviour __0, ref IReadOnlyList<CellOffset> __1)
        {
            if (__1 == null || __instance.GetComponent<FetchDrone>() == null) return;
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null || AquaticWorkPermission.CanWorkSubmerged(robot)) return;
            var driver = __instance.GetComponent<ChoreDriver>();
            var work = AquaticWorkPermission.Target(driver == null ? null : driver.GetCurrentChore());
            if (!AquaticWorkPermission.IsWorkDestination(work, __0)) return;
            int root = Grid.PosToCell(__0);
            List<CellOffset> dry = null;
            for (int i = 0; i < __1.Count; i++)
            {
                int cell = Grid.OffsetCell(root, __1[i]);
                if (!Grid.IsValidCell(cell) || AquaticWorkPermission.Wet(cell))
                {
                    if (dry == null)
                    {
                        dry = new List<CellOffset>(__1.Count);
                        for (int j = 0; j < i; j++) dry.Add(__1[j]);
                    }
                }
                else if (dry != null) dry.Add(__1[i]);
            }
            if (dry == null) return;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Environmental dry work route robot=" + __instance.gameObject.GetInstanceID() +
                    " target=" + root + " nativeOffsets=" + __1.Count + " dryOffsets=" + dry.Count);
            __1 = dry;
        }
    }

    // A flood can arrive after selection, or the native navigator may choose a
    // wet approach even when a dry one exists. Abort before any work tick or XP.
    [HarmonyPatch(typeof(StandardWorker), nameof(WorkerBase.Work), new[] { typeof(float) })]
    internal static class AquaticTechnicalWorkGuard
    {
        [HarmonyPriority(Priority.First)]
        private static bool Prefix(StandardWorker __instance, ref WorkerBase.WorkResult __result)
        {
            if (!__instance.IsFetchDrone() || __instance.GetState() != WorkerBase.State.Working) return true;
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null) return true;
            var work = __instance.GetWorkable();
            if (!AquaticWorkPermission.Restricted(work)) return true;
            if (!AquaticWorkPermission.Wet(Grid.PosToCell(__instance)) ||
                AquaticWorkPermission.CanWorkSubmerged(robot)) return true;
            __instance.StopWork();
            __result = WorkerBase.WorkResult.Failed;
            return false;
        }
    }

}

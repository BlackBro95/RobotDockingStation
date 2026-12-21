using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // One-shot recovery only after a solid cell is detected; no simulation tick.
    internal sealed class TileEscape : KMonoBehaviour
    {
        private sealed class Clearance : NavTableValidator
        {
            private static readonly CellOffset[] Offset = { new CellOffset(0, 0) };
            internal bool Open(int cell) => IsClear(cell, Offset, true);
        }
        private static readonly Clearance Validator = new Clearance();
        private static readonly MethodInfo ClearReservation = AccessTools.Method(typeof(Navigator), "ClearReservedCell");
        private static readonly MethodInfo RefreshEntombed = AccessTools.Method(typeof(EntombVulnerable), "CheckEntombed");
        private const int Limit = 100;
        private SchedulerHandle pending;
        private Action<object> callback;
        private bool externalOwner;
        private bool cleaningUp;
        private static bool reportedFailure;
        private int[] queue;
        private HashSet<int> visited;
        private KPrefabID identity;

        protected override void OnSpawn()
        {
            base.OnSpawn();
            identity = GetComponent<KPrefabID>();
            var external = AccessTools.TypeByName("FlydoEnhanced.FlydoTileEscape");
            externalOwner = external != null && GetComponent(external) != null;
            Request();
        }
        protected override void OnCleanUp()
        {
            cleaningUp = true;
            try
            {
                if (pending.IsValid) pending.ClearScheduler();
            }
            catch (Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] Tile escape cleanup fallback: " + error);
            }
            finally
            {
                pending = default(SchedulerHandle);
                callback = null;
                identity = null;
                base.OnCleanUp();
            }
        }
        private bool Trapped(out int cell)
        {
            cell = Grid.InvalidCell;
            if (cleaningUp || externalOwner || identity == null || identity.HasTag(GameTags.Dead) ||
                identity.HasTag(GameTags.Stored) || identity.HasTag(GameTags.Creatures.Die)) return false;
            cell = Grid.PosToCell(this);
            return Grid.IsWorldValidCell(cell) && Grid.Solid[cell] &&
                Grid.Element[cell].hardness != byte.MaxValue &&
                (Grid.BuildMasks[cell] & Grid.BuildFlags.Door) == 0;
        }
        internal void Request()
        {
            if (cleaningUp || pending.IsValid || GameScheduler.Instance == null || !Trapped(out _)) return;
            if (callback == null) callback = _ => Recover();
            pending = GameScheduler.Instance.Schedule("RDS tile escape", 0.2f, callback);
        }
        private static int Neighbor(int cell, int direction)
        {
            int width = Grid.WidthInCells;
            switch (direction)
            {
                case 0: return cell + width;
                case 1: return cell - width;
                case 2: return cell % width == 0 ? -1 : cell - 1;
                default: return cell % width == width - 1 ? -1 : cell + 1;
            }
        }
        private static bool Open(int cell, byte world)
        {
            return Grid.IsWorldValidCell(cell) && Grid.WorldIdx[cell] == world &&
                !Grid.Solid[cell] && !Grid.IsNavigatableLiquid(cell) &&
                (Grid.BuildMasks[cell] & (Grid.BuildFlags.DupeImpassable | Grid.BuildFlags.Door)) == 0 &&
                Validator.Open(cell);
        }
        private int FindExit(int origin)
        {
            if (queue == null) { queue = new int[Limit]; visited = new HashSet<int>(); }
            byte world = Grid.WorldIdx[origin];
            int best = Grid.InvalidCell, bestScore = 0;
            for (int direction = 0; direction < 4; direction++)
            {
                int candidate = Neighbor(origin, direction);
                if (!Open(candidate, world)) continue;
                visited.Clear();
                visited.Add(origin);
                visited.Add(candidate);
                queue[0] = candidate;
                int count = 1;
                for (int head = 0; head < count && count < Limit; head++)
                    for (int d = 0; d < 4 && count < Limit; d++)
                    {
                        int next = Neighbor(queue[head], d);
                        if (!visited.Contains(next) && Open(next, world))
                        { visited.Add(next); queue[count++] = next; }
                    }
                if (count > bestScore) { best = candidate; bestScore = count; }
                if (count == Limit) break;
            }
            return best;
        }
        private void Recover()
        {
            pending = default(SchedulerHandle);
            try
            {
                if (cleaningUp || this == null || !Trapped(out int origin) || ClearReservation == null || RefreshEntombed == null) return;
                var nav = GetComponent<Navigator>();
                if (nav == null || nav.NavGrid == null || nav.smi == null || !nav.IsValidNavType(NavType.Hover)) return;
                int exit = FindExit(origin);
                if (!Open(exit, Grid.WorldIdx[origin])) return;
                // Interrupt any stale job/path before moving, but never alter its physical output.
                var driver = GetComponent<ChoreDriver>();
                if (driver != null && !identity.HasTag(GameTags.Idle)) driver.StopChore();
                nav.Stop();
                if (!Trapped(out int current) || current != origin || !Open(exit, Grid.WorldIdx[origin])) return;
                Parking.ReleaseRobot(gameObject);
                ClearReservation.Invoke(nav, null);
                transform.SetPosition(Grid.CellToPosCBC(exit, nav.sceneLayer));
                nav.SetCurrentNavType(NavType.Hover);
                nav.BoxingTrigger(915392638, exit);
                var entombed = GetComponent<EntombVulnerable>();
                if (entombed != null) RefreshEntombed.Invoke(entombed, null);
                nav.UpdateProbe(true);
                var consumer = GetComponent<ChoreConsumer>();
                if (consumer != null) consumer.choreRulesChanged?.Invoke();
                Debug.Log("[RobotDockingStation] Tile escape robot=" + gameObject.GetInstanceID() + " from=" + origin + " to=" + exit);
            }
            catch (Exception ex)
            {
                if (!reportedFailure) { reportedFailure = true; Debug.LogWarning("[RobotDockingStation] Tile escape failed: " + ex); }
            }
        }
    }
    [HarmonyPatch(typeof(EntombVulnerable), "CheckEntombed")]
    internal static class EscapeOnEntombed
    {
        private static void Postfix(EntombVulnerable __instance)
        {
            if (__instance.GetEntombed) __instance.GetComponent<TileEscape>()?.Request();
        }
    }
    [HarmonyPatch(typeof(Constructable), "FinishConstruction")]
    internal static class EscapeAfterConstruction
    {
        private static void Postfix(WorkerBase workerForGameplayEvent)
        {
            if (workerForGameplayEvent != null) workerForGameplayEvent.GetComponent<TileEscape>()?.Request();
        }
    }
}

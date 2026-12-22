using System.Collections.Generic;
using UnityEngine;
using KSerialization;

namespace RobotDockingStation
{
    // Native relocation orders only; no remote battery transfer.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class RescueDetection : KMonoBehaviour, ISim200ms
    {
        private enum State { Unknown, Powered, WaitingForNativeState, Excluded, Local, Remote, NoDock }
        private static readonly HashSet<RescueDetection> Live = new HashSet<RescueDetection>();
        private State state;
        private float elapsed;
        private float remoteWait;
        [Serialize] private Ref<Storage> rescueProxy;
        [Serialize] private Ref<Pickupable> reservedBattery;
        [Serialize] private int rescueCell = -1;
        [Serialize] private float orderAge;
        [Serialize] private float cooldown;
        private static float OrderTimeout => GlobalOptions.Current.RescueTimeout;
        private static float RetryCooldown => GlobalOptions.Current.RescueRetry;

        // Reference presence only; do not resolve or mutate native Ref<T>
        // ownership during the save diagnostic.
        internal object IntegrityState() => new
        {
            rescueCell, orderAge, cooldown,
            hasProxyRef = rescueProxy != null, hasBatteryRef = reservedBattery != null
        };

        internal static bool ReservedForOther(GameObject item, GameObject robot)
        {
            foreach (var r in Live)
            {
                if (r == null || r.gameObject == robot || r.rescueCell < 0 ||
                    r.reservedBattery == null) continue;
                var pickup = r.reservedBattery.Get();
                if (pickup != null && pickup.gameObject == item) return true;
            }
            return false;
        }

        internal static GameObject ReservedFor(GameObject robot)
        {
            if (robot == null) return null;
            var r = robot.GetComponent<RescueDetection>();
            var pickup = r != null && r.reservedBattery != null ? r.reservedBattery.Get() : null;
            return pickup != null ? pickup.gameObject : null;
        }

        private void Release(string reason, bool cancel)
        {
            var move = GetComponent<Movable>();
            var proxy = rescueProxy != null ? rescueProxy.Get() : null;
            // Release our exact reservation before callbacks. A native failure
            // must not keep the physical battery reserved indefinitely.
            rescueProxy = null;
            reservedBattery = null;
            rescueCell = -1;
            orderAge = 0f;
            remoteWait = 0f;
            cooldown = RetryCooldown;
            // Never cancel a manual order or a different native proxy.
            if (cancel && move != null && move.IsMarkedForMove && proxy != null && move.StorageProxy == proxy)
            {
                try { move.OnClickCancel(); }
                catch (System.Exception error)
                {
                    // The native mark, if still present, prevents TryRescue
                    // from issuing a second order. Do not force an extra move.
                    Debug.LogWarning("[RobotDockingStation] RescueRelease native cancellation fallback: " + error);
                }
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] RescueRelease " + Identity() + " reason=" + reason);
        }

        private void MaintainOrder(State next, float interval)
        {
            if (rescueCell < 0) return;
            var move = GetComponent<Movable>();
            var proxy = rescueProxy != null ? rescueProxy.Get() : null;
            bool owned = move != null && move.IsMarkedForMove && proxy != null && move.StorageProxy == proxy;
            if (next == State.Powered) { Release("powered", owned); return; }
            // Native carrier owns the item during transit; do not interrupt it mid-flight.
            if (gameObject.HasTag(GameTags.Stored)) return;
            if (!GlobalOptions.Current.RescueEnabled) { Release("automatic rescue disabled", owned); return; }
            orderAge += interval;
            DockingStation destination = null;
            foreach (var dock in DockingStation.All)
                if (dock != null && dock.Target == rescueCell && dock.gameObject.GetMyWorldId() == gameObject.GetMyWorldId()) { destination = dock; break; }
            var supply = destination != null ? destination.GetComponent<BatteryReplacement>() : null;
            var item = ReservedFor(gameObject);
            if (supply == null || !supply.IsRescueBatteryValid(gameObject, item) || !Grid.IsValidCell(rescueCell) || Grid.IsSolidCell(rescueCell))
            { Release("destination or battery unavailable", owned); return; }
            if (!owned && next != State.Local) { Release("native order ended or cancelled", false); return; }
            if (orderAge >= OrderTimeout) Release("timeout", owned);
        }

        private static float RescueDelay => GlobalOptions.Current.RescueDelay;
        private static readonly CellOffset[] SameCell = { new CellOffset(0, 0) };

        private void TryRescue()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.RescueSearch);
            var movable = GetComponent<Movable>();
            var monitor = gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (movable == null || movable.IsMarkedForMove || !movable.HasTagRequiredToMove() ||
                monitor == null || monitor.electrobank != null || monitor.electroBankStorage == null ||
                monitor.electroBankStorage.Count != 0 || MoveToLocationTool.Instance == null) return;
            var filter = GetComponent<TreeFilterable>();
            if (filter != null && filter.AcceptedTags.Count == 0) return;
            int source = Grid.PosToCell(gameObject);
            DockingStation best = null;
            GameObject bestBattery = null;
            int bestCost = int.MaxValue;
            foreach (var dock in DockingStation.All)
            {
                if (dock == null || dock.gameObject.GetMyWorldId() != gameObject.GetMyWorldId()) continue;
                int cell = dock.Target;
                if (!Grid.IsValidCell(cell) || Grid.IsNavigatableLiquid(cell) || !movable.CanMoveTo(cell) ||
                    Grid.Objects[cell, 44] != null) continue;
                var supply = dock.GetComponent<BatteryReplacement>();
                if (supply == null) continue;
                var battery = supply.FindRescueBattery(gameObject);
                if (battery == null) continue;
                // A powered Flydo must currently be able to reach both endpoints.
                // Native chore selection makes the final worker/path decision.
                using var workerScope = PerformanceProbe.Begin(PerfMetric.RescueWorkerScan);
                foreach (var worker in Live)
                {
                    if (worker == null || worker == this || worker.gameObject.GetMyWorldId() != gameObject.GetMyWorldId() ||
                        worker.Inspect() != State.Powered) continue;
                    var nav = worker.GetComponent<Navigator>();
                    if (nav == null || !nav.CanReach(source) || !nav.CanReach(cell)) continue;
                    int a = nav.GetNavigationCost(source, SameCell);
                    int b = nav.GetNavigationCost(cell, SameCell);
                    if (a < 0 || b < 0 || a > int.MaxValue - b) continue;
                    int cost = a + b;
                    if (cost < bestCost) { bestCost = cost; best = dock; bestBattery = battery; }
                }
            }
            if (best == null) return;
            // Reuse the exact native command, including its native cancellation on battery arrival.
            movable.MoveToLocation(best.Target);
            if (movable.IsMarkedForMove && movable.StorageProxy != null)
            {
                rescueCell = best.Target;
                rescueProxy = new Ref<Storage>(movable.StorageProxy);
                reservedBattery = new Ref<Pickupable>(bestBattery.GetComponent<Pickupable>());
                orderAge = 0f;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] RescueMove " + Identity() + " destination=" + best.Target);
            }
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Live.Add(this);
        }

        private State Inspect()
        {
            if (gameObject.HasTag(GameTags.Dead) || gameObject.HasTag(GameTags.Creatures.Die) ||
                gameObject.HasTag(GameTags.Stored)) return State.Excluded;
            var monitor = gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor == null || monitor.electroBankStorage == null) return State.Unknown;
            // A second usable battery is not a rescue case even during native switching.
            if (monitor.electrobank != null && monitor.electrobank.Charge > 0f) return State.Powered;
            foreach (var item in monitor.electroBankStorage.items)
            {
                if (item == null) continue;
                var bank = item.GetComponent<Electrobank>();
                if (bank != null && bank.Charge > 0f) return State.Powered;
            }
            if (!gameObject.HasTag(GameTags.Robots.Behaviours.NoElectroBank)) return State.WaitingForNativeState;
            int cell = Grid.PosToCell(gameObject);
            if (!Grid.IsValidCell(cell)) return State.Unknown;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.RescueRemoteInspect);
            bool sameWorldDock = false;
            foreach (var dock in DockingStation.All)
            {
                if (dock == null || dock.gameObject.GetMyWorldId() != gameObject.GetMyWorldId()) continue;
                sameWorldDock = true;
                // Match the existing local recovery zone, not a new rescue radius.
                if (Parking.IsParkedAt(gameObject, dock) || cell == dock.Target ||
                    cell == Grid.CellAbove(dock.Cell) || cell == dock.Cell) return State.Local;
            }
            return sameWorldDock ? State.Remote : State.NoDock;
        }

        private static bool Powerless(State value) => value == State.Local || value == State.Remote || value == State.NoDock;
        private string Identity() => "Flydo=" + gameObject.GetInstanceID() + " world=" + gameObject.GetMyWorldId() + " cell=" + Grid.PosToCell(gameObject);

        public void Sim200ms(float dt)
        {
            LifecycleProbe.Observe();
            using var perfScope = PerformanceProbe.Begin(PerfMetric.RescueTick);
            // Do not invalidate a saved rescue request or spend its timeout
            // before the save's battery policy is available.
            if (GlobalBatteryPolicy.Current == null) return;
            elapsed += dt;
            if (elapsed < 1f) return;
            using var pollScope = PerformanceProbe.Begin(PerfMetric.RescuePoll);
            float interval = elapsed;
            elapsed = 0f;
            var next = Inspect();
            cooldown = Mathf.Max(0f, cooldown - interval);
            MaintainOrder(next, interval);
            var move = GetComponent<Movable>();
            if (GlobalOptions.Current.RescueEnabled && next == State.Remote && rescueCell < 0 && cooldown <= 0f && move != null && !move.IsMarkedForMove)
            {
                remoteWait += interval;
                if (remoteWait >= RescueDelay)
                {
                    remoteWait = 0f;
                    TryRescue();
                }
            }
            else remoteWait = 0f;
            if (next == state) return;
            if (GlobalOptions.Current.VerboseDiagnostics && (Powerless(next) || Powerless(state)))
                Debug.Log("[RobotDockingStation] RescueScan " + Identity() + " " + state + " -> " + next);
            state = next;
        }

        internal static int ForgetSession(bool all) => SessionRegistry.Forget(Live, all);

        internal static void AppendLifecycle(System.Text.StringBuilder output) => LifecycleProbe.AppendRegistry(output, "rescue_live", Live);

        internal static void Report()
        {
            int total = 0, powered = 0, local = 0, remote = 0, noDock = 0, excluded = 0, waiting = 0, unknown = 0;
            foreach (var robot in Live)
            {
                if (robot == null) continue;
                total++;
                var current = robot.Inspect();
                switch (current)
                {
                    case State.Powered: powered++; break;
                    case State.Local: local++; break;
                    case State.Remote: remote++; break;
                    case State.NoDock: noDock++; break;
                    case State.Excluded: excluded++; break;
                    case State.WaitingForNativeState: waiting++; break;
                    default: unknown++; break;
                }
                if (Powerless(current)) Debug.Log("[RobotDockingStation] RescueReport " + robot.Identity() + " state=" + current);
            }
            Debug.Log("[RobotDockingStation] RescueReport total=" + total + " powered=" + powered +
                " local=" + local + " remote=" + remote + " noDock=" + noDock + " excluded=" + excluded +
                " waiting=" + waiting + " unknown=" + unknown);
        }

        protected override void OnCleanUp()
        {
            Live.Remove(this);
            base.OnCleanUp();
        }
    }
}

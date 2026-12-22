using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace RobotDockingStation
{
    // Native RequestBattery identifies powerless Flydos even after their idle
    // reservation is released. Never redirect a remote robot in this version.
    internal static class LocalBatteryRequests
    {
        internal static readonly HashSet<GameObject> Pending = new HashSet<GameObject>();

        [HarmonyPatch(typeof(RobotElectroBankMonitor), nameof(RobotElectroBankMonitor.RequestBattery))]
        private static class ObserveRequest
        {
            private static void Postfix(RobotElectroBankMonitor.Instance smi)
            {
                if (smi == null || smi.gameObject == null || smi.gameObject.GetComponent<FetchDrone>() == null) return;
                if (smi.electrobank == null || smi.electrobank.Charge <= 0f)
                    Pending.Add(smi.gameObject);
            }
        }

        [HarmonyPatch(typeof(FetchDrone), "OnCleanUp")]
        private static class ForgetRobot
        {
            private static void Prefix(FetchDrone __instance) => Pending.Remove(__instance.gameObject);
        }
    }

    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BatteryReplacement : KMonoBehaviour, ISim200ms
    {
        private DockingStation dock;
        private BatteryReserve reserve;
        private readonly List<GameObject> candidates = new List<GameObject>();
        private float elapsed;
        [Serialize] private bool preventiveDisabled;
        internal bool PreventiveEnabled => !preventiveDisabled;
        internal void SetPreventive(bool enabled) => preventiveDisabled = !enabled;
        private static readonly System.Action<object, object> MenuHandler = (context, data) => ((BatteryReplacement)context).RefreshMenu();

        private void RefreshMenu()
        {
            if (Game.Instance == null) return;
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", PreventiveEnabled ? (RdsLocalization.Get("battery.preventive.disable_preventive_supply", "Disable preventive supply")) : (RdsLocalization.Get("battery.preventive.enable_preventive_supply", "Enable preventive supply")),
                () => SetPreventive(!PreventiveEnabled), global::Action.NumActions, null, null, null,
                RdsLocalization.Get("battery.preventive.top_up_parked_flydos_to_the_configured_number", "Top up parked Flydos to the configured number of physical batteries. Does not change powerless robot recovery.")));
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            dock = GetComponent<DockingStation>();
            reserve = GetComponent<BatteryReserve>();
            Subscribe(493375141, MenuHandler, this);
        }

        private bool Local(GameObject robot)
        {
            if (robot == null || robot.GetMyWorldId() != dock.gameObject.GetMyWorldId() ||
                robot.HasTag(GameTags.Dead) || robot.HasTag(GameTags.Creatures.Die) || robot.HasTag(GameTags.Stored)) return false;
            if (Parking.IsParkedAt(robot, dock)) return true;
            // A powerless Flydo may fall from the docking target to the floor.
            // Only the target and the two cells directly below it qualify.
            int cell = Grid.PosToCell(robot);
            return robot.HasTag(GameTags.Robots.Behaviours.NoElectroBank) && Grid.IsValidCell(cell) &&
                (cell == dock.Target || cell == Grid.CellAbove(dock.Cell) || cell == dock.Cell);
        }

        private static bool Allowed(RobotElectroBankMonitor.Instance monitor, GameObject item)
        {
            if (item == null || monitor.fetchBatteryChore == null) return false;
            var filter = monitor.gameObject.GetComponent<TreeFilterable>();
            if (filter != null && !filter.ContainsTag(item.PrefabID())) return false;
            var forbidden = monitor.fetchBatteryChore.ForbiddenTags;
            if (forbidden != null)
                foreach (var tag in forbidden)
                    if (item.HasTag(tag)) return false;
            return true;
        }

        private GameObject Select(RobotElectroBankMonitor.Instance monitor, bool preventive = false)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatterySearch);
            GameObject fallback = null;
            var reserved = RescueDetection.ReservedFor(monitor.gameObject);
            var policy = GlobalBatteryPolicy.Current;
            if (policy == null) return null;
            // One fresh snapshot per synchronous search, not a cross-tick cache.
            // Transfer paths still revalidate the live policy before committing.
            var allowedTypes = policy.Allowed();
            foreach (var item in reserve.Inventory.items)
            {
                if (item == null || !allowedTypes.Contains(item.PrefabID()) || !Allowed(monitor, item) ||
                    RescueDetection.ReservedForOther(item, monitor.gameObject)) continue;
                var bank = item.GetComponent<Electrobank>();
                // Do not split unknown mod stacks in this initial implementation.
                if (ReserveBatteryEligibility.Units(bank) != 1) continue;
                var pickup = item.GetComponent<Pickupable>();
                if (pickup == null || pickup.storage != reserve.Inventory) continue;
                if (preventive)
                {
                    var pe = item.GetComponent<PrimaryElement>();
                    if (pe == null || pe.MassPerUnit > monitor.electroBankStorage.RemainingCapacity() ||
                        (monitor.electroBankStorage.GetOnlyFetchMarkedItems() && !item.HasTag(GameTags.MarkedForMove))) continue;
                }
                if (item == reserved) return item;
                if (!reserve.PreferRechargeable || bank.rechargeable) { if (reserved == null) return item; if (fallback == null || !fallback.GetComponent<Electrobank>().rechargeable) fallback = item; continue; }
                if (fallback == null) fallback = item;
            }
            return fallback;
        }

        internal GameObject FindRescueBattery(GameObject robot)
        {
            if (reserve == null || !reserve.HasStock || robot == null) return null;
            var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
            return monitor != null && monitor.electroBankStorage != null &&
                monitor.electroBankStorage.Count == 0 && monitor.electrobank == null ? Select(monitor) : null;
        }

        internal bool IsRescueBatteryValid(GameObject robot, GameObject item)
        {
            if (reserve == null || !reserve.HasStock || robot == null || item == null ||
                !reserve.Inventory.items.Contains(item) || !reserve.AcceptsType(item) ||
                ReserveBatteryEligibility.Units(item.GetComponent<Electrobank>()) != 1) return false;
            var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
            var pickup = item.GetComponent<Pickupable>();
            return monitor != null && pickup != null && pickup.storage == reserve.Inventory && Allowed(monitor, item);
        }

        private bool TryInstall(GameObject robot)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatterySupply);
            if (!reserve.HasStock || !Local(robot)) return false;
            var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor == null || monitor.electroBankStorage == null || monitor.fetchBatteryChore == null) return false;
            var target = monitor.electroBankStorage;
            // Never remove an installed battery: native depletion owns its
            // disposal/replacement (including Flydo Enhanced's empty prefab).
            if (monitor.electrobank != null || target.Count != 0) return false;
            var item = Select(monitor);
            if (item == null) return false;
            monitor.fetchBatteryChore.AbortDelivery("Battery supplied by docking station");
            // Recheck after cancelling native delivery. No item is created.
            if (!Local(robot) || monitor.electrobank != null || target.Count != 0 || !reserve.HasStock ||
                !reserve.Inventory.items.Contains(item) || !reserve.AcceptsType(item) || !Allowed(monitor, item) ||
                RescueDetection.ReservedForOther(item, robot) ||
                ReserveBatteryEligibility.Units(item.GetComponent<Electrobank>()) != 1) return false;
            // Native delivery cancellation can synchronously change ownership.
            var incoming = item.GetComponent<Pickupable>();
            if (incoming == null || incoming.storage != reserve.Inventory ||
                !ReferenceEquals(robot.GetSMI<RobotElectroBankMonitor.Instance>(), monitor) ||
                monitor.electroBankStorage != target) return false;
            // Native Transfer fires storage events, which update the battery
            // monitor, cancel redundant deliveries and wake the dead-state chore.
            bool moved = reserve.Inventory.Transfer(item, target, hide_popups: true);
            if (moved)
            {
                reserve.InventoryChanged();
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Reserve supplied battery to Flydo " + robot.GetInstanceID());
            }
            return moved;
        }

        // Do not use ManualDeliveryKG.capacity as a storage limit: it is the
        // native fetch target (21 kg). Storage.capacityKg is independent.
        private bool CanTopUp(GameObject robot, RobotElectroBankMonitor.Instance monitor)
        {
            if (!PreventiveEnabled || !reserve.HasStock || !Local(robot) || !Parking.IsParkedAt(robot, dock) ||
                monitor == null || monitor.electroBankStorage == null || monitor.fetchBatteryChore == null ||
                monitor.electrobank == null || monitor.electrobank.Charge <= 0f) return false;
            var target = monitor.electroBankStorage;
            if (target.Count < 1 || target.Count >= GlobalOptions.Current.BatteriesPerRobot ||
                target.items[0] != monitor.electrobank.gameObject) return false;
            // Only top up separate whole banks; never split unknown installed stacks.
            foreach (var bankObject in target.items)
            {
                if (bankObject == null || bankObject.GetComponent<Electrobank>() == null ||
                    bankObject.GetComponent<Pickupable>() == null) return false;
                var pe = bankObject.GetComponent<PrimaryElement>();
                if (pe == null || Mathf.Abs(pe.Units - 1f) >= 0.001f) return false;
            }
            return true;
        }

        private bool TryTopUp(GameObject robot)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatteryTopUp);
            if (robot == null) return false;
            var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
            if (!CanTopUp(robot, monitor)) return false;
            var target = monitor.electroBankStorage;
            var item = Select(monitor, true);
            if (item == null) return false;
            monitor.fetchBatteryChore.AbortDelivery("Preventive battery supplied by docking station");
            if (!CanTopUp(robot, monitor) || !reserve.Inventory.items.Contains(item) ||
                !reserve.AcceptsType(item) || !Allowed(monitor, item) ||
                RescueDetection.ReservedForOther(item, robot) ||
                ReserveBatteryEligibility.Units(item.GetComponent<Electrobank>()) != 1) return false;
            var incoming = item.GetComponent<Pickupable>();
            var pe = item.GetComponent<PrimaryElement>();
            if (incoming == null || incoming.storage != reserve.Inventory || pe == null ||
                pe.MassPerUnit > target.RemainingCapacity() ||
                (target.GetOnlyFetchMarkedItems() && !item.HasTag(GameTags.MarkedForMove))) return false;
            // Protect every existing bank against native absorption for this transfer.
            var protectedBanks = new List<KeyValuePair<Pickupable, bool>>(target.Count);
            bool moved;
            try
            {
                foreach (var existing in target.items)
                {
                    var pickup = existing.GetComponent<Pickupable>();
                    protectedBanks.Add(new KeyValuePair<Pickupable, bool>(pickup, pickup.prevent_absorb_until_stored));
                    pickup.prevent_absorb_until_stored = true;
                }
                moved = reserve.Inventory.Transfer(item, target, hide_popups: true);
            }
            finally
            {
                foreach (var entry in protectedBanks)
                    if (entry.Key != null) entry.Key.prevent_absorb_until_stored = entry.Value;
            }
            if (moved)
            {
                reserve.InventoryChanged();
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Preventive battery supplied to Flydo " + robot.GetInstanceID());
            }
            return moved;
        }

        public void Sim200ms(float dt)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatteryReplacementTick);
            if (dock == null || reserve == null) return;
            elapsed += dt;
            if (elapsed < 1f) return;
            elapsed = 0f;
            using var scanScope = PerformanceProbe.Begin(PerfMetric.BatteryReplacementScan);
            if (!reserve.HasStock) return;
            candidates.Clear();
            // Snapshot: native storage events can alter the request collection.
            foreach (var robot in LocalBatteryRequests.Pending) candidates.Add(robot);
            foreach (var robot in candidates)
            {
                if (robot == null || robot.HasTag(GameTags.Dead) || robot.HasTag(GameTags.Creatures.Die))
                { LocalBatteryRequests.Pending.Remove(robot); continue; }
                var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
                if (monitor != null && monitor.electrobank != null && monitor.electrobank.Charge > 0f)
                { LocalBatteryRequests.Pending.Remove(robot); continue; }
                if (TryInstall(robot)) LocalBatteryRequests.Pending.Remove(robot);
                if (!reserve.HasStock) break;
            }
            candidates.Clear();
            if (!PreventiveEnabled || !reserve.HasStock) return;
            // Snapshot only this dock's reservations. Storage events may
            // synchronously release idle reservations.
            foreach (var idle in dock.Reservations)
                if (idle != null && idle.kpid != null) candidates.Add(idle.kpid.gameObject);
            foreach (var robot in candidates)
            {
                TryTopUp(robot);
                if (!reserve.HasStock) break;
            }
            candidates.Clear();
        }

        protected override void OnCleanUp()
        {
            candidates.Clear();
            base.OnCleanUp();
        }
    }
}

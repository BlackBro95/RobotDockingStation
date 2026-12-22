using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace RobotDockingStation
{
    // A private, physical inventory. Native fetches are expressed in kg;
    // only complete battery units count toward the independent slot limit.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BatteryReserve : KMonoBehaviour, ISim200ms
    {
        internal static readonly Tag ReserveId = new Tag("RobotDockingStationBatteryReserve");
        [Serialize] private bool reserveDisabled;
        internal bool PreferRechargeable => GlobalOptions.Current.PreferRechargeable;
        internal Storage Inventory => storage;
        internal bool AcceptsType(GameObject item)
        {
            var policy = GlobalBatteryPolicy.Current;
            return item != null && policy != null && policy.Allowed().Contains(item.PrefabID());
        }
        internal bool HasStock => GlobalBatteryPolicy.Current != null && ReserveEnabled && storage != null && StoredUnits > 0;
        internal void InventoryChanged() { dirty = true; }
        internal bool ReserveEnabled => !reserveDisabled;
        private Storage storage;
        private ManualDeliveryKG delivery;
        private bool dirty = true;
        private bool reconciling;
        private bool waitingForPolicy;
        private float elapsed;
        private float minUnitMass = 1f;
        private float maxUnitMass = 1f;
        private int lastCount = -1;
        private GlobalBatteryPolicy appliedPolicy;
        private int appliedRevision = -1;
        private HashSet<Tag> allowedTypes;
        private float lastMass = -1f;
        private readonly List<GameObject> snapshot = new List<GameObject>();
        private int Slots => GlobalOptions.Current.ReserveCapacity;
        private static StatusItem reserveStatus;
        private int StoredUnits => storage == null ? 0 : Mathf.RoundToInt(storage.GetUnitsAvailable(GameTags.ChargedPortableBattery));
        private string StatusText()
        {
            string battery = !ReserveEnabled ? (RdsLocalization.Get("reserve.status.battery_reserve_disabled", "Battery reserve disabled"))
                : string.Format(RdsLocalization.Get("reserve.status.count", "Spare batteries: {0}/{1}"), StoredUnits, Slots);
            var boosters = GetComponent<DockBoosterStorage>();
            return battery + (boosters == null ? "" : " | " + boosters.StatusText());
        }
        private string StatusTooltip()
        {
            int rechargeable = 0, disposable = 0;
            if (storage != null)
                foreach (var item in storage.items)
                {
                    if (item == null) continue;
                    var bank = item.GetComponent<Electrobank>();
                    int n = ReserveBatteryEligibility.Units(bank);
                    if (n == 0) continue;
                    if (bank.rechargeable) rechargeable += n;
                    else disposable += n;
                }
            return string.Format(RdsLocalization.Get("reserve.tooltip.inventory", "Rechargeable: {0} | Disposable: {1}\nConfigurable capacity of fully charged batteries. Storage uses no electricity and does not recharge loose batteries."), rechargeable, disposable);
        }
        private static readonly System.Action<object, object> RefreshMenuHandler = (context, data) =>
            ((BatteryReserve)context).RefreshMenu(data);

        protected override void OnSpawn()
        {
            base.OnSpawn();
            foreach (var candidate in GetComponents<Storage>())
                if (candidate.storageID == ReserveId) { storage = candidate; break; }
            foreach (var candidate in GetComponents<ManualDeliveryKG>())
                if (candidate.DebugStorage == storage) { delivery = candidate; break; }
            if (storage == null || delivery == null) return;
            // Discover mass bounds from all registered compatible prefabs, not IDs.
            float low = float.MaxValue, high = 0f;
            foreach (var prefab in Assets.GetPrefabsWithTag(GameTags.ChargedPortableBattery))
            {
                if (prefab == null || prefab.GetComponent<Electrobank>() == null) continue;
                var element = prefab.GetComponent<PrimaryElement>();
                if (element == null || !ReserveBatteryEligibility.Positive(element.MassPerUnit)) continue;
                low = Mathf.Min(low, element.MassPerUnit);
                high = Mathf.Max(high, element.MassPerUnit);
            }
            if (high > 0f) { minUnitMass = low; maxUnitMass = high; }
            delivery.MinimumMass = minUnitMass;
            // ForbiddenTags is not a serialized field in the native component.
            delivery.ForbiddenTags = new[] { ReserveBatteryEligibility.NotEligible };
            storage.OnStorageChange += MarkDirty;
            // Native RefreshUserMenu event (same signature as ManualDeliveryKG).
            Subscribe(493375141, RefreshMenuHandler, this);
            Reconcile();
            if (reserveStatus == null)
            {
                reserveStatus = new StatusItem("RobotDockingStationReserve", "BUILDING", "", StatusItem.IconType.Info,
                    NotificationType.Neutral, allow_multiples: false, OverlayModes.None.ID);
                reserveStatus.resolveStringCallback = (text, data) => ((BatteryReserve)data).StatusText();
                reserveStatus.resolveTooltipCallback = (text, data) => ((BatteryReserve)data).StatusTooltip();
            }
            var selectable = GetComponent<KSelectable>();
            if (selectable != null)
                selectable.SetStatusItem(Db.Get().StatusItemCategories.Stored, reserveStatus, this);
        }

        private void MarkDirty(GameObject _) { dirty = true; }
        internal void SetEnabled(bool enabled)
        {
            reserveDisabled = !enabled;
            dirty = true;
            if (storage != null && delivery != null) Reconcile();
        }
        private void Toggle() => SetEnabled(!ReserveEnabled);

        public void Sim200ms(float dt)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatteryReserveTick);
            if (storage == null || delivery == null) return;
            elapsed += dt;
            if (!dirty && elapsed < 1f) return;
            elapsed = 0f;
            Reconcile();
        }

        private void Reconcile()
        {
            if (reconciling || storage == null || delivery == null) return;
            using var reconcileScope = PerformanceProbe.Begin(PerfMetric.BatteryReserveReconcile);
            var policy = GlobalBatteryPolicy.Current;
            // A dock can spawn before the SaveGame component. Never validate,
            // drop or supply saved inventory against a temporary default policy.
            if (policy == null)
            {
                dirty = true;
                if (!waitingForPolicy)
                {
                    waitingForPolicy = true;
                    delivery.Pause(true, "RDS waiting for saved battery policy");
                    delivery.AbortDelivery("RDS waiting for saved battery policy");
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] SaveLifecycle reserve waiting for policy dock=" + gameObject.GetInstanceID());
                }
                return;
            }
            if (waitingForPolicy)
            {
                waitingForPolicy = false;
                appliedPolicy = null;
                appliedRevision = -1;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] SaveLifecycle reserve policy ready dock=" + gameObject.GetInstanceID());
            }
            reconciling = true;
            dirty = false;
            try
            {
                if (!ReferenceEquals(appliedPolicy, policy) || appliedRevision != policy.Revision)
                {
                    appliedPolicy = policy;
                    appliedRevision = policy.Revision;
                    allowedTypes = policy.Allowed();
                    var forbidden = GlobalBatteryPolicy.Compatible();
                    forbidden.ExceptWith(allowedTypes);
                    forbidden.Add(ReserveBatteryEligibility.NotEligible);
                    var tags = new Tag[forbidden.Count];
                    forbidden.CopyTo(tags);
                    delivery.ForbiddenTags = tags;
                }
                int count = 0;
                using (PerformanceProbe.Begin(PerfMetric.BatteryReserveScan))
                {
                    snapshot.Clear();
                    snapshot.AddRange(storage.items);
                    foreach (var item in snapshot)
                    {
                        if (item == null || !storage.items.Contains(item)) continue;
                        var bank = item.GetComponent<Electrobank>();
                        int units = ReserveBatteryEligibility.Units(bank);
                        if (!ReserveEnabled || units == 0 || count + units > Slots || (allowedTypes != null && !allowedTypes.Contains(item.PrefabID())))
                        {
                            // Do not mutate or destroy batteries, even if a third-party
                            // stack cannot be split safely. Return the original object.
                            delivery.Pause(true, "Reserve inventory validation");
                            storage.Drop(item);
                        }
                        else count += units;
                    }
                    snapshot.Clear();
                }
                // Count by units (not Storage.Count, which counts object entries).
                count = Mathf.RoundToInt(storage.GetUnitsAvailable(GameTags.ChargedPortableBattery));
                float mass = storage.GetMassAvailable(GameTags.ChargedPortableBattery);
                bool needsBattery = ReserveEnabled && count < Slots && (allowedTypes == null || allowedTypes.Count > 0);
                if (!needsBattery)
                {
                    delivery.Pause(true, "Reserve disabled or full");
                    delivery.capacity = mass;
                    delivery.refillMass = mass;
                    storage.capacityKg = Mathf.Max(1f, mass);
                }
                else
                {
                    // Request at most one heaviest known battery mass per batch.
                    // Native fetch can deliver several light units; the next
                    // simulation tick returns excess above the exact slot limit.
                    float next = mass + maxUnitMass;
                    if (count != lastCount || Mathf.Abs(mass - lastMass) > 0.001f ||
                        Mathf.Abs(delivery.capacity - next) > 0.001f)
                        delivery.AbortDelivery("Reserve inventory changed");
                    delivery.capacity = next;
                    delivery.refillMass = next;
                    storage.capacityKg = next;
                    delivery.Pause(false, "Reserve needs charged batteries");
                }
                lastCount = count;
                lastMass = mass;
            }
            finally { snapshot.Clear(); reconciling = false; }
        }

        private void RefreshMenu(object _)
        {
            if (storage == null || Game.Instance == null) return;
            int count = StoredUnits;
            string label = ReserveEnabled
                ? string.Format(RdsLocalization.Get("reserve.menu.disable", "Disable reserve ({0}/{1})"), count, Slots)
                : string.Format(RdsLocalization.Get("reserve.menu.enable", "Enable reserve (0/{0})"), Slots);
            string tooltip = RdsLocalization.Get("reserve.menu.physical_reserve_configurable_number_of_fully_charged_batteries", "Physical reserve: configurable number of fully charged batteries. Accepts compatible rechargeable and disposable banks. Native hauling; no electric cost. Disabling drops all stored banks. Installs a compatible bank in powerless Flydos at the dock. Does not replace batteries with remaining charge.");
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", label, Toggle, global::Action.NumActions, null, null, null, tooltip));

        }

        protected override void OnCleanUp()
        {
            if (storage != null) storage.OnStorageChange -= MarkDirty;
            snapshot.Clear();
            // Native Storage drops actual items on building destruction. Do not
            // drop on generic OnCleanUp (also used when unloading a save).
            base.OnCleanUp();
        }
    }

    internal static class ReserveBatteryEligibility
    {
        internal static readonly Tag NotEligible = new Tag("RobotDockingStationReserveNotEligible");
        internal static bool Positive(float f) => f > 0f && !float.IsInfinity(f) && !float.IsNaN(f);
        internal static int Units(Electrobank bank)
        {
            if (bank == null || !bank.IsFullyCharged || !bank.gameObject.HasTag(GameTags.ChargedPortableBattery)) return 0;
            var pe = bank.GetComponent<PrimaryElement>();
            var pickup = bank.GetComponent<Pickupable>();
            if (pe == null || pickup == null || !Positive(pe.Units) || !Positive(pe.MassPerUnit) || pe.Units > 100f) return 0;
            int n = Mathf.RoundToInt(pe.Units);
            return n > 0 && Mathf.Abs(pe.Units - n) < 0.001f && (n == 1 || pickup.OnTake != null) ? n : 0;
        }
        internal static void Refresh(Electrobank bank)
        {
            if (bank == null) return;
            var kpid = bank.GetComponent<KPrefabID>();
            if (kpid == null) return;
            bool excluded = Units(bank) == 0;
            if (excluded == kpid.HasTag(NotEligible)) return;
            if (excluded) kpid.AddTag(NotEligible);
            else kpid.RemoveTag(NotEligible);
        }
    }

    // Only reserve deliveries consult this marker. No vanilla battery behavior
    // or charge is modified, and other destinations keep their normal filters.
    [HarmonyPatch(typeof(Electrobank), "OnSpawn")]
    internal static class ReserveBankSpawnPatch
    {
        private static void Postfix(Electrobank __instance) => ReserveBatteryEligibility.Refresh(__instance);
    }
    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.AddPower))]
    internal static class ReserveBankChargePatch
    {
        private static void Prefix(Electrobank __instance, out bool __state) => __state = __instance.IsFullyCharged;
        private static void Postfix(Electrobank __instance, bool __state)
        {
            if (__instance != null && __state != __instance.IsFullyCharged) ReserveBatteryEligibility.Refresh(__instance);
        }
    }
    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.RemovePower), new[] { typeof(float), typeof(bool) })]
    internal static class ReserveBankDrainPatch
    {
        private static void Prefix(Electrobank __instance, out bool __state) => __state = __instance.IsFullyCharged;
        private static void Postfix(Electrobank __instance, bool __state)
        {
            if (__instance != null && __state != __instance.IsFullyCharged) ReserveBatteryEligibility.Refresh(__instance);
        }
    }
    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.FullyCharge))]
    internal static class ReserveBankFullPatch
    {
        private static void Postfix(Electrobank __instance) => ReserveBatteryEligibility.Refresh(__instance);
    }
}

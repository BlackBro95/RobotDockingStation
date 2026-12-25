using System;
using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace RobotDockingStation
{
    // One policy per save, independent of individual buildings.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class GlobalBatteryPolicy : KMonoBehaviour
    {
        internal static GlobalBatteryPolicy Current;
        [Serialize] private bool configured;
        [Serialize] private HashSet<Tag> selected = new HashSet<Tag>();
        internal int Revision { get; private set; }
        internal bool PreferRechargeable => GlobalOptions.Current.PreferRechargeable;
        internal object IntegrityState() => new
        {
            configured,
            selected = PersistenceProbe.Tags(selected)
        };
        internal static bool PT => RdsLocalization.IsPortuguese;
        internal static HashSet<Tag> Compatible()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatteryPolicyCompatible);
            var result = new HashSet<Tag>();
            foreach (var prefab in Assets.GetPrefabsWithTag(GameTags.ChargedPortableBattery))
            {
                if (prefab == null || prefab.GetComponent<Electrobank>() == null) continue;
                var id = prefab.GetComponent<KPrefabID>();
                if (id != null) result.Add(id.PrefabTag);
            }
            return result;
        }
        internal HashSet<Tag> Allowed()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatteryPolicyAllowed);
            var result = Compatible();
            if (configured) result.IntersectWith(selected);
            return result;
        }
        internal void SetAllowed(HashSet<Tag> tags)
        {
            selected = new HashSet<Tag>(tags);
            configured = true;
            Revision++;
        }
        internal void ResetAll() { configured = false; selected.Clear(); Revision++; }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            SessionRegistry.PruneAtSaveSpawn();
            Current = this;
            FleetMenu.RefreshAvailability();
            LifecycleProbe.SaveSpawn();
            // Existing save lifecycle: locale may be implicit English at this point.
            RdsLocalization.Report();
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] SaveLifecycle battery policy active configured=" + configured + " storedTags=" + selected.Count);
        }
        protected override void OnCleanUp()
        {
            if (Current == this) Current = null;
            LifecycleProbe.Boundary("save_cleanup");
            base.OnCleanUp();
        }
    }

    [HarmonyPatch(typeof(SaveGame), "OnPrefabInit")]
    internal static class GlobalBatteryPolicySavePatch
    {
        private static void Postfix(SaveGame __instance) => __instance.gameObject.AddOrGet<GlobalBatteryPolicy>();
    }

    // Native TreeFilterable panel on each dock is a view of the same policy.
    public sealed class DockBatteryPolicy : KMonoBehaviour, ISim200ms
    {
        private TreeFilterable filter;
        private bool updating, ready;
        private int revision = -1;
        private GlobalBatteryPolicy policy;
        private static readonly System.Action<object, object> MenuHandler = (context, data) => ((DockBatteryPolicy)context).RefreshMenu();
        protected override void OnSpawn()
        {
            base.OnSpawn();
            filter = GetComponent<TreeFilterable>();
            Subscribe(493375141, MenuHandler, this);
        }
        public void Sim200ms(float dt)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.DockPolicyTick);
            var current = GlobalBatteryPolicy.Current;
            if (current == null || filter == null) return;
            if (!ready)
            {
                ready = true;
                filter.OnFilterChanged += OnFilterChanged;
            }
            if (policy == current && revision == current.Revision) return;
            using var changedScope = PerformanceProbe.Begin(PerfMetric.DockPolicyChanged);
            policy = current;
            revision = current.Revision;
            updating = true;
            try
            {
                var allowed = current.Allowed();
                if (!filter.AcceptedTags.SetEquals(allowed)) filter.UpdateFilters(allowed);
            }
            finally { updating = false; }
        }
        private void OnFilterChanged(HashSet<Tag> tags)
        {
            var current = GlobalBatteryPolicy.Current;
            if (!updating && ready && current != null && ReferenceEquals(policy, current))
                current.SetAllowed(tags);
        }
        private void RefreshMenu()
        {
            if (GlobalBatteryPolicy.Current == null || Game.Instance == null) return;
            if (DebugCharge.InstantBuildActive) Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", RdsLocalization.Get("battery.policy.global.rescue_diagnostics_log", "Rescue diagnostics (log)"),
                RescueDetection.Report, global::Action.NumActions, null, null, null,
                RdsLocalization.Get("battery.policy.global.log_powerless_flydos_and_colony_totals_to_player", "Log powerless Flydos and colony totals to Player.log. Does not start rescue jobs.")));
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", RdsLocalization.Get("battery.policy.global.all_flydos_automatic", "All Flydos: Automatic"),
                FlydoBatteryPolicy.SetAllAutomatic, global::Action.NumActions, null, null, null,
                RdsLocalization.Get("battery.policy.global.set_all_colony_flydos_to_the_global_filter", "Set all colony Flydos to the global filter, including powerless robots. Preserves previous custom selections.")));

        }
        protected override void OnCleanUp()
        {
            if (ready && filter != null) filter.OnFilterChanged -= OnFilterChanged;
            base.OnCleanUp();
        }
    }
}

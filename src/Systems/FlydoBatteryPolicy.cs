using System.Collections.Generic;
using HarmonyLib;
using KSerialization;
using UnityEngine;

namespace RobotDockingStation
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class FlydoBatteryPolicy : KMonoBehaviour, ISim200ms
    {
        // 0 migration, 1 automatic, 2 personal, 3 any.
        [Serialize] private int mode;
        [Serialize] private HashSet<Tag> personal = new HashSet<Tag>();
        private static readonly HashSet<FlydoBatteryPolicy> Live = new HashSet<FlydoBatteryPolicy>();
        private bool pendingAutomatic;
        private TreeFilterable filter;

        // Raw save fields, not the effective native filter (which can change
        // during initialization or with a dock's availability).
        internal object IntegrityState() => new { mode, personal = PersistenceProbe.Tags(personal) };

        internal static int ForgetSession(bool all) => SessionRegistry.Forget(Live, all);

        internal static void AppendLifecycle(System.Text.StringBuilder output) => LifecycleProbe.AppendRegistry(output, "flydo_policy_live", Live);

        internal static void SetAllAutomatic()
        {
            if (DockingStation.All.Count == 0 || GlobalBatteryPolicy.Current == null) return;
            int count = 0;
            foreach (var robot in new List<FlydoBatteryPolicy>(Live))
            {
                if (robot == null) continue;
                robot.pendingAutomatic = true;
                robot.ApplyPendingAutomatic();
                count++;
            }
            Debug.Log("[RobotDockingStation] Automatic mode requested for " + count + " Flydos.");
        }

        private void ApplyPendingAutomatic()
        {
            if (!pendingAutomatic || !Initialize()) return;
            pendingAutomatic = false;
            copySource = null;
            if (mode == 2) personal = new HashSet<Tag>(filter.AcceptedTags);
            if (mode == 1) return;
            mode = 1;
            Apply(true);
            var monitor = gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor != null) RobotElectroBankMonitor.RequestBattery(monitor);
        }
        private bool ready, updating, originalDiscovery;
        private int revision = -1;
        private bool hadDock;
        private GlobalBatteryPolicy policy;
        private FlydoBatteryPolicy copySource;
        private static readonly System.Action<object, object> CopyHandler =
            (context, data) => ((FlydoBatteryPolicy)context).QueueCopy(data);
        private static readonly System.Action<object, object> MenuHandler = (context, data) => ((FlydoBatteryPolicy)context).RefreshMenu();
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            Subscribe((int)GameHashes.CopySettings, CopyHandler, this);
        }
        private void QueueCopy(object data)
        {
            var source = data as GameObject;
            if (source != null) copySource = source.GetComponent<FlydoBatteryPolicy>();
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            filter = GetComponent<TreeFilterable>();
            Live.Add(this);
            Subscribe(493375141, MenuHandler, this);
        }
        private bool Initialize()
        {
            if (filter == null || GlobalBatteryPolicy.Current == null) return false;
            if (ready) return true;
            var monitor = gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor == null || monitor.fetchBatteryChore == null || monitor.electroBankStorage == null) return false;
            if (mode < 1 || mode > 3)
            {
                personal = new HashSet<Tag>(filter.AcceptedTags);
                mode = personal.Count == 0 ? 1 : 2;
            }
            originalDiscovery = filter.preventAutoAddOnDiscovery;
            ready = true;
            filter.OnFilterChanged += OnNativeEdit;
            Apply(true);
            if (monitor.electrobank == null || monitor.electrobank.Charge <= 0f)
                RobotElectroBankMonitor.RequestBattery(monitor);
            return true;
        }
        private HashSet<Tag> Effective()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.BatteryPolicyEffective);
            var allowed = mode == 2 ? new HashSet<Tag>(personal) :
                mode == 1 && hadDock && policy != null ? policy.Allowed() : GlobalBatteryPolicy.Compatible();
            foreach (var prefab in Assets.GetPrefabsWithTag(GameTags.ChargedPortableBattery))
            {
                if (prefab == null) continue;
                foreach (var tag in filter.ForbiddenTags)
                    if (prefab.HasTag(tag) || prefab.PrefabID() == tag) { allowed.Remove(prefab.PrefabID()); break; }
            }
            return allowed;
        }
        private void Apply(bool force)
        {
            var current = GlobalBatteryPolicy.Current;
            if (current == null) return;
            bool dock = DockingStation.All.Count > 0;
            if (!force && policy == current && revision == (current?.Revision ?? -1) && hadDock == dock) return;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FlydoPolicyChanged);
            policy = current; revision = current?.Revision ?? -1; hadDock = dock;
            filter.preventAutoAddOnDiscovery = mode != 2 || originalDiscovery;
            if (mode == 2 && !force) return;
            var allowed = Effective();
            if (!force && filter.AcceptedTags.SetEquals(allowed)) return;
            updating = true;
            try { filter.UpdateFilters(allowed); }
            finally { updating = false; }
        }
        private void OnNativeEdit(HashSet<Tag> tags)
        {
            if (!ready || updating || GlobalBatteryPolicy.Current == null) return;
            personal = new HashSet<Tag>(tags);
            mode = 2;
            filter.preventAutoAddOnDiscovery = originalDiscovery;
        }
        internal bool IsAutomatic => mode == 1;
        internal bool CanUseAutomatic => DockingStation.All.Count > 0 && GlobalBatteryPolicy.Current != null;
        internal void ToggleAutomatic()
        {
            if (!CanUseAutomatic || !Initialize()) return;
            if (mode == 1)
            {
                // Keep the currently visible selection for immediate manual editing.
                personal = new HashSet<Tag>(filter.AcceptedTags);
                mode = 2;
                filter.preventAutoAddOnDiscovery = originalDiscovery;
            }
            else
            {
                pendingAutomatic = true;
                ApplyPendingAutomatic();
            }
        }
        internal void BeginNativeEdit()
        {
            if (!ready || updating || mode == 2 || GlobalBatteryPolicy.Current == null) return;
            personal = new HashSet<Tag>(filter.AcceptedTags);
            mode = 2;
            filter.preventAutoAddOnDiscovery = originalDiscovery;
        }
        private void CycleMode()
        {
            if (!Initialize()) return;
            if (mode == 2) personal = new HashSet<Tag>(filter.AcceptedTags);
            mode = mode == 3 ? 1 : mode + 1;
            Apply(true);
            var monitor = gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor != null) RobotElectroBankMonitor.RequestBattery(monitor);
        }
        private void RefreshMenu()
        {
            if (!ready || Game.Instance == null || !BatteryFilterUI.FallbackMenu) return;
            string name = mode == 1 ? (RdsLocalization.Get("battery.policy.robot.automatic", "Automatic")) : mode == 2 ? (RdsLocalization.Get("battery.policy.robot.custom", "Custom")) : (RdsLocalization.Get("battery.policy.robot.any_compatible", "Any compatible"));
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", string.Format(RdsLocalization.Get("battery.policy.robot.mode", "Battery: {0}"), name), CycleMode, global::Action.NumActions, null, null, null,
                RdsLocalization.Get("battery.policy.robot.cycle_automatic_global_filter_custom_individual_filter_any", "Cycle Automatic (global filter), Custom (individual filter), Any compatible. Editing native filter activates Custom.")));
        }
        public void Sim200ms(float dt)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FlydoPolicyTick);
            if (!Initialize()) return;
            ApplyPendingAutomatic();
            if (copySource != null && copySource.Initialize())
            {
                mode = copySource.mode;
                personal = new HashSet<Tag>(copySource.personal);
                copySource = null;
                Apply(true);
            }
            else Apply(false);
        }
        protected override void OnCleanUp()
        {
            Live.Remove(this);
            if (ready && filter != null) filter.OnFilterChanged -= OnNativeEdit;
            base.OnCleanUp();
        }
    }
    [HarmonyPatch(typeof(FetchDroneConfig), nameof(FetchDroneConfig.CreatePrefab))]
    internal static class AddFlydoBatteryPolicy
    {
        private static void Postfix(GameObject __result)
        {
            if (__result == null) return;
            var filter = __result.GetComponent<TreeFilterable>();
            if (filter != null) { filter.autoSelectStoredOnLoad = false; filter.filterByStorageCategoriesOnSpawn = false; }
            __result.AddOrGet<FlydoBatteryPolicy>();
            __result.AddOrGet<RescueDetection>();
        }
    }
}

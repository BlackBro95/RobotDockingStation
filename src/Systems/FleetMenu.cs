using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Klei.AI;
using PeterHan.PLib.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.UI.Extensions;

namespace RobotDockingStation
{
    // Register before the native menu builds its buttons. Never rebuild vanilla buttons.
    [HarmonyPatch(typeof(KIconToggleMenu), nameof(KIconToggleMenu.Setup), new Type[] { typeof(List<KIconToggleMenu.ToggleInfo>) })]
    internal static class FleetMenu
    {
        private static readonly System.Reflection.FieldInfo MapField = AccessTools.Field(typeof(ManagementMenu), "ScreenInfoMatch");
        private static readonly System.Reflection.FieldInfo ActiveField = AccessTools.Field(typeof(ManagementMenu), "activeScreen");
        private static FleetScreen screen;
        private static ManagementMenu owner;
        private static ManagementMenu.ScreenData data;
        internal static void AppendLifecycle(System.Text.StringBuilder output)
        {
            output.Append(" fleet_registered=").Append(screen != null ? 1 : 0)
                .Append(" fleet_active=").Append(screen != null && screen.gameObject.activeInHierarchy ? 1 : 0);
        }
        internal static bool Ready => owner != null && owner == ManagementMenu.Instance && screen != null && data != null && data.toggleInfo.toggle != null;

        private static void Prefix(KIconToggleMenu __instance, List<KIconToggleMenu.ToggleInfo> __0)
        {
            var menu = __instance as ManagementMenu;
            if (menu == null || __0 == null || menu.vitalsScreen == null || MapField == null || ActiveField == null) return;
            if (owner == menu && screen != null && data != null) return;
            GameObject root = null;
            try
            {
                var map = MapField.GetValue(menu) as Dictionary<ManagementMenu.ManagementMenuToggleInfo, ManagementMenu.ScreenData>;
                if (map == null) return;
                root = new GameObject("RDSFleetScreen", typeof(RectTransform));
                root.SetActive(false);
                // Use the game's explicit overlay canvas, not a screen-specific container.
                var manager = GameScreenManager.Instance;
                var overlay = manager == null ? null : manager.GetParent(GameScreenManager.UIRenderTarget.ScreenSpaceOverlay);
                var parent = overlay != null && overlay.activeInHierarchy ? overlay.transform : menu.vitalsScreen.transform.parent;
                root.transform.SetParent(parent, false);
                root.AddComponent<LayoutElement>().ignoreLayout = true;
                var rect = root.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
                rect.localScale = Vector3.one;
                var background = root.AddComponent<Image>();
                background.color = new Color(0.19f, 0.22f, 0.29f, 1f);
                var created = root.AddComponent<FleetScreen>();
                var info = new ManagementMenu.ManagementMenuToggleInfo(RdsLocalization.Get("fleet.menu.flydos", "Flydos"),
                    "OverviewUI_jobs_icon", null, global::Action.NumActions, RdsLocalization.Get("fleet.menu.manage_your_flydo_fleet", "Manage your Flydo fleet"));
                info.getTooltipText = () => new List<Tuple<string, TextStyleSetting>>
                {
                    new Tuple<string, TextStyleSetting>(HasFleetAssets()
                        ? RdsLocalization.Get("fleet.menu.manage_your_flydo_fleet", "Manage your Flydo fleet")
                        : RdsLocalization.Get("fleet.menu.unavailable", "Build a Flydo Docking Station or create a Flydo to unlock fleet management."),
                        ToolTipScreen.Instance.defaultTooltipBodyStyle)
                };
                var entry = new ManagementMenu.ScreenData { screen = created, toggleInfo = info, tabIdx = 8, cancelHandler = null };
                int index = __0.FindIndex(x => x.hotKey == global::Action.ManageReport);
                if (index < 0) index = __0.Count;
                map.Add(info, entry);
                try { __0.Insert(index, info); }
                catch { map.Remove(info); throw; }
                owner = menu; screen = created; data = entry;
                Debug.Log("[RobotDockingStation] FleetMenu registered parent=" + parent.name + " active=" + parent.gameObject.activeInHierarchy);
            }
            catch (Exception error)
            {
                if (root != null) UnityEngine.Object.Destroy(root);
                Debug.LogWarning("[RobotDockingStation] Fleet menu registration failed: " + error);
            }
        }
        // The native menu builds the toggle after our registration prefix.
        private static void Postfix(KIconToggleMenu __instance)
        {
            if (ReferenceEquals(__instance, owner)) RefreshAvailability();
        }

        internal static bool HasFleetAssets()
        {
            foreach (var dock in DockingStation.All)
                if (dock != null) return true;
            foreach (var robot in BoosterInstallation.Live)
                if (robot != null && robot.Alive) return true;
            return false;
        }

        internal static void RefreshAvailability()
        {
            if (!Ready) return;
            bool available = HasFleetAssets();
            if (!available && IsFleetActive) Close();
            var toggle = data.toggleInfo.toggle;
            toggle.interactable = available;
            var visual = toggle.GetComponentInChildren<ImageToggleState>();
            if (visual != null)
            {
                if (available) visual.SetActiveState(IsFleetActive);
                else visual.SetDisabled();
            }
            toggle.soundPlayer.AcceptClickCondition = () => HasFleetAssets() || IsFleetActive;
        }

        internal static void Open(BoosterInstallation robot)
        {
            if (!Ready || robot == null || !HasFleetAssets()) return;
            screen.SelectRobot(robot);
            if (!ReferenceEquals(ActiveField.GetValue(owner), data)) owner.ToggleScreen(data);
        }
        // Request a refresh on the next UI update; never rebuild controls inside a simulation callback.
        internal static void NotifyBoosterChanged()
        {
            if (Ready && screen.gameObject.activeInHierarchy) screen.RequestImmediateRefresh();
        }
        internal static bool IsFleetActive => Ready && ReferenceEquals(ActiveField.GetValue(owner), data);
        internal static bool OwnsPause(SpeedControlScreen controller) =>
            Ready && screen.gameObject.activeInHierarchy && screen.OwnsPause(controller);

        // Keep the native management navigation above our opaque fullscreen surface.
        internal static void PlaceFullscreen(FleetScreen fleet)
        {
            var root = fleet.transform;
            var rect = fleet.GetComponent<RectTransform>();
            var branch = owner == null ? null : owner.transform;
            while (branch != null && branch.parent != root.parent) branch = branch.parent;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            root.SetAsLastSibling();
            if (branch != null && branch != root)
            {
                root.SetSiblingIndex(branch.GetSiblingIndex());
            }
            else
            {
                // Different canvas hierarchy: keep the navigation strip unobstructed.
                rect.offsetMax = new Vector2(0,-48f);
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FleetMenu fullscreen navShared=" + (branch != null) + " sibling=" + root.GetSiblingIndex());
        }
        internal static void Close()
        {
            if (Ready && ReferenceEquals(ActiveField.GetValue(owner), data)) owner.CloseAll();
        }
        internal static int ForgetSession(bool all)
        {
            if (!all && owner != null && screen != null) return 0;
            if (ReferenceEquals(owner, null) && ReferenceEquals(screen, null) && ReferenceEquals(data, null)) return 0;
            screen = null;
            data = null;
            owner = null;
            return 1;
        }

        // The native menu owns its map/toggle list. Only drop our static
        // references here, and never let late cleanup of an old screen clear
        // the registration of a newer one.
        internal static void ForgetScreen(FleetScreen destroyed)
        {
            if (!ReferenceEquals(screen, destroyed)) return;
            screen = null;
            data = null;
            owner = null;
        }
    }

    // Native lifecycle and refresh boundaries, matching the research menu.
    [HarmonyPatch(typeof(ManagementMenu), "OnSpawn")]
    internal static class FleetMenuSpawnAvailability
    {
        private static void Postfix(ManagementMenu __instance)
        {
            if (__instance == ManagementMenu.Instance) FleetMenu.RefreshAvailability();
        }
    }

    [HarmonyPatch(typeof(ManagementMenu), nameof(ManagementMenu.Refresh))]
    internal static class FleetMenuNativeAvailability
    {
        private static void Postfix(ManagementMenu __instance)
        {
            if (__instance == ManagementMenu.Instance) FleetMenu.RefreshAvailability();
        }
    }

    [HarmonyPatch(typeof(ManagementMenu), nameof(ManagementMenu.IsFullscreenUIActive))]
    internal static class FleetFullscreenRegistration
    {
        private static void Postfix(ManagementMenu __instance, ref bool __result)
        {
            if (!__result && __instance == ManagementMenu.Instance && FleetMenu.IsFleetActive)
                __result = true;
        }
    }

    [HarmonyPatch(typeof(ManagementMenu), nameof(ManagementMenu.ToggleScreen))]
    internal static class FleetToggleDiagnostic
    {
        private static bool Prefix(ManagementMenu.ScreenData screenData)
        {
            if (screenData == null || !(screenData.screen is FleetScreen)) return true;
            // Allow an already open screen to close even if the last asset vanished.
            if (!FleetMenu.IsFleetActive && !FleetMenu.HasFleetAssets())
            {
                FleetMenu.RefreshAvailability();
                return false;
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FleetMenu native ToggleScreen invoked");
            return true;
        }
    }

    // Prevent manual speed controls from consuming the fleet's counted pause.
    // Native Pause/Unpause calls by other systems remain untouched.
    [HarmonyPatch(typeof(SpeedControlScreen), nameof(SpeedControlScreen.TogglePause))]
    internal static class FleetPauseToggle
    {
        private static bool Prefix(SpeedControlScreen __instance) => !FleetMenu.OwnsPause(__instance);
    }

    [HarmonyPatch(typeof(SpeedControlScreen), nameof(SpeedControlScreen.OnKeyDown))]
    internal static class FleetPauseSpeedKeys
    {
        private static bool Prefix(SpeedControlScreen __instance, KButtonEvent e)
        {
            if (!FleetMenu.OwnsPause(__instance)) return true;
            return !(e.TryConsume(global::Action.TogglePause) || e.TryConsume(global::Action.CycleSpeed)
                || e.TryConsume(global::Action.SpeedUp) || e.TryConsume(global::Action.SlowDown));
        }
    }

    // Hover highlights prerequisite paths.
    public sealed class FleetSkillHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        internal System.Action Enter, Exit, Press;
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Press?.Invoke();
        }
        public void OnPointerEnter(PointerEventData eventData) => Enter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => Exit?.Invoke();
    }

    public sealed class FleetScreen : KScreen
    {
        private GameObject content;
        private BoosterInstallation selectedRobot;
        private BoosterInstallation dismantleConfirm;
        private BoosterInstallation swapSelectionRobot;
        private Tag swapSelectionTag;
        private void ClearSwapSelection()
        { swapSelectionRobot = null; swapSelectionTag = Tag.Invalid; }

        // Transient editor, independent of the periodically rebuilt content.
        private GameObject renameOverlay;
        private bool renameEditing;
        private BoosterInstallation renameTarget;
        private TMPro.TMP_InputField renameInput;
        private TMPro.TMP_Text renameStatus;
        private static readonly System.Reflection.FieldInfo NativeTitleField =
            AccessTools.Field(typeof(DetailsScreen), "TabTitle");
        // UI-only selection, independent of the robot whose profile is open.
        private readonly HashSet<BoosterInstallation> batchSelection = new HashSet<BoosterInstallation>();
        private Dictionary<BoosterInstallation, int> batchDismantleConfirm;
        private string batchResult;
        private string signature;
        private TMPro.TMP_Text xpLabel;
        private int displayedExperience = -1;
        private readonly TMPro.TMP_Text[] statValues = new TMPro.TMP_Text[5];
        private readonly RectTransform[] statFills = new RectTransform[5];
        private Storage selectedCargo;
        private ToolTip powerTip, batteryTip, speedTip, workTip;
        private string lastWorkTip;
        private TMPro.TMP_Text workModifierLabel;
        private StandardWorker selectedWorker;
        private string lastSpeedTip;
        private TMPro.TMP_Text speedModifierLabel;
        private sealed class FleetRowTelemetry
        {
            internal BoosterInstallation Robot;
            internal Health Health;
            internal RobotElectroBankMonitor.Instance Monitor;
            internal TMPro.TMP_Text Energy, Integrity, Subtitle;
            internal RectTransform EnergyFill, HealthFill;
            internal Image HealthImage, Background;
        }
        private readonly List<FleetRowTelemetry> fleetRowTelemetry = new List<FleetRowTelemetry>();
        private string lastBatteryTip;
        private string lastPowerTip;
        private Navigator selectedNavigator;
        private AttributeInstance selectedCarry;
        private float nextRefresh;
        private ScrollRect fleetScroll;
        private string fleetListKey;
        private GameObject detachedFleetViewport;
        private GameObject cachedTreePanel, detachedTreePanel;
        private string treeLayoutKey;
        private sealed class SkillNodeView
        {
            internal Image Background, Icon;
            internal Material NormalMaterial;
            internal UnityEngine.UI.Button Button;
            internal ToolTip Tip;
            internal string TipText;
        }
        private readonly Dictionary<int, SkillNodeView> skillNodes = new Dictionary<int, SkillNodeView>();
        private BoosterInstallation boundTreeRobot;
        private SpeedControlScreen pauseOwner;

        internal bool OwnsPause(SpeedControlScreen controller) => pauseOwner != null && ReferenceEquals(pauseOwner, controller);

        private void AcquireFleetPause()
        {
            var controller = SpeedControlScreen.Instance;
            if (OwnsPause(controller)) return;
            ReleaseFleetPause();
            if (controller == null) return;
            bool wasPaused = controller.IsPaused;
            int speed = controller.GetSpeed();
            // Pause increments the native counter even when already paused.
            // Its matching Unpause restores the previous native speed only at zero.
            pauseOwner = controller;
            controller.Pause(false);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FleetLifecycle pause=acquired previousPaused=" + wasPaused + " speed=" + speed);
        }

        private void ReleaseFleetPause()
        {
            var controller = pauseOwner;
            pauseOwner = null;
            if (controller == null || !ReferenceEquals(controller, SpeedControlScreen.Instance) || Game.IsQuitting()) return;
            try
            {
                controller.Unpause(false);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] FleetLifecycle pause=released paused=" + controller.IsPaused + " speed=" + controller.GetSpeed());
            }
            catch (Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] FleetLifecycle pause release failed: " + error);
            }
        }
        private ScrollRect detailScroll;
        private ScrollRect boosterScroll;
        private readonly Dictionary<int, Image> skillBorders = new Dictionary<int, Image>();
        private readonly List<System.Tuple<int,int,MaskableGraphic>> skillWires = new List<System.Tuple<int,int,MaskableGraphic>>();
        private static readonly Color[] BranchColors = { new Color(.82f,.66f,.43f), new Color(.48f,.75f,.59f), new Color(.48f,.71f,.86f), new Color(.73f,.59f,.83f) };
        private static Color WireColor(int id) => BranchColors[Math.Min(id / 5, 3)];
        private static readonly Color HoverColor = new Color(1f,.73f,.32f,1f);
        private static readonly Color BorderColor = new Color(.08f,.09f,.11f,1f);
        private void Highlight(int id)
        {
            var chain = new HashSet<int>();
            if (id >= 0) CollectRequirements(id, chain);
            foreach (var pair in skillBorders) if (pair.Value != null) pair.Value.color = chain.Contains(pair.Key) ? (nativeStyleRead ? nativeHover : HoverColor) : (nativeStyleRead ? Color.clear : BorderColor);
            foreach (var wire in skillWires)
            {
                if (wire.Item3 == null) continue;
                // Shared aquatic stem belongs to either outgoing prerequisite, not the root alone.
                bool active = wire.Item1 == 10 && wire.Item2 == 10
                    ? chain.Contains(14) || chain.Contains(12)
                    : chain.Contains(wire.Item1) && chain.Contains(wire.Item2);
                if (wire.Item3 is UILineRenderer line)
                {
                    var color = active ? nativeLineActive : nativeLineDefault;
                    int thickness = active ? 4 : 2;
                    if (line.color != color || line.LineThickness != thickness)
                    {
                        line.color = color;
                        line.LineThickness = thickness;
                        line.SetAllDirty();
                    }
                }
                else wire.Item3.color = active ? HoverColor : WireColor(wire.Item1);
            }
        }
        private static void CollectRequirements(int id, HashSet<int> chain)
        {
            if (!chain.Add(id)) return;
            foreach (int req in UpgradePreview.Requirements(id)) CollectRequirements(req,chain);
        }
        private static readonly Color SkillLearnedColor = new Color(.48f,.26f,.37f,1f);
        private static readonly Dictionary<int, Sprite> skillIcons = new Dictionary<int, Sprite>();
        private TMPro.TMP_Text nativeSkillText;
        private float nodeWidth = 350f, nodeHeight = 48f, rowPitch = 80f;
        private bool nativeStyleRead;
        private Image nativeSkillBackground, nativeSkillHighlight;
        private Color nativeLearned, nativeAvailable, nativeLocked, nativeHover;
        private Color nativeLineDefault, nativeLineActive;
        private System.Action nativeHoverSound;
        private Material nativeIconNormal, nativeIconDesaturated;
        private float nativeIconWidth = 48f, nativeIconHeight = 48f, nativePadding = 4f, nativeIconGap = 8f;
        private float nativeColumnWidth = 356f, nativeColumnGap = 32f, nativeMargin = 32f;
        private Vector2 nativeHighlightExpansion = new Vector2(4f,4f);

        private bool cameraControlSaved;
        private bool previousCameraLock;
        private CameraController lockedCamera;

        private void AcquireCameraControl()
        {
            var camera = CameraController.Instance;
            if (cameraControlSaved && ReferenceEquals(lockedCamera, camera) && camera != null) return;
            ReleaseCameraControl();
            if (camera == null) return;
            previousCameraLock = camera.DisableUserCameraControl;
            lockedCamera = camera;
            cameraControlSaved = true;
            camera.DisableUserCameraControl = true;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FleetLifecycle camera=acquired previous=" + previousCameraLock);
        }

        private void ReleaseCameraControl()
        {
            if (!cameraControlSaved) return;
            var camera = lockedCamera;
            bool previous = previousCameraLock;
            cameraControlSaved = false;
            lockedCamera = null;
            // Restore only the controller we captured, and only while its
            // value still equals the value RDS applied. Never touch a new
            // controller created for another colony.
            bool restored = camera != null && camera.DisableUserCameraControl;
            if (restored) camera.DisableUserCameraControl = previous;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FleetLifecycle camera=" + (restored ? "restored" : "skipped") + " previous=" + previous);
        }
        private int worldFilter = int.MinValue;
        private bool orderByCartridge; // UI-only; does not change batch scope or save data.
        // Transient presentation state; never serialized.
        private bool individualCommandsOpen = true;
        private bool collectiveCommandsOpen = true;
        // UI-only state: collapsing a group never changes its robots or command scope.
        private readonly HashSet<int> collapsedWorlds = new HashSet<int>();
        public override float GetSortKey() => 20f;
        private static List<BoosterInstallation> Robots() => BoosterInstallation.Live.Where(r => r != null && r.Alive)
            .OrderBy(r => r.gameObject.GetMyWorldId()).ThenBy(r => r.gameObject.GetProperName()).ThenBy(r => r.GetInstanceID()).ToList();
        private static ClusterGridEntity WorldEntity(int id)
        {
            var world = ClusterManager.Instance == null ? null : ClusterManager.Instance.GetWorld(id);
            return world == null ? null : world.GetComponent<ClusterGridEntity>();
        }
        private static string WorldName(int id)
        {
            var entity = WorldEntity(id);
            return entity == null ? string.Format(RdsLocalization.Get("fleet.world.fallback", "World {0}"), id) : entity.Name.ToString();
        }
        private static int BatteryCount(BoosterInstallation r)
        {
            var m = r.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            return m != null && m.electroBankStorage != null ? m.electroBankStorage.Count : 0;
        }
        private static bool Powered(BoosterInstallation r)
        {
            var m = r.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (m == null || m.electroBankStorage == null) return false;
            foreach (var item in m.electroBankStorage.items)
            {
                if (item == null) continue;
                var bank = item.GetComponent<Electrobank>();
                if (bank != null && bank.Charge > 0f) return true;
            }
            return false;
        }
        private static string Status(BoosterInstallation r) => r.SkillResetRequested ? r.SkillResetStatus : r.RepairRequested ? r.RepairStatus : r.DismantleRequested ? r.DismantleStatus : r.HibernationRequested ? r.HibernationStatus : Powered(r) ? RdsLocalization.Get("fleet.status.powered", "Powered") : RdsLocalization.Get("fleet.status.no_power", "No power");
        private static string BoosterState(BoosterInstallation r)
        {
            if (r.SkillResetRequested || r.DismantleRequested || r.RepairRequested) return r.Installed;
            if (r.ExternalSlot()) return RdsLocalization.Get("fleet.status.external_system", "External system");
            if (r.MaintenanceRequested) return r.MaintenanceStatus + ": " +
                (r.ReplacementRequested ? BoosterInstallation.Name(r.ReplacementFrom) + " → " + BoosterInstallation.Name(r.Desired) :
                    r.RemovalRequested ? BoosterInstallation.Name(r.RemovalTag) : BoosterInstallation.Name(r.Desired)) + " [" + r.Installed + "]";
            if (r.Occupied) return r.Installed;
            if (r.Desired.IsValid) return (r.HasDock() ? RdsLocalization.Get("fleet.status.pending", "Pending: ") : RdsLocalization.Get("fleet.status.suspended", "Suspended: ")) + BoosterInstallation.Name(r.Desired);
            return RdsLocalization.Get("fleet.status.empty_slot", "Empty slot");
        }
        internal void SelectRobot(BoosterInstallation robot)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetSelection);
            ClearSwapSelection();
            CloseRename();
            dismantleConfirm = null;
            batchDismantleConfirm = null;
            selectedRobot = robot;
            if (robot != null && worldFilter != int.MinValue && worldFilter != robot.gameObject.GetMyWorldId())
            {
                worldFilter = int.MinValue;
                batchSelection.Clear();
                batchResult = null;
            }
            signature = null;
            if (gameObject.activeInHierarchy) Refresh();
        }
        protected override void OnShow(bool show)
        {
            try
            {
                base.OnShow(show);
                ClearSwapSelection();
                CloseRename();
                dismantleConfirm = null;
                batchDismantleConfirm = null;
                if (show)
                {
                    individualCommandsOpen = true;
                    collectiveCommandsOpen = true;
                    ConsumeMouseScroll = true;
                    var manager = GameScreenManager.Instance;
                    var overlay = manager == null ? null : manager.GetParent(GameScreenManager.UIRenderTarget.ScreenSpaceOverlay);
                    if (!gameObject.activeInHierarchy && overlay != null && overlay.activeInHierarchy)
                        transform.SetParent(overlay.transform, false);
                    FleetMenu.PlaceFullscreen(this);
                    AcquireCameraControl();
                    AcquireFleetPause();
                    PerformanceProbe.ForceCanvasUpdate();
                    var bounds = GetComponent<RectTransform>().rect;
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] FleetMenu opening active=" + gameObject.activeInHierarchy + " parent=" + transform.parent.name + " size=" + bounds.width + "x" + bounds.height);
                    signature = null;
                    // Rebuild on each open; cache lives only within one open session.
                    fleetListKey = null;
                    treeLayoutKey = null;
                    refreshFailed = false;
                    Refresh();
                }
            }
            catch
            {
                if (show)
                {
                    try { ReleaseCameraControl(); }
                    finally { ReleaseFleetPause(); }
                }
                throw;
            }
            finally
            {
                if (!show)
                {
                    try { ReleaseCameraControl(); }
                    finally { ReleaseFleetPause(); }
                }
            }
            LifecycleProbe.Boundary(show ? "fleet_open" : "fleet_close");
        }
        internal void RequestImmediateRefresh() => nextRefresh = 0f;
        public override void ScreenUpdate(bool topLevel)
        {
            if (!gameObject.activeInHierarchy) return;
            // A native teardown may destroy the overlay without a cancel event.
            if (renameEditing && renameOverlay == null) CloseRename();
            if (refreshFailed || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.75f;
            Refresh();
        }
        public override void OnKeyDown(KButtonEvent e)
        {
            if (renameOverlay != null)
            {
                if (e.TryConsume(global::Action.Escape)) { CloseRename(); RequestImmediateRefresh(); }
                e.Consumed = true;
                return;
            }
            base.OnKeyDown(e);
        }
        public override void OnKeyUp(KButtonEvent e)
        {
            if (renameOverlay != null) { e.Consumed = true; return; }
            base.OnKeyUp(e);
        }
        protected override void OnDeactivate()
        {
            try { base.OnDeactivate(); }
            finally { ReleaseFleetPause(); }
        }
        protected override void OnCleanUp()
        {
            try { CloseRename(); }
            finally
            {
                try { ReleaseCameraControl(); }
                finally
                {
                    try { ReleaseFleetPause(); }
                    finally
                    {
                        FleetMenu.ForgetScreen(this);
                        base.OnCleanUp();
                    }
                }
            }
        }

        private static Sprite RenameSprite()
        {
            try
            {
                var details = DetailsScreen.Instance;
                if (details == null || NativeTitleField == null) return null;
                var title = NativeTitleField.GetValue(details) as EditableTitleBar;
                var button = title == null ? null : title.editNameButton;
                return button == null || button.fgImage == null ? null : button.fgImage.sprite;
            }
            catch (Exception) { return null; }
        }
        private bool CanRename(BoosterInstallation robot) =>
            robot != null && robot == selectedRobot && robot.Alive &&
            BoosterInstallation.Live.Contains(robot) && robot.GetComponent<UserNameable>() != null;

        private void OpenRename(BoosterInstallation robot)
        {
            if (renameOverlay != null || !CanRename(robot) || KScreenManager.Instance == null) return;
            if (renameEditing) CloseRename();
            try
            {
                renameTarget = robot;
                renameOverlay = Region(transform, "RDSRenameOverlay", Vector2.zero, Vector2.one, new Color(0f,0f,0f,.62f));
                renameOverlay.GetComponent<Image>().raycastTarget = true;
                renameOverlay.transform.SetAsLastSibling();
                // Relative layout; keep the editor outside content so refresh cannot destroy input.
                var dialog = Area(renameOverlay.transform,"RenameDialog",.27f,.36f,.73f,.64f,PanelColor,3);
                dialog.GetComponent<Image>().raycastTarget = true;
                FitText(dialog.transform,"RenameTitle",RdsLocalization.WithNativeNames("fleet.rename.rename_flydo", "Rename Flydo", RdsLocalization.Get("fleet.rename.rename_flydo.native_format", "Rename: {0}"), "STRINGS.ROBOTS.MODELS.FLYDO.NAME"),.05f,.73f,.95f,.98f,23f,TMPro.TextAlignmentOptions.Center,Color.white);
                string current = STRINGS.UI.StripLinkFormatting(robot.gameObject.GetProperName());
                var slot = Area(dialog.transform,"Input",.07f,.42f,.93f,.71f,Color.clear,2);
                var panel = Line();
                GameObject fieldControl = null;
                panel.AddChild(new PTextField { Text = current, MinWidth = 100, MaxLength = Math.Max(64,current.Length) }
                    .AddOnRealize(g => { fieldControl = g; renameInput = g.GetComponentInChildren<TMPro.TMP_InputField>(true); }));
                var fieldRoot = panel.Build();
                fieldRoot.transform.SetParent(slot.transform,false);
                var rect = fieldRoot.GetComponent<RectTransform>();
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                if (renameInput == null || fieldControl == null) throw new InvalidOperationException("Rename input unavailable");
                // Preserve the complete PLib field, including its input routing and visuals.
                var inputRect = fieldControl.GetComponent<RectTransform>();
                fieldControl.transform.SetParent(slot.transform,false);
                inputRect.anchorMin = Vector2.zero; inputRect.anchorMax = Vector2.one;
                inputRect.offsetMin = inputRect.offsetMax = Vector2.zero;
                fieldRoot.SetActive(false);
                Destroy(fieldRoot);
                renameInput.contentType = TMPro.TMP_InputField.ContentType.Standard;
                renameInput.lineType = TMPro.TMP_InputField.LineType.SingleLine;
                renameInput.characterLimit = Math.Max(64,current.Length);
                renameInput.SetTextWithoutNotify(current);
                renameInput.onEndEdit.AddListener(_ => {
                    if (renameOverlay != null && renameInput != null && renameInput.wasCanceled)
                    { CloseRename(); RequestImmediateRefresh(); }
                });
                var status = Area(dialog.transform,"RenameStatus",.05f,.27f,.95f,.42f,Color.clear,0);
                FitText(status.transform,"Message"," ",0,0,1,1,14f,TMPro.TextAlignmentOptions.Center,new Color(1f,.72f,.58f));
                renameStatus = status.GetComponentInChildren<TMPro.TMP_Text>(true);
                var cancel = Area(dialog.transform,"Cancel",.07f,.05f,.48f,.25f,Accent,2);
                NativeActionButton(cancel,RdsLocalization.Get("fleet.rename.cancel", "Cancel"),()=>{ CloseRename(); RequestImmediateRefresh(); },16f);
                var confirm = Area(dialog.transform,"Confirm",.52f,.05f,.93f,.25f,Accent,2);
                NativeActionButton(confirm,RdsLocalization.Get("fleet.rename.confirm", "Confirm"),ConfirmRename,16f);
                renameEditing = true;
                SetIsEditing(true);
                renameInput.Select();
                renameInput.ActivateInputField();
            }
            catch (Exception error)
            {
                CloseRename();
                Debug.LogWarning("[RobotDockingStation] Fleet rename editor unavailable: " + error);
            }
        }
        private void ConfirmRename()
        {
            if (!CanRename(renameTarget) || renameInput == null)
            { CloseRename(); RequestImmediateRefresh(); return; }
            // Match the native title editor's sanitizers and reject whitespace-only names.
            string name = Localization.FilterDirtyWords(STRINGS.UI.StripLinkFormatting(renameInput.text)).Trim();
            if (string.IsNullOrEmpty(name))
            {
                if (renameStatus != null) renameStatus.text = RdsLocalization.Get("fleet.rename.enter_a_name", "Enter a name.");
                return;
            }
            var target = renameTarget;
            var native = target.GetComponent<UserNameable>();
            try
            {
                if (!string.Equals(native.savedName,name,StringComparison.Ordinal))
                {
                    native.SetName(name);
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] FlydoIdentity renamed robot=" + target.gameObject.GetInstanceID() + " name=" + name);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] Fleet rename failed: " + error);
                if (renameStatus != null) renameStatus.text = RdsLocalization.Get("fleet.rename.unable_to_rename", "Unable to rename.");
                return;
            }
            CloseRename();
            signature = null;
            Refresh();
        }
        private void CloseRename()
        {
            var overlay = renameOverlay;
            bool wasEditing = renameEditing;
            // Clear before destroying: onEndEdit may run synchronously.
            renameOverlay = null; renameTarget = null; renameInput = null; renameStatus = null;
            renameEditing = false;
            try
            {
                if (overlay != null)
                {
                    overlay.SetActive(false);
                    Destroy(overlay);
                }
            }
            finally
            {
                if (wasEditing && KScreenManager.Instance != null) SetIsEditing(false);
            }
        }

        private static void Label(PPanel panel, string text) => panel.AddChild(new PLabel { Text = text });
        private static void Button(PPanel panel, string text, System.Action action) => panel.AddChild(new PButton { Text = text, OnClick = _ => action() });
        private static PPanel Line() => new PPanel { Direction = PeterHan.PLib.UI.PanelDirection.Horizontal, Spacing = 8, Alignment = TextAnchor.MiddleLeft };
        private static GameObject Region(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = min; r.anchorMax = max; r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
            var image = go.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            return go;
        }
        private static void Place(PPanel panel, Transform parent, float x, float y, float fontSize = 0f)
        {
            var go = panel.Build(); go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0f, 1f); r.anchorMax = r.anchorMin; r.pivot = new Vector2(0f, 1f); r.anchoredPosition = new Vector2(x, -y);
            if (fontSize > 0f) foreach (var label in go.GetComponentsInChildren<TMPro.TMP_Text>(true)) { label.enableAutoSizing = false; label.fontSize = fontSize; }
            LayoutRebuilder.ForceRebuildLayoutImmediate(r);
            float width = LayoutUtility.GetPreferredWidth(r);
            float height = LayoutUtility.GetPreferredHeight(r);
            if (width > 0f) r.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (height > 0f) r.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }
        private static void Row(PPanel panel, Transform parent, float top, float height, Color color, Sprite sprite = null)
        {
            var bg = Region(parent, "Row", Vector2.zero, Vector2.one, color);
            var r = bg.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f); r.sizeDelta = new Vector2(-10f, height); r.anchoredPosition = new Vector2(0f, -top);
            if (sprite != null)
            {
                var icon = Region(bg.transform, "Icon", new Vector2(0f, .5f), new Vector2(0f, .5f), Color.white);
                var ir = icon.GetComponent<RectTransform>(); ir.sizeDelta = new Vector2(26f, 26f); ir.anchoredPosition = new Vector2(18f, 0f);
                var im = icon.GetComponent<Image>(); im.sprite = sprite; im.preserveAspect = true;
            }
            if (panel != null) Place(panel, bg.transform, sprite == null ? 8f : 36f, 5f, 16f);
        }
        private static Color WorldColor(int id)
        {
            var colors = ClusterManager.worldColors;
            if (id < 0 || colors == null || colors.Length == 0) return new Color(.35f,.40f,.48f,1f);
            var c = colors[id % colors.Length]; c.a = 1f; return c;
        }
        private void Focus(BoosterInstallation robot)
        {
            var selectTool = SelectTool.Instance;
            var camera = CameraController.Instance;
            var cluster = ClusterManager.Instance;
            if (robot == null || !robot.Alive || selectTool == null || camera == null || cluster == null) return;
            var selectable = robot.GetComponent<KSelectable>();
            if (selectable == null || !selectable.IsSelectable) return;
            var position = selectable.transform.position;
            position.z = -40f; // Same world-space focus plane as SelectTool.Focus.
            var world = cluster.GetWorldFromPosition(position);
            if (world == null) return;
            int worldId = world.id;
            FleetMenu.Close();

            // Native focus can be asynchronous across worlds. SetTargetPos clears
            // follow, and Select rejects objects outside the active world.
            // Finish in the native world-transition callback, not a frame poll.
            GameUtil.FocusCameraOnWorld(worldId, position, callback: () =>
            {
                if (camera == null || camera != CameraController.Instance ||
                    selectTool == null || selectTool != SelectTool.Instance ||
                    cluster == null || cluster != ClusterManager.Instance ||
                    FleetMenu.IsFleetActive || robot == null || !robot.Alive ||
                    selectable == null || !selectable.IsSelectable ||
                    cluster.activeWorldId != worldId || selectable.GetMyWorldId() != worldId) return;
                selectTool.Select(selectable);
                if (selectTool.selected != selectable || robot == null || !robot.Alive || selectable == null) return;
                camera.SetFollowTarget(robot.transform);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] FleetLifecycle locate follow=" +
                        (camera.followTarget == robot.transform) + " robot=" + robot.GetInstanceID() +
                        " world=" + worldId);
            });
        }
        private void Filter(int id)
        {
            dismantleConfirm = null;
            worldFilter = worldFilter == id ? int.MinValue : id;
            batchSelection.Clear();
            batchDismantleConfirm = null;
            batchResult = null;
            if (worldFilter != int.MinValue)
                foreach (var robot in Robots())
                    if (robot.gameObject.GetMyWorldId() == worldFilter) batchSelection.Add(robot);
            signature = null;
            Refresh();
            if (fleetScroll != null) fleetScroll.verticalNormalizedPosition = 1f;
        }
        private void ToggleWorldRows(int id)
        {
            if (!collapsedWorlds.Add(id)) collapsedWorlds.Remove(id);
            signature = null;
            Refresh();
        }
        private bool InBatchScope(BoosterInstallation robot) => robot != null && robot.Alive &&
            (worldFilter == int.MinValue || robot.gameObject.GetMyWorldId() == worldFilter);

        private void ToggleBatchRobot(BoosterInstallation robot)
        {
            if (!InBatchScope(robot)) return;
            if (!batchSelection.Add(robot)) batchSelection.Remove(robot);
            ClearBatchConfirmation();
            batchResult = null;
            signature = null;
            Refresh();
        }
        private void ClearBatchConfirmation()
        {
            batchDismantleConfirm = null;
            dismantleConfirm = null;
        }
        private BoosterInstallation[] BatchTargets() => batchSelection.Where(InBatchScope).ToArray();

        private void SelectAllInBatchScope()
        {
            ClearBatchConfirmation();
            batchSelection.Clear();
            // The world filter is the scope, not the row's collapse/scroll state.
            foreach (var robot in Robots())
                if (InBatchScope(robot)) batchSelection.Add(robot);
            batchResult = null;
            signature = null;
            Refresh();
        }
        private void SetBatchHibernation(bool requested)
        {
            ClearBatchConfirmation();
            var targets = BatchTargets().ToDictionary(r => r, r => r.gameObject.GetMyWorldId());
            int changed = 0, unchanged = 0, skipped = 0;
            foreach (var entry in targets)
            {
                var robot = entry.Key;
                if (!InBatchScope(robot) || !batchSelection.Contains(robot) ||
                    !BoosterInstallation.Live.Contains(robot) || robot.gameObject.GetMyWorldId() != entry.Value)
                { skipped++; continue; }
                if (robot.HibernationRequested == requested) { unchanged++; continue; }
                if (robot.SetHibernation(requested)) changed++; else skipped++;
            }
            batchResult = string.Format(RdsLocalization.Get("fleet.batch.hibernate_result", "Changed: {0} | Already set: {1} | Skipped: {2}"), changed, unchanged, skipped);
            Debug.Log("[RobotDockingStation] Hibernation batch world=" + worldFilter + " requested=" + requested + " changed=" + changed + " unchanged=" + unchanged + " skipped=" + skipped);
            signature = null;
            Refresh();
        }
        private void RequestBatchRepair()
        {
            ClearBatchConfirmation();
            var targets = BatchTargets();
            int changed = 0, pending = 0, skipped = 0;
            foreach (var robot in targets)
            {
                if (!InBatchScope(robot) || !batchSelection.Contains(robot) || !BoosterInstallation.Live.Contains(robot)) { skipped++; continue; }
                if (robot.RepairRequested) { pending++; continue; }
                if (robot.CanRequestRepair && robot.SetRepair(true)) changed++; else skipped++;
            }
            batchResult = string.Format(RdsLocalization.Get("fleet.batch.service_result", "Requested: {0} | Already pending: {1} | Skipped: {2}"), changed, pending, skipped);
            Debug.Log("[RobotDockingStation] StructuralRepair batch world=" + worldFilter + " requested=" + changed + " pending=" + pending + " skipped=" + skipped);
            signature = null;
            Refresh();
        }
        private void CancelBatchRepair()
        {
            ClearBatchConfirmation();
            var targets = BatchTargets().ToDictionary(r => r, r => r.gameObject.GetMyWorldId());
            int cancelled = 0, unchanged = 0, skipped = 0;
            foreach (var entry in targets)
            {
                var robot = entry.Key;
                if (!InBatchScope(robot) || !batchSelection.Contains(robot) ||
                    !BoosterInstallation.Live.Contains(robot) || robot.gameObject.GetMyWorldId() != entry.Value)
                { skipped++; continue; }
                if (!robot.RepairRequested) { unchanged++; continue; }
                if (robot.SetRepair(false)) cancelled++; else skipped++;
            }
            batchResult = string.Format(RdsLocalization.Get("fleet.batch.cancel_repair_result", "Cancelled: {0} | No request: {1} | Skipped: {2}"), cancelled, unchanged, skipped);
            Debug.Log("[RobotDockingStation] StructuralRepair batch cancel world=" + worldFilter + " cancelled=" + cancelled + " unchanged=" + unchanged + " skipped=" + skipped);
            signature = null;
            Refresh();
        }
        private void CancelBatchDismantle()
        {
            ClearBatchConfirmation();
            // Freeze the current checked selection and world before callbacks
            // can change it. Cancellation never expands to unselected robots.
            var targets = BatchTargets().ToDictionary(r => r, r => r.gameObject.GetMyWorldId());
            int cancelled = 0, unchanged = 0, skipped = 0;
            foreach (var entry in targets)
            {
                var robot = entry.Key;
                if (!InBatchScope(robot) || !batchSelection.Contains(robot) ||
                    !BoosterInstallation.Live.Contains(robot) || robot.gameObject.GetMyWorldId() != entry.Value)
                { skipped++; continue; }
                if (!robot.DismantleRequested) { unchanged++; continue; }
                if (robot.DismantleCommitStarted) { skipped++; continue; }
                if (robot.SetDismantle(false)) cancelled++; else skipped++;
            }
            batchResult = string.Format(RdsLocalization.Get("fleet.batch.cancel_dismantle_result", "Cancelled: {0} | No request: {1} | Skipped: {2}"), cancelled, unchanged, skipped);
            Debug.Log("[RobotDockingStation] Dismantle batch cancel world=" + worldFilter + " cancelled=" + cancelled + " unchanged=" + unchanged + " skipped=" + skipped);
            signature = null;
            Refresh();
        }
        private void BeginBatchDismantle()
        {
            ClearBatchConfirmation();
            // Freeze the explicit selection and world of each robot, never expand on confirmation.
            var targets = BatchTargets();
            if (!targets.Any(r => r.CanRequestDismantle)) return;
            batchDismantleConfirm = targets.ToDictionary(r => r, r => r.gameObject.GetMyWorldId());
            batchResult = null;
            signature = null;
            Refresh();
        }
        private void ConfirmBatchDismantle()
        {
            var targets = batchDismantleConfirm;
            ClearBatchConfirmation();
            if (targets == null) return;
            // Recheck the full frozen scope at click time, not only at the next UI refresh.
            if (targets.Count != batchSelection.Count || targets.Any(entry =>
                !InBatchScope(entry.Key) || !batchSelection.Contains(entry.Key) ||
                !BoosterInstallation.Live.Contains(entry.Key) || entry.Key.gameObject.GetMyWorldId() != entry.Value))
            {
                batchResult = RdsLocalization.Get("fleet.batch.selection_changed_confirm_again", "Selection changed. Confirm again.");
                signature = null;
                Refresh();
                return;
            }
            int changed = 0, pending = 0, skipped = 0;
            foreach (var entry in targets)
            {
                var robot = entry.Key;
                if (!InBatchScope(robot) || !batchSelection.Contains(robot) || robot.gameObject.GetMyWorldId() != entry.Value) { skipped++; continue; }
                if (robot.DismantleRequested) { pending++; continue; }
                if (robot.CanRequestDismantle && robot.SetDismantle(true)) changed++; else skipped++;
            }
            batchResult = string.Format(RdsLocalization.Get("fleet.batch.service_result", "Requested: {0} | Already pending: {1} | Skipped: {2}"), changed, pending, skipped);
            Debug.Log("[RobotDockingStation] Dismantle batch world=" + worldFilter + " requested=" + changed + " pending=" + pending + " skipped=" + skipped);
            signature = null;
            Refresh();
        }
        private static GameObject CommandSection(Transform parent, string name, float top, float height, Color color)
        {
            var section = Region(parent, name, new Vector2(0,1), Vector2.one, color);
            var rect = section.GetComponent<RectTransform>();
            rect.offsetMin = new Vector2(6,-top-height);
            rect.offsetMax = new Vector2(-6,-top);
            return section;
        }
        private void CommandHeader(Transform parent, string name, string title, float top, bool open, System.Action toggle)
        {
            var header = CommandSection(parent,name,top,30f,new Color(.32f,.35f,.42f,1f));
            FitText(header.transform,"Title",title,.03f,0,.89f,1,15f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
            FitText(header.transform,"Toggle",open ? "−" : "+",.89f,0,1,1,20f,TMPro.TextAlignmentOptions.Center,Color.white);
            Click(header,toggle);
            header.AddComponent<ToolTip>().SetSimpleTooltip(open ? RdsLocalization.Get("fleet.batch.collapse_commands", "Collapse commands") : RdsLocalization.Get("fleet.batch.expand_commands", "Expand commands"));
        }
        private void BuildWorldCommands(Transform listArea, List<BoosterInstallation> visible)
        {
            var panel = Region(listArea,"WorldCommands",new Vector2(0,1),Vector2.one,new Color(.23f,.25f,.32f,1f));
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.offsetMin = new Vector2(6,-186f);
            panelRect.offsetMax = new Vector2(-6,-48f);
            var targets = BatchTargets();
            bool allWorld = worldFilter != int.MinValue && visible.Count > 0 && targets.Length == visible.Count;
            int eligible = targets.Count(r => r.CanRequestDismantle);
            int pending = targets.Count(r => r.DismantleRequested);
            bool canCancelDismantle = targets.Any(r => r.DismantleRequested && !r.DismantleCommitStarted);
            int repairEligible = targets.Count(r => r.CanRequestRepair);
            bool canCancelRepair = targets.Any(r => r.RepairRequested);
            bool wakeSelected = targets.Any(r => r.HibernationRequested);
            FitText(panel.transform,"Scope",string.Format(RdsLocalization.Get("fleet.batch.scope", "{0} | Selected: {1}"), worldFilter == int.MinValue ? RdsLocalization.Get("fleet.batch.manual_selection", "Manual selection") : WorldName(worldFilter), targets.Length),0,.80f,1,1,15f,TMPro.TextAlignmentOptions.Center,Color.white);
            FitText(panel.transform,"Counts",string.Format(RdsLocalization.Get("fleet.batch.eligibility", "Repairable: {0} | Dism. eligible: {1} | Pending: {2}"), repairEligible, eligible, pending),0,.62f,1,.80f,13f,TMPro.TextAlignmentOptions.Center,Color.white);
            if (batchDismantleConfirm != null)
            {
                FitText(panel.transform,"Warning",RdsLocalization.Get("fleet.batch.permanent_loss_of_xp_and_skills", "Permanent loss of XP and skills!"),0,.40f,1,.62f,14f,TMPro.TextAlignmentOptions.Center,new Color(1f,.72f,.58f));
                var back = Area(panel.transform,"BatchBack",0,.18f,.36f,.40f,Accent,2);
                NativeActionButton(back,RdsLocalization.Get("fleet.batch.back", "Back"),()=>{ ClearBatchConfirmation(); signature=null; Refresh(); });
                var confirm = Area(panel.transform,"BatchConfirm",.36f,.18f,1,.40f,new Color(.48f,.23f,.23f,1f),2);
                NativeActionButton(confirm,string.Format(RdsLocalization.Get("fleet.batch.confirm_count", "Confirm {0}"), batchDismantleConfirm.Count),ConfirmBatchDismantle,14f,true,true);
                confirm.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.requests_only_the_confirmed_selection_each_flydo", "Requests only the confirmed selection. Each Flydo needs a dock and technical work; unavailable robots are skipped."));
            }
            else
            {
                var sleep = Area(panel.transform,"HibernateAll",0,.40f,.5f,.62f,targets.Length > 0 ? Accent : PanelColor,2);
                // In mixed selections, wake the sleeping robots first. The
                // captured action never hibernates awake robots on that click.
                if (wakeSelected)
                    NativeActionButton(sleep,allWorld ? RdsLocalization.Get("fleet.batch.wake_all", "Wake all") : RdsLocalization.Get("fleet.batch.wake_selected", "Wake selected"),()=>SetBatchHibernation(false),14f,true);
                else
                    NativeActionButton(sleep,allWorld ? RdsLocalization.Get("fleet.batch.hibernate_all", "Hibernate all") : RdsLocalization.Get("fleet.batch.hibernate_selected", "Hibernate selected"),()=>SetBatchHibernation(true),14f,targets.Length > 0);
                sleep.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.hibernate_toggle_tooltip", "Wake sleeping or returning selected Flydos first. Otherwise, request hibernation for the selection."));
                bool canSelectAll = visible.Count > targets.Length;
                var selectAll = Area(panel.transform,"SelectAllBatch",.5f,.40f,1,.62f,canSelectAll ? Accent : PanelColor,2);
                NativeActionButton(selectAll,RdsLocalization.Get("fleet.batch.select_all", "Select all"),SelectAllInBatchScope,14f,canSelectAll);
                selectAll.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.select_all_tooltip", "Select all Flydos in the current asteroid filter, including collapsed groups. No work orders are issued."));
                var repair = Area(panel.transform,"RepairBatch",0,.18f,.5f,.40f,canCancelRepair || repairEligible > 0 ? Accent : PanelColor,2);
                if (canCancelRepair)
                {
                    NativeActionButton(repair,RdsLocalization.Get("fleet.profile.cancel_repair", "Cancel repair"),CancelBatchRepair,14f,true);
                    repair.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.cancel_repair_tooltip", "Cancel pending repairs for selected Flydos. Completed repairs are not reversed."));
                }
                else
                {
                    NativeActionButton(repair,allWorld ? RdsLocalization.Get("fleet.batch.repair_all", "Repair all") : RdsLocalization.Get("fleet.batch.repair_selected", "Repair selected"),RequestBatchRepair,14f,repairEligible > 0);
                    repair.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.requests_repair_for_eligible_selected_flydos_healthy", "Requests repair for eligible selected Flydos. Healthy, unavailable and already pending units are skipped."));
                }
                // Reuse the same control slot. If the selection contains pending
                // cancellable requests, cancellation takes priority over new work.
                var dismantle = Area(panel.transform,"DismantleBatch",.5f,.18f,1,.40f,
                    canCancelDismantle ? Accent : eligible > 0 ? new Color(.48f,.23f,.23f,1f) : PanelColor,2);
                if (canCancelDismantle)
                {
                    NativeActionButton(dismantle,RdsLocalization.Get("fleet.batch.cancel_dismantle", "Cancel dismantling"),CancelBatchDismantle,14f,true);
                    dismantle.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.cancel_dismantle_tooltip", "Cancel pending dismantling for selected Flydos. Completed or irreversible operations cannot be undone."));
                }
                else
                {
                    NativeActionButton(dismantle,allWorld ? RdsLocalization.Get("fleet.batch.dismantle_all", "Dismantle all") : RdsLocalization.Get("fleet.batch.dismantle_selected", "Dismantle selected"),BeginBatchDismantle,14f,eligible > 0,true);
                    dismantle.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.batch.permanent_dismantling_with_confirmation_60_s_of", "Permanent dismantling with confirmation. 60 s of technical work per Flydo at a powered dock. XP and skills are lost."));
                }
            }
            FitText(panel.transform,"Result",batchResult ?? RdsLocalization.Get("fleet.batch.check_boxes_in_the_list", "Check boxes in the list."),0,0,.82f,.18f,12f,TMPro.TextAlignmentOptions.Center,Color.white);
            var clear = Area(panel.transform,"ClearSelection",.82f,0,1,.18f,Accent,2);
            NativeActionButton(clear,RdsLocalization.Get("fleet.batch.clear", "Clear"),()=>{ batchSelection.Clear(); ClearBatchConfirmation(); batchResult=null; signature=null; Refresh(); },12f);
        }
        // Only the presentation changes: all nodes remain read-only previews.
        private static readonly Color PanelColor = new Color(.23f,.25f,.32f,1f);
        private static readonly Color Accent = new Color(.48f,.26f,.37f,1f);
        private static GameObject Area(Transform parent, string name, float x0, float y0, float x1, float y1, Color color, float inset = 0)
        {
            var go = Region(parent, name, new Vector2(x0,y0), new Vector2(x1,y1), color);
            var r = go.GetComponent<RectTransform>(); r.offsetMin = new Vector2(inset,inset); r.offsetMax = new Vector2(-inset,-inset);
            return go;
        }
        private static void TextAt(Transform parent, string text, float x, float y, float fontSize = 16f)
        {
            var line = Line(); Label(line,text); Place(line,parent,x,y,fontSize);
        }
        private static ColorStyleSetting dismantleButtonStyle;
        private static ColorStyleSetting DismantleButtonStyle()
        {
            if (dismantleButtonStyle == null)
            {
                dismantleButtonStyle = UnityEngine.Object.Instantiate(PUITuning.Colors.ButtonPinkStyle);
                dismantleButtonStyle.inactiveColor = new Color(.65f,.23f,.23f,1f);
                dismantleButtonStyle.hoverColor = new Color(.78f,.32f,.32f,1f);
                dismantleButtonStyle.activeColor = new Color(.90f,.43f,.43f,1f);
            }
            return dismantleButtonStyle;
        }
        // Same PLib button skin as All asteroids. Keep the existing slot and command callback.
        private static void NativeActionButton(GameObject slot, string text, System.Action action, float fontSize = 14f, bool enabled = true, bool destructive = false)
        {
            var panel = Line();
            GameObject realized = null;
            panel.AddChild(new PButton { Text = text, Color = destructive ? DismantleButtonStyle() : PUITuning.Colors.ButtonPinkStyle, OnClick = _ => { if (enabled) action(); } }
                .AddOnRealize(g => realized = g));
            var root = panel.Build();
            root.transform.SetParent(slot.transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            // The PLib panel owns its layout; stretch the realized control directly in the slot.
            if (realized != null)
            {
                realized.transform.SetParent(slot.transform, false);
                var buttonRect = realized.GetComponent<RectTransform>();
                buttonRect.anchorMin = Vector2.zero; buttonRect.anchorMax = Vector2.one;
                buttonRect.offsetMin = Vector2.one; buttonRect.offsetMax = -Vector2.one;
                root.SetActive(false);
                UnityEngine.Object.Destroy(root);
                var native = realized.GetComponentInChildren<KButton>(true);
                if (native != null) native.isInteractable = enabled;
                var unity = realized.GetComponentInChildren<UnityEngine.UI.Button>(true);
                if (unity != null) unity.interactable = enabled;
                foreach (var label in realized.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    label.enableAutoSizing = true; label.fontSizeMin = 10f; label.fontSizeMax = fontSize;
                    label.raycastTarget = false;
                }
            }
        }
        private static void Click(GameObject go, System.Action action)
        {
            var img = go.GetComponent<Image>(); img.raycastTarget = true;
            var btn = go.AddComponent<UnityEngine.UI.Button>(); btn.targetGraphic = img;
            btn.transition = UnityEngine.UI.Selectable.Transition.None; btn.onClick.AddListener(() => action());
        }
        private static Sprite ItemSprite(Tag tag)
        {
            var prefab = Assets.GetPrefab(tag);
            return SafeSprite(prefab);
        }
        // Native sprites only. Right-align up to three compact icons on the
        // existing subtitle line. No polling, texture copies or extra row height.
        private static float BuildRosterCartridges(Transform parent, int mask)
        {
            int count = 0;
            for (int i = 0; i < BoosterInstallation.Supported.Length; i++)
                if ((mask & (1 << (BoosterInstallation.Supported.Length - 1 - i))) != 0) count++;
            bool unknown = (mask & BoosterInstallation.FleetUnknownCartridge) != 0;
            int visibleCount = Mathf.Clamp(count + (unknown ? 1 : 0), 1, 3);
            // The collective checkbox occupies the last 27 UI units of the
            // row. Leave a fixed 36-unit gutter even at narrow resolutions.
            // Do not use IconAt here: its 3-unit padding on every side made
            // the tiny sprite much smaller than its hit area.
            const float rightGutter = 36f;
            const float gap = 4f;
            float rowWidth = ((RectTransform)parent).rect.width;
            float size = rowWidth > 0f
                ? Mathf.Clamp((rowWidth * .84f - rightGutter - 100f - gap * (visibleCount - 1)) / visibleCount, 18f, 30f)
                : 30f;
            float step = size + gap;
            float reserved = rightGutter + visibleCount * size + (visibleCount - 1) * gap;
            int shown = 0;
            for (int i = 0; i < BoosterInstallation.Supported.Length && shown < visibleCount; i++)
            {
                if ((mask & (1 << (BoosterInstallation.Supported.Length - 1 - i))) == 0) continue;
                var tag = BoosterInstallation.Supported[i];
                // Malformed/legacy over-capacity data: reserve last position
                // for an explicit overflow marker rather than hiding the issue.
                if (shown == visibleCount - 1 && count + (unknown ? 1 : 0) > visibleCount) break;
                RosterCartridgeIcon(parent,reserved - size * .5f - shown * step,size,ItemSprite(tag),
                    BoosterInstallation.Name(tag),"?");
                shown++;
            }
            if (shown < visibleCount)
            {
                bool empty = mask == 0;
                string tip = empty ? RdsLocalization.Get("fleet.row.no_rds_cartridge", "No FDS cartridge installed")
                    : RdsLocalization.Get("fleet.row.other_cartridge", "Other installed cartridge(s). Open the profile for details.");
                RosterCartridgeIcon(parent,reserved - size * .5f - shown * step,size,
                    empty ? Assets.GetSprite("bionicUpgradeSlot") : null,tip,empty ? "—" : "+");
            }
            return reserved + 3f;
        }
        private static void RosterCartridgeIcon(Transform parent, float right, float size, Sprite sprite, string tip, string fallback)
        {
            // A full-size native image, anchored to the row's right edge but
            // entirely outside the checkbox. Above the battery bar.
            var anchor = new Vector2(1f,.75f);
            var cell = Region(parent,"RosterCartridge",anchor,anchor,Color.clear);
            var rect = cell.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(size,size);
            rect.anchoredPosition = new Vector2(-right,0f);
            var image = cell.GetComponent<Image>();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
            }
            else FitText(cell.transform,"Fallback",fallback,0,0,1,1,12f,TMPro.TextAlignmentOptions.Center,Color.white);
            // The row remains the only button; hovering a child supplies its native name.
            image.raycastTarget = true;
            cell.AddComponent<ToolTip>().SetSimpleTooltip(tip);
        }
        private static void RosterTextEnd(Transform parent, string name, float right)
        {
            var rect = parent.Find(name).GetComponent<RectTransform>();
            var offset = rect.offsetMax;
            offset.x = -right;
            rect.offsetMax = offset;
        }
        private static Sprite SafeSprite(GameObject obj)
        {
            if (obj == null) return null;
            try { return Def.GetUISprite(obj).first; }
            catch (Exception error) { Debug.LogWarning("[RobotDockingStation] FleetMenu icon unavailable: " + error.Message); return null; }
        }
        private static void IconAt(Transform parent, Sprite sprite, float x0,float y0,float x1,float y1, bool dim = false)
        {
            if (sprite == null) return;
            var go = Area(parent,"NativeIcon",x0,y0,x1,y1,Color.white,3);
            var im = go.GetComponent<Image>(); im.sprite = sprite; im.preserveAspect = true;
            if (dim) { im.color = new Color(1f,1f,1f,.5f); im.material = GlobalResources.Instance().AnimMaterialUIDesaturated; }
        }
        private static int Stock(BoosterInstallation target, Tag tag) => target == null ? 0 : Mathf.Max(0,target.AvailableStock(tag));
        private static void FitText(Transform parent, string name, string text, float x0, float y0, float x1, float y1,
            float size, TMPro.TextAlignmentOptions alignment, Color color)
        {
            var area = Area(parent,name,x0,y0,x1,y1,Color.clear,3);
            TextAt(area.transform,text,0,0,size);
            foreach (var label in area.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                label.transform.SetParent(area.transform,false);
                label.rectTransform.anchorMin=Vector2.zero; label.rectTransform.anchorMax=Vector2.one;
                label.rectTransform.offsetMin=Vector2.zero; label.rectTransform.offsetMax=Vector2.zero;
                label.enableAutoSizing=true; label.fontSizeMin=10f; label.fontSizeMax=size;
                label.alignment=alignment; label.color=color; label.raycastTarget=false;
            }
        }
        private static RectTransform ScrollBody(Transform parent, string name, float height, out ScrollRect scroll)
        {
            var view = Area(parent,name,0,0,1,1,Color.clear,3);
            view.GetComponent<Image>().raycastTarget = true; view.AddComponent<RectMask2D>();
            scroll = view.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 36f;
            scroll.viewport = view.GetComponent<RectTransform>();
            var body = new GameObject(name+"Body",typeof(RectTransform)); body.transform.SetParent(view.transform,false);
            var r = body.GetComponent<RectTransform>(); r.anchorMin = new Vector2(0,1); r.anchorMax = new Vector2(1,1); r.pivot = new Vector2(.5f,1);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(0,height); scroll.content = r;
            return r;
        }
        // Bars are siblings of the masked viewport, so the handles are never clipped.
        private static void AddScrollbars(ScrollRect scroll, bool horizontal)
        {
            var view = scroll.viewport;
            var parent = view.parent;
            const float size = 12f;
            view.offsetMax -= new Vector2(size,0);
            if (horizontal) view.offsetMin += new Vector2(0,size);
            var v = Region(parent,"VerticalScrollbar",new Vector2(1,0),Vector2.one,new Color(.12f,.14f,.19f,1f));
            var vr = v.GetComponent<RectTransform>();
            vr.offsetMin = new Vector2(-size-3,horizontal?size+3:3); vr.offsetMax = new Vector2(-3,-3);
            // Fleet viewport has its own header above it.
            if (view.offsetMax.y < -3) vr.offsetMax = new Vector2(-3,view.offsetMax.y);
            scroll.verticalScrollbar = MakeScrollbar(v,Scrollbar.Direction.BottomToTop);
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (horizontal)
            {
                var h = Region(parent,"HorizontalScrollbar",Vector2.zero,new Vector2(1,0),new Color(.12f,.14f,.19f,1f));
                var hr = h.GetComponent<RectTransform>(); hr.offsetMin = new Vector2(3,3); hr.offsetMax = new Vector2(-size-3,size+3);
                scroll.horizontalScrollbar = MakeScrollbar(h,Scrollbar.Direction.LeftToRight);
                scroll.horizontalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            }
        }
        private static Scrollbar MakeScrollbar(GameObject track, Scrollbar.Direction direction)
        {
            var image = track.GetComponent<Image>(); image.raycastTarget = true;
            var sliding = Area(track.transform,"SlidingArea",0,0,1,1,Color.clear,2);
            var handle = Area(sliding.transform,"Handle",0,0,1,1,new Color(.59f,.62f,.69f,1f));
            var graphic = handle.GetComponent<Image>(); graphic.raycastTarget = true;
            var bar = track.AddComponent<Scrollbar>(); bar.handleRect = handle.GetComponent<RectTransform>();
            bar.targetGraphic = graphic; bar.direction = direction; bar.transition = UnityEngine.UI.Selectable.Transition.None;
            return bar;
        }
        private void Wire(Transform parent, int from,int to,float x0,float y0,float x1,float y1)
        {
            if (nativeStyleRead)
            {
                // Local canvas coordinates, with a padded rect so RectMask2D can clip the line.
                var bounds = ((RectTransform)parent).sizeDelta;
                var start = new Vector2(x0*bounds.x,y0*bounds.y);
                var end = new Vector2(x1*bounds.x,y1*bounds.y);
                var min = Vector2.Min(start,end); var max = Vector2.Max(start,end);
                var goLine = new GameObject("NativePrerequisite",typeof(RectTransform));
                goLine.transform.SetParent(parent,false);
                var rect = goLine.GetComponent<RectTransform>();
                rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
                rect.anchoredPosition = min - new Vector2(4f,4f);
                rect.sizeDelta = max-min+new Vector2(8f,8f);
                var line = goLine.AddComponent<UILineRenderer>();
                line.raycastTarget = false;
                line.color = nativeLineDefault;
                line.LineThickness = 2;
                line.Points = new[] { start-min+new Vector2(4f,4f), end-min+new Vector2(4f,4f) };
                skillWires.Add(System.Tuple.Create<int,int,MaskableGraphic>(from,to,line));
                return;
            }
            var go = Area(parent,"Prerequisite",x0,y0,x1,y1,WireColor(from));
            var image = go.GetComponent<Image>(); image.raycastTarget = false;
            skillWires.Add(System.Tuple.Create<int,int,MaskableGraphic>(from,to,image));
            var r = go.GetComponent<RectTransform>();
            if (x0 == x1) { r.offsetMin = new Vector2(-1,0); r.offsetMax = new Vector2(1,0); }
            if (y0 == y1) { r.offsetMin = new Vector2(0,-1); r.offsetMax = new Vector2(0,1); }
        }
        // Borrow visual assets from the inactive prefab, never its duplicant behaviour.
        private void ReadNativeStyle()
        {
            if (nativeStyleRead && nativeSkillBackground != null && nativeSkillText != null) return;
            nativeStyleRead = false;
            try
            {
                var manager = GameScreenManager.Instance;
                var scheduled = manager == null ? null : manager.GetComponent<ScheduledUIInstantiation>();
                var skills = scheduled == null ? null : scheduled.GetInstantiatedObject<SkillsScreen>();
                if (skills == null) return;
                var prefab = AccessTools.Field(typeof(SkillsScreen), "Prefab_skillWidget")?.GetValue(skills) as GameObject;
                if (prefab == null) return;
                var widget = prefab.GetComponent<SkillWidget>();
                var header = prefab.transform.Find("Header");
                if (widget == null || header == null) return;
                var bg = header.Find("BG")?.GetComponent<Image>();
                var highlight = prefab.transform.Find("BorderHighlight")?.GetComponent<Image>();
                var label = header.Find("Label")?.GetComponent<TMPro.TMP_Text>();
                var icon = header.Find("HatIcon")?.GetComponent<RectTransform>();
                var layout = header.GetComponent<HorizontalLayoutGroup>();
                var rect = header.GetComponent<RectTransform>();
                if (bg == null || bg.sprite == null || highlight == null || label == null || icon == null || layout == null || rect == null || rect.rect.width <= 0 || rect.rect.height <= 0 || icon.rect.width <= 0 || icon.rect.height <= 0) return;
                var column = AccessTools.Field(typeof(SkillsScreen), "Prefab_skillColumn")?.GetValue(skills) as GameObject;
                var table = AccessTools.Field(typeof(SkillsScreen), "Prefab_tableLayout")?.GetValue(skills) as GameObject;
                var columnLayout = column == null ? null : column.GetComponent<LayoutElement>();
                var tableLayout = table == null ? null : table.GetComponent<HorizontalLayoutGroup>();
                nativeSkillBackground = bg; nativeSkillHighlight = highlight; nativeSkillText = label;
                nodeWidth = rect.rect.width; nodeHeight = rect.rect.height;
                nativeIconWidth = icon.rect.width; nativeIconHeight = icon.rect.height;
                nativePadding = layout.padding.left; nativeIconGap = layout.spacing;
                nativeHighlightExpansion = highlight.rectTransform.sizeDelta * .5f;
                nativeColumnWidth = columnLayout != null && columnLayout.minWidth > 0 ? Mathf.Max(nodeWidth,columnLayout.minWidth) : nodeWidth + 6f;
                nativeColumnGap = tableLayout == null ? 32f : Mathf.Max(0f,tableLayout.spacing);
                nativeMargin = tableLayout == null ? 32f : Mathf.Max(0f,tableLayout.padding.left);
                var row = AccessTools.Field(typeof(SkillsScreen), "layoutRowHeight")?.GetValue(skills);
                rowPitch = Mathf.Max(nodeHeight + 16f,row is int pitch ? pitch : 80f);
                nativeLearned = ReadSkillColor(widget,"header_color_has_skill",SkillLearnedColor);
                nativeAvailable = ReadSkillColor(widget,"header_color_can_assign",new Color(.34f,.37f,.45f,1f));
                nativeLocked = ReadSkillColor(widget,"header_color_disabled",new Color(.20f,.21f,.22f,1f));
                nativeHover = highlight.color;
                nativeLineDefault = ReadSkillColor(widget,"line_color_default",new Color32(194,194,194,255));
                nativeLineActive = ReadSkillColor(widget,"line_color_active",nativeHover);
                // Only the native sound player is called; never SkillWidget pointer handlers.
                nativeHoverSound = () => { if (widget != null) widget.soundPlayer.Play(1); };
                nativeIconNormal = AccessTools.Field(typeof(SkillWidget),"defaultMaterial")?.GetValue(widget) as Material;
                nativeIconDesaturated = AccessTools.Field(typeof(SkillWidget),"desaturatedMaterial")?.GetValue(widget) as Material;
                nativeStyleRead = true;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] NativeSkillUI applied box=" + nodeWidth + "x" + nodeHeight + " icon=" + nativeIconWidth + "x" + nativeIconHeight + " pitch=" + rowPitch + " column=" + nativeColumnWidth + " gap=" + nativeColumnGap);
            }
            catch (Exception e) { Debug.LogWarning("[RobotDockingStation] FleetMenu native style fallback: " + e.Message); }
        }
        private static Color ReadSkillColor(SkillWidget widget,string name,Color fallback)
        {
            var value = AccessTools.Field(typeof(SkillWidget),name)?.GetValue(widget);
            return value is Color color ? color : fallback;
        }
        private static void BorrowImage(Image destination,Image source)
        {
            if (source == null) return;
            destination.sprite = source.sprite;
            destination.type = source.type;
            destination.material = source.material;
            destination.preserveAspect = source.preserveAspect;
        }
        private static Sprite ResourceIcon(object skill)
        {
            if (skill == null) return null;
            foreach (string name in new[] { "icon", "iconName", "icon_name", "iconSprite", "sprite", "Icon", "IconName" })
            {
                var field = AccessTools.Field(skill.GetType(), name);
                var prop = AccessTools.Property(skill.GetType(), name);
                object value = field != null ? field.GetValue(skill) : prop != null && prop.GetIndexParameters().Length == 0 ? prop.GetValue(skill, null) : null;
                if (value is Sprite sprite) return sprite;
                if (value is string key && !string.IsNullOrEmpty(key))
                {
                    var result = Assets.GetSprite(key);
                    if (result != null) return result;
                }
            }
            return null;
        }
        private Sprite SkillIcon(int id)
        {
            if (skillIcons.TryGetValue(id, out var cached)) return cached;
            Sprite result = null;
            // Custom icons are embedded in the DLL; no loose runtime files or extra modules.
            Texture2D texture = null;
            try
            {
                using (var stream = typeof(FleetScreen).Assembly.GetManifestResourceStream("RDS.Icons." + (id < BoosterInstallation.SkillCount ? "skill_" + id.ToString("D2") : "stat_" + (id - BoosterInstallation.SkillCount).ToString("D2")) + ".rgba"))
                {
                    if (stream == null) throw new InvalidOperationException("Missing embedded skill icon " + id);
                    using (var reader = new System.IO.BinaryReader(stream))
                    {
                        var bytes = reader.ReadBytes(64 * 64 * 4);
                        if (bytes.Length != 64 * 64 * 4) throw new InvalidOperationException("Invalid skill icon size " + id);
                        texture = new Texture2D(64,64,TextureFormat.RGBA32,false);
                        texture.name = "RDS_Skill_" + id;
                        texture.filterMode = FilterMode.Bilinear;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        texture.LoadRawTextureData(bytes);
                        texture.Apply(false,true);
                        result = Sprite.Create(texture,new Rect(0,0,64,64),new Vector2(.5f,.5f),100f);
                    }
                }
                skillIcons[id] = result;
                return result;
            }
            catch (Exception e)
            {
                if (texture != null) UnityEngine.Object.Destroy(texture);
                Debug.LogWarning("[RobotDockingStation] Custom skill icon fallback: " + e.Message);
            }
            // Telemetry has independent native fallback sprites.
            if (id >= BoosterInstallation.SkillCount) { skillIcons[id] = null; return null; }
            // Prefer matching bionic skill resources. Reuse one icon for both tiers if necessary.
            string[][] themes = {
                new[]{"processing","processor","cartridge"}, new[]{"processing","processor","cartridge"},
                new[]{"gear","hardware","strength"}, new[]{"gear","hardware","strength"}, new[]{"processing","processor","cartridge"},
                new[]{"energy","battery","power"}, new[]{"energy","battery","power"},
                new[]{"gear","athletic","hardware"}, new[]{"gear","athletic","hardware"}, new[]{"energy","battery","power"},
                new[]{"climate","schematic","hardware"}, new[]{"climate","schematic","hardware"},
                new[]{"climate","hardware"}, new[]{"climate","hardware"}, new[]{"climate","schematic"}
            };
            try
            {
                var bionic = Db.Get().Skills.resources.Where(skill => skill.requiredDuplicantModel == GameTags.Minions.Models.Bionic && !skill.deprecated).ToList();
                foreach (var word in themes[Math.Min(id, themes.Length - 1)])
                {
                    foreach (var skill in bionic.Where(x => x.Id.IndexOf(word,StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        result = ResourceIcon(skill);
                        if (result != null) break;
                    }
                    if (result != null) break;
                }
            }
            catch (Exception e) { Debug.LogWarning("[RobotDockingStation] FleetMenu skill sprite fallback: " + e.Message); }
            // Verified vanilla booster IDs from the existing physical installation system.
            if (result == null) result = ItemSprite((Tag)(id == 0 || id == 1 ? "Booster_Dig1" : id == 2 || id == 3 ? "Booster_Construct1" : id == 4 ? "Booster_Op2" : id >= 10 ? "Booster_Tidy1" : "Booster_Op2"));
            skillIcons[id] = result;
            return result;
        }
        // Learned and available states use individual progression.
        private static Color SkillColor(bool learned, bool available) => learned ? SkillLearnedColor : available ? new Color(.34f,.37f,.45f,1f) : new Color(.20f,.21f,.22f,1f);
        private void SkillNode(Transform parent,int id,float x,float y,float w,float h)
        {
            Image skillIconImage = null;
            var border = Area(parent,"SkillBorder",x,y-h*.5f,x+w,y+h*.5f,nativeStyleRead ? Color.clear : BorderColor);
            var borderImage = border.GetComponent<Image>();
            skillBorders[id] = borderImage;
            borderImage.raycastTarget = false;
            var node = Area(border.transform,"Skill"+id,0,0,1,1,nativeStyleRead ? nativeLocked : SkillColor(false,false),nativeStyleRead ? 0 : 2);
            if (nativeStyleRead)
            {
                // Highlight extends beyond the node without changing its logical bounds.
                BorrowImage(borderImage,nativeSkillHighlight);
                var br = border.GetComponent<RectTransform>();
                br.offsetMin = -nativeHighlightExpansion; br.offsetMax = nativeHighlightExpansion;
                var nr = node.GetComponent<RectTransform>();
                nr.offsetMin = nativeHighlightExpansion; nr.offsetMax = -nativeHighlightExpansion;
                BorrowImage(node.GetComponent<Image>(),nativeSkillBackground);
                var sprite = SkillIcon(id);
                if (sprite != null)
                {
                    float iy = (nodeHeight-nativeIconHeight)*.5f/nodeHeight;
                    var iconArea = Area(node.transform,"NativeSkillIcon",nativePadding/nodeWidth,iy,(nativePadding+nativeIconWidth)/nodeWidth,1f-iy,Color.white);
                    skillIconImage = iconArea.GetComponent<Image>();
                    skillIconImage.sprite = sprite; skillIconImage.preserveAspect = true;
                }
                float left = (nativePadding+nativeIconWidth+nativeIconGap)/nodeWidth;
                var labelArea = Area(node.transform,"SkillName",left,0,1f-8f/nodeWidth,1,Color.clear);
                FitText(labelArea.transform,"Label",UpgradePreview.Name(id),0,0,1,1,nativeSkillText.fontSize,TMPro.TextAlignmentOptions.MidlineLeft,nativeSkillText.color);
                foreach (var label in labelArea.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    label.font = nativeSkillText.font;
                    label.enableAutoSizing = false; label.fontSize = nativeSkillText.fontSize;
                    label.fontStyle = nativeSkillText.fontStyle;
                }
            }
            else
            {
                float iconEnd = 42f / nodeWidth;
                IconAt(node.transform,SkillIcon(id),4f/nodeWidth,.04f,iconEnd,.96f);
                var icon = node.transform.Find("NativeIcon");
                if (icon != null) skillIconImage = icon.GetComponent<Image>();
                var labelArea = Area(node.transform,"SkillName",iconEnd+.012f,0,.98f,1,Color.clear);
                FitText(labelArea.transform,"Label",UpgradePreview.Name(id),0,0,1,1,15f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
            }
            node.GetComponent<Image>().raycastTarget = true;
            var tip = node.AddComponent<ToolTip>();
            var hover = node.AddComponent<FleetSkillHover>();
            hover.Enter = () => { Highlight(id); if (nativeStyleRead) nativeHoverSound?.Invoke(); };
            hover.Exit = () => Highlight(-1);
            if (nativeStyleRead)
                hover.Press = () => KFMOD.PlayUISound(GlobalAssets.GetSound(boundTreeRobot != null && boundTreeRobot == selectedRobot && boundTreeRobot.CanLearnSkill(id) ? "HUD_Click" : "Negative"));
            Click(node, () =>
            {
                var target = boundTreeRobot;
                if (!node.activeInHierarchy || refreshing || target == null || target != selectedRobot ||
                    !skillNodes.TryGetValue(id, out var current) || current.Button == null || current.Button.gameObject != node ||
                    !target.CanLearnSkill(id)) return;
                using var clickScope = PerformanceProbe.Begin(id == 10 ? PerfMetric.SkillClickSealing : PerfMetric.SkillClickOther);
                if (target.TryLearnSkill(id)) { signature = null; Refresh(); }
            });
            var button = node.GetComponent<UnityEngine.UI.Button>();
            button.interactable = false;
            skillNodes[id] = new SkillNodeView {
                Background = node.GetComponent<Image>(), Icon = skillIconImage,
                NormalMaterial = skillIconImage == null ? null : skillIconImage.material,
                Button = button, Tip = tip
            };
        }

        private string TreeLayoutKey()
        {
            var bounds = GetComponent<RectTransform>().rect;
            return RdsLocalization.EffectiveLanguage + "|" + bounds.width + "|" + bounds.height + "|" +
                nativeStyleRead + "|" + (nativeSkillBackground == null ? 0 : nativeSkillBackground.GetInstanceID());
        }

        private void RefreshSkillNodes(BoosterInstallation target)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetTreeBind);
            boundTreeRobot = target;
            foreach (var entry in skillNodes)
            {
                var view = entry.Value;
                int id = entry.Key;
                bool learned = target != null && target.HasSkill(id);
                bool available = target != null && target.CanLearnSkill(id);
                var color = nativeStyleRead ? (learned ? nativeLearned : available ? nativeAvailable : nativeLocked) : SkillColor(learned,available);
                if (view.Background.color != color) view.Background.color = color;
                if (view.Button.interactable != available) view.Button.interactable = available;
                if (view.Icon != null)
                {
                    bool dim = !learned && !available;
                    Material material;
                    Color tint;
                    if (nativeStyleRead)
                    {
                        var native = dim ? nativeIconDesaturated : nativeIconNormal;
                        material = native == null ? view.NormalMaterial : native;
                        tint = dim && native == null ? new Color(.6f,.6f,.6f,1f) : Color.white;
                    }
                    else
                    {
                        material = dim ? GlobalResources.Instance().AnimMaterialUIDesaturated : view.NormalMaterial;
                        tint = dim ? new Color(1f,1f,1f,.5f) : Color.white;
                    }
                    if (view.Icon.material != material) view.Icon.material = material;
                    if (view.Icon.color != tint) view.Icon.color = tint;
                }
                string tip = UpgradePreview.Tooltip(id,target);
                if (tip != view.TipText)
                {
                    view.Tip.SetSimpleTooltip(tip);
                    view.TipText = tip;
                }
            }
        }

        private void BuildTree(Transform parent)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetTree);
            skillBorders.Clear(); skillWires.Clear(); skillNodes.Clear();
            var header = Area(parent,"TreeHeader",0,1,1,1,PanelColor);
            header.GetComponent<RectTransform>().offsetMin = new Vector2(0,-32f);
            TextAt(header.transform,RdsLocalization.Get("fleet.skills.upgrades_preview", "UPGRADES — PREVIEW"),9,4,16f);
            var treeRegion = Area(parent,"TreeRegion",0,0,1,1,PanelColor);
            treeRegion.GetComponent<RectTransform>().offsetMax = new Vector2(0,-32f);
            PerformanceProbe.ForceCanvasUpdate();
            var bounds = treeRegion.GetComponent<RectTransform>().rect;
            // Logical canvas units inherited from the game's canvas scaler; scroll on small displays.
            float gap = nativeStyleRead ? nativeColumnWidth + nativeColumnGap - nodeWidth : 26f;
            float margin = nativeStyleRead ? nativeMargin : 12f;
            float width;
            if (nativeStyleRead)
                width = Mathf.Max(4*nodeWidth+3*gap+2*margin,bounds.width-20f);
            else
            {
                width = Mathf.Max(4*190f+3*gap+2*margin,bounds.width-20f);
                nodeWidth = (width-3*gap-2*margin)/4f;
                nodeHeight = 40f; rowPitch = 46f;
            }
            const float groupHeader = 20f, groupGap = 8f;
            float groupPitch = groupHeader + nodeHeight + rowPitch + groupGap;
            float height = Mathf.Max(UpgradePreview.GroupCount*groupPitch+2*margin,bounds.height-20f);
            var tree = ScrollBody(treeRegion.transform,"TreeScroll",height,out detailScroll);
            tree.anchorMin = new Vector2(0,1); tree.anchorMax = new Vector2(0,1);
            tree.pivot = new Vector2(0,1); tree.anchoredPosition = Vector2.zero;
            tree.sizeDelta = new Vector2(width,height);
            detailScroll.horizontal = true; detailScroll.vertical = true; detailScroll.inertia = true;
            detailScroll.movementType = ScrollRect.MovementType.Elastic;
            detailScroll.elasticity = .1f;
            AddScrollbars(detailScroll,true);
            float w=nodeWidth/width,h=nodeHeight/height;
            float x0=margin/width, x1=(margin+nodeWidth+gap)/width, x2=(margin+2*(nodeWidth+gap))/width;
            float x3=(margin+3*(nodeWidth+gap))/width;
            float junction=(x1+w+x2)*.5f;
            float split1=(x0+w+x1)*.5f;
            // Alternating full-height tier bands; boundaries lie between adjacent nodes.
            for (int col = 0; col < 4; col++)
            {
                float left = col == 0 ? 0f : (margin + col*(nodeWidth+gap) - gap*.5f)/width;
                float right = col == 3 ? 1f : (margin + (col+1)*(nodeWidth+gap) - gap*.5f)/width;
                var band = Area(tree,"TierBackground"+col,left,0,right,1,
                    col%2 == 0 ? new Color32(53,58,72,255) : new Color32(69,75,90,255));
                band.GetComponent<Image>().raycastTarget = false;
            }
            for(int g=0;g<UpgradePreview.GroupCount;g++)
            {
                float top = 1f-(margin+g*groupPitch)/height;
                Area(tree,"BranchAccent"+g,margin/width,top-groupHeader/height,(margin+3f)/width,top,BranchColors[g]);
                FitText(tree,"BranchTitle"+g,UpgradePreview.GroupName(g),(margin+10f)/width,top-groupHeader/height,1-margin/width,top,14f,TMPro.TextAlignmentOptions.MidlineLeft,BranchColors[g]);
                float y=top-(groupHeader+nodeHeight*.5f)/height, lower=y-rowPitch/height;
                int id=g*5;
                // Aquatic operations: one root, two independent two-step branches.
                // Stable IDs: 10 sealing, 14 operation, 11 stabilization, 12/13 propulsion.
                if (g == 2)
                {
                    float center = (y + lower) * .5f;
                    Wire(tree,10,10,x0+w,center,split1,center);
                    Wire(tree,10,14,split1,center,split1,y);
                    Wire(tree,10,14,split1,y,x1,y);
                    Wire(tree,10,12,split1,lower,split1,center);
                    Wire(tree,10,12,split1,lower,x1,lower);
                    Wire(tree,14,11,x1+w,y,x2,y);
                    Wire(tree,12,13,x1+w,lower,x2,lower);
                    SkillNode(tree,10,x0,center,w,h);
                    SkillNode(tree,14,x1,y,w,h); SkillNode(tree,11,x2,y,w,h);
                    SkillNode(tree,12,x1,lower,w,h); SkillNode(tree,13,x2,lower,w,h);
                    continue;
                }
                if (g == 3)
                {
                    float[] xs = { x0, x1, x2, x3 };
                    for (int i = 0; i < 3; i++)
                    {
                        Wire(tree,15+i,16+i,xs[i]+w,y,xs[i+1],y);
                        Wire(tree,19+i,20+i,xs[i]+w,lower,xs[i+1],lower);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        SkillNode(tree,15+i,xs[i],y,w,h);
                        SkillNode(tree,19+i,xs[i],lower,w,h);
                    }
                    continue;
                }
                Wire(tree,id,id+1,x0+w,y,x1,y); Wire(tree,id+2,id+3,x0+w,lower,x1,lower);
                Wire(tree,id+1,id+4,x1+w,y,junction,y); Wire(tree,id+3,id+4,x1+w,lower,junction,lower);
                Wire(tree,id+3,id+4,junction,lower,junction,y);
                Wire(tree,id+4,id+4,junction,y,x2,y);
                SkillNode(tree,id,x0,y,w,h); SkillNode(tree,id+1,x1,y,w,h);
                SkillNode(tree,id+2,x0,lower,w,h); SkillNode(tree,id+3,x1,lower,w,h);
                SkillNode(tree,id+4,x2,y,w,h);
            }
        }
        private void BuildBoosters(Transform parent, BoosterInstallation target)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetBoosters);
            var head = Area(parent,"BoosterHeader",0,.72f,1,1,new Color(.25f,.28f,.35f,1f));
            // Group the title, count and slots at the left in canvas units, not screen pixels.
            PerformanceProbe.ForceCanvasUpdate();
            var bounds = head.GetComponent<RectTransform>().rect;
            float headerWidth = Mathf.Max(1f, bounds.width);
            float headerHeight = Mathf.Max(1f, bounds.height);
            float slotSize = Mathf.Min(54f, headerHeight * .72f, headerWidth * .15f);
            float gap = Mathf.Min(10f, headerWidth * .015f);
            float titleWidth = Mathf.Min(300f, Mathf.Max(1f, headerWidth - 3f * slotSize - 5f * gap));
            float titleEnd = titleWidth / headerWidth;
            float slotY = (1f - slotSize / headerHeight) * .5f;
            FitText(head.transform,"AssignedTitle",RdsLocalization.NativeFormat("fleet.cartridge.assigned_title", "Cartridges: {0}", "STRINGS.UI.SKILLS_SCREEN.ASSIGNED_BOOSTERS_HEADER", Convert.ToString(STRINGS.UI.SKILLS_SCREEN.ASSIGNED_BOOSTERS_HEADER), target.gameObject.GetProperName()),0,.48f,titleEnd,1,18f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
            var tags = target.InstalledTags;
            bool pending = target.Desired.IsValid;
            bool replacing = target.ReplacementRequested;
            bool selecting = swapSelectionRobot == target && target.CanSelectReplacement(swapSelectionTag);
            Tag selectedOld = selecting ? swapSelectionTag : Tag.Invalid;
            FitText(head.transform,"AssignedCount",RdsLocalization.NativeFormat("fleet.cartridge.assigned_count", "Assigned cartridges: {0}/{1}", "STRINGS.UI.SKILLS_SCREEN.ASSIGNED_BOOSTERS_COUNT_LABEL", Convert.ToString(STRINGS.UI.SKILLS_SCREEN.ASSIGNED_BOOSTERS_COUNT_LABEL), tags.Length+(pending && !replacing ? 1:0),target.SlotLimit),0,.18f,titleEnd,.48f,15f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
            if (target.MaintenanceRequested) FitText(head.transform,"Pending",target.MaintenanceStatus,0,0,titleEnd,.18f,14f,TMPro.TextAlignmentOptions.MidlineLeft,new Color(.83f,.72f,.45f));
            float firstSlotX = (titleWidth + gap) / headerWidth;
            float slotWidth = slotSize / headerWidth;
            float slotHeight = slotSize / headerHeight;
            for (int i = 0; i < 3; i++)
            {
                bool locked = i >= target.SlotLimit;
                bool installed = i < tags.Length;
                bool incoming = !locked && !installed && pending && !replacing && i == tags.Length;
                bool swapPending = installed && replacing && tags[i] == target.ReplacementFrom;
                Tag tag = swapPending ? target.Desired : installed ? tags[i] : incoming ? target.Desired : Tag.Invalid;
                bool removing = installed && target.RemovalRequested && target.RemovalTag == tag;
                bool chosen = selecting && installed && tags[i] == selectedOld;
                float x = firstSlotX + i * (slotSize + gap) / headerWidth;
                var cell = Area(head.transform,"Slot"+(i+1),x,slotY,x+slotWidth,slotY+slotHeight,Color.clear,1);
                var sprite = tag.IsValid ? ItemSprite(tag) : null;
                sprite = sprite ?? Assets.GetSprite(locked ? "bionicUpgradeSlotLocked" : "bionicUpgradeSlot");
                if (sprite != null) IconAt(cell.transform,sprite,0,0,1,1,incoming || removing || swapPending || chosen);
                else TextAt(cell.transform,string.Format(RdsLocalization.Get("fleet.cartridge.slot_number", "Slot {0}"), i+1),3,8);
                cell.GetComponent<Image>().raycastTarget = true;
                var tip = cell.AddComponent<ToolTip>();
                if (locked) tip.SetSimpleTooltip(RdsLocalization.NativeFormat("fleet.cartridge.locked_tip", "Slot locked. Unlock additional slots with skill points.", "STRINGS.UI.SKILLS_SCREEN.BIONIC_UPGRADE_SLOT_LOCKED", Convert.ToString(STRINGS.UI.SKILLS_SCREEN.BIONIC_UPGRADE_SLOT_LOCKED)));
                else if (swapPending) tip.SetSimpleTooltip(BoosterInstallation.Name(target.ReplacementFrom) + " → " + BoosterInstallation.Name(tag) +
                    "\n" + RdsLocalization.Get("fleet.cartridge.previous_cartridge_remains_installed_until_replacement", "Previous cartridge remains installed until replacement.") +
                    "\n" + target.MaintenanceStatus + "\n" + RdsLocalization.Get("fleet.cartridge.click_to_cancel", "Click to cancel."));
                else if (incoming || removing) tip.SetSimpleTooltip(BoosterInstallation.Name(tag)+"\n"+target.MaintenanceStatus+"\n"+RdsLocalization.Get("fleet.cartridge.click_to_cancel", "Click to cancel."));
                else if (installed) tip.SetSimpleTooltip(BoosterInstallation.Name(tag)+"\n"+RdsLocalization.Get("fleet.cartridge.select_to_replace_or_remove", "Select to replace or remove."));
                else tip.SetSimpleTooltip(RdsLocalization.NativeFormat("fleet.cartridge.available_tip", "Empty slot. Select a cartridge to install.", "STRINGS.UI.SKILLS_SCREEN.BIONIC_UPGRADE_SLOT_AVAILABLE", Convert.ToString(STRINGS.UI.SKILLS_SCREEN.BIONIC_UPGRADE_SLOT_AVAILABLE)));
                if (incoming || removing || swapPending || (installed && target.CanSelectReplacement(tag)))
                    Click(cell,()=>{
                        if (incoming || removing || swapPending) target.CancelRequest();
                        else if (swapSelectionRobot == target && swapSelectionTag == tag) ClearSwapSelection();
                        else { swapSelectionRobot = target; swapSelectionTag = tag; }
                        signature=null; Refresh();
                    });
            }
            var gridRegion = Area(parent,"BoosterGrid",0,0,1,selecting ? .57f : .72f,PanelColor);
            if (selecting)
            {
                var strip = Area(parent,"SwapSelection",0,.57f,1,.72f,PanelColor);
                FitText(strip.transform,"SwapHint",RdsLocalization.Get("fleet.cartridge.choose_replacement", "Choose replacement") + ": " + BoosterInstallation.Name(selectedOld),
                    .02f,0,.59f,1,13f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                var remove = Area(strip.transform,"RemoveOnly",.60f,.10f,.79f,.90f,Color.clear);
                NativeActionButton(remove,RdsLocalization.Get("fleet.cartridge.remove", "Remove"),()=>{ target.Eject(selectedOld); ClearSwapSelection(); signature=null; Refresh(); },13f);
                var cancel = Area(strip.transform,"CancelSelection",.80f,.10f,.99f,.90f,Color.clear);
                NativeActionButton(cancel,RdsLocalization.Get("fleet.rename.cancel", "Cancel"),()=>{ ClearSwapSelection(); signature=null; Refresh(); },13f);
            }
            PerformanceProbe.ForceCanvasUpdate();
            float gridWidth = gridRegion.GetComponent<RectTransform>().rect.width-18f;
            int count=BoosterInstallation.Supported.Length;
            int columns = Mathf.Clamp(Mathf.FloorToInt(gridWidth/145f),1,count);
            int rows = (count+columns-1)/columns;
            // Avoid stretching a single row to fill a tall panel.
            float cardHeight = Mathf.Clamp((gridRegion.GetComponent<RectTransform>().rect.height-6f)/rows,150f,220f);
            float cardWidth = Mathf.Min(1f/columns,180f/Mathf.Max(1f,gridWidth));
            var grid = ScrollBody(gridRegion.transform,"BoosterScroll",cardHeight*rows,out boosterScroll);
            AddScrollbars(boosterScroll,false);
            for(int i=0;i<count;i++)
            {
                Tag tag=BoosterInstallation.Supported[i]; int stock=Stock(target,tag);
                int row=i/columns,col=i%columns;
                var card=Area(grid,"BoosterCard"+i,col*cardWidth,1f-(float)(row+1)/rows,(col+1)*cardWidth,1f-(float)row/rows,(col%2==0 ? new Color32(48,53,65,255) : new Color32(61,67,81,255)),2);
                var title=Area(card.transform,"Title",0,.79f,1,1,(col%2==0 ? new Color32(72,77,89,255) : new Color32(83,89,102,255)));
                TextAt(title.transform,BoosterInstallation.Name(tag),5,3,14f);
                // Native localized names can be longer than the old short manual labels.
                foreach (var label in title.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    label.transform.SetParent(title.transform, false);
                    label.alignment = TMPro.TextAlignmentOptions.Center;
                    label.raycastTarget = false;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 11f;
                    label.fontSizeMax = 14f;
                    var rect = label.rectTransform;
                    rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(3f,1f); rect.offsetMax = new Vector2(-3f,-1f);
                }
                IconAt(card.transform,ItemSprite(tag),.18f,.23f,.82f,.77f,stock==0);
                var amount = Area(card.transform,"AvailableLabel",0,0,1,.21f,Color.clear);
                TextAt(amount.transform,RdsLocalization.NativeFormat("fleet.cartridge.available_count", "Available: {0}", "STRINGS.UI.SKILLS_SCREEN.AVAILABLE_BOOSTERS_LABEL", Convert.ToString(STRINGS.UI.SKILLS_SCREEN.AVAILABLE_BOOSTERS_LABEL), stock),0,0,16f);
                foreach (var label in amount.GetComponentsInChildren<TMPro.TMP_Text>(true))
                {
                    label.transform.SetParent(amount.transform,false);
                    label.rectTransform.anchorMin=Vector2.zero; label.rectTransform.anchorMax=Vector2.one;
                    label.rectTransform.offsetMin=Vector2.zero; label.rectTransform.offsetMax=Vector2.zero;
                    label.alignment=TMPro.TextAlignmentOptions.Center; label.fontStyle=TMPro.FontStyles.Italic;
                    label.color=stock>0?new Color(.53f,.83f,.53f):new Color(.65f,.65f,.65f);
                    label.raycastTarget=false;
                }
                card.GetComponent<Image>().raycastTarget = true;
                var cardTip = card.AddComponent<ToolTip>();
                cardTip.SetSimpleTooltip(UpgradePreview.CartridgeTooltip(tag,stock) + (selecting ?
                    "\n" + RdsLocalization.Get("fleet.cartridge.replace", "Replace: ") + BoosterInstallation.Name(selectedOld) : ""));
                if(stock>0 && (selecting ? target.CanRequestReplacement(selectedOld,tag) : target.CanRequest(tag)))
                    Click(card,()=>{
                        if(target!=null)
                        {
                            if (selecting) { target.RequestReplacement(selectedOld,tag); if (target.ReplacementRequested) ClearSwapSelection(); }
                            else target.Request(tag);
                        }
                        signature=null; Refresh();
                    });
            }
        }
        private void Refresh()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetRefresh);
            if (!gameObject.activeInHierarchy || refreshing) return;
            if (renameOverlay != null)
            {
                if (CanRename(renameTarget)) return;
                CloseRename();
            }
            refreshing = true;
            try { RefreshCore(); }
            catch (Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] FleetMenu refresh failed: " + error);
                // A failed rebuild must never leave a detached viewport alive.
                if (detachedFleetViewport != null) Destroy(detachedFleetViewport);
                detachedFleetViewport = null;
                fleetListKey = null;
                if (detachedTreePanel != null) Destroy(detachedTreePanel);
                detachedTreePanel = null;
                treeLayoutKey = null;
                boundTreeRobot = null;
                // Avoid repeating the same failure each frame; retry when the screen is reopened.
                refreshFailed = true;
            }
            finally { refreshing = false; }
        }
        private bool refreshing;
        private bool refreshFailed;
        // Read-only telemetry. Reuses the visible screen refresh, never changes robot attributes.
        private void BuildTelemetry(Transform parent, BoosterInstallation robot)
        {
            selectedCargo = null;
            foreach (var storage in robot.GetComponents<Storage>())
            {
                // Vanilla FetchDroneConfig marks its transport storage dropOnLoad.
                if (storage.dropOnLoad && storage.storageID != GameTags.ChargedPortableBattery && storage.storageID != BoosterInstallation.SlotId)
                { selectedCargo = storage; break; }
            }
            selectedNavigator = robot.GetComponent<Navigator>();
            selectedWorker = robot.GetComponent<StandardWorker>();
            selectedCarry = Db.Get().Attributes.CarryAmount.Lookup(robot);
            var icons = new[] { SkillIcon(23) ?? ItemSprite((Tag)"Electrobank"), SkillIcon(24) ?? Assets.GetSprite(Db.Get().Attributes.CarryAmount.uiSprite), SkillIcon(25) ?? Assets.GetSprite(Db.Get().Attributes.Athletics.uiSprite), SkillIcon(26) ?? SkillIcon(5), SkillIcon(27) ?? SkillIcon(0) };
            var names = new[] { RdsLocalization.Get("fleet.telemetry.active_battery", "Active battery"), RdsLocalization.Get("fleet.telemetry.carried_cargo", "Carried cargo"), RdsLocalization.Get("fleet.telemetry.flight_speed", "Flight speed"), RdsLocalization.Get("fleet.telemetry.consumption", "Consumption"), RdsLocalization.Get("fleet.telemetry.work_speed", "Work speed") };
            var tips = new[] {
                RdsLocalization.Get("fleet.telemetry.energy_of_the_active_battery_excluding_reserve", "Energy of the active battery, excluding reserve."),
                RdsLocalization.Get("fleet.telemetry.mass_in_transport_storage_and_effective_carryamount", "Mass in transport storage and effective CarryAmount limit. Excludes batteries and cartridges."),
                RdsLocalization.Get("fleet.telemetry.active_transition_speed_when_idle_shows_configured", "Active transition speed; when idle, shows configured speed. Hover to see modifiers."),
                RdsLocalization.Get("fleet.telemetry.requested_native_battery_drain_rate_zero_when", "Requested native battery drain rate, zero when parked or without battery. Not dock power."),
                RdsLocalization.Get("fleet.telemetry.expected_multiplier_for_eligible_technical_work_including", "Expected multiplier for eligible technical work, including the aquatic factor. Otherwise shows the base value.") };
            var colors = new[] { new Color(.53f,.77f,.53f), new Color(.52f,.70f,.88f), new Color(.88f,.69f,.39f), new Color(.87f,.58f,.43f), new Color(.82f,.72f,.95f) };
            for (int i=0;i<5;i++)
            {
                var card = Area(parent,"Telemetry"+i,i/5f,0,(i+1)/5f,1,new Color(.18f,.21f,.27f,1f),3);
                IconAt(card.transform,icons[i] ?? SkillIcon(new[]{5,2,7,9,0}[i]),.015f,.18f,.22f,.93f);
                FitText(card.transform,"Title",names[i],.23f,.52f,.99f,.99f,15f,TMPro.TextAlignmentOptions.MidlineLeft,colors[i]);
                FitText(card.transform,"Value","—",.23f,i == 2 || i == 4 ? .29f : .18f,.99f,.55f,18f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                if (i == 2)
                {
                    FitText(card.transform,"SpeedModifier","—",.23f,.02f,.99f,.29f,12f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                    speedModifierLabel = card.transform.Find("SpeedModifier").GetComponentInChildren<TMPro.TMP_Text>(true);
                }
                if (i == 4)
                {
                    FitText(card.transform,"WorkModifier","—",.23f,.02f,.99f,.29f,12f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                    workModifierLabel = card.transform.Find("WorkModifier").GetComponentInChildren<TMPro.TMP_Text>(true);
                }
                statValues[i] = card.transform.Find("Value").GetComponentInChildren<TMPro.TMP_Text>(true);
                statFills[i] = null;
                if (i<2)
                {
                    var track = Area(card.transform,"Track",.025f,.05f,.975f,.15f,new Color(.09f,.11f,.15f,1f));
                    statFills[i] = Area(track.transform,"Fill",0,0,0,1,colors[i]).GetComponent<RectTransform>();
                }
                card.GetComponent<Image>().raycastTarget = true;
                var tooltip = card.AddComponent<ToolTip>();
                tooltip.SetSimpleTooltip(tips[i]);
                if (i == 0) { batteryTip = tooltip; lastBatteryTip = null; }
                if (i == 2) { speedTip = tooltip; lastSpeedTip = null; }
                if (i == 3) { powerTip = tooltip; lastPowerTip = null; }
                if (i == 4) { workTip = tooltip; lastWorkTip = null; }
            }
            RefreshTelemetry(robot);
        }
        private void SetStat(int index, string value, float fraction = 0f)
        {
            var label = statValues[index];
            if (label != null && label.text != value) label.text = value;
            var fill = statFills[index];
            if (fill != null)
            {
                var max = new Vector2(Mathf.Clamp01(fraction),1f);
                if (fill.anchorMax != max) fill.anchorMax = max;
            }
        }
        private static string FormatEnergy(float chargeKj, float capacityKj, bool known, System.Globalization.CultureInfo culture) =>
            known ? string.Format(RdsLocalization.Get("fleet.telemetry.energy_capacity_format", "{0} / {1} kJ"), chargeKj.ToString("0.0", culture), capacityKj.ToString("0.#", culture))
                : string.Format(RdsLocalization.Get("fleet.telemetry.energy_format", "{0} kJ"), chargeKj.ToString("0.0", culture));
        private static string FormatPower(float watts, System.Globalization.CultureInfo culture) =>
            string.Format(RdsLocalization.Get("fleet.telemetry.power_format", "{0} W"), watts.ToString("0.#", culture));
        private static string FormatPercent(float percent, string format, System.Globalization.CultureInfo culture) =>
            string.Format(RdsLocalization.Get("fleet.telemetry.percent_format", "{0}%"), percent.ToString(format, culture));
        private void RefreshTelemetry(BoosterInstallation robot)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetTelemetry);
            var culture = RdsLocalization.NumberCulture();
            if (robot == null || statValues[0] == null) return;
            var monitor = robot.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            var bank = monitor == null ? null : monitor.electrobank;
            float charge = bank == null ? 0f : bank.Charge;
            float capacity = RdsBatteryCapacity.Get(bank);
            if (bank == null) SetStat(0,RdsLocalization.Get("fleet.telemetry.no_battery", "No battery"));
            else SetStat(0,FormatEnergy(charge/1000f, capacity/1000f, capacity > 0f, culture),capacity > 0f ? charge/capacity : 0f);
            float totalCharge = 0f, totalCapacity = 0f;
            int installed = 0;
            bool knownCapacity = true;
            if (monitor != null && monitor.electroBankStorage != null)
                foreach (var item in monitor.electroBankStorage.items)
                {
                    if (item == null) continue;
                    var installedBank = item.GetComponent<Electrobank>();
                    if (installedBank == null) continue;
                    installed++;
                    totalCharge += installedBank.Charge;
                    float maximum = RdsBatteryCapacity.Get(installedBank);
                    if (maximum <= 0f || float.IsInfinity(maximum) || float.IsNaN(maximum)) knownCapacity = false;
                    else totalCapacity += maximum;
                }
            string batteryDetail = RdsLocalization.Get("fleet.telemetry.active_battery_2", "Active battery: ") +
                (bank == null ? RdsLocalization.Get("fleet.telemetry.none", "None") : bank.gameObject.GetProperName()) +
                "\n" + RdsLocalization.Get("fleet.telemetry.total_installed_energy", "Total installed energy: ") +
                FormatEnergy(totalCharge / 1000f, totalCapacity / 1000f, knownCapacity, culture) +
                "\n" + RdsLocalization.Get("fleet.telemetry.installed_banks", "Installed banks: ") + installed;
            if (batteryTip != null && batteryDetail != lastBatteryTip)
            { batteryTip.SetSimpleTooltip(batteryDetail); lastBatteryTip = batteryDetail; }
            float limit = selectedCarry == null ? 0f : selectedCarry.GetTotalValue();
            float mass = selectedCargo == null ? 0f : selectedCargo.MassStored();
            SetStat(1, selectedCargo == null || selectedCarry == null ? "—" : string.Format(RdsLocalization.Get("fleet.telemetry.mass_format", "{0} / {1} kg"), mass.ToString("0.#", culture), limit.ToString("0.#", culture)),limit > 0f ? mass/limit : 0f);
            RefreshFlightTelemetry(robot);
            var rate = ActivityPower.Read(monitor);
            SetStat(3,FormatPower(rate.Watts, culture));
            RefreshWorkTelemetry(robot);
            string detail = RdsLocalization.Get("fleet.telemetry.base_drain", "Base drain: ") + FormatPower(rate.Base, culture) + "\n" +
                RdsLocalization.Get("fleet.telemetry.work_surcharge", "Work surcharge: ") + FormatPercent(((rate.Activity - 1f)*100f), "0.#", culture) + "\n" +
                RdsLocalization.Get("fleet.telemetry.cargo_surcharge", "Cargo surcharge: ") + FormatPercent((rate.Load*100f), "0.#", culture) + "\n" +
                RdsLocalization.Get("fleet.telemetry.eco_multiplier", "ECO multiplier: ") + FormatPercent((robot.EnergyMultiplier*100f), "0", culture) + "\n" +
                RdsLocalization.Get("fleet.telemetry.calculated_drain", "Calculated drain: ") + FormatPower(rate.Watts, culture);
            if (powerTip != null && detail != lastPowerTip) { powerTip.SetSimpleTooltip(detail); lastPowerTip = detail; }
        }
        // Read the same native transition speed used for displacement, rather than
        // recomputing effects from the current cell or changing navigation attributes.
        private void RefreshFlightTelemetry(BoosterInstallation robot)
        {
            var culture = RdsLocalization.NumberCulture();
            var nav = selectedNavigator;
            float configured = nav == null ? 0f : nav.defaultSpeed;
            bool valid = configured > 0f && !float.IsNaN(configured) && !float.IsInfinity(configured);
            var transition = nav != null && nav.IsMoving() && nav.transitionDriver != null ? nav.transitionDriver.GetTransition : null;
            bool moving = valid && transition != null && transition.isLooping &&
                (transition.x != 0 || transition.y != 0) && transition.speed > 0f &&
                !float.IsNaN(transition.speed) && !float.IsInfinity(transition.speed);
            float speed = moving ? transition.speed : configured;
            float ratio = valid ? speed / configured : 1f;
            float delta = (ratio - 1f) * 100f;
            bool changed = moving && Mathf.Abs(delta) >= .05f;
            string percent = FormatPercent(delta, "+0.#;-0.#;0", culture);
            string state = !valid ? "—" : !moving ? RdsLocalization.Get("fleet.telemetry.base_idle", "Base (idle)") : changed ? percent : RdsLocalization.Get("fleet.telemetry.normal", "Normal");
            Color color = !changed ? Color.white : delta > 0f ? new Color(.53f,.83f,.53f) : new Color(.95f,.58f,.46f);
            SetStat(2,valid ? speed.ToString("0.###", culture) + RdsLocalization.Get("fleet.telemetry.t_s", " T/s") : "—");
            if (speedModifierLabel != null)
            {
                if (speedModifierLabel.text != state) speedModifierLabel.text = state;
                if (speedModifierLabel.color != color) speedModifierLabel.color = color;
            }
            string detail = !valid ? RdsLocalization.Get("fleet.telemetry.speed_unavailable", "Speed unavailable.") :
                RdsLocalization.Get("fleet.telemetry.configured_speed", "Configured speed: ") + configured.ToString("0.###", culture) + RdsLocalization.Get("fleet.telemetry.tiles_s", " tiles/s") +
                "\n" + RdsLocalization.Get("fleet.telemetry.rds_mobility_bonus", "FDS mobility bonus: ") + FormatPercent(((robot.FlightMultiplier - 1f)*100f), "+0.#;-0.#;0", culture) +
                "\n" + (moving ? RdsLocalization.Get("fleet.telemetry.transition_speed", "Transition speed: ") + speed.ToString("0.###", culture) + RdsLocalization.Get("fleet.telemetry.tiles_s", " tiles/s") +
                    "\n" + RdsLocalization.Get("fleet.telemetry.temporary_modifier", "Temporary modifier: ") + percent : RdsLocalization.Get("fleet.telemetry.no_active_movement_transition", "No active movement transition.")) +
                "\n" + (robot.HasSkill(10) ? RdsLocalization.Get("fleet.telemetry.learned_aquatic_mobility", "Learned aquatic mobility: ") + FormatPercent((AquaticNavigation.SpeedFactor(robot) * 100f), "0.#", culture) : RdsLocalization.Get("fleet.telemetry.no_sealing_i", "No Sealing I.")) +
                "\n" + RdsLocalization.Get("fleet.telemetry.navigation_value_not_measured_distance_per_second", "Navigation value, not measured distance per second. Updated every 0.75 UI seconds.");
            if (speedTip != null && detail != lastSpeedTip) { speedTip.SetSimpleTooltip(detail); lastSpeedTip = detail; }
        }
        // Read the same environmental factor as WorkExperience; no work or navigation mutation.
        private void RefreshWorkTelemetry(BoosterInstallation robot)
        {
            var culture = RdsLocalization.NumberCulture();
            var worker = selectedWorker;
            bool active = WorkExperience.TryGetEligibleWork(worker, robot, out var work, out _);
            bool otherWork = !active && worker != null && worker.GetState() == WorkerBase.State.Working;
            bool submerged = active && AquaticWorkPermission.IsSubmergedTechnicalWork(worker, work, robot);
            float multiplier = AquaticWorkPermission.WorkMultiplier(robot, submerged);
            SetStat(4,FormatPercent((multiplier * 100f), "0.#", culture));
            float factor = AquaticWorkPermission.WorkFactor(robot, submerged);
            bool penalized = submerged && factor < 1f;
            string state = penalized ? RdsLocalization.Get("fleet.telemetry.50_submerged", "-50% submerged") : submerged ? RdsLocalization.Get("fleet.telemetry.submerged_stabilized", "Submerged (stabilized)") : active ? RdsLocalization.Get("fleet.telemetry.working", "Working") : otherWork ? RdsLocalization.Get("fleet.telemetry.base_not_applied", "Base (not applied)") : RdsLocalization.Get("fleet.telemetry.base_idle_2", "Base (idle)");
            Color color = penalized ? new Color(.95f,.58f,.46f) : Color.white;
            if (workModifierLabel != null)
            {
                if (workModifierLabel.text != state) workModifierLabel.text = state;
                if (workModifierLabel.color != color) workModifierLabel.color = color;
            }
            string detail = RdsLocalization.Get("fleet.telemetry.industrial_multiplier", "Industrial multiplier: ") + FormatPercent((robot.IndustrialWorkMultiplier * 100f), "0.#", culture) +
                "\n" + RdsLocalization.Get("fleet.telemetry.aquatic_factor", "Aquatic factor: ") + FormatPercent((factor * 100f), "0.#", culture) +
                "\n" + (active ? RdsLocalization.Get("fleet.telemetry.expected_rds_multiplier", "Expected FDS multiplier: ") : RdsLocalization.Get("fleet.telemetry.base_multiplier_not_actively_applied", "Base multiplier (not actively applied): ")) + FormatPercent((multiplier * 100f), "0.#", culture) +
                "\n" + RdsLocalization.Get("fleet.telemetry.not_measured_progress_see_realdt_and_workdt", "Not measured progress; see realDt and workDt in the Industrial work log.");
            if (workTip != null && detail != lastWorkTip) { workTip.SetSimpleTooltip(detail); lastWorkTip = detail; }
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private static void RowValue(TMPro.TMP_Text label, string value)
        {
            if (label != null && label.text != value) label.text = value;
        }
        private static void RowFill(RectTransform fill, float fraction)
        {
            if (fill == null) return;
            var max = new Vector2(Mathf.Clamp01(fraction), 1f);
            if (fill.anchorMax != max) fill.anchorMax = max;
        }
        private void RefreshFleetRows()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetRows);
            var culture = RdsLocalization.NumberCulture();
            foreach (var row in fleetRowTelemetry)
            {
                if (row.Robot == null || !row.Robot.Alive) continue;
                if (row.Background != null)
                {
                    Color background = row.Robot == selectedRobot ? new Color(.29f,.36f,.46f,1f) : new Color(.19f,.22f,.29f,1f);
                    if (row.Background.color != background) row.Background.color = background;
                }
                float charge = 0f, capacity = 0f;
                int count = 0;
                bool known = true;
                if (row.Monitor != null && row.Monitor.electroBankStorage != null)
                    foreach (var item in row.Monitor.electroBankStorage.items)
                    {
                        if (item == null) continue;
                        var bank = item.GetComponent<Electrobank>();
                        if (bank == null) continue;
                        count++;
                        float maximum = RdsBatteryCapacity.Get(bank);
                        float current = bank.Charge;
                        if (!Finite(maximum) || maximum <= 0f || !Finite(current)) known = false;
                        else { capacity += maximum; charge += Mathf.Clamp(current, 0f, maximum); }
                    }
                bool energyKnown = known && capacity > 0f && Finite(capacity) && Finite(charge);
                float energy = energyKnown ? Mathf.Clamp01(charge / capacity) : 0f;
                RowValue(row.Subtitle, string.Format(RdsLocalization.Get("fleet.row.subtitle", "Level {0} · {1}"), row.Robot.Level, Status(row.Robot)));
                RowValue(row.Energy, string.Format(count == 1 ? RdsLocalization.Get("fleet.row.energy_one", "{0} battery  |  {1}") : RdsLocalization.Get("fleet.row.energy_many", "{0} batteries  |  {1}"), count,
                    energyKnown ? FormatPercent((energy * 100f), "0.#", culture) : count == 0 ? FormatPercent(0f, "0", culture) : "—"));
                RowFill(row.EnergyFill, energy);
                float hp = row.Health == null ? -1f : row.Health.hitPoints;
                float max = row.Health == null ? -1f : row.Health.maxHitPoints;
                bool valid = Finite(hp) && Finite(max) && hp >= 0f && max > 0f;
                float health = valid ? Mathf.Clamp01(hp / max) : 0f;
                RowValue(row.Integrity, valid ? string.Format(RdsLocalization.Get("fleet.telemetry.integrity_format", "{0}/{1} HP"), hp.ToString("0.#", culture), max.ToString("0.#", culture)) : "—");
                RowFill(row.HealthFill, health);
                if (row.HealthImage != null)
                    row.HealthImage.color = !valid ? Color.gray : health >= .60f ? new Color(.47f,.72f,.54f) : health >= .30f ? new Color(.84f,.64f,.27f) : new Color(.82f,.33f,.31f);
            }
        }
        private static string ProfileBatteryText(BoosterInstallation target)
        {
            int count = BatteryCount(target);
            string format = count == 1 && !RdsLocalization.HasExternal(RdsLocalization.EffectiveLanguage, "fleet.profile.battery_status")
                ? RdsLocalization.Get("fleet.profile.battery_status_one", "{0} battery  |  {1}")
                : RdsLocalization.Get("fleet.profile.battery_status", "{0} batteries  |  {1}");
            return string.Format(format, count, Status(target));
        }
        // Roster presentation may survive any rebuild while its structural
        // key matches. Selected-robot commands and telemetry are rebuilt.
        private string FleetListKey(List<BoosterInstallation> visible, Dictionary<BoosterInstallation, int> cartridges)
        {
            var key = new System.Text.StringBuilder();
            var bounds = GetComponent<RectTransform>().rect;
            key.Append(worldFilter).Append('|').Append(orderByCartridge).Append('|').Append(RdsLocalization.EffectiveLanguage).Append('|')
                .Append(bounds.width).Append('|').Append(bounds.height);
            foreach (var group in visible.GroupBy(r => r.gameObject.GetMyWorldId()))
            {
                int id = group.Key;
                string name = WorldName(id) ?? "";
                var entity = WorldEntity(id);
                key.Append('|').Append(id).Append(':').Append(collapsedWorlds.Contains(id))
                    .Append(':').Append(entity == null ? 0 : entity.GetInstanceID())
                    .Append(':').Append(WorldColor(id)).Append(':').Append(name.Length).Append(':').Append(name);
                foreach (var robot in group)
                {
                    string robotName = robot.gameObject.GetProperName() ?? "";
                    key.Append('|').Append(robot.GetInstanceID()).Append(':').Append(cartridges[robot]).Append(':').Append(batchSelection.Contains(robot))
                        .Append(':').Append(robotName.Length).Append(':').Append(robotName);
                }
            }
            return key.ToString();
        }

        private void RefreshCore()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FleetCore);
            var robots = Robots();
            if (selectedRobot == null || !robots.Contains(selectedRobot)) selectedRobot = null;
            var worlds = robots.Select(r => r.gameObject.GetMyWorldId()).Distinct().ToList();
            if (worldFilter != int.MinValue && !worlds.Contains(worldFilter))
            { worldFilter = int.MinValue; batchSelection.Clear(); ClearBatchConfirmation(); batchResult = null; }
            if (batchSelection.RemoveWhere(r => !InBatchScope(r) || !BoosterInstallation.Live.Contains(r)) > 0) ClearBatchConfirmation();
            if (batchDismantleConfirm != null && batchDismantleConfirm.Any(e => !InBatchScope(e.Key) || e.Key.gameObject.GetMyWorldId() != e.Value)) ClearBatchConfirmation();
            // One bounded physical-slot read per robot in the existing UI refresh.
            // The mask is reused for sort, signature, row reuse and icons.
            var cartridges = new Dictionary<BoosterInstallation, int>(robots.Count);
            foreach (var robot in robots) cartridges.Add(robot, robot.FleetCartridgeMask);
            var visible = robots.Where(r => worldFilter == int.MinValue || r.gameObject.GetMyWorldId() == worldFilter).ToList();
            if (orderByCartridge)
                visible = visible.OrderBy(r => r.gameObject.GetMyWorldId())
                    .ThenByDescending(r => cartridges[r] & (BoosterInstallation.FleetUnknownCartridge - 1))
                    .ThenByDescending(r => cartridges[r] & BoosterInstallation.FleetUnknownCartridge)
                    .ToList(); // stable: original name and instance-ID order break ties
            if (selectedRobot != null && !visible.Contains(selectedRobot)) selectedRobot = null;
            if (selectedRobot == null && visible.Count > 0) selectedRobot = visible[0];
            if (dismantleConfirm != selectedRobot || (dismantleConfirm != null && !dismantleConfirm.CanRequestDismantle)) dismantleConfirm = null;
            if (swapSelectionRobot != selectedRobot || (swapSelectionRobot != null && !swapSelectionRobot.CanSelectReplacement(swapSelectionTag))) ClearSwapSelection();
            string key;
            bool debugLevel;
            using (PerformanceProbe.Begin(PerfMetric.FleetSignature))
            {
                key = worldFilter + "/" + orderByCartridge + "/" + string.Join(";", robots.Select(r => r.GetInstanceID() + ":" + cartridges[r] + ":" + r.gameObject.GetProperName() + ":" + r.gameObject.GetMyWorldId() + ":" + BatteryCount(r) + Status(r) + BoosterState(r) + r.HasDock() + r.HibernationRequested)) + "/" + (selectedRobot == null ? 0 : selectedRobot.GetInstanceID());
                key += "/batch:" + string.Join(",", batchSelection.Select(r => r.GetInstanceID() + ":" + r.CanRequestDismantle + ":" + r.DismantleRequested + ":" + r.DismantleCommitStarted + ":" + r.CanRequestRepair + ":" + r.RepairRequested).OrderBy(x => x)) + "/batchConfirm:" + (batchDismantleConfirm != null);
                debugLevel = DebugCharge.InstantBuildActive;
                key += "/debugLevel:" + debugLevel + "/swapSelection:" + swapSelectionTag;
                if (selectedRobot != null) key += "/reset:" + selectedRobot.CanRequestSkillReset + ":" + selectedRobot.SkillResetRequested + "/repair:" + selectedRobot.CanRequestRepair + ":" + selectedRobot.RepairRequested + "/dismantle:" + selectedRobot.CanRequestDismantle + "/confirm:" + (dismantleConfirm == selectedRobot) + "/level:" + selectedRobot.Level + "/skills:" + selectedRobot.LearnedSkills + "/sleep:" + selectedRobot.CanToggleHibernation + "/stock:" + string.Join(",", BoosterInstallation.Supported.Select(tag => Stock(selectedRobot,tag)));
                var screenBounds = GetComponent<RectTransform>().rect;
                key += "/size:" + Mathf.RoundToInt(screenBounds.width) + "x" + Mathf.RoundToInt(screenBounds.height) + "/locale:" + RdsLocalization.EffectiveLanguage;
            }
            if (signature == key && content != null)
            {
                if (selectedRobot != null && xpLabel != null && displayedExperience != selectedRobot.Experience)
                {
                    displayedExperience = selectedRobot.Experience;
                    xpLabel.text = string.Format(RdsLocalization.Get("fleet.profile.experience", "XP: {0} / {1}"), displayedExperience.ToString("N0"), selectedRobot.NextLevelExperience.ToString("N0"));
                }
                RefreshTelemetry(selectedRobot);
                RefreshFleetRows();
                return;
            }
            using var rebuildScope = PerformanceProbe.Begin(PerfMetric.FleetRebuild);
            Array.Clear(statValues,0,statValues.Length);
            Array.Clear(statFills,0,statFills.Length);
            selectedCargo = null; selectedNavigator = null; selectedCarry = null;
            string listKey = FleetListKey(visible, cartridges);
            bool reuseFleetList = fleetListKey == listKey && content != null &&
                fleetScroll != null && fleetScroll.content != null && fleetScroll.transform.IsChildOf(content.transform);
            ReadNativeStyle();
            string layoutKey = TreeLayoutKey();
            bool reuseTree = selectedRobot != null && treeLayoutKey == layoutKey && content != null &&
                cachedTreePanel != null && detailScroll != null && detailScroll.content != null &&
                cachedTreePanel.transform.IsChildOf(content.transform) && skillNodes.Count == BoosterInstallation.SkillCount &&
                skillNodes.Values.All(v => v.Background != null && v.Button != null && v.Tip != null);
            if (!reuseFleetList) fleetRowTelemetry.Clear();
            speedTip = null; lastSpeedTip = null; speedModifierLabel = null;
            workTip = null; lastWorkTip = null; workModifierLabel = null; selectedWorker = null;
            xpLabel = null;
            displayedExperience = -1;
            float scroll = fleetScroll == null ? 1f : fleetScroll.verticalNormalizedPosition;
            float detailPosition = detailScroll == null ? 1f : detailScroll.verticalNormalizedPosition;
            float detailHorizontal = detailScroll == null ? 0f : detailScroll.horizontalNormalizedPosition;
            float boosterPosition = boosterScroll == null ? 1f : boosterScroll.verticalNormalizedPosition;
            signature = key;
            fleetListKey = null;
            treeLayoutKey = null;
            boundTreeRobot = null;
            if (reuseTree)
            {
                detachedTreePanel = cachedTreePanel;
                detailScroll.StopMovement();
                detachedTreePanel.SetActive(false);
                detachedTreePanel.transform.SetParent(transform, false);
            }
            else
            {
                cachedTreePanel = null;
                skillNodes.Clear();
                skillBorders.Clear();
                skillWires.Clear();
            }
            if (reuseFleetList)
            {
                // Preserve the viewport and row callbacks. The scrollbar is a
                // sibling, so disconnect it before destroying the old content.
                detachedFleetViewport = fleetScroll.gameObject;
                fleetScroll.StopMovement();
                fleetScroll.verticalScrollbar = null;
                detachedFleetViewport.SetActive(false);
                detachedFleetViewport.transform.SetParent(transform, false);
            }
            if (content != null) { content.SetActive(false); Destroy(content); }
            content = Region(transform, "RDSFleetContent", Vector2.zero, Vector2.one, new Color(.19f,.22f,.29f,1f));
            var header = Region(content.transform, "Header", new Vector2(0,1), Vector2.one, Accent);
            var hr = header.GetComponent<RectTransform>(); hr.offsetMin = new Vector2(0,-68); hr.offsetMax = Vector2.zero;
            var title = Line(); Label(title, RdsLocalization.Get("fleet.profile.flydos", "FLYDOS")); Place(title, header.transform, 14, 7, 18f);
            int powered = robots.Count(Powered);
            FitText(header.transform,"FleetCounts",string.Format(RdsLocalization.Get("fleet.header.counts", "Total: {0}  |  Powered: {1}  |  No power: {2}"), robots.Count, powered, robots.Count-powered),.01f,.02f,.43f,.53f,16f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
            var left = Region(content.transform, "Fleet", Vector2.zero, new Vector2(.28f,1), new Color(.13f,.16f,.22f,1f));
            var right = Region(content.transform, "Details", new Vector2(.28f,0), Vector2.one, new Color(.23f,.27f,.35f,1f));
            left.GetComponent<RectTransform>().offsetMin = Vector2.zero; left.GetComponent<RectTransform>().offsetMax = new Vector2(-2,-70);
            right.GetComponent<RectTransform>().offsetMin = new Vector2(2,0); right.GetComponent<RectTransform>().offsetMax = new Vector2(0,-70);
            var profile = Area(left.transform,"Profile",0,.6918f,1,1,PanelColor,2);
            var target = selectedRobot;
            PerformanceProbe.ForceCanvasUpdate();
            if(target != null)
            {
                var portrait = Area(profile.transform,"Portrait",.025f,.254f,.52f,.970f,new Color(.18f,.21f,.27f,1f),3);
                IconAt(portrait.transform,SafeSprite(target.gameObject),.03f,.03f,.97f,.97f);
                var info = Area(profile.transform,"ProfileInfo",.53f,.254f,.975f,.970f,new Color(.26f,.29f,.36f,1f),3);
                bool canRename = CanRename(target);
                FitText(info.transform,"Name",target.gameObject.GetProperName(),0,.75f,canRename ? .73f : 1f,1,20f,TMPro.TextAlignmentOptions.Center,Color.white);
                if (canRename)
                {
                    var edit = Area(info.transform,"Rename",.73f,.75f,1f,1f,Accent,2);
                    Sprite icon = RenameSprite();
                    if (icon != null)
                    {
                        IconAt(edit.transform,icon,.13f,.10f,.87f,.90f);
                        Click(edit,()=>OpenRename(target));
                    }
                    else NativeActionButton(edit,RdsLocalization.Get("fleet.profile.edit", "Edit"),()=>OpenRename(target),12f);
                    edit.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.NativeFormat("fleet.rename.edit_name_tip", "Change name: {0}", "STRINGS.UI.TOOLTIPS.EDITNAMEGENERIC", Convert.ToString(STRINGS.UI.TOOLTIPS.EDITNAMEGENERIC), target.gameObject.GetProperName()));
                }
                FitText(info.transform,"Level",string.Format(RdsLocalization.Get("fleet.profile.level", "Level: {0}"), target.Level),0,.54f,1,.75f,16f,TMPro.TextAlignmentOptions.Center,Color.white);
                FitText(info.transform,"PointsLabel",RdsLocalization.Get("fleet.profile.available_points", "Available points"),0,.34f,1,.54f,15f,TMPro.TextAlignmentOptions.Center,Color.white);
                FitText(info.transform,"Points",target.AvailableSkillPoints.ToString(),0,0,1,.34f,42f,TMPro.TextAlignmentOptions.Center,Color.white);
                var xp = Area(profile.transform,"XP",.025f,.134f,.975f,.239f,new Color(.12f,.14f,.18f,1f),2);
                FitText(xp.transform,"XPText",string.Format(RdsLocalization.Get("fleet.profile.experience", "XP: {0} / {1}"), target.Experience.ToString("N0"), target.NextLevelExperience.ToString("N0")),0,0,debugLevel && target.Experience < BoosterInstallation.MaximumExperience ? .62f : 1f,1,14f,TMPro.TextAlignmentOptions.Center,Color.white);
                xpLabel = xp.GetComponentInChildren<TMPro.TMP_Text>(true);
                displayedExperience = target.Experience;
                if (debugLevel && target.Experience < BoosterInstallation.MaximumExperience)
                {
                    var maxLevel = Area(xp.transform,"DebugMaxLevel",.63f,0,1,1,Accent,2);
                    FitText(maxLevel.transform,"Label",RdsLocalization.Get("fleet.profile.level_23_debug", "Level 23 (Debug)"),0,0,1,1,13f,TMPro.TextAlignmentOptions.Center,Color.white);
                    Click(maxLevel,()=>{ if (target != null && target.SetTestMaximumLevel()) { signature=null; Refresh(); } });
                    maxLevel.AddComponent<ToolTip>().SetSimpleTooltip(string.Format(RdsLocalization.NumberCulture(), RdsLocalization.Get("fleet.profile.test_grants_1_580_000_xp_to", "Test: grants {0:N0} XP to selected Flydo. Saved; does not learn skills."), BoosterInstallation.MaximumExperience));
                }
                var energy = Area(profile.transform,"Energy",.025f,0f,.975f,.119f,new Color(.18f,.21f,.27f,1f),2);
                FitText(energy.transform,"BatteryStatus",ProfileBatteryText(target),0,0,1,1,16f,TMPro.TextAlignmentOptions.Center,Powered(target)?new Color(.65f,.83f,.65f):new Color(.9f,.65f,.55f));
                Click(portrait,()=>Focus(target));
                portrait.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.WithNativeNames("fleet.profile.locate_flydo", "Locate Flydo", RdsLocalization.Get("fleet.profile.locate_flydo.native_format", "Locate: {0}"), "STRINGS.ROBOTS.MODELS.FLYDO.NAME"));
            }
            var listArea=Area(left.transform,"ListArea",0,0,1,.6918f,PanelColor,2);
            float commandsTop = 4f;
            CommandHeader(listArea.transform,"IndividualHeader",RdsLocalization.Get("fleet.profile.individual_commands", "Individual commands"),commandsTop,individualCommandsOpen,()=>{
                individualCommandsOpen = !individualCommandsOpen;
                if (!individualCommandsOpen) dismantleConfirm = null;
                signature=null; Refresh();
            });
            commandsTop += 34f;
            if (individualCommandsOpen && target != null)
            {
                var individualPanel = CommandSection(listArea.transform,"IndividualCommands",commandsTop,72f,PanelColor);
                var repair = Area(individualPanel.transform,"Repair",.51f,.51f,.975f,1f,Accent,2);
                NativeActionButton(repair,target.RepairRequested ? RdsLocalization.Get("fleet.profile.cancel_repair", "Cancel repair") : RdsLocalization.Get("fleet.profile.repair", "Repair"),()=>{ if(target != null) target.SetRepair(!target.RepairRequested); signature=null; Refresh(); },14f,target.RepairRequested || target.CanRequestRepair);
                repair.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.profile.dock_repair_with_original_material_and_technical", "Dock repair with original material and technical work proportional to damage."));
                var locate = Area(individualPanel.transform,"Locate",.51f,0f,.975f,.49f,Accent,2);
                NativeActionButton(locate,RdsLocalization.Get("fleet.profile.locate", "Locate"),()=>Focus(target),14f);
                locate.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.WithNativeNames("fleet.profile.locate_flydo", "Locate Flydo", RdsLocalization.Get("fleet.profile.locate_flydo.native_format", "Locate: {0}"), "STRINGS.ROBOTS.MODELS.FLYDO.NAME"));
                if(dismantleConfirm == target)
                {
                    var back = Area(individualPanel.transform,"DismantleBack",.025f,.51f,.49f,1f,Accent,2);
                    NativeActionButton(back,RdsLocalization.Get("fleet.batch.back", "Back"),()=>{ dismantleConfirm=null; signature=null; Refresh(); });
                }
                else
                {
                    var sleep = Area(individualPanel.transform,"Hibernate",.025f,.51f,.49f,1f,Accent,2);
                    NativeActionButton(sleep,target.HibernationRequested ? RdsLocalization.Get("fleet.profile.wake", "Wake") : RdsLocalization.Get("fleet.profile.hibernate", "Hibernate"),()=>{ if(target!=null) target.ToggleHibernation(); signature=null; Refresh(); },15f, target.CanToggleHibernation);
                    sleep.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.profile.hibernate_at_the_dock_or_wake_finish", "Hibernate at the dock or wake. Finish maintenance before hibernating."));
                }
                bool pendingDismantle = target.DismantleRequested;
                bool confirming = dismantleConfirm == target;
                bool canDismantle = !target.DismantleCommitStarted && (pendingDismantle || target.CanRequestDismantle);
                var dismantle = Area(individualPanel.transform,"Dismantle",.025f,0f,.49f,.49f,canDismantle ? new Color(.48f,.23f,.23f,1f) : PanelColor,2);
                dismantle.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.profile.permanent_dismantling_60_s_of_technical_work", "Permanent dismantling: 60 s of technical work at a powered dock. Returns materials based on health, batteries and cartridges. XP and skills are lost."));
                NativeActionButton(dismantle,pendingDismantle ? RdsLocalization.Get("fleet.profile.cancel_dism", "Cancel dism.") : confirming ? RdsLocalization.Get("fleet.rename.confirm", "Confirm") : RdsLocalization.Get("fleet.profile.dismantle", "Dismantle"),()=>{
                    if (target != null && target.Alive)
                    {
                        if (target.DismantleRequested) target.SetDismantle(false);
                        else if (dismantleConfirm == target) { target.SetDismantle(true); dismantleConfirm=null; }
                        else if (target.CanRequestDismantle) { batchDismantleConfirm=null; dismantleConfirm=target; }
                    }
                    signature=null; Refresh();
                },14f,canDismantle,!pendingDismantle);
                commandsTop += 76f;
                // A Flydo without learned skills has no reset command.
                if (target.LearnedSkills != 0 || target.SkillResetRequested)
                {
                    var resetPanel = CommandSection(listArea.transform,"SkillResetCommand",commandsTop,32f,PanelColor);
                    var reset = Area(resetPanel.transform,"SkillReset",.025f,0,.975f,1,Accent,2);
                    NativeActionButton(reset,target.SkillResetRequested ? RdsLocalization.Get("fleet.profile.cancel_reset", "Cancel reset") : RdsLocalization.Get("fleet.profile.reset_upgrades", "Reset upgrades"),()=>{
                        if (target != null) target.SetSkillReset(!target.SkillResetRequested);
                        signature=null; Refresh();
                    },14f,target.SkillResetRequested || target.CanRequestSkillReset);
                    reset.AddComponent<ToolTip>().SetSimpleTooltip(
                        RdsLocalization.Get("fleet.profile.30_s_of_technical_work_at_a", "30 s of technical work at a powered dock. Refunds all spent points and drops all cartridges; preserves XP and level."));
                    commandsTop += 36f;
                }
            }
            CommandHeader(listArea.transform,"CollectiveHeader",RdsLocalization.Get("fleet.profile.collective_commands", "Collective commands"),commandsTop,collectiveCommandsOpen,()=>{
                collectiveCommandsOpen = !collectiveCommandsOpen;
                if (!collectiveCommandsOpen) batchDismantleConfirm = null;
                signature=null; Refresh();
            });
            commandsTop += 34f;
            if (collectiveCommandsOpen)
            {
                var collectivePanel = CommandSection(listArea.transform,"CollectiveCommands",commandsTop,186f,PanelColor);
                // Both controls share the existing first line of collective
                // commands. WorldCommands starts 48 units below the top.
                var allAsteroids = Region(collectivePanel.transform,"AllAsteroids",
                    new Vector2(.025f,1f),new Vector2(.49f,1f),Color.clear);
                var allRect = allAsteroids.GetComponent<RectTransform>();
                allRect.offsetMin = new Vector2(0,-34f); allRect.offsetMax = new Vector2(0,-7f);
                NativeActionButton(allAsteroids,RdsLocalization.Get("fleet.profile.all_asteroids", "All asteroids"),()=>Filter(int.MinValue),14f);
                var sort = Region(collectivePanel.transform,"FleetSort",
                    new Vector2(.51f,1f),new Vector2(.975f,1f),Color.clear);
                var sortRect = sort.GetComponent<RectTransform>();
                sortRect.offsetMin = new Vector2(0,-34f); sortRect.offsetMax = new Vector2(0,-7f);
                NativeActionButton(sort,orderByCartridge
                    ? RdsLocalization.Get("fleet.sort.cartridge", "Order: cartridge")
                    : RdsLocalization.Get("fleet.sort.name", "Order: name"),()=>{
                        orderByCartridge = !orderByCartridge;
                        signature = null;
                        if (fleetScroll != null) fleetScroll.verticalNormalizedPosition = 1f;
                        Refresh();
                    },14f);
                sort.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.sort.tooltip", "Switch between name and installed cartridge order within each asteroid. Does not change selection or work orders."));
                BuildWorldCommands(collectivePanel.transform,visible);
                commandsTop += 190f;
            }
            if (reuseFleetList)
            {
                using var listScope = PerformanceProbe.Begin(PerfMetric.FleetListReuse);
                var viewport = detachedFleetViewport;
                viewport.transform.SetParent(listArea.transform, false);
                var vr = viewport.GetComponent<RectTransform>();
                vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
                vr.offsetMin = new Vector2(6,6); vr.offsetMax = new Vector2(-6,-commandsTop);
                viewport.SetActive(true);
                AddScrollbars(fleetScroll,false);
                foreach (var row in fleetRowTelemetry)
                {
                    if (row.Robot == null || !row.Robot.Alive) continue;
                    row.Health = row.Robot.GetComponent<Health>();
                    row.Monitor = row.Robot.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
                }
                detachedFleetViewport = null;
            }
            else
            {
                using var listScope = PerformanceProbe.Begin(PerfMetric.FleetListBuild);
                var viewport = Region(listArea.transform, "Viewport", Vector2.zero, Vector2.one, new Color(.13f,.16f,.22f,1f));
                viewport.GetComponent<RectTransform>().offsetMin = new Vector2(6,6); viewport.GetComponent<RectTransform>().offsetMax = new Vector2(-6,-commandsTop);
                viewport.GetComponent<Image>().raycastTarget = true;
                viewport.AddComponent<RectMask2D>();
                fleetScroll = viewport.AddComponent<ScrollRect>(); fleetScroll.horizontal = false; fleetScroll.vertical = true; fleetScroll.movementType = ScrollRect.MovementType.Clamped; fleetScroll.scrollSensitivity = 36f; fleetScroll.viewport = viewport.GetComponent<RectTransform>();
                var list = new GameObject("FleetRows", typeof(RectTransform)); list.transform.SetParent(viewport.transform,false);
                var lr = list.GetComponent<RectTransform>(); lr.anchorMin = new Vector2(0,1); lr.anchorMax = new Vector2(1,1); lr.pivot = new Vector2(.5f,1); lr.anchoredPosition = Vector2.zero;
                float top = 4;
                foreach (var group in visible.GroupBy(r => r.gameObject.GetMyWorldId()))
                {
                    int id = group.Key;
                    var entity = WorldEntity(id);
                    bool isSelected = worldFilter == id;
                    bool collapsed = collapsedWorlds.Contains(id);
                    // Keep the native world hue as an accent, not the selection indicator.
                    Color hue = WorldColor(id);
                    Color background = isSelected ? new Color(.25f,.43f,.59f,1f) : Color.Lerp(new Color(.22f,.25f,.32f,1f),hue,.22f);
                    Row(null, list.transform, top, 48, background, entity == null ? null : entity.GetUISprite());
                    var worldRow = list.transform.GetChild(list.transform.childCount-1).gameObject;
                    // Separate sibling hit areas: the expand button cannot trigger selection.
                    var select = Area(worldRow.transform,"SelectWorld",0,0,.84f,1,Color.clear);
                    float labelStart = entity == null ? .04f : .16f;
                    FitText(select.transform,"WorldName",WorldName(id) + " (" + group.Count() + ")",labelStart,.38f,1,1,16f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                    FitText(select.transform,"SelectionState",isSelected ? RdsLocalization.Get("fleet.profile.selected", "Selected") : RdsLocalization.Get("fleet.profile.select", "Select"),labelStart,0,1,.40f,12f,TMPro.TextAlignmentOptions.MidlineLeft,isSelected ? new Color(.77f,.93f,1f,1f) : new Color(.72f,.75f,.81f,1f));
                    Click(select,()=>Filter(id));
                    select.AddComponent<ToolTip>().SetSimpleTooltip(isSelected ? RdsLocalization.Get("fleet.profile.click_to_show_all_asteroids", "Click to show all asteroids.") : RdsLocalization.Get("fleet.profile.select_this_asteroid", "Select this asteroid."));
                    var toggle = Area(worldRow.transform,"ToggleWorldRows",.84f,0,1,1,new Color(.15f,.18f,.24f,1f),3);
                    FitText(toggle.transform,"ToggleLabel",collapsed ? "+" : "−",0,0,1,1,23f,TMPro.TextAlignmentOptions.Center,Color.white);
                    Click(toggle,()=>ToggleWorldRows(id));
                    toggle.AddComponent<ToolTip>().SetSimpleTooltip(collapsed ? RdsLocalization.Get("fleet.profile.expand_flydos", "Expand Flydos") : RdsLocalization.Get("fleet.profile.collapse_flydos", "Collapse Flydos"));
                    top += 52;
                    if (collapsed) continue;
                    foreach (var robot in group)
                    {
                        Row(null, list.transform, top, 92, robot == selectedRobot ? new Color(.29f,.36f,.46f,1f) : new Color(.19f,.22f,.29f,1f));
                        var rowObject = list.transform.GetChild(list.transform.childCount-1).gameObject;
                        var profileHit = Area(rowObject.transform,"SelectProfile",0,0,1,1,Color.clear);
                        IconAt(profileHit.transform,SafeSprite(robot.gameObject),.01f,.57f,.16f,.99f);
                        float cartridgeReserve = BuildRosterCartridges(profileHit.transform, cartridges[robot]);
                        FitText(profileHit.transform,"RobotName",robot.gameObject.GetProperName(),.16f,.78f,1f,1,16f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                        RosterTextEnd(profileHit.transform,"RobotName",cartridgeReserve);
                        FitText(profileHit.transform,"RobotStatus","—",.16f,.59f,1f,.81f,12f,TMPro.TextAlignmentOptions.MidlineLeft,new Color(.73f,.77f,.83f));
                        RosterTextEnd(profileHit.transform,"RobotStatus",cartridgeReserve);
                        IconAt(profileHit.transform,SkillIcon(23),.015f,.35f,.12f,.57f);
                        FitText(profileHit.transform,"RowEnergy","—",.12f,.35f,.99f,.59f,13f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                        var energyTrack = Area(profileHit.transform,"EnergyTrack",.04f,.32f,.96f,.36f,new Color(.08f,.10f,.14f,1f));
                        var energyFill = Area(energyTrack.transform,"Fill",0,0,0,1,new Color(.47f,.71f,.81f));
                        IconAt(profileHit.transform,SkillIcon(28),.015f,.07f,.12f,.29f);
                        FitText(profileHit.transform,"HealthTitle",RdsLocalization.Get("fleet.profile.integrity", "Integrity"),.12f,.07f,.56f,.30f,13f,TMPro.TextAlignmentOptions.MidlineLeft,Color.white);
                        FitText(profileHit.transform,"RowHealth","—",.56f,.07f,.99f,.30f,13f,TMPro.TextAlignmentOptions.MidlineRight,Color.white);
                        var healthTrack = Area(profileHit.transform,"HealthTrack",.04f,.035f,.96f,.085f,new Color(.08f,.10f,.14f,1f));
                        var healthFill = Area(healthTrack.transform,"Fill",0,0,0,1,new Color(.47f,.72f,.54f));
                        fleetRowTelemetry.Add(new FleetRowTelemetry {
                            Robot = robot, Health = robot.GetComponent<Health>(), Monitor = robot.gameObject.GetSMI<RobotElectroBankMonitor.Instance>(),
                            Subtitle = profileHit.transform.Find("RobotStatus").GetComponentInChildren<TMPro.TMP_Text>(true),
                            Energy = profileHit.transform.Find("RowEnergy").GetComponentInChildren<TMPro.TMP_Text>(true),
                            Integrity = profileHit.transform.Find("RowHealth").GetComponentInChildren<TMPro.TMP_Text>(true),
                            EnergyFill = energyFill.GetComponent<RectTransform>(), HealthFill = healthFill.GetComponent<RectTransform>(), HealthImage = healthFill.GetComponent<Image>(), Background = rowObject.GetComponent<Image>()
                        });
                        Click(profileHit,()=>SelectRobot(robot));
                        bool marked = batchSelection.Contains(robot);
                        var mark = Area(rowObject.transform,"BatchSelect",1,1,1,1,marked ? new Color(.25f,.43f,.59f,1f) : new Color(.13f,.16f,.21f,1f));
                        var markRect = mark.GetComponent<RectTransform>();
                        markRect.offsetMin = new Vector2(-27f,-28f); markRect.offsetMax = new Vector2(-5f,-6f);
                        FitText(mark.transform,"Mark",marked ? "X" : "",0,0,1,1,13f,TMPro.TextAlignmentOptions.Center,Color.white);
                        Click(mark,()=>ToggleBatchRobot(robot));
                        mark.AddComponent<ToolTip>().SetSimpleTooltip(RdsLocalization.Get("fleet.profile.mark_or_unmark_for_batch_commands_without", "Mark or unmark for batch commands without changing the profile."));
                        top += 96;
                    }
                }
                if (visible.Count == 0) { var empty = Line(); Label(empty,RdsLocalization.Get("fleet.profile.no_flydos_found", "No Flydos found.")); Row(empty,list.transform,top,42,new Color(.23f,.27f,.35f,1f)); top += 46; }
                lr.sizeDelta = new Vector2(0,top+4); fleetScroll.content = lr;
                AddScrollbars(fleetScroll,false);
            }
            fleetListKey = listKey;
            RefreshFleetRows();
            if(target == null)
            {
                TextAt(right.transform,RdsLocalization.Get("fleet.profile.select_a_flydo_from_the_list", "Select a Flydo from the list."),10,10);
                PerformanceProbe.ForceCanvasUpdate();
                fleetScroll.verticalNormalizedPosition = Mathf.Clamp01(scroll);
                return;
            }
            var telemetry=Area(right.transform,"TelemetryPanel",0,.89f,1,1,PanelColor,2);
            BuildTelemetry(telemetry.transform,target);
            if (reuseTree)
            {
                using var treeScope = PerformanceProbe.Begin(PerfMetric.FleetTreeReuse);
                detachedTreePanel.transform.SetParent(right.transform,false);
                var rect = detachedTreePanel.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0,.36f); rect.anchorMax = new Vector2(1,.89f);
                rect.offsetMin = new Vector2(2,2); rect.offsetMax = new Vector2(-2,-2);
                RefreshSkillNodes(target);
                Highlight(-1);
                detachedTreePanel.SetActive(true);
                detachedTreePanel = null;
            }
            else
            {
                cachedTreePanel=Area(right.transform,"UpgradePanel",0,.36f,1,.89f,PanelColor,2);
                BuildTree(cachedTreePanel.transform);
                RefreshSkillNodes(target);
            }
            treeLayoutKey = TreeLayoutKey();
            var boosterPanel=Area(right.transform,"BoosterPanel",0,0,1,.36f,PanelColor,2);
            BuildBoosters(boosterPanel.transform,target);
            // All three scroll positions can be restored after the final layout.
            PerformanceProbe.ForceCanvasUpdate();
            fleetScroll.verticalNormalizedPosition = Mathf.Clamp01(scroll);
            detailScroll.verticalNormalizedPosition=Mathf.Clamp01(detailPosition);
            detailScroll.horizontalNormalizedPosition=Mathf.Clamp01(detailHorizontal);
            boosterScroll.verticalNormalizedPosition=Mathf.Clamp01(boosterPosition);
        }
    }
}

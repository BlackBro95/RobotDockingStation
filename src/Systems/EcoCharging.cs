using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    public sealed class EcoCharging : KMonoBehaviour, ISim200ms
    {
        private static float InputWatts => GlobalOptions.Current.InputPerRobot;
        private static float ChargeWatts => GlobalOptions.Current.ChargePerRobot;
        private readonly Dictionary<GameObject, RobotElectroBankMonitor.Instance> requested =
            new Dictionary<GameObject, RobotElectroBankMonitor.Instance>();
        private DockingStation dock;
        private EnergyConsumer consumer;
        private Operational operational;
        private DockBoosterStorage service;
        private int lastCount = -1;
        private KBatchedAnimController dockAnim;
        private BoosterServiceWorkable dockWorkable;
        private MaintenanceVisual maintenanceVisual;
        private bool deliveredThisTick;
        private bool chargingVisual;
        private bool visualFailed;
        private bool? ecoTint;
        private string lastDockVisualClip;
        private KAnimSynchronizedController armForeground;
        private bool armForegroundReady;
        private EcoPilotVisual ecoPilot;
        private PipePulseVisual leftPipe;
        private PipePulseVisual rightPipe;
        private WorkLightVisual workLight;
        private MaintenanceHaloVisual maintenanceHalo;
        private ConsoleVisual consoleVisual;
        private HydraulicArmVisual hydraulicArm;
        private OverlayScreen overlayScreen;
        private bool diagnosticOverlay;
        private static readonly string[] ArmSymbols = { "mount", "upper", "lower", "tool" };

        protected override void OnSpawn()
        {
            base.OnSpawn();
            dock = GetComponent<DockingStation>();
            consumer = GetComponent<EnergyConsumer>();
            operational = GetComponent<Operational>();
            service = GetComponent<DockBoosterStorage>();
            dockAnim = GetComponent<KBatchedAnimController>();
            dockWorkable = GetComponent<BoosterServiceWorkable>();
            maintenanceVisual = GetComponent<MaintenanceVisual>();
            InitializeArmForeground();
            if (dock != null && dockAnim != null && GetComponent<Building>()?.Def.WidthInCells == 6)
            {
                ecoPilot = new EcoPilotVisual(gameObject, dockAnim);
                leftPipe = new PipePulseVisual(gameObject, dockAnim, "pipe_pulse_left");
                rightPipe = new PipePulseVisual(gameObject, dockAnim, "pipe_pulse_right");
                workLight = new WorkLightVisual(gameObject, dockAnim);
                maintenanceHalo = new MaintenanceHaloVisual(gameObject, dockAnim);
                consoleVisual = new ConsoleVisual(gameObject, dockAnim);
                // Only replace the old arm after the new graphics layer has initialized.
                if (armForegroundReady)
                {
                    try
                    {
                        hydraulicArm = HydraulicArmVisual.Create(gameObject, dockAnim, RestoreOriginalArm);
                        var oldDisplay = armForeground.synchronizedController as KBatchedAnimController;
                        foreach (string symbol in ArmSymbols)
                            oldDisplay.SetSymbolVisiblity(new KAnimHashedString("rds_robot_dock_" + symbol), false);
                        armForeground.Enable(false);
                    }
                    catch (System.Exception e)
                    {
                        hydraulicArm?.Dispose(); hydraulicArm = null;
                        RestoreOriginalArm();
                        Debug.LogWarning("[RobotDockingStation] R4HydraulicArm unavailable: " + e.Message);
                    }
                }
            }
            EnsureOverlayBinding();
        }

        // The native synchronized child follows clip changes and elapsed time.
        // Only the articulated arm is moved to the foreground; the building,
        // lever, monitor and ECO lamp retain their original controller/layer.
        private void InitializeArmForeground()
        {
            if (dockAnim == null || !dockAnim.HasAnimation("off_arm")) return;
            try
            {
                armForeground = new KAnimSynchronizedController(dockAnim, Grid.SceneLayer.TransferArm, "_arm");
                var child = armForeground.synchronizedController as KBatchedAnimController;
                if (child == null || !child.HasAnimation("working_loop_arm"))
                    throw new System.InvalidOperationException("Foreground arm controller unavailable");
                // Set the actual world render layer as well as the native child offset.
                child.SetSceneLayer(Grid.SceneLayer.TransferArm);
                foreach (string symbol in ArmSymbols)
                    dockAnim.SetSymbolVisiblity(new KAnimHashedString("rds_robot_dock_" + symbol), false);
                armForegroundReady = true;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] DockVisual arm foreground active layer=TransferArm dock=" + gameObject.GetInstanceID() +
                    " bodyZ=" + dockAnim.transform.position.z + " armZ=" + child.transform.position.z);
            }
            catch (System.Exception ex)
            {
                // Preserve the original arm, without blocking any dock operation.
                if (armForeground != null && armForeground.synchronizedController != null)
                    armForeground.Enable(false);
                foreach (string symbol in ArmSymbols)
                    dockAnim.SetSymbolVisiblity(new KAnimHashedString("rds_robot_dock_" + symbol), true);
                Debug.LogWarning("[RobotDockingStation] DockVisual arm foreground fallback: " + ex.Message);
            }
        }

        private void RestoreOriginalArm()
        {
            if (armForegroundReady && armForeground.synchronizedController is KBatchedAnimController original)
            {
                foreach (string symbol in ArmSymbols)
                    original.SetSymbolVisiblity(new KAnimHashedString("rds_robot_dock_" + symbol), true);
                armForeground.Enable(true);
            }
            else if (dockAnim != null)
                foreach (string symbol in ArmSymbols)
                    dockAnim.SetSymbolVisiblity(new KAnimHashedString("rds_robot_dock_" + symbol), true);
        }

        private void EnsureOverlayBinding()
        {
            var screen = OverlayScreen.Instance;
            if (ReferenceEquals(screen, overlayScreen)) return;
            if (!ReferenceEquals(overlayScreen, null)) overlayScreen.OnOverlayChanged -= OnOverlayChanged;
            overlayScreen = screen;
            if (overlayScreen != null)
            {
                overlayScreen.OnOverlayChanged += OnOverlayChanged;
                OnOverlayChanged(overlayScreen.GetMode());
            }
            else OnOverlayChanged(OverlayModes.None.ID);
        }

        private void OnOverlayChanged(HashedString mode)
        {
            bool hide = DockOverlayMask.IsDiagnosticMode(mode);
            if (hide == diagnosticOverlay) return;
            diagnosticOverlay = hide;
            // Event-driven, only this dock's graphics; no global scan or new tick.
            try
            {
                foreach (var mask in GetComponentsInChildren<DockOverlayMask>(true))
                    if (mask != null) mask.Apply(hide);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] DockOverlay FX fallback: " + error.Message);
            }

            try
            {
                // Real structure stays masked exactly as in the normal view.
                // Only the hydraulic FX clip and copied overlay colour change.
                hydraulicArm?.SetDiagnosticOverlay(hide);
                foreach (var link in GetComponentsInChildren<DockOverlayColour>(true))
                    if (link != null) link.Apply(hide);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] DockOverlay structural fallback: " + error.Message);
            }

            // If a native change invalidated the proxy while in an overlay,
            // retry the visual lease only for the still-authorized service.
            try
            {
                if (!hide && maintenanceVisual != null && dockWorkable != null)
                    maintenanceVisual.Begin(dockWorkable.GetWorker());
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] DockOverlay recipient fallback: " + error.Message);
            }

            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] DockOverlay mode=" + mode + " suppressed=" + hide + " dock=" + gameObject.GetInstanceID());
        }

        internal bool TryHydraulicContact(string preset, out bool contact)
        {
            contact = false;
            return hydraulicArm != null && hydraulicArm.TryContact(preset, out contact);
        }

        private float Target(Electrobank bank)
        {
            if (bank == null || !bank.rechargeable) return 0f;
            float capacity = RdsBatteryCapacity.Get(bank);
            return capacity > 0f && !float.IsInfinity(capacity) ? capacity * (dock.ChargeLimitPercent / 100f) : 0f;
        }

        private bool CanService(GameObject robot, RobotElectroBankMonitor.Instance monitor)
        {
            // State machine instances are managed objects: their Unity owner can
            // already be destroyed even when the instance itself is non-null.
            return robot != null && monitor != null && monitor.electroBankStorage != null &&
                Parking.IsEcoParkedAt(robot, dock) &&
                robot.GetSMI<RobotElectroBankMonitor.Instance>() == monitor;
        }

        private bool CanChargeBank(RobotElectroBankMonitor.Instance monitor, Electrobank bank)
        {
            if (bank == null || !bank.rechargeable || bank.Charge <= 0f ||
                bank.Charge >= Target(bank)) return false;
            var pickup = bank.GetComponent<Pickupable>();
            return pickup != null && pickup.storage == monitor.electroBankStorage;
        }

        private bool CanCharge(GameObject robot, RobotElectroBankMonitor.Instance monitor)
        {
            if (!CanService(robot, monitor)) return false;
            foreach (var item in monitor.electroBankStorage.items)
                if (item != null && CanChargeBank(monitor, item.GetComponent<Electrobank>())) return true;
            return false;
        }

        // In normal ECO charge at most one bank per tick, active first.
        // Never touch loose banks or the dock's separate reserve storage.
        private float ChargeBank(RobotElectroBankMonitor.Instance monitor, Electrobank bank, float budget)
        {
            if (budget <= 0f || !CanChargeBank(monitor, bank)) return budget;
            float added = bank.AddPower(Mathf.Min(budget, Target(bank) - bank.Charge));
            if (added > 0f)
            {
                deliveredThisTick = true;
                if (bank == monitor.electrobank) monitor.bankAmount.value = bank.Charge;
            }
            return Mathf.Max(0f, budget - added);
        }

        private void ChargeInternalBanks(GameObject robot, RobotElectroBankMonitor.Instance monitor, float budget)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EcoChargePass);
            if (!CanService(robot, monitor) || budget <= 0f) return;
            var active = monitor.electrobank;
            if (CanChargeBank(monitor, active))
            {
                budget = ChargeBank(monitor, active, budget);
                if (!float.IsPositiveInfinity(budget)) return;
            }
            foreach (var item in monitor.electroBankStorage.items)
            {
                if (budget <= 0f) break;
                if (item == null) continue;
                var bank = item.GetComponent<Electrobank>();
                if (bank != active && CanChargeBank(monitor, bank))
                {
                    budget = ChargeBank(monitor, bank, budget);
                    if (!float.IsPositiveInfinity(budget)) return;
                }
            }
        }

        // Rendering only: start the indicator after an actual successful battery
        // transfer. The maintenance worker exclusively owns the shared KAnim
        // controller while working, including the native post animation.
        private void UpdateChargeVisual()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EcoVisualTick);
            using var visibilityScope = PerformanceProbe.BeginVisual(dockAnim, PerfMetric.EcoVisualVisible, PerfMetric.EcoVisualNotVisible);
            EnsureOverlayBinding();
            Parking.RefreshVisuals(dock);
            maintenanceVisual?.Verify();
            // Separate visual channel; never claims the shared maintenance controller.
            if (ecoPilot != null)
            {
                try
                {
                    bool powered = consumer.IsConnected && consumer.HasWire && consumer.IsPowered && operational.IsOperational;
                    bool parked = false;
                    if (powered)
                    {
                        foreach (var idle in dock.Reservations)
                        {
                            if (idle == null || idle.kpid == null) continue;
                            var robot = idle.kpid.gameObject;
                            if (robot != null && Parking.IsEcoParkedAt(robot, dock))
                            {
                                parked = true;
                                break;
                            }
                        }
                    }
                    ecoPilot.Refresh(powered, parked, deliveredThisTick);
                }
                catch (System.Exception ex)
                {
                    // Any visual-only failure must not interrupt the charging tick.
                    ecoPilot.Dispose();
                    ecoPilot = null;
                    Debug.LogWarning("[RobotDockingStation] R4Eco observation fallback: " + ex.Message);
                }
            }
            // Separate visual channels: the accepted ECO layer and maintenance
            // animation keep their controllers and ownership.
            UpdatePipeVisuals();
            if (visualFailed || dockAnim == null) return;
            try
            {
                if (!dockAnim.HasAnimation("charging_loop") || !dockAnim.HasAnimation("off")) return;
                if (ecoTint != deliveredThisTick)
                {
                    dockAnim.SetSymbolTint(new KAnimHashedString("rds_robot_dock_eco"), deliveredThisTick ? Color.white : new Color(0.35f, 0.45f, 0.35f, 0.8f));
                    ecoTint = deliveredThisTick;
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] DockVisual ECO " + (deliveredThisTick ? "active" : "inactive") + " dock=" + gameObject.GetInstanceID());
                }
                // ECO indicator is independent of the maintenance animation.
                if (dock.GetComponent<Building>()?.Def.WidthInCells == 6)
                {
                    if (GlobalOptions.Current.VerboseDiagnostics)
                    {
                        var clip = dockAnim.GetCurrentAnim();
                        string clipName = clip == null ? "" : clip.name;
                        if (lastDockVisualClip != clipName)
                        {
                            lastDockVisualClip = clipName;
                            Debug.Log("[RobotDockingStation] DockVisual clip=" + clipName + " dock=" + gameObject.GetInstanceID());
                        }
                    }
                    return;
                }
                if (dockWorkable != null && dockWorkable.GetWorker() != null)
                {
                    chargingVisual = false;
                    return;
                }
                var current = dockAnim.GetCurrentAnim();
                string name = current == null ? "" : current.name;
                if (name == "working_pre" || name == "working_loop" || name == "working_pst") return;
                if (deliveredThisTick && (name == "off" || name == "idle" || name == "on" || name == "charging_loop"))
                {
                    if (name != "charging_loop")
                        dockAnim.Play("charging_loop", KAnim.PlayMode.Loop);
                    if (!chargingVisual && GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] DockVisual ECO active dock=" + gameObject.GetInstanceID());
                    chargingVisual = true;
                }
                else if (!deliveredThisTick && name == "charging_loop")
                {
                    dockAnim.Play("off", KAnim.PlayMode.Loop);
                    chargingVisual = false;
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] DockVisual ECO inactive dock=" + gameObject.GetInstanceID());
                }
            }
            catch (System.Exception ex)
            {
                visualFailed = true;
                Debug.LogWarning("[RobotDockingStation] DockVisual ECO failed: " + ex.Message);
            }
        }

        private void UpdatePipeVisuals()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.PipeVisualRefresh);
            if (leftPipe == null && rightPipe == null && workLight == null && maintenanceHalo == null && consoleVisual == null && hydraulicArm == null) return;
            try
            {
                bool powered = consumer.IsConnected && consumer.HasWire && consumer.IsPowered && operational.IsOperational;
                // AddPower > 0 on this tick, never demand/request alone.
                leftPipe?.Refresh(powered && deliveredThisTick);
                // The authorized worker/chore must already own service, and
                // the real recipient must still be parked in the technical bay.
                // This remains independent of visual proxy availability.
                var recipient = powered && service != null ? service.ActiveVisualRecipient : null;
                var worker = dockWorkable != null ? dockWorkable.GetWorker() : null;
                bool working = powered && recipient != null && worker != null &&
                    !worker.IsFetchDrone() && Parking.IsParkedAtService(recipient, dock);
                rightPipe?.Refresh(working);
                workLight?.Refresh(working);
                maintenanceHalo?.Refresh(working);
                consoleVisual?.Refresh(powered, working, worker, dockWorkable);
                hydraulicArm?.Refresh(working, service == null ? "" : service.VisualServiceKind);
            }
            catch (System.Exception ex)
            {
                leftPipe?.Dispose();
                rightPipe?.Dispose();
                leftPipe = null;
                rightPipe = null;
                workLight?.Dispose();
                workLight = null;
                maintenanceHalo?.Dispose();
                maintenanceHalo = null;
                consoleVisual?.Dispose();
                consoleVisual = null;
                hydraulicArm?.Refresh(false, "");
                Debug.LogWarning("[RobotDockingStation] R4 visual observation fallback: " + ex.Message);
            }
        }

        public void Sim200ms(float dt)
        {
            LifecycleProbe.Observe();
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EcoTick);
            if (dock == null || consumer == null || operational == null) return;
            using var populationScope = PerformanceProbe.Begin(dock.Reservations.Count == 0 ? PerfMetric.EcoEmptyTick : PerfMetric.EcoReservedTick);
            deliveredThisTick = false;
            service?.ReconcileService(dt);
            float serviceWatts = service == null ? 0f : service.ServiceDemand;
            if (DebugCharge.Active)
            {
                requested.Clear();
                consumer.BaseWattageRating = serviceWatts;
                operational.SetActive(serviceWatts > 0f && consumer.IsConnected && consumer.HasWire && consumer.IsPowered && operational.IsOperational);
                foreach (var idle in dock.Reservations)
                {
                    if (!Parking.IsParked(idle)) continue;
                    var robot = idle.kpid.gameObject;
                    if (robot == null) continue;
                    var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
                    if (!CanCharge(robot, monitor)) continue;
                    ChargeInternalBanks(robot, monitor, float.PositiveInfinity);
                }
                lastCount = -1;
                UpdateChargeVisual();
                return;
            }
            // Charge only against demand already submitted on the preceding tick.
            if (consumer.IsConnected && consumer.HasWire && consumer.IsPowered && operational.IsOperational &&
                operational.IsActive && consumer.BaseWattageRating >= requested.Count * InputWatts && dt > 0f)
            {
                foreach (var request in requested)
                {
                    if (!CanCharge(request.Key, request.Value)) continue;
                    ChargeInternalBanks(request.Key, request.Value, ChargeWatts * dt);
                }
            }
            requested.Clear();
            using (PerformanceProbe.Begin(PerfMetric.EcoDemandScan))
            {
                foreach (var idle in dock.Reservations)
                {
                    if (!Parking.IsParked(idle)) continue;
                    var robot = idle.kpid.gameObject;
                    if (robot == null) continue;
                    var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
                    if (CanCharge(robot, monitor)) requested[robot] = monitor;
                }
            }
            consumer.BaseWattageRating = requested.Count * InputWatts + serviceWatts;
            operational.SetActive(consumer.BaseWattageRating > 0f && consumer.IsConnected && consumer.HasWire && consumer.IsPowered && operational.IsOperational);
            UpdateChargeVisual();
            if (lastCount != requested.Count)
            {
                lastCount = requested.Count;
                if (GlobalOptions.Current.VerboseDiagnostics) Debug.Log("[RobotDockingStation] ECO demand robots=" + lastCount + " watts=" + consumer.BaseWattageRating);
            }
        }

        protected override void OnCleanUp()
        {
            if (!ReferenceEquals(overlayScreen, null)) overlayScreen.OnOverlayChanged -= OnOverlayChanged;
            overlayScreen = null;
            if (hydraulicArm != null) hydraulicArm.Dispose();
            hydraulicArm = null;
            consoleVisual?.Dispose();
            consoleVisual = null;
            workLight?.Dispose();
            workLight = null;
            maintenanceHalo?.Dispose();
            maintenanceHalo = null;
            leftPipe?.Dispose();
            rightPipe?.Dispose();
            leftPipe = null;
            rightPipe = null;
            ecoPilot?.Dispose();
            ecoPilot = null;
            maintenanceVisual?.End("ECO cleanup");
            requested.Clear();
            if (consumer != null) consumer.BaseWattageRating = 0f;
            if (operational != null) operational.SetActive(false);
            base.OnCleanUp();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace RobotDockingStation
{
    // Visual-only maintenance representation. Never instantiate the FetchDrone prefab,
    // mutate the actual robot's animation/energy/chore state, or persist the proxy.
    public sealed class MaintenanceVisual : KMonoBehaviour
    {
        private GameObject recipient;
        private GameObject proxy;
        private KBatchedAnimController source;
        private KBatchedAnimController display;
        private SymbolOverrideController originalSymbols;
        private SymbolOverrideController displaySymbols;
        private KAnimFile native;
        private int symbolVersion;
        // Only symbols visible before our lease are restored. The native
        // hidden-symbol list also suppresses selection/highlight rendering;
        // transparent tint alone did not do so on the tested game build.
        private readonly HashSet<KAnimHashedString> maskedSymbols = new HashSet<KAnimHashedString>();
        private byte originalAlpha;
        private bool ownsHidden;
        internal bool HasRuntimeProxy => proxy != null;
        internal bool OwnsHiddenSource => ownsHidden;
        private bool failed;

        private static bool IsNativeIdle(KBatchedAnimController controller)
        {
            if (controller == null || controller.GetCurrentAnim()?.name != "idle_loop") return false;
            var mode = controller.GetMode();
            return mode == KAnim.PlayMode.Loop || mode == KAnim.PlayMode.Paused;
        }

        private void CopySymbols()
        {
            var build = native.GetData().build;
            var overrides = originalSymbols.GetSymbolOverrides;
            foreach (var item in overrides)
                if (item.sourceSymbol == null || item.sourceSymbol.build != build)
                    throw new InvalidOperationException("External visual override; keeping real Flydo");
            displaySymbols.RemoveAllSymbolOverrides(int.MinValue);
            foreach (var item in overrides)
                displaySymbols.AddSymbolOverride(item.targetSymbol, item.sourceSymbol, item.priority);
            foreach (var symbol in build.symbols)
                display.SetSymbolVisiblity(symbol.hash, maskedSymbols.Contains(symbol.hash) || source.GetSymbolVisiblity(symbol.hash));
            symbolVersion = originalSymbols.version;
        }

        internal void Begin(WorkerBase worker)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.MaintenanceVisualBegin);
            if (failed || ownsHidden || worker == null || worker.IsFetchDrone()) return;
            try
            {
                var service = GetComponent<DockBoosterStorage>();
                var dock = GetComponent<DockingStation>();
                if (service == null || dock == null || GetComponent<Building>()?.Def.WidthInCells != 6) return;
                var robot = service.ActiveVisualRecipient;
                if (robot == null || !Parking.IsParkedAtService(robot, dock)) return;
                var real = robot.GetComponent<KBatchedAnimController>();
                var symbols = robot.GetComponent<SymbolOverrideController>();
                var asset = Assets.GetAnim("swoopy_bot_kanim");
                // Only the native, powered and parked idle pose is supported in this proof.
                if (real == null || symbols == null || asset == null || !real.HasBatchInstanceData ||
                    real.AnimFiles == null || real.AnimFiles.Length != 1 || real.AnimFiles[0] != asset ||
                    !IsNativeIdle(real) ||
                    real.TintColour.a != 255 || EntityPrefabs.Instance == null ||
                    EntityPrefabs.Instance.ForegroundLayer == null)
                {
                    Debug.Log("[RobotDockingStation] MaintenanceVisual skipped: native parked pose unavailable dock=" + gameObject.GetInstanceID() +
                        " mode=" + (real == null ? "none" : real.GetMode().ToString()) +
                        " clip=" + (real?.GetCurrentAnim()?.name ?? "none"));
                    return;
                }
                recipient = robot;
                source = real;
                originalSymbols = symbols;
                native = asset;
                // Copy native graphics only. The game's foreground prefab is not a Flydo.
                proxy = Util.KInstantiate(EntityPrefabs.Instance.ForegroundLayer, gameObject);
                proxy.name = "RDS_MaintenanceVisual";
                if (proxy.GetComponent<SaveLoadRoot>() != null || proxy.GetComponent<FetchDrone>() != null ||
                    proxy.GetComponent<Storage>() != null || proxy.GetComponent<Pickupable>() != null)
                    throw new InvalidOperationException("Foreground prefab is not graphics-only");
                display = proxy.GetComponent<KBatchedAnimController>();
                if (display == null) throw new InvalidOperationException("No proxy animation controller");
                display.AnimFiles = new[] { native };
                display.initialAnim = "idle_loop";
                display.defaultAnim = "idle_loop";
                display.initialMode = KAnim.PlayMode.Paused;
                display.fgLayer = Grid.SceneLayer.NoLayer;
                display.sceneLayer = Grid.SceneLayer.BuildingFront;
                display.animScale = source.animScale;
                display.animWidth = source.animWidth;
                display.animHeight = source.animHeight;
                display.navMatrix = source.navMatrix;
                display.materialType = source.materialType;
                display.isMovable = true;
                proxy.transform.position = source.PositionIncludingOffset;
                proxy.transform.rotation = source.transform.rotation;
                proxy.transform.localScale = source.transform.localScale;
                displaySymbols = SymbolOverrideControllerUtil.AddToPrefab(proxy);
                proxy.SetActive(true);
                if (!display.HasAnimation("idle_loop") || !display.HasBatchInstanceData || displaySymbols == null)
                    throw new InvalidOperationException("Proxy animation not initialized");
                display.SetSceneLayer(Grid.SceneLayer.BuildingFront);
                display.Offset = Vector3.zero;
                display.Pivot = source.Pivot;
                display.Rotation = source.Rotation;
                display.FlipX = source.FlipX;
                display.FlipY = source.FlipY;
                // Same initial tint as the validated standalone viewer. Do not
                // inherit transient selection/overlay colours from the real robot.
                display.TintColour = Color.white;
                display.Play("idle_loop", KAnim.PlayMode.Paused);
                CopySymbols();
                DockOverlayColour.Attach(source, display);
                var motion = proxy.AddComponent<MaintenancePoseDriver>();
                motion.Initialize(this, display, GetComponent<KBatchedAnimController>(),
                    GetComponent<BoosterServiceWorkable>(), source.Rotation, native,
                    service.VisualServiceKind);

                // Native tint changes also reach linked visual layers. Do not use
                // SetVisiblity (the camera updater owns it) or disable the real entity.
                var tint = source.TintColour;
                originalAlpha = tint.a;
                ownsHidden = true;
                foreach (var symbol in native.GetData().build.symbols)
                    if (source.GetSymbolVisiblity(symbol.hash)) maskedSymbols.Add(symbol.hash);
                // Mask every previously visible native build symbol in one batch.
                // Do not disable the actor/controller or touch the camera visibility.
                source.BatchSetSymbolsVisiblity(maskedSymbols, false);
                tint.a = 0;
                source.TintColour = tint;
                if (source.TintColour.a != 0 || maskedSymbols.Count == 0)
                    throw new InvalidOperationException("Real Flydo visibility could not be masked");
                foreach (var symbol in maskedSymbols)
                    if (source.GetSymbolVisiblity(symbol))
                        throw new InvalidOperationException("Real Flydo symbol mask did not apply");
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] MaintenanceVisual proxy created dock=" + gameObject.GetInstanceID() +
                    " robot=" + robot.GetInstanceID() + " kind=" + service.VisualServiceKind +
                    " native=power_down_pre/power_down_pst/battery_change_dead_optional/power_up motion=RDS_service_pose layer=BuildingFront hiddenAlpha=" + source.TintColour.a +
                    " hiddenSymbols=" + maskedSymbols.Count +
                    " proxyZ=" + display.transform.position.z + " realZ=" + source.transform.position.z);
            }
            catch (Exception ex)
            {
                failed = true;
                End("initialization fallback");
                Debug.LogWarning("[RobotDockingStation] MaintenanceVisual fallback: " + ex);
            }
        }

        // Existing ECO 200ms tick, only while a proxy is active. No new scheduler.
        internal void Verify()
        {
            if (!ownsHidden) return;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.MaintenanceVisualVerify);
            try
            {
                var dock = GetComponent<DockingStation>();
                var service = GetComponent<DockBoosterStorage>();
                var workable = GetComponent<BoosterServiceWorkable>();
                if (recipient == null || proxy == null || display == null || source == null ||
                    dock == null || service == null || service.ActiveVisualRecipient != recipient ||
                    workable == null || workable.GetWorker() == null || !Parking.IsParkedAtService(recipient, dock) ||
                    !source.HasBatchInstanceData || source.TintColour.a != 0)
                {
                    End("invalidated or externally visible");
                    return;
                }
                if (originalSymbols == null) { End("symbol controller lost"); return; }
                // The real controller remains owned by the game. If its pose
                // or symbol visibility changes externally, discard our proxy.
                if (!IsNativeIdle(source))
                { End("real pose changed"); return; }
                foreach (var symbol in native.GetData().build.symbols)
                    if (source.GetSymbolVisiblity(symbol.hash))
                    { End("real symbol visible"); return; }
                if (symbolVersion != originalSymbols.version) CopySymbols();
            }
            catch (Exception ex)
            {
                failed = true;
                End("verification fallback");
                Debug.LogWarning("[RobotDockingStation] MaintenanceVisual verification: " + ex.Message);
            }
        }

        internal void MotionFailed(Exception ex)
        {
            failed = true;
            End("motion fallback");
            Debug.LogWarning("[RobotDockingStation] MaintenanceVisual motion fallback: " + ex.Message);
        }

        internal void EndFor(GameObject robot)
        {
            if (recipient != null && recipient == robot) End("parking released");
        }

        internal void End(string reason)
        {
            if (!ownsHidden && proxy == null && recipient == null) return;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.MaintenanceVisualEnd);
            var real = source;
            var child = proxy;
            var robot = recipient;
            bool restore = ownsHidden;
            ownsHidden = false;
            source = null; recipient = null; proxy = null; display = null;
            native = null; originalSymbols = null; displaySymbols = null;
            try
            {
                if (real != null && real.HasBatchInstanceData && maskedSymbols.Count > 0)
                    real.BatchSetSymbolsVisiblity(maskedSymbols, true);
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] MaintenanceVisual symbol restore failed: " + ex.Message); }
            finally { maskedSymbols.Clear(); }
            try
            {
                if (restore && real != null && real.HasBatchInstanceData)
                {
                    var tint = real.TintColour;
                    // Do not overwrite a new tint owned by another system.
                    if (tint.a == 0) { tint.a = originalAlpha; real.TintColour = tint; }
                }
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] MaintenanceVisual restore failed: " + ex.Message); }
            finally
            {
                if (child != null)
                {
                    try { child.SetActive(false); UnityEngine.Object.Destroy(child); }
                    catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] MaintenanceVisual proxy cleanup failed: " + ex.Message); }
                }
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] MaintenanceVisual proxy released dock=" + gameObject.GetInstanceID() +
                " robot=" + (robot == null ? 0 : robot.GetInstanceID()) + " reason=" + reason);
        }

        protected override void OnCleanUp()
        {
            End("dock cleanup");
            base.OnCleanUp();
        }
    }
}

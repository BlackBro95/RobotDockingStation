using System;
using UnityEngine;

namespace RobotDockingStation
{
    // A graphics-only foreground. It samples the native dock clock but never
    // writes to it; baked hydraulic curves have their own duration in seconds.
    public sealed class HydraulicArmVisual : MonoBehaviour
    {
        private const string AssetName = "rds_r4_hydraulic_arm_kanim";
        private const string CompositeAsset = "rds_r4_arm_composite_kanim";
        private bool composite;
        private string serviceKind, renderedClip;
        private KBatchedAnimController dock, display;
        private global::System.Action fallback;
        private string wanted = "standby_power_cycle", clip;
        private int frame = -1;
        private float elapsed, previousNative = -1f;
        private bool failed, reported;
        private bool diagnosticOverlay;
        internal static HydraulicArmVisual Create(GameObject owner, KBatchedAnimController template, global::System.Action onFailure)
        {
            try
            {
                return CreateBank(owner, template, onFailure, CompositeAsset, true);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RobotDockingStation] R4ToolFX composite fallback to approved hydraulic arm: " + e.Message);
                return CreateBank(owner, template, onFailure, AssetName, false);
            }
        }

        private static HydraulicArmVisual CreateBank(GameObject owner, KBatchedAnimController template,
            global::System.Action onFailure, string assetName, bool useComposite)
        {
            GameObject child = null;
            try
            {
                var asset = Assets.GetAnim(assetName);
                if (asset == null || EntityPrefabs.Instance == null || EntityPrefabs.Instance.ForegroundLayer == null)
                    throw new InvalidOperationException("Hydraulic asset or native graphics prefab unavailable");
                child = Util.KInstantiate(EntityPrefabs.Instance.ForegroundLayer, owner);
                child.name = "RDS_R4_HydraulicArm";
                if (child.GetComponent<SaveLoadRoot>() != null || child.GetComponent<FetchDrone>() != null ||
                    child.GetComponent<Storage>() != null || child.GetComponent<Pickupable>() != null)
                    throw new InvalidOperationException("Foreground prefab is not graphics-only");
                var d = child.GetComponent<KBatchedAnimController>();
                if (d == null) throw new InvalidOperationException("No arm controller");
                d.AnimFiles = new[] { asset };
                d.initialAnim = d.defaultAnim = "rest";
                d.initialMode = KAnim.PlayMode.Paused;
                d.randomiseLoopedOffset = false;
                d.fgLayer = Grid.SceneLayer.NoLayer;
                d.sceneLayer = Grid.SceneLayer.TransferArm;
                d.animScale = template.animScale;
                d.animWidth = template.animWidth;
                d.animHeight = template.animHeight;
                d.navMatrix = template.navMatrix;
                d.materialType = template.materialType;
                d.isMovable = true;
                child.transform.position = template.PositionIncludingOffset;
                child.transform.rotation = template.transform.rotation;
                child.transform.localScale = template.transform.localScale;
                child.SetActive(true);
                if (!d.HasBatchInstanceData) throw new InvalidOperationException("Arm batch initialization failed");
                foreach (string n in new[] { "rest", "battery_cartridge", "recovery_disassembly", "standby_power_cycle" })
                    if (!d.HasAnimation(n)) throw new InvalidOperationException("Missing arm clip " + n);
                if (useComposite)
                    foreach (string n in new[] { "cartridge_fx", "repair_fx", "dismantle_fx", "reset_fx" })
                        if (!d.HasAnimation(n)) throw new InvalidOperationException("Missing composite clip " + n);
                d.SetSceneLayer(Grid.SceneLayer.TransferArm);
                d.Offset = Vector3.zero;
                d.Pivot = template.Pivot;
                d.Rotation = template.Rotation;
                d.FlipX = template.FlipX;
                d.FlipY = template.FlipY;
                d.TintColour = Color.white;
                var driver = child.AddComponent<HydraulicArmVisual>();
                driver.dock = template; driver.display = d; driver.fallback = onFailure;
                driver.composite = useComposite;
                driver.diagnosticOverlay = DockOverlayMask.IsDiagnostic;
                driver.Rest();
                DockOverlayColour.Attach(template, d);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] R4HydraulicArm initialized dock=" + owner.GetInstanceID() + " layer=TransferArm");
                if (useComposite && GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] R4ToolFX composite initialized dock=" + owner.GetInstanceID() + " asset=" + assetName);
                return driver;
            }
            catch (Exception)
            {
                if (child != null) { child.SetActive(false); UnityEngine.Object.Destroy(child); }
                throw;
            }
        }

        private string RenderClip(string name)
        {
            if (!composite || diagnosticOverlay) return name;
            if (name == "battery_cartridge" &&
                (serviceKind == "installation" || serviceKind == "removal" || serviceKind == "replacement"))
                return "cartridge_fx";
            if (name == "recovery_disassembly" && serviceKind == "repair") return "repair_fx";
            if (name == "recovery_disassembly" && serviceKind == "dismantle") return "dismantle_fx";
            if (name == "standby_power_cycle" && serviceKind == "reset") return "reset_fx";
            return name;
        }

        private void Pose(string name, int index)
        {
            string render = RenderClip(name);
            var data = display.AnimFiles[0].GetData().GetAnim(name);
            if (data == null || data.numFrames <= 0 || data.frameRate <= 0)
                throw new InvalidOperationException("Invalid arm clip: " + name);
            if (render != name)
            {
                var fx = display.AnimFiles[0].GetData().GetAnim(render);
                if (fx == null || fx.numFrames != data.numFrames || fx.frameRate != data.frameRate)
                {
                    composite = false;
                    Debug.LogWarning("[RobotDockingStation] R4ToolFX composite clip mismatch; using canonical hydraulic clips");
                    render = name;
                }
            }
            index = Mathf.Clamp(index, 0, data.numFrames - 1);
            if (renderedClip != render)
            {
                display.Play(render, KAnim.PlayMode.Paused, 1f, (index + .5f) / data.frameRate);
                renderedClip = render;
                frame = -1;
                if (GlobalOptions.Current.VerboseDiagnostics)
                {
                    Debug.Log("[RobotDockingStation] R4HydraulicArm clip=" + name + " dock=" + dock.gameObject.GetInstanceID());
                    if (render != name)
                        Debug.Log("[RobotDockingStation] R4ToolFX composite clip=" + render + " dock=" + dock.gameObject.GetInstanceID());
                }
            }
            clip = name;
            if (frame != index)
            {
                display.SetPositionPercent((index + .5f) / data.numFrames);
                frame = index;
            }
        }
        private void Rest()
        {
            elapsed = 0f; previousNative = -1f; reported = false;
            Pose("rest", 0);
            enabled = false;
        }
        internal void Refresh(bool working, string kind)
        {
            if (failed) return;
            try
            {
                if (!working) { if (enabled || clip != "rest") Rest(); return; }
                serviceKind = kind;
                string next = kind == "installation" || kind == "removal" || kind == "replacement"
                    ? "battery_cartridge" : kind == "repair" || kind == "dismantle"
                    ? "recovery_disassembly" : "standby_power_cycle";
                if (!enabled || wanted != next)
                {
                    elapsed = 0f; previousNative = -1f; reported = false;
                    wanted = next; enabled = true;
                }
            }
            catch (Exception e) { Failed(e); }
        }
        // Swap composite FX to the canonical arm clip at the same frame.
        // Keep the current mechanical silhouette and do not reset elapsed time.
        internal void SetDiagnosticOverlay(bool active)
        {
            if (failed || diagnosticOverlay == active) return;
            diagnosticOverlay = active;
            try
            {
                if (clip != null && frame >= 0) Pose(clip, frame);
            }
            catch (Exception error) { Failed(error); }
        }
        internal bool TryContact(string preset, out bool contact)
        {
            contact = false;
            if (failed || !enabled || dock == null || wanted != preset) return false;
            var native = dock.GetCurrentAnim();
            if (native != null && native.name == "working_loop" && clip == preset)
                contact = HydraulicArmMap.Contact(clip, frame);
            return true;
        }
        private void LateUpdate()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ArmVisual);
            using var visibilityScope = PerformanceProbe.BeginVisual(display, PerfMetric.ArmVisible, PerfMetric.ArmNotVisible);
            try
            {
                var native = dock.GetCurrentAnim();
                if (native == null || native.name != "working_loop" || native.frameRate <= 0 || native.numFrames <= 0)
                {
                    elapsed = 0f; previousNative = -1f;
                    Pose("rest", 0);
                    return;
                }
                float duration = native.numFrames / native.frameRate;
                float now = Mathf.Max(0f, dock.GetElapsedTime());
                if (previousNative >= 0f)
                {
                    float delta = now - previousNative;
                    if (delta < 0f) delta = Mathf.Repeat(delta, duration);
                    elapsed += delta;
                }
                previousNative = now;
                var anim = display.AnimFiles[0].GetData().GetAnim(wanted);
                if (anim == null || anim.numFrames <= 0 || anim.frameRate <= 0)
                    throw new InvalidOperationException("Preset unavailable");
                int sample = Mathf.FloorToInt(Mathf.Repeat(elapsed, anim.numFrames / anim.frameRate) * anim.frameRate);
                Pose(wanted, sample);
                if (!reported && HydraulicArmMap.Contact(clip, frame) && GlobalOptions.Current.VerboseDiagnostics)
                {
                    reported = true;
                    Debug.Log("[RobotDockingStation] R4HydraulicArm contact clip=" + clip + " frame=" + frame + " dock=" + dock.gameObject.GetInstanceID());
                    if (renderedClip != clip)
                        Debug.Log("[RobotDockingStation] R4ToolFX composite contact clip=" + renderedClip + " sampledFrame=" + frame + " dock=" + dock.gameObject.GetInstanceID());
                }
            }
            catch (Exception e) { Failed(e); }
        }
        private void Failed(Exception e)
        {
            failed = true; enabled = false;
            gameObject.SetActive(false);
            try { fallback?.Invoke(); }
            catch (Exception restore) { Debug.LogWarning("[RobotDockingStation] R4HydraulicArm restore failed: " + restore.Message); }
            Debug.LogWarning("[RobotDockingStation] R4HydraulicArm fallback: " + e.Message);
        }
        internal void Dispose()
        {
            failed = true; enabled = false; fallback = null;
            gameObject.SetActive(false);
            UnityEngine.Object.Destroy(gameObject);
        }
    }
}

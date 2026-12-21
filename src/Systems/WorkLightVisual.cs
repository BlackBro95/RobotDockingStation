using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Visual-only layer. Owned by EcoCharging on the existing 200ms tick.
    // No new simulator, save fields, energy demands, or changes to robot pose.
    internal sealed class WorkLightVisual
    {
        private const string AssetName = "rds_r4_worklight_kanim";
        private const string StartClip = "work_start";
        private const string LoopClip = "work_loop";
        private readonly GameObject owner;
        private readonly KBatchedAnimController template;
        private GameObject child;
        private KBatchedAnimController display;
        private bool failed;
        private bool reported;
        private string lastObservedClip;

        internal WorkLightVisual(GameObject owner, KBatchedAnimController template)
        {
            this.owner = owner;
            this.template = template;
        }

        internal void Refresh(bool active)
        {
            if (failed) return;
            string wanted = active ? StartClip : null;
            try
            {
                if (wanted == null)
                {
                    if (child != null)
                    {
                        Dispose();
                        Log("off");
                    }
                    return;
                }
                if (child == null || display == null)
                {
                    Dispose();
                    Create(wanted);
                    return;
                }
                // Observe the native transition for diagnostics; never replay on ticks.
                if (GlobalOptions.Current.VerboseDiagnostics)
                {
                    string current = display.GetCurrentAnim()?.name;
                    if (current != null && current != lastObservedClip)
                    {
                        lastObservedClip = current;
                        Log(current);
                    }
                }
            }
            catch (Exception e)
            {
                failed = true;
                Dispose();
                Debug.LogWarning("[RobotDockingStation] R4WorkLight fallback dock=" + owner.GetInstanceID() + ": " + e);
            }
        }

        private void Create(string wanted)
        {
            if (owner == null || template == null || EntityPrefabs.Instance == null ||
                EntityPrefabs.Instance.ForegroundLayer == null)
                throw new InvalidOperationException("Native foreground layer unavailable");
            var asset = Assets.GetAnim(AssetName);
            if (asset == null)
                throw new InvalidOperationException("Missing " + AssetName);

            // Same graphics-only prefab and initialization path as MaintenanceVisual.
            child = Util.KInstantiate(EntityPrefabs.Instance.ForegroundLayer, owner);
            child.name = "RDS_R4_WorkLight";
            if (child.GetComponent<SaveLoadRoot>() != null || child.GetComponent<FetchDrone>() != null ||
                child.GetComponent<Storage>() != null || child.GetComponent<Pickupable>() != null)
                throw new InvalidOperationException("Foreground prefab is not graphics-only");
            display = child.GetComponent<KBatchedAnimController>();
            if (display == null)
                throw new InvalidOperationException("Missing foreground animation controller");

            display.AnimFiles = new[] { asset };
            display.initialAnim = StartClip;
            display.defaultAnim = LoopClip;
            display.initialMode = KAnim.PlayMode.Once;
            display.randomiseLoopedOffset = false;
            display.fgLayer = Grid.SceneLayer.NoLayer;
            display.sceneLayer = Grid.SceneLayer.BuildingUse;
            // The worklight ANIM uses exactly the dock's 1200x800 local canvas.
            display.animScale = template.animScale;
            display.animWidth = template.animWidth;
            display.animHeight = template.animHeight;
            display.navMatrix = template.navMatrix;
            // Normal alpha matches the accepted ECO pilot; lighter blend is not encoded in ANIM.
            display.materialType = template.materialType;
            display.isMovable = true;
            child.transform.position = template.PositionIncludingOffset;
            child.transform.rotation = template.transform.rotation;
            child.transform.localScale = template.transform.localScale;
            child.SetActive(true);
            if (!display.HasBatchInstanceData || !display.HasAnimation(StartClip) || !display.HasAnimation(LoopClip))
                throw new InvalidOperationException("R4 worklight clips failed to initialize");
            display.SetSceneLayer(Grid.SceneLayer.BuildingUse);
            display.Offset = Vector3.zero;
            display.Pivot = template.Pivot;
            display.Rotation = template.Rotation;
            display.FlipX = template.FlipX;
            display.FlipY = template.FlipY;
            display.TintColour = Color.white;
            display.Play(StartClip, KAnim.PlayMode.Once);
            DockOverlayMask.Attach(display);
            display.Queue(LoopClip, KAnim.PlayMode.Loop);
            if (!reported)
            {
                reported = true;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] R4WorkLight initialized dock=" + owner.GetInstanceID() +
                    " asset=" + AssetName + " clip=" + wanted + " layer=BuildingUse scale=" + display.animScale);
            }
            lastObservedClip = wanted;
            Log(wanted);
        }

        private void Log(string state)
        {
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] R4WorkLight state=" + state + " dock=" + owner.GetInstanceID());
        }

        internal void Dispose()
        {
            // Clear ownership before destruction, including failure/cleanup paths.
            var old = child;
            child = null;
            display = null;
            lastObservedClip = null;
            if (old != null)
            {
                try { old.SetActive(false); UnityEngine.Object.Destroy(old); }
                catch (Exception e) { Debug.LogWarning("[RobotDockingStation] R4WorkLight cleanup: " + e.Message); }
            }
        }
    }
}

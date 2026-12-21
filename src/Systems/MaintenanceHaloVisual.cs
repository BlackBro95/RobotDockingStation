using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Visual-only layer. Owned by EcoCharging on the existing 200ms tick.
    // No new simulator, save fields, energy demands, or changes to robot pose.
    internal sealed class MaintenanceHaloVisual
    {
        private const string AssetName = "rds_r5_maintenance_halo_kanim";
        private const string LoopClip = "maintenance_loop";
        private readonly GameObject owner;
        private readonly KBatchedAnimController template;
        private GameObject child;
        private KBatchedAnimController display;
        private bool failed;
        private bool reported;

        internal MaintenanceHaloVisual(GameObject owner, KBatchedAnimController template)
        {
            this.owner = owner;
            this.template = template;
        }

        internal void Refresh(bool active)
        {
            if (failed) return;
            string wanted = active ? LoopClip : null;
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
                // Independent native loop — tool contact, arm and ECO never restart it.
            }
            catch (Exception e)
            {
                failed = true;
                Dispose();
                Debug.LogWarning("[RobotDockingStation] R5MaintHalo fallback channel=" + LoopClip + " dock=" + owner.GetInstanceID() + ": " + e);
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
            child.name = "RDS_R5_" + LoopClip;
            if (child.GetComponent<SaveLoadRoot>() != null || child.GetComponent<FetchDrone>() != null ||
                child.GetComponent<Storage>() != null || child.GetComponent<Pickupable>() != null)
                throw new InvalidOperationException("Foreground prefab is not graphics-only");
            display = child.GetComponent<KBatchedAnimController>();
            if (display == null)
                throw new InvalidOperationException("Missing foreground animation controller");

            display.AnimFiles = new[] { asset };
            display.initialAnim = wanted;
            display.defaultAnim = wanted;
            display.initialMode = KAnim.PlayMode.Loop;
            display.randomiseLoopedOffset = false;
            display.fgLayer = Grid.SceneLayer.NoLayer;
            display.sceneLayer = Grid.SceneLayer.TransferArm;
            // The maintenance halo ANIM uses exactly the dock's 1200x800 local canvas.
            display.animScale = template.animScale;
            display.animWidth = template.animWidth;
            display.animHeight = template.animHeight;
            display.navMatrix = template.navMatrix;
            // Normal world alpha matches the pipe strips in the Lab.
            display.materialType = template.materialType;
            display.isMovable = true;
            child.transform.position = template.PositionIncludingOffset;
            child.transform.rotation = template.transform.rotation;
            child.transform.localScale = template.transform.localScale;
            child.SetActive(true);
            if (!display.HasBatchInstanceData || !display.HasAnimation(LoopClip))
                throw new InvalidOperationException("R5 maintenance halo clip failed to initialize");
            display.SetSceneLayer(Grid.SceneLayer.TransferArm);
            display.Offset = Vector3.zero;
            display.Pivot = template.Pivot;
            display.Rotation = template.Rotation;
            display.FlipX = template.FlipX;
            display.FlipY = template.FlipY;
            display.TintColour = Color.white;
            display.Play(wanted, KAnim.PlayMode.Loop);
            DockOverlayMask.Attach(display);
            if (!reported)
            {
                reported = true;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] R5MaintHalo initialized dock=" + owner.GetInstanceID() +
                    " asset=" + AssetName + " clip=" + wanted + " layer=TransferArm scale=" + display.animScale);
            }
            Log(wanted);
        }

        private void Log(string state)
        {
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] R5MaintHalo channel=" + LoopClip + " state=" + state + " dock=" + owner.GetInstanceID());
        }

        internal void Dispose()
        {
            // Clear ownership before destruction, including failure/cleanup paths.
            var old = child;
            child = null;
            display = null;
            if (old != null)
            {
                try { old.SetActive(false); UnityEngine.Object.Destroy(old); }
                catch (Exception e) { Debug.LogWarning("[RobotDockingStation] R5MaintHalo cleanup: " + e.Message); }
            }
        }
    }
}

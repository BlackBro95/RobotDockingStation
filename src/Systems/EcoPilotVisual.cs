using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Visual-only layer. Owned by EcoCharging on the existing 200ms tick.
    // No new simulator, save fields, energy demands, or changes to robot pose.
    internal sealed class EcoPilotVisual
    {
        private const string AssetName = "rds_r4_eco_pilot_kanim";
        private const string EnhancedAsset = "rds_r5_eco_halo_kanim";
        private bool preferEnhanced = true;
        private bool enhanced;
        private const string Parked = "parked_loop";
        private const string Charging = "charging_loop";
        private readonly GameObject owner;
        private readonly KBatchedAnimController template;
        private GameObject child;
        private KBatchedAnimController display;
        private string clip;
        private bool failed;
        private bool reported;

        internal EcoPilotVisual(GameObject owner, KBatchedAnimController template)
        {
            this.owner = owner;
            this.template = template;
        }

        internal void Refresh(bool powered, bool parked, bool transferred)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EcoPilotRefresh);
            if (failed) return;
            string wanted = !powered || !parked ? null : transferred ? Charging : Parked;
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
                // No restarts on repeated 200ms ticks; native loop advances itself.
                if (clip != wanted)
                {
                    Apply(wanted);
                }
            }
            catch (Exception e)
            {
                Dispose();
                if (preferEnhanced)
                {
                    preferEnhanced = false;
                    Debug.LogWarning("[RobotDockingStation] R5EcoHalo fallback to approved R4: " + e.Message);
                    try { if (wanted != null) Create(wanted); return; }
                    catch (Exception oldError)
                    {
                        Debug.LogWarning("[RobotDockingStation] R4Eco fallback: " + oldError.Message);
                        Dispose();
                    }
                }
                failed = true;
                Debug.LogWarning("[RobotDockingStation] R4Eco fallback dock=" + owner.GetInstanceID() + ": " + e);
            }
        }

        private void Create(string wanted)
        {
            if (owner == null || template == null || EntityPrefabs.Instance == null ||
                EntityPrefabs.Instance.ForegroundLayer == null)
                throw new InvalidOperationException("Native foreground layer unavailable");
            string assetName = preferEnhanced ? EnhancedAsset : AssetName;
            var asset = Assets.GetAnim(assetName);
            if (asset == null) throw new InvalidOperationException("Missing " + assetName);
            enhanced = preferEnhanced;

            // Same graphics-only prefab and initialization path as MaintenanceVisual.
            child = Util.KInstantiate(EntityPrefabs.Instance.ForegroundLayer, owner);
            child.name = "RDS_R4_EcoVisual";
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
            display.sceneLayer = Grid.SceneLayer.BuildingFront;
            // The pilot ANIM uses exactly the dock's 1200x800 local canvas.
            display.animScale = template.animScale;
            display.animWidth = template.animWidth;
            display.animHeight = template.animHeight;
            display.navMatrix = template.navMatrix;
            // Normal world alpha in this proof, not an unverified additive shader.
            display.materialType = template.materialType;
            display.isMovable = true;
            child.transform.position = template.PositionIncludingOffset;
            child.transform.rotation = template.transform.rotation;
            child.transform.localScale = template.transform.localScale;
            child.SetActive(true);
            if (!display.HasBatchInstanceData || !display.HasAnimation(Parked) || !display.HasAnimation(Charging))
                throw new InvalidOperationException("R4 ECO clips failed to initialize");
            if (enhanced && (!display.HasAnimation("charging_pre") || !display.HasAnimation("charging_pst")))
                throw new InvalidOperationException("R5 ECO transitions missing");
            display.SetSceneLayer(Grid.SceneLayer.BuildingFront);
            display.Offset = Vector3.zero;
            display.Pivot = template.Pivot;
            display.Rotation = template.Rotation;
            display.FlipX = template.FlipX;
            display.FlipY = template.FlipY;
            display.TintColour = Color.white;
            Apply(wanted);
            DockOverlayMask.Attach(display);
            if (!reported)
            {
                reported = true;
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] " + (enhanced ? "R5EcoHalo" : "R4Eco") +
                    " initialized dock=" + owner.GetInstanceID() + " asset=" + assetName +
                    " clip=" + wanted + " layer=BuildingFront scale=" + display.animScale);
            }
        }

        private void Apply(string wanted)
        {
            // A queue is replaced only when the observed transfer state changes.
            // On loss of power or occupancy Refresh disposes immediately.
            if (enhanced && wanted == Charging)
            {
                display.Play("charging_pre", KAnim.PlayMode.Once);
                display.Queue(Charging, KAnim.PlayMode.Loop);
                Log("charging_pre -> " + Charging);
            }
            else if (enhanced && wanted == Parked && clip == Charging)
            {
                display.Play("charging_pst", KAnim.PlayMode.Once);
                display.Queue(Parked, KAnim.PlayMode.Loop);
                Log("charging_pst -> " + Parked);
            }
            else
            {
                display.Play(wanted, KAnim.PlayMode.Loop);
                Log(wanted);
            }
            clip = wanted;
        }

        private void Log(string state)
        {
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] " + (enhanced ? "R5EcoHalo" : "R4Eco") + " state=" + state + " dock=" + owner.GetInstanceID());
        }

        internal void Dispose()
        {
            // Clear ownership before destruction, including failure/cleanup paths.
            var old = child;
            child = null;
            display = null;
            clip = null;
            if (old != null)
            {
                try { old.SetActive(false); UnityEngine.Object.Destroy(old); }
                catch (Exception e) { Debug.LogWarning("[RobotDockingStation] R4Eco cleanup: " + e.Message); }
            }
        }
    }
}

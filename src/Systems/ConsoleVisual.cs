using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Visual-only console status and contact layers. No changes to Workable or native KAnim.
    internal sealed class ConsoleVisual
    {
        private const string AssetName = "rds_r4_console_kanim";
        private readonly GameObject owner;
        private readonly KBatchedAnimController template;
        private GameObject signal, gesture;
        private KBatchedAnimController signalDisplay;
        private WorkerBase gestureWorker;
        private string signalClip;
        private bool signalFailed, gestureFailed, signalReported, gestureReported;

        internal ConsoleVisual(GameObject owner, KBatchedAnimController template)
        {
            this.owner = owner;
            this.template = template;
        }

        internal void Refresh(bool powered, bool working, WorkerBase worker, BoosterServiceWorkable workable)
        {
            if (!signalFailed)
            {
                try
                {
                    string wanted = !powered ? null : working ? "console_work" : "console_idle";
                    if (wanted == null) ClearSignal();
                    else if (signal == null || signalDisplay == null)
                    {
                        ClearSignal();
                        signalDisplay = Create(ref signal, wanted, KAnim.PlayMode.Loop, "RDS_R4_ConsoleSignal");
                        signalClip = wanted;
                        if (!signalReported)
                        {
                            signalReported = true;
                            if (GlobalOptions.Current.VerboseDiagnostics)
                                Debug.Log("[RobotDockingStation] R4Console initialized dock=" + owner.GetInstanceID() + " clip=" + wanted);
                        }
                        Log(wanted);
                    }
                    else if (signalClip != wanted)
                    {
                        signalDisplay.Play(wanted, KAnim.PlayMode.Loop);
                        signalClip = wanted;
                        Log(wanted);
                    }
                }
                catch (Exception e)
                {
                    signalFailed = true; ClearSignal();
                    Debug.LogWarning("[RobotDockingStation] R4Console signal fallback: " + e);
                }
            }

            // Only the native advanced-crafting interaction has this reference
            // choreography. Suppress mapped touches for other DLCs/fallback.
            // Separate failure ownership: console state still works without touches.
            if (!gestureFailed)
            {
                try
                {
                    if (!powered || !working || worker == null || workable == null)
                    {
                        ClearGesture();
                        return;
                    }
                    if (gesture != null && gestureWorker == worker) return;
                    ClearGesture();
                    if (Assets.GetAnim("anim_interacts_advanced_crafting_table_kanim") == null)
                    {
                        gestureFailed = true;
                        Debug.Log("[RobotDockingStation] R4Console gestures skipped: advanced-crafting interaction unavailable");
                        return;
                    }
                    var g = Create(ref gesture, "gesture_map", KAnim.PlayMode.Paused, "RDS_R4_ConsoleGesture");
                    gestureWorker = worker;
                    g.SetPositionPercent(.5f / 97f);
                    var driver = gesture.AddComponent<ConsoleGestureDriver>();
                    driver.Initialize(g, worker, workable, owner.GetInstanceID());
                    if (!gestureReported)
                    {
                        gestureReported = true;
                        if (GlobalOptions.Current.VerboseDiagnostics)
                            Debug.Log("[RobotDockingStation] R4Console gesture map initialized dock=" + owner.GetInstanceID());
                    }
                }
                catch (Exception e)
                {
                    gestureFailed = true; ClearGesture();
                    Debug.LogWarning("[RobotDockingStation] R4Console gesture fallback: " + e);
                }
            }
        }

        private KBatchedAnimController Create(ref GameObject child, string clip, KAnim.PlayMode mode, string label)
        {
            if (owner == null || template == null || EntityPrefabs.Instance == null ||
                EntityPrefabs.Instance.ForegroundLayer == null)
                throw new InvalidOperationException("Native foreground layer unavailable");
            var asset = Assets.GetAnim(AssetName);
            if (asset == null) throw new InvalidOperationException("Missing " + AssetName);
            child = Util.KInstantiate(EntityPrefabs.Instance.ForegroundLayer, owner);
            child.name = label;
            if (child.GetComponent<SaveLoadRoot>() != null || child.GetComponent<FetchDrone>() != null ||
                child.GetComponent<Storage>() != null || child.GetComponent<Pickupable>() != null)
                throw new InvalidOperationException("Foreground prefab is not graphics-only");
            var display = child.GetComponent<KBatchedAnimController>();
            if (display == null) throw new InvalidOperationException("Missing foreground animation controller");
            display.AnimFiles = new[] { asset };
            display.initialAnim = clip;
            display.defaultAnim = clip;
            display.initialMode = mode;
            display.randomiseLoopedOffset = false;
            display.fgLayer = Grid.SceneLayer.NoLayer;
            // Under the native duplicant (Move/Creatures), above the building.
            display.sceneLayer = Grid.SceneLayer.BuildingFront;
            display.animScale = template.animScale;
            display.animWidth = template.animWidth;
            display.animHeight = template.animHeight;
            display.navMatrix = template.navMatrix;
            display.materialType = template.materialType;
            display.isMovable = true;
            child.transform.position = template.PositionIncludingOffset;
            child.transform.rotation = template.transform.rotation;
            child.transform.localScale = template.transform.localScale;
            child.SetActive(true);
            if (!display.HasBatchInstanceData || !display.HasAnimation(clip))
                throw new InvalidOperationException("Console clip failed to initialize: " + clip);
            display.SetSceneLayer(Grid.SceneLayer.BuildingFront);
            display.Offset = Vector3.zero;
            display.Pivot = template.Pivot;
            display.Rotation = template.Rotation;
            display.FlipX = template.FlipX;
            display.FlipY = template.FlipY;
            display.TintColour = Color.white;
            if (label == "RDS_R4_ConsoleSignal" &&
                (!display.HasAnimation("console_idle") || !display.HasAnimation("console_work")))
                throw new InvalidOperationException("Console state clips unavailable");
            display.Play(clip, mode);
            DockOverlayMask.Attach(display);
            return display;
        }

        private void Log(string state)
        {
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] R4Console state=" + state + " dock=" + owner.GetInstanceID());
        }
        private static void DestroyChild(ref GameObject child)
        {
            var old = child; child = null;
            if (old != null)
            {
                try { old.SetActive(false); UnityEngine.Object.Destroy(old); }
                catch (Exception e) { Debug.LogWarning("[RobotDockingStation] R4Console cleanup: " + e.Message); }
            }
        }
        private void ClearSignal()
        {
            bool was = signal != null;
            signalDisplay = null; signalClip = null;
            DestroyChild(ref signal);
            if (was) Log("off");
        }
        private void ClearGesture()
        {
            gestureWorker = null;
            DestroyChild(ref gesture);
        }
        internal void Dispose() { ClearGesture(); ClearSignal(); }
    }
}

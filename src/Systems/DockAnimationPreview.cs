using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Temporary developer-only viewer for the native, already loaded Flydo art.
    // Only one visual child at a time, no real robot, no saved state, no timer.
    public sealed class DockAnimationPreview : KMonoBehaviour
    {
        private static DockAnimationPreview active;
        private static readonly float[] Speeds = { 1f, .25f, .5f, 2f };
        private readonly List<string> names = new List<string>();
        private GameObject preview;
        private KBatchedAnimController view;
        private int clipIndex;
        private int speedIndex;
        private bool loop = true;
        private int steppedFrame = -1;
        private static readonly System.Action<object, object> MenuEvent =
            (context, data) => ((DockAnimationPreview)context).RefreshMenu();

        internal static int ForgetSession(bool all)
        {
            if (ReferenceEquals(active, null) || (!all && active != null)) return 0;
            active = null;
            return 1;
        }

        protected override void OnSpawn()
        {
            base.OnSpawn();
            Subscribe(493375141, MenuEvent, this);
        }

        private void Add(string label, System.Action action, string tip)
        {
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", label, action, global::Action.NumActions, null, null, null, tip));
        }

        private void RefreshMenu()
        {
            if (Game.Instance == null || GetComponent<Building>()?.Def.WidthInCells != 6) return;
            if (preview == null || view == null || names.Count == 0)
            {
                Add(RdsLocalization.Get("preview.preview_flydo_animations", "Preview Flydo animations"), Open,
                    RdsLocalization.Get("preview.creates_a_graphical_preview_above_the_dock_development", "Creates a graphical preview above the dock. Development build."));
                return;
            }
            string current = (clipIndex + 1) + "/" + names.Count + " " + names[clipIndex] +
                (steppedFrame < 0 ? "" : " [" + (steppedFrame + 1) + "]");
            Add(string.Format(RdsLocalization.Get("preview.play", "Play: {0}"), current), Replay,
                RdsLocalization.Get("preview.restarts_the_selected_clip", "Restarts the selected clip."));
            Add(RdsLocalization.Get("preview.previous_animation", "Previous animation"), () => ChangeClip(-1), RdsLocalization.Get("preview.select_previous_clip", "Select previous clip."));
            Add(RdsLocalization.Get("preview.next_animation", "Next animation"), () => ChangeClip(1), RdsLocalization.Get("preview.select_next_clip", "Select next clip."));
            Add(string.Format(RdsLocalization.Get("preview.speed", "Speed: {0}x"), Speeds[speedIndex].ToString("0.##", RdsLocalization.NumberCulture())), ChangeSpeed,
                RdsLocalization.Get("preview.cycle_1x_0_25x_0_5x_and_2x", "Cycle 1x, 0.25x, 0.5x and 2x."));
            Add(string.Format(RdsLocalization.Get("preview.loop", "Loop: {0}"), loop ? RdsLocalization.Get("preview.on", "ON") : RdsLocalization.Get("preview.off", "OFF")), ToggleLoop,
                RdsLocalization.Get("preview.loop_continuously_or_play_once", "Loop continuously or play once."));
            Add(RdsLocalization.Get("preview.previous_frame", "Previous frame"), () => Step(-1), RdsLocalization.Get("preview.pause_preview_and_step_back_one_frame", "Pause preview and step back one frame."));
            Add(RdsLocalization.Get("preview.next_frame", "Next frame"), () => Step(1), RdsLocalization.Get("preview.pause_preview_and_step_forward_one_frame", "Pause preview and step forward one frame."));
            Add(RdsLocalization.Get("preview.close_preview", "Close preview"), Close, RdsLocalization.Get("preview.removes_only_the_graphical_preview", "Removes only the graphical preview."));
        }

        // The native user menu API varies between builds. Try to refresh labels;
        // if absent, normal re-selection of the dock rebuilds the menu.
        private void RefreshLabels()
        {
            try
            {
                var menu = Game.Instance?.userMenu;
                if (menu == null) return;
                var method = AccessTools.Method(menu.GetType(), "Refresh", new[] { typeof(GameObject) });
                method?.Invoke(menu, new object[] { gameObject });
            }
            catch (Exception) { }
        }

        private void Open()
        {
            if (Ready) { Replay(); return; }
            DestroyPreview();
            if (active != null && active != this) active.DestroyPreview();
            try
            {
                var dock = GetComponent<DockingStation>();
                var asset = Assets.GetAnim("swoopy_bot_kanim");
                var data = asset == null ? null : asset.GetData();
                var prefab = Assets.GetPrefab(new Tag("FetchDrone"));
                var template = prefab == null ? null : prefab.GetComponent<KBatchedAnimController>();
                if (dock == null || asset == null || data == null || template == null ||
                    EntityPrefabs.Instance == null || EntityPrefabs.Instance.ForegroundLayer == null)
                    throw new InvalidOperationException("Native Flydo animation or foreground prefab unavailable");

                // Preview above the dock, not in the service bay. Require an actual
                // valid free cell on the same asteroid; no navigation or tile changes.
                int cell = Grid.OffsetCell(dock.Target, 0, 3);
                if (!Grid.IsValidCell(cell) || !Grid.IsValidCell(dock.Cell) ||
                    Grid.WorldIdx[cell] != Grid.WorldIdx[dock.Cell] || Grid.IsSolidCell(cell))
                    throw new InvalidOperationException("Leave at least three open cells above the dock");

                names.Clear();
                for (int i = 0; i < data.animCount; i++)
                {
                    var anim = data.GetAnim(i);
                    if (anim != null && !string.IsNullOrEmpty(anim.name) && !names.Contains(anim.name))
                        names.Add(anim.name);
                }
                if (names.Count == 0) throw new InvalidOperationException("No native animation clips");
                clipIndex = 0;
                preview = Util.KInstantiate(EntityPrefabs.Instance.ForegroundLayer, gameObject);
                preview.name = "RDS_AnimationPreview";
                if (preview.GetComponent<SaveLoadRoot>() != null || preview.GetComponent<FetchDrone>() != null ||
                    preview.GetComponent<Storage>() != null || preview.GetComponent<Pickupable>() != null)
                    throw new InvalidOperationException("Foreground prefab is not graphics-only");

                view = preview.GetComponent<KBatchedAnimController>();
                if (view == null) throw new InvalidOperationException("No preview animation controller");
                view.AnimFiles = new[] { asset };
                view.initialAnim = names[0];
                view.defaultAnim = names[0];
                view.initialMode = KAnim.PlayMode.Paused;
                view.fgLayer = Grid.SceneLayer.NoLayer;
                view.sceneLayer = Grid.SceneLayer.Move;
                view.animScale = template.animScale;
                view.animWidth = template.animWidth;
                view.animHeight = template.animHeight;
                view.navMatrix = template.navMatrix;
                view.materialType = template.materialType;
                view.isMovable = true;
                view.randomiseLoopedOffset = false;
                preview.transform.position = Grid.CellToPosCCC(cell, Grid.SceneLayer.Move);
                preview.transform.localScale = template.transform.localScale * 1.35f;
                preview.SetActive(true);
                if (!view.HasBatchInstanceData || !view.HasAnimation(names[0]))
                    throw new InvalidOperationException("Preview animation did not initialize");
                view.SetSceneLayer(Grid.SceneLayer.Move);
                view.Offset = Vector3.zero;
                view.Rotation = 0f;
                view.TintColour = Color.white;
                active = this;
                Debug.Log("[RobotDockingStation] AnimationPreview opened dock=" + gameObject.GetInstanceID() +
                    " clips=" + names.Count + " cell=" + cell);
                Replay();
            }
            catch (Exception ex)
            {
                DestroyPreview();
                Debug.LogWarning("[RobotDockingStation] AnimationPreview open failed: " + ex.Message);
                RefreshLabels();
            }
        }

        private bool Ready => preview != null && view != null && names.Count > 0;

        private void Replay()
        {
            if (!Ready) { Open(); return; }
            try
            {
                steppedFrame = -1;
                string name = names[clipIndex];
                view.Play(name, loop ? KAnim.PlayMode.Loop : KAnim.PlayMode.Once, Speeds[speedIndex], 0f);
                var anim = view.GetCurrentAnim();
                Debug.Log("[RobotDockingStation] AnimationPreview clip=" + name +
                    " index=" + (clipIndex + 1) + "/" + names.Count +
                    " frames=" + (anim == null ? 0 : anim.numFrames) +
                    " fps=" + (anim == null ? 0f : anim.frameRate) +
                    " speed=" + Speeds[speedIndex] + " loop=" + loop);
                RefreshLabels();
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void ChangeClip(int amount)
        {
            if (!Ready) return;
            clipIndex = (clipIndex + amount + names.Count) % names.Count;
            Replay();
        }
        private void ChangeSpeed() { speedIndex = (speedIndex + 1) % Speeds.Length; Replay(); }
        private void ToggleLoop() { loop = !loop; Replay(); }

        private void Step(int amount)
        {
            if (!Ready) return;
            try
            {
                var anim = view.GetCurrentAnim();
                if (anim == null || anim.numFrames <= 0 || anim.frameRate <= 0f) return;
                if (steppedFrame < 0)
                {
                    float elapsed = Mathf.Max(0f, view.GetElapsedTime());
                    if (loop) elapsed = Mathf.Repeat(elapsed, anim.numFrames / anim.frameRate);
                    steppedFrame = Mathf.Clamp(Mathf.FloorToInt(elapsed * anim.frameRate), 0, anim.numFrames - 1);
                }
                steppedFrame = (steppedFrame + amount + anim.numFrames) % anim.numFrames;
                // Half-frame offset avoids rounding to the preceding frame. Native
                // SetPositionPercent marks the renderer dirty even in paused mode.
                float percent = (steppedFrame + .5f) / anim.numFrames;
                view.Play(names[clipIndex], KAnim.PlayMode.Paused, 1f, (steppedFrame + .5f) / anim.frameRate);
                view.SetPositionPercent(percent);
                Debug.Log("[RobotDockingStation] AnimationPreview frame clip=" + names[clipIndex] +
                    " frame=" + (steppedFrame + 1) + "/" + anim.numFrames);
                RefreshLabels();
            }
            catch (Exception ex) { Fail(ex); }
        }

        private void Fail(Exception ex)
        {
            Debug.LogWarning("[RobotDockingStation] AnimationPreview fallback: " + ex.Message);
            Close();
        }

        private void Close()
        {
            DestroyPreview();
            RefreshLabels();
        }

        private void DestroyPreview()
        {
            var child = preview;
            preview = null;
            view = null;
            names.Clear();
            steppedFrame = -1;
            if (active == this) active = null;
            if (child != null)
            {
                try { child.SetActive(false); UnityEngine.Object.Destroy(child); }
                catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] AnimationPreview cleanup: " + ex.Message); }
                Debug.Log("[RobotDockingStation] AnimationPreview closed dock=" + gameObject.GetInstanceID());
            }
        }

        protected override void OnCleanUp()
        {
            DestroyPreview();
            base.OnCleanUp();
        }
    }
}

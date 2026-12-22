using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Visual-only, on the temporary proxy. Read the native dock animation
    // and remaining work; never change the real Flydo or the work clock.
    public sealed class MaintenancePoseDriver : MonoBehaviour
    {
        private MaintenanceVisual owner;
        private KBatchedAnimController display;
        private KBatchedAnimController dockAnim;
        private BoosterServiceWorkable workable;
        private EcoCharging eco;
        private KAnim.Anim downPre, downPost, wake, cartridge;
        private float baseRotation;
        // Screenshot-calibrated visual lift only, relative to the previously
        // approved service anchor; no physical cell or ECO position change.
        private const float ServiceLift = .28f;
        private bool dismantle;
        private string serviceKind;
        private string contactPreset;
        private bool contactReported;
        private readonly System.Collections.Generic.HashSet<string> reportedPoses =
            new System.Collections.Generic.HashSet<string>();
        private float wakeStartRemaining = -1f;
        private string lastClip;
        private string lastPose;
        private int lastFrame = -1;

        internal void Initialize(MaintenanceVisual visual, KBatchedAnimController proxy,
            KBatchedAnimController dock, BoosterServiceWorkable work, float rotation,
            KAnimFile native, string kind)
        {
            if (visual == null || proxy == null || dock == null || work == null || native == null)
                throw new InvalidOperationException("Missing visual motion controller");
            owner = visual;
            display = proxy;
            dockAnim = dock;
            workable = work;
            eco = dock.GetComponent<EcoCharging>();
            baseRotation = rotation;
            serviceKind = kind;
            dismantle = kind == "dismantle";
            var data = native.GetData();
            downPre = data.GetAnim("power_down_pre");
            downPost = data.GetAnim("power_down_pst");
            wake = data.GetAnim("power_up");
            foreach (var anim in new[] { downPre, downPost, wake })
                if (anim == null || anim.frameRate <= 0f || anim.numFrames <= 0 ||
                    !display.HasAnimation(anim.name))
                    throw new InvalidOperationException("Missing native power pose");
            // Visual Lab v0.9 state mapping: cartridge and recovery
            // use their own contact windows. Reset is standby only.
            contactPreset = kind == "installation" || kind == "removal" || kind == "replacement"
                ? "battery_cartridge" : kind == "repair" || kind == "dismantle"
                ? "recovery_disassembly" : "standby_power_cycle";
            if (contactPreset != "standby_power_cycle")
            {
                var candidate = data.GetAnim("battery_change_dead");
                if (candidate != null && candidate.frameRate > 0f && candidate.numFrames > 0 &&
                    display.HasAnimation(candidate.name))
                    cartridge = candidate;
                else
                    Debug.LogWarning("[RobotDockingStation] R4MaintenanceFlydo contact clip unavailable; keep shutdown pose");
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] R4MaintenanceFlydo kind=" + serviceKind +
                    " preset=" + contactPreset + " contactClip=" + (cartridge == null ? "none" : cartridge.name) +
                    " rest=" + downPost.name + " contactMap=lab_provisional");
            SetPose(downPre, 0f);
        }

        // The lab uses a[contact] && (b[contact] || age < .22 s).
        // Values are the exported preset times; map them onto the current
        // dock cycle (not an actual collision). A future hydraulic driver can
        // replace this source by measured contact without touching gameplay.
        private static bool TryContactWindow(string preset, float phase, out float weight)
        {
            weight = 0f;
            if (preset == "battery_cartridge")
            {
                float t = phase * 3.35f;
                return InWindow(t, 1f, 1.22f, out weight) ||
                    InWindow(t, 2.55f, 3.07f, out weight);
            }
            if (preset == "recovery_disassembly")
            {
                float t = phase * 3.65f;
                return InWindow(t, .6f, .82f, out weight) ||
                    InWindow(t, 1.55f, 2.67f, out weight);
            }
            return false;
        }

        private static bool InWindow(float t, float start, float end, out float weight)
        {
            weight = 0f;
            if (t < start || t >= end) return false;
            weight = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - start) / (end - start)));
            return true;
        }

        // Frame sampling follows native clocks and the same paused-frame API
        // exercised in Alpha.112c. No timer, and no writes on unchanged frames.
        private void SetPose(KAnim.Anim anim, float progress)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(progress) * anim.numFrames),
                0, anim.numFrames - 1);
            float percent = (frame + .5f) / anim.numFrames;
            bool changed = lastPose != anim.name;
            if (!changed && frame == lastFrame) return;
            if (changed)
            {
                display.Play(anim.name, KAnim.PlayMode.Paused, 1f, (frame + .5f) / anim.frameRate);
                lastPose = anim.name;
                if (GlobalOptions.Current.VerboseDiagnostics && reportedPoses.Add(anim.name))
                    Debug.Log("[RobotDockingStation] MaintenancePose native=" + anim.name +
                        " dock=" + owner.gameObject.GetInstanceID() + " frame=" + (frame + 1));
            }
            display.SetPositionPercent(percent);
            lastFrame = frame;
        }

        private void LateUpdate()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ServicePose);
            using var visibilityScope = PerformanceProbe.BeginVisual(display, PerfMetric.ServicePoseVisible, PerfMetric.ServicePoseNotVisible);
            if (owner == null || display == null || dockAnim == null || workable == null) return;
            try
            {
                var clip = dockAnim.GetCurrentAnim();
                string name = clip == null ? "" : clip.name;
                float remaining = Mathf.Max(0f, workable.VisualWorkRemaining);
                float x = 0f, y = 0f, tilt = 0f;

                // The game's synchronized operator animation owns the arm.
                // Once waking begins, never jump back to the shutdown pose if
                // native working_pst is replayed at completion.
                if (wakeStartRemaining > 0f)
                    SetPose(wake, 1f - remaining / wakeStartRemaining);
                else if (clip != null && clip.frameRate > 0f && clip.numFrames > 0)
                {
                    float duration = clip.numFrames / clip.frameRate;
                    float elapsed = Mathf.Max(0f, dockAnim.GetElapsedTime());
                    if (name == "working_pre")
                    {
                        // Finish shutdown as the arm starts lowering (frame 16).
                        // Derive the split from native clip durations, not hardcoded FPS.
                        float progress = Mathf.Clamp01(elapsed * clip.frameRate / 16f);
                        float preSeconds = downPre.numFrames / downPre.frameRate;
                        float postSeconds = downPost.numFrames / downPost.frameRate;
                        float nativeTime = progress * (preSeconds + postSeconds);
                        if (nativeTime < preSeconds)
                            SetPose(downPre, nativeTime / preSeconds);
                        else
                            SetPose(downPost, (nativeTime - preSeconds) / postSeconds);
                        float deploy = Mathf.SmoothStep(0f, 1f,
                            Mathf.Clamp01((elapsed * clip.frameRate - 16f) / 13f));
                        y = (ServiceLift - .12f) * deploy;
                    }
                    else if (name == "working_loop")
                    {
                        // Only the provisional Lab contact windows trigger a
                        // reaction. The native pose remains shut down elsewhere.
                        // Sample the source from the dock phase, not compressed
                        // into the very short contact windows.
                        float phase01 = Mathf.Repeat(elapsed, duration) / duration;
                        bool contact = TryContactWindow(contactPreset, phase01, out float weight);
                        bool actualContact = false;
                        bool hydraulic = eco != null && eco.TryHydraulicContact(contactPreset, out actualContact);
                        if (hydraulic)
                        {
                            contact = actualContact;
                            weight = contact ? .65f : 0f;
                        }
                        if (contact && cartridge != null)
                        {
                            SetPose(cartridge, phase01);
                            if (!contactReported && GlobalOptions.Current.VerboseDiagnostics)
                            {
                                contactReported = true;
                                Debug.Log("[RobotDockingStation] R4MaintenanceFlydo contact preset=" + contactPreset +
                                    " phase=" + phase01 + " source=" + (hydraulic ? "hydraulic_baked" : "lab_provisional"));
                            }
                        }
                        else { SetPose(downPost, 1f); weight = 0f; }

                        float phase = phase01 * (2f * Mathf.PI);
                        float sweep = Mathf.Sin(phase);
                        // Stay at the calibrated bench height between impacts.
                        // Ease the old compliant movement in/out at contacts.
                        x = .10f * sweep * weight;
                        y = ServiceLift - .12f - .035f * (1f - Mathf.Cos(phase)) * weight;
                        tilt = -5f * sweep * weight;
                    }
                    else if (name == "working_pst" || (name == "off" && lastClip == "working_pst"))
                    {
                        // Wait until the arm has physically retracted before waking.
                        // If work completes sooner, normal synchronous cleanup wins.
                        bool clear = name == "off" || elapsed * clip.frameRate >= 15f;
                        if (!clear)
                            y = (ServiceLift - .12f) * (1f - Mathf.SmoothStep(0f, 1f,
                                Mathf.Clamp01(elapsed * clip.frameRate / 15f)));
                        if (!dismantle && clear && remaining > 0f && remaining <= 3f)
                        {
                            wakeStartRemaining = remaining;
                            SetPose(wake, 1f - remaining / wakeStartRemaining);
                        }
                        else SetPose(downPost, 1f);
                    }
                }

                float envelope = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(remaining / 2f));
                var offset = new Vector3(x * envelope, y * envelope, 0f);
                float rotation = baseRotation + tilt * envelope;
                if ((display.Offset - offset).sqrMagnitude > .00000025f)
                    display.Offset = offset;
                if (Mathf.Abs(display.Rotation - rotation) > .02f)
                    display.Rotation = rotation;
                if (lastClip != name)
                {
                    lastClip = name;
                    if (GlobalOptions.Current.VerboseDiagnostics &&
                        (name == "working_pre" || name == "working_loop" ||
                        name == "working_pst" || name == "off"))
                        Debug.Log("[RobotDockingStation] MaintenancePose phase=" + name +
                            " dock=" + owner.gameObject.GetInstanceID());
                }
            }
            catch (Exception ex)
            {
                enabled = false;
                owner.MotionFailed(ex);
            }
        }
    }
}

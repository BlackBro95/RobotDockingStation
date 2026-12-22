using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Per-active-console, purely visual. Sample actual native worker frame;
    // no global update and do not change native animation time or service time.
    public sealed class ConsoleGestureDriver : MonoBehaviour
    {
        private const int MapFrames = 97;
        private const int PhaseFrames = 96;
        private KBatchedAnimController display;
        private WorkerBase worker;
        private BoosterServiceWorkable workable;
        private int dockId;
        private int lastMap = 0;
        private bool reported;
        private int seen;
        internal void Initialize(KBatchedAnimController display, WorkerBase worker, BoosterServiceWorkable workable, int dockId)
        {
            this.display = display; this.worker = worker; this.workable = workable; this.dockId = dockId;
        }
        private void ReportContact(int flag, string kind, int frame, int count, int map)
        {
            if ((seen & flag) != 0) return;
            seen |= flag;
            Debug.Log("[RobotDockingStation] R4Console gesture dock=" + dockId + " kind=" + kind +
                " nativeFrame=" + frame + "/" + count + " map=" + map);
        }
        private void LateUpdate()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ConsoleGesture);
            using var visibilityScope = PerformanceProbe.BeginVisual(display, PerfMetric.ConsoleVisible, PerfMetric.ConsoleNotVisible);
            if (display == null) return;
            try
            {
                int map = 0;
                if (worker != null && workable != null && workable.GetWorker() == worker)
                {
                    var anim = worker.GetAnimController();
                    var clip = anim != null ? anim.GetCurrentAnim() : null;
                    if (clip != null && clip.name == "working_loop" && clip.numFrames > 0 && clip.frameRate > 0f)
                    {
                        int frame = Mathf.Clamp(anim.GetFrameIdx(anim.GetElapsedTime(), false), 0, clip.numFrames - 1);
                        float phase = (float)frame / clip.numFrames;
                        map = 1 + Mathf.Clamp(Mathf.FloorToInt(phase * PhaseFrames), 0, PhaseFrames - 1);
                        if (!reported)
                        {
                            reported = true;
                            if (GlobalOptions.Current.VerboseDiagnostics)
                                Debug.Log("[RobotDockingStation] R4Console native gesture dock=" + dockId +
                                " clip=" + clip.name + " frames=" + clip.numFrames + " fps=" + clip.frameRate);
                        }
                        if (GlobalOptions.Current.VerboseDiagnostics)
                        {
                            // Log actual sampled map indices, not the unquantized phase.
                            // Both contacts can coexist; report each once per driver.
                            // Map intervals validated against the baked ANIM in validate_console.py.
                            if (map >= 5 && map <= 29) ReportContact(1, "main", frame, clip.numFrames, map);
                            if (map >= 43 && map <= 56) ReportContact(2, "finger", frame, clip.numFrames, map);
                            if (map >= 49 && map <= 62) ReportContact(4, "palm", frame, clip.numFrames, map);
                        }
                    }
                }
                // Frame zero is transparent for pre/post, missing or different native clip.
                if (map != lastMap)
                {
                    display.SetPositionPercent((map + .5f) / MapFrames);
                    lastMap = map;
                }
            }
            catch (Exception e)
            {
                // Hide the temporary graphic only; leave the original worker unchanged.
                enabled = false;
                gameObject.SetActive(false);
                Debug.LogWarning("[RobotDockingStation] R4Console native gesture fallback dock=" + dockId + ": " + e.Message);
            }
        }
    }
}

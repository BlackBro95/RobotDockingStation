using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    internal static class Parking
    {
        internal static int Capacity = 5;
        internal const float Delay = 30f;
        private static readonly CellOffset[] SameCell = { new CellOffset(0, 0) };
        private sealed class Entry
        {
            internal float Start;
            // Capture the runtime key before the native kpid can be destroyed.
            // Not serialized; this entry owns only this idle instance.
            internal GameObject Robot;
            internal DockingStation Station;
            internal int Target = Grid.InvalidCell;
            // ECO capacity and the single service lease are independent.
            internal bool ServiceSlot;
            internal bool GraceEco;
            internal bool InIdleLoop;
            internal bool VisualOffsetApplied;
            internal Vector3 AppliedVisualOffset;
            internal bool RestPoseApplied;
            internal bool ServiceWaitVisualReported;
            internal bool EcoRestPoseApplied;
            internal bool EcoRestPoseFailed;
            internal bool EcoLoopUnavailable;
            internal int EcoLoopPhase;
            internal int EcoLoopClipFrames;
            internal int EcoLoopGeneration;
            internal bool EcoLoopReported;
            internal SchedulerHandle EcoLoopHandle;
            internal System.Action<object> EcoLoopCallback;
        }
        // R4 calibration, visual-only (200 preview pixels per world cell).
        // ECO: screenshot alignment estimates the native pivot ~48 px right of the
        // desired anchor; lift 46 px according to the approved Lab calibration.
        // Service: infer the X correction from the existing 1.97-cell separation;
        // lower 22 px according to the Lab. Verify actual service pose in-game.
        // Existing physical-bay compensation and owned-offset cleanup stay intact.
        private static readonly Vector3 EcoVisualOffset = new Vector3(-1.38f, -0.94f, 0f);
        private static readonly Vector3 ServiceVisualOffset = new Vector3(0.73f, -1.11f, 0f);
        private static readonly Dictionary<GameObject, IdleStates.Instance> ByRobot = new Dictionary<GameObject, IdleStates.Instance>();
        private static readonly Dictionary<IdleStates.Instance, Entry> Entries = new Dictionary<IdleStates.Instance, Entry>();

        // Only a live reservation at the actual destination qualifies for suspension.
        internal static bool IsParked(IdleStates.Instance smi)
        {
            return Eligible(smi) && smi.kpid.HasTag(GameTags.Idle) &&
                !smi.kpid.HasTag(GameTags.Dead) && !smi.kpid.HasTag(GameTags.Creatures.Die) &&
                Entries.TryGetValue(smi, out Entry entry) && entry.Station != null &&
                entry.Station.Reservations.Contains(smi) && LiveReservation(entry.Station, smi) &&
                Grid.PosToCell(smi.navigator) == entry.Target && Usable(entry.Station, entry.Target) &&
                (!entry.GraceEco || (entry.Station.BoosterService != null &&
                    entry.Station.BoosterService.OwnsGraceEco(smi.kpid.gameObject)));
        }

        internal static bool IsParked(GameObject robot)
        {
            if (robot == null) return false;
            // The robot's idle instance is the authority; no persistent sleep flag.
            return ByRobot.TryGetValue(robot, out IdleStates.Instance idle) && IsParked(idle);
        }

        // A pending ECO request must still belong to this exact dock.
        internal static bool IsParkedAt(GameObject robot, DockingStation station)
        {
            return station != null && robot != null &&
                ByRobot.TryGetValue(robot, out IdleStates.Instance idle) &&
                station.Reservations.Contains(idle) && IsParked(idle) &&
                Entries.TryGetValue(idle, out Entry entry) && entry.Station == station;
        }

        // Only ordinary ECO slots participate in the configured charging budget.
        internal static bool IsEcoParkedAt(GameObject robot, DockingStation station)
        {
            return IsParkedAt(robot, station) && ByRobot.TryGetValue(robot, out var idle) &&
                !Entries[idle].ServiceSlot;
        }

        // Real arrival at the maintenance destination, not just a parked ECO slot.
        internal static bool IsParkedAtService(GameObject robot, DockingStation station)
        {
            return IsParkedAt(robot, station) &&
                ByRobot.TryGetValue(robot, out var idle) &&
                Entries[idle].ServiceSlot && !Entries[idle].GraceEco &&
                Grid.PosToCell(idle.navigator) == BayCell(station, true);
        }

        internal static bool IsParkedForService(GameObject robot)
        {
            return robot != null && ByRobot.TryGetValue(robot, out var idle) && IsParked(idle) &&
                Entries.TryGetValue(idle, out var entry) && entry.Station.HasMaintenancePower && entry.ServiceSlot && !entry.GraceEco &&
                Grid.PosToCell(idle.navigator) == BayCell(entry.Station, true);
        }

        // The dock's exclusive recipient is authoritative during an armed
        // blackout: the native idle instance can briefly disappear on transfer.
        internal static bool IsPowerHeld(BoosterInstallation robot)
        {
            return robot != null && robot.RepairReservation != null &&
                robot.RepairReservation.HoldsForPower(robot);
        }

        // Hibernation and ordinary parking do not require electricity.
        internal static bool HasReturnDock(BoosterInstallation robot)
        {
            if (robot == null || !robot.DockReturnRequested) return false;
            if (IsPowerHeld(robot)) return true;
            if (robot.ServiceFinalizing) return IsParkedForService(robot.gameObject);
            if (robot.MaintenanceRequested)
                return robot.RepairReservation != null && robot.RepairReservation.RepairReadyFor(robot);
            return IsParked(robot.gameObject) || HasReachableDock(robot.gameObject);
        }

        internal static void LoadSettings()
        {
            try
            {
                string path = Path.Combine(Path.GetDirectoryName(typeof(Parking).Assembly.Location), "parking_capacity.txt");
                if (File.Exists(path) && int.TryParse(File.ReadAllText(path).Trim(), out int value))
                    Capacity = System.Math.Max(1, System.Math.Min(100, value));
            }
            catch (System.Exception ex) { Debug.LogWarning("[RobotDockingStation] Capacity config: " + ex.Message); }
            Debug.Log("[RobotDockingStation] Parking capacity: " + Capacity);
        }

        internal static bool Eligible(IdleStates.Instance smi)
        {
            return smi != null && smi.kpid != null && smi.navigator != null &&
                smi.kpid.GetComponent<FetchDrone>() != null &&
                !smi.kpid.HasTag(GameTags.Dead) && !smi.kpid.HasTag(GameTags.Creatures.Die) &&
                !smi.kpid.HasTag(GameTags.Stored) &&
                !smi.kpid.HasTag(GameTags.Robots.Behaviours.NoElectroBank);
        }

        internal static void Observe(IdleStates.Instance smi)
        {
            if (!Eligible(smi) || Entries.ContainsKey(smi)) return;
            var robot = smi.kpid.gameObject;
            // A replacement idle instance cannot leave a second reservation
            // or scheduled ECO pose behind for the same physical robot.
            if (ByRobot.TryGetValue(robot, out var previous) && !ReferenceEquals(previous, smi))
            {
                ReleaseRobot(robot);
                // Visual cleanup may synchronously invoke native callbacks.
                // Do not overwrite an instance registered during that cleanup.
                if (ByRobot.ContainsKey(robot)) return;
            }
            if (!Eligible(smi) || Entries.ContainsKey(smi) || !ReferenceEquals(smi.kpid.gameObject, robot)) return;
            Entries.Add(smi, new Entry { Start = Time.time, Robot = robot });
            ByRobot[robot] = smi;
        }

        internal static void EnterIdleLoop(IdleStates.Instance smi)
        {
            Observe(smi);
            if (!ReferenceEquals(smi, null) && Entries.TryGetValue(smi, out Entry entry))
            {
                entry.InIdleLoop = true;
                UpdateDockVisual(smi, entry);
            }
        }

        internal static void EnterIdleMove(IdleStates.Instance smi)
        {
            if (!ReferenceEquals(smi, null) && Entries.TryGetValue(smi, out Entry entry)) entry.InIdleLoop = false;
        }

        private static void UpdateDockVisual(IdleStates.Instance smi, Entry entry)
        {
            if (smi.kac == null) return;
            var building = entry.Station != null ? entry.Station.GetComponent<Building>() : null;
            bool apply = building != null && building.Def != null &&
                building.Def.WidthInCells == 6 && IsParked(smi);
            if (!apply) { if (entry.VisualOffsetApplied) ClearDockVisual(smi, entry); return; }
            bool service = entry.Target == BayCell(entry.Station, true);
            Vector3 desired = service ? ServiceVisualOffset : EcoVisualOffset;
            // The 6x4 physical cells are one row below the old shared cell.
            // Keep the existing render anchor for the actual physical bay.
            if (entry.Target == BayCell(entry.Station, true)) desired -= new Vector3(1f, -1f, 0f);
            else if (entry.Target == BayCell(entry.Station, false)) desired -= new Vector3(-1f, -1f, 0f);
            if (entry.VisualOffsetApplied && entry.AppliedVisualOffset == desired) return;
            if (entry.VisualOffsetApplied) smi.kac.Offset -= entry.AppliedVisualOffset;
            smi.kac.Offset += desired;
            entry.AppliedVisualOffset = desired;
            entry.VisualOffsetApplied = true;
            if (GlobalOptions.Current.VerboseDiagnostics)
            {
                Debug.Log("[RobotDockingStation] DockVisual aligned robot=" + smi.kpid.gameObject.GetInstanceID() + " bay=" + (service ? "service" : "ECO") + " offset=" + desired);
                Debug.Log("[RobotDockingStation] DockBayPosition dock=" + entry.Station.gameObject.GetInstanceID() +
                    " robot=" + smi.kpid.gameObject.GetInstanceID() +
                    " physical=" + (entry.Target == BayCell(entry.Station, true) ? "service" : "ECO") +
                    " visual=" + (service ? "service" : "ECO") +
                    " currentCell=" + Grid.PosToCell(smi.navigator) + " targetCell=" + entry.Target +
                    " ecoCell=" + BayCell(entry.Station, false) + " serviceCell=" + BayCell(entry.Station, true));
            }
        }

        internal static void RefreshVisuals(DockingStation station)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ParkingVisualRefresh);
            if (station == null) return;
            foreach (var idle in station.Reservations)
                if (idle != null && Entries.TryGetValue(idle, out var entry) && entry.Station == station)
                {
                    UpdateDockVisual(idle, entry);
                    if (entry.EcoRestPoseApplied && Eligible(idle))
                    {
                        var monitor = idle.kpid.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
                        if (entry.ServiceSlot || entry.GraceEco || monitor == null ||
                            monitor.electrobank == null || monitor.electrobank.Charge <= 0f)
                            ClearRestPose(idle, entry);
                    }
                }
        }

        // Ping-pong over the selected native frames only. One scheduled callback
        // per active ECO reservation at 8 nominal frames per simulation second.
        // No frame-global tick, extra objects or animation events.
        private const int EcoLoopFirstFrame = 25; // one-based 26
        private const int EcoLoopSpan = 6;         // one-based last frame 32
        private const int EcoLoopSteps = EcoLoopSpan * 2;
        private const float EcoLoopInterval = 1f / 8f;

        private static int EcoLoopFrame(int phase)
        {
            return EcoLoopFirstFrame + (phase <= EcoLoopSpan ? phase : EcoLoopSteps - phase);
        }

        private static void CancelEcoLoop(Entry entry)
        {
            // Invalidate even a callback already dequeued before cancellation.
            entry.EcoLoopGeneration++;
            try
            {
                if (entry.EcoLoopHandle.IsValid) entry.EcoLoopHandle.ClearScheduler();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[RobotDockingStation] R4EcoFlydo pingpong cancel fallback: " + ex.Message);
            }
            finally
            {
                entry.EcoLoopHandle = default(SchedulerHandle);
                entry.EcoLoopCallback = null;
            }
        }

        private static void ScheduleEcoLoop(IdleStates.Instance smi, Entry entry)
        {
            if (entry.EcoLoopUnavailable || entry.EcoLoopClipFrames <= EcoLoopFirstFrame + EcoLoopSpan ||
                entry.EcoLoopHandle.IsValid) return;
            if (GameScheduler.Instance == null)
            {
                entry.EcoLoopUnavailable = true;
                Debug.LogWarning("[RobotDockingStation] R4EcoFlydo pingpong scheduler unavailable; keep current pose");
                return;
            }
            if (entry.EcoLoopCallback == null)
            {
                int generation = entry.EcoLoopGeneration;
                entry.EcoLoopCallback = _ => AdvanceEcoLoop(smi, entry, generation);
            }
            try
            {
                entry.EcoLoopHandle = GameScheduler.Instance.Schedule("RDS ECO visual pingpong", EcoLoopInterval, entry.EcoLoopCallback);
            }
            catch (System.Exception ex)
            {
                entry.EcoLoopUnavailable = true;
                Debug.LogWarning("[RobotDockingStation] R4EcoFlydo pingpong scheduler fallback: " + ex.Message);
            }
        }

        private static void AdvanceEcoLoop(IdleStates.Instance smi, Entry entry, int generation)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EcoLoopCallback);
            if (generation != entry.EcoLoopGeneration) return;
            entry.EcoLoopHandle = default(SchedulerHandle);
            try
            {
                // Guard the exact reservation and clip before every frame write.
                if (!Entries.TryGetValue(smi, out var current) || current != entry ||
                    !entry.EcoRestPoseApplied || entry.EcoLoopUnavailable) return;
                if (!IsParked(smi) || entry.ServiceSlot || entry.GraceEco)
                { ClearRestPose(smi, entry); return; }
                var monitor = smi.kpid.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
                if (monitor == null || monitor.electrobank == null || monitor.electrobank.Charge <= 0f)
                { ClearRestPose(smi, entry); return; }
                var real = smi.kpid.GetComponent<KBatchedAnimController>();
                var clip = real != null ? real.GetCurrentAnim() : null;
                if (clip == null || real.GetMode() != KAnim.PlayMode.Paused ||
                    clip.name != "battery_change_dead" || clip.numFrames != entry.EcoLoopClipFrames)
                    return; // Native animation owner changed; do not seize it.
                entry.EcoLoopPhase = (entry.EcoLoopPhase + 1) % EcoLoopSteps;
                int frame = EcoLoopFrame(entry.EcoLoopPhase);
                using (PerformanceProbe.BeginVisual(real, PerfMetric.EcoLoopWriteVisible, PerfMetric.EcoLoopWriteNotVisible))
                    real.SetPositionPercent((frame + .5f) / entry.EcoLoopClipFrames);
                if (entry.EcoLoopPhase == 0 && !entry.EcoLoopReported && GlobalOptions.Current.VerboseDiagnostics)
                {
                    entry.EcoLoopReported = true;
                    Debug.Log("[RobotDockingStation] R4EcoFlydo pingpong cycle complete robot=" +
                        smi.kpid.gameObject.GetInstanceID() + " frames=26..32..26 steps=12");
                }
                ScheduleEcoLoop(smi, entry);
            }
            catch (System.Exception ex)
            {
                entry.EcoLoopUnavailable = true;
                Debug.LogWarning("[RobotDockingStation] R4EcoFlydo pingpong fallback; keep current pose: " + ex.Message);
            }
        }

        // ECO only: select a paused frame of the actual native Flydo, exactly
        // as the existing idle_loop rest pose does. No prefab/proxy, symbol mask,
        // battery swap, time advance, job delay or additional visual offset.
        private static bool TryApplyEcoRestPose(IdleStates.Instance smi, Entry entry)
        {
            if (entry.EcoRestPoseFailed || entry.ServiceSlot || entry.GraceEco ||
                entry.Station == null || entry.Target != BayCell(entry.Station, false)) return false;
            var building = entry.Station.GetComponent<Building>();
            if (building == null || building.Def == null || building.Def.WidthInCells != 6) return false;
            var real = smi.kpid.GetComponent<KBatchedAnimController>();
            try
            {
                var asset = Assets.GetAnim("swoopy_bot_kanim");
                if (real == null || asset == null || real.AnimFiles == null ||
                    real.AnimFiles.Length != 1 || real.AnimFiles[0] != asset ||
                    !real.HasBatchInstanceData || !real.HasAnimation("battery_change_dead") ||
                    real.TintColour.a != 255)
                    throw new System.InvalidOperationException("Native Flydo controller or clip unavailable");
                // Only claim the native idle pose or our already paused pose.
                // Never replace another subsystem's active animation.
                var current = real.GetCurrentAnim()?.name;
                if (current == "battery_change_dead" && entry.EcoRestPoseApplied &&
                    real.GetMode() == KAnim.PlayMode.Paused)
                {
                    ScheduleEcoLoop(smi, entry);
                    return true;
                }
                if (current != "idle_loop") return false;

                var data = asset.GetData();
                var rest = data.GetAnim("battery_change_dead");
                if (rest == null || rest.frameRate <= 0f || rest.numFrames < 26)
                    throw new System.InvalidOperationException("Native rest clip too short or unavailable");
                // Preserve the previous static-frame fallback if a mod/game
                // version does not supply the complete seven-frame range.
                int frame = -1;
                bool allFrames = rest.numFrames > EcoLoopFirstFrame + EcoLoopSpan;
                for (int i = EcoLoopFirstFrame; i <= EcoLoopFirstFrame + EcoLoopSpan; i++)
                {
                    if (i >= rest.numFrames || !rest.TryGetFrame(data.animBatchTag, i, out var candidate) ||
                        candidate.numElements <= 0)
                    { allFrames = false; continue; }
                    frame = i;
                }
                if (frame < 0) throw new System.InvalidOperationException("Native rest frame 26–32 unavailable");
                if (allFrames && !entry.EcoLoopUnavailable)
                {
                    entry.EcoLoopClipFrames = rest.numFrames;
                    frame = EcoLoopFrame(entry.EcoLoopPhase);
                }
                else
                {
                    entry.EcoLoopUnavailable = true;
                    CancelEcoLoop(entry);
                }

                bool first = !entry.EcoRestPoseApplied;
                entry.EcoRestPoseApplied = true; // ownership before attempting the pose
                real.Play(rest.name, KAnim.PlayMode.Paused, 1f, (frame + .5f) / rest.frameRate);
                real.SetPositionPercent((frame + .5f) / rest.numFrames);
                if (real.GetCurrentAnim()?.name != rest.name || real.GetMode() != KAnim.PlayMode.Paused)
                    throw new System.InvalidOperationException("Native paused pose did not apply");
                ScheduleEcoLoop(smi, entry);
                if (first && GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] R4EcoFlydo parked direct robot=" + smi.kpid.gameObject.GetInstanceID() +
                        " clip=" + rest.name + " frameOneBased=" + (frame + 1) + " frameIndex=" + frame +
                        " mode=" + (entry.EcoLoopUnavailable ? "static" : "pingpong26-32 fps=8"));
                return true;
            }
            catch (System.Exception ex)
            {
                CancelEcoLoop(entry);
                entry.EcoRestPoseApplied = false;
                entry.EcoRestPoseFailed = true;
                Debug.LogWarning("[RobotDockingStation] R4EcoFlydo direct fallback: " + ex.Message);
                // Caller restores the previously supported native paused idle pose.
                return false;
            }
        }

        // Existing native park pose; ECO tries the specifically chosen frame,
        // while maintenance and other bays retain precisely their old idle pose.
        internal static void ApplyRestPose(IdleStates.Instance smi)
        {
            if (!IsParked(smi) || smi.kac == null || !Entries.TryGetValue(smi, out Entry entry) ||
                !smi.kac.HasAnimation("idle_loop")) return;
            var monitor = smi.kpid.gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor == null || monitor.electrobank == null || monitor.electrobank.Charge <= 0f) return;
            // The service bay is a waiting hover, not ECO suspension graphics.
            // Keep the actual native idle loop moving; the authorized service
            // proxy accepts a looping or paused native idle source.
            if (entry.ServiceSlot && !entry.GraceEco && entry.Target == BayCell(entry.Station, true) &&
                entry.Station.GetComponent<Building>()?.Def?.WidthInCells == 6)
            {
                if (entry.EcoRestPoseApplied) ClearRestPose(smi, entry);
                if (smi.kac.GetCurrentAnim()?.name != "idle_loop" || smi.kac.GetMode() != KAnim.PlayMode.Loop)
                    smi.kac.Play("idle_loop", KAnim.PlayMode.Loop);
                entry.RestPoseApplied = false; // no paused pose owned by RDS
                if (!entry.ServiceWaitVisualReported && GlobalOptions.Current.VerboseDiagnostics)
                {
                    entry.ServiceWaitVisualReported = true;
                    Debug.Log("[RobotDockingStation] R4MaintenanceFlydo waiting robot=" +
                        smi.kpid.gameObject.GetInstanceID() + " clip=idle_loop mode=Loop");
                }
                return;
            }
            if (!(entry.EcoRestPoseApplied && smi.kac.GetMode() == KAnim.PlayMode.Paused &&
                smi.kac.GetCurrentAnim()?.name == "battery_change_dead"))
                smi.kac.Play("idle_loop", KAnim.PlayMode.Paused);
            if (!TryApplyEcoRestPose(smi, entry))
            {
                CancelEcoLoop(entry);
                entry.EcoRestPoseApplied = false;
                if (smi.kac.GetCurrentAnim()?.name != "idle_loop" || smi.kac.GetMode() != KAnim.PlayMode.Paused)
                    smi.kac.Play("idle_loop", KAnim.PlayMode.Paused);
            }
            if (!entry.RestPoseApplied && GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FlydoVisual parked pose robot=" + smi.kpid.gameObject.GetInstanceID() +
                    " clip=" + (entry.EcoRestPoseApplied ? "battery_change_dead" : "idle_loop") + " mode=Paused");
            entry.RestPoseApplied = true;
        }

        private static void ClearRestPose(IdleStates.Instance smi, Entry entry)
        {
            bool eco = entry.EcoRestPoseApplied;
            entry.ServiceWaitVisualReported = false;
            CancelEcoLoop(entry);
            entry.EcoLoopPhase = 0;
            entry.EcoLoopClipFrames = 0;
            entry.EcoLoopReported = false;
            entry.EcoLoopUnavailable = false;
            entry.EcoRestPoseApplied = false;
            entry.EcoRestPoseFailed = false;
            if (!entry.RestPoseApplied && !eco) return;
            entry.RestPoseApplied = false;
            // Only release our exact paused clip. If another subsystem selected
            // a new animation or the entity died, the native owner keeps it.
            if (Eligible(smi) && smi.kac != null && smi.kac.GetMode() == KAnim.PlayMode.Paused &&
                smi.kac.GetCurrentAnim()?.name == (eco ? "battery_change_dead" : "idle_loop"))
            {
                smi.kac.Play("idle_loop", KAnim.PlayMode.Loop);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] FlydoVisual released pose robot=" + smi.kpid.gameObject.GetInstanceID() +
                        (eco ? " R4EcoFlydo direct" : ""));
            }
        }

        private static void ClearDockVisual(IdleStates.Instance smi, Entry entry)
        {
            try
            {
                if (entry.Station != null && entry.Robot != null)
                    entry.Station.GetComponent<MaintenanceVisual>()?.EndFor(entry.Robot);
            }
            finally
            {
                try { ClearRestPose(smi, entry); }
                finally
                {
                    if (entry.VisualOffsetApplied)
                    {
                        entry.VisualOffsetApplied = false;
                        if (smi.kac != null) smi.kac.Offset -= entry.AppliedVisualOffset;
                    }
                }
            }
        }

        internal static void ClearDockVisual(IdleStates.Instance smi)
        {
            if (!ReferenceEquals(smi, null) && Entries.TryGetValue(smi, out Entry entry)) ClearDockVisual(smi, entry);
        }

        private static readonly System.Reflection.MethodInfo GoMoveMethod =
            AccessTools.Method(typeof(IdleStates), "GoMove", new[] { typeof(IdleStates.Instance) });
        private static bool reportedMoveError;

        // Called from the robot simulation tick, outside the state Enter callbacks.
        // Reuse the vanilla transition so leaving loop cancels its scheduled IdleMove.
        internal static void DispatchMaintenance(GameObject robot)
        {
            if (robot == null || !ByRobot.TryGetValue(robot, out IdleStates.Instance smi) ||
                !Eligible(smi) || !smi.kpid.HasTag(GameTags.Idle) ||
                smi.kpid.HasTag(GameTags.Creatures.Submerged) || smi.kpid.HasTag(GameTags.Creatures.Die) ||
                smi.kpid.HasTag(GameTags.Dead) || !Entries.TryGetValue(smi, out Entry entry) ||
                !entry.InIdleLoop || GoMoveMethod == null) return;
            var maintenance = robot.GetComponent<BoosterInstallation>();
            if (maintenance == null || !maintenance.DockReturnRequested) return;
            bool held = IsPowerHeld(maintenance);
            if (!held && (maintenance.ServiceFinalizing ? IsParkedForService(robot) : maintenance.MaintenanceRequested ? IsParkedAtService(robot, maintenance.RepairReservation?.RepairDock) : IsParked(smi))) return;
            if (!HasReturnDock(maintenance)) return;
            if (!TryGetTarget(smi, out int target) || Grid.PosToCell(smi.navigator) == target) return;
            try
            {
                GoMoveMethod.Invoke(null, new object[] { smi });
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Maintenance immediate dispatch robot=" + robot.GetInstanceID() + " cell=" + target);
            }
            catch (System.Exception ex)
            {
                if (!reportedMoveError)
                {
                    reportedMoveError = true;
                    Debug.LogWarning("[RobotDockingStation] Maintenance dispatch fallback: " + ex);
                }
            }
        }

        internal static void ReleaseRobot(GameObject robot)
        {
            // A destroyed Unity object is still a valid managed dictionary key.
            if (ReferenceEquals(robot, null) || !ByRobot.TryGetValue(robot, out var idle)) return;
            Release(idle);
            // Also discard a stale reverse key if its entry was already absent.
            if (ByRobot.TryGetValue(robot, out var current) && ReferenceEquals(current, idle) &&
                (ReferenceEquals(idle, null) || !Entries.ContainsKey(idle)))
                ByRobot.Remove(robot);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] ParkingLifecycle robot release indexed=" + ByRobot.ContainsKey(robot));
        }

        private static void ReleaseVisualSafely(IdleStates.Instance smi, Entry entry)
        {
            try { ClearDockVisual(smi, entry); }
            catch (System.Exception error)
            {
                // A disappearing visual must never retain a parking index or
                // scheduled callback. Preserve the diagnostic for real errors.
                CancelEcoLoop(entry);
                Debug.LogWarning("[RobotDockingStation] ParkingLifecycle visual cleanup fallback: " + error);
            }
        }

        internal static void Release(IdleStates.Instance smi)
        {
            if (ReferenceEquals(smi, null) || !Entries.TryGetValue(smi, out Entry entry)) return;
            // Detach logical ownership first, making repeated/native reentrant
            // calls harmless even if visual cleanup fails.
            Entries.Remove(smi);
            if (!ReferenceEquals(entry.Robot, null) &&
                ByRobot.TryGetValue(entry.Robot, out var current) && ReferenceEquals(current, smi))
                ByRobot.Remove(entry.Robot);
            if (!ReferenceEquals(entry.Station, null)) entry.Station.Reservations.Remove(smi);
            ReleaseVisualSafely(smi, entry);
        }

        internal static void ForgetStation(DockingStation station)
        {
            if (ReferenceEquals(station, null)) return;
            // Only on destruction, not a simulation loop. Snapshot before
            // releasing visuals, which may invoke native state callbacks.
            var affected = new List<IdleStates.Instance>();
            foreach (var pair in Entries)
                if (ReferenceEquals(pair.Value.Station, station)) affected.Add(pair.Key);
            foreach (var idle in affected)
            {
                if (!Entries.TryGetValue(idle, out var entry) || !ReferenceEquals(entry.Station, station)) continue;
                station.Reservations.Remove(idle);
                ReleaseVisualSafely(idle, entry);
                // Never detach a replacement entry or a new dock assigned by
                // a synchronous callback. Keep the original idle timer.
                if (!Entries.TryGetValue(idle, out var current) || !ReferenceEquals(current, entry) ||
                    !ReferenceEquals(entry.Station, station)) continue;
                entry.Station = null;
                entry.Target = Grid.InvalidCell;
                entry.ServiceSlot = entry.GraceEco = false;
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] ParkingLifecycle dock cleanup affected=" + affected.Count);
        }

        // Only the current idle instance and its matching dock entry own a slot.
        private static bool LiveReservation(DockingStation station, IdleStates.Instance idle)
        {
            return Eligible(idle) && idle.kpid.HasTag(GameTags.Idle) &&
                Entries.TryGetValue(idle, out var entry) && entry.Station == station &&
                ByRobot.TryGetValue(idle.kpid.gameObject, out var current) && current == idle;
        }

        private static int BayCell(DockingStation station, bool service)
        {
            var building = station.GetComponent<Building>();
            return building != null && building.Def != null && building.Def.WidthInCells == 6
                ? Grid.OffsetCell(station.Target, service ? 1 : -1, -1)
                : station.Target;
        }

        private static bool Usable(DockingStation station, int cell)
        {
            return Grid.IsValidCell(cell) && Grid.IsValidCell(station.Cell) &&
                Grid.WorldIdx[cell] == Grid.WorldIdx[station.Cell] &&
                !Grid.IsSolidCell(cell) && !Grid.IsNavigatableLiquid(cell);
        }

        // One physical service cell, independent of the collective ECO capacity.
        internal static bool ServiceBayAvailable(DockingStation station, GameObject robot)
        {
            if (station == null) return false;
            var service = station.BoosterService;
            if (service != null && service.HasDifferentRecipient(robot)) return false;
            int cell = BayCell(station, true);
            if (cell == BayCell(station, false)) return true; // legacy single-cell geometry
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ServiceBayScan);
            foreach (var idle in station.Reservations)
            {
                if (!LiveReservation(station, idle) || idle.kpid.gameObject == robot) continue;
                if (Entries[idle].Target == cell || Grid.PosToCell(idle.navigator) == cell)
                    return false;
            }
            return true;
        }

        // Used ONLY after a dock has armed a grace period at real service
        // arrival. Movement may tear down/recreate the native idle entry;
        // retain the exclusive dock recipient, but never accept remote travel.
        internal static bool IsLocalBayTransfer(GameObject robot, DockingStation station)
        {
            if (robot == null || station == null || robot.GetMyWorldId() != station.gameObject.GetMyWorldId()) return false;
            var identity = robot.GetComponent<KPrefabID>();
            var nav = robot.GetComponent<Navigator>();
            if (identity == null || nav == null ||
                identity.HasTag(GameTags.Dead) || identity.HasTag(GameTags.Creatures.Die) ||
                identity.HasTag(GameTags.Stored) || identity.HasTag(GameTags.Robots.Behaviours.NoElectroBank)) return false;
            int eco = BayCell(station, false), service = BayCell(station, true);
            int current = Grid.PosToCell(nav);
            if (!Usable(station, current)) return false;
            if (current == eco || current == service) return true;
            if (eco == service) return false; // legacy single-cell geometry
            int middle = Grid.OffsetCell(eco, 1, 0);
            // Native Hover navigation can descend one row before moving
            // horizontally between the bays. Keep the armed lease only in
            // this six-cell envelope, not anywhere in the building/world.
            return current == middle || current == Grid.CellBelow(eco) ||
                current == Grid.CellBelow(middle) || current == Grid.CellBelow(service);
        }

        internal static bool CanReachServiceCell(GameObject robot, DockingStation station)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.LocalServiceReach);
            if (robot == null || station == null || !IsLocalBayTransfer(robot, station)) return false;
            var nav = robot.GetComponent<Navigator>();
            int cell = BayCell(station, true);
            return nav != null && Usable(station, cell) &&
                (Grid.PosToCell(nav) == cell || (nav.GetNavigationCost(cell, SameCell) >= 0 && nav.CanReach(cell)));
        }

        internal static string DescribeGracePosition(GameObject robot, DockingStation station)
        {
            if (robot == null || station == null) return "positionUnavailable=true";
            var nav = robot.GetComponent<Navigator>();
            bool observed = ByRobot.TryGetValue(robot, out var idle);
            int current = nav == null ? Grid.InvalidCell : Grid.PosToCell(nav);
            return " cell=" + current +
                " ecoCell=" + BayCell(station, false) + " serviceCell=" + BayCell(station, true) +
                " gridWidth=" + Grid.WidthInCells + " usable=" + Usable(station, current) +
                " idleTag=" + robot.HasTag(GameTags.Idle) + " idleObserved=" + observed +
                " local=" + IsLocalBayTransfer(robot, station);
        }

        private static bool CanMoveToEcoLocally(IdleStates.Instance idle, DockingStation station)
        {
            int eco = BayCell(station, false), service = BayCell(station, true);
            return (eco == service || Usable(station, Grid.OffsetCell(eco, 1, 0))) &&
                Reachable(idle, station, false, out _);
        }

        internal static bool IsWaitingAtEco(GameObject robot)
        {
            return robot != null && ByRobot.TryGetValue(robot, out var idle) && IsParked(idle) &&
                Entries.TryGetValue(idle, out var entry) && entry.Station.HasMaintenancePower &&
                BayCell(entry.Station, false) != BayCell(entry.Station, true) &&
                entry.Target == BayCell(entry.Station, false);
        }

        internal static bool NeedsGraceMove(BoosterInstallation robot)
        {
            if (!IsPowerHeld(robot) || !ByRobot.TryGetValue(robot.gameObject, out var idle)) return false;
            var service = robot.RepairReservation;
            var station = service.RepairDock;
            return station != null && service.GraceActiveFor(robot) &&
                Grid.PosToCell(idle.navigator) != BayCell(station, false) &&
                CanMoveToEcoLocally(idle, station);
        }

        private static bool Reachable(IdleStates.Instance smi, DockingStation station, bool service, out int cost)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.Reachable);
            cost = -1;
            if (station == null || station.gameObject.GetMyWorldId() != smi.kpid.gameObject.GetMyWorldId()) return false;
            int target = BayCell(station, service);
            if (!Usable(station, target)) return false;
            cost = smi.navigator.GetNavigationCost(target, SameCell);
            return cost >= 0 && smi.navigator.CanReach(target);
        }

        internal static bool HasReachableDock(GameObject robot, bool requirePower = false, bool requireSpace = false)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ReachableDock);
            var nav = robot.GetComponent<Navigator>();
            if (nav == null) return false;
            ByRobot.TryGetValue(robot, out var ownIdle);
            foreach (var station in DockingStation.All)
            {
                if (station == null || (requirePower && !station.HasMaintenancePower) || station.gameObject.GetMyWorldId() != robot.GetMyWorldId()) continue;
                bool freeService = requirePower && ServiceBayAvailable(station, robot);
                if (requireSpace && !freeService && !HasEcoSpace(station, ownIdle)) continue;
                int cell = BayCell(station, requirePower);
                if (!Usable(station, cell) ||
                    nav.GetNavigationCost(cell, SameCell) < 0 || !nav.CanReach(cell)) continue;
                if (requirePower && !freeService)
                {
                    int waiting = BayCell(station, false);
                    if (!Usable(station, waiting) || nav.GetNavigationCost(waiting, SameCell) < 0 ||
                        !nav.CanReach(waiting)) continue;
                }
                return true;
            }
            return false;
        }

        internal static bool CanReachRepairDock(BoosterInstallation robot, DockingStation station)
        {
            return robot != null && RepairDockCost(robot, station, robot.GetComponent<Navigator>()) >= 0;
        }
        private static int RepairDockCost(BoosterInstallation robot, DockingStation station, Navigator nav)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.RepairDockCost);
            if (robot == null || !robot.Alive || station == null || !station.HasMaintenancePower || station.gameObject.GetMyWorldId() != robot.gameObject.GetMyWorldId()) return -1;
            if (robot.gameObject.HasTag(GameTags.Stored) || robot.gameObject.HasTag(GameTags.Robots.Behaviours.NoElectroBank)) return -1;
            int cell = BayCell(station, true);
            if (nav == null || !ServiceBayAvailable(station, robot.gameObject) || !Usable(station, cell)) return -1;
            int cost = nav.GetNavigationCost(cell, SameCell);
            return cost >= 0 && nav.CanReach(cell) ? cost : -1;
        }
        // Runtime-only pending requests, separated by world. Existing robot ticks
        // update membership; only a free powered dock tick attempts native path costs.
        private sealed class PendingEntry
        {
            internal int World;
            internal LinkedListNode<BoosterInstallation> Node;
        }
        private static readonly Dictionary<int, LinkedList<BoosterInstallation>> PendingByWorld =
            new Dictionary<int, LinkedList<BoosterInstallation>>();
        private static readonly Dictionary<BoosterInstallation, PendingEntry> PendingByRobot =
            new Dictionary<BoosterInstallation, PendingEntry>();

        // The old native scheduler has already been destroyed on normal teardown.
        // A fallback may encounter old handles in a NEW scheduler: never clear
        // that scheduler with an old handle. Invalidate captured callbacks instead.
        private static void ForgetEcoLoop(Entry entry)
        {
            entry.EcoLoopGeneration++;
            entry.EcoLoopHandle = default(SchedulerHandle);
            entry.EcoLoopCallback = null;
        }

        internal static int ForgetSession(bool all)
        {
            int removed = 0;
            if (all)
            {
                foreach (var entry in Entries.Values) ForgetEcoLoop(entry);
                removed = Entries.Count + ByRobot.Count + PendingByRobot.Count + PendingByWorld.Count;
                Entries.Clear();
                ByRobot.Clear();
                PendingByRobot.Clear();
                PendingByWorld.Clear();
                return removed;
            }

            // Save spawn order varies: keep any new, still-live robot and its queue.
            var expired = new List<IdleStates.Instance>();
            foreach (var pair in Entries)
                if (pair.Value.Robot == null) expired.Add(pair.Key);
            foreach (var idle in expired)
            {
                var entry = Entries[idle];
                ForgetEcoLoop(entry);
                if (!ReferenceEquals(entry.Station, null))
                    entry.Station.Reservations.Remove(idle);
                Entries.Remove(idle);
                removed++;
            }
            removed += SessionRegistry.ForgetKeys(ByRobot, false);

            var expiredRequests = new List<BoosterInstallation>();
            foreach (var robot in PendingByRobot.Keys)
                if (robot == null) expiredRequests.Add(robot);
            foreach (var robot in expiredRequests) RemovePendingMaintenance(robot);
            removed += expiredRequests.Count;

            // Repair orphaned destroyed nodes as well, without touching live FIFO order.
            var emptyWorlds = new List<int>();
            foreach (var pair in PendingByWorld)
            {
                var node = pair.Value.First;
                while (node != null)
                {
                    var next = node.Next;
                    if (node.Value == null) { pair.Value.Remove(node); removed++; }
                    node = next;
                }
                if (pair.Value.Count == 0) emptyWorlds.Add(pair.Key);
            }
            foreach (int world in emptyWorlds) PendingByWorld.Remove(world);
            return removed + emptyWorlds.Count;
        }

        internal static void AppendLifecycle(System.Text.StringBuilder output)
        {
            LifecycleProbe.AppendRegistry(output, "parking_robot_keys", ByRobot.Keys);
            LifecycleProbe.AppendRegistry(output, "maintenance_pending_keys", PendingByRobot.Keys);
            int missing = 0, mismatch = 0, loopHandles = 0, loopCallbacks = 0, queueNodes = 0;
            foreach (var pair in Entries)
            {
                var entry = pair.Value;
                if (entry.Robot == null) missing++;
                else if (!ByRobot.TryGetValue(entry.Robot, out var idle) || !ReferenceEquals(idle, pair.Key)) mismatch++;
                if (entry.EcoLoopHandle.IsValid) loopHandles++;
                if (entry.EcoLoopCallback != null) loopCallbacks++;
            }
            foreach (var queue in PendingByWorld.Values) queueNodes += queue.Count;
            output.Append(" parking_entries=").Append(Entries.Count)
                .Append(" parking_entries_missing=").Append(missing)
                .Append(" parking_entries_mismatch=").Append(mismatch)
                .Append(" eco_loop_handles=").Append(loopHandles)
                .Append(" eco_loop_callbacks=").Append(loopCallbacks)
                .Append(" maintenance_world_queues=").Append(PendingByWorld.Count)
                .Append(" maintenance_queue_nodes=").Append(queueNodes);
        }

        private static void RemoveEmptyWorldQueue(int world, LinkedList<BoosterInstallation> list)
        {
            if (list != null && list.Count == 0 &&
                PendingByWorld.TryGetValue(world, out var current) && ReferenceEquals(current, list))
                PendingByWorld.Remove(world);
        }

        internal static void RemovePendingMaintenance(BoosterInstallation robot)
        {
            // Literal null is not a dictionary key, but Unity fake-null is.
            if (ReferenceEquals(robot, null) || !PendingByRobot.TryGetValue(robot, out var pending)) return;
            PendingByRobot.Remove(robot);
            var list = pending.Node?.List;
            if (list != null) list.Remove(pending.Node);
            if (list == null) PendingByWorld.TryGetValue(pending.World, out list);
            RemoveEmptyWorldQueue(pending.World, list);
        }

        private static void DiscardPendingHead(int world, LinkedList<BoosterInstallation> list,
            LinkedListNode<BoosterInstallation> head)
        {
            var robot = head.Value;
            if (!ReferenceEquals(robot, null) && PendingByRobot.TryGetValue(robot, out var pending) &&
                ReferenceEquals(pending.Node, head))
                RemovePendingMaintenance(robot);
            // Missing reverse entry, literal null or superseded node: remove
            // only this head, preserving any newer request for that robot.
            if (ReferenceEquals(head.List, list)) list.Remove(head);
            RemoveEmptyWorldQueue(world, list);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] ParkingLifecycle discarded stale maintenance head world=" + world);
        }

        internal static void UpdatePendingMaintenance(BoosterInstallation robot)
        {
            if (robot.RepairReservation != null || !robot.CanQueueMaintenance)
            { RemovePendingMaintenance(robot); return; }
            int world = robot.gameObject.GetMyWorldId();
            if (PendingByRobot.TryGetValue(robot, out var old))
            {
                if (old.World == world) return;
                RemovePendingMaintenance(robot);
            }
            if (!PendingByWorld.TryGetValue(world, out var list))
                PendingByWorld[world] = list = new LinkedList<BoosterInstallation>();
            PendingByRobot[robot] = new PendingEntry { World = world, Node = list.AddLast(robot) };
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] MaintenanceQueue pending robot=" + robot.gameObject.GetInstanceID() +
                    " world=" + world + " count=" + list.Count);
        }

        internal static void TryServePending(DockingStation availableDock)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ServePending);
            int world = availableDock.gameObject.GetMyWorldId();
            if (!PendingByWorld.TryGetValue(world, out var list) || list.First == null ||
                availableDock.BoosterService == null || !availableDock.BoosterService.CanReserveRepair) return;
            var head = list.First;
            var robot = head.Value;
            if (robot == null || !PendingByRobot.TryGetValue(robot, out var pending) ||
                pending.World != world || !ReferenceEquals(pending.Node, head) ||
                !robot.CanQueueMaintenance || robot.RepairReservation != null ||
                robot.gameObject.GetMyWorldId() != world)
            { DiscardPendingHead(world, list, head); return; }

            var nav = robot.GetComponent<Navigator>();
            DockBoosterStorage best = null;
            int bestCost = int.MaxValue;
            if (nav != null)
                foreach (var station in DockingStation.All)
                {
                    if (station == null || station.gameObject.GetMyWorldId() != world) continue;
                    var service = station.BoosterService;
                    if (service == null || !service.CanReserveRepair) continue;
                    int cost = RepairDockCost(robot, station, nav);
                    if (cost < 0 || cost >= bestCost) continue;
                    best = service;
                    bestCost = cost;
                }
            if (best != null && best.ReserveRepair(robot))
            {
                RemovePendingMaintenance(robot);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] MaintenanceQueue reserved robot=" + robot.gameObject.GetInstanceID() +
                        " dock=" + best.RepairDock.gameObject.GetInstanceID() + " cost=" + bestCost);
                return;
            }
            // A blocked head cannot monopolize every accessible bay. Inspect at
            // most one candidate on this dock's existing tick; retry later.
            if (list.Count > 1 && ReferenceEquals(list.First, head))
            {
                list.RemoveFirst();
                list.AddLast(head);
            }
        }

        // Existing ECO members retain their lease. A service recipient, even
        // during local blackout transfer, does not occupy an ordinary ECO slot.
        private static bool HasEcoSpace(DockingStation station, IdleStates.Instance ownIdle)
        {
            if (ownIdle != null && station.Reservations.Contains(ownIdle) &&
                LiveReservation(station, ownIdle) && !Entries[ownIdle].ServiceSlot) return true;
            if (station.Reservations.Count < Capacity) return true;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EcoSpaceScan);
            int count = 0;
            foreach (var idle in station.Reservations)
                if (LiveReservation(station, idle) && !Entries[idle].ServiceSlot && ++count >= Capacity)
                    return false;
            return true;
        }

        private static int AssignBay(IdleStates.Instance smi, Entry entry, DockingStation station,
            bool service, bool graceEco = false)
        {
            int cell = BayCell(station, service);
            bool serviceSlot = service || graceEco;
            bool changed = entry.Station != station || entry.Target != cell ||
                entry.ServiceSlot != serviceSlot || entry.GraceEco != graceEco;
            if (changed && entry.EcoRestPoseApplied) ClearRestPose(smi, entry);
            if (entry.Station != station)
            {
                if (entry.Station != null) entry.Station.Reservations.Remove(smi);
                entry.Station = station;
            }
            station.Reservations.Add(smi);
            entry.Target = cell;
            entry.ServiceSlot = serviceSlot;
            entry.GraceEco = graceEco;
            if (changed && GlobalOptions.Current.VerboseDiagnostics)
            {
                int eco = 0, serviceLeases = 0;
                foreach (var idle in station.Reservations)
                {
                    if (!LiveReservation(station, idle)) continue;
                    var other = Entries[idle];
                    // Expired grace remains a non-parking token until its native
                    // idle route releases/converts it; don't count it as active.
                    if (other.ServiceSlot)
                    {
                        if (!other.GraceEco || (station.BoosterService != null &&
                            station.BoosterService.OwnsGraceEco(idle.kpid.gameObject))) serviceLeases++;
                    }
                    else eco++;
                }
                Debug.Log("[RobotDockingStation] DockBayRoute dock=" + station.gameObject.GetInstanceID() +
                    " robot=" + smi.kpid.gameObject.GetInstanceID() + " bay=" + (service ? "service" : "ECO") +
                    " from=" + Grid.PosToCell(smi.navigator) + " to=" + cell +
                    " lease=" + (graceEco ? "service-grace" : service ? "service" : "ECO") +
                    " ecoReserved=" + eco + "/" + Capacity + " serviceReserved=" + serviceLeases + "/1");
            }
            return cell;
        }

        internal static bool TryGetTarget(IdleStates.Instance smi, out int target)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.DockTarget);
            target = Grid.InvalidCell;
            if (!Eligible(smi)) { Release(smi); return false; }
            Observe(smi);
            if (!Eligible(smi) || !Entries.TryGetValue(smi, out var entry) ||
                !ByRobot.TryGetValue(smi.kpid.gameObject, out var currentIdle) || !ReferenceEquals(currentIdle, smi)) return false;
            var maintenance = smi.kpid.GetComponent<BoosterInstallation>();
            if (IsPowerHeld(maintenance))
            {
                // Before the outage is reconciled, stay on the service cell.
                // During the armed 30s grace, move locally via native navigation.
                var reserved = maintenance.RepairReservation;
                var station = reserved.RepairDock;
                if (station == null) return false;
                bool eco = reserved.GraceActiveFor(maintenance) &&
                    (Grid.PosToCell(smi.navigator) == BayCell(station, false) || CanMoveToEcoLocally(smi, station));
                // Reattach the physical idle entry to the exact reserved dock
                // if the native chore restarted during the local transition.
                target = AssignBay(smi, entry, station, !eco, eco);
                return true;
            }
            bool service = maintenance != null && maintenance.MaintenanceRequested && maintenance.DockReturnRequested;
            if (service && maintenance.ServiceFinalizing)
            {
                if (!entry.ServiceSlot || entry.Station == null || !IsParkedForService(maintenance.gameObject)) return false;
                target = entry.Target;
                return true;
            }
            if (service)
            {
                var reserved = maintenance.RepairReservation;
                var station = reserved != null ? reserved.RepairDock : null;
                if (station == null || !CanReachRepairDock(maintenance, station)) return false;
                target = AssignBay(smi, entry, station, true);
                return true;
            }
            var current = entry.Station;
            bool currentLive = current != null && current.Reservations.Contains(smi) && LiveReservation(current, smi);
            if (currentLive && HasEcoSpace(current, smi) && Reachable(smi, current, false, out _))
            { target = AssignBay(smi, entry, current, false); return true; }
            if (current != null)
            {
                current.Reservations.Remove(smi);
                entry.Station = null;
                entry.Target = Grid.InvalidCell;
                entry.ServiceSlot = entry.GraceEco = false;
            }
            if (!(maintenance != null && maintenance.HibernationRequested) && Time.time - entry.Start < Delay) return false;
            var ordinary = FindTarget(smi);
            if (ordinary == null) return false;
            target = AssignBay(smi, entry, ordinary, false);
            return true;
        }

        private static DockingStation FindTarget(IdleStates.Instance smi)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.FindDock);
            DockingStation best = null;
            int bestCost = int.MaxValue;
            foreach (var station in DockingStation.All)
            {
                if (station == null || station.gameObject.GetMyWorldId() != smi.kpid.gameObject.GetMyWorldId()) continue;
                using (PerformanceProbe.Begin(PerfMetric.DockReservationPrune))
                    station.Reservations.RemoveWhere(r => !LiveReservation(station, r));
                if (!HasEcoSpace(station, smi)) continue;
                if (!Reachable(smi, station, false, out int cost) || cost >= bestCost) continue;
                best = station;
                bestCost = cost;
            }
            return best;
        }

    }

    [HarmonyPatch(typeof(IdleStates), "PlayIdle")]
    internal static class ObserveIdle
    {
        private static void Postfix(IdleStates.Instance smi) => Parking.EnterIdleLoop(smi);
    }

    [HarmonyPatch(typeof(IdleStates), "StopNavigator")]
    internal static class LeaveIdle
    {
        private static void Postfix(IdleStates.Instance smi) => Parking.Release(smi);
    }

    [HarmonyPatch(typeof(IdleStates), "MoveToNewCell")]
    internal static class IdleDestination
    {
        private static bool Prefix(IdleStates.Instance smi, out bool __state)
        {
            __state = false;
            if (smi != null && smi.kpid != null) smi.kpid.GetComponent<TileEscape>()?.Request();
            Parking.EnterIdleMove(smi);
            if (!Parking.TryGetTarget(smi, out int target))
            {
                Parking.ClearDockVisual(smi);
                return true;
            }
            if (Grid.PosToCell(smi.navigator) != target)
            {
                Parking.ClearDockVisual(smi);
                smi.navigator.GoTo(target);
                return false;
            }
            // Reuse the vanilla stationary-idle branch, without permanently changing tags.
            if (!smi.kpid.HasTag(GameTags.StationaryIdling))
            {
                smi.kpid.AddTag(GameTags.StationaryIdling);
                __state = true;
            }
            return true;
        }
        private static void Postfix(IdleStates.Instance smi, bool __state)
        {
            if (__state && smi.kpid != null) smi.kpid.RemoveTag(GameTags.StationaryIdling);
        }
    }
}

namespace RobotDockingStation
{
    [HarmonyPatch(typeof(ChoreConsumer), "ChooseChore")]
    internal static class MaintenanceChoreSelection
    {
        private static void Prefix(ChoreConsumer __instance, List<Chore.Precondition.Context> succeeded_contexts)
        {
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null || !robot.DockReturnRequested) return;
            // A dismantle request must hold an already parked robot even during a blackout.
            if (!Parking.HasReturnDock(robot) && !(robot.DismantleRequested && Parking.IsParked(robot.gameObject))) return;
            var go = robot.gameObject;
            if (go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) ||
                go.HasTag(GameTags.Creatures.Submerged) || go.HasTag(GameTags.Creatures.Die)) return;
            var driver = go.GetComponent<ChoreDriver>();
            if (driver == null) return;
            var current = driver.GetCurrentChore();
            // ChooseChore only chooses a candidate; it does not cancel the current job.
            // Filter even during work so the next ordinary job cannot win at the boundary.
            var types = Db.Get().ChoreTypes;
            int removed = succeeded_contexts.RemoveAll(c => c.chore != null &&
                c.chore != current && c.chore.choreType != types.Idle &&
                c.masterPriority.priority_class != PriorityScreen.PriorityClass.idle &&
                c.chore.choreType != types.Die);
            if (removed > 0) robot.ReportMaintenanceFilter(removed);
        }
    }

    [HarmonyPatch(typeof(IdleStates), "GetIdleTime")]
    internal static class MaintenanceIdleDelay
    {
        private static void Postfix(IdleStates.Instance smi, ref float __result)
        {
            if (!Parking.Eligible(smi)) return;
            var robot = smi.kpid.GetComponent<BoosterInstallation>();
            if (robot != null && Parking.NeedsGraceMove(robot)) { __result = 0.5f; return; }
            if (robot != null && robot.DockReturnRequested && !Parking.IsPowerHeld(robot) &&
                !(robot.ServiceFinalizing ? Parking.IsParkedForService(robot.gameObject) : robot.MaintenanceRequested ? Parking.IsParkedAtService(robot.gameObject, robot.RepairReservation?.RepairDock) : Parking.IsParked(smi)) &&
                Parking.HasReturnDock(robot)) __result = 0.5f;
        }
    }
}

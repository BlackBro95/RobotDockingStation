using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Transient per-patient state; native suffocation and medical chores remain alive.
    internal sealed class EvacuationPatient : KMonoBehaviour
    {
        internal ResuscitateSuffocatedChore Native;
        internal EvacuateSuffocatedChore Task;
        internal bool Active;
        private int died = -1, recovered = -1;
        private bool cancelling;
        internal void Watch()
        {
            if (died == -1) died = gameObject.Subscribe((int)GameHashes.Died, _ => CancelTask("patient died"));
            if (recovered == -1) recovered = gameObject.Subscribe((int)GameHashes.IncapacitationRecovery, _ => CancelTask("patient recovered"));
        }
        internal void CancelTask(string reason)
        {
            if (cancelling) return;
            var task = Task;
            cancelling = true;
            try
            {
                if (task != null && !task.isComplete && !task.Ending) task.Cancel(reason);
            }
            finally
            {
                if (ReferenceEquals(Task, task)) { Task = null; Active = false; }
                cancelling = false;
            }
        }
        protected override void OnCleanUp()
        {
            try { CancelTask("patient cleanup"); }
            finally
            {
                Native = null;
                try
                {
                    gameObject.Unsubscribe(ref died);
                    gameObject.Unsubscribe(ref recovered);
                }
                finally { base.OnCleanUp(); }
            }
        }
    }

    // Do not change NoRobots, oxygen lookup, human animations, or medical success.
    [HarmonyPatch(typeof(ResuscitateSuffocatedChore), MethodType.Constructor,
        new[] { typeof(IStateMachineTarget), typeof(GameObject) })]
    internal static class EvacuationNativeReservation
    {
        private static readonly Chore.Precondition NotEvacuating = new Chore.Precondition
        {
            id = "RDSNotBeingEvacuated", description = "Patient is being evacuated", canExecuteOnAnyThread = false,
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                var record = (EvacuationPatient)data;
                return !record.Active || context.chore.InProgress();
            }
        };
        private static void Postfix(ResuscitateSuffocatedChore __instance, GameObject __1)
        {
            if (__1 == null) return;
            var record = __1.AddOrGet<EvacuationPatient>();
            if (record.Native != null && !ReferenceEquals(record.Native, __instance))
                record.CancelTask("native suffocation chore replaced");
            record.Native = __instance;
            record.Watch();
            var notEvacuatingText = NotEvacuating;
            notEvacuatingText.description = RdsLocalization.Get("rescue.requirement.patient_evacuating", "Patient is being evacuated");
            __instance.AddPrecondition(notEvacuatingText, record);
        }
    }

    // Native medical task completion/cancellation invalidates only its own evacuation.
    [HarmonyPatch(typeof(ResuscitateSuffocatedChore), "End")]
    internal static class EvacuationNativeEnd
    {
        private static void Postfix(ResuscitateSuffocatedChore __instance)
        {
            var patient = __instance.gameObject;
            var record = patient == null ? null : patient.GetComponent<EvacuationPatient>();
            if (record == null || !ReferenceEquals(record.Native, __instance)) return;
            record.Native = null;
            record.CancelTask("native suffocation chore ended");
        }
    }

    // Separate global chore, based on native RescueIncapacitatedChore's approach,
    // pickup, storage, navigation and place. Never enters any human medical state.
    public sealed class EvacuateSuffocatedChore : Chore<EvacuateSuffocatedChore.StatesInstance>
    {
        public class StatesInstance : GameStateMachine<States, StatesInstance, EvacuateSuffocatedChore, object>.GameInstance
        {
            public StatesInstance(EvacuateSuffocatedChore master) : base(master) { }
        }
        public class States : GameStateMachine<States, StatesInstance, EvacuateSuffocatedChore>
        {
            public ApproachSubState<Chattable> approach;
            public ApproachSubState<IApproachable> delivering;
            public State pickup, plan, validate, place, reroute, failure, success;
            public TargetParameter rescuer, rescueTarget, deliverTarget;
            public override void InitializeStates(out BaseState default_state)
            {
                // These public fields are populated by the native state-machine initializer.
                // Verify the reflection contract before wiring transitions.
                if (approach == null || delivering == null || pickup == null || plan == null ||
                    validate == null || place == null || reroute == null || failure == null || success == null ||
                    rescuer == null || rescueTarget == null || deliverTarget == null)
                    throw new InvalidOperationException("RDS evacuation state machine: native initialization incomplete");
                default_state = approach;
                root.Update((smi, dt) =>
                {
                    if (!smi.master.PatientAlive() || !smi.master.RobotReady() ||
                        (smi.master.carrying && !smi.master.HasPatient()))
                        smi.GoTo(failure);
                });
                approach.InitializeStates(rescuer, rescueTarget, pickup, failure, Grid.DefaultOffset);
                // Native hospital rescue plays pickup on BOTH actors, then stores on exit.
                pickup.Target(rescuer).PlayAnim("pickup").Enter(smi =>
                {
                    var anim = smi.master.patient.GetComponent<KBatchedAnimController>();
                    if (anim != null) anim.Play("pickup");
                }).EventHandler(GameHashes.AnimQueueComplete, smi =>
                {
                    smi.master.pickupCompleted = true;
                    smi.GoTo(plan);
                }).Exit(smi =>
                {
                    if (smi.master.pickupCompleted) smi.master.PickUp();
                });
                // Plan only when entering this state; keep the reserved destination if valid.
                plan.Enter(smi =>
                {
                    if (smi.master.PrepareDelivery()) smi.GoTo(delivering); else smi.GoTo(failure);
                });
                delivering.InitializeStates(rescuer, deliverTarget, validate, reroute, Grid.DefaultOffset);
                reroute.Enter(smi =>
                {
                    if (smi.master.RetryDelivery()) smi.GoTo(plan); else smi.GoTo(failure);
                });
                validate.Enter(smi =>
                {
                    if (smi.master.CanDeliverHere()) smi.GoTo(place);
                    else if (smi.master.RetryDelivery()) smi.GoTo(plan);
                    else smi.GoTo(failure);
                });
                place.Target(rescuer).PlayAnim("place").EventHandler(GameHashes.AnimQueueComplete, smi =>
                {
                    if (smi.master.CanDeliverHere() && smi.master.Drop(true)) smi.GoTo(success);
                    else if (smi.master.RetryDelivery()) smi.GoTo(plan);
                    else smi.GoTo(failure);
                });
                failure.ReturnFailure();
                success.ReturnSuccess();
                if (DuplicantRescueDiagnostics.Enabled)
                    Debug.Log("[RobotDockingStation] DuplicantRescue evacuation state machine initialized fields=12");
            }
        }
        private readonly EvacuationPatient record;
        private readonly GameObject patient;
        internal GameObject Robot { get; }
        internal int Destination { get; private set; }
        private GameObject locator;
        private bool carrying, pickupCompleted, ended;
        internal bool Ending => ended;
        private static readonly ConditionalWeakTable<GameObject, EvacuateSuffocatedChore> Reservations =
            new ConditionalWeakTable<GameObject, EvacuateSuffocatedChore>();
        internal static bool ReservedForOther(GameObject robot, GameObject patient)
        {
            if (robot == null || !Reservations.TryGetValue(robot, out var task)) return false;
            if (task.ended || task.isComplete)
            { Reservations.Remove(robot); return false; }
            return task.patient != patient;
        }
        internal static void RobotUnavailable(GameObject robot, bool died)
        {
            if (ReferenceEquals(robot, null) || !Reservations.TryGetValue(robot, out var task)) return;
            // On actual death cancel immediately; on scene cleanup only forget the
            // reservation. Native storage/driver own destruction and save unloading.
            try
            {
                if (died && !task.ended && !task.isComplete) task.record.CancelTask("rescue robot died");
            }
            finally
            {
                if (Reservations.TryGetValue(robot, out var owner) && ReferenceEquals(owner, task)) Reservations.Remove(robot);
            }
        }
        private int retries;
        private readonly int plannedDeliveryCost;
        private readonly HashSet<int> rejectedDestinations = new HashSet<int>();

        private static readonly Chore.Precondition AssignedRobot = new Chore.Precondition
        {
            id = "RDSEvacuationAssignedRobot", description = "Assigned evacuation robot", canExecuteOnAnyThread = false,
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                var task = (EvacuateSuffocatedChore)data;
                if (task.ended || !ReferenceEquals(task.record.Task, task) ||
                    context.consumerState == null || !ReferenceEquals(context.consumerState.gameObject, task.Robot)) return false;
                if (task.InProgress()) return true;
                return task.CanStart();
            }
        };
        internal EvacuateSuffocatedChore(IStateMachineTarget master, EvacuationPatient record,
            EvacuationDestinationDiagnostics.Plan plan)
            : base(Db.Get().ChoreTypes.RescueIncapacitated, master, (ChoreProvider)null,
                  run_until_complete: false, (Action<Chore>)null, (Action<Chore>)null, (Action<Chore>)null,
                  PriorityScreen.PriorityClass.personalNeeds, 5, is_preemptable: false,
                  allow_in_context_menu: true, 0, add_to_daily_report: false, ReportManager.ReportType.WorkTime)
        {
            this.record = record; patient = record.gameObject; Robot = plan.Robot; Destination = plan.Cell; plannedDeliveryCost = plan.DeliveryCost;
            smi = new StatesInstance(this);
            runUntilComplete = true;
            var assignedRobotText = AssignedRobot;
            assignedRobotText.description = RdsLocalization.Get("rescue.requirement.evacuation_robot", "Assigned evacuation robot");
            AddPrecondition(assignedRobotText, this);
            Reservations.Add(Robot, this);
            Log("reserved destination=" + Destination);
        }
        private bool PatientAlive() => patient != null && !patient.HasTag(GameTags.Dead) &&
            patient.HasTag(GameTags.SuffocatingIncapacitated);
        private bool RobotReady()
        {
            if (Robot == null || Robot.HasTag(GameTags.Stored) || Robot.HasTag(GameTags.Robots.Behaviours.NoElectroBank) ||
                Robot.HasTag(GameTags.Creatures.Die)) return false;
            var installation = Robot.GetComponent<BoosterInstallation>();
            return installation != null && installation.Alive && installation.HasSkill(19) && !installation.DockReturnRequested &&
                !installation.DismantleRequested && EvacuationDestinationDiagnostics.AvailableCharge(Robot) > 0f;
        }
        private bool CanStart()
        {
            if (ended || !ReferenceEquals(record.Task, this) || ReservedForOther(Robot, patient) ||
                HospitalAirRescue.ReservedForOther(Robot, null) || RescueActivity.Active(Robot) ||
                !PatientAlive() || !RobotReady() || patient.HasTag(GameTags.Stored) || record.Active ||
                record.Native == null || record.Native.isComplete || record.Native.InProgress()) return false;
            var nav = Robot.GetComponent<Navigator>();
            if (nav == null || !Grid.IsValidCell(Destination) || !nav.CanReach(Grid.PosToCell(patient)) || !nav.CanReach(Destination)) return false;
            int pickup = nav.GetNavigationCost(Grid.PosToCell(patient));
            return pickup >= 0 && RescueActivity.TryEstimate(Robot, (long)pickup + plannedDeliveryCost, out float required) &&
                EvacuationDestinationDiagnostics.AvailableCharge(Robot) >= required;
        }
        internal bool CanKeepReservation()
        {
            return CanStart() && !EvacuationDestinationDiagnostics.IsSafeAt(patient, Grid.PosToCell(patient)) &&
                EvacuationDestinationDiagnostics.IsSafeAt(patient, Destination);
        }
        public override void Begin(Precondition.Context context)
        {
            record.Active = true;
            smi.sm.rescuer.Set(Robot, smi);
            smi.sm.rescueTarget.Set(patient, smi);
            var installation = Robot.GetComponent<BoosterInstallation>();
            Log("begin destination=" + Destination + " speedFactor=" + RescueActivity.EmergencySpeed(installation).ToString("F2", System.Globalization.CultureInfo.InvariantCulture) +
                " reserveFactor=" + RescueActivity.ReserveFactor(installation, false).ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            base.Begin(context);
        }
        private bool HasPatient()
        {
            if (Robot == null || patient == null) return false;
            var storage = Robot.GetComponent<Storage>();
            return storage != null && storage.items.Contains(patient) && patient.transform.parent == storage.transform;
        }
        private bool PickUp()
        {
            if (ended || !PatientAlive() || !RobotReady() || patient.HasTag(GameTags.Stored) || record.Native == null ||
                record.Native.InProgress() || EvacuationDestinationDiagnostics.IsSafeAt(patient, Grid.PosToCell(patient)) ||
                !EvacuationDestinationDiagnostics.IsSafeAt(patient, Destination)) return false;
            var storage = Robot.GetComponent<Storage>();
            var nav = Robot.GetComponent<Navigator>();
            if (storage == null || nav == null || !nav.CanReach(Destination)) return false;
            storage.Store(patient);
            carrying = storage.items.Contains(patient);
            if (!HasPatient()) { Log("pickupFailed storageOrParent"); return false; }
            patient.transform.SetLocalPosition(Vector3.zero);
            var tracker = patient.GetComponent<KBatchedAnimTracker>();
            if (tracker != null)
            {
                tracker.symbol = new HashedString("snapTo_pivot");
                tracker.offset = new Vector3(0f, 0f, 1f);
            }
            // The hospital patient enters a carried state on OnStore and queues carry_loop.
            // A suffocating patient has no such state; supply the same visual sequence here.
            var anim = patient.GetComponent<KBatchedAnimController>();
            if (anim != null) anim.Queue("carry_loop", KAnim.PlayMode.Loop);
            Log("pickup confirmed storage=True parent=True patientCell=" + Grid.PosToCell(patient) +
                " robotCell=" + Grid.PosToCell(Robot));
            return true;
        }
        private bool PrepareDelivery()
        {
            if (!carrying || !HasPatient() || !PatientAlive() || !RobotReady()) return false;
            var nav = Robot.GetComponent<Navigator>();
            if (nav == null) return false;
            if (!Grid.IsValidCell(Destination) || !nav.CanReach(Destination) || !EvacuationDestinationDiagnostics.IsSafeAt(patient, Destination))
            {
                var result = EvacuationDestinationDiagnostics.Evaluate(patient, out var next, Robot, Grid.PosToCell(Robot), rejectedDestinations);
                if (next == null)
                {
                    if (!rejectedDestinations.Contains(Grid.PosToCell(Robot)) && EvacuationDestinationDiagnostics.IsSafeAt(patient, Grid.PosToCell(Robot)))
                        Destination = Grid.PosToCell(Robot);
                    else { Log("noReplacement " + result); return false; }
                }
                else Destination = next.Cell;
                Log("replanned destination=" + Destination);
            }
            if (locator != null) Util.KDestroyGameObject(locator);
            locator = ChoreHelpers.CreateLocator("RDS Evacuation", Grid.CellToPosCBC(Destination, Grid.SceneLayer.Move));
            smi.sm.deliverTarget.Set(locator, smi);
            return locator != null;
        }
        private bool RetryDelivery()
        {
            // Finite retries for a moved/invalidated destination; do not oscillate forever.
            if (++retries > 2 || !PatientAlive() || !RobotReady()) return false;
            // Force replanning rather than retry a cell where approach stopped at the wrong offset.
            if (Grid.IsValidCell(Destination)) rejectedDestinations.Add(Destination);
            Destination = Grid.InvalidCell;
            return true;
        }
        private int ExpectedDropCell()
        {
            if (!HasPatient()) return Grid.InvalidCell;
            var storage = Robot.GetComponent<Storage>();
            // The tracked patient transform follows an animated symbol, not the navigation anchor.
            // Use the carrier anchor for the normal zero-offset drop; retain native offset
            // semantics for nonzero offsets. Actual placement is checked after Storage.Drop.
            return Grid.PosToCell(Robot.transform.position + patient.transform.TransformDirection(
                new Vector3(storage.dropOffset.x, storage.dropOffset.y, 0f)));
        }
        private bool CanDeliverHere()
        {
            int actual = ExpectedDropCell();
            bool valid = carrying && PatientAlive() && HasPatient() &&
                EvacuationDestinationDiagnostics.IsSafeAt(patient, Destination) &&
                EvacuationDestinationDiagnostics.IsSafeAt(patient, actual);
            if (!valid) Log("deliveryBlocked expected=" + actual + " destination=" + Destination +
                " robotCell=" + Grid.PosToCell(Robot) + " trackedCell=" + Grid.PosToCell(patient) +
                " stored=" + HasPatient());
            return valid;
        }
        private bool Drop(bool delivered)
        {
            if (Robot == null || patient == null) return false;
            var storage = Robot.GetComponent<Storage>();
            if (storage == null || !storage.items.Contains(patient)) { carrying = false; return false; }
            // Storage.Drop detaches the current animated world transform; it does not
            // snap the patient to the carrier. Match the anchor used by ExpectedDropCell
            // only for a validated normal delivery, never for cancellation/cleanup.
            int trackedBefore = Grid.PosToCell(patient);
            int expected = ExpectedDropCell();
            if (delivered)
            {
                if (!CanDeliverHere()) return false;
                Vector3 previous = patient.transform.position;
                Vector3 anchor = Robot.transform.position;
                patient.transform.position = new Vector3(anchor.x, anchor.y, previous.z);
                int aligned = Grid.PosToCell(patient.transform.position + patient.transform.TransformDirection(
                    new Vector3(storage.dropOffset.x, storage.dropOffset.y, 0f)));
                if (aligned != expected || !EvacuationDestinationDiagnostics.IsSafeAt(patient, aligned))
                {
                    patient.transform.position = previous;
                    Log("dropAlignmentBlocked tracked=" + trackedBefore + " aligned=" + aligned + " expected=" + expected);
                    return false;
                }
            }
            storage.Drop(patient);
            carrying = storage.items.Contains(patient);
            if (carrying) return false;
            // Restore the native incapacitated visual after custom carry_loop.
            // Never override a death or recovery animation.
            if (PatientAlive() && !patient.HasTag(GameTags.Stored))
            {
                var anim = patient.GetComponent<KBatchedAnimController>();
                if (anim != null) anim.Play("incapacitate_loop", KAnim.PlayMode.Loop);
            }
            int actual = Grid.PosToCell(patient);
            bool safe = delivered && EvacuationDestinationDiagnostics.IsSafeAt(patient, actual);
            Log((safe ? "delivered" : "released") + " actual=" + actual + " destination=" + Destination +
                " expected=" + expected + " trackedBefore=" + trackedBefore + " intendedDelivery=" + delivered);
            return safe;
        }
        protected override void End(string reason)
        {
            if (ended) return;
            ended = true;
            try { if (carrying || HasPatient()) Drop(false); }
            finally
            {
                // Unlink the exact ownership even if the temporary locator's
                // native destruction fails. Always run the native chore end.
                if (!ReferenceEquals(Robot, null) && Reservations.TryGetValue(Robot, out var reserved) && ReferenceEquals(reserved, this))
                    Reservations.Remove(Robot);
                if (ReferenceEquals(record.Task, this)) { record.Active = false; record.Task = null; }
                var oldLocator = locator;
                locator = null;
                try
                {
                    if (oldLocator != null) Util.KDestroyGameObject(oldLocator);
                    Log("end reason=" + reason);
                }
                finally { base.End(reason); }
            }
        }
        private void Log(string message)
        {
            if (DuplicantRescueDiagnostics.Enabled)
                Debug.Log("[RobotDockingStation] DuplicantRescue evacuation " + message + " patient=" +
                    (patient == null ? 0 : patient.GetInstanceID()) + " robot=" + (Robot == null ? 0 : Robot.GetInstanceID()));
        }
    }
}

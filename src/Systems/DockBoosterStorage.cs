using System;
using System.Linq;
using UnityEngine;

namespace RobotDockingStation
{
    // One temporary physical delivery or one technical service at a time per dock.
    public sealed class DockBoosterStorage : KMonoBehaviour, ISim1000ms
    {
        internal static readonly Tag Id = "RDSDockBoosterStorage"; // retain save compatibility
        private Storage storage;
        private DockingStation dock;
        private ManualDeliveryKG delivery;
        private BoosterInstallation recipient;
        private Tag requested;
        private Tag replacementFrom;
        private bool received;
        private bool removing;
        private bool dismantling;
        private bool repairing;
        private bool resetting;
        private float repairKg, repairSeconds, repairHp;
        private BoosterServiceWorkable workable;
        private Chore installChore;
        // WorkChore.on_end can be called when a worker stops, even if the
        // native chore remains eligible for another worker. Keep its identity
        // until explicit cancellation or native completion.
        private Chore activeServiceChore;
        private WorkerBase activeServiceWorker;
        private bool workPrepared;
        private bool completing;
        private bool missingWorkLogged;
        private bool powerWaitLogged;
        private EnergyConsumer consumer;
        private Operational operational;
        internal const float MaintenanceWatts = 120f;
        internal const float PowerGraceSeconds = 30f;
        // Runtime only: no new save data. Zero means no blackout hold.
        private float powerGraceRemaining;
        private bool powerGraceArmed;
        private bool graceRecovery;
        internal bool HasServicePower => consumer != null && operational != null &&
            consumer.IsConnected && consumer.HasWire && consumer.IsPowered && operational.IsOperational;
        // Demand is coordinated by ECO, the sole writer of the building wattage.
        internal float ServiceDemand => installChore != null && !installChore.isComplete && installChore.driver != null &&
            received && MatchesRequest(recipient) ? MaintenanceWatts : 0f;

        internal string StatusText() => powerGraceRemaining > 0f ?
            string.Format(RdsLocalization.Get("service.dock.power_grace", "Awaiting power (reservation: {0}s)"), Mathf.CeilToInt(powerGraceRemaining)) : resetting ? (RdsLocalization.Get("service.dock.skill_reset", "Skill reset")) +
            (!HasServicePower ? (RdsLocalization.Get("service.dock.awaiting_power", " (awaiting power)")) : installChore != null && installChore.driver != null ? (RdsLocalization.Get("service.dock.in_progress", " (in progress)")) : (RdsLocalization.Get("service.dock.awaiting_technician", " (awaiting technician)"))) : repairing ? (RdsLocalization.Get("service.dock.structural_repair", "Structural repair")) + (!HasServicePower ? (RdsLocalization.Get("service.dock.awaiting_power", " (awaiting power)")) : !received ? (RdsLocalization.Get("service.dock.awaiting_material", " (awaiting material)")) : recipient != null && !Parking.IsParkedAtService(recipient.gameObject, dock) ? (RdsLocalization.Get("service.dock.awaiting_flydo", " (awaiting Flydo)")) : installChore != null && installChore.driver != null ? (RdsLocalization.Get("service.dock.in_progress", " (in progress)")) : (RdsLocalization.Get("service.dock.awaiting_technician", " (awaiting technician)"))) : dismantling ? (RdsLocalization.Get("service.dock.dismantle", "Dismantle")) +
            (!HasServicePower ? (RdsLocalization.Get("service.dock.awaiting_power", " (awaiting power)")) :
            installChore != null && installChore.driver != null ? (RdsLocalization.Get("service.dock.in_progress", " (in progress)")) : (RdsLocalization.Get("service.dock.awaiting_operator", " (awaiting operator)"))) : !requested.IsValid ? (RdsLocalization.Get("service.dock.no_booster_service", "No booster service")) :
            (replacementFrom.IsValid ? BoosterInstallation.Name(replacementFrom) + " → " : "") + BoosterInstallation.Name(requested) + (received ? (!HasServicePower ? (RdsLocalization.Get("service.dock.awaiting_power", " (awaiting power)")) : PreparedService && recipient != null && !Parking.IsParkedAtService(recipient.gameObject, dock) ? (RdsLocalization.Get("service.dock.awaiting_flydo", " (awaiting Flydo)")) : installChore != null && installChore.driver != null ? (removing ? (RdsLocalization.Get("service.dock.removing", " (removing)")) : (RdsLocalization.Get("service.dock.installing", " (installing)"))) : (RdsLocalization.Get("service.dock.awaiting_technician", " (awaiting technician)"))) : (RdsLocalization.Get("service.dock.awaiting_delivery", " (awaiting delivery)")));

        protected override void OnSpawn()
        {
            base.OnSpawn();
            replacementFrom = Tag.Invalid;
            dock = GetComponent<DockingStation>();
            workable = GetComponent<BoosterServiceWorkable>();
            consumer = GetComponent<EnergyConsumer>();
            operational = GetComponent<Operational>();
            storage = GetComponents<Storage>().FirstOrDefault(s => s.storageID == Id);
            if (storage == null) return;
            delivery = GetComponents<ManualDeliveryKG>().FirstOrDefault(d => d.DebugStorage == storage);
            if (delivery == null) { Debug.LogWarning("[RobotDockingStation] Booster service missing bound delivery"); return; }
            storage.allowItemRemoval = false;
            storage.allowUIItemRemoval = false;
            StopDelivery();
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Booster service initialized dock=" + gameObject.GetInstanceID());
        }
        private bool PreparedService => repairing || (recipient != null && !removing && !dismantling && !resetting);
        internal BoosterInstallation ReservedRepair => PreparedService ? recipient : null;
        internal DockingStation RepairDock => dock;
        // Presentation only; the authorized native worker must already own the chore.
        // Never use this property to authorize work or consume resources.
        internal GameObject ActiveVisualRecipient => recipient != null && activeServiceWorker != null &&
            !activeServiceWorker.IsFetchDrone() && activeServiceChore != null &&
            ReferenceEquals(activeServiceChore, installChore) && received && HasServicePower &&
            MatchesRequest(recipient) ? recipient.gameObject : null;
        internal string VisualServiceKind => dismantling ? "dismantle" : resetting ? "reset" :
            repairing ? "repair" : removing ? "removal" : replacementFrom.IsValid ? "replacement" : "installation";
        // Reservation ownership and actual service permission are separate.
        internal bool HasDifferentRecipient(GameObject robot) => recipient != null && recipient.gameObject != robot;
        internal bool GraceActiveFor(BoosterInstallation robot) => robot != null && recipient == robot && powerGraceRemaining > 0f;
        internal bool RecoveringFor(BoosterInstallation robot) => robot != null && recipient == robot && graceRecovery;
        // Read-only, no recursive parked/request validation. Reconciliation owns
        // the actual grace validity and clears the recipient on expiration.
        internal bool OwnsGraceEco(GameObject robot) => robot != null && recipient != null &&
            recipient.gameObject == robot && (powerGraceRemaining > 0f || graceRecovery);
        internal bool CanReserveRepair => storage != null && delivery != null && dock != null && HasServicePower && recipient == null && installChore == null && !completing && Parking.ServiceBayAvailable(dock, null);
        internal bool RepairReadyFor(BoosterInstallation r) => r != null && recipient == r &&
            r.RepairReservation == this && received && HasServicePower && storage != null &&
            (PreparedService ? (repairing ? r.RepairRequested && storage.GetMassAvailable(requested) >= repairKg - .001f :
                InstallationMatches(r) && HasCompleteCartridge()) : NonMaterialRequestMatches(r));
        private bool InstallationMatches(BoosterInstallation r) => r != null && r.InstallationRequested &&
            r.Desired == requested && r.ReplacementFrom == replacementFrom;
        private bool NonMaterialRequestMatches(BoosterInstallation r) => r != null && r.CanQueueMaintenance &&
            !r.PreparedServiceRequested && r.SkillResetRequested == resetting && r.DismantleRequested == dismantling &&
            (resetting || dismantling || (removing && r.RemovalRequested && r.RemovalTag == requested));
        private GameObject CompleteCartridge()
        {
            float mass = BoosterInstallation.UnitMass(requested);
            if (!(mass > 0f) || float.IsInfinity(mass)) return null;
            foreach (var item in storage.items)
            {
                if (item == null || item.PrefabID() != requested || !BoosterInstallation.OwnsCartridge(storage, item)) continue;
                var element = item.GetComponent<PrimaryElement>();
                if (element != null && Mathf.Abs(element.Mass - mass) <= .001f) return item;
            }
            return null;
        }
        private bool HasCompleteCartridge() => CompleteCartridge() != null;
        internal bool ReserveRepair(BoosterInstallation r)
        {
            if (!CanReserveRepair || r == null || !r.CanQueueMaintenance || r.RepairReservation != null) return false;
            if (!r.PreparedServiceRequested)
            {
                resetting = r.SkillResetRequested;
                dismantling = r.DismantleRequested;
                removing = !resetting && !dismantling && r.RemovalRequested;
                requested = removing ? r.RemovalTag : Tag.Invalid;
                repairing = false;
                recipient = r;
                r.RepairReservation = this;
                received = false;
                storage.storageFilters = new System.Collections.Generic.List<Tag>(BoosterInstallation.Supported);
                return true;
            }
            if (!r.RepairRequested)
            {
                float mass = BoosterInstallation.UnitMass(r.Desired);
                if (!(mass > 0f) || float.IsInfinity(mass)) return false;
                recipient = r;
                requested = r.Desired;
                replacementFrom = r.ReplacementFrom;
                received = false;
                r.RepairReservation = this;
                storage.storageFilters = new System.Collections.Generic.List<Tag> { requested };
                if (GlobalOptions.Current.VerboseDiagnostics) Debug.Log("[RobotDockingStation] Cartridge reserved dock=" + gameObject.GetInstanceID() + " robot=" + r.gameObject.GetInstanceID() + " tag=" + requested);
                return true;
            }
            if (!r.TryGetRepairPlan(out var tag, out float kg, out float seconds, out float hp)) return false;
            recipient = r;
            repairing = true;
            requested = tag;
            repairKg = kg;
            repairSeconds = seconds;
            repairHp = hp;
            received = false;
            r.RepairReservation = this;
            storage.storageFilters = new System.Collections.Generic.List<Tag> { tag };
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] StructuralRepair reserved dock=" + gameObject.GetInstanceID() + " robot=" + r.gameObject.GetInstanceID() + " tag=" + tag + " requiredKg=" + kg);
            return true;
        }
        private void ReleaseRepairReservation()
        {
            if (recipient != null && recipient.RepairReservation == this) recipient.RepairReservation = null;
        }
        private bool RepairReservationValid() => recipient != null && recipient.RepairReservation == this && Parking.CanReachRepairDock(recipient, dock) && (!repairing ? InstallationMatches(recipient) : recipient.RepairRequested &&
            recipient.TryGetRepairPlan(out var tag, out float kg, out _, out float hp) && tag == requested &&
            Mathf.Abs(kg - repairKg) <= .001f && Mathf.Abs(hp - repairHp) <= .001f );
        private bool Eligible(BoosterInstallation r, bool requireResetPower = true, bool localTransfer = false) => r != null && r.Alive && r.MaintenanceRequested && r.RepairReservation == this &&
            (r.SkillResetRequested ? !r.ResetAwaitingNavigation && (localTransfer ? r.ResetHasEligibleSkills : r.CanFinishSkillResetAt(dock, requireResetPower)) : r.RepairRequested ? r.HasStructuralDamage : r.DismantleRequested ? !r.DismantleWorkCompleted : (r.RemovalRequested ? r.HasInstalled(r.RemovalTag) : r.InstallationRequested)) && (localTransfer ? Parking.IsLocalBayTransfer(r.gameObject, dock) : Parking.IsParkedAtService(r.gameObject, dock));
        private bool MatchesRequest(BoosterInstallation r, bool requireResetPower = true, bool localTransfer = false) => Eligible(r, requireResetPower, localTransfer) && r.DismantleRequested == dismantling && r.RepairRequested == repairing && r.SkillResetRequested == resetting &&
            (repairing ? Mathf.Abs(r.GetComponent<Health>().hitPoints - repairHp) <= .001f : resetting || dismantling || (removing ? r.RemovalRequested && r.RemovalTag == requested : InstallationMatches(r)));
        // A hold is only possible after material is delivered (or the service
        // requires none) AND the actual recipient is parked at this exact dock.
        // Once armed, the exact recipient may transit inside the local bay
        // corridor even if the native idle entry changes. Remote inbound
        // reservations still cancel immediately.
        private bool CanHoldOnPowerLoss => received && storage != null &&
            MatchesRequest(recipient, false, powerGraceRemaining > 0f) &&
            (resetting || dismantling || removing ||
                (repairing ? storage.GetMassAvailable(requested) >= repairKg - .001f : HasCompleteCartridge()));
        // Also protect the small interval before the next ECO tick observes a
        // power change. This is read-only; only reconciliation starts the timer.
        internal bool HoldsForPower(BoosterInstallation robot) => robot != null && recipient == robot &&
            powerGraceArmed && (powerGraceRemaining > 0f || !HasServicePower) && CanHoldOnPowerLoss;
        private void StopDelivery()
        {
            if (delivery == null) return;
            delivery.Pause(true, "RDS service paused");
            delivery.AbortDelivery("RDS service paused");
            delivery.capacity = delivery.refillMass = 0f;
        }
        private void DropStaged()
        {
            foreach (var item in storage.items.ToArray())
                if (item != null && storage.items.Contains(item)) storage.Drop(item);
        }
        // Shared gate for the actual native chore, not just qualification.
        // A reservation alone does not authorize work: the robot must be
        // parked at this dock and the physical delivery must still be here.
        private bool ReadyForWork => !completing && workPrepared && HasServicePower && powerGraceRemaining <= 0f &&
            received && storage != null && MatchesRequest(recipient) &&
            (resetting || dismantling || removing ||
                (repairing ? storage.GetMassAvailable(requested) >= repairKg - .001f : HasCompleteCartridge()));
        internal bool CanRunChore(Chore candidate) => candidate != null &&
            ReferenceEquals(installChore, candidate) && !candidate.isComplete && ReadyForWork;
        internal bool BeginWorker(WorkerBase worker)
        {
            var current = worker == null ? null : worker.GetComponent<ChoreDriver>()?.GetCurrentChore();
            if (!CanRunChore(current) || worker == null ||
                worker.gameObject == recipient.gameObject || !workable.IsQualified(worker) ||
                worker.IsFetchDrone())
            {
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Booster service start rejected dock=" + gameObject.GetInstanceID());
                return false;
            }
            activeServiceChore = installChore;
            activeServiceWorker = worker;
            Parking.RefreshVisuals(dock);
            return true;
        }
        internal void StopWorker(WorkerBase worker)
        {
            if (activeServiceWorker != worker) return;
            activeServiceWorker = null;
            activeServiceChore = null;
        }
        private void CancelService()
        {
            GetComponent<MaintenanceVisual>()?.End("service cancelled");
            var old = installChore;
            installChore = null;
            activeServiceChore = null;
            activeServiceWorker = null;
            workPrepared = false;
            if (old != null && !completing && !old.isComplete)
            {
                old.Cancel("RDS cartridge service ended");
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Booster service native chore cancelled dock=" + gameObject.GetInstanceID());
            }
        }
        private void StartService()
        {
            if (installChore != null || completing || !MatchesRequest(recipient) ||
                (workable != null && workable.GetWorker() != null)) return;
            if (!HasServicePower)
            {
                if (!powerWaitLogged)
                {
                    powerWaitLogged = true;
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] Booster service awaiting power dock=" + gameObject.GetInstanceID() +
                        " connected=" + (consumer != null && consumer.IsConnected) + " wire=" + (consumer != null && consumer.HasWire) +
                        " powered=" + (consumer != null && consumer.IsPowered) + " operational=" + (operational != null && operational.IsOperational));
                }
                return;
            }
            powerWaitLogged = false;
            // Arm immediately at the powered waiting-for-operator boundary,
            // even if no qualified worker is currently available.
            powerGraceArmed = CanHoldOnPowerLoss;
            if (workable == null || !workable.TryResolveNative(out var choreType))
            {
                if (!missingWorkLogged) { missingWorkLogged = true; Debug.LogWarning("[RobotDockingStation] Booster service: technical skill or chore type unresolved; maintenance disabled safely"); }
                return;
            }
            if (!workPrepared) { workable.PrepareNewRequest(removing, dismantling, resetting ? 30f : repairing ? repairSeconds : replacementFrom.IsValid ? 50f : 0f); workPrepared = true; }
            if (!ReadyForWork) { workPrepared = false; return; }
            var chore = new WorkChore<BoosterServiceWorkable>(choreType, workable, only_when_operational: true);
            installChore = chore;
            chore.AddPrecondition(workable.ServiceReadiness);
            chore.AddPrecondition(workable.TechnicalQualification);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Booster service " + (resetting ? "skill reset" : repairing ? "repair" : dismantling ? "dismantle" : removing ? "removal" : replacementFrom.IsValid ? "replacement" : "installation") + " chore created dock=" + gameObject.GetInstanceID() + " qualification=Technicals1|Technicals2|Engineering1|technical perks operator=duplicant-only" + " type=" + choreType.Id);
        }
        internal void FinishService(WorkerBase worker)
        {
            if (worker == null || activeServiceWorker != worker ||
                !ReferenceEquals(activeServiceChore, installChore) || !ReadyForWork) return;
            StopWorker(worker);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Booster service work completed callback dock=" + gameObject.GetInstanceID());
            if (!HasServicePower || worker == null || worker.gameObject == recipient.gameObject)
            { workPrepared = false; return; }
            if (workable == null || !workable.IsQualified(worker) || worker.IsFetchDrone()) { workPrepared = false; return; }
            var item = (resetting || repairing || removing || dismantling) ? null : CompleteCartridge();
            if (!resetting && !repairing && !removing && !dismantling && item == null) { workPrepared = false; return; }
            int recipientId = recipient.gameObject.GetInstanceID();
            completing = true;
            try
            {
                if (!(resetting ? recipient.CompleteSkillResetWork(dock) : repairing ? recipient.CompleteRepair(storage, requested, repairKg, repairHp) : dismantling ? recipient.CompleteDismantleWork() : removing ? recipient.CompleteRemoval(requested, dock) : recipient.CompleteInstallation(storage, item, requested, dock))) { workPrepared = false; return; }
                Debug.Log("[RobotDockingStation] Booster service " + (resetting ? "skill reset work completed" : repairing ? "repair completed" : dismantling ? "dismantle completed" : removing ? "removed" : replacementFrom.IsValid ? "replaced" : "installed") + " dock=" + gameObject.GetInstanceID() + " robot=" + recipientId + " tag=" + requested);
                powerGraceRemaining = 0f;
                powerGraceArmed = false;
                graceRecovery = false;
                StopDelivery();
                DropStaged();
                ReleaseRepairReservation();
                recipient = null;
                requested = Tag.Invalid;
                replacementFrom = Tag.Invalid;
                received = false;
                removing = false;
                dismantling = false;
                repairing = false;
                resetting = false;
                storage.storageFilters = new System.Collections.Generic.List<Tag>(BoosterInstallation.Supported);
                workPrepared = false;
            }
            finally { completing = false; }
        }
        private void ResetRequest(string reason = "invalid request")
        {
            if (GlobalOptions.Current.VerboseDiagnostics && (repairing || storage.items.Count > 0))
                Debug.Log("[RobotDockingStation] " + (repairing ? "StructuralRepair" : "Cartridge") + " staging released dock=" + gameObject.GetInstanceID() + " reason=" + reason + " repair=" + repairing + " tag=" + requested + " stagedKg=" + (requested.IsValid ? storage.GetMassAvailable(requested) : 0f) + " items=" + storage.items.Count);
            powerWaitLogged = false;
            powerGraceRemaining = 0f;
            powerGraceArmed = false;
            graceRecovery = false;
            CancelService();
            StopDelivery();
            DropStaged();
            ReleaseRepairReservation();
            recipient = null;
            requested = Tag.Invalid;
            replacementFrom = Tag.Invalid;
            received = false;
            removing = false;
            dismantling = false;
            repairing = false;
            resetting = false;
            storage.storageFilters = new System.Collections.Generic.List<Tag>(BoosterInstallation.Supported);
        }
        // Called from the existing ECO tick. Do not wait for the next
        // one-second delivery poll to invalidate a running native chore.
        internal void ReconcileService(float elapsedSeconds = 0f)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.ServiceReconcile);
            if (storage == null || delivery == null || dock == null || completing) return;
            var worker = workable == null ? null : workable.GetWorker();
            if (worker != null && activeServiceWorker != worker)
            {
                // Defensive against a stale native context selected before
                // cancellation. Only ever cancel this dock's own service.
                var current = worker.GetComponent<ChoreDriver>()?.GetCurrentChore();
                if (current is WorkChore<BoosterServiceWorkable> &&
                    current.gameObject == gameObject && !current.isComplete)
                {
                    if (ReferenceEquals(current, installChore)) CancelService();
                    else current.Cancel("RDS stale cartridge service");
                    Debug.Log("[RobotDockingStation] Booster service stale worker stopped dock=" + gameObject.GetInstanceID());
                }
            }
            if (!HasServicePower)
            {
                if (powerGraceArmed && CanHoldOnPowerLoss)
                {
                    if (powerGraceRemaining <= 0f)
                    {
                        powerGraceRemaining = PowerGraceSeconds;
                        // Cancel immediately; preserve recipient, request, slot
                        // reservation and actual stored items, not old work.
                        CancelService();
                        StopDelivery();
                        Debug.Log("[RobotDockingStation] Booster service power grace started dock=" + gameObject.GetInstanceID() +
                            " robot=" + recipient.gameObject.GetInstanceID() + " seconds=" + PowerGraceSeconds +
                            " stagedKg=" + (requested.IsValid ? storage.GetMassAvailable(requested) : 0f));
                        return;
                    }
                    // Only ECO's 200ms simulation callback advances this clock.
                    // The 1000ms delivery tick may reconcile but passes zero.
                    powerGraceRemaining -= Mathf.Max(0f, elapsedSeconds);
                    if (powerGraceRemaining > .001f) return;
                    Debug.Log("[RobotDockingStation] Booster service power grace expired dock=" + gameObject.GetInstanceID() +
                        " robot=" + recipient.gameObject.GetInstanceID());
                    ResetRequest("power grace expired");
                    return;
                }
                if (recipient != null || installChore != null || delivery.capacity > 0f || storage.items.Count > 0 || powerGraceRemaining > 0f)
                {
                    if (powerGraceRemaining > 0f)
                        Debug.Log("[RobotDockingStation] Booster service power grace invalidated dock=" + gameObject.GetInstanceID() +
                            " remaining=" + powerGraceRemaining + " armed=" + powerGraceArmed +
                            " requestMatches=" + MatchesRequest(recipient, false, true) +
                            " received=" + received + Parking.DescribeGracePosition(recipient != null ? recipient.gameObject : null, dock));
                    ResetRequest("power loss or invalid hold");
                    Debug.Log("[RobotDockingStation] Booster service released on power loss dock=" + gameObject.GetInstanceID());
                }
                return;
            }
            if (powerGraceRemaining > 0f)
            {
                if (!CanHoldOnPowerLoss)
                {
                    ResetRequest("power restored but reservation invalid");
                    return;
                }
                powerGraceRemaining = 0f;
                graceRecovery = true;
                Debug.Log("[RobotDockingStation] Booster service power grace restored dock=" + gameObject.GetInstanceID() +
                    " robot=" + recipient.gameObject.GetInstanceID() +
                    " stagedKg=" + (requested.IsValid ? storage.GetMassAvailable(requested) : 0f));
                // Sim1000ms will create fresh work only once the old worker
                // has stopped; the staged cartridge has not been consumed.
            }
            // Record readiness only while energized; arriving during a
            // blackout cannot arm a grace period retroactively.
            powerGraceArmed = CanHoldOnPowerLoss;
            if (graceRecovery && powerGraceArmed)
            {
                graceRecovery = false;
                Debug.Log("[RobotDockingStation] DockBayRecovery arrived dock=" + gameObject.GetInstanceID() +
                    " robot=" + recipient.gameObject.GetInstanceID());
            }
            if (installChore == null) return;
            if (installChore.isComplete)
            {
                // Wait for the native worker's StopWork before reusing the
                // shared Workable and its workTimeRemaining.
                if (workable != null && workable.GetWorker() != null) return;
                CancelService();
                return;
            }
            if (recipient == null && workable != null && workable.GetWorker() != null) return;
            if (!ReadyForWork) CancelService();
        }

        private bool RecipientReservationValid()
        {
            if (recipient == null) return false;
            if (graceRecovery)
                return MatchesRequest(recipient, true, true) &&
                    Parking.CanReachServiceCell(recipient.gameObject, dock);
            return PreparedService ? RepairReservationValid() : recipient.RepairReservation == this &&
                NonMaterialRequestMatches(recipient) && (Parking.IsParkedAtService(recipient.gameObject, dock) ||
                    Parking.CanReachRepairDock(recipient, dock));
        }

        public void Sim1000ms(float dt)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.DockServiceTick);
            if (storage == null || delivery == null || dock == null || completing) return;
            ReconcileService();
            if (installChore != null && recipient == null) return;
            if (workable != null && workable.GetWorker() != null && installChore == null) return;
            if (HasServicePower && recipient != null && !RecipientReservationValid())
            {
                ResetRequest("request changed or cancelled");
                Debug.Log("[RobotDockingStation] Booster service cancelled; staged items released dock=" + gameObject.GetInstanceID());
            }
            // Release the local service, not the robot's saved request. The
            // existing robot tick can then route elsewhere or resume ordinary work.
            if (!HasServicePower) return;
            if (recipient == null)
            {
                if (storage.items.Count > 0) ResetRequest("no reserved service recipient");
                Parking.TryServePending(dock);
                if (recipient == null) return;
            }
            if (removing || dismantling || resetting)
            {
                if (!received)
                {
                    StopDelivery();
                    DropStaged();
                    received = true; // no delivery required for these services
                }
                PauseForPower();
                StartService();
                return;
            }
            float mass = repairing ? repairKg : BoosterInstallation.UnitMass(requested);
            if (mass <= 0f || float.IsNaN(mass) || float.IsInfinity(mass)) { ResetRequest(); return; }
            // Snapshot only when a drop is necessary; Drop can mutate storage.items.
            bool hasForeignItem = false;
            foreach (var item in storage.items)
            {
                if (item != null && (repairing ? !item.HasTag(requested) : item.PrefabID() != requested))
                { hasForeignItem = true; break; }
            }
            if (hasForeignItem)
                foreach (var item in storage.items.ToArray())
                    if (item != null && storage.items.Contains(item) && (repairing ? !item.HasTag(requested) : item.PrefabID() != requested)) storage.Drop(item);
            storage.capacityKg = mass;
            if (repairing ? storage.GetMassAvailable(requested) >= mass - 0.001f : HasCompleteCartridge())
            {
                if (!received)
                {
                    StopDelivery();
                    received = true;
                    if (repairing && GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] StructuralRepair ready dock=" + gameObject.GetInstanceID() + " robot=" + recipient.gameObject.GetInstanceID() + " stagedKg=" + storage.GetMassAvailable(requested));
                    if (!repairing && GlobalOptions.Current.VerboseDiagnostics) Debug.Log("[RobotDockingStation] Cartridge ready dock=" + gameObject.GetInstanceID() + " robot=" + recipient.gameObject.GetInstanceID() + " tag=" + requested);
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] Booster service received dock=" + gameObject.GetInstanceID() + " robot=" + recipient.gameObject.GetInstanceID() + " tag=" + requested);
                }
                if (PreparedService && !Parking.IsParkedAtService(recipient.gameObject, dock)) return;
                PauseForPower();
                StartService();
                return;
            }
            if (received) CancelService();
            if (delivery.RequestedItemTag != requested || delivery.capacity != mass || received)
            {
                StopDelivery();
                received = false;
                delivery.RequestedItemTag = requested;
                delivery.MinimumMass = repairing ? Mathf.Min(1f, mass) : 1f;
                delivery.capacity = delivery.refillMass = mass;
                delivery.Pause(false, "RDS service needs cartridge");
                delivery.UpdateDeliveryState();
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Booster service request dock=" + gameObject.GetInstanceID() + " tag=" + requested + " targetKg=" + mass + " fetchCreated=" + (delivery.DebugFetchList != null));
            }
        }
        private void PauseForPower()
        {
            if (HasServicePower || installChore == null) return;
            CancelService();
        }
        protected override void OnCleanUp()
        {
            powerGraceRemaining = 0f;
            powerGraceArmed = false;
            graceRecovery = false;
            ReleaseRepairReservation();
            // Native Storage handles physical destruction drops. Avoid dropping on game unload.
            CancelService();
            StopDelivery();
            base.OnCleanUp();
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Only the two patient-side clinic reachability checks are redirected.
    // No global Navigator patch, no fake ground path, no new simulation tick.
    internal static class HospitalAirRescue
    {
        private static readonly MethodInfo NativeReach = AccessTools.Method(typeof(Navigator), "CanReach", new[] { typeof(IApproachable) });
        private static readonly MethodInfo AirReach = AccessTools.Method(typeof(HospitalAirRescue), nameof(CanReachClinic));
        private static bool installed;
        private static readonly MethodInfo NativeAssign = AccessTools.Method(typeof(Assignables), "AutoAssignSlot", new[] { typeof(AssignableSlot) });
        private static readonly MethodInfo AirAssign = AccessTools.Method(typeof(HospitalAirRescue), nameof(AutoAssignClinic));
        private static bool assignmentInstalled;
        private sealed class Trace { internal string Bed, Route, Assignment; }
        private static readonly ConditionalWeakTable<Navigator, Trace> Traces = new ConditionalWeakTable<Navigator, Trace>();
        private static void Report(Navigator nav, string report, bool bed)
        {
            if (!DuplicantRescueDiagnostics.Enabled || nav == null) return;
            var trace = Traces.GetValue(nav, _ => new Trace());
            if ((bed ? trace.Bed : trace.Route) == report) return;
            if (bed) trace.Bed = report; else trace.Route = report;
            Debug.Log("[RobotDockingStation] DuplicantRescue " + (bed ? "bed search " : "air route ") + "patient=" + nav.gameObject.GetInstanceID() + " " + report);
        }
        private static void AfterBedSearch(BeIncapacitatedChore __instance, Navigator __0)
        {
            if (!DuplicantRescueDiagnostics.Enabled || __0 == null) return;
            try
            {
                var identity = __0.GetComponent<MinionIdentity>();
                if (identity == null) return;
                var slot = identity.GetSoleOwner().GetSlot(Db.Get().AssignableSlots.Clinic);
                var assigned = slot.assignable;
                var chosen = __instance.GetChosenClinic();
                Report(__0, "assigned=" + (assigned == null ? "none" : assigned.gameObject.GetInstanceID().ToString()) +
                    " chosen=" + (chosen == null ? "none" : chosen.GetInstanceID().ToString()), true);
            }
            catch (Exception ex) { Report(__0, "diagnostic failed: " + ex.Message, true); }
        }

        private static IEnumerable<Type> NestedTypes(Type type)
        {
            foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
            {
                yield return nested;
                foreach (var child in NestedTypes(nested)) yield return child;
            }
        }

        internal static void Install(Harmony harmony)
        {
            var patched = new List<MethodBase>();
            var rewrite = AccessTools.Method(typeof(HospitalAirRescue), nameof(Transpiler));
            var addGate = AccessTools.Method(typeof(HospitalAirRescue), nameof(AfterRescueConstructor));
            ConstructorInfo ctor = null;
            MethodInfo first = null;
            var bedTrace = AccessTools.Method(typeof(HospitalAirRescue), nameof(AfterBedSearch));
            try
            {
                first = AccessTools.Method(typeof(BeIncapacitatedChore), "FindAvailableMedicalBed", new[] { typeof(Navigator) });
                if (first == null || NativeReach == null || AirReach == null) throw new InvalidOperationException("native signatures missing");
                var second = new[] { typeof(BeIncapacitatedChore.States) }.Concat(NestedTypes(typeof(BeIncapacitatedChore.States))).SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    .Where(m => m.Name.Contains("<InitializeStates>") && m.GetMethodBody() != null && PatchProcessor.GetOriginalInstructions(m).Count(i => i.Calls(NativeReach)) == 1).ToArray();
                if (second.Length != 1 || PatchProcessor.GetOriginalInstructions(first).Count(i => i.Calls(NativeReach)) != 1)
                    throw new InvalidOperationException("expected exactly two native clinic checks");
                ctor = AccessTools.Constructor(typeof(RescueIncapacitatedChore), new[] { typeof(IStateMachineTarget), typeof(GameObject) });
                if (ctor == null) throw new InvalidOperationException("rescue constructor missing");
                harmony.Patch(ctor, postfix: new HarmonyMethod(addGate));
                foreach (var method in new MethodBase[] { first, second[0] })
                {
                    patched.Add(method);
                    harmony.Patch(method, transpiler: new HarmonyMethod(rewrite));
                }
                harmony.Patch(first, postfix: new HarmonyMethod(bedTrace));
                installed = true;
                if (DuplicantRescueDiagnostics.Enabled) Debug.Log("[RobotDockingStation] DuplicantRescue hospital air hooks ready checks=2");
                InstallAssignment(harmony, first);
            }
            catch (Exception ex)
            {
                installed = false;
                foreach (var method in patched) harmony.Unpatch(method, rewrite);
                if (ctor != null) harmony.Unpatch(ctor, addGate);
                if (first != null) harmony.Unpatch(first, bedTrace);
                Debug.LogWarning("[RobotDockingStation] DuplicantRescue hospital air disabled: " + ex.Message);
            }
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            if (code.Count(i => i.Calls(NativeReach)) != 1) throw new InvalidOperationException("clinic check changed");
            foreach (var i in code)
                if (i.Calls(NativeReach)) { i.opcode = OpCodes.Call; i.operand = AirReach; }
            return code;
        }

        // Scope the fallback to the hospital search call site, not all AutoAssignSlot calls.
        private static void InstallAssignment(Harmony harmony, MethodInfo first)
        {
            var patch = AccessTools.Method(typeof(HospitalAirRescue), nameof(AssignmentTranspiler));
            try
            {
                if (NativeAssign == null || AirAssign == null || PatchProcessor.GetOriginalInstructions(first).Count(i => i.Calls(NativeAssign)) != 1)
                    throw new InvalidOperationException("native hospital assignment call changed");
                harmony.Patch(first, transpiler: new HarmonyMethod(patch));
                assignmentInstalled = true;
                if (DuplicantRescueDiagnostics.Enabled) Debug.Log("[RobotDockingStation] DuplicantRescue hospital auto assignment hook ready");
            }
            catch (Exception ex)
            {
                assignmentInstalled = false;
                harmony.Unpatch(first, patch);
                Debug.LogWarning("[RobotDockingStation] DuplicantRescue hospital auto assignment disabled: " + ex.Message);
            }
        }

        private static IEnumerable<CodeInstruction> AssignmentTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            if (code.Count(i => i.Calls(NativeAssign)) != 1) throw new InvalidOperationException("hospital assignment call changed");
            foreach (var i in code)
                if (i.Calls(NativeAssign)) { i.opcode = OpCodes.Call; i.operand = AirAssign; }
            return code;
        }

        // PathFinder visits candidates in increasing navigation cost (native queue).
        // Stop on the first eligible interaction cell, not the centre of the bed.
        private sealed class HospitalCellQuery : PathFinderQuery
        {
            private readonly Dictionary<int, Assignable> targets;
            internal Assignable Bed;
            internal int Cost = int.MaxValue;
            internal HospitalCellQuery(Dictionary<int, Assignable> targets) { this.targets = targets; }
            public override bool IsMatch(int cell, int parent_cell, int cost)
            {
                if (!targets.TryGetValue(cell, out var bed)) return false;
                Bed = bed;
                Cost = cost;
                return true;
            }
        }

        private static void ReportAssignment(Navigator nav, string report)
        {
            if (!DuplicantRescueDiagnostics.Enabled || nav == null) return;
            var trace = Traces.GetValue(nav, _ => new Trace());
            if (trace.Assignment == report) return;
            trace.Assignment = report;
            Debug.Log("[RobotDockingStation] DuplicantRescue air assignment patient=" + nav.gameObject.GetInstanceID() + " " + report);
        }

        private static Assignable AutoAssignClinic(Assignables owner, AssignableSlot slot)
        {
            // Preserve the native selection, compatibility and assignment first.
            var original = owner.AutoAssignSlot(slot);
            if (original != null || !assignmentInstalled || slot != Db.Get().AssignableSlots.Clinic) return original;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.HospitalAirAssign);
            Navigator patient = null;
            try
            {
                var proxy = owner.GetComponent<MinionAssignablesProxy>();
                var victim = proxy == null ? null : proxy.GetTargetGameObject();
                if (victim == null || victim.HasTag(GameTags.Dead)) return null;
                patient = victim.GetComponent<Navigator>();
                if (patient == null) return null;
                var minion = owner.GetComponent<MinionIdentity>();
                IAssignableIdentity identity = minion != null ? minion.assignableProxy.Get() : proxy;
                if (identity == null) return null;
                int start = Grid.PosToCell(victim);
                if (!Grid.IsValidCell(start) || Grid.IsSolidCell(start)) return null;
                int world = victim.GetMyWorldId();
                var targets = new Dictionary<int, Assignable>();
                int beds = 0;
                foreach (Assignable item in Game.Instance.assignmentManager)
                {
                    if (item == null || item.IsAssigned() || item.slot != slot || item.gameObject.GetMyWorldId() != world || !item.CanAutoAssignTo(identity)) continue;
                    var clinic = item.GetComponent<Clinic>();
                    if (clinic == null) continue;
                    IApproachable approach = clinic;
                    // Use the same interaction offsets as Assignable.GetNavigationCost.
                    int cell = Grid.PosToCell(item);
                    bool added = false;
                    foreach (var offset in approach.GetOffsets())
                    {
                        int target = Grid.OffsetCell(cell, offset);
                        if (!Grid.IsValidCell(target) || Grid.WorldIdx[target] != Grid.WorldIdx[start] || Grid.IsSolidCell(target)) continue;
                        if (!targets.ContainsKey(target)) targets.Add(target, item);
                        added = true;
                    }
                    if (added) beds++;
                }
                if (targets.Count == 0) { ReportAssignment(patient, "result=noEligibleBeds"); return null; }

                // Borrow the native flight abilities, not the robot's position or PathGrid.
                // Busy/parked robots can supply a flight profile; task admission remains native.
                var profiles = new HashSet<NavGrid>();
                Assignable best = null;
                int bestCost = int.MaxValue;
                foreach (var robot in BoosterInstallation.Live)
                {
                    if (robot == null || !robot.Alive || !robot.HasSkill(15) || robot.gameObject.GetMyWorldId() != world || robot.GetComponent<FetchDrone>() == null) continue;
                    var nav = robot.GetComponent<Navigator>();
                    var grid = nav == null ? null : nav.NavGrid;
                    if (grid == null || !grid.NavTable.IsValid(start, NavType.Hover) || profiles.Contains(grid)) continue;
                    var abilities = nav.GetCurrentAbilities();
                    if (abilities == null) continue;
                    profiles.Add(grid);
                    var query = new HospitalCellQuery(targets);
                    PathFinder.Run(grid, abilities, new PathFinder.PotentialPath(start, NavType.Hover, PathFinder.PotentialPath.Flags.None), query);
                    if (query.Bed != null && query.Cost < bestCost)
                    { best = query.Bed; bestCost = query.Cost; }
                }
                if (best == null)
                {
                    ReportAssignment(patient, "result=" + (profiles.Count == 0 ? "noFlightProfileOrInvalidOrigin" : "noAirRoute") + " beds=" + beds + " profiles=" + profiles.Count);
                    return null;
                }
                // Recheck immediately before the native assignment; never replace a manual bed.
                var existing = owner.GetAssignable(slot);
                if (existing != null) return existing;
                if (best.IsAssigned() || !best.CanAutoAssignTo(identity) || best.gameObject.GetMyWorldId() != world) return null;
                best.Assign(identity);
                var assigned = owner.GetAssignable(slot);
                ReportAssignment(patient, "result=" + (assigned == best ? "assigned" : "notAssigned") + " clinic=" + best.gameObject.GetInstanceID() + " cost=" + bestCost + " beds=" + beds + " profiles=" + profiles.Count);
                return assigned;
            }
            catch (Exception ex)
            {
                ReportAssignment(patient, "result=failed " + ex.GetType().Name + ": " + ex.Message);
                return owner.GetAssignable(slot);
            }
        }

        // Called by the existing vanilla 1000ms callbacks on the simulation thread.
        private static bool CanReachClinic(Navigator patient, IApproachable destination)
        {
            if (patient == null || destination == null) return false;
            if (patient.CanReach(destination)) { Report(patient, "groundReach=True", false); return true; }
            if (!installed || !(destination is Clinic clinic) || clinic == null) return false;
            var victim = patient.gameObject;
            if (victim == null || victim.HasTag(GameTags.Dead) || clinic.gameObject.GetMyWorldId() != victim.GetMyWorldId()) return false;
            int cell = Grid.PosToCell(victim);
            if (!Grid.IsValidCell(cell)) return false;
            using var perfScope = PerformanceProbe.Begin(PerfMetric.HospitalAirReach);
            var rows = DuplicantRescueDiagnostics.Enabled ? new List<string>() : null;
            bool reachable = false;
            foreach (var robot in BoosterInstallation.Live)
            {
                if (robot == null || !robot.Alive || !robot.HasSkill(15)) continue;
                if (robot.DockReturnRequested) { rows?.Add("robot=" + robot.gameObject.GetInstanceID() + ":dockReturn"); continue; }
                var go = robot.gameObject;
                if (go == null || go.GetMyWorldId() != victim.GetMyWorldId() || go.GetComponent<FetchDrone>() == null ||
                    go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) || go.HasTag(GameTags.Creatures.Die))
                { rows?.Add("robot=" + (go == null ? "missing" : go.GetInstanceID().ToString()) + ":ineligible"); continue; }
                var nav = go.GetComponent<Navigator>();
                // Preserve the native exact pickup-cell requirement.
                bool pickup = nav != null && nav.CanReach(cell);
                bool delivery = nav != null && nav.CanReach(destination);
                rows?.Add("robot=" + go.GetInstanceID() + ":pickup=" + pickup + ",delivery=" + delivery);
                if (pickup && delivery)
                {
                    if (rows == null) return true;
                    reachable = true;
                }
            }
            if (rows != null)
            {
                rows.Sort(StringComparer.Ordinal);
                Report(patient, "groundReach=False clinic=" + clinic.gameObject.GetInstanceID() + " accepted=" + reachable + " " + (rows.Count == 0 ? "no robots" : string.Join(";", rows.ToArray())), false);
            }
            return reachable;
        }

        // Snapshot the clinic's native approach cells on chore construction.
        // The worker precondition below only reads the snapshot and native path grid.
        private static void AfterRescueConstructor(RescueIncapacitatedChore __instance, IStateMachineTarget __0, GameObject __1)
        {
            var hospitalSkillGateText = HospitalSkillGate;
            hospitalSkillGateText.description = RdsLocalization.Get("rescue.requirement.medical_skill", "Medical Assistance learned");
            __instance.AddPrecondition(hospitalSkillGateText, null);
            if (!installed || __1 == null) return;
            var patient = __0 as BeIncapacitatedChore;
            var bed = patient != null ? patient.GetChosenClinic() : __1.GetSMI<BeIncapacitatedChore.StatesInstance>()?.master.GetChosenClinic();
            var clinic = bed == null ? null : bed.GetComponent<Clinic>();
            if (clinic == null) return;
            IApproachable target = clinic;
            var cells = target.GetOffsets().Select(o => Grid.OffsetCell(target.GetCell(), o)).Where(c => Grid.IsValidCell(c)).Distinct().ToArray();
            var reachAssignedClinicText = ReachAssignedClinic;
            reachAssignedClinicText.description = RdsLocalization.Get("rescue.requirement.reach_clinic", "Reach assigned medical cot");
            __instance.AddPrecondition(reachAssignedClinicText, cells);
            var plan = new HospitalPlan(__instance, __1, bed, cells);
            Plans.Add(__instance, plan);
            var selectHospitalRobotText = SelectHospitalRobot;
            selectHospitalRobotText.description = RdsLocalization.Get("rescue.requirement.hospital_robot", "Assigned energy-capable hospital robot");
            __instance.AddPrecondition(selectHospitalRobotText, plan);
            if (DuplicantRescueDiagnostics.Enabled)
                Debug.Log("[RobotDockingStation] DuplicantRescue hospital chore created patient=" + __1.GetInstanceID() + " clinic=" + bed.GetInstanceID() + " groundReach=" + (__1.GetComponent<Navigator>()?.CanReach(target) ?? false) + " approachCells=" + cells.Length);
        }

        // Selection runs only on the simulation thread, after native chore creation.
        // The native bed assignment and human worker eligibility remain unchanged.
        private sealed class HospitalPlan
        {
            internal readonly RescueIncapacitatedChore Task;
            internal readonly GameObject Patient, Bed;
            internal readonly int[] Cells;
            internal GameObject Robot;
            internal string LastReport;
            internal HospitalPlan(RescueIncapacitatedChore task, GameObject patient, GameObject bed, int[] cells)
            { Task = task; Patient = patient; Bed = bed; Cells = cells; }
        }
        private static readonly ConditionalWeakTable<GameObject, HospitalPlan> Reservations = new ConditionalWeakTable<GameObject, HospitalPlan>();
        private static readonly ConditionalWeakTable<RescueIncapacitatedChore, HospitalPlan> Plans = new ConditionalWeakTable<RescueIncapacitatedChore, HospitalPlan>();

        private static void Release(HospitalPlan plan)
        {
            if (!ReferenceEquals(plan.Robot, null) && Reservations.TryGetValue(plan.Robot, out var owner) && ReferenceEquals(owner, plan))
                Reservations.Remove(plan.Robot);
            plan.Robot = null;
        }
        internal static void ReleaseReservation(RescueIncapacitatedChore task)
        {
            if (Plans.TryGetValue(task, out var plan)) Release(plan);
        }
        internal static void RobotUnavailable(GameObject robot)
        {
            if (!ReferenceEquals(robot, null) && Reservations.TryGetValue(robot, out var plan)) Release(plan);
        }
        internal static bool ReservedForOther(GameObject robot, GameObject patient)
        {
            if (ReferenceEquals(robot, null) || !Reservations.TryGetValue(robot, out var plan)) return false;
            if (plan.Task.isComplete || plan.Patient == null || plan.Bed == null || robot == null || plan.Patient.HasTag(GameTags.Dead))
            { Release(plan); return false; }
            // An active native rescue keeps its owner; pending invalid reservations are released.
            if (!plan.Task.InProgress() && !TryRoute(plan, robot, out _, out _, out _, out _))
            { Release(plan); return false; }
            return plan.Patient != patient;
        }
        private static bool TryRoute(HospitalPlan plan, GameObject go, out int pickup, out int delivery, out float charge, out float required, long bestTotal = long.MaxValue)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.HospitalRoute);
            pickup = delivery = -1; charge = required = 0f;
            if (go == null || plan.Patient == null || plan.Bed == null || plan.Patient.HasTag(GameTags.Dead) ||
                plan.Patient.HasTag(GameTags.Stored) || go.GetMyWorldId() != plan.Patient.GetMyWorldId() ||
                plan.Bed.GetMyWorldId() != plan.Patient.GetMyWorldId() || go.GetComponent<FetchDrone>() == null ||
                go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) || go.HasTag(GameTags.Creatures.Die)) return false;
            var installation = go.GetComponent<BoosterInstallation>();
            if (installation == null || !installation.Alive || !installation.HasSkill(15) || installation.DockReturnRequested || installation.DismantleRequested ||
                EvacuateSuffocatedChore.ReservedForOther(go, null)) return false;
            var current = go.GetComponent<ChoreDriver>()?.GetCurrentChore();
            if (current != null && current.InProgress() && (current is RescueIncapacitatedChore || current is EvacuateSuffocatedChore) && !ReferenceEquals(current, plan.Task)) return false;
            var chosen = plan.Patient.GetSMI<BeIncapacitatedChore.StatesInstance>()?.master.GetChosenClinic();
            if (chosen != plan.Bed) return false;
            var nav = go.GetComponent<Navigator>();
            int start = Grid.PosToCell(plan.Patient);
            if (nav == null || nav.NavGrid == null || !Grid.IsValidCell(start) || !nav.NavGrid.NavTable.IsValid(start, NavType.Hover)) return false;
            charge = EvacuationDestinationDiagnostics.AvailableCharge(go);
            if (charge <= 0f) return false;
            pickup = nav.GetNavigationCost(start);
            if (pickup < 0) return false;
            // Only fresh selection supplies a bound; reservations are fully revalidated.
            if ((long)pickup > bestTotal) return false;
            var abilities = nav.GetCurrentAbilities();
            if (abilities == null) return false;
            var assignable = plan.Bed.GetComponent<Assignable>();
            if (assignable == null) return false;
            var targets = new Dictionary<int, Assignable>();
            foreach (int cell in plan.Cells)
                if (Grid.IsValidCell(cell) && !Grid.IsSolidCell(cell) && Grid.WorldIdx[cell] == Grid.WorldIdx[start] && nav.GetNavigationCost(cell) >= 0)
                    targets[cell] = assignable;
            if (targets.Count == 0) return false;
            var query = new HospitalCellQuery(targets);
            PathFinder.Run(nav.NavGrid, abilities, new PathFinder.PotentialPath(start, NavType.Hover, PathFinder.PotentialPath.Flags.None), query);
            if (query.Bed == null) return false;
            delivery = query.Cost;
            return RescueActivity.TryEstimate(go, (long)pickup + delivery, out required, true) && charge >= required;
        }
        private static void ReportPlan(HospitalPlan plan, string value)
        {
            if (!DuplicantRescueDiagnostics.Enabled || plan.LastReport == value) return;
            plan.LastReport = value;
            Debug.Log("[RobotDockingStation] DuplicantRescue hospital selection patient=" + plan.Patient.GetInstanceID() + " " + value);
        }
        private static readonly Chore.Precondition HospitalSkillGate = new Chore.Precondition
        {
            id = "RDSHospitalSkill", description = "Medical Assistance learned", canExecuteOnAnyThread = false,
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                var go = context.consumerState == null ? null : context.consumerState.gameObject;
                return go != null && (go.GetComponent<FetchDrone>() == null ||
                    (go.GetComponent<BoosterInstallation>()?.HasSkill(15) ?? false));
            }
        };
        private static readonly Chore.Precondition SelectHospitalRobot = new Chore.Precondition
        {
            id = "RDSHospitalAssignedRobot", description = "Assigned energy-capable hospital robot", canExecuteOnAnyThread = false,
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                var go = context.consumerState == null ? null : context.consumerState.gameObject;
                if (go == null) return false;
                if (go.GetComponent<FetchDrone>() == null || context.chore.InProgress()) return true;
                var plan = (HospitalPlan)data;
                if (plan.Task.isComplete || plan.Patient == null || plan.Bed == null) { Release(plan); return false; }
                if (plan.Robot != null && TryRoute(plan, plan.Robot, out _, out _, out _, out _)) return plan.Robot == go;
                Release(plan);
                long best = long.MaxValue;
                float bestCharge = 0f, bestRequired = 0f;
                int bestPickup = 0, bestDelivery = 0, rejected = 0, routePruned = 0;
                GameObject winner = null;
                foreach (var robot in BoosterInstallation.Live)
                {
                    if (robot == null || !robot.Alive || !robot.HasSkill(15)) continue;
                    var candidate = robot.gameObject;
                    if (candidate == null || ReservedForOther(candidate, null)) continue;
                    if (!TryRoute(plan, candidate, out int pickup, out int delivery, out float charge, out float required, best))
                    {
                        if ((long)pickup > best) routePruned++;
                        else if (required > charge && required > 0f) rejected++;
                        continue;
                    }
                    long total = (long)pickup + delivery;
                    if (winner != null && (total > best || (total == best && (charge < bestCharge ||
                        (charge == bestCharge && candidate.GetInstanceID() >= winner.GetInstanceID()))))) continue;
                    winner = candidate; best = total; bestCharge = charge; bestRequired = required;
                    bestPickup = pickup; bestDelivery = delivery;
                }
                if (winner == null) { ReportPlan(plan, "result=noEligibleRobot energyRejected=" + rejected + " routePruned=" + routePruned); return false; }
                plan.Robot = winner; Reservations.Add(winner, plan);
                ReportPlan(plan, "result=reserved robot=" + winner.GetInstanceID() + " clinic=" + plan.Bed.GetInstanceID() +
                    " pickupCost=" + bestPickup + " deliveryCost=" + bestDelivery + " totalCost=" + best +
                    " chargeJ=" + bestCharge.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                    " requiredJ=" + bestRequired.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + " energyRejected=" + rejected + " routePruned=" + routePruned);
                return winner == go;
            }
        };

        private static readonly Chore.Precondition ReachAssignedClinic = new Chore.Precondition
        {
            id = "RDSReachAssignedClinic",
            description = "Reach assigned medical cot",
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                if (context.chore.InProgress()) return true;
                var nav = context.consumerState == null ? null : context.consumerState.navigator;
                if (ReferenceEquals(nav, null) || !(data is int[] cells)) return false;
                foreach (int cell in cells) if (nav.GetNavigationCost(cell) >= 0) return true;
                return false;
            }
        };
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Native countdown callback: plan evacuation without modifying respiration.
    [HarmonyPatch(typeof(SuffocationMonitor), "UpdateTimeUntilDeath")]
    internal static class EvacuationDestinationDiagnostics
    {
        private sealed class Trace { internal int Bucket = int.MinValue; internal string Last; }
        private static readonly ConditionalWeakTable<SuffocationMonitor.Instance, Trace> Traces = new ConditionalWeakTable<SuffocationMonitor.Instance, Trace>();

        private sealed class SafeDestinationQuery : PathFinderQuery
        {
            private readonly OxygenBreather breather;
            private readonly int origin;
            private readonly List<Navigator> medics;
            private readonly float minTemperature, maxTemperature;
            private readonly HashSet<int> excluded;
            internal int ThermalRejected;
            private readonly SafeResuscitateCellQuery safe = new SafeResuscitateCellQuery();
            internal int Cell = Grid.InvalidCell, Cost = int.MaxValue, MedicId, MedicCost;
            internal SafeDestinationQuery(OxygenBreather breather, int origin, List<Navigator> medics,
                float minTemperature, float maxTemperature, HashSet<int> excluded = null)
            {
                this.breather = breather; this.origin = origin; this.medics = medics;
                this.minTemperature = minTemperature; this.maxTemperature = maxTemperature; this.excluded = excluded;
            }

            // Conservative projection of the patient's native damage thresholds at the
            // two cells used by SafeResuscitateCellQuery. Do not change temperature or health.
            private bool IsThermallySafe(int cell)
            {
                int head = Grid.CellAbove(cell);
                if (!Grid.IsValidCell(head) || Grid.WorldIdx[head] != Grid.WorldIdx[origin]) return false;
                float feetTemp = Grid.Temperature[cell], headTemp = Grid.Temperature[head];
                return feetTemp >= minTemperature && feetTemp <= maxTemperature &&
                    headTemp >= minTemperature && headTemp <= maxTemperature;
            }

            internal bool IsSafe(int cell, out int medicId, out int medicCost)
            {
                medicId = 0; medicCost = int.MaxValue;
                if (!Grid.IsValidCell(cell) || Grid.WorldIdx[cell] != Grid.WorldIdx[origin]) return false;
                // Ask the native query to evaluate this cell in isolation; do not reuse its prior best cell.
                safe.Reset(breather).IsMatch(cell, Grid.InvalidCell, 0);
                if (safe.GetResultCell() != cell) return false;
                if (!IsThermallySafe(cell)) { ThermalRejected++; return false; }
                foreach (var nav in medics)
                {
                    int cost = nav.GetNavigationCost(cell);
                    if (cost >= 0 && cost < medicCost)
                    { medicCost = cost; medicId = nav.gameObject.GetInstanceID(); }
                }
                return medicCost != int.MaxValue;
            }

            public override bool IsMatch(int cell, int parent_cell, int cost)
            {
                if ((excluded != null && excluded.Contains(cell)) || !IsSafe(cell, out int medicId, out int medicCost)) return false;
                Cell = cell; Cost = cost; MedicId = medicId; MedicCost = medicCost;
                return true; // PathFinder's native priority queue visits lowest cost first.
            }
        }

        private static void Postfix(SuffocationMonitor.Instance smi)
        {
            if (smi == null) return;
            try
            {
                var patient = smi.gameObject;
                if (patient == null || patient.HasTag(GameTags.Dead) || patient.HasTag(GameTags.Stored) ||
                    !patient.HasTag(GameTags.SuffocatingIncapacitated)) return;
                var record = patient.GetComponent<EvacuationPatient>();
                if (record == null) return;
                if (record.Native == null || record.Native.isComplete)
                {
                    if (record.Task != null) record.CancelTask("native suffocation chore unavailable");
                    return;
                }
                if (record.Native.InProgress())
                {
                    if (!record.Active && record.Task != null) record.CancelTask("native rescuer started");
                    return;
                }
                if (record.Task != null && !record.Task.isComplete && record.Task.InProgress()) return;
                // Reuse the native countdown callback; sample at most once per five native seconds.
                // No scheduler, persistent state or change to the survival countdown.
                var trace = Traces.GetValue(smi, _ => new Trace());
                int bucket = Mathf.FloorToInt(smi.GetTimeUntilDeath(smi) / 5f);
                if (trace.Bucket == bucket) return;
                trace.Bucket = bucket;
                if (record.Task != null && !record.Task.isComplete && record.Task.CanKeepReservation()) return;
                if (record.Task != null && !record.Task.isComplete)
                    record.CancelTask("evacuation reservation no longer viable");
                string result = Evaluate(patient, out var plan);
                if (plan != null && (record.Task == null || record.Task.isComplete))
                    record.Task = new EvacuateSuffocatedChore(record.Native.target, record, plan);
                if (!DuplicantRescueDiagnostics.Enabled) return;
                // Moving medics, changing costs and temperature decimals are not new outcomes.
                // Keep the first full diagnostic for each stable selection/status.
                string key = StableResult(result);
                if (trace.Last == key) return;
                trace.Last = key;
                Debug.Log("[RobotDockingStation] DuplicantRescue evacuation preview patient=" + patient.GetInstanceID() + " " + result);
            }
            catch (Exception ex)
            {
                var trace = Traces.GetValue(smi, _ => new Trace());
                string error = ex.GetType().Name + ": " + ex.Message;
                if (trace.Last == error) return;
                trace.Last = error;
                Debug.LogWarning("[RobotDockingStation] DuplicantRescue evacuation preview failed: " + error);
            }
        }

        private static string StableResult(string result)
        {
            var parts = result.Split(' ');
            return string.Join(" ", Array.FindAll(parts, p =>
                p.StartsWith("result=", StringComparison.Ordinal) ||
                p.StartsWith("origin=", StringComparison.Ordinal) ||
                p.StartsWith("cell=", StringComparison.Ordinal) ||
                p.StartsWith("destination=", StringComparison.Ordinal)));
        }

        internal sealed class Plan { internal GameObject Robot; internal int Cell; internal int DeliveryCost; }

        // Read the actual installed native battery, not nominal capacity or spare batteries.
        internal static float AvailableCharge(GameObject robot)
        {
            var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
            var bank = monitor == null ? null : monitor.electrobank;
            float charge = bank == null ? 0f : bank.Charge;
            return float.IsNaN(charge) || float.IsInfinity(charge) || charge <= 0f ? 0f : charge;
        }

        internal static bool IsSafeAt(GameObject patient, int cell)
        {
            if (!Grid.IsValidCell(cell) || Grid.WorldIdx[cell] != patient.GetMyWorldId()) return false;
            var breather = patient.GetComponent<OxygenBreather>();
            var thermal = patient.GetSMI<ScaldingMonitor.Instance>();
            if (breather == null || thermal == null) return false;
            var medics = FindMedics(patient, out _);
            return new SafeDestinationQuery(breather, cell, medics, thermal.GetScoldingThreshold(),
                thermal.GetScaldingThreshold()).IsSafe(cell, out _, out _);
        }

        private static List<Navigator> FindMedics(GameObject patient, out int rejectedMedics)
        {
            int world = patient.GetMyWorldId();
            var medics = new List<Navigator>();
            rejectedMedics = 0;
            foreach (var minion in Components.LiveMinionIdentities.Items)
            {
                if (minion == null) continue;
                var go = minion.gameObject;
                if (go == patient || go.GetMyWorldId() != world || go.HasTag(GameTags.Dead) ||
                    go.GetComponent<FetchDrone>() != null) continue;
                if (go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Incapacitated) ||
                    go.HasTag(GameTags.SuffocatingIncapacitated)) { rejectedMedics++; continue; }
                var health = go.GetComponent<Health>();
                var breathing = go.GetSMI<SuffocationMonitor.Instance>();
                if (health == null || health.IsDefeated() || breathing == null ||
                    breathing.HasSuffocated() || breathing.IsSuffocating())
                { rejectedMedics++; continue; }
                var nav = go.GetComponent<Navigator>();
                if (nav != null) medics.Add(nav);
                else rejectedMedics++;
            }
            return medics;
        }

        internal static string Evaluate(GameObject patient, out Plan plan, GameObject onlyRobot = null, int originOverride = -1, HashSet<int> excluded = null)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.EvacuationEvaluate);
            plan = null;
            int start = Grid.IsValidCell(originOverride) ? originOverride : Grid.PosToCell(patient);
            int world = patient.GetMyWorldId();
            var breather = patient.GetComponent<OxygenBreather>();
            if (!Grid.IsValidCell(start) || breather == null) return "result=invalidPatient";
            var thermal = patient.GetSMI<ScaldingMonitor.Instance>();
            if (thermal == null) return "result=noThermalProfile";
            float minTemperature = thermal.GetScoldingThreshold();
            float maxTemperature = thermal.GetScaldingThreshold();
            if (float.IsNaN(minTemperature) || float.IsNaN(maxTemperature) ||
                float.IsInfinity(minTemperature) || float.IsInfinity(maxTemperature) ||
                minTemperature <= 0f || maxTemperature <= minTemperature) return "result=noThermalProfile";
            var medics = FindMedics(patient, out int rejectedMedics);
            if (medics.Count == 0) return "result=noGroundRescuers rejectedMedics=" + rejectedMedics;
            var originCheck = new SafeDestinationQuery(breather, start, medics, minTemperature, maxTemperature);
            if (onlyRobot == null && originCheck.IsSafe(start, out int originMedic, out _))
                return "result=alreadySafe cell=" + start + " groundRescuer=" + originMedic;

            int eligible = 0, pickup = 0, thermalRejected = 0, batteryRejected = 0;
            long bestTotal = long.MaxValue;
            int bestPickup = 0;
            float bestCharge = 0f, bestRequired = 0f;
            int energyRejected = 0, routePruned = 0;
            int bestCost = int.MaxValue, bestCell = Grid.InvalidCell, bestRobot = 0, bestMedic = 0, bestMedicCost = 0;
            GameObject bestRobotObject = null;
            foreach (var robot in BoosterInstallation.Live)
            {
                if (robot == null || !robot.Alive || !robot.HasSkill(19) || robot.DockReturnRequested || robot.DismantleRequested) continue;
                if (onlyRobot != null && robot.gameObject != onlyRobot) continue;
                var go = robot.gameObject;
                if (go == null || go.GetMyWorldId() != world || go.GetComponent<FetchDrone>() == null ||
                    go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) ||
                    go.HasTag(GameTags.Creatures.Die)) continue;
                var nav = go.GetComponent<Navigator>();
                if (nav == null || nav.NavGrid == null || EvacuateSuffocatedChore.ReservedForOther(go, patient)) continue;
                if (onlyRobot == null && (HospitalAirRescue.ReservedForOther(go, null) || RescueActivity.Active(go))) continue;
                float charge = AvailableCharge(go);
                if (charge <= 0f) { batteryRejected++; continue; }
                eligible++;
                int pickupCost = nav.GetNavigationCost(start);
                if (pickupCost < 0) continue;
                pickup++;
                // Delivery costs are nonnegative; equality preserves the tie-break.
                if ((long)pickupCost > bestTotal) { routePruned++; continue; }
                var grid = nav.NavGrid;
                var abilities = nav.GetCurrentAbilities();
                if (abilities == null || !grid.NavTable.IsValid(start, NavType.Hover)) continue;
                var query = new SafeDestinationQuery(breather, start, medics, minTemperature, maxTemperature, excluded);
                using (PerformanceProbe.Begin(PerfMetric.EvacuationNativePath))
                    PathFinder.Run(grid, abilities, new PathFinder.PotentialPath(start, NavType.Hover, PathFinder.PotentialPath.Flags.None), query);
                thermalRejected += query.ThermalRejected;
                if (!Grid.IsValidCell(query.Cell) || !nav.CanReach(query.Cell)) continue;
                // Compare complete native navigation costs; prefer more remaining energy on ties.
                long total = (long)pickupCost + query.Cost;
                float required = 0f;
                // Do not abandon a carried victim merely because the estimate is conservative.
                if (onlyRobot == null && (!RescueActivity.TryEstimate(go, total, out required) || charge < required))
                { energyRejected++; continue; }
                if (total > bestTotal || (total == bestTotal && (charge < bestCharge ||
                    (charge == bestCharge && go.GetInstanceID() >= bestRobot)))) continue;
                bestTotal = total; bestPickup = pickupCost; bestCharge = charge; bestRequired = required;
                bestCost = query.Cost; bestCell = query.Cell; bestRobot = go.GetInstanceID(); bestRobotObject = go;
                bestMedic = query.MedicId; bestMedicCost = query.MedicCost;
            }
            if (!Grid.IsValidCell(bestCell))
                return "result=" + (pickup == 0 ? "noPickupRoute" : energyRejected > 0 ? "insufficientEstimatedEnergy" : "noSafeDeliveryRoute") + " eligible=" + eligible + " pickup=" + pickup +
                    " thermalRejected=" + thermalRejected + " rejectedMedics=" + rejectedMedics + " batteryRejected=" + batteryRejected + " energyRejected=" + energyRejected + " routePruned=" + routePruned;
            plan = new Plan { Robot = bestRobotObject, Cell = bestCell, DeliveryCost = bestCost };
            return "result=destinationFound origin=" + start + " destination=" + bestCell + " airCost=" + bestCost +
                " pickupCost=" + bestPickup + " totalCost=" + bestTotal + " chargeJ=" + bestCharge.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                " requiredJ=" + bestRequired.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                " robot=" + bestRobot + " groundRescuer=" + bestMedic + " groundCost=" + bestMedicCost +
                " feetK=" + Grid.Temperature[bestCell].ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                " headK=" + Grid.Temperature[Grid.CellAbove(bestCell)].ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                " minK=" + minTemperature.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                " maxK=" + maxTemperature.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) +
                " thermalRejected=" + thermalRejected + " rejectedMedics=" + rejectedMedics + " batteryRejected=" + batteryRejected + " energyRejected=" + energyRejected + " routePruned=" + routePruned;
        }
    }
}

using System;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Shared opt-in logging flag. Reservation lifecycle hooks below are operational.
    internal static class DuplicantRescueDiagnostics
    {
        internal static bool Enabled => GlobalOptions.Current.VerboseDiagnostics || DebugCharge.InstantBuildActive;
    }

    [HarmonyPatch(typeof(RescueIncapacitatedChore), "Begin")]
    internal static class DuplicantRescueBeginDiagnostics
    {
        private static void Prefix(RescueIncapacitatedChore __instance, Chore.Precondition.Context __0)
        {
            HospitalAirRescue.ReleaseReservation(__instance);
            if (!DuplicantRescueDiagnostics.Enabled) return;
            var go = __0.consumerState == null ? null : __0.consumerState.gameObject;
            if (go != null && go.GetComponent<FetchDrone>() != null)
                Debug.Log("[RobotDockingStation] DuplicantRescue native begin robot=" + go.GetInstanceID());
        }
    }

    [HarmonyPatch(typeof(RescueIncapacitatedChore), "End")]
    internal static class DuplicantRescueEndDiagnostics
    {
        private static void Prefix(RescueIncapacitatedChore __instance)
        {
            HospitalAirRescue.ReleaseReservation(__instance);
            if (!DuplicantRescueDiagnostics.Enabled) return;
            try
            {
                var go = __instance.smi.sm.rescuer.Get(__instance.smi);
                if (go != null && go.GetComponent<FetchDrone>() != null)
                    Debug.Log("[RobotDockingStation] DuplicantRescue native end robot=" + go.GetInstanceID());
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] DuplicantRescue end diagnostic failed: " + ex.Message); }
        }
    }
}

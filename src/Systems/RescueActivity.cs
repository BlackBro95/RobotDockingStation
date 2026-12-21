using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    internal static class RescueActivity
    {
        internal const float SpeedLimit = 9f, Effort = 1.25f, ExperienceRate = 5f;
        internal const float SafetyMargin = 1.20f, HandlingSeconds = 5f;
        internal static bool Active(GameObject go)
        {
            if (go == null || go.GetComponent<FetchDrone>() == null) return false;
            var robot = go.GetComponent<BoosterInstallation>();
            if (robot == null || !robot.Alive || go.HasTag(GameTags.Stored) ||
                go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) || Parking.IsParked(go)) return false;
            var driver = go.GetComponent<ChoreDriver>();
            var chore = driver == null ? null : driver.GetCurrentChore();
            return chore != null && chore.InProgress() && (chore is RescueIncapacitatedChore || chore is EvacuateSuffocatedChore);
        }
        private static bool Hospital(GameObject go) => go.GetComponent<ChoreDriver>()?.GetCurrentChore() is RescueIncapacitatedChore;
        private static float HospitalSpeed(BoosterInstallation robot) => robot.HasSkill(17) ? 2f : robot.HasSkill(16) ? 1.5f : 1f;
        internal static float EmergencySpeed(BoosterInstallation robot) => robot.HasSkill(21) ? 3f : robot.HasSkill(20) ? 2f : 1f;
        internal static float ReserveFactor(BoosterInstallation robot, bool hospital) => !hospital && robot.HasSkill(22) ? 1.05f : SafetyMargin;
        private static float RouteEffort(BoosterInstallation robot, bool hospital) => hospital
            ? (robot.HasSkill(18) || HospitalSpeed(robot) <= 1f ? 1f : Effort)
            : (EmergencySpeed(robot) <= 1f ? 1f : Effort);
        private static bool AirTransition(NavGrid.Transition t) => t.isLooping && t.start == NavType.Hover && t.end == NavType.Hover;
        internal static float MovementFactor(GameObject go)
        {
            var nav = go.GetComponent<Navigator>();
            if (nav == null || !nav.IsMoving() || nav.defaultSpeed <= 0f || nav.transitionDriver == null) return 1f;
            var transition = nav.transitionDriver.GetTransition;
            if (transition == null || !AirTransition(transition.navGridTransition)) return 1f;
            float ratio = transition.speed / nav.defaultSpeed;
            var robot = go.GetComponent<BoosterInstallation>();
            return ratio > 1f && robot != null ? ratio * RouteEffort(robot, Hospital(go)) : 1f;
        }
        internal static void AwardExperience(RobotElectroBankMonitor.Instance smi, float dt)
        {
            if (smi == null || dt <= 0f || smi.electrobank == null || smi.electrobank.Charge <= 0f || !Active(smi.gameObject)) return;
            var robot = smi.gameObject.GetComponent<BoosterInstallation>();
            if (robot != null) robot.AddWorkExperience(dt, ExperienceRate);
        }
        // Native flight costs are weights, not metres. For the known grid, each
        // link has cost >= its axis displacement; use raw cost as a conservative
        // distance proxy, not a measured ETA. Allow normal-speed swim transitions
        // and worst-case existing cargo surcharge. Do not use current task load.
        internal static bool TryEstimate(GameObject go, long routeCost, out float required, bool hospital = false)
        {
            required = 0f;
            var nav = go.GetComponent<Navigator>();
            var robot = go.GetComponent<BoosterInstallation>();
            var smi = go.GetSMI<RobotElectroBankMonitor.Instance>();
            if (nav == null || robot == null || smi == null || smi.bankAmount == null || routeCost < 0) return false;
            float speed = nav.defaultSpeed, watts = Mathf.Abs(smi.bankAmount.GetDelta()) * robot.EnergyMultiplier;
            if (speed <= 0f || float.IsNaN(speed) || float.IsInfinity(speed) || watts <= 0f || float.IsNaN(watts) || float.IsInfinity(watts)) return false;
            // Speed multiplier cancels out in distance energy; Effort covers the
            // accelerated leg. 20% cargo allowance and skill-dependent reserve are separate.
            // The route score does not expose the wet fraction. For sealed robots,
            // conservatively budget the entire route at the slower of wet and
            // emergency flight energy per distance until segment data is available.
            float effort = RouteEffort(robot, hospital);
            float routeEffort = robot.HasSkill(10) ? Mathf.Max(effort, 1f / AquaticNavigation.SpeedFactor(robot)) : effort;
            required = (routeCost / speed * watts * routeEffort * 1.2f + HandlingSeconds * watts * 1.2f) * ReserveFactor(robot, hospital);
            return !float.IsNaN(required) && !float.IsInfinity(required);
        }
        internal static float FlightSpeed(Navigator nav, NavGrid.Transition transition, float normal)
        {
            if (nav == null || normal <= 0f || float.IsNaN(normal) || float.IsInfinity(normal) || !AirTransition(transition) || !Active(nav.gameObject)) return normal;
            var robot = nav.GetComponent<BoosterInstallation>();
            if (robot == null) return normal;
            float factor = Hospital(nav.gameObject) ? HospitalSpeed(robot) : EmergencySpeed(robot);
            return Mathf.Max(normal, Mathf.Min(SpeedLimit, normal * factor));
        }
    }

    // Native driver copies the supplied speed into the individual transition.
    // Never modify the persistent navigator baseline or global navigation grid.
    [HarmonyPatch(typeof(TransitionDriver), nameof(TransitionDriver.BeginTransition), new[] { typeof(Navigator), typeof(NavGrid.Transition), typeof(float) })]
    internal static class RescueFlightTransition
    {
        private static void Prefix(Navigator __0, NavGrid.Transition __1, ref float __2)
        {
            // Aquatic penalty takes precedence over emergency acceleration.
            // The native Hover grid also allows liquid cells, so NavType alone
            // cannot identify a submerged movement.
            if (AquaticNavigation.TryGetWetMovement(__0, __1, out var robot))
            {
                float factor = AquaticNavigation.SpeedFactor(robot);
                float original = __2;
                __2 *= factor;
                if (robot != null) robot.RecordAquaticMovement(original, __2, factor);
                return;
            }
            __2 = RescueActivity.FlightSpeed(__0, __1, __2);
        }
    }
}

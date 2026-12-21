using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    internal struct ExperienceSample
    {
        internal BoosterInstallation Robot;
        internal float Rate;
        internal float RealSeconds;
        internal float PassedSeconds;
        internal float WorkMultiplier;
        internal Workable Work;
        internal bool Submerged;
    }
    internal static class ExperienceRates
    {
        internal static float ForWork(Workable work)
        {
            if (work is Diggable) return ActivityPower.IsHardDig(work) ? 3.6f : 3f;
            if (work is Constructable || work is Deconstructable || work is Demolishable) return 2.4f;
            if (work is Moppable || work is EmptyConduitWorkable) return 2f;
            if (work is BoosterServiceWorkable) return 3.6f;
            return 0f;
        }
    }
    // No scheduler: reuse the existing native StandardWorker work tick.
    // WorkerBase declares Work(float), GetState and GetWorkable; FetchDroneConfig
    // attaches StandardWorker. Concrete tick behavior still needs runtime validation.
    [HarmonyPatch(typeof(StandardWorker), nameof(WorkerBase.Work), new[] { typeof(float) })]
    internal static class WorkExperience
    {
        // Shared read-only eligibility for the native tick and fleet telemetry.
        internal static bool TryGetEligibleWork(StandardWorker worker, BoosterInstallation robot, out Workable work, out float rate)
        {
            work = null;
            rate = 0f;
            if (worker == null || !worker.IsFetchDrone() || worker.GetState() != WorkerBase.State.Working) return false;
            if (robot == null || !robot.Alive || RescueActivity.Active(robot.gameObject)) return false;
            work = worker.GetWorkable();
            rate = ExperienceRates.ForWork(work);
            if (rate <= 0f) return false;
            var go = robot.gameObject;
            if (go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) || Parking.IsParked(go)) return false;
            var monitor = go.GetSMI<RobotElectroBankMonitor.Instance>();
            return monitor != null && monitor.electrobank != null && !(monitor.electrobank.Charge <= 0f);
        }
        private static void Prefix(StandardWorker __instance, ref float __0, out ExperienceSample __state)
        {
            __state = default(ExperienceSample);
            if (!__instance.IsFetchDrone() || __0 <= 0f || __instance.GetState() != WorkerBase.State.Working) return;
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (!TryGetEligibleWork(__instance, robot, out var work, out float rate)) return;
            // Preserve real simulation seconds for XP; only the native work tick is accelerated.
            bool submerged = AquaticWorkPermission.IsSubmergedTechnicalWork(__instance, work, robot);
            float multiplier = AquaticWorkPermission.WorkMultiplier(robot, submerged);
            __state = new ExperienceSample { Robot = robot, Rate = rate, RealSeconds = __0, WorkMultiplier = multiplier, Work = work, Submerged = submerged };
            __0 *= multiplier;
            __state.PassedSeconds = __0;
        }

        private static void Postfix(WorkerBase.WorkResult __result, ExperienceSample __state)
        {
            if (__state.Robot != null && (__result == WorkerBase.WorkResult.InProgress || __result == WorkerBase.WorkResult.Success))
            {
                __state.Robot.RecordIndustrialWork(__state.Work, __state.RealSeconds, __state.PassedSeconds, __state.WorkMultiplier, __state.Submerged);
                __state.Robot.AddWorkExperience(__state.RealSeconds, __state.Rate);
            }
        }
    }
    // FetchAreaChore is created by FetchChore.PrepareChore in the native game.
    // Navigation ticks count only loaded active logistics, not empty pickup travel, idle or dock travel.
    [HarmonyPatch(typeof(Navigator), "SimEveryTick", new[] { typeof(float) })]
    internal static class TransportExperience
    {
        private static void Prefix(Navigator __instance, float __0, out ExperienceSample __state)
        {
            __state = default(ExperienceSample);
            if (__0 <= 0f || !__instance.IsMoving()) return;
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null || !robot.Alive || robot.Experience >= BoosterInstallation.MaximumExperience) return;
            var go = robot.gameObject;
            var driver = go.GetComponent<ChoreDriver>();
            var chore = driver == null ? null : driver.GetCurrentChore();
            if (!(chore is FetchAreaChore || chore is FetchChore || chore is MovePickupableChore)) return;
            var worker = go.GetComponent<StandardWorker>();
            // Never count the same time in the native work and navigation hooks.
            if (worker == null || !worker.IsFetchDrone() || worker.GetState() == WorkerBase.State.Working) return;
            if (go.HasTag(GameTags.Stored) || go.HasTag(GameTags.Robots.Behaviours.NoElectroBank) || Parking.IsParked(go)) return;
            var monitor = go.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor == null || monitor.electrobank == null || monitor.electrobank.Charge <= 0f) return;
            if (!ActivityPower.TryReadCargo(go, out float occupancy)) return;
            __state = new ExperienceSample { Robot = robot, Rate = 1.8f * (1f + .2f * occupancy) };
        }

        private static void Postfix(float __0, ExperienceSample __state)
        {
            if (__state.Robot != null) __state.Robot.AddWorkExperience(__0, __state.Rate);
        }
    }
}

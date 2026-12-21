using System.Runtime.CompilerServices;
using Klei.AI;
using UnityEngine;

namespace RobotDockingStation
{
    // Read native worker state and cargo; no scheduler or saved state.
    internal static class ActivityPower
    {
        internal struct Rate
        {
            internal float Base, Activity, Load, Efficiency;
            internal float Watts => Base * Activity * (1f + Load) * Efficiency;
        }
        private sealed class Sources
        {
            internal StandardWorker Worker;
            internal Storage Cargo;
            internal AttributeInstance Carry;
            internal Sources(GameObject go)
            {
                Worker = go.GetComponent<StandardWorker>();
                Carry = Db.Get().Attributes.CarryAmount.Lookup(go.GetComponent<BoosterInstallation>());
                foreach (var storage in go.GetComponents<Storage>())
                    if (storage.dropOnLoad && storage.storageID != GameTags.ChargedPortableBattery && storage.storageID != BoosterInstallation.SlotId)
                    { Cargo = storage; break; }
            }
        }
        private static readonly ConditionalWeakTable<GameObject, Sources> Cache = new ConditionalWeakTable<GameObject, Sources>();
        // Shared with logistics XP. Empty cargo must not grant transport XP.
        internal static bool TryReadCargo(GameObject go, out float occupancy)
        {
            occupancy = 0f;
            var sources = Cache.GetValue(go, key => new Sources(key));
            if (sources.Cargo == null) return false;
            float mass = sources.Cargo.MassStored();
            if (mass <= 0f) return false;
            float limit = sources.Carry == null ? 0f : sources.Carry.GetTotalValue();
            if (limit > 0f) occupancy = Mathf.Clamp01(mass / limit);
            return true;
        }
        internal static bool IsHardDig(Workable work)
        {
            int cell = Grid.PosToCell(work);
            return Grid.IsValidCell(cell) && Grid.Element[cell].hardness >= 50;
        }
        internal static Rate Read(RobotElectroBankMonitor.Instance smi)
        {
            var rate = new Rate { Activity = 1f, Efficiency = 1f };
            if (smi == null || smi.electrobank == null || smi.electrobank.Charge <= 0f || smi.bankAmount == null || Parking.IsParked(smi.gameObject)) return rate;
            rate.Base = Mathf.Abs(smi.bankAmount.GetDelta());
            var go = smi.gameObject;
            var robot = go.GetComponent<BoosterInstallation>();
            if (robot == null || !robot.Alive || go.HasTag(GameTags.Stored)) return rate;
            rate.Efficiency = robot.EnergyMultiplier;
            var sources = Cache.GetValue(go, key => new Sources(key));
            var worker = sources.Worker;
            if (worker != null && worker.GetState() == WorkerBase.State.Working)
            {
                var work = worker.GetWorkable();
                if (work is Diggable)
                {
                    rate.Activity = IsHardDig(work) ? 1.8f : 1.5f;
                }
                else if (work is Constructable || work is Deconstructable || work is Demolishable) rate.Activity = 1.3f;
                else if (work is Moppable || work is EmptyConduitWorkable) rate.Activity = 1.2f;
                else if (work is BoosterServiceWorkable) rate.Activity = 1.4f;
            }
            if (TryReadCargo(go, out float occupancy)) rate.Load = .2f * occupancy;
            if (RescueActivity.Active(go))
                rate.Activity = RescueActivity.MovementFactor(go);
            return rate;
        }
    }
}

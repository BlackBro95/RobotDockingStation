using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using KSerialization;
using Klei.AI;
using UnityEngine;

namespace RobotDockingStation
{
    // Physical installation and event-driven digging permissions.
    [SerializationConfig(MemberSerialization.OptIn)]
    public sealed class BoosterInstallation : KMonoBehaviour, ISim1000ms
    {
        internal static readonly Tag SlotId = "RDSBoosterSlot";
        internal static readonly Tag[] Supported = {
            "Booster_Dig1", "Booster_Dig2", "Booster_Construct1", "Booster_Op2", "Booster_Tidy1"
        };
        [Serialize] private Tag desired;
        [Serialize] private bool stockChecked;
        [Serialize] private bool removalRequested;
        [Serialize] private Tag removalTag;
        [Serialize] private bool hibernationRequested;
        [Serialize] private bool repairRequested;
        [Serialize] private bool skillResetRequested;
        [Serialize] private bool dismantleRequested;
        [Serialize] private bool dismantleWorkCompleted;
        [Serialize] private bool dismantleFinalAuthorized;
        [Serialize] private bool dismantleCommitStarted;
        // Keep the integer field for compatibility with c0 saves.
        [Serialize] private int experience;
        [Serialize] private float experienceRemainder;
        // A missing version field in pre-Beta.3 saves is zero. Do not initialize
        // this serialized field to the current version: old saves need migration.
        [Serialize] private int experienceCurveVersion;
        private const int CurrentExperienceCurveVersion = 1;
        private const int LegacyMaximumExperience = 1580000;
        private static readonly int[] LegacyLevelThresholds = { 0, 2000, 5000, 10000, 20000, 35000, 55000, 80000, 110000, 150000, 200000, 260000, 330000, 410000, 500000, 600000, 710000, 830000, 960000, 1100000, 1250000, 1410000, LegacyMaximumExperience };
        internal const int MaximumExperience = 79200;
        private static readonly int[] LevelThresholds = { 0, 3000, 6000, 9000, 12000, 15000, 18000, 21000, 24600, 28200, 31800, 35400, 39000, 42600, 46200, 49800, 54000, 58200, 62400, 66600, 70800, 75000, MaximumExperience };

        // Pure conversion: preserve the legacy integer level and fractional
        // progress toward the next level, not the absolute XP denomination.
        internal static void ConvertLegacyExperience(int oldExperience, float oldRemainder, out int convertedExperience, out float convertedRemainder)
        {
            int xp = System.Math.Max(0, System.Math.Min(LegacyMaximumExperience, oldExperience));
            if (xp == LegacyMaximumExperience)
            {
                convertedExperience = MaximumExperience;
                convertedRemainder = 0f;
                return;
            }
            int index = 0;
            while (index + 1 < LegacyLevelThresholds.Length && xp >= LegacyLevelThresholds[index + 1]) index++;
            double fraction = oldExperience < 0 || float.IsNaN(oldRemainder) || float.IsInfinity(oldRemainder)
                ? 0d : System.Math.Max(0d, System.Math.Min(0.999999d, oldRemainder));
            int oldStart = LegacyLevelThresholds[index], oldSpan = LegacyLevelThresholds[index + 1] - oldStart;
            int newStart = LevelThresholds[index], newSpan = LevelThresholds[index + 1] - newStart;
            double scaled = ((xp - oldStart) + fraction) * newSpan / oldSpan;
            // Keep even floating-point boundary cases strictly inside the old level.
            int whole = System.Math.Min(newSpan - 1, System.Math.Max(0, (int)System.Math.Floor(scaled)));
            convertedExperience = newStart + whole;
            convertedRemainder = (float)System.Math.Max(0d, System.Math.Min(0.999999d, scaled - whole));
        }

        private void MigrateExperienceCurve()
        {
            if (experienceCurveVersion != 0) return;
            int old = experience;
            ConvertLegacyExperience(experience, experienceRemainder, out int converted, out float remainder);
            experience = converted;
            experienceRemainder = remainder;
            experienceCurveVersion = CurrentExperienceCurveVersion;
            if (old != 0 && GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] ExperienceCurve migrated robot=" + gameObject.GetInstanceID() +
                    " oldXP=" + old + " newXP=" + experience + " level=" + Level + " version=" + experienceCurveVersion);
        }
        internal int Experience => System.Math.Max(0, System.Math.Min(MaximumExperience, experience));
        internal int Level
        {
            get
            {
                for (int i = LevelThresholds.Length - 1; i >= 0; --i)
                    if (Experience >= LevelThresholds[i]) return i + 1;
                return 1;
            }
        }
        internal int NextLevelExperience => LevelThresholds[System.Math.Min(Level, LevelThresholds.Length - 1)];
        // IDs 0–14 unchanged; refund retired preview skills once per save.
        [Serialize] private bool supportSkillMigrationDone;
        internal const int SkillCount = 23;
        [Serialize] private int learnedSkills;
        internal int LearnedSkills => learnedSkills & ((1 << SkillCount) - 1);
        internal bool HasSkill(int id) => id >= 0 && id < SkillCount && (LearnedSkills & (1 << id)) != 0;
        internal int AvailableSkillPoints
        {
            get
            {
                int bits = LearnedSkills, spent = 0;
                while (bits != 0) { bits &= bits - 1; spent++; }
                return System.Math.Max(0, Level - spent);
            }
        }
        internal bool CanLearnSkill(int id) => Alive && !SkillResetRequested && !DismantleRequested && id >= 0 && id < SkillCount && !HasSkill(id) && AvailableSkillPoints > 0 && UpgradePreview.Requirements(id).All(HasSkill);
        internal bool TryLearnSkill(int id)
        {
            if (!CanLearnSkill(id)) return false;
            using var perfScope = PerformanceProbe.Begin(id == 10 ? PerfMetric.SkillLearnSealing : PerfMetric.SkillLearnOther);
            learnedSkills |= 1 << id;
            if (id == 2 || id == 3) RefreshIndustrialCargo();
            if (id == 4) RefreshSlotCapacity();
            if (id == 7 || id == 8) RefreshFlightSpeed();
            if (id == 10) { ApplySealingProtection(GetComponent<DrowningMonitor>()); AquaticNavigation.ReportRequest(this); }
            if (id == 15) WakeChoreSearch("hospital assistance learned");
            if (id == 19) WakeChoreSearch("first response learned");
            if (id == 14) WakeChoreSearch("amphibious operation learned");
            Debug.Log("[RobotDockingStation] Skill learned robot=" + gameObject.GetInstanceID() + " id=" + id + " points=" + AvailableSkillPoints);
            FleetMenu.NotifyBoosterChanged();
            return true;
        }
        internal bool SetTestMaximumLevel()
        {
            if (!Alive || !DebugCharge.InstantBuildActive || Experience == MaximumExperience) return false;
            experience = MaximumExperience;
            experienceRemainder = 0f;
            FleetMenu.NotifyBoosterChanged();
            Debug.Log("[RobotDockingStation] Debug max level robot=" + gameObject.GetInstanceID() + " xp=" + experience);
            return true;
        }

        // Native work ticks provide simulation seconds, not wall-clock time.
        internal void AddWorkExperience(float dt, float xpPerSecond)
        {
            if (!Alive || experience >= MaximumExperience || dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt) || xpPerSecond <= 0f || float.IsNaN(xpPerSecond) || float.IsInfinity(xpPerSecond)) return;
            float total = experienceRemainder + dt * xpPerSecond;
            int whole = (int)System.Math.Min(MaximumExperience - Experience, System.Math.Floor(total + 0.00001f));
            experienceRemainder = System.Math.Max(0f, total - whole);
            if (whole <= 0) return;
            int previousLevel = Level;
            experience = Experience + whole;
            if (experience >= MaximumExperience) experienceRemainder = 0f;
            if (Level != previousLevel)
            {
                FleetMenu.NotifyBoosterChanged();
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] Experience level gained robot=" + gameObject.GetInstanceID() + " level=" + Level + " xp=" + experience);
            }
        }

        internal bool DismantleRequested => Alive && dismantleRequested;
        internal bool CanRequestDismantle => Alive && !SkillResetRequested && !RepairRequested && !dismantleRequested && !desired.IsValid && !removalRequested && order == null && slot != null && !ExternalSlot() && HasDock();
        internal bool DismantleWorkCompleted => DismantleRequested && (dismantleWorkCompleted || !dismantleFinalAuthorized || dismantleCommitStarted);
        internal bool DismantleCommitStarted => dismantleCommitStarted;
        // Read-only recipe lookup shared by dismantling and fleet telemetry.
        internal bool TryGetDismantleMaterial(out Tag tag, out float mass)
        {
            tag = default(Tag); mass = 0f;
            var primary = GetComponent<PrimaryElement>();
            var material = primary == null ? null : primary.Element;
            if (material == null || material.substance == null) return false;
            tag = material.tag;
            var recipeTag = tag;
            var deconstruct = GetComponent<Deconstructable>();
            var construction = deconstruct == null ? null : deconstruct.constructionElements;
            // Preserve the unique-mass rule without LINQ iterators or temporary arrays.
            if (construction != null && construction.Length != 0 && (construction.Length != 1 || construction[0] != tag)) return false;
            float foundMass = 0f;
            foreach (var recipe in ComplexRecipeManager.Get().recipes)
            {
                if (recipe == null || recipe.ingredients == null || recipe.ingredients.Length != 1 || recipe.results == null || recipe.results.Length != 1 || recipe.results[0].material != (Tag)"FetchDrone" || recipe.results[0].amount != 1f) continue;
                var ingredient = recipe.ingredients[0];
                if (ingredient.material != recipeTag || !ingredient.inheritElement || ingredient.doNotConsume || !(ingredient.amount > 0f) || float.IsInfinity(ingredient.amount)) continue;
                if (foundMass > 0f && foundMass != ingredient.amount) return false;
                foundMass = ingredient.amount;
            }
            if (!(foundMass > 0f)) return false;
            mass = foundMass;
            return true;
        }
        internal bool RepairRequested => Alive && repairRequested;
        internal bool HasStructuralDamage => HasRepairableHealth(GetComponent<Health>());
        private bool HasRepairableHealth(Health h) => Alive && h != null && h.hitPoints > 0f && h.maxHitPoints > 0f && !float.IsInfinity(h.maxHitPoints) && h.hitPoints < h.maxHitPoints - .001f && !h.IsDefeated();
        internal bool CanRequestRepair => HasStructuralDamage && !SkillResetRequested && !RepairRequested && !DismantleRequested && !HibernationRequested && !desired.IsValid && !removalRequested && order == null && slot != null && !ExternalSlot() && HasDock();
        internal bool TryGetRepairPlan(out Tag tag, out float kg, out float seconds, out float hp)
        {
            tag = Tag.Invalid; kg = seconds = hp = 0f;
            var h = GetComponent<Health>();
            if (!HasRepairableHealth(h) || !TryGetDismantleMaterial(out tag, out float originalKg)) return false;
            hp = h.hitPoints;
            float fraction = Mathf.Clamp01(1f - hp / h.maxHitPoints);
            kg = originalKg * fraction;
            seconds = 60f * fraction;
            return kg > 0f && !float.IsInfinity(kg) && seconds > 0f;
        }
        internal string RepairStatus => string.Format(RdsLocalization.Get("service.robot.repair_status", "Repair: {0}"), MaintenanceStatus);
        internal bool SetRepair(bool requested)
        {
            if (!Alive || repairRequested == requested || (requested && (!CanRequestRepair || !TryGetRepairPlan(out _, out _, out _, out _)))) return false;
            repairRequested = requested;
            if (requested)
            {
                Parking.UpdatePendingMaintenance(this);
                UpdateMaintenanceGate();
                Parking.DispatchMaintenance(gameObject);
            }
            else
            {
                Parking.RemovePendingMaintenance(this);
                lastMaintenanceGate = false;
                WakeChoreSearch("repair ended");
                installationWakePending = true;
            }
            FleetMenu.NotifyBoosterChanged();
            RefreshPanel();
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] StructuralRepair requested=" + requested + " robot=" + gameObject.GetInstanceID());
            return true;
        }
        internal bool CompleteRepair(Storage storage, Tag tag, float expectedKg, float expectedHp)
        {
            if (!RepairRequested || !Parking.IsParkedForService(gameObject) || storage == null || !TryGetRepairPlan(out var material, out float kg, out _, out float hp) || material != tag || !(Mathf.Abs(expectedHp - hp) <= .001f) || !(Mathf.Abs(expectedKg - kg) <= .001f) || storage.GetMassAvailable(tag) < kg - .001f) return false;
            var health = GetComponent<Health>();
            storage.ConsumeAndGetDisease(tag, kg, out float consumed, out _, out _);
            if (!(consumed > 0f) || float.IsInfinity(consumed))
            {
                if (float.IsNaN(consumed) || float.IsInfinity(consumed))
                    Debug.LogWarning("[RobotDockingStation] MaterialAudit invalid reported repair mass: " + consumed);
                return false;
            }
            float before = health.hitPoints;
            health.hitPoints = Mathf.Min(health.maxHitPoints, before + (health.maxHitPoints - before) * (consumed >= kg - .001f ? 1f : Mathf.Clamp01(consumed / kg)));
            health.OnHealthChanged(health.hitPoints - before);
            Debug.Log("[RobotDockingStation] StructuralRepair completed robot=" + gameObject.GetInstanceID() + " material=" + tag + " consumedKg=" + consumed + " before=" + before + " after=" + health.hitPoints);
            if (!HasStructuralDamage) SetRepair(false);
            return true;
        }
        internal bool CompleteDismantleWork()
        {
            if (!DismantleRequested || DismantleWorkCompleted || ExternalSlot() || !Parking.IsParkedForService(gameObject)) return false;
            var robot = gameObject;
            int id = robot.GetInstanceID();
            var health = GetComponent<Health>();
            var primary = GetComponent<PrimaryElement>();
            var monitor = robot.GetSMI<RobotElectroBankMonitor.Instance>();
            var material = primary == null ? null : primary.Element;
            int cell = Grid.PosToCell(robot);
            // Fail closed on ambiguous or unsupported recipes; never guess a material.
            if (health == null || !(health.hitPoints > 0f) || !(health.maxHitPoints > 0f) ||
                float.IsInfinity(health.hitPoints) || float.IsInfinity(health.maxHitPoints) ||
                material == null || material.substance == null || !Grid.IsValidCell(cell) || Grid.IsSolidCell(cell) ||
                slot == null || monitor == null || monitor.electroBankStorage == null)
                return HoldDismantle("invalid health, material, cell or storage");
            Tag tag = material.tag;
            if (!TryGetDismantleMaterial(out tag, out float originalKg)) return HoldDismantle("materialUnresolved=true");
            float fraction = Mathf.Clamp01(health.hitPoints / health.maxHitPoints);
            float recoverKg = originalKg * fraction;
            if (!(recoverKg > 0f) || float.IsInfinity(recoverKg)) return HoldDismantle("invalid recovery mass");
            if (GlobalOptions.Current.VerboseDiagnostics || DebugCharge.InstantBuildActive) ReportDismantleRecovery();
            // Persist an irreversible guard before spawning anything. If a native call
            // unexpectedly fails, never retry or allow cancellation to duplicate ore.
            dismantleCommitStarted = true;
            dismantleWorkCompleted = true;
            try
            {
                float temperature = primary.Temperature;
                byte disease = primary.DiseaseIdx;
                int germs = Mathf.RoundToInt(primary.DiseaseCount * fraction);
                var recovered = material.substance.SpawnResource(Grid.CellToPosCBC(cell, Grid.SceneLayer.Ore), recoverKg, temperature, disease, germs);
                if (recovered == null) throw new System.InvalidOperationException("Native SpawnResource returned null");
                // Native DeleteObject triggers Storage.OnQueueDestroyObject: original
                // stored objects are dropped once, not cloned. Do not also DropAll.
                Parking.ReleaseRobot(robot);
                robot.DeleteObject();
                Debug.Log("[RobotDockingStation] Dismantle committed robot=" + id + " material=" + tag + " recoverKg=" + recoverKg + " recoveryPercent=" + fraction * 100f + " nativeStorageDrop=true");
                FleetMenu.NotifyBoosterChanged();
                return true;
            }
            catch (System.Exception error)
            {
                Debug.LogError("[RobotDockingStation] Dismantle commit failed; locked against retry robot=" + id + " " + error);
                FleetMenu.NotifyBoosterChanged();
                return false;
            }
        }
        private bool HoldDismantle(string reason)
        {
            dismantleWorkCompleted = true;
            Debug.LogWarning("[RobotDockingStation] Dismantle held robot=" + gameObject.GetInstanceID() + " reason=" + reason + " noResources=true noDestroy=true");
            FleetMenu.NotifyBoosterChanged();
            return false;
        }
        // Read-only diagnostic. Never spawn, drop, consume or destroy anything here.
        private void ReportDismantleRecovery()
        {
            string prefix = "[RobotDockingStation] Dismantle recovery robot=" + gameObject.GetInstanceID();
            var health = GetComponent<Health>();
            var element = GetComponent<PrimaryElement>();
            var deconstruct = GetComponent<Deconstructable>();
            float hp = health == null ? -1f : health.hitPoints;
            float max = health == null ? -1f : health.maxHitPoints;
            bool validHealth = hp >= 0f && max > 0f && !float.IsInfinity(hp) && !float.IsInfinity(max);
            float fraction = validHealth ? Mathf.Clamp01(hp / max) : 0f;
            Debug.Log(prefix + " hp=" + hp + " maxHP=" + max + " healthValid=" + validHealth + " recoveryPercent=" + (fraction * 100f).ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            if (element != null && element.Element != null)
            {
                Tag material = element.Element.tag;
                var construction = deconstruct == null ? null : deconstruct.constructionElements;
                Debug.Log(prefix + " primaryMaterial=" + material + " primaryMassKg=" + element.Mass + " constructionElements=" + (construction == null ? "unknown" : string.Join(",", construction.Select(t => t.ToString()))));
                // Native recipes inherit the input element. Only quote an unambiguous,
                // single consumed input / single Flydo output matching actual material.
                var recipes = ComplexRecipeManager.Get().recipes.Where(r => r != null && r.ingredients != null && r.ingredients.Length == 1 && r.results != null && r.results.Length == 1 && r.results[0].material == (Tag)"FetchDrone" && r.results[0].amount == 1f && r.ingredients[0].material == material && r.ingredients[0].inheritElement && !r.ingredients[0].doNotConsume && r.ingredients[0].amount > 0f && !float.IsInfinity(r.ingredients[0].amount)).ToArray();
                var masses = recipes.Select(r => r.ingredients[0].amount).Distinct().ToArray();
                if (validHealth && masses.Length == 1 && (construction == null || construction.Length == 0 || (construction.Length == 1 && construction[0] == material)))
                    Debug.Log(prefix + " material=" + material + " originalKg=" + masses[0] + " recoverKg=" + (masses[0] * fraction).ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + " source=matchingRecipe previewOnly=true");
                else
                    Debug.LogWarning(prefix + " materialUnresolved=true matchingRecipes=" + recipes.Length + " distinctMasses=" + masses.Length + " noFallback=true");
            }
            else Debug.LogWarning(prefix + " materialUnresolved=true missingPrimaryElement=true");
            var monitor = gameObject.GetSMI<RobotElectroBankMonitor.Instance>();
            if (monitor != null && monitor.electroBankStorage != null)
                foreach (var item in monitor.electroBankStorage.items)
                {
                    if (item == null) continue;
                    var bank = item.GetComponent<Electrobank>();
                    if (bank != null) Debug.Log(prefix + " battery=" + item.PrefabID() + " chargeJ=" + bank.Charge + " capacityJ=" + RdsBatteryCapacity.Get(bank) + " active=" + (bank == monitor.electrobank));
                    else Debug.LogWarning(prefix + " unknownBatteryStorageItem=" + item.PrefabID());
                }
            else Debug.LogWarning(prefix + " batteryStorageUnavailable=true");
            Debug.Log(prefix + " cartridges=" + string.Join(",", InstalledTags.Select(t => t.ToString())));
            foreach (var storage in GetComponents<Storage>())
            {
                if (storage == null || !storage.dropOnLoad || storage.storageID == GameTags.ChargedPortableBattery || storage.storageID == SlotId) continue;
                Debug.Log(prefix + " cargoKg=" + storage.MassStored());
                foreach (var item in storage.items)
                    if (item != null) Debug.Log(prefix + " cargoItem=" + item.PrefabID());
            }
        }
        internal string DismantleStatus => dismantleCommitStarted
            ? RdsLocalization.Get("service.robot.dismantle_commit_locked", "Dismantle: commit locked")
            : DismantleWorkCompleted
            ? RdsLocalization.Get("service.robot.dismantle_cancel_and_request_again", "Dismantle: cancel and request again")
            : Parking.IsParkedForService(gameObject)
            ? RdsLocalization.Get("service.robot.dismantle_waiting_for_operation", "Dismantle: waiting for operation")
            : string.Format(RdsLocalization.Get("service.robot.dismantle_status", "Dismantle: {0}"), MaintenanceStatus);
        internal bool SetDismantle(bool requested)
        {
            if (!Alive || dismantleCommitStarted || requested == dismantleRequested || (requested && !CanRequestDismantle)) return false;
            dismantleRequested = requested;
            dismantleFinalAuthorized = requested;
            dismantleWorkCompleted = false;
            if (requested)
            {
                hibernationRequested = false;
                Parking.UpdatePendingMaintenance(this);
                UpdateMaintenanceGate();
                Parking.DispatchMaintenance(gameObject);
            }
            else
            {
                Parking.RemovePendingMaintenance(this);
                lastMaintenanceGate = false;
                WakeChoreSearch("dismantle cancelled");
                installationWakePending = true;
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Dismantle requested=" + requested + " robot=" + gameObject.GetInstanceID());
            FleetMenu.NotifyBoosterChanged();
            RefreshPanel();
            return true;
        }
        internal bool SkillResetRequested => Alive && skillResetRequested;
        internal bool ResetHasEligibleSkills => Alive && LearnedSkills != 0 && slot != null && !ExternalSlot();
        internal bool CanRequestSkillReset => ResetHasEligibleSkills && !SkillResetRequested && !RepairRequested &&
            !DismantleRequested && !HibernationRequested && !desired.IsValid && !removalRequested && order == null && HasDock();
        private DockingStation resetNavigationDock;
        internal bool ResetAwaitingNavigation => resetNavigationDock != null;
        internal string SkillResetStatus => string.Format(RdsLocalization.Get("service.robot.reset_status", "Reset: {0}"), ResetAwaitingNavigation ? RdsLocalization.Get("service.robot.restoring_navigation", "restoring navigation") : MaintenanceStatus);

        internal bool SetSkillReset(bool requested)
        {
            if (!Alive || skillResetRequested == requested || (requested && !CanRequestSkillReset)) return false;
            skillResetRequested = requested;
            if (requested)
            {
                Parking.UpdatePendingMaintenance(this);
                UpdateMaintenanceGate();
                Parking.DispatchMaintenance(gameObject);
            }
            else
            {
                Parking.RemovePendingMaintenance(this);
                resetNavigationDock = null;
                if (HasSkill(10) && AquaticNavigation.Active(GetComponent<Navigator>()))
                    AquaticNavigation.CancelPending(GetComponent<Navigator>());
                lastMaintenanceGate = false;
                WakeChoreSearch("skill reset ended");
                installationWakePending = true;
            }
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] SkillReset requested=" + requested + " robot=" + gameObject.GetInstanceID());
            FleetMenu.NotifyBoosterChanged();
            RefreshPanel();
            return true;
        }
        internal bool CanFinishSkillResetAt(DockingStation station, bool requirePower = true)
        {
            if (!SkillResetRequested || !ResetHasEligibleSkills || station == null ||
                !Parking.IsParkedAtService(gameObject, station) || station.BoosterService == null ||
                (requirePower && (!station.HasMaintenancePower || !station.BoosterService.HasServicePower))) return false;
            int cell = Grid.PosToCell(gameObject);
            return Grid.IsValidCell(cell) && !Grid.IsSubstantialLiquid(cell);
        }
        internal bool CompleteSkillResetWork(DockingStation station)
        {
            if (ResetAwaitingNavigation || !CanFinishSkillResetAt(station)) return false;
            var nav = GetComponent<Navigator>();
            if (AquaticNavigation.Active(nav))
            {
                // Do not refund any points until the async manager has restored the original grid.
                resetNavigationDock = station;
                AquaticNavigation.Pending.Add(nav);
                return true;
            }
            return CommitSkillReset();
        }
        internal bool CanFinishResetNavigation => ResetAwaitingNavigation && CanFinishSkillResetAt(resetNavigationDock);
        internal void AbortResetNavigation(bool fatal)
        {
            resetNavigationDock = null;
            if (fatal && SkillResetRequested) SetSkillReset(false);
        }
        internal bool CommitSkillReset()
        {
            int before = LearnedSkills;
            int pointsBefore = AvailableSkillPoints;
            // Native navigation must already be restored for an aquatic Flydo.
            var nav = GetComponent<Navigator>();
            bool restoreAquaticOnFailure = ResetAwaitingNavigation && HasSkill(10);
            AquaticNavigation.CancelPending(nav);

            // Return the actual stored items, not replacements. Snapshot because
            // Storage.Drop mutates the list and triggers cartridge permission updates.
            int cartridgesBefore = InstalledCount;
            int ejected = 0;
            try
            {
                foreach (var item in slot.items.ToArray())
                {
                    if (item == null || !slot.items.Contains(item)) continue;
                    var tag = item.PrefabID();
                    if (!OwnsCartridge(slot, item))
                        throw new System.InvalidOperationException("Cartridge ownership uncertain: " + tag);
                    slot.Drop(item);
                    if (!ReleasedCartridge(slot, item))
                        throw new System.InvalidOperationException("Native cartridge drop did not release " + tag);
                    ejected++;
                    if (GlobalOptions.Current.VerboseDiagnostics)
                        Debug.Log("[RobotDockingStation] SkillReset cartridge ejected robot=" + gameObject.GetInstanceID() + " tag=" + tag);
                }
                if (InstalledCount != 0)
                    throw new System.InvalidOperationException("Cartridge slot not empty after native drop");
            }
            catch (System.Exception error)
            {
                // Never refund points while a cartridge remains installed. Items
                // already dropped stay physical; no recreation or rollback duplication.
                Debug.LogWarning("[RobotDockingStation] SkillReset ejection interrupted robot=" + gameObject.GetInstanceID() +
                    " remaining=" + InstalledCount + " error=" + error);
                RefreshDiggingPermission();
                SetSkillReset(false);
                if (restoreAquaticOnFailure && !AquaticNavigation.Active(nav)) AquaticNavigation.ReportRequest(this);
                return false;
            }
            learnedSkills = 0;
            resetNavigationDock = null;
            ClearFlightSpeed();
            ClearIndustrialCargo();
            RestoreSealingProtection();
            if ((before & (1 << 4)) != 0) RefreshSlotCapacity(true);
            RefreshDiggingPermission();
            EvacuateSuffocatedChore.RobotUnavailable(gameObject, false);
            HospitalAirRescue.RobotUnavailable(gameObject);
            aquaticMovementLoggedTiers = energyLoggedTiers = industrialWorkLoggedTiers = 0;
            SetSkillReset(false);
            Debug.Log("[RobotDockingStation] SkillReset completed robot=" + gameObject.GetInstanceID() +
                " skillsBefore=" + before + " skillsAfter=" + LearnedSkills + " pointsRefunded=" +
                (AvailableSkillPoints - pointsBefore) + " xp=" + Experience + " level=" + Level + " slots=" + InstalledCount +
                " cartridgesBefore=" + cartridgesBefore + " cartridgesEjected=" + ejected);
            return true;
        }
        internal bool HibernationRequested => Alive && hibernationRequested;
        // A saved repair request is not a command to stop working until the dock is prepared.
        internal DockBoosterStorage RepairReservation { get; set; }
        internal bool InstallationRequested => Alive && !SkillResetRequested && !RepairRequested && !DismantleRequested && !HibernationRequested && !RemovalRequested && desired.IsValid && HasInstallationSpace && !HasInstalled(desired) && !ExternalSlot();
        internal bool PreparedServiceRequested => RepairRequested || InstallationRequested;
        // All five maintenance types share an exclusive dock reservation.
        // Queue membership alone never stops ordinary work.
        internal bool ServiceFinalizing => ResetAwaitingNavigation || DismantleWorkCompleted;
        internal bool CanQueueMaintenance => Alive && slot != null && !HibernationRequested &&
            !ServiceFinalizing && !gameObject.HasTag(GameTags.Stored) &&
            !gameObject.HasTag(GameTags.Robots.Behaviours.NoElectroBank) &&
            (SkillResetRequested ? ResetHasEligibleSkills : RepairRequested ? HasStructuralDamage :
                DismantleRequested ? !ExternalSlot() : RemovalRequested ? !ExternalSlot() && HasInstalled(RemovalTag) : InstallationRequested && stockChecked);
        internal bool DockReturnRequested => HibernationRequested || Parking.IsPowerHeld(this) ||
            (ServiceFinalizing ? Parking.IsParkedForService(gameObject) :
                MaintenanceRequested && RepairReservation != null && RepairReservation.RepairReadyFor(this));
        internal string HibernationStatus => Parking.IsParked(gameObject) ? RdsLocalization.Get("service.robot.hibernating", "Hibernating") :
            !lastMaintenanceGate ? RdsLocalization.Get("service.robot.sleep_pending", "Sleep pending") :
            gameObject.HasTag(GameTags.Idle) ? RdsLocalization.Get("service.robot.returning_to_dock", "Returning to dock") : RdsLocalization.Get("service.robot.waiting_for_current_task", "Waiting for current task");
        internal bool CanToggleHibernation => Alive && !SkillResetRequested && !RepairRequested && !DismantleRequested && (hibernationRequested || (!desired.IsValid && !removalRequested && Parking.HasReachableDock(gameObject)));
        internal void ToggleHibernation()
        {
            SetHibernation(!hibernationRequested);
        }
        internal bool SetHibernation(bool requested)
        {
            if (hibernationRequested == requested || !CanToggleHibernation) return false;
            hibernationRequested = requested;
            if (hibernationRequested)
            {
                UpdateMaintenanceGate();
                Parking.DispatchMaintenance(gameObject);
            }
            else
            {
                lastMaintenanceGate = false;
                WakeChoreSearch("hibernation ended");
                installationWakePending = true;
            }
            FleetMenu.NotifyBoosterChanged();
            RefreshPanel();
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Hibernation requested=" + hibernationRequested + " robot=" + gameObject.GetInstanceID());
            return true;
        }
        internal bool RemovalRequested => removalRequested;
        internal bool MaintenanceRequested => Alive && (skillResetRequested || repairRequested || dismantleRequested || ((removalRequested || (desired.IsValid && HasInstallationSpace && !HasInstalled(desired))) && !ExternalSlot()));
        internal string MaintenanceStatus => Parking.IsPowerHeld(this) ? RdsLocalization.Get("service.robot.awaiting_power_temporary_reservation", "Awaiting power (temporary reservation)") :
            MaintenanceRequested && !ServiceFinalizing && !DockReturnRequested ?
                (RepairReservation != null && PreparedServiceRequested ? RdsLocalization.Get("service.robot.awaiting_material_operational", "Awaiting material (operational)") :
                    RdsLocalization.Get("service.robot.awaiting_service_bay_operational", "Awaiting service bay (operational)")) :
            !lastMaintenanceGate ? RdsLocalization.Get("service.robot.waiting_for_available_powered_dock", "Waiting for available powered dock") :
            Parking.IsParkedForService(gameObject) ? RdsLocalization.Get("service.robot.waiting_for_service", "Waiting for service") :
            gameObject.HasTag(GameTags.Idle) ? RdsLocalization.Get("service.robot.returning_to_dock", "Returning to dock") : RdsLocalization.Get("service.robot.waiting_for_current_task", "Waiting for current task");
        private int inventoryWait;
        private Storage slot;
        internal static readonly HashSet<BoosterInstallation> Live = new HashSet<BoosterInstallation>();
        internal Tag Desired => desired;
        internal string Installed => slot == null ? "" : string.Join(", ", slot.items.FindAll(i => i != null).ConvertAll(i => i.GetProperName()));
        private KPrefabID identity;
        private FetchList2 order;
        private bool dead;
        private bool warned;
        private bool maintenanceFilterReported;
        private string lastMaintenanceStatus;
        private bool lastMaintenanceGate;
        private bool wasWithoutChore;
        private bool installationWakePending;
        internal void WakeEnvironmentalChoreSearch()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.AquaticWake);
            WakeChoreSearch("environmental navigation changed");
        }
        private void WakeChoreSearch(string reason)
        {
            var consumer = GetComponent<ChoreConsumer>();
            if (consumer == null) return;
            consumer.choreRulesChanged?.Invoke();
            if (GlobalOptions.Current.VerboseDiagnostics) Debug.Log("[RobotDockingStation] Maintenance chore search notified robot=" + gameObject.GetInstanceID() + " reason=" + reason);
        }
        private void UpdateMaintenanceGate()
        {
            bool gate = Parking.HasReturnDock(this);
            var driver = GetComponent<ChoreDriver>();
            bool withoutChore = driver != null && driver.GetCurrentChore() == null;
            bool changed = gate != lastMaintenanceGate;
            bool retry = gate && withoutChore && (!HibernationRequested || !Parking.IsParked(gameObject));
            lastMaintenanceGate = gate;
            if (changed || retry)
                WakeChoreSearch(changed ? "gate changed" : "waiting for idle chore");
            if (GlobalOptions.Current.VerboseDiagnostics && gate && withoutChore != wasWithoutChore)
                Debug.Log("[RobotDockingStation] Maintenance robot=" + gameObject.GetInstanceID() + " withoutChore=" + withoutChore);
            wasWithoutChore = withoutChore;
        }
        internal void ReportMaintenanceFilter(int count)
        {
            if (maintenanceFilterReported) return;
            maintenanceFilterReported = true;
            if (GlobalOptions.Current.VerboseDiagnostics) Debug.Log("[RobotDockingStation] Maintenance filtered " + count + " new chores robot=" + gameObject.GetInstanceID());
        }
        private void TraceMaintenance()
        {
            if (!MaintenanceRequested)
            {
                maintenanceFilterReported = false;
                lastMaintenanceStatus = null;
                return;
            }
            string status = MaintenanceStatus;
            if (status == lastMaintenanceStatus) return;
            lastMaintenanceStatus = status;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Maintenance robot=" + gameObject.GetInstanceID() + " state=" + status);
        }
        private static readonly System.Action<object, object> MenuEvent = (context, data) => ((BoosterInstallation)context).Menu();
        private static readonly System.Action<object, object> DeathEvent = (context, data) => ((BoosterInstallation)context).OnDeath();

        protected override void OnSpawn()
        {
            base.OnSpawn();
            MigrateExperienceCurve();
            if (!supportSkillMigrationDone)
            {
                int retired = learnedSkills & 0xF8000;
                learnedSkills &= 0x7FFF;
                supportSkillMigrationDone = true;
                if (retired != 0) Debug.Log("[RobotDockingStation] Retired preview skills refunded robot=" + gameObject.GetInstanceID() + " mask=" + retired);
            }
            identity = GetComponent<KPrefabID>();
            Live.Add(this);
            FleetMenu.RefreshAvailability();
            foreach (var storage in GetComponents<Storage>())
                if (storage.storageID == SlotId) { slot = storage; break; }
            RefreshSlotCapacity();
            if (slot != null) slot.OnStorageChange += OnBoosterStorageChanged;
            RefreshDiggingPermission();
            RefreshIndustrialCargo();
            RefreshFlightSpeed();
            ApplySealingProtection(GetComponent<DrowningMonitor>());
            if (HasSkill(10)) AquaticNavigation.ReportRequest(this);
            Subscribe(493375141, MenuEvent, this);
            Subscribe(1623392196, DeathEvent, this);
            if (repairRequested && GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] StructuralRepair restored request robot=" + gameObject.GetInstanceID() + " hp=" + (GetComponent<Health>()?.hitPoints ?? 0f));
            if (GlobalOptions.Current.VerboseDiagnostics &&
                (desired.IsValid || removalRequested || repairRequested || skillResetRequested || dismantleRequested || hibernationRequested))
                Debug.Log("[RobotDockingStation] SaveLifecycle robot request restored robot=" + gameObject.GetInstanceID() +
                    " install=" + desired + " removal=" + removalRequested + " repair=" + repairRequested +
                    " reset=" + skillResetRequested + " dismantle=" + dismantleRequested + " hibernation=" + hibernationRequested +
                    " commitLocked=" + dismantleCommitStarted);
        }

        // Sealing I prevents death only; native drowning status and escape chores remain.
        // Never enable drowning death on an untrained robot: another mod may protect it.
        private bool sealingReported;
        private DrowningMonitor sealingMonitor;
        private bool sealingBaseline;
        private void RestoreSealingProtection()
        {
            if (sealingMonitor != null && !sealingMonitor.canDrownToDeath)
                sealingMonitor.canDrownToDeath = sealingBaseline;
            sealingMonitor = null;
            sealingReported = false;
        }
        internal void ApplySealingProtection(DrowningMonitor monitor)
        {
            if (!HasSkill(10) || monitor == null) return;
            bool before = monitor.canDrownToDeath;
            if (sealingMonitor != monitor)
            {
                sealingMonitor = monitor;
                sealingBaseline = before;
            }
            monitor.canDrownToDeath = false;
            if (sealingReported) return;
            sealingReported = true;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Environmental sealing robot=" + gameObject.GetInstanceID() +
                " before=" + before + " after=" + monitor.canDrownToDeath + " skill=10");
        }

        // Runtime-only speed ownership; never serialize an already multiplied baseline.
        internal float EnergyMultiplier => HasSkill(9) ? .50f : HasSkill(6) ? .70f : HasSkill(5) ? .85f : 1f;
        internal float FlightMultiplier => HasSkill(8) ? 1.50f : HasSkill(7) ? 1.25f : 1f;
        private Navigator flightNavigator;
        private float flightBaseline, flightApplied;
        private void ClearFlightSpeed()
        {
            // Do not overwrite a value that another mod changed since our last write.
            if (flightNavigator != null && Mathf.Approximately(flightNavigator.defaultSpeed, flightApplied))
                flightNavigator.defaultSpeed = flightBaseline;
            flightNavigator = null;
        }
        private void RefreshFlightSpeed()
        {
            ClearFlightSpeed();
            if (!Alive || FlightMultiplier == 1f) return;
            var nav = GetComponent<Navigator>();
            if (nav == null || nav.defaultSpeed <= 0f || float.IsNaN(nav.defaultSpeed) || float.IsInfinity(nav.defaultSpeed)) return;
            flightNavigator = nav;
            flightBaseline = nav.defaultSpeed;
            flightApplied = flightBaseline * FlightMultiplier;
            nav.defaultSpeed = flightApplied;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Mobility speed robot=" + gameObject.GetInstanceID() +
                " before=" + flightBaseline + " after=" + nav.defaultSpeed + " multiplier=" + FlightMultiplier);
        }
        // Runtime-only: one wet transition per aquatic/flight skill combination per spawn.
        private int aquaticMovementLoggedTiers;
        internal void RecordAquaticMovement(float original, float applied, float factor)
        {
            int tier = (factor >= 1f ? 6 : factor > AquaticNavigation.InitialSpeedFactor ? 3 : 0) + (HasSkill(8) ? 2 : HasSkill(7) ? 1 : 0);
            int bit = 1 << tier;
            if ((aquaticMovementLoggedTiers & bit) != 0) return;
            aquaticMovementLoggedTiers |= bit;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Aquatic movement robot=" + gameObject.GetInstanceID() +
                " factor=" + factor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                " nativeSpeed=" + original.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                " passedSpeed=" + applied.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
        }
        private int energyLoggedTiers;
        internal void RecordEnergyDrain(float original, float requested, float applied)
        {
            int tier = HasSkill(9) ? 3 : HasSkill(6) ? 2 : HasSkill(5) ? 1 : 0;
            int bit = 1 << tier;
            if ((energyLoggedTiers & bit) != 0) return;
            energyLoggedTiers |= bit;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Mobility drain robot=" + gameObject.GetInstanceID() +
                " multiplier=" + EnergyMultiplier.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                " nativeJ=" + original.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) +
                " requestedJ=" + requested.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) +
                " passedJ=" + applied.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
        }

        internal float IndustrialWorkMultiplier => HasSkill(1) ? 1.25f : HasSkill(0) ? 1.10f : 1f;
        // Runtime-only diagnostics: at most one accepted work tick per tier per spawn.
        private int industrialWorkLoggedTiers;
        internal void RecordIndustrialWork(Workable work, float realSeconds, float passedSeconds, float multiplier, bool submerged)
        {
            int tier = HasSkill(1) ? 2 : HasSkill(0) ? 1 : 0;
            if (submerged) tier += AquaticWorkPermission.WorkFactor(this, true) < 1f ? 3 : 6;
            int bit = 1 << tier;
            if ((industrialWorkLoggedTiers & bit) != 0) return;
            industrialWorkLoggedTiers |= bit;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Industrial work robot=" + gameObject.GetInstanceID() +
                " task=" + (work == null ? "unknown" : work.GetType().Name) +
                " submerged=" + submerged +
                " aquaticFactor=" + AquaticWorkPermission.WorkFactor(this, submerged).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) +
                " multiplier=" + multiplier.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) +
                " realDt=" + realSeconds.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) +
                " workDt=" + passedSeconds.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture));
        }

        private AttributeInstance industrialCarry;
        private AttributeModifier industrialCarryBonus;
        private void ClearIndustrialCargo()
        {
            if (industrialCarry != null && industrialCarryBonus != null)
                industrialCarry.Remove(industrialCarryBonus);
            industrialCarryBonus = null;
            industrialCarry = null;
        }
        internal void RefreshIndustrialCargo()
        {
            ClearIndustrialCargo();
            float extra = HasSkill(3) ? 1f : HasSkill(2) ? .5f : 0f;
            if (!Alive || extra == 0f) return;
            industrialCarry = Db.Get().Attributes.CarryAmount.Lookup(this);
            if (industrialCarry == null)
            {
                Debug.LogWarning("[RobotDockingStation] Industrial cargo attribute unavailable");
                return;
            }
            float before = industrialCarry.GetTotalValue();
            industrialCarryBonus = new AttributeModifier(industrialCarry.Id, extra,
                RdsLocalization.Get("service.robot.rds_hardware", "FDS hardware"), true);
            industrialCarry.Add(industrialCarryBonus);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] Industrial cargo robot=" + gameObject.GetInstanceID() +
                " before=" + before + " after=" + industrialCarry.GetTotalValue() + " bonus=" + extra);
        }

        private DiggingBoosters.Chips appliedChips;
        private AttributeInstance diggingAttribute;
        private AttributeModifier diggingBonus;
        private AttributeInstance constructionAttribute;
        private AttributeModifier constructionBonus;
        private bool swappingCartridge;
        private void OnBoosterStorageChanged(GameObject item)
        {
            if (!swappingCartridge) RefreshDiggingPermission();
        }
        internal void RefreshDiggingPermission()
        {
            if (identity == null || ExternalSlot()) return; // defer to the external slot owner
            var chips = DiggingBoosters.Chips.None;
            if (Alive && slot != null)
                foreach (var item in slot.items)
                    if (item != null) chips |= DiggingBoosters.Flag(item.PrefabID());
            bool enabled = DiggingBoosters.CanDig(chips);
            var previous = appliedChips;
            // A downgrade can invalidate an already accepted advanced-material task.
            bool lostExtreme = (previous & DiggingBoosters.Chips.Extreme) != 0 && (chips & DiggingBoosters.Chips.Extreme) == 0;
            bool lostMechatronics = DiggingBoosters.HasMechatronics(previous) && !DiggingBoosters.HasMechatronics(chips);
            if (chips != appliedChips || !DiggingBoosters.OwnsSlot(identity))
            {
                DiggingBoosters.Publish(identity, chips);
                if (diggingBonus != null && !enabled)
                {
                    diggingAttribute.Remove(diggingBonus);
                    diggingBonus = null;
                }
                if (enabled && diggingBonus == null)
                {
                    diggingAttribute = Db.Get().Attributes.Digging.Lookup(this);
                    if (diggingAttribute != null)
                    {
                        diggingBonus = new AttributeModifier(diggingAttribute.Id, 5f, RdsLocalization.Get("service.robot.digging_booster", "Digging booster"));
                        diggingAttribute.Add(diggingBonus);
                    }
                }
                bool building = DiggingBoosters.CanBuild(chips);
                if (constructionBonus != null && !building)
                {
                    constructionAttribute.Remove(constructionBonus);
                    constructionBonus = null;
                }
                if (building && constructionBonus == null)
                {
                    constructionAttribute = Db.Get().Attributes.Construction.Lookup(this);
                    if (constructionAttribute != null)
                    {
                        constructionBonus = new AttributeModifier(constructionAttribute.Id, 5f, RdsLocalization.Get("service.robot.construction_booster", "Construction booster"));
                        constructionAttribute.Add(constructionBonus);
                    }
                }
                appliedChips = chips;
            }
            var consumer = GetComponent<ChoreConsumer>();
            if (consumer != null) consumer.SetPermittedByUser(Db.Get().ChoreGroups.Dig, enabled);
            {
                var driver = GetComponent<ChoreDriver>();
                if (driver != null && driver.smi != null)
                {
                    var chore = driver.GetCurrentChore();
                    if (((!enabled || lostExtreme) && chore is WorkChore<Diggable>) ||
                        ((!DiggingBoosters.CanBuild(chips) || lostMechatronics) && DiggingBoosters.IsConstructionChore(chore)) ||
                        (!DiggingBoosters.CanTidy(chips) && DiggingBoosters.IsTidyingChore(chore)) ||
                        (chore is WorkChore<BoosterServiceWorkable>)) driver.StopChore();
                }
            }
        }

        // Check actual components/storage rather than installed Workshop files.
        internal bool ExternalSlot()
        {
            foreach (var storage in GetComponents<Storage>())
                if (storage.storageID == (Tag)"FlydoEnhancedDiggingSlot") return true;
            return false;
        }
        internal bool HasDock()
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.HasDock);
            foreach (var dock in DockingStation.All)
                if (dock != null && dock.gameObject.GetMyWorldId() == gameObject.GetMyWorldId()) return true;
            return false;
        }
        internal bool Alive => !dead && identity != null && !identity.HasTag(GameTags.Dead);
        internal bool CanInstall => Alive && !SkillResetRequested && !RepairRequested && !DismantleRequested && !HibernationRequested && slot != null && HasDock() && !ExternalSlot();
        internal int SlotLimit => HasSkill(4) ? 3 : 1;
        internal int InstalledCount => slot == null ? 0 : slot.items.Count(item => item != null);
        internal bool Occupied => InstalledCount > 0;
        internal bool HasFreeSlot => slot != null && InstalledCount < SlotLimit;
        internal bool HasInstalled(Tag tag) => tag.IsValid && slot != null && slot.items.Exists(item => item != null && item.PrefabID() == tag);
        // UI-only snapshot of the physical RDS slot. Earlier supported types
        // have higher bits, so descending order groups them before empty slots.
        // Requests, reserved materials and external storage are not installed.
        internal const int FleetUnknownCartridge = 1 << 5;
        internal int FleetCartridgeMask
        {
            get
            {
                int mask = 0;
                if (slot != null)
                    foreach (var item in slot.items)
                    {
                        if (item == null) continue;
                        int index = Index(item.PrefabID());
                        mask |= index < 0 ? FleetUnknownCartridge : 1 << (Supported.Length - 1 - index);
                    }
                return mask;
            }
        }
        internal Tag[] InstalledTags => slot == null ? new Tag[0] : slot.items.Where(item => item != null).Select(item => item.PrefabID()).ToArray();
        // Diagnostic projection only: do not normalize, apply, or migrate
        // anything here. Raw persisted fields and physical slot contents.
        internal object IntegrityState() => new
        {
            experience, experienceRemainder, experienceCurveVersion, supportSkillMigrationDone,
            learnedSkills, level = Level, points = AvailableSkillPoints,
            desired = PersistenceProbe.TagName(desired), stockChecked,
            removalRequested, removalTag = PersistenceProbe.TagName(removalTag),
            hibernationRequested, repairRequested, skillResetRequested,
            dismantleRequested, dismantleWorkCompleted, dismantleFinalAuthorized, dismantleCommitStarted,
            cartridges = PersistenceProbe.StorageItems(slot),
            slotLimit = SlotLimit
        };
        internal Tag RemovalTag => removalTag.IsValid ? removalTag : InstalledTag;
        // Reuse the serialized outgoing tag. Removal-only has removalRequested;
        // replacement has desired + removalTag, but no separate removal request.
        internal Tag ReplacementFrom => desired.IsValid && !removalRequested && removalTag.IsValid ? removalTag : Tag.Invalid;
        internal bool ReplacementRequested => ReplacementFrom.IsValid;
        internal bool HasInstallationSpace => ReplacementRequested ?
            slot != null && InstalledCount <= SlotLimit && HasInstalled(ReplacementFrom) : HasFreeSlot;
        internal bool CanSelectReplacement(Tag oldTag) => CanInstall && !desired.IsValid && !removalRequested && HasInstalled(oldTag);
        internal bool CanRequestReplacement(Tag oldTag, Tag newTag) => CanSelectReplacement(oldTag) &&
            InstalledCount <= SlotLimit && oldTag != newTag && !HasInstalled(newTag) && UnitMass(newTag) > 0f;
        internal void RequestReplacement(Tag oldTag, Tag newTag)
        {
            if (!CanRequestReplacement(oldTag, newTag) || AvailableStock(newTag) <= 0) return;
            removalTag = oldTag;
            desired = newTag;
            stockChecked = true;
            Parking.UpdatePendingMaintenance(this);
            FleetMenu.NotifyBoosterChanged();
            RefreshPanel();
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] CartridgeSwap requested robot=" + gameObject.GetInstanceID() +
                " old=" + oldTag + " new=" + newTag);
        }
        internal bool CanRequest(Tag tag) => CanInstall && HasFreeSlot && !desired.IsValid && !removalRequested && !HasInstalled(tag) && UnitMass(tag) > 0f;
        private void RefreshSlotCapacity(bool reset = false)
        {
            if (slot == null) return;
            float unit = 25f;
            foreach (var tag in Supported) unit = Mathf.Max(unit, UnitMass(tag));
            slot.capacityKg = reset ? unit * SlotLimit : Mathf.Max(slot.capacityKg, unit * SlotLimit);
        }
        // Storage membership and native Pickupable ownership must agree.
        // Never create a substitute for an item whose transfer failed.
        internal static bool OwnsCartridge(Storage storage, GameObject item)
        {
            if (storage == null || item == null || !storage.items.Contains(item)) return false;
            var pickup = item.GetComponent<Pickupable>();
            return pickup != null && pickup.storage == storage;
        }
        private static bool ReleasedCartridge(Storage storage, GameObject item)
        {
            if (storage == null || storage.items.Contains(item)) return false;
            // Native ground drops may merge with another pickupable.
            if (item == null) return true;
            var pickup = item.GetComponent<Pickupable>();
            return pickup != null && pickup.storage != storage;
        }
        private static bool TransferCartridge(Storage source, Storage target, GameObject item)
        {
            if (target == null || source == target || !OwnsCartridge(source, item)) return false;
            try { source.Transfer(item, target, hide_popups: true); }
            catch (System.Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] MaterialAudit cartridge transfer interrupted: " + error);
            }
            // Native storage events are synchronous; the final physical owner
            // is authoritative even if an observer throws after the move.
            bool moved = OwnsCartridge(target, item) && ReleasedCartridge(source, item);
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] MaterialAudit cartridge transfer verified=" + moved +
                    " from=" + (source != null ? source.storageID.ToString() : "unavailable") +
                    " to=" + (target != null ? target.storageID.ToString() : "unavailable"));
            return moved;
        }
        // The installed physical cartridge belongs to the robot, not the dock.
        // Future gameplay modifiers must not depend on HasDock().
        internal bool CompleteInstallation(Storage source, GameObject item, Tag expected, DockingStation station)
        {
            if (!Alive || !InstallationRequested || desired != expected ||
                source == null || item == null || item.PrefabID() != expected ||
                !Parking.IsParkedAtService(gameObject, station) || !OwnsCartridge(source, item)) return false;
            var element = item.GetComponent<PrimaryElement>();
            float mass = UnitMass(expected);
            if (element == null || !(mass > 0f) || float.IsInfinity(mass) || !(Mathf.Abs(element.Mass - mass) <= 0.001f)) return false;
            RefreshSlotCapacity();
            bool replacing = ReplacementRequested;
            Tag oldTag = ReplacementFrom;
            if (replacing)
            {
                if (!CommitReplacement(source, item, oldTag)) return false;
            }
            else if (!TransferCartridge(source, slot, item))
            {
                // An ambiguous physical owner must not trigger automatic retry.
                if (!OwnsCartridge(source, item) || slot.items.Contains(item))
                {
                    Debug.LogWarning("[RobotDockingStation] MaterialAudit installation ownership uncertain; request cancelled");
                    CancelRequest();
                }
                return false;
            }
            RefreshDiggingPermission();
            CancelRequest(); // wakes existing work search, without ejecting installed item
            // One follow-up wake outside the technician's completion callback.
            installationWakePending = true;
            FleetMenu.NotifyBoosterChanged();
            if (replacing) Debug.Log("[RobotDockingStation] CartridgeSwap completed robot=" + gameObject.GetInstanceID() +
                " old=" + oldTag + " new=" + expected + " slots=" + InstalledCount + "/" + SlotLimit);
            Debug.Log("[RobotDockingStation] Booster service slot committed robot=" + gameObject.GetInstanceID() + " slots=" + InstalledCount + "/" + SlotLimit + " pending=" + MaintenanceRequested);
            return true;
        }
        // The old item remains installed until the replacement is physically
        // transferred. Temporarily allow the extra mass only inside this
        // synchronous callback; no item is fabricated, split, or destroyed.
        private bool CommitReplacement(Storage source, GameObject incoming, Tag oldTag)
        {
            var outgoing = slot.items.FirstOrDefault(i => i != null && i.PrefabID() == oldTag);
            if (outgoing == null || incoming == outgoing || !OwnsCartridge(slot, outgoing) || !OwnsCartridge(source, incoming)) return false;
            float capacity = slot.capacityKg;
            int before = InstalledCount;
            bool success = false;
            swappingCartridge = true;
            try
            {
                slot.capacityKg = Mathf.Max(capacity, slot.MassStored() + incoming.GetComponent<PrimaryElement>().Mass + .001f);
                if (TransferCartridge(source, slot, incoming))
                    slot.Drop(outgoing);
                success = OwnsCartridge(slot, incoming) && ReleasedCartridge(source, incoming) &&
                    ReleasedCartridge(slot, outgoing) && InstalledCount == before;
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] CartridgeSwap native transfer/drop interrupted: " + error);
                success = OwnsCartridge(slot, incoming) && ReleasedCartridge(source, incoming) &&
                    ReleasedCartridge(slot, outgoing) && InstalledCount == before;
            }
            finally
            {
                try
                {
                    // If ejecting the old item failed, return the actual new
                    // item to staging (or native ground drop as fallback).
                    if (!success && OwnsCartridge(slot, outgoing) && OwnsCartridge(slot, incoming))
                    {
                        TransferCartridge(slot, source, incoming);
                        if (OwnsCartridge(slot, incoming))
                        {
                            try { slot.Drop(incoming); }
                            catch (System.Exception error) { Debug.LogWarning("[RobotDockingStation] CartridgeSwap rollback drop failed: " + error); }
                        }
                    }
                }
                finally
                {
                    slot.capacityKg = capacity;
                    swappingCartridge = false;
                    if (!success) RefreshDiggingPermission();
                }
            }
            if (!success)
            {
                Debug.LogWarning("[RobotDockingStation] CartridgeSwap not committed robot=" + gameObject.GetInstanceID() +
                    " oldPresent=" + slot.items.Contains(outgoing) + " newPresent=" + slot.items.Contains(incoming) +
                    " staged=" + source.items.Contains(incoming));
                // A native failure leaving an unexpected ownership state must
                // not cause another automatic transfer or duplicate resource.
                if (!OwnsCartridge(slot, outgoing) || !OwnsCartridge(source, incoming) || slot.items.Contains(incoming)) CancelRequest();
            }
            return success;
        }
        internal Tag InstalledTag
        {
            get
            {
                if (slot != null)
                    foreach (var item in slot.items)
                        if (item != null) return item.PrefabID();
                return Tag.Invalid;
            }
        }
        internal bool CompleteRemoval(Tag expected, DockingStation station)
        {
            if (!Alive || SkillResetRequested || ExternalSlot() || !removalRequested || !Occupied ||
                RemovalTag != expected || !HasInstalled(expected) || !Parking.IsParkedAtService(gameObject, station)) return false;
            var item = slot.items.FirstOrDefault(i => i != null && i.PrefabID() == expected);
            if (!OwnsCartridge(slot, item)) return false;
            try { slot.Drop(item); } // native physical drop, never spawn a replacement
            catch (System.Exception error)
            {
                Debug.LogWarning("[RobotDockingStation] MaterialAudit cartridge drop interrupted: " + error);
            }
            if (!ReleasedCartridge(slot, item))
            {
                if (!OwnsCartridge(slot, item))
                {
                    Debug.LogWarning("[RobotDockingStation] MaterialAudit removal ownership uncertain; request cancelled");
                    CancelRequest();
                }
                return false;
            }
            RefreshDiggingPermission();
            CancelRequest();
            installationWakePending = true;
            FleetMenu.NotifyBoosterChanged();
            Debug.Log("[RobotDockingStation] Booster service removal committed robot=" + gameObject.GetInstanceID() + " slots=" + InstalledCount + "/" + SlotLimit);
            return true;
        }
        private static int Index(Tag tag) => System.Array.IndexOf(Supported, tag);
        internal static string Name(Tag tag)
        {
            var prefab = Assets.GetPrefab(tag);
            if (prefab == null) return tag.ToString();
            string name = prefab.GetProperName();
            return string.IsNullOrEmpty(name) ? tag.ToString() : name;
        }
        internal static float UnitMass(Tag tag)
        {
            if (Index(tag) < 0) return 0f;
            var prefab = Assets.GetPrefab(tag);
            var element = prefab == null ? null : prefab.GetComponent<PrimaryElement>();
            return element == null ? 0f : element.MassPerUnit;
        }
        // Logical admission budget, not ownership of a specific physical pickupable.
        internal int AvailableStock(Tag tag, bool excludeSelf = false, bool checkedOnly = false)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.Stock);
            if (ClusterManager.Instance == null) return -1;
            var world = ClusterManager.Instance.GetWorld(gameObject.GetMyWorldId());
            if (world == null || world.worldInventory == null) return -1;
            var list = world.worldInventory.CreatePickupablesList(tag);
            if (list == null) return 0;
            // Build the exclusion set once, instead of scanning every robot for each pickupable.
            HashSet<GameObject> installed;
            using (PerformanceProbe.Begin(PerfMetric.StockInstalledSet))
            {
                installed = new HashSet<GameObject>();
                foreach (var robot in Live)
                    if (robot != null && robot.slot != null)
                        foreach (var item in robot.slot.items)
                            if (item != null) installed.Add(item);
            }
            int count = 0;
            using (PerformanceProbe.Begin(PerfMetric.StockItemScan))
                foreach (var item in list)
                {
                    if (item == null || installed.Contains(item.gameObject)) continue;
                    var assignable = item.GetComponent<Assignable>();
                    if (assignable == null || assignable.assignee == null) count++;
                }
            int pending;
            using (PerformanceProbe.Begin(PerfMetric.StockPendingCount))
                pending = Live.Count(robot => robot != null && robot.Alive && robot.HasInstallationSpace && !robot.HasInstalled(tag) &&
                    robot.gameObject.GetMyWorldId() == gameObject.GetMyWorldId() && robot.desired == tag &&
                    (!excludeSelf || robot != this) && (!checkedOnly || robot.stockChecked));
            return Mathf.Max(0, count - pending);
        }
        internal void Request(Tag tag)
        {
            if (!CanRequest(tag) || AvailableStock(tag) <= 0) return;
            removalTag = Tag.Invalid;
            desired = tag;
            stockChecked = true;
            Parking.UpdatePendingMaintenance(this);
            RefreshPanel();
        }
        private void StopOrder()
        {
            var old = order;
            order = null;
            if (old != null) old.Cancel("RDS booster request ended");
        }
        internal void CancelRequest()
        {
            Parking.RemovePendingMaintenance(this);
            desired = Tag.Invalid;
            removalRequested = false;
            removalTag = Tag.Invalid;
            StopOrder();
            lastMaintenanceGate = false;
            WakeChoreSearch("cancelled");
            RefreshPanel();
        }
        internal void Eject(Tag tag)
        {
            if (!Alive || SkillResetRequested || RepairRequested || DismantleRequested || HibernationRequested || slot == null || !HasInstalled(tag) || ExternalSlot()) return;
            if (removalRequested) { if (RemovalTag == tag) CancelRequest(); return; }
            if (desired.IsValid || !HasDock()) return;
            removalTag = tag;
            removalRequested = true;
            Parking.UpdatePendingMaintenance(this);
            RefreshPanel();
        }
        private void OnDeath()
        {
            Parking.RemovePendingMaintenance(this);
            dead = true;
            FleetMenu.RefreshAvailability();
            skillResetRequested = false;
            resetNavigationDock = null;
            AquaticNavigation.CancelPending(GetComponent<Navigator>());
            repairRequested = false;
            EvacuateSuffocatedChore.RobotUnavailable(gameObject, true);
            HospitalAirRescue.RobotUnavailable(gameObject);
            dismantleRequested = false;
            dismantleWorkCompleted = false;
            ClearFlightSpeed();
            ClearIndustrialCargo();
            hibernationRequested = false;
            removalRequested = false;
            removalTag = Tag.Invalid;
            desired = Tag.Invalid;
            StopOrder();
            if (slot != null)
                foreach (var item in new List<GameObject>(slot.items))
                    if (item != null) slot.Drop(item);
        }
        private void StartOrder()
        {
            float mass = UnitMass(desired);
            if (mass <= 0f || float.IsNaN(mass) || float.IsInfinity(mass) || mass > slot.capacityKg)
            {
                desired = Tag.Invalid;
                return;
            }
            var request = new FetchList2(slot, Db.Get().ChoreTypes.RepairFetch);
            request.ShowStatusItem = false;
            request.MinimumAmount[desired] = mass;
            request.Add(desired, null, mass);
            order = request;
            request.Submit(() => {
                if (order != request) return;
                order = null;
                if (HasInstalled(desired)) desired = Tag.Invalid;
                RefreshPanel();
            }, check_storage_contents: false);
        }
        public void Sim1000ms(float dt)
        {
            using var perfScope = PerformanceProbe.Begin(PerfMetric.MaintenanceTick);
            if (slot == null || !Alive) { Parking.RemovePendingMaintenance(this); return; }
            if (installationWakePending)
            {
                installationWakePending = false;
                if (!DockReturnRequested) WakeChoreSearch("dock service completed follow-up");
            }
            // No active request: avoid storage discovery, navigation and dock scans.
            if (!skillResetRequested && !repairRequested && !dismantleRequested && !hibernationRequested && !desired.IsValid && !removalRequested && order == null && !lastMaintenanceGate)
            {
                using var idleScope = PerformanceProbe.Begin(PerfMetric.MaintenanceIdle);
                Parking.RemovePendingMaintenance(this);
                maintenanceFilterReported = false;
                lastMaintenanceStatus = null;
                wasWithoutChore = false;
                return;
            }
            using var activeScope = PerformanceProbe.Begin(PerfMetric.MaintenanceActive);
            Parking.UpdatePendingMaintenance(this);
            UpdateMaintenanceGate();
            if (HibernationRequested)
            {
                if (lastMaintenanceGate && !Parking.IsParked(gameObject)) Parking.DispatchMaintenance(gameObject);
                return;
            }
            TraceMaintenance();
            if (SkillResetRequested)
            {
                if (!ResetHasEligibleSkills) SetSkillReset(false);
                else if (lastMaintenanceGate && !ResetAwaitingNavigation) Parking.DispatchMaintenance(gameObject);
                return;
            }
            if (RepairRequested)
            {
                if (!HasStructuralDamage) SetRepair(false);
                else if (lastMaintenanceGate) Parking.DispatchMaintenance(gameObject);
                return;
            }
            if (DismantleRequested)
            {
                if (lastMaintenanceGate) Parking.DispatchMaintenance(gameObject);
                return; // Dock service owns final dismantling.
            }
            if (ExternalSlot())
            {
                if (!warned) { warned = true; Debug.LogWarning("[RobotDockingStation] External booster slot detected; RDS booster delivery disabled to avoid duplicate systems."); }
                if (desired.IsValid || removalRequested || order != null) CancelRequest();
                return;
            }
            if (removalRequested)
            {
                if (!HasInstalled(RemovalTag)) CancelRequest();
                else if (MaintenanceRequested) Parking.DispatchMaintenance(gameObject);
                return;
            }
            if (desired.IsValid && (!HasInstallationSpace || HasInstalled(desired)))
            {
                CancelRequest();
                return;
            }
            // Legacy requests had no stock admission check. Wait for world inventory
            // initialization, then validate once; never cancel a new in-flight fetch
            // merely because its item disappears from the inventory during delivery.
            if (desired.IsValid && !stockChecked)
            {
                if (++inventoryWait < 5) return;
                int available = AvailableStock(desired, true, true);
                if (available < 0) return;
                if (available == 0) { CancelRequest(); return; }
                stockChecked = true;
            }
            // Keep the saved request even when no dock exists. The pending
            // list is consumed only by a free powered dock in this world.
            StopOrder();
            if (MaintenanceRequested) Parking.DispatchMaintenance(gameObject);
        }
        private void Button(string title, System.Action callback, string tooltip)
        {
            Game.Instance.userMenu.AddButton(gameObject, new KIconButtonMenu.ButtonInfo(
                "action_move_to_storage", title, callback, global::Action.NumActions, null, null, null, tooltip));
        }
        private void Menu()
        {
            if (Game.Instance == null || slot == null || !Alive) return;
            if (FleetMenu.Ready)
            {
                Button(RdsLocalization.WithNativeNames("service.robot.manage_flydo", "Manage Flydo", RdsLocalization.Get("service.robot.manage_flydo.native_format", "Manage: {0}"), "STRINGS.ROBOTS.MODELS.FLYDO.NAME"), () => FleetMenu.Open(this),
                    RdsLocalization.Get("service.robot.open_the_flydo_management_screen", "Open the Flydo management screen."));
                return;
            }
            foreach (var installedTag in InstalledTags)
            {
                Tag selected = installedTag;
                Button(string.Format(RdsLocalization.Get("service.menu.remove", "Remove booster: {0}"), Name(selected)), () => Eject(selected),
                    RdsLocalization.Get("service.robot.requests_or_cancels_removal_at_the_dock", "Requests or cancels removal at the dock."));
            }
            if (ExternalSlot()) return;
            if (desired.IsValid)
                Button(string.Format(RdsLocalization.Get("service.menu.cancel", "Cancel booster: {0}"), Name(desired)), CancelRequest,
                    RdsLocalization.Get("service.robot.cancels_pending_delivery", "Cancels pending delivery."));
            else if (HasFreeSlot && CanInstall && !removalRequested)
                foreach (var tag in Supported)
                {
                    if (!CanRequest(tag) || AvailableStock(tag) <= 0) continue;
                    Tag selected = tag;
                    Button(string.Format(RdsLocalization.Get("service.menu.install", "Install: {0}"), Name(tag)), () => Request(selected),
                        RdsLocalization.Get("service.robot.requests_physical_delivery_of_one_booster_requires_a", "Requests physical delivery of one booster. Requires a dock on this asteroid."));
                }
        }
        private void RefreshPanel()
        {
            var screen = DetailsScreen.Instance;
            if (screen != null && screen.target == gameObject) screen.Refresh(gameObject);
        }
        protected override void OnCleanUp()
        {
            Parking.ReleaseRobot(gameObject);
            Parking.RemovePendingMaintenance(this);
            EvacuateSuffocatedChore.RobotUnavailable(gameObject, false);
            HospitalAirRescue.RobotUnavailable(gameObject);
            AquaticNavigation.Forget(GetComponent<Navigator>());
            AquaticProbeReady.Forget(GetComponent<Navigator>());
            ClearFlightSpeed();
            ClearIndustrialCargo();
            Live.Remove(this);
            FleetMenu.RefreshAvailability();
            if (slot != null) slot.OnStorageChange -= OnBoosterStorageChanged;
            DiggingBoosters.Forget(identity);
            // Do not eject here: cleanup is also used during save unload.
            StopOrder();
            base.OnCleanUp();
        }
    }

    [HarmonyPatch(typeof(FetchDroneConfig), nameof(FetchDroneConfig.CreatePrefab))]
    internal static class AddBoosterInstallation
    {
        private static void Postfix(GameObject __result)
        {
            if (__result == null) return;
            var slot = __result.AddComponent<Storage>();
            slot.storageID = BoosterInstallation.SlotId;
            slot.capacityKg = 25f;
            slot.storageFilters = new List<Tag>(BoosterInstallation.Supported);
            slot.showInUI = true;
            slot.allowItemRemoval = false;
            slot.SetDefaultStoredItemModifiers(Storage.StandardSealedStorage);
            var modifiers = __result.GetComponent<Modifiers>();
            string digging = Db.Get().Attributes.Digging.Id;
            if (modifiers != null && !modifiers.initialAttributes.Contains(digging)) modifiers.initialAttributes.Add(digging);
            string construction = Db.Get().Attributes.Construction.Id;
            if (modifiers != null && !modifiers.initialAttributes.Contains(construction)) modifiers.initialAttributes.Add(construction);
            __result.AddOrGet<BoosterInstallation>();
            __result.AddOrGet<UserNameable>();
            __result.AddOrGet<TileEscape>();
        }
    }
}

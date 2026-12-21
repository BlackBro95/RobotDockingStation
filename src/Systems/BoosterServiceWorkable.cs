using System;
using System.Linq;
using Database;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Work is performed at the dock by a qualified duplicant, never by the recipient.
    public sealed class BoosterServiceWorkable : Workable
    {
        private const float InstallationSeconds = 30f;
        internal float VisualWorkRemaining => WorkTimeRemaining;
        private static readonly string[] TechnicalSkillIds = { "Technicals1", "Technicals2", "Engineering1" };
        private string[] qualifiedSkills = Array.Empty<string>();
        private ChoreType nativeChore;
        private bool resolved;
        private static object Read(object target, string name)
        {
            if (target == null) return null;
            var type = target.GetType();
            var field = AccessTools.Field(type, name);
            if (field != null) return field.GetValue(target);
            var property = AccessTools.Property(type, name);
            return property == null ? null : property.GetValue(target, null);
        }
        protected override void OnPrefabInit()
        {
            base.OnPrefabInit();
            SetWorkTime(InstallationSeconds);
        }
        protected override void OnSpawn()
        {
            base.OnSpawn();
            var building = GetComponent<Building>();
            if (building != null && building.Def != null && building.Def.WidthInCells == 6)
            {
                // Experimental operator anchor for the advanced crafting interaction.
                // Alpha.112i: one cell left from 112h. Keep native animation, facing and reachability refresh.
                SetOffsets(new[] { new CellOffset(2, 0) });
                faceTargetWhenWorking = false;
                RefreshReachability();
            }
        }
        public override AnimInfo GetAnim(WorkerBase worker)
        {
            var result = base.GetAnim(worker);
            if (worker != null && !worker.IsFetchDrone())
            {
                // The advanced crafting table uses this native interaction in DLC3.
                // Preserve the previous interaction when that asset is unavailable.
                var native = Assets.GetAnim("anim_interacts_advanced_crafting_table_kanim");
                string interaction = "advanced-crafting";
                if (native == null)
                {
                    native = Assets.GetAnim("anim_interacts_material_research_centre_kanim");
                    interaction = native != null ? "materials-study-fallback" : "fallback";
                }
                if (native != null) result.overrideAnims = new[] { native };
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] DockVisual operator interaction=" + interaction);
            }
            return result;
        }
        internal void PrepareNewRequest(bool removal, bool dismantle, float repairSeconds = 0f) => SetWorkTime(repairSeconds > 0f ? repairSeconds : dismantle ? 60f : removal ? 20f : InstallationSeconds);
        internal bool TryResolveNative(out ChoreType chore)
        {
            if (!resolved)
            {
                try
                {
                    // Each learned skill qualifies independently, including bionic skill trees.
                    // Never infer eligibility from a tier or prerequisite relationship.
                    var skills = Db.Get().Skills.resources;
                    qualifiedSkills = TechnicalSkillIds.Where(id => skills.Any(s => s.Id == id)).ToArray();
                    nativeChore = Db.Get().ChoreTypes.Fabricate;
                    resolved = true;
                    if (qualifiedSkills.Length != TechnicalSkillIds.Length)
                        Debug.LogWarning("[RobotDockingStation] Booster service missing technical skill IDs=" +
                            string.Join(",", TechnicalSkillIds.Except(qualifiedSkills)));
                    if (qualifiedSkills.Length == 0 || nativeChore == null)
                    {
                        Debug.LogWarning("[RobotDockingStation] Booster service technical skill lookup failed; skill IDs=" + string.Join(",", skills.Select(s => s.Id)));
                    }
                    else
                    {
                        if (GlobalOptions.Current.VerboseDiagnostics)
                            Debug.Log("[RobotDockingStation] Booster service resolved technical skills (OR)=" + string.Join(",", qualifiedSkills) + " chore=" + nativeChore.Id);
                        // The table remains only an optional source of work animation/settings.
                        try
                        {
                            var table = Assets.GetPrefab(CraftingTableConfig.ID);
                            var tableWork = table == null ? null : table.GetComponent<ComplexFabricatorWorkable>();
                            foreach (string name in new[] { "attributeConverter", "overrideAnims", "workerStatusItem" })
                            {
                                var field = AccessTools.Field(typeof(Workable), name);
                                var value = Read(tableWork, name);
                                if (field != null && value != null && field.FieldType.IsInstanceOfType(value)) field.SetValue(this, value);
                            }
                        }
                        catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] Booster service optional work settings: " + ex.Message); }
                    }
                }
                catch (Exception ex)
                {
                    resolved = true;
                    qualifiedSkills = Array.Empty<string>();
                    nativeChore = null;
                    Debug.LogWarning("[RobotDockingStation] Booster service technical skill lookup failed: " + ex);
                }
            }
            chore = nativeChore;
            return chore != null && qualifiedSkills.Length > 0;
        }
        internal bool IsQualifiedResume(MinionResume resume)
        {
            if (resume == null) return false;
            foreach (var id in qualifiedSkills)
                if (resume.HasMasteredSkill(id)) return true;
            // Vanilla booster Op1 grants CanPowerTinker and CanCraftElectronics;
            // Op2 grants CanBuildAdvancedPower and ConveyorBuild. HasPerk includes
            // AdditionalGrantedSkillPerkIDs, unlike HasMasteredSkill.
            var perks = Db.Get().SkillPerks;
            return resume.HasPerk(perks.CanPowerTinker) ||
                   resume.HasPerk(perks.CanCraftElectronics) ||
                   resume.HasPerk(perks.CanBuildAdvancedPower) ||
                   resume.HasPerk(perks.ConveyorBuild);
        }
        internal bool IsQualified(WorkerBase worker)
        {
            if (worker == null || worker.IsFetchDrone()) return false;
            return IsQualifiedResume(worker.GetComponent<MinionResume>());
        }
        internal Chore.Precondition ServiceReadiness => new Chore.Precondition
        {
            id = "RDSBoosterServiceReadiness",
            description = RdsLocalization.Get("service.requirement.waiting_for_flydo_power_and_materials", "Waiting for Flydo, power and materials"),
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                var dock = GetComponent<DockBoosterStorage>();
                return dock != null && dock.CanRunChore(context.chore);
            },
            canExecuteOnAnyThread = false
        };
        internal Chore.Precondition TechnicalQualification => new Chore.Precondition
        {
            id = "RDSBoosterTechnicalQualification",
            description = RdsLocalization.WithNativeNames("service.requirement.requires_improved_tinkering_electrical_engineering_or_mechatronics_engineering", "Requires Improved Tinkering, Electrical Engineering OR Mechatronics Engineering",
                RdsLocalization.Get("service.requirement.technical_format", "Requires {0}, {1} OR {2}"),
                "STRINGS.DUPLICANTS.ROLES.MACHINE_TECHNICIAN.NAME",
                "STRINGS.DUPLICANTS.ROLES.POWER_TECHNICIAN.NAME",
                "STRINGS.DUPLICANTS.ROLES.MECHATRONIC_ENGINEER.NAME"),
            fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                if (context.consumerState == null) return false;
                var id = context.consumerState.prefabid;
                // Only qualified duplicants (including bionic duplicants).
                return id != null && id.GetComponent<WorkerBase>() is WorkerBase worker &&
                    !worker.IsFetchDrone() && IsQualifiedResume(context.consumerState.resume);
            },
            canExecuteOnAnyThread = false
        };
        // The prototype arm is visual only. Native work time, power, delivery and
        // completion remain authoritative. A missing clip never blocks the chore.
        protected override void OnStartWork(WorkerBase worker)
        {
            base.OnStartWork(worker);
            var service = GetComponent<DockBoosterStorage>();
            if (service == null || !service.BeginWorker(worker)) return;
            try
            {
                var anim = GetComponent<KBatchedAnimController>();
                if (anim == null || !anim.HasAnimation("working_pre") || !anim.HasAnimation("working_loop")) return;
                var current = anim.GetCurrentAnim();
                if (current == null || (current.name != "working_pre" && current.name != "working_loop"))
                    anim.Play(new HashedString[] { "working_pre", "working_loop" }, KAnim.PlayMode.Loop);
                GetComponent<MaintenanceVisual>()?.Begin(worker);
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] DockVisual service start dock=" + gameObject.GetInstanceID()
                    + " worker=" + (worker == null ? 0 : worker.gameObject.GetInstanceID())
                    + " workerType=" + (worker == null ? "none" : worker.IsFetchDrone() ? "Flydo" : "Duplicant")
                    + " remainingSeconds=" + WorkTimeRemaining
                    + " workerAnim=" + (worker == null ? "none" : worker.GetAnimController()?.GetCurrentAnim()?.name ?? "none"));
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] DockVisual start failed: " + ex.Message); }
        }

        protected override void OnStopWork(WorkerBase worker)
        {
            GetComponent<MaintenanceVisual>()?.End("work stopped");
            GetComponent<DockBoosterStorage>()?.StopWorker(worker);
            base.OnStopWork(worker);
            try
            {
                var anim = GetComponent<KBatchedAnimController>();
                if (anim == null || !anim.HasAnimation("off") || !anim.HasAnimation("working_loop")) return;
                // The visual proxy may already have started the native arm retraction.
                // Do not redeploy/replay it at the real completion or cancellation.
                string current = anim.GetCurrentAnim()?.name;
                if (current != "working_pst" && current != "off")
                {
                    if (anim.HasAnimation("working_pst"))
                        anim.Play(new HashedString[] { "working_pst", "off" }, KAnim.PlayMode.Loop);
                    else anim.Play("off", KAnim.PlayMode.Loop);
                }
                if (GlobalOptions.Current.VerboseDiagnostics)
                    Debug.Log("[RobotDockingStation] DockVisual service stop dock=" + gameObject.GetInstanceID());
            }
            catch (Exception ex) { Debug.LogWarning("[RobotDockingStation] DockVisual stop failed: " + ex.Message); }
        }

        protected override void OnCompleteWork(WorkerBase worker)
        {
            GetComponent<MaintenanceVisual>()?.End("work completed");
            base.OnCompleteWork(worker);
            GetComponent<DockBoosterStorage>()?.FinishService(worker);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Database;
using HarmonyLib;
using Klei.AI;
using UnityEngine;

namespace RobotDockingStation
{
    // The physical slot is authoritative; the worker-thread precondition reads only
    // an immutable snapshot, never Unity components, inventory or navigation.
    internal static class DiggingBoosters
    {
        internal static readonly Tag Basic = "Booster_Dig1";
        internal static readonly Tag Extreme = "Booster_Dig2";
        internal static readonly Tag Construction = "Booster_Construct1", Mechatronics = "Booster_Op2";
        internal static readonly Tag Tidying = "Booster_Tidy1";
        private static readonly HashedString Plumbing = "CanDoPlumbing";
        internal static bool IsTidyingChore(Chore chore) => chore is WorkChore<Moppable> || chore is WorkChore<EmptyConduitWorkable>;
        internal static bool OwnsSlot(KPrefabID identity) => !ReferenceEquals(identity, null) && States.TryGetValue(identity, out _);
        [Flags]
        internal enum Chips { None = 0, Dig = 1, Extreme = 2, Build = 4, Mechatronics = 8, Tidy = 16 }
        internal static Chips Flag(Tag tag) => tag == Basic ? Chips.Dig : tag == Extreme ? Chips.Extreme :
            tag == Construction ? Chips.Build : tag == Mechatronics ? Chips.Mechatronics : tag == Tidying ? Chips.Tidy : Chips.None;
        internal static bool CanDig(Chips chips) => (chips & (Chips.Dig | Chips.Extreme)) != 0;
        internal static bool CanBuild(Chips chips) => (chips & (Chips.Build | Chips.Mechatronics)) != 0;
        internal static bool CanTidy(Chips chips) => (chips & Chips.Tidy) != 0;
        internal static bool HasMechatronics(Chips chips) => (chips & Chips.Mechatronics) != 0;
        internal static bool CanTidy(KPrefabID identity) => CanTidy(Read(identity)?.Mask ?? Chips.None);
        private sealed class Snapshot
        {
            internal readonly Chips Mask;
            internal readonly HashedString[] DigPerks, BuildPerks, TidyPerks;
            internal Snapshot(Chips mask, HashedString[] dig, HashedString[] build, HashedString[] tidy)
            { Mask = mask; DigPerks = dig; BuildPerks = build; TidyPerks = tidy; }
        }
        private sealed class State { internal volatile Snapshot Installed; }
        internal static bool IsConstruction(Tag tag) => tag == Construction || tag == Mechatronics;
        internal static bool IsConstructionChore(Chore chore) => chore is WorkChore<Constructable> || chore is WorkChore<Deconstructable> || chore is WorkChore<Demolishable>;
        private static Snapshot Read(KPrefabID identity) => !ReferenceEquals(identity, null) && States.TryGetValue(identity, out var state) ? state.Installed : null;
        internal static bool CanBuild(KPrefabID identity) => CanBuild(Read(identity)?.Mask ?? Chips.None);
        private static readonly ConditionalWeakTable<KPrefabID, State> States = new ConditionalWeakTable<KPrefabID, State>();
        internal static bool IsDigging(Tag tag) => tag == Basic || tag == Extreme;
        internal static void Publish(KPrefabID identity, Chips mask)
        {
            if (ReferenceEquals(identity, null)) return;
            var state = States.GetValue(identity, _ => new State());
            if (mask == Chips.None) { state.Installed = null; return; }
            var dig = new HashSet<HashedString>();
            var build = new HashSet<HashedString>();
            var tidy = new HashSet<HashedString>();
            if (CanDig(mask)) { AddPerks(Basic, dig); if ((mask & Chips.Extreme) != 0) AddPerks(Extreme, dig); }
            if (CanBuild(mask)) { AddPerks(Construction, build); if (HasMechatronics(mask)) AddPerks(Mechatronics, build); }
            if (CanTidy(mask)) { AddPerks(Tidying, tidy); tidy.RemoveWhere(perk => perk != Plumbing); }
            state.Installed = new Snapshot(mask, Copy(dig), Copy(build), Copy(tidy));
        }
        private static HashedString[] Copy(HashSet<HashedString> perks)
        {
            var result = new HashedString[perks.Count]; perks.CopyTo(result); return result;
        }
        private static void AddPerks(Tag tag, HashSet<HashedString> perks)
        {
            if (BionicUpgradeComponentConfig.UpgradesData.TryGetValue(tag, out var data) && data.skillPerks != null)
                foreach (string perk in data.skillPerks) perks.Add(new HashedString(perk));
        }
        internal static void Forget(KPrefabID identity)
        {
            if (!ReferenceEquals(identity, null)) States.Remove(identity);
        }
        internal static bool Meets(ref Chore.Precondition.Context context, object data)
        {
            if (context.consumerState == null ||
                !ReferenceEquals(context.consumerState.resume, null)) return false;
            var id = context.consumerState.prefabid;
            var installed = Read(id);
            if (installed == null) return false;
            // Keep perk domains separate even when several cartridges are installed.
            var perks = context.chore is WorkChore<Diggable> ? installed.DigPerks :
                IsConstructionChore(context.chore) ? installed.BuildPerks :
                context.chore is WorkChore<EmptyConduitWorkable> ? installed.TidyPerks : null;
            if (perks == null || perks.Length == 0) return false;
            HashedString requirement;
            if (data is SkillPerk perk) requirement = perk.IdHash;
            else if (data is HashedString hash) requirement = hash;
            else if (data is string text) requirement = new HashedString(text);
            else return false;
            return Array.IndexOf(perks, requirement) >= 0;
        }
    }

    [HarmonyPatch(typeof(ChorePreconditions), MethodType.Constructor)]
    internal static class DiggingSkillPermission
    {
        private static void Postfix(ChorePreconditions __instance)
        {
            var original = __instance.HasSkillPerk.fn;
            __instance.HasSkillPerk.fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                return DiggingBoosters.Meets(ref context, data) || original(ref context, data);
            };
            var minion = __instance.IsMinion.fn;
            __instance.IsMinion.fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                return (context.consumerState != null && ((DiggingBoosters.IsConstructionChore(context.chore) &&
                    DiggingBoosters.CanBuild(context.consumerState.prefabid)) || (DiggingBoosters.IsTidyingChore(context.chore) && DiggingBoosters.CanTidy(context.consumerState.prefabid)))) || minion(ref context, data);
            };
            var noRobot = __instance.IsNotARobot.fn;
            __instance.IsNotARobot.fn = delegate(ref Chore.Precondition.Context context, object data)
            {
                return (context.consumerState != null && ((DiggingBoosters.IsConstructionChore(context.chore) &&
                    DiggingBoosters.CanBuild(context.consumerState.prefabid)) || (DiggingBoosters.IsTidyingChore(context.chore) && DiggingBoosters.CanTidy(context.consumerState.prefabid)))) || noRobot(ref context, data);
            };
        }
    }

    // Only these concrete workables gain permission, never the entire Operate group.
    [HarmonyPatch(typeof(ChoreConsumer), "IsPermittedOrEnabled")]
    internal static class ConstructionWorkPermission
    {
        private static void Postfix(ChoreConsumer __instance, Chore __1, ref bool __result)
        {
            var state = __instance.consumerState;
            if (state == null || !ReferenceEquals(state.resume, null)) return;
            if (DiggingBoosters.IsConstructionChore(__1) && DiggingBoosters.CanBuild(state.prefabid)) __result = true;
            else if (DiggingBoosters.IsTidyingChore(__1)) __result = DiggingBoosters.CanTidy(state.prefabid) || (__result && !DiggingBoosters.OwnsSlot(state.prefabid));
            else if (__1 is WorkChore<BoosterServiceWorkable>) __result = false;
        }
    }

    // Vanilla disables the Dig group during FetchDrone.OnSpawn. Restore the
    // installed cartridge's permission after that native initialization.
    [HarmonyPatch(typeof(FetchDrone), "OnSpawn")]
    internal static class RestoreDiggingPermission
    {
        private static void Postfix(FetchDrone __instance)
        {
            __instance.GetComponent<BoosterInstallation>()?.RefreshDiggingPermission();
        }
    }

    // Reuse the native drone build animation for missing dig or demolition contexts.
    [HarmonyPatch(typeof(MultitoolController), "GetDroneAnimationStrings")]
    internal static class DiggingAnimationFallback
    {
        private static readonly HashedString Dig = "dig", Specialist = "specialistdig", Demolish = "demolish", Build = "build";
        private static bool Prefix(HashedString __0, Dictionary<HashedString, string[]> ___drone_anims, ref string[] __result)
        {
            if ((__0 != Dig && __0 != Specialist && __0 != Demolish) || ___drone_anims == null || ___drone_anims.ContainsKey(__0)) return true;
            if (!___drone_anims.TryGetValue(Build, out var anims)) return true;
            __result = anims;
            return false;
        }
    }
    // Native mop animation is not available for drones. Use the native build tool
    // only for our qualified drone, leaving duplicants and external slots untouched.
    [HarmonyPatch(typeof(Workable), "GetAnim")]
    internal static class TidyingAnimationFallback
    {
        private static bool Prefix(Workable __instance, WorkerBase __0, ref Workable.AnimInfo __result)
        {
            if (!(__instance is Moppable) || __0 == null || !__0.IsFetchDrone() ||
                !DiggingBoosters.CanTidy(__0.GetComponent<KPrefabID>())) return true;
            __result = new Workable.AnimInfo
            {
                smi = new MultitoolController.Instance(__instance, __0, "build", Assets.GetPrefab(EffectConfigs.BuildSplashId))
            };
            return false;
        }
    }
}

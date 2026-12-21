using STRINGS;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TUNING;
using UnityEngine;

namespace RobotDockingStation
{
    internal static class RdsElectrobank
    {
        internal const string ChargedId = "RDSElectrobank1";
        internal const string EmptyId = "RDSElectrobank1Empty";
        internal static string Id(int model, bool charged) => "RDSElectrobank" + model + (charged ? "" : "Empty");
        internal static SimHashes Material(int model) => model == 2 ? SimHashes.Steel : model == 3 ? SimHashes.TempConductorSolid : SimHashes.Copper;
        internal static string ResearchId(int model) => model == 2 ? "PrettyGoodConductors" : model == 3 ? "RenewableEnergy" : "Acoustics";
        internal static string Name(bool charged, int model = 1)
        {
            string name = model == 1 ? RdsLocalization.Get("battery.model.1.name", "Rechargeable Power Bank")
                : model == 2 ? RdsLocalization.Get("battery.model.2.name", "Sealed Power Bank")
                : RdsLocalization.Get("battery.model.3.name", "High-Density Power Bank");
            return charged ? name : string.Format(RdsLocalization.Get("battery.depleted", "{0} (Depleted)"), name);
        }
        internal static string Description => Describe(1);
        internal static string Describe(int model) => string.Format(
            RdsLocalization.Get("battery.description", "Rechargeable power bank for Flydos only. Stores {0} kJ. {1}"),
            60 + 60 * model, model == 1 ? RdsLocalization.Get("battery.not_waterproof", "Not waterproof.") : RdsLocalization.Get("battery.waterproof", "Waterproof."));

        internal static GameObject Create(bool charged, int model)
        {
            string id = Id(model, charged);
            string anim = "rds_electrobank_" + model + (charged ? "" : "_empty") + "_kanim";
            string key = "STRINGS.ITEMS.INDUSTRIAL_PRODUCTS." + id.ToUpperInvariant();
            // The native battery Codex generator extracts its subentry ID from this link.
            string linkedName = UI.FormatAsLink(Name(charged, model), id.ToUpperInvariant());
            Strings.Add(key + ".NAME", linkedName);
            Strings.Add(key + ".DESC", Describe(model));
            // Native 20 kg unit mass; capacity is specific to the model.
            // The empty version is an item, not an Electrobank component with charge.
            var go = EntityTemplates.CreateLooseEntity(id, linkedName, Describe(model), 20f,
                unitMass: true, Assets.GetAnim(anim), "idle1", Grid.SceneLayer.Ore,
                EntityTemplates.CollisionShape.RECTANGLE, 0.5f, 0.8f, isPickupable: true,
                0, Material(model), new List<Tag> {
                    charged ? GameTags.ChargedPortableBattery : GameTags.EmptyPortableBattery,
                    GameTags.PedestalDisplayable
                });
            go.AddTag(GameTags.IndustrialProduct);
            if (charged)
            {
                var bank = go.AddComponent<Electrobank>();
                bank.rechargeable = true;
                if (model > 1) bank.FullyCharge();
                if (!Assets.IsTagCountable(GameTags.ChargedPortableBattery))
                    Assets.AddCountableTag(GameTags.ChargedPortableBattery);
            }
            go.AddOrGet<OccupyArea>().SetCellOffsets(EntityTemplates.GenerateOffsets(1, 1));
            go.AddOrGet<DecorProvider>().SetValues(DECOR.PENALTY.TIER0);
            return go;
        }
    }

    public abstract class RdsElectrobankConfigBase : IEntityConfig, IHasDlcRestrictions
    {
        protected abstract bool Charged { get; }
        protected virtual int Model => 1;
        // net48 requires the legacy interface member; DLC restrictions remain authoritative.
        // Legacy interface member is required by net48. Null selects IHasDlcRestrictions.
        string[] IEntityConfig.GetDlcIds() => null;
        public string[] GetAnyRequiredDlcIds() => null;
        public string[] GetRequiredDlcIds() => DlcManager.DLC3;
        public string[] GetForbiddenDlcIds() => null;
        public GameObject CreatePrefab() => RdsElectrobank.Create(Charged, Model);
        public void OnPrefabInit(GameObject prefab) { }
        public void OnSpawn(GameObject instance) { }
    }
    public sealed class RdsElectrobank1Config : RdsElectrobankConfigBase
    {
        protected override bool Charged => true;
    }
    public sealed class RdsElectrobank1EmptyConfig : RdsElectrobankConfigBase
    {
        protected override bool Charged => false;
    }

    public sealed class RdsElectrobank2Config : RdsElectrobankConfigBase
    {
        protected override int Model => 2;
        protected override bool Charged => true;
    }
    public sealed class RdsElectrobank2EmptyConfig : RdsElectrobankConfigBase
    {
        protected override int Model => 2;
        protected override bool Charged => false;
    }
    public sealed class RdsElectrobank3Config : RdsElectrobankConfigBase
    {
        protected override int Model => 3;
        protected override bool Charged => true;
    }
    public sealed class RdsElectrobank3EmptyConfig : RdsElectrobankConfigBase
    {
        protected override int Model => 3;
        protected override bool Charged => false;
    }
    [HarmonyPatch(typeof(Electrobank), "EvaluateWaterDamage")]
    internal static class RdsWaterProtection
    {
        private static bool Prefix(Electrobank __instance)
        {
            Tag id = __instance.gameObject.PrefabID();
            return id != RdsElectrobank.Id(2, true) && id != RdsElectrobank.Id(3, true);
        }
    }

    // Replace only the RDS pair. Vanilla and third-party models are not changed.
    [HarmonyPatch(typeof(Electrobank), "Replace")]
    internal static class RdsElectrobankReplacePatch
    {
        private static void Prefix(GameObject __0, ref Tag __1)
        {
            if (__0 == null) return;
            Tag id = __0.PrefabID();
            for (int model = 1; model <= 3; model++)
            {
                if (id == RdsElectrobank.Id(model, true) && __1 == "EmptyElectrobank")
                { __1 = RdsElectrobank.Id(model, false); return; }
                if (id == RdsElectrobank.Id(model, false) && __1 == "Electrobank")
                { __1 = RdsElectrobank.Id(model, true); return; }
            }
        }
    }

    // A charger creates a fresh charged object via Replace; set the new bank's
    // full charge explicitly rather than relying on the native 120 kJ initializer.
    [HarmonyPatch(typeof(Electrobank), nameof(Electrobank.ReplaceEmptyWithCharged))]
    internal static class RdsChargeConversion
    {
        private static void Postfix(GameObject __result)
        {
            if (__result == null) return;
            var bank = __result.GetComponent<Electrobank>();
            if (bank != null && RdsBatteryCapacity.Model(__result.PrefabID()) > 120000f)
                bank.FullyCharge();
        }
    }

    // Do not offer RDS batteries to stationary power-bank dischargers.
    [HarmonyPatch]
    internal static class RdsElectrobankDischargerPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(SmallElectrobankDischargerConfig), "ConfigureBuildingTemplate");
            yield return AccessTools.Method(typeof(LargeElectrobankDischargerConfig), "ConfigureBuildingTemplate");
        }
        private static void Postfix(GameObject __0)
        {
            var filter = __0.GetComponent<TreeFilterable>();
            if (filter != null)
                for (int model = 1; model <= 3; model++)
                    filter.ForbiddenTags.Add(RdsElectrobank.Id(model, true));
        }
    }

    [HarmonyPatch(typeof(AdvancedCraftingTableConfig), "ConfigureRecipes")]
    internal static class RdsElectrobankRecipePatch
    {
        private static void Postfix()
        {
            var vanilla = ElectrobankConfig.recipe;
            if (vanilla == null) { Debug.LogWarning("[RobotDockingStation] RDS I recipe skipped: native electrobank recipe unavailable."); return; }
            Register(vanilla, 1, new[] {
                new ComplexRecipe.RecipeElement(SimHashes.Copper.CreateTag(), 10f),
                new ComplexRecipe.RecipeElement(SimHashes.Iron.CreateTag(), 5f),
                new ComplexRecipe.RecipeElement(SimHashes.Water.CreateTag(), 5f)
            });
            Register(vanilla, 2, new[] {
                new ComplexRecipe.RecipeElement((Tag)"Steel", 10f),
                new ComplexRecipe.RecipeElement((Tag)"Polypropylene", 5f),
                new ComplexRecipe.RecipeElement((Tag)"Sulfur", 5f)
            });
            Register(vanilla, 3, new[] {
                new ComplexRecipe.RecipeElement(SimHashes.TempConductorSolid.CreateTag(), 10f),
                new ComplexRecipe.RecipeElement((Tag)"Niobium", 5f),
                new ComplexRecipe.RecipeElement((Tag)"SuperCoolant", 5f)
            });
        }
        private static void Register(ComplexRecipe vanilla, int model, ComplexRecipe.RecipeElement[] ingredients)
        {
            string charged = RdsElectrobank.Id(model, true);
            // Manufacture a fully charged bank; existing prefab initialization supplies its model capacity.
            var results = new[] { new ComplexRecipe.RecipeElement(charged, 1f) };
            string id = ComplexRecipeManager.MakeRecipeID("AdvancedCraftingTable", ingredients, results);
            var recipe = new ComplexRecipe(id, ingredients, results);
            recipe.time = 30f * model;
            recipe.description = RdsElectrobank.Describe(model);
            recipe.nameDisplay = vanilla.nameDisplay;
            recipe.customName = RdsElectrobank.Name(true, model);
            recipe.customSpritePrefabID = charged;
            recipe.fabricators = new List<Tag>(vanilla.fabricators);
            // Share the energy-tree unlock with the native TechItem registration.
            string requestedTech = RdsElectrobank.ResearchId(model);
            recipe.requiredTech = !string.IsNullOrEmpty(requestedTech) && Db.Get().Techs.TryGet(requestedTech) != null
                ? requestedTech : vanilla.requiredTech;
            if (recipe.requiredTech != requestedTech)
                Debug.LogWarning("[RobotDockingStation] Missing battery technology " + requestedTech + "; using native unlock.");
            recipe.sortOrder = vanilla.sortOrder + model;
            recipe.SetDLCRestrictions(DlcManager.DLC3, null);
            Debug.Log("[RobotDockingStation] RDS recipe registered: " + charged + " (20 kg, fully charged; material=" + RdsElectrobank.Material(model) + ").");
        }
    }
    // One startup diagnostic after the native recipe expansion, not a runtime poll.
    [HarmonyPatch(typeof(ComplexRecipeManager), "PostProcess")]
    internal static class RdsElectrobankRecipeAudit
    {
        private static bool IsRdsCharged(Tag id) => id == RdsElectrobank.Id(1, true) || id == RdsElectrobank.Id(2, true) || id == RdsElectrobank.Id(3, true);
        private static void Postfix(ComplexRecipeManager __instance)
        {
            int count = 0;
            foreach (var recipe in __instance.recipes)
            {
                if (recipe.results.Length == 0 || !IsRdsCharged(recipe.results[0].material))
                    continue;
                count++;
                Debug.Log("[RobotDockingStation] RDS recipe variant: " + recipe.id +
                    " tech=" + recipe.requiredTech);
            }
            Debug.Log("[RobotDockingStation] RDS recipe postprocess variants=" + count);
        }
    }

}

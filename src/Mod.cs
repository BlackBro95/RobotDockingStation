using HarmonyLib;
using KMod;
using TUNING;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;

namespace RobotDockingStation
{
    public sealed class Mod : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            PUtil.InitLibrary();
            new POptions().RegisterOptions(this, typeof(GlobalOptions));
            RdsLocalization.Initialize();
            GlobalOptions.Load();
            UnityEngine.Debug.Log("[RobotDockingStation] RDSStartup version=1.0.1" +
                " verbose=" + GlobalOptions.Current.VerboseDiagnostics +
                " performance=" + GlobalOptions.Current.PerformanceDiagnostics +
                " debugInstant=" + GlobalOptions.Current.DebugInstant);
            PerformanceProbe.Configure(GlobalOptions.Current.PerformanceDiagnostics);
            for (int model = 1; model <= 3; model++)
                GameTags.BionicIncompatibleBatteries.Add(RdsElectrobank.Id(model, true));
            base.OnLoad(harmony);
            HospitalAirRescue.Install(harmony);
        }
    }

    [HarmonyPatch(typeof(GeneratedBuildings), nameof(GeneratedBuildings.LoadGeneratedBuildings))]
    internal static class RegisterBuilding
    {
        private static void Prefix()
        {
            ModStrings.Register();
            // Equipment is the native Stations build-menu category.
            // Reuse the advanced crafting station's native subcategory when
            // available instead of hard-coding a sanitation group.
            if (BUILDINGS.PLANSUBCATEGORYSORTING.TryGetValue(AdvancedCraftingTableConfig.ID, out string subcategory) &&
                !string.IsNullOrEmpty(subcategory))
            {
                BUILDINGS.PLANSUBCATEGORYSORTING[DockingStationConfig.ID] = subcategory;
                ModUtil.AddBuildingToPlanScreen("Equipment", DockingStationConfig.ID, subcategory);
            }
            else
                ModUtil.AddBuildingToPlanScreen("Equipment", DockingStationConfig.ID);
        }
    }

    [HarmonyPatch(typeof(Db), nameof(Db.Initialize))]
    internal static class RegisterResearch
    {
        private static void Prefix() => ModStrings.Register();
        private static void Postfix()
        {
            var tech = Db.Get().Techs.TryGet("ArtificialFriends");
            if (tech != null && !tech.unlockedItemIDs.Contains(DockingStationConfig.ID))
                tech.unlockedItemIDs.Add(DockingStationConfig.ID);
        }
    }
}

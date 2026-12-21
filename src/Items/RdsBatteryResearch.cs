using HarmonyLib;
using STRINGS;
using UnityEngine;

namespace RobotDockingStation
{
    // Native TechItems.AddTechItem resolves its parent through unlockedItemIDs.
    // Register after the native items, before the research UI is constructed.
    [HarmonyPatch(typeof(Database.TechItems), nameof(Database.TechItems.Init))]
    internal static class RdsBatteryResearch
    {
        private static void Postfix(Database.TechItems __instance)
        {
            if (!DlcManager.IsCorrectDlcSubscribed(DlcManager.DLC3, null)) return;
            for (int model = 1; model <= 3; model++)
            {
                string id = RdsElectrobank.Id(model, true);
                string techId = RdsElectrobank.ResearchId(model);
                var tech = Db.Get().Techs.TryGet(techId);
                if (tech == null)
                {
                    Debug.LogWarning("[RobotDockingStation] Missing battery technology " + techId);
                    continue;
                }
                if (!tech.unlockedItemIDs.Contains(id)) tech.unlockedItemIDs.Add(id);
                Tag prefabTag = id;
                var item = __instance.AddTechItem(id, RdsElectrobank.Name(true, model),
                    RdsElectrobank.Describe(model), (anim, centered) => Def.GetUISprite(prefabTag).first,
                    requiredDlcIds: DlcManager.DLC3, forbiddenDlcIds: null);
                if (item == null)
                {
                    Debug.LogWarning("[RobotDockingStation] Battery research registration failed: " + id);
                    continue;
                }
                item.AddSearchTerms(SEARCH_TERMS.BATTERY);
                Debug.Log("[RobotDockingStation] Battery research registered: " + id + " tech=" + item.parentTechId);
            }
        }
    }
}

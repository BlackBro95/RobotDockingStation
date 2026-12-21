using STRINGS;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // The native generator registers charged Electrobank prefabs using the link
    // in their proper names. Empty batteries intentionally lack that component.
    // Add the missing empty subentry using the same native page layout.
    [HarmonyPatch(typeof(CodexEntryGenerator), nameof(CodexEntryGenerator.GenerateElectrobankEntries))]
    internal static class RdsBatteryCodex
    {
        private const string Category = "ELECTROBANKS";

        private static void Postfix()
        {
            CodexEntry parent = CodexCache.FindEntry(Category);
            if (parent == null) return;
            for (int model = 1; model <= 3; model++)
            {
                EnsureEntry(parent, RdsElectrobank.Id(model, true));
                EnsureEntry(parent, RdsElectrobank.Id(model, false));
            }
        }

        private static void EnsureEntry(CodexEntry parent, string prefabId)
        {
            GameObject item = Assets.TryGetPrefab(prefabId);
            if (item == null || item.HasTag(GameTags.DeprecatedContent)) return;
            string name = item.GetProperName();
            string id = UI.ExtractLinkID(name);
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[RobotDockingStation] Battery Codex link missing for " + prefabId);
                return;
            }
            if (parent.subEntries.Find(x => x.id == id) != null)
            {
                Debug.Log("[RobotDockingStation] Battery Codex native entry: " + id);
                return;
            }
            var containers = new List<ContentContainer>();
            CodexEntryGenerator.GenerateTitleContainers(name, containers);
            Sprite icon = Def.GetUISprite(item).first;
            if (icon != null) CodexEntryGenerator.GenerateImageContainers(icon, containers);
            var content = new List<ICodexWidget> {
                new CodexText(item.GetComponent<InfoDescription>().description),
                new CodexSpacer()
            };
            containers.Add(new ContentContainer(content, ContentContainer.ContentLayout.Vertical));
            CodexEntryGenerator_Elements.GenerateMadeAndUsedContainers(item.PrefabID(), containers);
            var entry = new SubEntry(id, Category, containers, name);
            entry.icon = icon;
            parent.subEntries.Add(entry);
            Debug.Log("[RobotDockingStation] Battery Codex added entry: " + id);
        }
    }
}

using System;
using UnityEngine;

namespace RobotDockingStation
{
    // Stable numeric IDs used by serialized progression.
    internal static class UpgradePreview
    {
        private static readonly string[] En = { "Processing I", "Processing II", "Hardware I", "Hardware II", "Multiprocessing", "ECO Firmware I", "ECO Firmware II", "Thrusters I", "Thrusters II", "Optimized Core", "Sealing I", "Aquatic Stabilization", "Aquatic Propulsion I", "Aquatic Propulsion II", "Amphibious Operation", "Medical Assistance", "Medical Transport I", "Medical Transport II", "Advanced Medical Support", "First Response", "Rapid Response I", "Rapid Response II", "Critical Rescue" };
        private static readonly string[] EffectsEn = { "Industrial work speed: 110%", "Industrial work speed: 125%", "Cargo capacity: 150%", "Cargo capacity: 200%", "+2 cartridge slots", "Power consumption: 85% of normal activity consumption", "Power consumption: 70% of normal activity consumption", "Flight speed: 125%", "Flight speed: 150%", "Power consumption: 50% of normal activity consumption", "Prevents drowning death; initial aquatic mobility: 25%; underwater technical work requires Amphibious Operation", "Removes underwater work penalty; full industrial productivity; mobility unchanged", "Aquatic speed: 60% of configured speed; power per second unchanged", "Aquatic speed: 100% of configured speed; power per second unchanged", "Enables underwater technical work subject to cartridges; 50% of industrial productivity until Aquatic Stabilization", "Unlocks hospital rescue", "Hospital flight: up to 150% of normal speed (boost cap: {0} tiles/s); +25% effort during acceleration unless Advanced Medical Support is learned.", "Hospital flight: up to 200% of normal speed (boost cap: {0} tiles/s); +25% effort during acceleration unless Advanced Medical Support is learned.", "Removes the 25% effort surcharge during hospital acceleration", "Unlocks suffocation evacuation", "Emergency flight: up to 200% of normal speed (boost cap: {0} tiles/s); +25% effort during acceleration.", "Emergency flight: up to 300% of normal speed (boost cap: {0} tiles/s); +25% effort during acceleration.", "Reduces estimated energy reserve from 20% to 5% for suffocation evacuation only" };
        internal const int GroupCount = 4;
        internal static string Name(int id) => RdsLocalization.Get(SkillKey(id, "name"), En[id]);
        private static string SkillKey(int id, string field) =>
            "skill." + id.ToString("D2", System.Globalization.CultureInfo.InvariantCulture) + "." + field;
        internal static string Effect(int id)
        {
            // Keep native attribute names when the RDS language matches the game.
            // A manual override must not leak the other game's language into these effects.
            if (!RdsLocalization.HasExternal(RdsLocalization.EffectiveLanguage, SkillKey(id, "effect")) &&
                RdsLocalization.NativeLanguageMatches)
            {
                if (id == 4) return "+2 " + RdsLocalization.Get("skill.attribute.slot", "Cartridge Slot");
                if (id == 2 || id == 3) return RdsLocalization.Get("skill.attribute.carry", "Carry capacity") + ": " + (id == 2 ? "150%" : "200%");
            }
            string effect = RdsLocalization.Get(SkillKey(id, "effect"), EffectsEn[id]);
            if (id == 16 || id == 17 || id == 20 || id == 21)
            {
                // Render the actual rescue boost limit, in the selected RDS culture.
                string limit = RescueActivity.SpeedLimit.ToString("0.##", RdsLocalization.NumberCulture());
                return string.Format(RdsLocalization.NumberCulture(), effect, limit);
            }
            return effect;
        }
        private static string Yellow(string text) => "<color=#D5AC55>" + text + "</color>";
        // A preview has no real skill points. Do not invent a learned state or a shortage.
        internal static string Tooltip(int id, BoosterInstallation robot)
        {
            string text = Yellow(Effect(id)) + "\n" + RdsLocalization.Get("skill.tooltip.validation", "Effect implemented; requires in-game validation.");
            if (robot == null) return text;
            if (robot.HasSkill(id)) return text + "\n\n" + RdsLocalization.Get("skill.tooltip.learned", "Skill learned.");
            text += "\n\n" + RdsLocalization.Get("skill.tooltip.cost", "Cost: 1 point.");
            if (robot.AvailableSkillPoints == 0) text += "\n• " + RdsLocalization.Get("skill.tooltip.no_points", "No points available.");
            foreach (int req in Requirements(id))
                if (!robot.HasSkill(req)) text += "\n• " + string.Format(RdsLocalization.Get("skill.tooltip.requires", "Requires: {0}"), Name(req));
            if (robot.CanLearnSkill(id)) text += "\n" + RdsLocalization.Get("skill.tooltip.learn", "Click to learn.");
            return text;
        }
        internal static string CartridgeTooltip(Tag tag, int stock)
        {
            string text = "<b>" + BoosterInstallation.Name(tag) + "</b>";
            try
            {
                // Same description and colony assignment provider used by SkillsScreen.
                text += "\n\n" + BionicUpgradeComponentConfig.UpgradesData[tag].stateMachineDescription;
                text += "\n\n" + BionicUpgradeComponentConfig.GetColonyBoosterAssignmentString(tag.Name);
            }
            catch (Exception error) { Debug.LogWarning("[RobotDockingStation] Native cartridge tooltip fallback: " + error.Message); }
            text += "\n\n" + RdsLocalization.NativeFormat("fleet.cartridge.available_count", "Available: {0}", "STRINGS.UI.SKILLS_SCREEN.AVAILABLE_BOOSTERS_LABEL", Convert.ToString(STRINGS.UI.SKILLS_SCREEN.AVAILABLE_BOOSTERS_LABEL), stock);
            if (stock == 0) text += "\n" + RdsLocalization.Get("skill.tooltip.no_stock", "No stock available.");
            return text;
        }
        internal static string GroupName(int group) => group == 0 ? RdsLocalization.Get("skill.group.industrial", "INDUSTRIAL") : group == 1 ? RdsLocalization.Get("skill.group.mobility", "ENERGY AND MOBILITY") : group == 2 ? RdsLocalization.Get("skill.group.aquatic", "AQUATIC OPERATIONS") : RdsLocalization.Get("skill.group.support", "SUPPORT AND EMERGENCY");
        internal static int[] Requirements(int id)
        {
            // Preserve serialized IDs; aquatic operations branch from sealing.
            if (id == 11) return new[] { 14 };
            if (id == 12 || id == 14) return new[] { 10 };
            if (id == 13) return new[] { 12 };
            if (id >= 15) return id == 15 || id == 19 ? new int[0] : new[] { id - 1 };
            int offset = id % 5;
            if (offset == 1 || offset == 3) return new[] { id - 1 };
            if (offset == 4) return new[] { id - 3, id - 1 };
            return new int[0];
        }
    }
}

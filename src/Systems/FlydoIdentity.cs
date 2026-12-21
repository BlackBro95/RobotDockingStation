using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace RobotDockingStation
{
    // Only initialize an empty native name. UserNameable owns persistence,
    // KSelectable, the name display, the rename event and the vanilla edit UI.
    [HarmonyPatch(typeof(UserNameable), "OnSpawn")]
    internal static class FlydoIdentity
    {
        private static readonly System.Random Random = new System.Random();
        private static readonly string[] Names = {
            "Atlas", "Orion", "Nexus", "Apollo", "Pixel",
            "Nova", "Echo", "Cosmo", "Vega", "Sirius",
            "Luna", "Sol", "Comet", "Astro", "Io",
            "Europa", "Titan", "Rhea", "Mimas", "Ariel",
            "Oberon", "Triton", "Charon", "Phobos", "Deimos",
            "Kepler", "Galileo", "Hubble", "Newton", "Tesla",
            "Faraday", "Curie", "Turing", "Ada", "Pascal",
            "Archie", "Bolt", "Spark", "Chip", "Byte",
            "Bit", "Circuit", "Flux", "Volt", "Ampere",
            "Ohm", "Relay", "Servo", "Rotor", "Turbo",
            "Sonic", "Pulse", "Ion", "Quark", "Photon",
            "Neon", "Argon", "Xenon", "Helium", "Cobalt",
            "Copper", "Iron", "Nickel", "Chrome", "Zinc",
            "Ruby", "Jade", "Onyx", "Opal", "Amber",
            "Quartz", "Coral", "Pearl", "Agate", "Topaz",
            "Flint", "Slate", "Jet", "Raven", "Falcon",
            "Kestrel", "Swift", "Piper", "Wren", "Robin",
            "Finch", "Hawk", "Owl", "Milo", "Pico",
            "Pip", "Bix", "Tiko", "Kiro", "Zeta",
            "Omega", "Sigma", "Delta", "Axiom", "Zenith"
        };

        private static void Prefix(UserNameable __instance)
        {
            if (__instance == null || !string.IsNullOrEmpty(__instance.savedName))
                return;
            var robot = __instance.GetComponent<BoosterInstallation>();
            if (robot == null || __instance.GetComponent<FetchDrone>() == null)
                return;

            // Respect another mod's existing custom selectable name as well.
            string current = __instance.gameObject.GetProperName();
            string defaultName = STRINGS.ROBOTS.MODELS.FLYDO.NAME.ToString();
            if (!string.IsNullOrWhiteSpace(current) &&
                !string.Equals(current, defaultName, StringComparison.Ordinal) &&
                !string.Equals(current, FetchDroneConfig.ID, StringComparison.Ordinal))
                return;

            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var other in BoosterInstallation.Live)
            {
                if (other == null || other == robot) continue;
                var native = other.GetComponent<UserNameable>();
                // Prefer the restored serialized value even if its native OnSpawn
                // has not run yet. Include any current selectable name as well.
                if (native != null && !string.IsNullOrWhiteSpace(native.savedName))
                    used.Add(native.savedName);
                string visible = other.gameObject.GetProperName();
                if (!string.IsNullOrWhiteSpace(visible))
                    used.Add(visible);
            }

            var available = new List<string>(Names.Length);
            foreach (string candidate in Names)
                if (!used.Contains(candidate))
                    available.Add(candidate);

            string chosen;
            if (available.Count > 0)
                chosen = available[Random.Next(available.Count)];
            else
            {
                // The pool is not a fleet limit. Reuse a base name with a
                // numeric suffix when all 100 names are occupied.
                string root = Names[Random.Next(Names.Length)];
                int suffix = 2;
                do { chosen = root + " " + suffix++; } while (used.Contains(chosen));
            }

            // The original OnSpawn calls SetName and triggers native updates.
            // Never call SetName twice, and never change a restored name.
            __instance.savedName = chosen;
            if (GlobalOptions.Current.VerboseDiagnostics)
                Debug.Log("[RobotDockingStation] FlydoIdentity assigned robot=" +
                    __instance.gameObject.GetInstanceID() + " name=" + chosen);
        }
    }
}

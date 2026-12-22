using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json;
using PeterHan.PLib.Options;
using UnityEngine;

namespace RobotDockingStation
{
    [JsonObject(MemberSerialization.OptIn)]
    [ConfigFile("config.json", false, true)]
    [RestartRequired]
    public sealed class GlobalOptions
    {
        private int capacity = 5, input = 120, useful = 100, batteriesPerRobot = 2;
        private int? reserveCapacity;
        [JsonProperty] public int BatteriesPerRobot { get => batteriesPerRobot; set => batteriesPerRobot = Math.Max(1, Math.Min(100, value)); }
        [JsonProperty] public int ReserveCapacity { get => reserveCapacity ?? Capacity; set => reserveCapacity = Math.Max(1, Math.Min(100, value)); }
        [JsonProperty]
        public int Capacity { get => capacity; set => capacity = Math.Max(1, Math.Min(100, value)); }
        [JsonProperty]
        public int TotalInput { get => input; set => input = Math.Max(1, Math.Min(12000, value)); }
        [JsonProperty]
        public int TotalUseful { get => useful; set => useful = Math.Max(1, Math.Min(12000, value)); }
        [JsonProperty]
        public bool DebugInstant { get; set; }
        [JsonProperty] public bool VerboseDiagnostics { get; set; }
        [JsonProperty] public bool PerformanceDiagnostics { get; set; }
        private string language = RdsLocalization.Auto;
        [JsonProperty] public string Language { get => language; set => language = RdsLocalization.NormalizePreference(value); }
        private int rescueDelay = 30, rescueTimeout = 180, rescueRetry = 60;
        [JsonProperty] public bool PreferRechargeable { get; set; } = true;
        [JsonProperty] public bool RescueEnabled { get; set; } = true;
        [JsonProperty] public int RescueDelay { get => rescueDelay; set => rescueDelay = Math.Max(10, Math.Min(120, value)); }
        [JsonProperty] public int RescueTimeout { get => rescueTimeout; set => rescueTimeout = Math.Max(60, Math.Min(600, value)); }
        [JsonProperty] public int RescueRetry { get => rescueRetry; set => rescueRetry = Math.Max(0, Math.Min(300, value)); }
        [PeterHan.PLib.DynamicOption(typeof(GlobalOptionsPanel))]
        public bool ConfigurationPanel => true;
        internal static GlobalOptions Current { get; private set; } = new GlobalOptions();
        internal float InputPerRobot => TotalInput / (float)Capacity;
        internal float ChargePerRobot => TotalUseful / (float)Capacity;
        internal void Normalize() { TotalInput = Math.Min(TotalInput, Capacity * 120); TotalUseful = Math.Min(TotalUseful, TotalInput); }
        internal static void Load()
        {
            try
            {
                var settings = POptions.ReadSettings<GlobalOptions>();
                if (settings == null)
                {
                    settings = new GlobalOptions();
                    string legacy = Path.Combine(Path.GetDirectoryName(typeof(GlobalOptions).Assembly.Location), "parking_capacity.txt");
                    if (File.Exists(legacy) && int.TryParse(File.ReadAllText(legacy).Trim(), out int n)) settings.Capacity = n;
                    settings.Normalize();
                    POptions.WriteSettings(settings);
                }
                settings.Normalize();
                Current = settings;
                Parking.Capacity = settings.Capacity;
                POptions.WriteSettings(settings);
            }
            catch (Exception e) { Debug.LogWarning("[RobotDockingStation] Config: " + e); }
            Debug.Log("[RobotDockingStation] Global capacity=" + Current.Capacity + " input=" + Current.TotalInput + " useful=" + Current.TotalUseful);
        }
    }

    internal static class DebugCharge
    {
        // Require the actual instant-build toggle, not merely availability of debug commands.
        private static readonly Type Handler = AccessTools.TypeByName("DebugHandler");
        private static readonly PropertyInfo Property = Handler == null ? null : AccessTools.Property(Handler, "InstantBuildMode");
        private static readonly FieldInfo Field = Handler == null ? null : AccessTools.Field(Handler, "InstantBuildMode");
        internal static bool Active
        {
            get
            {
                return GlobalOptions.Current.DebugInstant && InstantBuildActive;
            }
        }
        internal static bool InstantBuildActive
        {
            get
            {
                try
                {
                    if (Property != null && Property.PropertyType == typeof(bool) && Property.GetGetMethod(true)?.IsStatic == true) return (bool)Property.GetValue(null, null);
                    if (Field != null && Field.IsStatic && Field.FieldType == typeof(bool)) return (bool)Field.GetValue(null);
                }
                catch (Exception) { }
                return false;
            }
        }
    }
}

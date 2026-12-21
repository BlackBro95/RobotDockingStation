namespace RobotDockingStation
{
    internal static class ModStrings
    {
        internal static void Register()
        {
            RdsLocalization.Report();
            Strings.Add(DockingStation.SliderTitle, RdsLocalization.Get("dock.eco.limit.name", "ECO charge limit"));
            Strings.Add(DockingStation.SliderTooltip, RdsLocalization.Get("dock.eco.limit.tooltip", "Maximum charge of rechargeable batteries installed in parked robots."));
            const string status = "STRINGS.BUILDING.STATUSITEMS.ROBOTDOCKINGSTATIONRESERVE.";
            Strings.Add(status + "NAME", RdsLocalization.Get("dock.reserve.name", "Battery reserve"));
            Strings.Add(status + "TOOLTIP", RdsLocalization.Get("dock.reserve.tooltip", "Physical inventory of fully charged batteries."));
            const string key = "STRINGS.BUILDINGS.PREFABS.ROBOTDOCKINGSTATION.";
            Strings.Add(key + "NAME", RdsLocalization.Get("dock.name", "Robot Docking Station"));
            Strings.Add(key + "DESC", RdsLocalization.Get("dock.description", "A collective parking station for robots."));
            Strings.Add(key + "EFFECT", RdsLocalization.Get("dock.effect", "Idle Flydos return here when space is available. Parked Flydos suspend battery consumption. Connected docks slowly recharge rechargeable batteries up to the configured charge limit (100% by default)."));
        }
    }
}

#!/usr/bin/env python3
"""Source contracts only; no Unity or Harmony patch execution."""
from pathlib import Path
root = Path(__file__).resolve().parents[1]
ui = (root / "src/Systems/BatteryFilterUI.cs").read_text()
policy = (root / "src/Systems/FlydoBatteryPolicy.cs").read_text()
nav = (root / "src/Systems/EnvironmentalProtection.cs").read_text()
assert "FieldRefAccess" not in ui and "___onlyallow" not in ui and "___onlyAllow" not in ui
assert "FallbackMenu => fallbackMenu || !NativeFieldsAvailable" in ui
for part in ["Dirty.FieldType == typeof(bool)", "!Dirty.IsInitOnly", "TemplateRow.FieldType", "TemplateToggle.FieldType"]:
    assert part in ui
assert ui.index("if (FallbackMenu) { UseFallback") < ui.index("TemplateRow.GetValue(owner)")
assert "try { Dirty.SetValue(screen, true); }" in ui and "catch (Exception e) { UseFallback(e.ToString()); }" in ui
assert "if (!fallbackReported)" in ui and "row.SetActive(false); UnityEngine.Object.Destroy(row);" in ui
assert "robot = target == null ? null : target.GetComponent<FlydoBatteryPolicy>()" in ui
assert "robot.BeginNativeEdit()" in ui and "BatteryFilterUI.FallbackMenu" in policy and "CycleMode" in policy
assert "private static MethodBase TargetMethod() => AquaticNavigation.FlyingValidatorUpdate();" in nav
assert 'type == null ? null : AccessTools.Method(type, "UpdateCell", new[] { typeof(int), typeof(NavTable), typeof(CellOffset[]) })' in nav
assert "method == null ? null : Harmony.GetPatchInfo(method)" in nav
assert "FlydoEnhanced.FlydoLiquidNavigationPatch" in nav
proj = (root / "src/RobotDockingStation.csproj").read_text()
assert not any(x in proj for x in ("FlydoEnhanced", "FlydoUpgrades", "ControlYourRobots", "3731631427"))
assert 'PackageReference Include="PLib"' in proj
print("PASS: optional filter fields, fallback menu, exact external navigation detection and no external gameplay dependency (source only)")

#!/usr/bin/env python3
"""Source contracts only; native scheduler, pathfinding and chore callbacks need ONI testing."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]/'src/Systems'
def read(name): return (root/(name+'.cs')).read_text()
def part(s,a,b):
 i=s.index(a); return s[i:s.index(b,i+len(a))]
nav=read('EnvironmentalProtection')
wet=part(nav,'internal static bool TryGetWetMovement(', 'internal static bool ExternalNavigation(')
assert wet.index('Grid.IsValidCell(to)') < wet.index('Grid.IsSubstantialLiquid(to)')
forget=part(nav,'internal static void Forget(Navigator nav)', '// The native manager')
assert 'ReferenceEquals(nav, null)' in forget and 'OriginalGrids.Remove(nav)' in forget
assert 'AquaticProbeReady.Forget(nav);' in nav
assert 'if (__state) Monitor.Exit(__instance);' in nav
tile=read('TileEscape')
clean=part(tile,'protected override void OnCleanUp()', 'private bool Trapped(')
assert clean.index('cleaningUp = true;') < clean.index('pending.ClearScheduler()')
assert 'finally' in clean and 'callback = null;' in clean and 'base.OnCleanUp();' in clean
assert 'if (cleaningUp || pending.IsValid' in tile and 'if (cleaningUp || this == null' in tile
rescue=part(read('RescueDetection'),'private void Release(', 'private void MaintainOrder(')
assert rescue.index('reservedBattery = null;') < rescue.index('move.OnClickCancel();')
assert rescue.index('rescueCell = -1;') < rescue.index('move.OnClickCancel();')
assert 'move.StorageProxy == proxy' in rescue and 'catch (System.Exception error)' in rescue
evac=read('EvacuateSuffocatedChore')
unavailable=part(evac,'internal static void RobotUnavailable(', 'private int retries;')
assert 'finally' in unavailable and 'ReferenceEquals(owner, task)' in unavailable
assert 'context.consumerState == null' in evac
end=part(evac,'protected override void End(', 'private void Log(')
assert 'try { if (carrying || HasPatient()) Drop(false); }' in end
assert end.index('Reservations.Remove(Robot)') < end.index('Util.KDestroyGameObject(oldLocator)')
assert end.index('locator = null;') < end.index('Util.KDestroyGameObject(oldLocator)')
assert 'finally { base.End(reason); }' in end
hospital=part(read('HospitalAirRescue'),'internal static bool ReservedForOther(', 'private static bool TryRoute(')
assert 'ReferenceEquals(robot, null)' in hospital
print('PASS: destroyed navigator keys, tile scheduler teardown, rescue proxy ownership and evacuation cleanup (source only).')

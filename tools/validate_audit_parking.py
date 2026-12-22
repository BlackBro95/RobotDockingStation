#!/usr/bin/env python3
"""Source contracts only: not an ONI or C# execution test."""
from pathlib import Path
root = Path(__file__).resolve().parents[1]
s = (root / 'src/Systems/Parking.cs').read_text()
booster = (root / 'src/Systems/BoosterInstallation.cs').read_text()

def section(a,b):
    start = s.index(a)
    return s[start:s.index(b,start+len(a))]

observe = section('internal static void Observe(', 'internal static void EnterIdleLoop(')
assert 'Robot = robot' in observe and 'ReleaseRobot(robot);' in observe
assert 'if (ByRobot.ContainsKey(robot)) return;' in observe
release_robot = section('internal static void ReleaseRobot(', 'private static void ReleaseVisualSafely(')
assert 'ReferenceEquals(robot, null)' in release_robot and 'ReferenceEquals(current, idle)' in release_robot
release = section('internal static void Release(', 'internal static void ForgetStation(')
assert 'ReferenceEquals(smi, null)' in release and 'ReferenceEquals(current, smi)' in release
assert 'smi.kpid' not in release and 'entry.Robot' in release
assert release.index('Entries.Remove(smi)') < release.index('ReleaseVisualSafely(smi, entry)')
assert release.index('ByRobot.Remove(entry.Robot)') < release.index('ReleaseVisualSafely(smi, entry)')
assert release.index('Reservations.Remove(smi)') < release.index('ReleaseVisualSafely(smi, entry)')
forget = section('internal static void ForgetStation(', 'private static bool LiveReservation(')
assert 'new List<IdleStates.Instance>()' in forget and 'ReferenceEquals(current, entry)' in forget
assert 'entry.Start =' not in forget
visual = section('private static void ClearDockVisual(', 'internal static void ClearDockVisual(')
assert visual.count('finally') == 2 and 'ClearRestPose(smi, entry)' in visual
assert 'Offset -= entry.AppliedVisualOffset' in visual
queue = section('internal static void RemovePendingMaintenance(', 'internal static void UpdatePendingMaintenance(')
assert 'ReferenceEquals(robot, null)' in queue and 'pending.Node?.List' in queue
assert 'ReferenceEquals(pending.Node, head)' in queue and 'ReferenceEquals(head.List, list)' in queue
serve = section('internal static void TryServePending(', 'private static bool HasEcoSpace(')
assert 'pending.World != world' in serve and 'ReferenceEquals(pending.Node, head)' in serve
assert 'DiscardPendingHead(world, list, head); return;' in serve
assert 'ReferenceEquals(list.First, head)' in serve
target = section('internal static bool TryGetTarget(', 'private static void Postfix') if 'private static void Postfix' in s[s.index('internal static bool TryGetTarget('):] else s[s.index('internal static bool TryGetTarget('):]
assert 'if (!Eligible(smi) || !Entries.TryGetValue(smi, out var entry)' in target
assert 'ReferenceEquals(currentIdle, smi)' in target
assert 'Parking.ReleaseRobot(gameObject);\n            Parking.RemovePendingMaintenance(this);' in booster
assert 'internal const float Delay = 30f;' in s and 'EcoLoopInterval = 1f / 8f;' in s
print('PASS: parking/reverse key, visual finally, station teardown, queue identity and robot cleanup (source only).')

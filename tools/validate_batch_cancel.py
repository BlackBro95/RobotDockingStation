#!/usr/bin/env python3
"""Checks source contracts, not game interaction."""
from pathlib import Path
p=Path(__file__).resolve().parents[1]/'src/Systems/FleetMenu.cs'
s=p.read_text()
a=s[s.index('private void CancelBatchDismantle()'):s.index('private void BeginBatchDismantle()')]
assert 'BatchTargets().ToDictionary' in a and 'ClearBatchConfirmation()' in a
assert 'InBatchScope(robot)' in a and 'batchSelection.Contains(robot)' in a
assert 'BoosterInstallation.Live.Contains(robot)' in a and 'robot.gameObject.GetMyWorldId() != entry.Value' in a
assert a.index('!robot.DismantleRequested') < a.index('robot.DismantleCommitStarted') < a.index('robot.SetDismantle(false)')
assert 'SetDismantle(true)' not in a and 'DeleteObject' not in a and 'SpawnResource' not in a
u=s[s.index('private void BuildWorldCommands('):s.index('// Only the presentation changes')]
assert 'targets.Any(r => r.DismantleRequested && !r.DismantleCommitStarted)' in u
assert 'if (canCancelDismantle)' in u and 'CancelBatchDismantle,14f,true' in u
assert 'BeginBatchDismantle,14f,eligible > 0,true' in u
assert u.count('var dismantle = Area(')==1 and '"DismantleBatch",.5f,.18f,1,.40f' in u
assert 'new Vector2(6,-186f)' in u and '"CollectiveCommands",commandsTop,186f,PanelColor' in s and 'commandsTop += 190f;' in s
assert 'r.DismantleRequested + ":" + r.DismantleCommitStarted' in s
print('PASS: selection-only batch cancellation, irreversible guard, existing button slot and refresh (source only).')

#!/usr/bin/env python3
"""Static checks only; no Unity runtime."""
from pathlib import Path
s=(Path(__file__).resolve().parents[1]/'src/Systems/FleetMenu.cs').read_text()
def part(a,b):
 i=s.index(a);return s[i:s.index(b,i+len(a))]
select=part('private void SelectAllInBatchScope()', 'private void SetBatchHibernation(')
assert 'ClearBatchConfirmation();' in select and 'batchSelection.Clear();' in select
assert 'foreach (var robot in Robots())' in select and 'if (InBatchScope(robot)) batchSelection.Add(robot);' in select
assert not any(x in select for x in ('SetRepair(', 'SetHibernation(', 'SetDismantle('))
sleep=part('private void SetBatchHibernation(', 'private void RequestBatchRepair(')
cancel=part('private void CancelBatchRepair()', 'private void CancelBatchDismantle()')
for t in (sleep,cancel):
 assert 'BatchTargets().ToDictionary' in t and 'InBatchScope(robot)' in t
 assert 'batchSelection.Contains(robot)' in t and 'BoosterInstallation.Live.Contains(robot)' in t
 assert 'robot.gameObject.GetMyWorldId() != entry.Value' in t
assert 'robot.HibernationRequested == requested' in sleep and 'robot.SetHibernation(requested)' in sleep
assert '!robot.RepairRequested' in cancel and 'robot.SetRepair(false)' in cancel
assert 'SetRepair(true)' not in cancel
ui=part('private void BuildWorldCommands(', '// Only the presentation changes')
assert 'targets.Any(r => r.HibernationRequested)' in ui and 'targets.Any(r => r.RepairRequested)' in ui
assert ui.index('if (wakeSelected)') < ui.index('()=>SetBatchHibernation(false)') < ui.index('()=>SetBatchHibernation(true)')
assert 'if (canCancelRepair)' in ui and 'CancelBatchRepair,14f,true' in ui and 'RequestBatchRepair,14f,repairEligible > 0' in ui
assert '"SelectAllBatch",.5f,.40f,1,.62f' in ui and 'SelectAllInBatchScope,14f,canSelectAll' in ui
assert 'new Vector2(6,-186f)' in ui
assert 'r.HibernationRequested))' in s and 'r.CanRequestRepair + ":" + r.RepairRequested' in s
print('PASS: contextual sleep/wake and repair cancellation, filter-only selection, preserved layout (source only).')

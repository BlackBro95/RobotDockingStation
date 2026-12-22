#!/usr/bin/env python3
"""Static source contracts. Does not exercise the native Storage API."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]
s=(root/'src/Systems/BoosterInstallation.cs').read_text()
d=(root/'src/Systems/DockBoosterStorage.cs').read_text()
b=(root/'src/Systems/BatteryReplacement.cs').read_text()
def section(t,a,z):
    i=t.index(a)
    return t[i:t.index(z,i+len(a))]
own=section(s,'internal static bool OwnsCartridge(', 'private static bool ReleasedCartridge(')
assert 'storage.items.Contains(item)' in own and 'pickup.storage == storage' in own
transfer=section(s,'private static bool TransferCartridge(', 'internal bool CompleteInstallation(')
assert 'OwnsCartridge(source, item)' in transfer and 'source.Transfer(item, target' in transfer
assert 'OwnsCartridge(target, item) && ReleasedCartridge(source, item)' in transfer
install=section(s,'internal bool CompleteInstallation(', 'private bool CommitReplacement(')
assert 'OwnsCartridge(source, item)' in install and 'TransferCartridge(source, slot, item)' in install
assert 'installation ownership uncertain; request cancelled' in install
swap=section(s,'private bool CommitReplacement(', 'internal Tag InstalledTag')
assert swap.index('TransferCartridge(source, slot, incoming)') < swap.index('slot.Drop(outgoing)')
assert 'ReleasedCartridge(slot, outgoing) && InstalledCount == before' in swap
assert 'TransferCartridge(slot, source, incoming)' in swap and 'slot.capacityKg = capacity;' in swap
remove=section(s,'internal bool CompleteRemoval(', 'private static int Index(')
assert 'OwnsCartridge(slot, item)' in remove and 'ReleasedCartridge(slot, item)' in remove
reset=section(s,'internal bool CommitSkillReset(', 'internal bool HibernationRequested')
assert reset.index('ReleasedCartridge(slot, item)') < reset.index('learnedSkills = 0;')
assert 'InstalledCount != 0' in reset
repair=section(s,'internal bool CompleteRepair(', 'internal bool CompleteDismantleWork(')
assert repair.index('ConsumeAndGetDisease') < repair.index('float.IsInfinity(consumed)') < repair.index('health.hitPoints =')
assert 'Mathf.Clamp01(consumed / kg)' in repair
dismantle=section(s,'internal bool CompleteDismantleWork(', 'private bool HoldDismantle(')
assert dismantle.index('dismantleCommitStarted = true') < dismantle.index('SpawnResource') < dismantle.index('robot.DeleteObject()')
assert dismantle.count('SpawnResource(')==1 and 'DropAll(' not in dismantle
assert 'BoosterInstallation.OwnsCartridge(storage, item)' in d
cleanup=section(d,'protected override void OnCleanUp()', '\n    }')
assert 'DropStaged()' not in cleanup and 'StopDelivery()' in cleanup
battery=section(b,'private bool TryInstall(', 'private bool CanTopUp(')
assert battery.index('AbortDelivery(') < battery.index('incoming.storage != reserve.Inventory') < battery.index('reserve.Inventory.Transfer(')
assert 'monitor.electroBankStorage != target' in battery and 'monitor.electrobank != null || target.Count != 0' in battery
for part in (install,swap,remove,reset,battery):
    assert 'SpawnResource(' not in part and 'Util.KInstantiate(' not in part
print('PASS: physical cartridge ownership, replacement rollback, native reset/drop, repair ordering, dismantle guard, battery recheck (source only).')

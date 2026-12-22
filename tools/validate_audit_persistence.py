#!/usr/bin/env python3
"""Static persistence contracts; native save serialization must be tested in ONI."""
from pathlib import Path
root=Path(__file__).resolve().parents[1]/'src/Systems'
def read(name): return (root/(name+'.cs')).read_text()
def section(s,a,b):
 i=s.index(a); return s[i:s.index(b,i+len(a))]
r=read('BatteryReserve')
assert 'GlobalBatteryPolicy.Current != null && ReserveEnabled' in r
assert 'policy != null && policy.Allowed().Contains(item.PrefabID())' in r
reconcile=section(r,'private void Reconcile()', 'private void RefreshMenu(')
assert reconcile.index('if (policy == null)') < reconcile.index('snapshot.AddRange(storage.items)') < reconcile.index('storage.Drop(item)')
assert 'waitingForPolicy = true;' in reconcile and 'delivery.Pause(true, "RDS waiting for saved battery policy")' in reconcile
assert 'delivery.AbortDelivery("RDS waiting for saved battery policy")' in reconcile and 'if (!waitingForPolicy)' in reconcile
assert 'appliedPolicy = null;' in reconcile and 'appliedRevision = -1;' in reconcile
assert 'dirty = true;' in reconcile
g=read('GlobalBatteryPolicy')
assert 'if (Current == this) Current = null;' in g
change=section(g,'private void OnFilterChanged(', 'private void RefreshMenu(')
assert 'ReferenceEquals(policy, current)' in change and 'current.SetAllowed(tags)' in change
f=read('FlydoBatteryPolicy')
init=section(f,'private bool Initialize()', 'private HashSet<Tag> Effective()')
assert init.index('GlobalBatteryPolicy.Current == null') < init.index('if (ready) return true;')
apply=section(f,'private void Apply(bool force)', 'private void OnNativeEdit(')
assert apply.index('if (current == null) return;') < apply.index('filter.UpdateFilters(allowed)')
rescue=section(read('RescueDetection'),'public void Sim200ms(', 'internal static void Report()')
assert rescue.index('GlobalBatteryPolicy.Current == null') < rescue.index('elapsed += dt;') < rescue.index('MaintainOrder(')
booster=read('BoosterInstallation')
assert 'SaveLifecycle robot request restored' in booster
assert 'dismantleCommitStarted = true;' in booster and '[Serialize] private bool dismantleCommitStarted;' in booster
assert 'Parking.UpdatePendingMaintenance(this);' in section(booster,'public void Sim1000ms(', 'private void Menu()') if 'private void Menu()' in booster[booster.index('public void Sim1000ms('):] else 'Parking.UpdatePendingMaintenance(this);' in booster
assert 'Parking.ReleaseRobot(gameObject);' in booster
dock=read('DockBoosterStorage')
assert 'DropStaged();' not in dock[dock.index('protected override void OnCleanUp()'):]
print('PASS: policy-ready gate, inventory preservation, per-save view, rescue timer gate and pending request diagnostics (source only).')

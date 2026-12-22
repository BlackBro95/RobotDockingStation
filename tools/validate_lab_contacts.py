#!/usr/bin/env python3
"""Compare C# normalized contact windows with the saved Visual Lab keyframes."""
import json,re,math
from pathlib import Path
root=Path(__file__).resolve().parents[1]
pose=(root/'src/Systems/MaintenancePoseDriver.cs').read_text()
presets=json.loads((root/'tools/r4/calibration.json').read_text())['arm_presets']['presets']
for name in ('battery_cartridge','recovery_disassembly'):
    keys=presets[name]['keyframes']
    end=keys[-1][0]
    original=[]
    for a,b in zip(keys,keys[1:]):
        if not a[-1]: continue
        start=a[0]; stop=b[0] if b[-1] else min(b[0],start+.22)
        if original and math.isclose(original[-1][1],start):
            original[-1]=(original[-1][0],stop)
        else: original.append((start,stop))
    section=pose.split('if (preset == "'+name+'")',1)[1].split('}',1)[0]
    duration=float(re.search(r'phase \* ([\d.]+)f',section).group(1))
    encoded=[(float(a),float(b)) for a,b in re.findall(r'InWindow\(t, ([\d.]+)f, ([\d.]+)f, out weight\)',section)]
    assert math.isclose(duration,end) and len(encoded)==len(original)
    assert all(math.isclose(a,c) and math.isclose(b,d) for (a,b),(c,d) in zip(encoded,original))
    # Simulate sampling 32 frames from the existing dock work cycle.
    sampled=[i for i in range(32) if any(a<=i/32*end<b for a,b in encoded)]
    assert 0<len(sampled)<32
    print(f'PASS: {name} lab windows {encoded}, normalized dock frames (zero-based) {sampled}.')
assert all(not k[-1] for k in presets['standby_power_cycle']['keyframes'])
assert 'if (contact && cartridge != null)' in pose
assert 'else { SetPose(downPost, 1f); weight = 0f; }' in pose
assert 'if (!dismantle && clear' in pose
print('PASS: standby has no contacts; only contact reaction, native shutdown elsewhere, no dismantle wake.')

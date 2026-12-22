#!/usr/bin/env python3
"""Check actual threshold tables and model migration exhaustively.
Python model + static source contracts; not a compiled C# or native save test.
"""
from pathlib import Path
import bisect, math, re, struct, json
ROOT=Path(__file__).resolve().parents[1]
s=(ROOT/'src/Systems/BoosterInstallation.cs').read_text()
def table(name, cap):
    value=int(re.search(r'const int '+cap+r' = (\d+);',s)[1])
    raw=re.search(r'int\[\] '+name+r' = \{ ([^}]+) \};',s)[1]
    return [value if x.strip()==cap else int(x) for x in raw.split(',')]
old=table('LegacyLevelThresholds','LegacyMaximumExperience')
new=table('LevelThresholds','MaximumExperience')
assert len(old)==len(new)==23 and old[-1]==1580000 and new[-1]==79200
assert [b-a for a,b in zip(new,new[1:])]==[3000]*7+[3600]*8+[4200]*7
def f32(x): return struct.unpack('f',struct.pack('f',x))[0]
def convert(xp,sub):
    value=max(0,min(old[-1],xp))
    if value==old[-1]:return new[-1],0.
    i=bisect.bisect_right(old,value)-1
    fraction=0. if xp<0 or not math.isfinite(sub) else max(0.,min(.999999,sub))
    os=old[i+1]-old[i]; ns=new[i+1]-new[i]
    scaled=((value-old[i])+fraction)*ns/os
    whole=min(ns-1,max(0,math.floor(scaled)))
    return new[i]+whole, f32(max(0.,min(.999999,scaled-whole)))
def verify(xp,sub):
    m,r=convert(xp,sub)
    level=bisect.bisect_right(old,max(0,min(old[-1],xp)))
    assert bisect.bisect_right(new,m)==level,(xp,sub,m,level)
    assert 0<=r<1
    if level<23:
        i=level-1
        before=(max(0,xp)-old[i]+(max(0,min(.999999,sub)) if xp>=0 and math.isfinite(sub) else 0))/(old[i+1]-old[i])
        after=(m-new[i]+r)/(new[i+1]-new[i])
        assert abs(before-after)<1e-8
    else: assert m==79200 and r==0
for xp in range(1580001): verify(xp,0.)
for t in old:
    for xp in (t-1,t,t+1):
        for sub in (0.,.25,.5,.99999994,1.,float('nan'),float('inf'),-1.):
            verify(xp,sub)
assert convert(0,0)==(0,0)
assert convert(1580000,0)==(79200,0)
assert convert(5000,0)==(6000,0)
assert convert(150000,0)==(28200,0)
assert convert(600000,0)==(49800,0)
# One-time version guard and preservation of unrelated state in the source.
assert '[Serialize] private int experienceCurveVersion;' in s
assert 'private const int CurrentExperienceCurveVersion = 1;' in s
m=s[s.index('private void MigrateExperienceCurve()'):s.index('internal int Experience =>')]
assert 'if (experienceCurveVersion != 0) return;' in m
assert m.index('ConvertLegacyExperience(')<m.index('experience = converted;')<m.index('experienceCurveVersion = CurrentExperienceCurveVersion;')
for forbidden in ('learnedSkills','supportSkillMigrationDone','desired','SetTestMaximumLevel','SetRepair','NotifyBoosterChanged'):
    assert forbidden not in m
spawn=s[s.index('protected override void OnSpawn()'):s.index('// Sealing I')]
assert spawn.index('MigrateExperienceCurve();')<spawn.index('Live.Add(this);')
for token in ('int xp = System.Math.Max(0, System.Math.Min(LegacyMaximumExperience, oldExperience));','double scaled = ((xp - oldStart) + fraction) * newSpan / oldSpan;', 'System.Math.Min(newSpan - 1, System.Math.Max(0, (int)System.Math.Floor(scaled)))', 'convertedExperience = newStart + whole;'):
    assert token in s
assert 'System.Math.Max(0, Level - spent)' in s
assert 'experience = MaximumExperience;' in s
key='fleet.profile.test_grants_1_580_000_xp_to'
for f in (ROOT/'src/Translations').glob('*.json'):
    assert '{0:N0}' in json.loads(f.read_text())[key]
fleet=(ROOT/'src/Systems/FleetMenu.cs').read_text()
assert 'string.Format(RdsLocalization.NumberCulture(), RdsLocalization.Get("'+key+'"' in fleet
assert 'new float[] { 800f }, MATERIALS.REFINED_METALS' in (ROOT/'src/Buildings/DockingStationConfig.cs').read_text()
print('PASS: 23 levels, 79,200 maximum, 1,580,001 integer legacy XP values plus fractional/boundary cases; level and progress preservation in Python model.')
print('PASS: serialized version guard, assignment order, unchanged point formula, dynamic localized debug tooltip and 800 kg cost (source only).')

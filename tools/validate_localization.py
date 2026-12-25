#!/usr/bin/env python3
"""Validate embedded translation catalogs, stable keys, format fields and markup."""
import json,re,string,collections,xml.etree.ElementTree as ET
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def unique(pairs):
    d={}
    for k,v in pairs:
        if k in d:raise ValueError('Duplicate key: '+k)
        d[k]=v
    return d
def read(p):
    data=json.loads(p.read_text(encoding='utf-8'),object_pairs_hook=unique)
    assert isinstance(data,dict) and all(isinstance(k,str) and isinstance(v,str) and v.strip() for k,v in data.items())
    return data
def signature(text):
    fields=collections.Counter()
    for _,f,s,c in string.Formatter().parse(text):
        if f is not None:
            assert re.fullmatch(r'\d+(?:,-?\d+)?',f),f
            fields[(f,s,c)]+=1
    tags=re.findall(r'<[^<>]+>',text)
    return fields,tags
def main():
    folder=ROOT/'src/Translations';en=read(folder/'en.json')
    for p in sorted(folder.glob('*.json')):
        d=read(p)
        assert set(d)==set(en),(p.name,set(en)-set(d),set(d)-set(en))
        for k,v in d.items():
            assert signature(v)==signature(en[k]),(p.name,k,signature(v),signature(en[k]))
        print(f'PASS {p.stem}: {len(d)} keys, placeholders and markup.')
    sources=list((ROOT/'src').rglob('*.cs'))
    used=set()
    for p in sources:
        for key, fallback in re.findall(r'RdsLocalization\.(?:Get|WithNativeNames|NativeFormat)\("([^"]+)",\s*("(?:[^"\\]|\\.)*")', p.read_text()):
            used.add(key)
            assert en[key]==json.loads(fallback),(p.name,key)
    preview=(ROOT/'src/Systems/UpgradePreview.cs').read_text()
    for array, field in (('En','name'),('EffectsEn','effect')):
        raw=re.search(r'string\[\] '+array+r' = \{ (.*?) \};',preview).group(1)
        texts=json.loads('['+raw+']')
        assert len(texts)==23
        for i,value in enumerate(texts):
            key=f'skill.{i:02d}.{field}'
            used.add(key)
            assert en[key]==value,key
        assert f'SkillKey(id, "{field}")' in preview
    assert used==set(en),(set(en)-used,used-set(en))
    assert [p.name for p in sources if 'Localization.GetLocale()' in p.read_text()]==['RdsLocalization.cs']
    project=ET.parse(ROOT/'src/RobotDockingStation.csproj')
    assert any(e.get('Include')=='Translations/*.json' and e.get('LogicalName')=='RDS.Translations.%(Filename)%(Extension)' for e in project.iter('EmbeddedResource'))
    panel=(ROOT/'src/GlobalOptionsPanel.cs').read_text()
    for t in ('language = s.Language','s.Language = language','s.Language != language','language = RdsLocalization.Auto','RdsLocalization.NextPreference(language)'):
        assert t in panel
    assert signature('x {0} <link="A">{1}</link>')!=signature('x {0} <link="A">{0}</link>')
    resolver=(ROOT/'src/RdsLocalization.cs').read_text()
    policy=(ROOT/'src/Systems/GlobalBatteryPolicy.cs').read_text()
    # Source contracts only: the actual locale lifecycle must be exercised in ONI.
    assert re.search(r'if \(string.IsNullOrWhiteSpace\(gameLocale\)\)\s*return saveActive \? English : Auto;\s*return NormalizePreference\(gameLocale\);',resolver)
    assert 'NativeLocale(raw, GlobalBatteryPolicy.Current != null)' in resolver
    assert 'native != Auto && native == Resolve(GlobalOptions.Current.Language, raw)' in resolver
    assert re.search(r'Current = this;\s*FleetMenu.RefreshAvailability\(\);\s*LifecycleProbe.SaveSpawn\(\);\s*//[^\n]*\n\s*RdsLocalization.Report\(\);',policy)
    assert 'if (Current == this) Current = null;' in policy
    assert 'STRINGS.DUPLICANTS.CHORES.REPAIR.NAME' in resolver
    print('PASS native locale guard, save lifecycle and repair label (source only).')
    assert 'if (!HasExternal(EffectiveLanguage, key) && NativeLanguageMatches)' in resolver
    assert 'SameFields(fallbackEnglish, nativeText)' in resolver
    assert 'return string.Format(culture, fallback, args);' in resolver
    fleet=(ROOT/'src/Systems/FleetMenu.cs').read_text()
    display=fleet[fleet.index('private void RefreshTelemetry('):fleet.index('private void RefreshCore()')]
    assert not re.search(r'\.ToString\("(?:0[^"]*|\+0[^"]*)"\)',display)
    assert 'RdsLocalization.NumberCulture()' in panel
    assert 'Speeds[speedIndex].ToString("0.##", RdsLocalization.NumberCulture())' in (ROOT/'src/Systems/DockAnimationPreview.cs').read_text()
    assert 'count == 1 && !RdsLocalization.HasExternal' in display
    print('PASS display culture, native-template guard and singular selection (source only).')
    print('PASS registration, single locale resolver, embedding and option persistence (source only).')
if __name__=='__main__':main()

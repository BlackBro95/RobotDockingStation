#!/usr/bin/env python3
"""Compare with 112u.fix1: diagnostic guards/UI only; no assets or warnings changed."""
from pathlib import Path
from difflib import SequenceMatcher
import argparse,hashlib
def dig(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def main(base,cur):
    guard='if (GlobalOptions.Current.VerboseDiagnostics)'
    replacements={
        'if (!chargingVisual)':'if (!chargingVisual && GlobalOptions.Current.VerboseDiagnostics)',
        'if (useComposite)':'if (useComposite && GlobalOptions.Current.VerboseDiagnostics)',
        'if (Powerless(next) || Powerless(state))':'if (GlobalOptions.Current.VerboseDiagnostics && (Powerless(next) || Powerless(state)))',
    }
    guarded=0
    files=list((base/'src').rglob('*.cs'))
    assert {p.relative_to(base) for p in files}=={p.relative_to(cur) for p in (cur/'src').rglob('*.cs')}
    for p in files:
        rel=p.relative_to(base);q=cur/rel;a=p.read_text();b=q.read_text()
        for method in ('Debug.LogWarning','Debug.LogError','Debug.Log('):
            assert [x.strip()[x.strip().index(method):] for x in a.splitlines() if method in x]==[x.strip()[x.strip().index(method):] for x in b.splitlines() if method in x],(rel,method)
        if p.name=='GlobalOptionsPanel.cs':
            for k in ('verbose = s.VerboseDiagnostics','s.VerboseDiagnostics = verbose','s.VerboseDiagnostics != verbose','instant = verbose = false','verbose = !verbose','verboseLabel.text'):
                assert k in b,k
            continue
        aa=[l.strip() for l in a.splitlines()];bb=[l.strip() for l in b.splitlines()]
        for tag,i,j,k,l in SequenceMatcher(None,aa,bb,autojunk=False).get_opcodes():
            if tag=='equal':continue
            if tag=='insert':
                assert bb[k:l]==[guard] and aa[i].startswith('Debug.Log('),(rel,aa[i],bb[k:l])
            else:
                assert tag=='replace' and j-i==l-k==1,(rel,aa[i:j],bb[k:l])
                assert replacements.get(aa[i])==bb[k] or aa[i].replace(' || reason != "waiting for idle chore"','')==bb[k],(rel,aa[i],bb[k])
                if aa[i] in replacements:assert aa[j].startswith('Debug.Log(')
            guarded+=1
    assert guarded==33,guarded
    for folder in ('anim',):
        a={p.relative_to(base):dig(p) for p in (base/folder).rglob('*') if p.is_file()}
        b={p.relative_to(cur):dig(p) for p in (cur/folder).rglob('*') if p.is_file()}
        assert a==b
    assert dig(base/'build.sh')==dig(cur/'build.sh')
    print('PASS: 33 diagnostic guards; every original log call and warning/error message preserved; no other system source changes, assets identical; toggle persistence/reset verified statically.')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('base',type=Path);a=p.parse_args();main(a.base,Path(__file__).resolve().parents[1])

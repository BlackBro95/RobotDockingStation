#!/usr/bin/env python3
"""Compare the 1.0.2 baked arm against the verified 1.0.1 source tree."""
import sys,json,math
from pathlib import Path
from validate_effects import Reader,h,ROOT
NEW=ROOT.parents[1]
OLD=Path(sys.argv[1]).resolve()
ARM='rds_r4_hydraulic_arm';FX='rds_r4_tool_fx';COM='rds_r4_arm_composite'
def read(root,bank):
    p=root/'anim/assets'/bank/(bank+'_anim.bytes')
    a=Reader(p,b'ANIM');v,ne,nf,na=a.read('IIII');assert v==5
    clips={}
    for _ in range(na):
        name=a.text();key,rate,n=a.read('IfI')
        assert rate==60 and key==h(bank)
        frames=[]
        for i in range(n):
            *bounds,k=a.read('4fI')
            assert bounds==[0,-400,1200,800]
            frames.append([a.read('4I11f') for _ in range(k)])
        clips[name]=frames
    return clips
def manifest(root):
    return json.loads((root/'tools/r4/arm_manifest.json').read_text())
old,new=manifest(OLD),manifest(NEW)
assert old['animations']==new['animations'] and old['contacts']==new['contacts']
assert (OLD/'src/Systems/HydraulicArmMap.cs').read_bytes()==(NEW/'src/Systems/HydraulicArmMap.cs').read_bytes()
for bank in (ARM,FX,COM):
    for suffix in ('_0.png','_build.bytes'):
        file=Path('anim/assets')/bank/(bank+suffix)
        assert (OLD/file).read_bytes()==(NEW/file).read_bytes(),file
a,b=read(OLD,ARM),read(NEW,ARM)
assert a['rest']!=b['rest']
for name,n in new['park_transition_frames'].items():
    assert b[name][0]==b[name][-1]==b['rest'][0]
    assert a[name][n:len(a[name])-n]==b[name][n:len(b[name])-n]
    assert all(a[name][i]==b[name][i] for i in new['contacts'][name])
    print('PASS',name,'duration, central work and contact frames identical; endpoints equal new rest')
f,g=read(OLD,FX),read(NEW,FX)
for name in f:
    prev,cur=f[name],g[name]
    visible=lambda frames:[(i,e) for i,es in enumerate(frames) for e in es if e[4]>0]
    if name!='reset_fx':
        assert visible(prev)==visible(cur)
    else:
        assert len(visible(prev))==len(visible(cur))==180
        assert all(90<=i<360 for i,e in visible(cur))
    assert len(prev)==len(cur)
print('PASS all contact FX exact; reset scan has 180 samples outside transitions')
# Same bounds, count, atlas and no extra elements in the composite.
c,d=read(OLD,COM),read(NEW,COM)
assert c.keys()==d.keys()
assert all(len(c[k])==len(d[k]) and sum(map(len,c[k]))==sum(map(len,d[k])) for k in c)
print('PASS unchanged composite frame and element counts, original atlas pixels/builds unchanged')

#!/usr/bin/env python3
"""Independent binary readback, source pixels/pivots, joint continuity and contact map."""
import json,math,re
from PIL import Image
from validate_effects import ROOT,Reader,h
NAME='rds_r4_hydraulic_arm'; D=ROOT.parents[1]/'anim/assets'/NAME
m=json.loads((ROOT/'arm_manifest.json').read_text())
s=json.loads((ROOT/'source_manifest.json').read_text())['arm'];parts={**s['parts'],'upper':s['roundUpper']}
atlas=Image.open(D/(NAME+'_0.png')).convert('RGBA')
assert list(atlas.size)==m['atlas']==[512,512]
b=Reader(D/(NAME+'_build.bytes'),b'BILD');assert b.read('III')==(10,8,8) and b.text()==NAME
symbols={h(e['symbol']):e['id'] for e in m['effects']}
boxes=[]
for k in range(8):
    key,p,_,__,n=b.read('IIIII');assert key==p and n==1
    f,d,t,cx,cy,w,hei,*uv=b.read('III8f');assert (f,d,t)==(0,1,0) and w>0 and hei>0
    x,y,x1,y1=[round(a*z) for a,z in zip(uv,atlas.size*2)];assert (x1-x,y1-y)==(w,hei)
    for ax,ay,bx,by in boxes:assert x>=bx or x1<=ax or y>=by or y1<=ay
    boxes.append((x,y,x1,y1))
    name=symbols[key]
    if name in parts:
        p=parts[name];assert (cx,cy)==(w/2-p['pivot'][0],hei/2-p['pivot'][1])
        assert atlas.crop((x,y,x1,y1)).tobytes()==Image.open(ROOT/p['file']).convert('RGBA').tobytes()
assert b.table()=={k:NAME+'_'+v for k,v in symbols.items()}
a=Reader(D/(NAME+'_anim.bytes'),b'ANIM');n=sum(m['animations'].values())
assert a.read('IIII')==(5,9*n,n,4)
def endpoint(matrix,tip):
    c,s,u,v,x,y=matrix;return c*tip[0]+u*tip[1]+x,s*tip[0]+v*tip[1]+y
def close(p,q):return math.dist(p,q)<.001
for name,n in m['animations'].items():
    assert a.text()==name and a.read('IfI')==(h(NAME),60,n)
    first=None;previous=None;poses=[]
    for f in range(n):
        assert a.read('4fI')==(0,-400,1200,800,9)
        es={}
        for j,k in enumerate(['pin','pin','seal','cylinder','rod','tool','lower','upper','mount']):
            key,fid,layer,order,*v=a.read('4I11f')
            assert symbols[key]==k and (fid,layer,order)==(0,h('cell'),j) and v[:4]==[1,1,1,1] and v[-1]==0
            assert all(math.isfinite(x) for x in v);es.setdefault(k,[]).append(v[4:10])
        for k,nextk in [('mount','upper'),('upper','lower'),('lower','tool')]:
            assert close(endpoint(es[k][0],parts[k]['tip']),es[nextk][0][-2:])
        assert close(endpoint(es['rod'][0],(100,0)),es['pin'][0][-2:])
        assert close(es['rod'][0][-2:],es['pin'][1][-2:])
        tip=endpoint(es['tool'][0],parts['tool']['tip']);poses.append(tip)
        if previous:assert math.dist(previous,tip)<4.0, (name,f,previous,tip)
        previous=tip
        if first is None:first=tip
    assert close(first,previous)
    contacts=m['contacts'].get(name,[])
    assert len(contacts)==len(set(contacts)) and all(0<=i<n for i in contacts)
    if contacts:
        assert all(475<poses[i][1]+800<585 for i in contacts)
    print(f'PASS {name}: {n} frames, {len(contacts)} contact samples, closed loop.')
assert a.read('I')==(9,);assert a.table()=={h(k):k for k in [NAME,'cell',*(NAME+'_'+v for v in symbols.values())]}
mapcs=(ROOT.parents[1]/'src/Systems/HydraulicArmMap.cs').read_text()
for name,frames in m['contacts'].items():
    line=next(s for s in mapcs.splitlines() if f'case "{name}"' in s)
    actual=[i for x,y in re.findall(r'frame >= (\d+) && frame <= (\d+)',line) for i in range(int(x),int(y)+1)]
    assert actual==frames
print('PASS source pixels, 8 atlas symbols, 9 elements/frame, articulated joints and pins, native generated contact intervals.')

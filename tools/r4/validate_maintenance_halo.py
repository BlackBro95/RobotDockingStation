#!/usr/bin/env python3
"""Read native files independently: original pixels, pivots, draw order and loop."""
from PIL import Image
from validate_effects import Reader,h,ROOT
import json
NAME='rds_r5_maintenance_halo'
D=ROOT.parents[1]/'anim/assets'/NAME
source={e['id']:e for e in json.loads((ROOT/'source_manifest.json').read_text())['effects']}
ids={'flydo_charge_aura':(16,14,648,548),'maint_motes':(24,12,648,600)}
keys={h(NAME+'_'+k):k for k in ids}
atlas=Image.open(D/(NAME+'_0.png')).convert('RGBA')
b=Reader(D/(NAME+'_build.bytes'),b'BILD')
assert b.read('III')==(10,2,40) and b.text()==NAME
rects=[];seen=set()
for _ in range(2):
    key,path,_,__,count=b.read('IIIII')
    assert key==path and key not in seen;seen.add(key)
    eid=keys[key];e=source[eid];w,hei=e['w'],e['h'];px,py=e['pivot']
    assert count==ids[eid][0]
    orig=Image.open(ROOT/e['file']).convert('RGBA')
    orig.putalpha(orig.getchannel('A').point([min(255,round(1.7*x)) for x in range(256)]))
    for i in range(count):
        f,d,t,*q=b.read('III8f')
        assert (f,d,t)==(i,1,0) and q[:4]==[w/2-px,hei/2-py,w,hei]
        assert 0<=q[4]<q[6]<=1 and 0<=q[5]<q[7]<=1
        x,y,x1,y1=[round(v*s) for v,s in zip(q[4:],atlas.size*2)]
        assert (x1-x,y1-y)==(w,hei)
        for ax,ay,bx,by in rects:assert x>=bx or x1<=ax or y>=by or y1<=ay
        rects.append((x,y,x1,y1))
        assert atlas.crop((x,y,x1,y1)).tobytes()==orig.crop((i*w,0,(i+1)*w,hei)).tobytes()
assert seen==set(keys)
assert b.table()=={k:NAME+'_'+v for k,v in keys.items()}
a=Reader(D/(NAME+'_anim.bytes'),b'ANIM')
assert a.read('IIII')==(5,384,192,1)
assert a.text()=='maintenance_loop' and a.read('IfI')==(h(NAME),24,192)
for tick in range(192):
    assert a.read('4fI')==(0,-400,1200,800,2)
    for j,eid in enumerate(('flydo_charge_aura','maint_motes')):
        n,fps,x,y=ids[eid]
        f=tick*fps//24%n
        assert a.read('4I11f')==(h(NAME+'_'+eid),f,h('cell'),j,1,1,1,1,1,0,0,1,x-600,y-800,0)
        assert (192*fps)%(24*n)==0
assert a.read('I')==(2,)
assert a.table()=={h(s):s for s in [NAME,'cell',*(NAME+'_'+k for k in ids)]}
print('PASS: 40 R2 source frames, RGB preserved, 1.7x alpha, calibrated anchors, 192-frame 8 s loop, two elements, no overlap.')

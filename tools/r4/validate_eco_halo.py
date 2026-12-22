#!/usr/bin/env python3
"""Independent readback of R5 ECO sprites, native composition and transition masks."""
import json,math
from PIL import Image
from validate_effects import Reader,h,ROOT
NAME='rds_r5_eco_halo';DIR=ROOT.parents[1]/'anim/assets'/NAME
m=json.loads((ROOT/'eco_halo_manifest.json').read_text());src=json.loads((ROOT/'source_manifest.json').read_text());r3=json.loads((ROOT/'eco_r3_source_manifest.json').read_text())
files={e['id']:e['file'] for e in src['effects']};files.update({e['name']:e['local_file'] for e in r3['effects']})
ids={h(e['symbol']):e for e in m['effects']};atlas=Image.open(DIR/(NAME+'_0.png')).convert('RGBA');assert list(atlas.size)==m['atlas']
b=Reader(DIR/(NAME+'_build.bytes'),b'BILD');assert b.read('III')==(10,8,144) and b.text()==NAME
rects=[]
for _ in range(8):
    key,path,_,__,n=b.read('IIIII');e=ids[key];assert key==path and n==e['frames']
    name=e['id'];im=Image.open(ROOT/files[name]).convert('RGBA');w,hei=e['dimensions'];px,py=e['pivot_px'];gain=m['alpha_gains'][name]
    im.putalpha(im.getchannel('A').point([min(255,round(i*gain)) for i in range(256)]))
    for i in range(n):
        f,d,t,*q=b.read('III8f');assert (f,d,t)==(i,1,0) and q[:4]==[w/2-px,hei/2-py,w,hei]
        x,y,x1,y1=[round(a*z) for a,z in zip(q[4:],atlas.size*2)];assert (x1-x,y1-y)==(w,hei)
        for a,c,d,e1 in rects:assert x>=d or x1<=a or y>=e1 or y1<=c
        rects.append((x,y,x1,y1));assert atlas.crop((x,y,x1,y1)).tobytes()==im.crop((i*w,0,(i+1)*w,hei)).tobytes()
assert b.table()=={k:e['symbol'] for k,e in ids.items()}
a=Reader(DIR/(NAME+'_anim.bytes'),b'ANIM');assert a.read('IIII')==(5,3600,744,4)
park={'eco_pad_glow','eco_work_lamp_green'}
rise={'eco_pad_particles','eco_pad_energy_rings','flydo_charge_aura'}
for _ in range(4):
    name=a.text();root,rate,n=a.read('IfI')
    assert root==h(NAME) and (rate,n)=={'parked_loop':(24,72),'charging_loop':(24,576),'charging_pre':(60,48),'charging_pst':(60,48)}[name]
    for i in range(n):
        *bounds,k=a.read('4fI');assert bounds==[0,-400,1200,800]
        seen=set();previous=999
        for j in range(k):
            key,f,lay,order,*q=a.read('4I11f');e=ids[key];eid=e['id'];seen.add(eid)
            assert lay==h('cell') and order==j and f<e['frames'];assert q[1:8]==[1,1,1,1,0,0,1] and q[10]==0
            assert e['settings']['layer']<=previous;previous=e['settings']['layer']
            x,y=e['anchors_px'][0];assert q[8:10]==[x-600,y-800]
            expected=i*e['settings']['fps']//rate
            if eid in ('eco_pad_start','eco_pad_stop'):expected=min(expected,e['frames']-1)
            else:expected%=e['frames']
            assert f==expected
            alpha=1.
            if name in ('charging_pre','charging_pst'):
                fade=i/47 if name=='charging_pre' else 1-i/47
                if eid in rise:alpha=fade
                elif eid=='eco_pad_glow':alpha=1-fade
            assert math.isclose(q[0],alpha,abs_tol=1e-6)
        expected=park if name=='parked_loop' else {'eco_work_lamp_green','eco_pad_charge_loop'}|rise if name=='charging_loop' else park|rise|{'eco_pad_start' if name=='charging_pre' else 'eco_pad_stop'}
        assert seen==expected and len(seen)==k
    if name.endswith('loop'):
        for eid in seen:
            e=next(e for e in ids.values() if e['id']==eid)
            assert (n*e['settings']['fps'])%(rate*e['frames'])==0
    print('PASS',name,n,'frames',rate,'FPS; correct anchors, alpha, source timing')
assert a.read('I')==(6,) and a.table()=={h(k):k for k in [NAME,'cell',*(e['symbol'] for e in ids.values())]}
print('PASS 144 sprite frames; original RGB, expected alpha, no overlap; 8 symbols; 2048x2048 atlas.')

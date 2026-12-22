#!/usr/bin/env python3
"""Independent readback of the arm source and tool FX atlas, transforms and contact masks."""
from PIL import Image
import json,math,hashlib
from validate_effects import Reader,h,ROOT
OUT=ROOT.parents[1]/'anim/assets';ARM='rds_r4_hydraulic_arm';FX='rds_r4_tool_fx'
m=json.loads((ROOT/'tool_fx_manifest.json').read_text())
source=json.loads((ROOT/'source_manifest.json').read_text());original={e['id']:e for e in source['effects']}
arm=json.loads((ROOT/'arm_manifest.json').read_text());tip=source['arm']['parts']['tool']['tip']
assert hashlib.sha256((OUT/ARM/(ARM+'_anim.bytes')).read_bytes()).hexdigest()==m['arm_anim_sha256']
a=Reader(OUT/ARM/(ARM+'_anim.bytes'),b'ANIM');v,ne,nf,na=a.read('IIII');assert v==5
tips={}
for _ in range(na):
    name=a.text();root,fps,n=a.read('IfI');assert fps==60
    coordinates=[]
    for f in range(n):
        *_,k=a.read('4fI');found=[]
        for i in range(k):
            key,_,__,___,*q=a.read('4I11f')
            if key==h(ARM+'_tool'):
                c,s,u,v,x,y=q[4:10]
                found.append((c*tip[0]+u*tip[1]+x,s*tip[0]+v*tip[1]+y))
        assert len(found)==1;coordinates.append(found[0])
    tips[name]=coordinates
assert a.read('I')==(9,);a.table()
atlas=Image.open(OUT/FX/(FX+'_0.png')).convert('RGBA');assert list(atlas.size)==m['atlas']
b=Reader(OUT/FX/(FX+'_build.bytes'),b'BILD');version,ns,nf=b.read('III');assert version==10 and ns==7 and b.text()==FX
ids={h(FX+'_'+e['id']):e['id'] for e in m['effects']};seen=set();boxes=[];count=0
for i in range(ns):
    key,path,_,__,n=b.read('IIIII');assert key==path and key not in seen
    seen.add(key);e=original[ids[key]];im=Image.open(ROOT/e['file']).convert('RGBA');w,hei=e['w'],e['h'];px,py=e['pivot']
    assert n==e['frames']
    for f in range(n):
        frame,d,tex,*q=b.read('III8f');assert (frame,d,tex)==(f,1,0)
        assert all(math.isclose(a,b,abs_tol=1e-5) for a,b in zip(q[:4],[w/2-px,hei/2-py,w,hei]))
        x,y,x1,y1=[round(a*z) for a,z in zip(q[4:],atlas.size*2)];assert (x1-x,y1-y)==(w,hei)
        for ax,ay,bx,by in boxes:assert x>=bx or x1<=ax or y>=by or y1<=ay
        boxes.append((x,y,x1,y1));assert atlas.crop((x,y,x1,y1)).tobytes()==im.crop((f*w,0,(f+1)*w,hei)).tobytes()
        count+=1
assert count==nf and b.table()=={k:FX+'_'+v for k,v in ids.items()}
a=Reader(OUT/FX/(FX+'_anim.bytes'),b'ANIM');v,ne,nf,na=a.read('IIII');assert v==5 and na==4
want={'cartridge_fx':('battery_cartridge',{'tool_tip_glow_cyan'}),'repair_fx':('recovery_disassembly',{'tool_sparks','electrical_arcs'}),'dismantle_fx':('recovery_disassembly',{'tool_sparks_v2','maint_steam'}),'reset_fx':('standby_power_cycle',{'diagnostic_scan'})}
frames=elements=maxelem=0
for _ in range(na):
    name=a.text();armname,allowed=want.pop(name);root,fps,n=a.read('IfI')
    assert root==h(FX) and fps==60 and n==len(tips[armname])
    visible=[];actual=set();contact=set(arm['contacts'][armname])
    for i,p in enumerate(tips[armname]):
        *bounds,k=a.read('4fI');assert bounds==[0,-400,1200,800] and k>0
        frames+=1;elements+=k;maxelem=max(maxelem,k)
        active=[]
        for j in range(k):
            key,f,layer,order,*q=a.read('4I11f');eid=ids[key];assert 0<=f<original[eid]['frames'] and layer==h('cell') and order==j
            assert all(math.isfinite(z) for z in q)
            assert 0<=q[0]<=1 and q[1:4]==[1,1,1] and q[5]==q[6]==q[-1]==0 and q[4]==q[7]>0
            assert math.dist(q[8:10],p)<.0001,(name,i,q[8:10],p)
            if q[0]>0:
                active.append(eid);actual.add(eid)
                if name in ('repair_fx','dismantle_fx'):
                    assert k==1 and q[0]==1.0
                    if i<257:
                        assert eid==('tool_sparks' if name=='repair_fx' else 'tool_sparks_v2') and 1<=f<=8
                    elif name=='repair_fx':assert eid=='electrical_arcs' and 1<=f<=10
                    else:assert eid=='maint_steam' and 3<=f<=12
        if active:visible.append(i)
        else:assert k==1
        if name!='reset_fx':assert bool(active)==(i in contact)
        else:assert bool(active)==(90<=i<360 and (i-90)%105<60)
        assert set(active)<=allowed
    assert actual==allowed and len(visible)==m['animations'][name]['visible_frames']
    print('PASS',name,n,'frames;',len(visible),'visible samples; exact tip anchor;',sorted(actual))
assert not want and (frames,elements)==(nf,ne) and a.read('I')==(maxelem,)
assert a.table()=={h(v):v for v in [FX,'cell',*(FX+'_'+v for v in ids.values())]}
print('PASS pixel-exact original strips, frame masks, distinct repair/dismantle, independent reset scan; atlas',atlas.size)

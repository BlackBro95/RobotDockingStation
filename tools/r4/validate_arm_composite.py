#!/usr/bin/env python3
"""Read BILD and ANIM independently: all source sprites and arm transforms unchanged."""
from pathlib import Path
from PIL import Image
import json,hashlib,math,struct
from validate_effects import Reader,h,ROOT
OUT=ROOT.parents[1]/'anim/assets';ARM='rds_r4_hydraulic_arm';FX='rds_r4_tool_fx';COM='rds_r4_arm_composite'
def read(bank):
    p=OUT/bank;atlas=Image.open(p/(bank+'_0.png')).convert('RGBA')
    b=Reader(p/(bank+'_build.bytes'),b'BILD');v,ns,nf=b.read('III');assert v==10 and b.text()==bank
    syms={};boxes=[]
    for _ in range(ns):
        k,path,_,__,n=b.read('IIIII');assert k==path and k not in syms
        fs=[]
        for i in range(n):
            f,d,t,*q=b.read('III8f');assert (f,d,t)==(i,1,0)
            x,y,x1,y1=[round(z*dim) for z,dim in zip(q[4:],atlas.size*2)];assert (x1-x,y1-y)==(q[2],q[3])
            assert 0<=x<x1<=atlas.width and 0<=y<y1<=atlas.height
            for ax,ay,bx,by in boxes:assert x>=bx or x1<=ax or y>=by or y1<=ay
            boxes.append((x,y,x1,y1));fs.append((q[:4],atlas.crop((x,y,x1,y1)).tobytes()))
        syms[k]=fs
    names=b.table();assert sum(map(len,syms.values()))==nf and set(names)==set(syms)
    src={names[k][len(bank)+1:]:v for k,v in syms.items()}
    a=Reader(p/(bank+'_anim.bytes'),b'ANIM');v,ne,nf,na=a.read('IIII');assert v==5
    clips={};frames=elements=maximum=0
    for _ in range(na):
        name=a.text();root,fps,n=a.read('IfI');assert root==h(bank) and fps==60
        fs=[]
        for i in range(n):
            *bounds,k=a.read('4fI');assert bounds==[0,-400,1200,800]
            es=[]
            for j in range(k):
                k1,f,l,order,*q=a.read('4I11f');assert order==j and l==h('cell') and 0<=f<len(syms[k1])
                assert all(math.isfinite(x) for x in q)
                es.append((names[k1][len(bank)+1:],f,tuple(q)))
            maximum=max(maximum,k);elements+=k;frames+=1;fs.append(es)
        clips[name]=fs
    assert a.read('I')==(maximum,) and (frames,elements)==(nf,ne);a.table()
    return src,clips
a,ac=read(ARM);f,fc=read(FX);c,cc=read(COM)
boost=json.loads((ROOT/'arm_composite_manifest.json').read_text())['boost']
assert set(boost)==set(f)
assert set(c)=={'arm_'+k for k in a}|{'fx_'+k for k in f}
for k,frames in a.items():assert c['arm_'+k]==frames
for k,frames in f.items():
    actual=c['fx_'+k];assert len(actual)==len(frames)
    gain=boost[k]['texture_alpha']
    for (bbox,pixels),(cbbox,cpixels) in zip(frames,actual):
        assert bbox==cbbox and len(pixels)==len(cpixels)
        # RGB/source pivot exact; alpha increase only, original transparent pixels unchanged.
        assert all(pixels[i]==cpixels[i] if i%4!=3 else min(255,round(pixels[i]*gain))==cpixels[i] for i in range(len(pixels)))
def f32(x):return struct.unpack('<f',struct.pack('<f',x))[0]
def boosted(es):
    out=[]
    for k,i,vals in es:
        b=boost[k];q=list(vals)
        q[0]=f32(min(1.,q[0]*b['element_alpha']))
        q[4:8]=[f32(v*b['scale']) for v in q[4:8]]
        out.append(('fx_'+k,i,tuple(q)))
    return out
prefix=lambda es,p:[(p+k,i,q) for k,i,q in es]
for name,frames in ac.items():
    assert cc[name]==[prefix(es,'arm_') for es in frames]
    print('PASS canonical',name,len(frames),'identical transforms')
for name,base in [('cartridge_fx','battery_cartridge'),('repair_fx','recovery_disassembly'),('dismantle_fx','recovery_disassembly'),('reset_fx','standby_power_cycle')]:
    assert len(cc[name])==len(ac[base])==len(fc[name])
    count=0
    for co,body,fx in zip(cc[name],ac[base],fc[name]):
        active=[e for e in fx if e[2][0]>0];count+=bool(active)
        assert co==boosted(active)+prefix(body,'arm_')
    print('PASS composite',name,len(cc[name]),'frames;',count,'visible FX frames; exact original arm transforms; FX boosted only at original anchors')
print('PASS all arm pixels and source pivots unchanged; FX RGB identical with stronger alpha; frame timing and coordinates unchanged.')

#!/usr/bin/env python3
"""Combine approved arm with stronger FX; retain original motion, timing and anchors."""
import json
from PIL import Image
from generate_effects import ROOT,load,sha,generate_bank,pack,st,ht,hash32
from validate_effects import Reader
OUT=ROOT.parents[1]/'anim/assets'
ARM='rds_r4_hydraulic_arm'; FX='rds_r4_tool_fx'; NAME='rds_r4_arm_composite'
MAP={'cartridge_fx':'battery_cartridge','repair_fx':'recovery_disassembly','dismantle_fx':'recovery_disassembly','reset_fx':'standby_power_cycle'}
# (texture alpha gain, local visual size, element alpha gain).
# Keep straight-alpha RGB/hue and zero-alpha background unchanged; no new material.
BOOST={
    'tool_tip_glow_cyan':(3.0,1.55,1.0),
    'tool_tip_glow':(3.0,1.55,1.35),
    'tool_sparks':(3.0,1.75,1.25),
    'tool_sparks_v2':(3.0,1.75,1.25),
    'electrical_arcs':(2.8,1.65,1.35),
    'maint_steam':(2.2,1.50,1.30),
    'diagnostic_scan':(2.0,1.25,1.40),
}
def strengthen_texture(im,gain):
    im=im.copy()
    im.putalpha(im.getchannel('A').point([min(255,round(i*gain)) for i in range(256)]))
    return im
def strengthen_element(e,settings):
    key,f,layer,*q=e
    _,scale,alpha_gain=settings
    q[0]=min(1.,q[0]*alpha_gain)
    q[4:8]=[x*scale for x in q[4:8]]
    return (key,f,layer,*q)

def read_build(bank,prefix,manifest):
    atlas=Image.open(OUT/bank/(bank+'_0.png')).convert('RGBA')
    r=Reader(OUT/bank/(bank+'_build.bytes'),b'BILD')
    version,ns,nf=r.read('III');assert version==10 and r.text()==bank
    lookup={hash32(e['symbol']):e['id'] for e in manifest['effects']}
    entries=[];images={};remap={};cal={}
    for _ in range(ns):
        old,path,_,__,count=r.read('IIIII');assert old==path
        key=prefix+lookup[old];frames=[];pivot=None
        for i in range(count):
            f,d,t,cx,cy,w,hei,*uv=r.read('III8f');assert (f,d,t)==(i,1,0)
            w,hei=int(w),int(hei);x,y,x1,y1=[round(a*z) for a,z in zip(uv,atlas.size*2)]
            assert (x1-x,y1-y)==(w,hei)
            p=[w/2-cx,hei/2-cy];assert pivot is None or p==pivot;pivot=p
            frame=atlas.crop((x,y,x1,y1))
            if prefix=='fx_':frame=strengthen_texture(frame,BOOST[lookup[old]][0])
            frames.append(frame)
        image=Image.new('RGBA',(w*count,hei))
        for i,fr in enumerate(frames):image.paste(fr,(i*w,0))
        entries.append(dict(id=key,w=w,h=hei,frames=count,pivot=pivot,source=bank,group='arm_composite',mode='static',dynamic=False,note='Unchanged arm pixels and pivots; reinforced FX alpha only' if prefix=='fx_' else 'Unchanged approved source pixels and pivot'))
        images[key]=image;remap[old]=hash32(NAME+'_'+key)
        cal[key]={'anchors_px':[[600,800]],'settings':{'fps':0,'blend':'source-over','layer':0}}
    r.table()
    return entries,images,remap,cal
def read_anim(bank,remap):
    r=Reader(OUT/bank/(bank+'_anim.bytes'),b'ANIM');v,ne,nf,na=r.read('IIII');assert v==5
    out={}
    for _ in range(na):
        name=r.text();root,rate,n=r.read('IfI');assert rate==60
        fs=[]
        for f in range(n):
            *bounds,k=r.read('4fI');assert bounds==[0,-400,1200,800]
            es=[]
            for _ in range(k):
                key,frame,layer,order,*values=r.read('4I11f')
                es.append((remap[key],frame,layer,*values))
            fs.append(es)
        out[name]=fs
    r.read('I');r.table()
    return out
def main():
    ae,ai,am,ac=read_build(ARM,'arm_',load(ROOT/'arm_manifest.json'))
    fe,fi,fm,fc=read_build(FX,'fx_',load(ROOT/'tool_fx_manifest.json'))
    bank=generate_bank(NAME,ae+fe,{**ac,**fc},OUT,{**ai,**fi})
    arm=read_anim(ARM,am);fx=read_anim(FX,fm);clips=dict(arm)
    boost_by_hash={hash32(NAME+'_fx_'+k):v for k,v in BOOST.items()}
    for name,base in MAP.items():
        assert len(arm[base])==len(fx[name])
        # Native order is front to back, as in the accepted arm exporter.
        # Do not include invisible zero-alpha placeholders in the composite.
        clips[name]=[[strengthen_element(e,boost_by_hash[e[0]]) for e in extra if e[3]>0]+body for body,extra in zip(arm[base],fx[name])]
    nf=sum(map(len,clips.values()));ne=sum(len(es) for fs in clips.values() for es in fs)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    for name,fs in clips.items():
        a+=st(name)+pack('IfI',hash32(NAME),60.,len(fs))
        for es in fs:
            a+=pack('4fI',0,-400,1200,800,len(es))
            for j,(key,f,layer,*q) in enumerate(es):a+=pack('4I11f',key,f,layer,j,*q)
    maxelem=max(len(es) for fs in clips.values() for es in fs)
    a+=pack('I',maxelem)+ht([NAME,'cell',*(e['symbol'] for e in bank['effects'])])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank.update(animations={k:len(v) for k,v in clips.items()},composites=MAP,elements=ne,clip_frames=nf,max_elements=maxelem,
      source_hashes={n:sha(OUT/n/(n+'_anim.bytes')) for n in (ARM,FX)},
      boost={k:dict(texture_alpha=v[0],scale=v[1],element_alpha=v[2]) for k,v in BOOST.items()},
      note='Same controller and batch; arm source pixels and transforms exact; FX alpha and size increased around unchanged pivot; same frames and contact masks.')
    (ROOT/'arm_composite_manifest.json').write_text(json.dumps(bank,indent=2)+'\n')
    print('Composite:',bank['atlas'],nf,ne,maxelem,bank['animations'])
if __name__=='__main__':main()

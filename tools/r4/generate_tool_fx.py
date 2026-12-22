#!/usr/bin/env python3
"""Attach existing Lab tool FX to the exact sampled tip of the approved arm bank."""
import math,json
from PIL import Image
from generate_effects import ROOT,load,sha,generate_bank,pack,st,ht,hash32
from validate_effects import Reader
NAME='rds_r4_tool_fx';ARM='rds_r4_hydraulic_arm';OUT=ROOT.parents[1]/'anim/assets'
IDS=['tool_tip_glow_cyan','tool_tip_glow','tool_sparks','tool_sparks_v2','electrical_arcs','maint_steam','diagnostic_scan']
SERVICE={'cartridge_fx':'battery_cartridge','repair_fx':'recovery_disassembly','dismantle_fx':'recovery_disassembly','reset_fx':'standby_power_cycle'}
def read_tip():
    """Use stored float32 KAnim transforms; do not regenerate approved arm."""
    manifest=load(ROOT/'arm_manifest.json')
    tip=load(ROOT/'source_manifest.json')['arm']['parts']['tool']['tip']
    a=Reader(OUT/ARM/(ARM+'_anim.bytes'),b'ANIM')
    v,ne,nf,na=a.read('IIII');assert v==5
    out={}
    for _ in range(na):
        name=a.text();root,fps,n=a.read('IfI');assert fps==60 and n==manifest['animations'][name]
        poses=[]
        for i in range(n):
            *bounds,k=a.read('4fI');p=None
            for _ in range(k):
                key,frame,layer,order,*val=a.read('4I11f')
                if key==hash32(ARM+'_tool'):
                    c,s,u,v,x,y=val[4:10]
                    p=(c*tip[0]+u*tip[1]+x,s*tip[0]+v*tip[1]+y)
            assert p is not None;poses.append(p)
        out[name]=poses
    return out
def main():
    src={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    images={};entries=[src[k] for k in IDS]
    for e in entries:
        p=ROOT/e['file'];assert sha(p)==e['sha256']
        im=Image.open(p).convert('RGBA');assert im.size==(e['frames']*e['w'],e['h']);images[e['id']]=im
    bank=generate_bank(NAME,entries,cal,OUT,images)
    tips=read_tip();contacts=load(ROOT/'arm_manifest.json')['contacts']
    clips={};summary={}
    for name,arm in SERVICE.items():
        samples=[];starts=[];active=set(contacts[arm]);start=-1;window=-1
        for i,(x,y) in enumerate(tips[arm]):
            es=[]
            def add(k,age,alpha=1.,scale=1.):
                f=age*cal[k]['settings']['fps']//60
                if src[k]['mode']=='loop':f%=src[k]['frames']
                elif f>=src[k]['frames']:return
                if alpha>0:es.append((k,f,x,y,alpha,scale))
            if i in active:
                if i-1 not in active:start=i;window+=1;starts.append(i)
                age=i-start
                if name=='cartridge_fx':add('tool_tip_glow_cyan',age)
                elif name in ('repair_fx','dismantle_fx'):
                    # Diagnostic isolation: exactly one effect in each contact.
                    # Start on visible source frames; repeat at native source FPS
                    # for the entire contact instead of a delayed short one-shot.
                    if window==0:
                        k='tool_sparks' if name=='repair_fx' else 'tool_sparks_v2'
                        lo,hi=1,8
                    elif name=='repair_fx':
                        k='electrical_arcs';lo,hi=1,10
                    else:
                        k='maint_steam';lo,hi=3,12
                    f=lo+(age*cal[k]['settings']['fps']//60)%(hi-lo+1)
                    es.append((k,f,x,y,1.,1.))
            elif name=='reset_fx':
                # Diagnostic pulse, not a physical contact: three short green scans.
                age=(i-90)%105
                if 90<=i<360 and age<60:
                    add('diagnostic_scan',age,.72*math.sin(math.pi*(age+.5)/60),.7)
            # Keep a valid native element with zero alpha on every inactive sample.
            samples.append(es or [('tool_tip_glow_cyan',0,x,y,0.,1.)])
        clips[name]=samples
        summary[name]={'arm_clip':arm,'frames':len(samples),'contact_starts':starts,
          'visible_frames':sum(any(e[4]>0 for e in es) for es in samples),
          'effect_ids':sorted({e[0] for es in samples for e in es if e[4]>0})}
    names={i:NAME+'_'+i for i in IDS}
    nf=sum(map(len,clips.values()));ne=sum(len(es) for fs in clips.values() for es in fs)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    for name,fs in clips.items():
        a+=st(name)+pack('IfI',hash32(NAME),60.,len(fs))
        for es in fs:
            a+=pack('4fI',0,-400,1200,800,len(es))
            for j,(k,f,x,y,alpha,scale) in enumerate(reversed(sorted(es,key=lambda e:cal[e[0]]['settings']['layer']))):
                a+=pack('4I11f',hash32(names[k]),f,hash32('cell'),j,alpha,1,1,1,scale,0,0,scale,x,y,0)
    a+=pack('I',max(len(es) for fs in clips.values() for es in fs))+ht([NAME,'cell',*names.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank.update(animations=summary,arm_anim_sha256=sha(OUT/ARM/(ARM+'_anim.bytes')),fps=60,
      note='Diagnostic isolation: one visible effect per contact, no tip glow during recovery, skip transparent source frames and repeat throughout window. Cart and reset unchanged.')
    (ROOT/'tool_fx_manifest.json').write_text(json.dumps(bank,indent=2)+'\n')
    print('Tool FX:',bank['atlas'],nf,ne,summary)
if __name__=='__main__':main()

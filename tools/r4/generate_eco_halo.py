#!/usr/bin/env python3
"""R5 ECO: original green lamp/parked pad, new R3 pad/ascending rings/motes/aura."""
import math,json
from PIL import Image
from generate_effects import ROOT,load,sha,generate_bank,pack,st,ht,hash32
NAME='rds_r5_eco_halo';OUT=ROOT.parents[1]/'anim/assets'
OLD=['eco_pad_glow','eco_work_lamp_green']
NEW=['eco_pad_start','eco_pad_charge_loop','eco_pad_stop','eco_pad_particles','eco_pad_energy_rings','flydo_charge_aura']
def main():
    src={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    added=load(ROOT/'eco_r3_source_manifest.json')
    entries=[];images={};settings={}
    for k in OLD:
        e=src[k];p=ROOT/e['file'];assert sha(p)==e['sha256']
        entries.append(e);images[k]=Image.open(p).convert('RGBA');settings[k]=cal[k]
    for e in added['effects']:
        k=e['name'];p=ROOT/e['local_file'];assert sha(p)==e['sha256']
        w,hei=e['size'];n=e['frames'];im=Image.open(p).convert('RGBA');assert im.size==(w*n,hei)
        # Native material is normal alpha, so modest alpha reinforcement for additive Lab FX.
        # Keep full original source strip on disk; only runtime atlas receives the gain.
        gain=1.7 if k in ('eco_pad_energy_rings','eco_pad_particles','flydo_charge_aura') else 1.35
        im.putalpha(im.getchannel('A').point([min(255,round(i*gain)) for i in range(256)]))
        # Fixed bay center for aura; does not track an airborne Flydo.
        anchor=e['world_anchor_px'] or [224,574]
        entry=dict(id=k,w=w,h=hei,frames=n,pivot=e['pivot_px'],source='R3 ECO December 20',group='eco_halo',mode=e['mode'],dynamic=False,note=e['description'])
        entries.append(entry);images[k]=im;settings[k]={'anchors_px':[anchor],'settings':{'fps':e['fps_suggested'],'blend':'source-over','layer':e['z_hint']},'alpha_gain':gain}
    bank=generate_bank(NAME,entries,settings,OUT,images)
    counts={e['id']:e['frames'] for e in entries};symbols={e['id']:NAME+'_'+e['id'] for e in entries}
    def elem(k,t,rate,alpha=1.,once=False):
        c=settings[k];x,y=c['anchors_px'][0];f=t*c['settings']['fps']//rate
        f=min(f,counts[k]-1) if once else f%counts[k]
        return k,f,x-600,y-800,alpha
    def parked(t,r):return [elem(k,t,r) for k in OLD]
    def extra(t,r,a):return [elem(k,t,r,a) for k in ['eco_pad_particles','eco_pad_energy_rings','flydo_charge_aura']]
    clips={}
    clips['parked_loop']=(24,[parked(t,24) for t in range(72)])
    clips['charging_loop']=(24,[[elem('eco_work_lamp_green',t,24),elem('eco_pad_charge_loop',t,24),*extra(t,24,1)] for t in range(576)])
    for name,source,enter in [('charging_pre','eco_pad_start',True),('charging_pst','eco_pad_stop',False)]:
        frames=[]
        for t in range(48):
            u=t/47;a=u if enter else 1-u
            frames.append([elem('eco_work_lamp_green',t,60),elem('eco_pad_glow',t,60,1-a),elem(source,t,60,1,True),*extra(t,60,a)])
        clips[name]=(60,frames)
    nf=sum(len(fs) for _,fs in clips.values());ne=sum(len(es) for _,fs in clips.values() for es in fs)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    for name,(rate,fs) in clips.items():
        a+=st(name)+pack('IfI',hash32(NAME),rate,len(fs))
        for es in fs:
            a+=pack('4fI',0,-400,1200,800,len(es))
            for j,(k,f,x,y,alpha) in enumerate(reversed(sorted(es,key=lambda e:settings[e[0]]['settings']['layer']))):
                a+=pack('4I11f',hash32(symbols[k]),f,hash32('cell'),j,alpha,1,1,1,1,0,0,1,x,y,0)
    a+=pack('I',max(len(es) for _,fs in clips.values() for es in fs))+ht([NAME,'cell',*symbols.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank.update(animations={k:{'fps':r,'frames':len(fs)} for k,(r,fs) in clips.items()},alpha_gains={k:settings[k].get('alpha_gain',1) for k in settings},archive_sha256=added['archive_sha256'],note='Same native ECO foreground, fixed aura center provisional; no old ring during charge; alpha blend.')
    (ROOT/'eco_halo_manifest.json').write_text(json.dumps(bank,indent=2)+'\n')
    print('ECO halo',bank['atlas'],nf,ne,bank['frames'])
if __name__=='__main__':main()

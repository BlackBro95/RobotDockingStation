#!/usr/bin/env python3
"""Generate Alpha112k's isolated ECO overlay, one controller/two loops."""
import json
from pathlib import Path
from PIL import Image
from generate_effects import ROOT, generate_bank, load, sha, pack, st, ht, hash32
NAME='rds_r4_eco_pilot'
RATE=24
# Same ordering as the approved canvas: pad 15, green lamp 18, ring 20.
IDS=['eco_pad_glow','eco_work_lamp_green','eco_ring_pulse']
OUT=ROOT.parents[1]/'anim/assets'
def main():
    source={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    entries=[source[i] for i in IDS]
    images={}
    for e in entries:
        f=ROOT/e['file'];assert sha(f)==e['sha256']
        im=Image.open(f).convert('RGBA')
        assert im.size==(e['frames']*e['w'],e['h'])
        images[e['id']]=im
    bank=generate_bank(NAME,entries,cal,OUT,images)
    clips={'parked_loop':(72,IDS[:2]),'charging_loop':(288,IDS)}
    nf=sum(n for n,_ in clips.values());ne=sum(n*len(ids) for n,ids in clips.values())
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    names={i:NAME+'_'+i for i in IDS}
    for clip,(count,ids) in clips.items():
        a+=st(clip)+pack('IfI',hash32(NAME),RATE,count)
        for tick in range(count):
            # Identical origin/bounds to current full building, preserving its pixel coordinate system.
            a+=pack('4fI',0,-400,1200,800,len(ids))
            for j,eid in enumerate(reversed(ids)):
                c=cal[eid];x,y=c['anchors_px'][0];fps=c['settings']['fps']
                frame=(tick*fps//RATE)%c['frames']
                a+=pack('4I11f',hash32(names[eid]),frame,hash32('cell'),j,1,1,1,1,1,0,0,1,x-600,y-800,0)
    a+=pack('I',3)+ht([NAME,'cell',*names.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank['animations']=[{'name':clip,'frames':n,'effects':ids,'fps':RATE} for clip,(n,ids) in clips.items()]
    bank['canvas']=[1200,800];bank['origin_px']=[600,800]
    bank['runtime_material']='inherit_dock_normal_alpha'
    bank['note']='Pilot green lamp uses native alpha, not HTML lighter. No other R4 bank installed.'
    (ROOT/'eco_pilot_manifest.json').write_text(json.dumps(bank,indent=2,ensure_ascii=False)+'\n')
    print(f'{NAME}: {bank["atlas"]}, 40 source frames, {nf} clip frames, {ne} frame elements')
if __name__=='__main__':main()

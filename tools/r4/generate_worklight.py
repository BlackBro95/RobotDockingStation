#!/usr/bin/env python3
"""Build a maintenance light layer from exact R4 strips, with one startup flash."""
import json
from PIL import Image
from generate_effects import ROOT, generate_bank, load, sha, pack, st, ht, hash32
NAME='rds_r4_worklight'
LOOP=['work_lamp','work_lamp_glow','work_bench_glow','lamp_dust']
FLICKER='work_lamp_flicker'
IDS=LOOP+[FLICKER]
OUT=ROOT.parents[1]/'anim/assets'
def main():
    source={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    entries=[source[i] for i in IDS];images={}
    for e in entries:
        f=ROOT/e['file'];assert sha(f)==e['sha256']
        im=Image.open(f).convert('RGBA')
        assert im.size==(e['frames']*e['w'],e['h'])
        images[e['id']]=im
    bank=generate_bank(NAME,entries,cal,OUT,images)
    names={i:NAME+'_'+i for i in IDS}
    # Native start clip is 0.6 seconds at 60 FPS to preserve 20 and 12 FPS sources.
    # Continuous loop is 2 seconds at 12 FPS (lamp periods 1s, dust 2s).
    # Start and loop phases are aligned to within one 12 FPS sample.
    clips=[('work_start',60,36,IDS,0),('work_loop',12,24,LOOP,7)]
    nf=sum(n for _,_,n,_,_ in clips);ne=sum(n*len(ids) for _,_,n,ids,_ in clips)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    for clip,rate,n,ids,phase in clips:
        a+=st(clip)+pack('IfI',hash32(NAME),rate,n)
        order=sorted(ids,key=lambda i:cal[i]['settings']['layer'],reverse=True)
        for tick in range(n):
            a+=pack('4fI',0,-400,1200,800,len(order))
            for j,eid in enumerate(order):
                c=cal[eid];x,y=c['anchors_px'][0];fps=c['settings']['fps']
                f=(tick*fps//rate+phase)%c['frames']
                a+=pack('4I11f',hash32(names[eid]),f,hash32('cell'),j,1,1,1,1,1,0,0,1,x-600,y-800,0)
    a+=pack('I',5)+ht([NAME,'cell',*names.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank['animations']=[{'name':c,'fps':rate,'frames':n,'effects':ids,'phase_source_frames':phase} for c,rate,n,ids,phase in clips]
    bank['canvas']=[1200,800];bank['origin_px']=[600,800]
    bank['runtime_material']='inherit_dock_normal_alpha'
    bank['note']='R4 lighter blend is approximated by native world alpha as in accepted ECO. BuildingUse, behind maintenance proxy. Beacons/status and contact FX deferred.'
    (ROOT/'worklight_manifest.json').write_text(json.dumps(bank,indent=2,ensure_ascii=False)+'\n')
    print(f'{NAME}: {bank["atlas"]}, {bank["frames"]} source frames, {nf} clip frames, {ne} elements')
if __name__=='__main__':main()

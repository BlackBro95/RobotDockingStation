#!/usr/bin/env python3
"""Build independent left/right pulses in one native KAnim bank."""
import json
from PIL import Image
from generate_effects import ROOT, generate_bank, load, sha, pack, st, ht, hash32
NAME='rds_r4_pipes'
IDS=['pipe_pulse_left','pipe_pulse_right']
OUT=ROOT.parents[1]/'anim/assets'
def main():
    source={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    entries=[source[i] for i in IDS];images={}
    for e in entries:
        f=ROOT/e['file'];assert sha(f)==e['sha256']
        im=Image.open(f).convert('RGBA')
        assert im.size==(e['frames']*e['w'],e['h'])
        assert e['pivot']==[0,0] and e['frames']==16
        assert cal[e['id']]['settings']['fps']==12
        images[e['id']]=im
    bank=generate_bank(NAME,entries,cal,OUT,images)
    names={i:NAME+'_'+i for i in IDS}
    a=bytearray(b'ANIM'+pack('IIII',5,32,32,2))
    for eid in IDS:
        c=cal[eid];x,y=c['anchors_px'][0]
        a+=st(eid)+pack('IfI',hash32(NAME),12,16)
        for f in range(16):
            a+=pack('4fI',0,-400,1200,800,1)
            a+=pack('4I11f',hash32(names[eid]),f,hash32('cell'),0,1,1,1,1,1,0,0,1,x-600,y-800,0)
    a+=pack('I',1)+ht([NAME,'cell',*names.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank['animations']=[{'name':eid,'frames':16,'fps':12,'anchors_px':cal[eid]['anchors_px']} for eid in IDS]
    bank['canvas']=[1200,800];bank['origin_px']=[600,800]
    bank['runtime_material']='inherit_dock_normal_alpha'
    bank['note']='Separate controllers share atlas; left actual ECO transfer; right authorized active maintenance with real worker and parked recipient.'
    (ROOT/'pipes_manifest.json').write_text(json.dumps(bank,indent=2,ensure_ascii=False)+'\n')
    print(f'{NAME}: {bank["atlas"]}, 32 frames, 2 loops at 12 FPS')
if __name__=='__main__':main()

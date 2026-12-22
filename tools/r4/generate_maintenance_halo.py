#!/usr/bin/env python3
"""Compose the original R2 maintenance aura and rising motes, independent loop."""
import json, math
from PIL import Image
from generate_effects import ROOT,load,sha,generate_bank,pack,st,ht,hash32

NAME='rds_r5_maintenance_halo'
OUT=ROOT.parents[1]/'anim/assets'
IDS=['maint_motes','flydo_charge_aura']
GAIN=1.7
RATE=24
# 2 s motes and 8/7 s aura -> 8 s exact shared cycle.
N=192

def main():
    source={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    entries=[source[k] for k in IDS]; images={}
    for e in entries:
        p=ROOT/e['file']; assert sha(p)==e['sha256']
        im=Image.open(p).convert('RGBA')
        assert im.size==(e['w']*e['frames'],e['h'])
        im.putalpha(im.getchannel('A').point([min(255,round(i*GAIN)) for i in range(256)]))
        images[e['id']]=im
    bank=generate_bank(NAME,entries,cal,OUT,images)
    names={k:NAME+'_'+k for k in IDS}
    a=bytearray(b'ANIM'+pack('IIII',5,N*2,N,1))
    a+=st('maintenance_loop')+pack('IfI',hash32(NAME),RATE,N)
    for t in range(N):
        a+=pack('4fI',0,-400,1200,800,2)
        for j,k in enumerate(sorted(IDS,key=lambda k:cal[k]['settings']['layer'],reverse=True)):
            c=cal[k]; x,y=c['anchors_px'][0]
            f=(t*c['settings']['fps']//RATE)%source[k]['frames']
            a+=pack('4I11f',hash32(names[k]),f,hash32('cell'),j,1,1,1,1,1,0,0,1,x-600,y-800,0)
    a+=pack('I',2)+ht([NAME,'cell',*names.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank.update(animations={'maintenance_loop':{'fps':RATE,'frames':N}},alpha_gain=GAIN,
        archive_sha256='88ea8609cc8bee01b425ba030e88f6f0ab99a8103a5b8509154ed6091aa91e57',
        note='R2 original strips, fixed Visual Lab anchors; independent native normal-alpha foreground, active technician only.')
    (ROOT/'maintenance_halo_manifest.json').write_text(json.dumps(bank,indent=2)+'\n')
    print(NAME,bank['atlas'],bank['frames'],'source frames;',N,'loop frames')
if __name__=='__main__':main()

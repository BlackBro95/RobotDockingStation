#!/usr/bin/env python3
"""Use the existing RDS blueprint for both native placement and construction.
No atlas, build, geometry, or completed animation changes.
Run after generate_construction_blueprint.py.
"""
import struct
from pathlib import Path
from generate_construction_blueprint import Reader,hash32,NAME,PLACE,BLUE
def main():
    path=Path(__file__).resolve().parents[1]/'anim/assets'/NAME/(NAME+'_anim.bytes')
    r=Reader(path.read_bytes())
    assert r.b[:4]==b'ANIM'
    ver,ne,nf,n=r.read('IIII');assert ver==5
    offsets={}
    for _ in range(n):
        name=r.s();root,fps,frames=r.read('IfI')
        for j in range(frames):
            *bounds,k=r.read('4fI')
            for l in range(k):
                offs=r.i;symbol,frame,*other=r.read('4I11f')
                if name in {'place','underconstruction'}:
                    assert frames==1 and k==1 and frame==0
                    offsets[name]=(offs,symbol)
    r.read('I');t=r.table()
    old,new=hash32(PLACE),hash32(BLUE)
    assert t[old]==PLACE and t[new]==BLUE
    assert set(offsets)=={'place','underconstruction'}
    assert offsets['underconstruction'][1]==new
    loc,key=offsets['place'];assert key==old
    out=r.b[:loc]+struct.pack('<I',new)+r.b[loc+4:]
    assert len(out)==len(r.b)
    path.write_bytes(out)
    print('PASS: place now uses existing blueprint; underconstruction already uses it. Only one symbol hash changed.')
if __name__=='__main__':main()

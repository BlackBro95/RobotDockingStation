#!/usr/bin/env python3
"""Independent structural reader for the game's BILD v10/ANIM v5 layouts."""
import struct, math
from pathlib import Path
from PIL import Image
BASE=Path(__file__).resolve().parents[1]/'anim/assets/rds_robot_dock'
class Reader:
    def __init__(self,p): self.b=p.read_bytes();self.i=0
    def read(self,fmt):
        v=struct.unpack_from('<'+fmt,self.b,self.i);self.i+=struct.calcsize('<'+fmt);return v
    def s(self):
        n,=self.read('I'); assert n<10000
        v=self.b[self.i:self.i+n].decode();self.i+=n;return v
    def hashes(self):
        n,=self.read('I'); res={}
        for _ in range(n):
            h,=self.read('I');s=self.s();assert h not in res;res[h]=s
        assert self.i==len(self.b)
        return res
b=Reader(BASE/'rds_robot_dock_build.bytes')
assert b.b[:4]==b'BILD';b.i=4
v,ns,nf=b.read('III');assert v==10 and ns>0; name=b.s()
syms={};bounds_by_symbol={};frames=0
for _ in range(ns):
    h,path,c,flags,k=b.read('IIIII');assert h not in syms and k>0
    fs=set()
    for j in range(k):
        source,duration,tex,*m=b.read('III8f');assert duration>0 and tex==0
        assert all(math.isfinite(x) for x in m) and m[2]>0 and m[3]>0
        assert 0<=m[4]<m[6]<=1 and 0<=m[5]<m[7]<=1
        fs.update(range(source,source+duration));frames+=1
        bounds_by_symbol[h]=m[:4]
    syms[h]=fs
assert frames==nf
bh=b.hashes();assert set(syms)<=set(bh)
assert "ui" in bh.values(), "Native UI symbol must be named ui"
ui_hash=next(h for h,n in bh.items() if n=="ui")
place_hash=next(h for h,n in bh.items() if n=="rds_robot_dock_place")
assert bounds_by_symbol[ui_hash][2:]==[272.0,163.0]
assert bounds_by_symbol[place_hash][2]>=700
print(f"Menu icon: {bounds_by_symbol[ui_hash][2:]} px; world placement: {bounds_by_symbol[place_hash][2:]} px.")
a=Reader(BASE/'rds_robot_dock_anim.bytes')
assert a.b[:4]==b'ANIM';a.i=4
v,ne,nf,na=a.read('IIII');assert v==5
names=set();elements=frames=maxelements=0
for _ in range(na):
    n=a.s();assert n not in names;names.add(n)
    root,fps,count=a.read('IfI');assert fps>0 and count>0
    for j in range(count):
        *bounds,k=a.read('4fI');assert all(math.isfinite(x) for x in bounds) and bounds[2]>0 and bounds[3]>0
        if n=="ui": assert bounds[2:]==list(bounds_by_symbol[ui_hash][2:])
        assert k>0;frames+=1;elements+=k;maxelements=max(maxelements,k)
        for l in range(k):
            h,f,layer,order,*m=a.read('4I11f');assert h in syms and f in syms[h]
            assert all(math.isfinite(x) for x in m)
            assert order==l
            assert m[1]==m[2]==m[3]
storedmax,=a.read('I'); assert storedmax==maxelements
ah=a.hashes();assert set(syms)<=set(ah)
assert (frames,elements)==(nf,ne)
assert {'off','ui','place','underconstruction','working_pre','working_loop','working_pst'}<=names
im=Image.open(BASE/'rds_robot_dock_0.png');im.verify()
print(f'Validated: {ns} symbols, {na} animations, {frames} frames, {elements} frame elements, {storedmax} max elements/frame, {len(bh)} build hashes.')
print('Animation names: '+', '.join(sorted(names)))

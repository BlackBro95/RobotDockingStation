#!/usr/bin/env python3
"""Independent comparison against the Beta9 dock bank."""
import argparse,struct
from pathlib import Path
from PIL import Image
N='rds_robot_dock'
def records(path,kind):
    data=(path/f'{N}_{kind}.bytes').read_bytes(); i=4
    def read(fmt):
        nonlocal i
        v=struct.unpack_from('<'+fmt,data,i);i+=struct.calcsize('<'+fmt);return v
    def string():
        nonlocal i
        n,=read('I');v=data[i:i+n].decode();i+=n;return v
    out={}
    if kind=='build':
        v,n,nf=read('III');assert v==10 and string()==N
        for _ in range(n):
            st=i;key,_,__,___,count=read('IIIII')
            for j in range(count): read('III8f')
            out[key]=data[st:i]
    else:
        v,ne,nf,n=read('IIII');assert v==5
        for _ in range(n):
            st=i;name=string();root,fps,count=read('IfI')
            for j in range(count):
                *_,k=read('4fI')
                for l in range(k):read('4I11f')
            out[name]=data[st:i]
        read('I')
    return out,data[i:]
def h(s):
    v=0
    for c in s.lower():v=(v*65599+ord(c))&0xffffffff
    return v
p=argparse.ArgumentParser();p.add_argument('base',type=Path);p.add_argument('--current',type=Path,default=Path(__file__).resolve().parents[1]/'anim/assets'/N);args=p.parse_args()
for kind,ui in [('build',h('ui')),('anim','ui')]:
    before,bt=records(args.base,kind); after,at=records(args.current,kind)
    assert bt==at and before.keys()==after.keys()
    assert before[ui]!=after[ui]
    assert all(before[k]==after[k] for k in before if k!=ui),kind
old=Image.open(args.base/f'{N}_0.png').convert('RGBA');new=Image.open(args.current/f'{N}_0.png').convert('RGBA')
assert old.size==new.size==(2048,2048)
x,y,w,he=4,1570,272,163
for r in [(0,0,2048,y),(0,y,x,y+he),(x+w,y,2048,y+he),(0,y+he,2048,2048)]:
    assert old.crop(r).tobytes()==new.crop(r).tobytes(),r
assert old.crop((x,y,x+w,y+he)).getchannel('A').getextrema()==(0,0)
assert new.crop((x,y,x+w,y+he)).getchannel('A').getextrema()==(0,255)
print('PASS: only the UI symbol and clip changed; original blueprint, all world clips and all other atlas pixels identical.')

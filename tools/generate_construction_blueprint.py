#!/usr/bin/env python3
"""Add only the RDS native underconstruction symbol, using original placement art.
Requires ImageMagick 7 (magick) when regenerating assets, not when compiling mod.
Run against the unpatched 112t dock bank or freshly regenerated dock bank.
"""
import struct, subprocess, tempfile, argparse
from pathlib import Path
from PIL import Image

NAME='rds_robot_dock'
BLUE=NAME+'_blueprint'
PLACE=NAME+'_place'
RECT=(1200,4,792,474)
def pack(fmt,*v): return struct.pack('<'+fmt,*v)
def hash32(s):
    h=0
    for c in s.lower(): h=(h*65599+ord(c))&0xffffffff
    return h
def st(s):
    s=s.encode();return pack('I',len(s))+s
def ht(t):
    return pack('I',len(t))+b''.join(pack('I',k)+st(v) for k,v in sorted(t.items(),key=lambda p:p[1]))
class Reader:
    def __init__(self,b): self.b=b;self.i=4
    def read(self,fmt):
        out=struct.unpack_from('<'+fmt,self.b,self.i);self.i+=struct.calcsize('<'+fmt);return out
    def s(self):
        n,=self.read('I');s=self.b[self.i:self.i+n].decode();self.i+=n;return s
    def table(self):
        n,=self.read('I');t={}
        for _ in range(n):
            key,=self.read('I');t[key]=self.s()
        assert self.i==len(self.b);return t
def im(*args): subprocess.run(['magick',*map(str,args)],check=True)
def main(bank):
    build=bank/(NAME+'_build.bytes');anim=bank/(NAME+'_anim.bytes');atlas=bank/(NAME+'_0.png')
    b=Reader(build.read_bytes());assert b.b[:4]==b'BILD'
    version,ns,nf=b.read('III');assert version==10 and b.s()==NAME
    placed=None;rects=[]
    aw,ah=Image.open(atlas).size;assert (aw,ah)==(2048,2048)
    for _ in range(ns):
        key,_,__,___,n=b.read('IIIII')
        for i in range(n):
            f,d,t,*q=b.read('III8f')
            assert t==0
            x,y,x1,y1=[round(a*s) for a,s in zip(q[4:],(aw,ah,aw,ah))]
            rects.append((x,y,x1,y1))
            if key==hash32(PLACE):
                assert n==1 and (f,d)==(0,1);placed=(q[:4],x,y,x1-x,y1-y)
    boff=b.i;bt=b.table();assert hash32(BLUE) not in bt and placed
    x,y,w,h=RECT
    for x0,y0,x1,y1 in rects:assert x>=x1+4 or x+w<=x0-4 or y>=y1+4 or y+h<=y0-4
    bbox,px,py,pw,ph=placed
    newkey=hash32(BLUE);bt[newkey]=BLUE
    sym=pack('IIIII',newkey,newkey,0,0,1)+pack('III8f',0,1,0,*bbox,x/aw,y/ah,(x+w)/aw,(y+h)/ah)
    newb=b.b[:4]+pack('III',version,ns+1,nf+1)+b.b[16:boff]+sym+ht(bt)
    a=Reader(anim.read_bytes());assert a.b[:4]==b'ANIM'
    av,ne,af,na=a.read('IIII');assert av==5
    target=None
    for _ in range(na):
        name=a.s();root,fps,n=a.read('IfI')
        for j in range(n):
            *bounds,k=a.read('4fI')
            for l in range(k):
                start=a.i;symbol,frame,*_=a.read('4I11f')
                if name=='underconstruction':
                    assert n==1 and k==1 and symbol==hash32(PLACE) and frame==0
                    target=start
    a.read('I');aoff=a.i;at=a.table();assert target is not None and newkey not in at
    at[newkey]=BLUE
    newa=a.b[:target]+pack('I',newkey)+a.b[target+4:aoff]+ht(at)
    # Native build state uses a white, alpha-only technical outline of the RDS itself.
    # ImageMagick performs an edge pass and silhouette extraction; no game assets copied.
    with tempfile.TemporaryDirectory() as t:
        t=Path(t);src=t/'place.png';lines=t/'lines.png';outer=t/'outer.png';mask=t/'mask.png';blue=t/'blue.png';out=t/'atlas.png'
        im(atlas,'-crop',f'{pw}x{ph}+{px}+{py}','+repage','-resize',f'{w}x{h}!',src)
        im(src,'-background','black','-alpha','remove','-colorspace','gray','-morphology','Edge','Disk:1.5','-level','10%,39%',lines)
        im(src,'-alpha','extract','-morphology','EdgeIn','Disk:1.5',outer)
        im(lines,outer,'-compose','Lighten','-composite',mask)
        im('-size',f'{w}x{h}','xc:white',mask,'-compose','CopyOpacity','-composite',f'PNG32:{blue}')
        im(atlas,blue,'-geometry',f'+{x}+{y}','-compose','Copy','-composite',f'PNG32:{out}')
        old=Image.open(atlas).convert('RGBA');new=Image.open(out).convert('RGBA')
        for r in rects: assert old.crop(r).tobytes()==new.crop(r).tobytes(),f'Existing texture changed {r}'
        assert new.crop((x,y,x+w,y+h)).tobytes()==Image.open(blue).convert('RGBA').tobytes()
        atlas.write_bytes(out.read_bytes())
        # Retain original-sized footprint preview for development documentation.
        preview=Path(__file__).resolve().parent/'art/dock_blueprint_preview.png'
        im(blue,'-resize',f'{pw}x{ph}!','-background','none','-gravity','northwest','-extent','1200x800-14-93',f'PNG32:{preview}')
    build.write_bytes(newb);anim.write_bytes(newa)
    print('Added blueprint symbol; original UVs and all previous pixels unchanged.')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--bank',type=Path,default=Path(__file__).resolve().parents[1]/'anim/assets'/NAME);args=p.parse_args();main(args.bank)

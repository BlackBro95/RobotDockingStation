#!/usr/bin/env python3
"""Patch only the UI icon of the current RDS bank. No world texture/clip changes.
Uses ImageMagick for technical crop/scale/atlas insertion, no redrawing.
Run once on Beta9 bank (or equivalent 208×124 icon with the same atlas layout).
"""
from pathlib import Path
import struct, subprocess, tempfile
from PIL import Image

BASE=Path(__file__).resolve().parents[1]/'anim/assets/rds_robot_dock'
N='rds_robot_dock'
def read(data,off,fmt):
    return struct.unpack_from('<'+fmt,data,off),off+struct.calcsize('<'+fmt)
def string(data,off):
    (n,),off=read(data,off,'I')
    return data[off:off+n].decode(),off+n
def h(s):
    v=0
    for c in s.lower():v=(v*65599+ord(c))&0xffffffff
    return v

build=BASE/(N+'_build.bytes'); anim=BASE/(N+'_anim.bytes'); atlas=BASE/(N+'_0.png')
oldb=build.read_bytes(); olda=anim.read_bytes(); b=bytearray(oldb); a=bytearray(olda)
assert b[:4]==b'BILD' and a[:4]==b'ANIM'
(v,ns,nf),i=read(b,4,'III'); assert v==10
name,i=string(b,i); assert name==N
aw,ah=Image.open(atlas).size; assert (aw,ah)==(2048,2048)
rects=[]; target=place=None
for _ in range(ns):
    (key,_,__,___,count),i=read(b,i,'IIIII')
    for j in range(count):
        offset=i
        (source,duration,tex,cx,cy,w,he,u,v,u1,v1),i=read(b,i,'III8f')
        assert tex==0
        rect=tuple(round(q*s) for q,s in zip((u,v,u1,v1),(aw,ah,aw,ah)))
        rects.append((key,rect))
        if key==h('ui'):
            assert (source,duration,cx,cy,w,he)==(0,1,0.,0.,208.,124.)
            target=offset
        if key==h(N+'_place'):
            place=rect
assert target is not None and place
px,py,px1,py1=place; pw,ph=px1-px,py1-py
w=272; he=round(w*ph/pw)
x,y=4,1570; dest=(x,y,x+w,y+he)
assert dest[2]<=aw and dest[3]<=ah
for key,(x0,y0,x1,y1) in rects:
    assert x>=x1+4 or x+w<=x0-4 or y>=y1+4 or y+he<=y0-4,(key,dest)
# Retain centered pivot. Change just size + UV of existing UI symbol.
struct.pack_into('<8f',b,target+12,0.,0.,w,he,x/aw,y/ah,(x+w)/aw,(y+he)/ah)
# Change only the ui animation frame bounding dimensions, not any elements.
(ver,ne,nf,na),i=read(a,4,'IIII'); assert ver==5
ui_frame=None
for _ in range(na):
    name,i=string(a,i)
    (root,fps,count),i=read(a,i,'IfI')
    for j in range(count):
        offset=i
        (cx,cy,fw,fh,k),i=read(a,i,'4fI')
        if name=='ui':
            assert count==1 and k==1 and (cx,cy,fw,fh)==(0.,0.,208.,124.)
            assert struct.unpack_from('<I',a,i)[0]==h('ui')
            ui_frame=offset
        i+=k*struct.calcsize('<4I11f')
assert ui_frame is not None
struct.pack_into('<2f',a,ui_frame+8,w,he)
assert oldb[:target+12]==b[:target+12] and oldb[target+44:]==b[target+44:]
assert olda[:ui_frame+8]==a[:ui_frame+8] and olda[ui_frame+16:]==a[ui_frame+16:]
# Resize the original compact full-color placement symbol (not white blueprint).
# The bank's original world pixel rectangles, including the old unused UI patch,
# remain bit-for-bit identical after writing a new UI region in unused space.
with tempfile.TemporaryDirectory() as tmp:
    t=Path(tmp); icon=t/'ui.png'; out=t/'atlas.png'
    def magick(*args):subprocess.run(['magick',*map(str,args)],check=True)
    magick(atlas,'-crop',f'{pw}x{ph}+{px}+{py}','+repage','-filter','Lanczos','-resize',f'{w}x{he}!',f'PNG32:{icon}')
    magick(atlas,icon,'-geometry',f'+{x}+{y}','-compose','Copy','-composite',f'PNG32:{out}')
    old=Image.open(atlas).convert('RGBA'); new=Image.open(out).convert('RGBA')
    assert old.size==new.size
    for _,r in rects: assert old.crop(r).tobytes()==new.crop(r).tobytes(),r
    for r in [(0,0,aw,y),(0,y,x,y+he),(x+w,y,aw,y+he),(0,y+he,aw,ah)]:
        assert old.crop(r).tobytes()==new.crop(r).tobytes(),r
    assert new.crop(dest).tobytes()==Image.open(icon).convert('RGBA').tobytes()
    atlas.write_bytes(out.read_bytes())
    build.write_bytes(b);anim.write_bytes(a)
print(f'PASS: UI only: 208×124 -> {w}×{he}; all previous atlas pixels and non-UI animation bytes unchanged.')

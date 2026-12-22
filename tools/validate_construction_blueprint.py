#!/usr/bin/env python3
"""Independently compare Alpha112t dock bank with the blueprint revision."""
import argparse,struct
from pathlib import Path
from PIL import Image,ImageChops
NAME='rds_robot_dock'
def h(s):
    v=0
    for c in s.lower():v=(v*65599+ord(c))&0xffffffff
    return v
def main(base,current,include_place=False):
    def read(p,kind):
        data=(p/(NAME+'_'+kind+'.bytes')).read_bytes()
        i=4
        def unpack(fmt):
            nonlocal i
            ret=struct.unpack_from('<'+fmt,data,i);i+=struct.calcsize('<'+fmt);return ret
        def string():
            nonlocal i
            n,=unpack('I');s=data[i:i+n].decode();i+=n;return s
        if kind=='build':
            v,n,nf=unpack('III');assert v==10 and string()==NAME
            records={}
            for _ in range(n):
                start=i;key,path,_,__,k=unpack('IIIII');frames=[unpack('III8f') for _ in range(k)]
                records[key]=(data[start:i],frames)
        else:
            v,ne,nf,n=unpack('IIII');assert v==5
            records={}
            for _ in range(n):
                start=i;name=string();root,fps,k=unpack('IfI')
                elems=[]
                for j in range(k):
                    bounds=unpack('4fI')
                    for l in range(bounds[-1]):elems.append(unpack('4I11f'))
                records[name]=(data[start:i],elems)
            unpack('I')
        return records
    b=read(base,'build');c=read(current,'build');key=h(NAME+'_blueprint');place=h(NAME+'_place')
    assert set(c)==set(b)|{key}
    assert all(c[k]==v for k,v in b.items())
    assert c[key][1][0][3:7]==b[place][1][0][3:7]
    a=read(base,'anim');n=read(current,'anim')
    assert set(a)==set(n)
    for k in a:
        if k not in ({'underconstruction','place'} if include_place else {'underconstruction'}):assert a[k]==n[k],k
        else:
            assert len(a[k][1])==len(n[k][1])==1
            assert a[k][1][0][0]==place and n[k][1][0][0]==key
            assert a[k][1][0][1:]==n[k][1][0][1:]
            assert a[k][0].replace(struct.pack('<I',place),struct.pack('<I',key),1)==n[k][0]
    old=Image.open(base/(NAME+'_0.png')).convert('RGBA')
    new=Image.open(current/(NAME+'_0.png')).convert('RGBA')
    assert old.size==new.size==(2048,2048)
    r=(1200,4,1992,478)
    for area in [(0,0,2048,4),(0,478,2048,2048),(0,4,1200,478),(1992,4,2048,478)]:
        assert old.crop(area).tobytes()==new.crop(area).tobytes()
    assert old.crop(r).getchannel('A').getextrema()==(0,0)
    im=new.crop(r);a=im.getchannel('A');assert a.getextrema()==(0,255)
    assert 0.03<sum(a.histogram()[1:])/(im.width*im.height)<0.7
    assert all(rgb[:3]==(255,255,255) for rgb in im.getdata() if rgb[3]>0)
    print('PASS: all original symbols, pixels, clips and transforms unchanged; only selected construction/placement clips reference a white translucent blueprint in unused atlas space.')
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('base',type=Path);p.add_argument('--current',type=Path,default=Path(__file__).resolve().parents[1]/'anim/assets'/NAME);p.add_argument('--include-place',action='store_true');a=p.parse_args();main(a.base,a.current,a.include_place)

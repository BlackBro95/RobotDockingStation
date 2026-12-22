#!/usr/bin/env python3
"""Read back binary files independently and compare every reconstructed frame to input."""
from pathlib import Path
import json, struct, math, hashlib
from PIL import Image
ROOT=Path(__file__).resolve().parent
class Reader:
    def __init__(self,p,magic):
        self.data=p.read_bytes();self.i=4;assert self.data[:4]==magic
    def read(self,fmt):
        v=struct.unpack_from('<'+fmt,self.data,self.i);self.i+=struct.calcsize('<'+fmt);return v
    def text(self):
        n,=self.read('I');assert 0<n<10000
        s=self.data[self.i:self.i+n].decode();self.i+=n;return s
    def table(self):
        n,=self.read('I');d={}
        for _ in range(n):
            k,=self.read('I');assert k not in d
            d[k]=self.text()
        assert self.i==len(self.data)
        return d
def h(s):
    n=0
    for c in s.lower():n=(65599*n+ord(c))%2**32
    return n
def main():
    m=json.loads((ROOT/'integration_manifest.json').read_text())
    source=json.loads((ROOT/'source_manifest.json').read_text())
    source={e['id']:e for e in source['effects']}
    assert hashlib.sha256((ROOT/'calibration.json').read_bytes()).hexdigest()==m['calibration_sha256']
    total=0;seen=set();animations=0
    for bank in m['banks']:
        name=bank['bank'];p=ROOT/'kanim_candidates'/name
        im=Image.open(p/(name+'_0.png')).convert('RGBA')
        aw,ah=im.size;assert [aw,ah]==bank['atlas']
        b=Reader(p/(name+'_build.bytes'),b'BILD')
        version,ns,nf=b.read('III');assert(version,ns,nf)==(10,len(bank['effects']),bank['frames']);assert b.text()==name
        expected={h(e['symbol']):e for e in bank['effects']};symbols={};rects=[]
        for _ in range(ns):
            k,path,_,__,count=b.read('IIIII');e=expected[k]
            assert k==path and k not in symbols and count==e['frames'] and e['id'] not in seen
            seen.add(e['id']);symbols[k]=list(range(count))
            orig=Image.open(ROOT/source[e['id']]['file']).convert('RGBA')
            w,height=e['dimensions'];px,py=e['pivot_px']
            for i in range(count):
                frame,duration,texture,*q=b.read('III8f')
                assert (frame,duration,texture)==(i,1,0)
                assert all(math.isclose(a,b,abs_tol=1e-5) for a,b in zip(q[:4],[w/2-px,height/2-py,w,height]))
                assert 0<=q[4]<q[6]<=1 and 0<=q[5]<q[7]<=1
                rect=tuple(round(n*dim) for n,dim in zip(q[4:],(aw,ah,aw,ah)))
                x,y,x1,y1=rect;assert (x1-x,y1-y)==(w,height)
                for ax,ay,bx,by in rects:assert x>=bx or x1<=ax or y>=by or y1<=ay
                rects.append(rect)
                assert im.crop(rect).tobytes()==orig.crop((i*w,0,(i+1)*w,height)).tobytes(),(e['id'],i)
                total+=1
        assert b.table()=={k:e['symbol'] for k,e in expected.items()}
        a=Reader(p/(name+'_anim.bytes'),b'ANIM')
        v,ne,nf,na=a.read('IIII');assert v==5 and na==bank['animations'] and ne==nf
        expected_clips={}
        for k,e in expected.items():
            fps=e['settings']['fps']
            for i,clip in enumerate(e['clips']):expected_clips[clip]=(k,1 if fps==0 else fps,[i] if fps==0 else list(range(e['frames'])),e)
        seen_clips=set();nframes=0
        for _ in range(na):
            clip=a.text();assert clip in expected_clips and clip not in seen_clips;seen_clips.add(clip)
            k,rate,frames,e=expected_clips[clip]
            root,fps,n=a.read('IfI');assert(root,fps,n)==(h(name),rate,len(frames))
            w,height=e['dimensions'];px,py=e['pivot_px']
            for frame in frames:
                *bounds,nel=a.read('4fI');assert all(math.isclose(a,b,abs_tol=1e-5) for a,b in zip(bounds,[w/2-px,height/2-py,w,height])) and nel==1
                sym,f,layer,order,*trans=a.read('4I11f')
                assert (sym,f,layer,order)==(k,frame,h('cell'),0)
                assert trans==[1,1,1,1,1,0,0,1,0,0,0]
                nframes+=1
        assert a.read('I')==(1,)
        assert a.table()=={h(s):s for s in [name,'cell',*(e['symbol'] for e in expected.values())]}
        assert nframes==nf==ne and seen_clips==set(expected_clips)
        animations+=na
        print(f'PASS {name}: {len(expected)} effects, {nframes} exact frames, {aw}x{ah}')
    assert len(seen)==m['total_effects']==49 and seen==set(source) and total==m['total_frames']
    print(f'PASS ALL: {len(seen)} effects / {total} pixel-exact frames / {animations} clips / {len(m["banks"])} banks')
if __name__=='__main__':main()

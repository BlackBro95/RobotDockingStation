#!/usr/bin/env python3
"""Independent BILD/ANIM reader and byte-exact frame check for pipe bank."""
from pathlib import Path
import json, math
from PIL import Image
from validate_effects import Reader,h
ROOT=Path(__file__).resolve().parent
NAME='rds_r4_pipes'
DIR=ROOT.parents[1]/'anim/assets'/NAME
def main():
    m=json.loads((ROOT/'pipes_manifest.json').read_text())
    source={e['id']:e for e in json.loads((ROOT/'source_manifest.json').read_text())['effects']}
    expected={h(e['symbol']):e for e in m['effects']}
    assert {e['id'] for e in expected.values()}=={'pipe_pulse_left','pipe_pulse_right'}
    atlas=Image.open(DIR/(NAME+'_0.png')).convert('RGBA')
    aw,ah=atlas.size;assert [aw,ah]==m['atlas']
    b=Reader(DIR/(NAME+'_build.bytes'),b'BILD')
    assert b.read('III')==(10,2,32) and b.text()==NAME
    seen=set();rects=[]
    for _ in range(2):
        k,path,_,__,count=b.read('IIIII');assert k==path and k not in seen and count==16
        seen.add(k);e=expected[k];w,hei=e['dimensions'];px,py=e['pivot_px']
        orig=Image.open(ROOT/source[e['id']]['file']).convert('RGBA')
        for i in range(count):
            f,d,t,*q=b.read('III8f');assert (f,d,t)==(i,1,0)
            assert all(math.isclose(x,y,abs_tol=1e-5) for x,y in zip(q[:4],[w/2-px,hei/2-py,w,hei]))
            assert 0<=q[4]<q[6]<=1 and 0<=q[5]<q[7]<=1
            x,y,x1,y1=[round(v*s) for v,s in zip(q[4:],(aw,ah,aw,ah))]
            assert (x1-x,y1-y)==(w,hei)
            for ax,ay,bx,by in rects:assert x>=bx or x1<=ax or y>=by or y1<=ay
            rects.append((x,y,x1,y1))
            assert atlas.crop((x,y,x1,y1)).tobytes()==orig.crop((i*w,0,(i+1)*w,hei)).tobytes()
    assert seen==set(expected)
    assert b.table()=={k:e['symbol'] for k,e in expected.items()}
    a=Reader(DIR/(NAME+'_anim.bytes'),b'ANIM')
    assert a.read('IIII')==(5,32,32,2)
    ids={e['id']:k for k,e in expected.items()}
    visited=set()
    for _ in range(2):
        eid=a.text();assert eid in ids and eid not in visited;visited.add(eid)
        k=ids[eid];e=expected[k];x,y=e['anchors_px'][0]
        assert (x,y)=={'pipe_pulse_left':(350,118),'pipe_pulse_right':(780,135)}[eid]
        assert a.read('IfI')==(h(NAME),12,16)
        for f in range(16):
            assert a.read('4fI')==(0,-400,1200,800,1)
            assert a.read('4I11f')==(k,f,h('cell'),0,1,1,1,1,1,0,0,1,x-600,y-800,0)
    assert visited==set(ids) and a.read('I')==(1,)
    assert a.table()=={h(s):s for s in [NAME,'cell',*(e['symbol'] for e in expected.values())]}
    print('PASS: 2 separate loops / 32 pixel-exact frames / 12 FPS / anchors fixed to R4 calibration.')
    print(f'Atlas {aw}x{ah}; {aw*ah*4/1048576:.1f} MiB theoretical RGBA, not measured memory.')
if __name__=='__main__':main()

#!/usr/bin/env python3
"""Worklight: verify every source pixel, native clips, startup-only flicker and positions."""
from pathlib import Path
import json, math
from PIL import Image
from validate_effects import Reader,h
ROOT=Path(__file__).resolve().parent
NAME='rds_r4_worklight';DIR=ROOT.parents[1]/'anim/assets'/NAME
def main():
    m=json.loads((ROOT/'worklight_manifest.json').read_text())
    source={e['id']:e for e in json.loads((ROOT/'source_manifest.json').read_text())['effects']}
    expected={h(e['symbol']):e for e in m['effects']}
    ids={e['id']:k for k,e in expected.items()}
    anchors={'work_lamp':(558,309),'work_lamp_glow':(558,312),'work_bench_glow':(646,622),'lamp_dust':(558,309),'work_lamp_flicker':(558,309)}
    assert set(ids)==set(anchors)
    atlas=Image.open(DIR/(NAME+'_0.png')).convert('RGBA')
    aw,ah=atlas.size;assert [aw,ah]==m['atlas']
    b=Reader(DIR/(NAME+'_build.bytes'),b'BILD')
    assert b.read('III')==(10,5,72) and b.text()==NAME
    seen=set();rects=[]
    for _ in range(5):
        k,path,_,__,count=b.read('IIIII');assert k==path and k not in seen
        seen.add(k);e=expected[k];w,hei=e['dimensions'];px,py=e['pivot_px']
        assert count==e['frames']
        orig=Image.open(ROOT/source[e['id']]['file']).convert('RGBA')
        for i in range(count):
            f,d,t,*q=b.read('III8f');assert(f,d,t)==(i,1,0)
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
    assert a.read('IIII')==(5,276,60,2)
    base=['lamp_dust','work_bench_glow','work_lamp_glow','work_lamp']
    clips={'work_start':(36,60,['lamp_dust','work_lamp_flicker',*base[1:]],0),
           'work_loop':(24,12,base,7)}
    visited=set();count=0
    for _ in range(2):
        clip=a.text();assert clip in clips and clip not in visited;visited.add(clip)
        n,rate,order,phase=clips[clip]
        assert a.read('IfI')==(h(NAME),rate,n)
        for tick in range(n):
            assert a.read('4fI')==(0,-400,1200,800,len(order))
            for j,eid in enumerate(order):
                k=ids[eid];e=expected[k];x,y=anchors[eid];assert [x,y]==e['anchors_px'][0]
                f=(tick*e['settings']['fps']//rate+phase)%e['frames']
                assert a.read('4I11f')==(k,f,h('cell'),j,1,1,1,1,1,0,0,1,x-600,y-800,0)
                count+=1
    assert visited==set(clips) and count==276 and a.read('I')==(5,)
    assert a.table()=={h(s):s for s in [NAME,'cell',*(e['symbol'] for e in expected.values())]}
    print('PASS: 5 effects / 72 pixel-exact source frames / 60 composed frames / 276 elements.')
    print('PASS: startup only flicker 0.6 s at 60 FPS; ongoing loop 2 s at 12 FPS, calibrated anchors.')
    print(f'Atlas {aw}x{ah}; {aw*ah*4/1048576:.1f} MiB theoretical RGBA, not measured memory.')
if __name__=='__main__':main()

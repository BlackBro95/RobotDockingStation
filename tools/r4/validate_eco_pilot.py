#!/usr/bin/env python3
"""Read Alpha112k target bank, compare every RGBA frame and all composed transforms."""
import json, math
from pathlib import Path
from PIL import Image
from validate_effects import Reader, h
ROOT=Path(__file__).resolve().parent
NAME='rds_r4_eco_pilot'
DIR=ROOT.parents[1]/'anim/assets'/NAME
def main():
    m=json.loads((ROOT/'eco_pilot_manifest.json').read_text())
    source={e['id']:e for e in json.loads((ROOT/'source_manifest.json').read_text())['effects']}
    expected={h(e['symbol']):e for e in m['effects']}
    assert set(e['id'] for e in expected.values())=={'eco_pad_glow','eco_work_lamp_green','eco_ring_pulse'}
    im=Image.open(DIR/(NAME+'_0.png')).convert('RGBA')
    aw,ah=im.size;assert [aw,ah]==m['atlas']
    b=Reader(DIR/(NAME+'_build.bytes'),b'BILD')
    assert b.read('III')==(10,3,40);assert b.text()==NAME
    seen=set();rects=[]
    for _ in range(3):
        k,path,_,__,count=b.read('IIIII');assert k==path and k not in seen;seen.add(k)
        e=expected[k];w,hei=e['dimensions'];px,py=e['pivot_px'];assert count==e['frames']
        orig=Image.open(ROOT/source[e['id']]['file']).convert('RGBA')
        for i in range(count):
            f,d,t,*q=b.read('III8f');assert (f,d,t)==(i,1,0)
            assert all(math.isclose(x,y,abs_tol=1e-5) for x,y in zip(q[:4],[w/2-px,hei/2-py,w,hei]))
            assert 0<=q[4]<q[6]<=1 and 0<=q[5]<q[7]<=1
            x,y,x1,y1=[round(v*s) for v,s in zip(q[4:],(aw,ah,aw,ah))]
            assert (x1-x,y1-y)==(w,hei)
            for ax,ay,bx,by in rects:assert x>=bx or x1<=ax or y>=by or y1<=ay
            rects.append((x,y,x1,y1))
            assert im.crop((x,y,x1,y1)).tobytes()==orig.crop((i*w,0,(i+1)*w,hei)).tobytes()
    assert seen==set(expected)
    assert b.table()=={k:e['symbol'] for k,e in expected.items()}
    a=Reader(DIR/(NAME+'_anim.bytes'),b'ANIM')
    assert a.read('IIII')==(5,1008,360,2)
    ids={e['id']:k for k,e in expected.items()}
    loops={'parked_loop':(72,['eco_work_lamp_green','eco_pad_glow']),
        'charging_loop':(288,['eco_ring_pulse','eco_work_lamp_green','eco_pad_glow'])}
    visited=set();elements=0
    for _ in range(2):
        name=a.text();assert name in loops and name not in visited;visited.add(name)
        n,order=loops[name];assert a.read('IfI')==(h(NAME),24,n)
        for tick in range(n):
            assert a.read('4fI')==(0,-400,1200,800,len(order))
            for j,eid in enumerate(order):
                k=ids[eid];e=expected[k];x,y=e['anchors_px'][0]
                f=(tick*e['settings']['fps']//24)%e['frames']
                assert a.read('4I11f')==(k,f,h('cell'),j,1,1,1,1,1,0,0,1,x-600,y-800,0)
                elements+=1
        # Both loops align every participating source animation at the wrap.
        for eid in order:
            e=expected[ids[eid]];assert (n*e['settings']['fps'])%(24*e['frames'])==0
    assert visited==set(loops) and elements==1008 and a.read('I')==(3,)
    assert a.table()=={h(s):s for s in [NAME,'cell',*(e['symbol'] for e in expected.values())]}
    print('PASS: 3 effects / 40 exact RGBA source frames / 360 composed frames / 1008 elements.')
    print('PASS: FX anchor, layer order, 8/12 FPS source sampling, 24 FPS loops, no ring in parked_loop.')
    print(f'Atlas {aw}x{ah}; {aw*ah*4/1048576:.1f} MiB theoretical RGBA, not measured ONI memory.')
if __name__=='__main__':main()

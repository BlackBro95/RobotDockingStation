#!/usr/bin/env python3
"""Console: pixel-exact native bank and phase-map validation."""
from pathlib import Path
import json, math
from PIL import Image
from validate_effects import Reader,h
ROOT=Path(__file__).resolve().parent
NAME='rds_r4_console';DIR=ROOT.parents[1]/'anim/assets'/NAME
def main():
    m=json.loads((ROOT/'console_manifest.json').read_text())
    source={e['id']:e for e in json.loads((ROOT/'source_manifest.json').read_text())['effects']}
    expected={h(e['symbol']):e for e in m['effects']}
    ids={e['id']:k for k,e in expected.items()}
    anchors={'diagnostic_scan':[(1029,469)],'diagnostic_blips':[(1029,469)],
             'main_control':[(884,609),(932,609)],'main_control_touch':[(884,609),(932,609)],
             'palm_touch':[(1047,587)],'button_ack':[(1124,609)],
             'status_led':[(1113,555),(1128,555),(1143,555)],'led_blink_green':[(1113,555)],
             'led_blink_amber':[(1128,555)],'bay_status':[(490,696),(650,696),(806,696)],
             'beacon_work':[(1048,118)],'beacon_beam':[(1048,118)]}
    assert set(ids)==set(anchors)
    for eid,points in anchors.items():
        assert expected[ids[eid]]['anchors_px']==[list(p) for p in points]
    atlas=Image.open(DIR/(NAME+'_0.png')).convert('RGBA')
    aw,ah=atlas.size;assert [aw,ah]==m['atlas']
    b=Reader(DIR/(NAME+'_build.bytes'),b'BILD')
    assert b.read('III')==(10,12,127) and b.text()==NAME
    seen=set();rects=[]
    for _ in range(12):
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
    assert a.read('IIII')==(5,3250,577,3)
    def sample(eid,t,anchor=0):
        e=expected[ids[eid]]
        return eid,(t*e['settings']['fps']//60)%e['frames'],anchor,1
    def elements(clip,t):
        if clip=='console_idle':
            return [('status_led',0,0,1),sample('led_blink_green',t)]
        if clip=='console_work':
            return [('status_led',1,1,1),sample('led_blink_amber',t),
                    sample('diagnostic_scan',t),sample('diagnostic_blips',t),
                    sample('main_control',t),sample('main_control',t,1),
                    *[sample('bay_status',t,j) for j in range(3)],
                    sample('beacon_work',t),sample('beacon_beam',t)]
        # Independent expected contact intervals, with blank index zero.
        contacts=[]
        if t:
            phase=(t-1)/96
            for eid,start,end in [('main_control_touch',.04,.30),
                ('button_ack',.59-.600/3.9335,.73-.600/3.9335),
                ('palm_touch',.78-1.133/3.9335,.93-1.133/3.9335)]:
                if start<=phase<end:
                    n=expected[ids[eid]]['frames']
                    f=min(n-1,int((phase-start)/(end-start)*n))
                    contacts.extend((eid,f,j,1) for j in range(len(anchors[eid])))
        return contacts or [('status_led',0,0,0)]
    clips={'console_idle':(240,60),'console_work':(240,60),'gesture_map':(97,24)}
    visited=set();count=0;overlap=[];contact_maps={i:[] for i in ('main_control_touch','button_ack','palm_touch')}
    for _ in range(3):
        clip=a.text();assert clip in clips and clip not in visited;visited.add(clip)
        n,rate=clips[clip]
        assert a.read('IfI')==(h(NAME),rate,n)
        for tick in range(n):
            e=elements(clip,tick)
            if clip=='gesture_map':
                for eid in set(item[0] for item in e):
                    if eid in contact_maps:contact_maps[eid].append(tick)
                if {'button_ack','palm_touch'} <= {item[0] for item in e}:overlap.append(tick)
            order=list(reversed(sorted(e,key=lambda item:expected[ids[item[0]]]['settings']['layer'])))
            assert a.read('4fI')==(0,-400,1200,800,len(order))
            for j,(eid,f,anchor,alpha) in enumerate(order):
                x,y=anchors[eid][anchor]
                assert a.read('4I11f')==(ids[eid],f,h('cell'),j,alpha,1,1,1,1,0,0,1,x-600,y-800,0)
                count+=1
    assert visited==set(clips) and count==3250 and a.read('I')==(11,)
    assert a.table()=={h(s):s for s in [NAME,'cell',*(e['symbol'] for e in expected.values())]}
    assert contact_maps=={'main_control_touch':list(range(5,30)), 'button_ack':list(range(43,57)), 'palm_touch':list(range(49,63))}
    assert overlap==list(range(49,57))
    for item in m['gesture_windows']:
        assert math.ceil(item['start']*96)+1==contact_maps[item['id']][0]
        assert math.ceil(item['end']*96)==contact_maps[item['id']][-1]
    print('PASS: simultaneous finger/palm composition on map indices 49–56 (8 frames), independent source sampling.')
    print('PASS: 12 effects / 127 pixel-exact source frames / 577 composed frames / 3250 elements.')
    print('PASS: state loops, anchors and phase windows; transparent index zero. Calibrated by video; actual ONI alignment pending.')
    print(f'Atlas {aw}x{ah}; {aw*ah*4/1048576:.1f} MiB theoretical RGBA, not measured memory.')
if __name__=='__main__':main()

#!/usr/bin/env python3
"""Console state loops and frame-driven provisional gesture map, R4 anchors."""
import json
from PIL import Image
from generate_effects import ROOT, generate_bank, load, sha, pack, st, ht, hash32
NAME='rds_r4_console'
IDS=['diagnostic_scan','diagnostic_blips','main_control','main_control_touch','palm_touch','button_ack','status_led','led_blink_green','led_blink_amber','bay_status','beacon_work','beacon_beam']
OUT=ROOT.parents[1]/'anim/assets'
# Measured by Douglas in video: two complete finger-to-finger cycles.
# Shift just the calibrated contact channels; retain all source frames and durations.
PERIOD=(12.667-4.800)/2
FINGER_ADVANCE=5.400-4.800
PALM_ADVANCE=6.233-5.100
WINDOWS=[('main_control_touch',.04,.30),
         ('button_ack',.59-FINGER_ADVANCE/PERIOD,.73-FINGER_ADVANCE/PERIOD),
         ('palm_touch',.78-PALM_ADVANCE/PERIOD,.93-PALM_ADVANCE/PERIOD)]
GESTURE_FRAMES=96
def main():
    source={e['id']:e for e in load(ROOT/'source_manifest.json')['effects']}
    cal={e['id']:e for e in load(ROOT/'calibration.json')['effects']}
    entries=[source[i] for i in IDS];images={}
    for e in entries:
        f=ROOT/e['file'];assert sha(f)==e['sha256']
        im=Image.open(f).convert('RGBA')
        assert im.size==(e['frames']*e['w'],e['h'])
        images[e['id']]=im
    bank=generate_bank(NAME,entries,cal,OUT,images)
    names={i:NAME+'_'+i for i in IDS}
    def elem(eid,frame,anchor=0,alpha=1):
        x,y=cal[eid]['anchors_px'][anchor]
        return (eid,frame,x-600,y-800,alpha)
    def sample(eid,t,rate,anchor=0):
        c=cal[eid]
        return elem(eid,(t*c['settings']['fps']//rate)%c['frames'],anchor)
    # alpha-zero placeholder required for a valid native frame. It is not a visible effect.
    blank=[elem('status_led',0,0,0)]
    idle=[];work=[];touch=[]
    for t in range(240): # 4 s at 60 FPS; all source periods close on loop
        idle.append([elem('status_led',0,0), sample('led_blink_green',t,60)])
        work.append([elem('status_led',1,1),sample('led_blink_amber',t,60),
          sample('diagnostic_scan',t,60),sample('diagnostic_blips',t,60),
          sample('main_control',t,60,0),sample('main_control',t,60,1),
          *[sample('bay_status',t,60,i) for i in range(3)],
          sample('beacon_work',t,60),sample('beacon_beam',t,60)])
    # index 0 deliberately blank for pre/post/fallback. Index 1..96 map phase 0..1.
    touch.append(blank)
    for i in range(GESTURE_FRAMES):
        phase=i/GESTURE_FRAMES;es=[]
        for eid,start,end in WINDOWS:
            if start<=phase<end:
                f=min(cal[eid]['frames']-1,int((phase-start)/(end-start)*cal[eid]['frames']))
                es.extend(elem(eid,f,j) for j in range(len(cal[eid]['anchors_px'])))
        touch.append(es or blank)
    clips=[('console_idle',60,idle),('console_work',60,work),('gesture_map',24,touch)]
    nf=sum(len(frames) for _,_,frames in clips);ne=sum(len(es) for _,_,frames in clips for es in frames)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    for name,rate,frames in clips:
        a+=st(name)+pack('IfI',hash32(NAME),rate,len(frames))
        for es in frames:
            a+=pack('4fI',0,-400,1200,800,len(es))
            # Source layer order; preserve stable order for same-layer overlay.
            order=list(reversed(sorted(es,key=lambda e:cal[e[0]]['settings']['layer'])))
            for j,(eid,f,x,y,alpha) in enumerate(order):
                a+=pack('4I11f',hash32(names[eid]),f,hash32('cell'),j,alpha,1,1,1,1,0,0,1,x,y,0)
    maxelem=max(len(es) for _,_,frames in clips for es in frames)
    a+=pack('I',maxelem)+ht([NAME,'cell',*names.values()])
    (OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank.update(animations=[{'name':c,'fps':rate,'frames':len(frames)} for c,rate,frames in clips],
      gesture_windows=[{'id':i,'start':s,'end':e} for i,s,e in WINDOWS],
      gesture_phase_frames=GESTURE_FRAMES,gesture_calibration={'period_s':PERIOD,'finger_advance_s':FINGER_ADVANCE,'palm_advance_s':PALM_ADVANCE,'finger_contacts_s':[4.800,8.700,12.667],'palm_contact_s':5.100,'palm_growth_s':6.233,'palm_off_s':6.567,'overlap':'independent composition in same gesture_map'},canvas=[1200,800],origin_px=[600,800],
      runtime_material='inherit_dock_normal_alpha',
      note='Idle powered green; authorized maintenance amber, radar, controls, bay indicators and beacon. Gesture phase calibrated from user video in fix1, not measured native contact indices; only advanced-crafting working_loop. Off unpowered. Red/alert reserved.')
    (ROOT/'console_manifest.json').write_text(json.dumps(bank,indent=2,ensure_ascii=False)+'\n')
    print(f'{NAME}: {bank["atlas"]}, {bank["frames"]} source frames, {nf} clip frames, {ne} elements')
if __name__=='__main__':main()

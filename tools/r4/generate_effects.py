#!/usr/bin/env python3
"""R4 preparation: standalone effect KAnim candidates, not installed in anim/assets."""
from pathlib import Path
from collections import defaultdict
import hashlib, json, struct, math
from PIL import Image

ROOT=Path(__file__).resolve().parent
PADDING=2
MAX_SIZE=2048
def load(path): return json.loads(path.read_text())
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest()
def pack(fmt,*v): return struct.pack('<'+fmt,*v)
def st(s):
    b=s.encode('utf-8')
    return pack('I',len(b))+b
def hash32(s):
    h=0
    for c in s.lower(): h=(h*65599+ord(c))&0xffffffff
    return h
def ht(names):
    names=sorted(set(names))
    assert len(set(map(hash32,names)))==len(names), 'Hash collision'
    return pack('I',len(names))+b''.join(pack('I',hash32(n))+st(n) for n in names)
def layout(entries,aw,ah):
    # Pack full untrimmed frames so transparent borders and pivot stay exact.
    rects=sorted(((e['id'],i,e['w'],e['h']) for e in entries for i in range(e['frames'])),key=lambda r:(-r[3],-r[2],r[0],r[1]))
    x=y=PADDING; row=0; out={}
    for eid,i,w,h in rects:
        if x+w+PADDING>aw: x=PADDING;y+=row+2*PADDING;row=0
        if x+w+PADDING>aw or y+h+PADDING>ah:return None
        out[eid,i]=(x,y,w,h)
        x+=w+2*PADDING;row=max(row,h)
    return out
def best_layout(entries):
    opts=sorted(((w*h,max(w,h),w,h) for w in (128,256,512,1024,2048) for h in (128,256,512,1024,2048)))
    for _,__,w,h in opts:
        rects=layout(entries,w,h)
        if rects is not None:return w,h,rects
    raise ValueError("Atlas overflow")
def split(entries):
    pages=[];curr=[]
    for e in sorted(entries,key=lambda q:(-q['w']*q['h']*q['frames'],q['id'])):
        if curr and layout(curr+[e],MAX_SIZE,MAX_SIZE) is None:
            pages.append(curr);curr=[]
        assert layout([e],MAX_SIZE,MAX_SIZE) is not None
        curr.append(e)
    if curr:pages.append(curr)
    return pages
def generate_bank(name,entries,cal,out,images):
    aw,ah,rects=best_layout(entries)
    atlas=Image.new('RGBA',(aw,ah)); directory=out/name;directory.mkdir(parents=True,exist_ok=True)
    for e in entries:
        for i in range(e['frames']):
            x,y,w,h=rects[e['id'],i]
            atlas.paste(images[e['id']].crop((i*w,0,(i+1)*w,h)),(x,y))
    atlas.save(directory/(name+'_0.png'))
    nframes=sum(e['frames'] for e in entries)
    names={e['id']:name+'_'+e['id'] for e in entries}
    b=bytearray(b'BILD'+pack('III',10,len(entries),nframes)+st(name))
    clips=[];metadata=[]
    for e in entries:
        eid=e['id'];hsh=hash32(names[eid]);w,h=e['w'],e['h'];px,py=e['pivot']
        bbox=(w/2-px,h/2-py,w,h)
        b+=pack('IIIII',hsh,hsh,0,0,e['frames'])
        for i in range(e['frames']):
            x,y,_,_=rects[eid,i]
            b+=pack('III8f',i,1,0,*bbox,x/aw,y/ah,(x+w)/aw,(y+h)/ah)
        c=cal[eid];fps=c['settings']['fps'];static=fps==0
        # FPS=0 is a state-selected sprite, not a timed animation.
        if static:
            for i in range(e['frames']):clips.append((f'{eid}_{i}',1,[i],hsh,bbox))
        else:clips.append((eid,fps,list(range(e['frames'])),hsh,bbox))
        metadata.append(dict(id=eid,bank=name,kanim=name+'_kanim',symbol=names[eid],
            clips=[f'{eid}_{i}' for i in range(e['frames'])] if static else [eid],
            source=e['source'],group=e['group'],dimensions=[w,h],frames=e['frames'],
            pivot_px=e['pivot'],anchors_px=c['anchors_px'],
            anchors_dock_px=[[x-600,y-800] for x,y in c['anchors_px']],
            settings=c['settings'],mode_original=e['mode'],
            dynamic_preview=e['dynamic'],note=e['note'],
            runtime_blend_required=c['settings']['blend']!='source-over',
            recalc_anchor_on_runtime=e['dynamic']))
    b+=ht(names.values());(directory/(name+'_build.bytes')).write_bytes(b)
    count=sum(len(frames) for _,_,frames,_,_ in clips)
    a=bytearray(b'ANIM'+pack('IIII',5,count,count,len(clips)))
    for clip,fps,frames,hsh,bbox in clips:
        a+=st(clip)+pack('IfI',hash32(name),fps,len(frames))
        for i in frames:
            a+=pack('4fI',*bbox,1)+pack('4I11f',hsh,i,hash32('cell'),0,1,1,1,1,1,0,0,1,0,0,0)
    a+=pack('I',1)+ht([name,'cell',*names.values()])
    (directory/(name+'_anim.bytes')).write_bytes(a)
    return dict(bank=name,atlas=[aw,ah],frames=nframes,animations=len(clips),effects=metadata)
def main():
    source=load(ROOT/'source_manifest.json')
    calibration=load(ROOT/'calibration.json')
    assert calibration['base']=='Alpha112j' and calibration['canvas']==[1200,800] and calibration['tile_px']==200
    effects=source['effects'];cal={e['id']:e for e in calibration['effects']}
    assert len(effects)==len(cal)==49 and set(cal)=={e['id'] for e in effects}
    images={};groups=defaultdict(list)
    for e in effects:
        p=ROOT/e['file'];assert sha(p)==e['sha256']
        im=Image.open(p).convert('RGBA')
        assert im.size==(e['w']*e['frames'],e['h'])
        c=cal[e['id']]
        assert c['dimensions']==[e['w'],e['h']] and c['frames']==e['frames'] and c['pivot_px']==e['pivot']
        if c['settings']['scale']!=1 or c['settings']['opacity']!=1:
            raise ValueError(f"Runtime scale/opacity needed for {e['id']}")
        images[e['id']]=im;groups[e['group']].append(e)
    banks=[]
    for group,entries in sorted(groups.items()):
        for i,page in enumerate(split(entries),1):
            name=f'rds_r4_{group}_{i:02d}'
            banks.append(generate_bank(name,page,cal,ROOT/'kanim_candidates',images))
    manifest=dict(schema='rds-r4-asset-prep/1',stage='offline_candidate',base='Alpha112j',
        calibration_sha256=sha(ROOT/'calibration.json'),canvas=[1200,800],origin_px=[600,800],tile_px=200,
        runtime_status='not installed or registered',excluded_auto=['eco_overhead_lamp','tank_indicator'],
        flydo=calibration['flydo'],arm=calibration['arm'],arm_presets=calibration['arm_presets'],
        states=calibration['states'],banks=banks,
        total_frames=sum(b['frames'] for b in banks),total_effects=sum(len(b['effects']) for b in banks),
        atlas_rgba_bytes=sum(math.prod(b['atlas'])*4 for b in banks))
    (ROOT/'integration_manifest.json').write_text(json.dumps(manifest,indent=2,ensure_ascii=False)+'\n')
    print(f"{len(banks)} banks, {manifest['total_effects']} effects, {manifest['total_frames']} source frames, {manifest['atlas_rgba_bytes']/1048576:.2f} MiB raw RGBA")
if __name__=='__main__':main()

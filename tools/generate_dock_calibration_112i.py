import struct,argparse
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import math
from pathlib import Path
p=Path(__file__).resolve().parent/'art/dock_parts.png'
sheet=Image.open(p)
base=sheet.crop((175,0,1360,725))
# Use original sprite parts as independent animation layers, mapping the joint pivots.
def piece(box,pivot,tip=None):
    return sheet.crop(box),(pivot[0]-box[0],pivot[1]-box[1]), None if tip is None else (tip[0]-pivot[0],tip[1]-pivot[1])
mount=piece((38,820,230,955),(134,837),(134,917))
upper=piece((256,820,462,980),(291,841),(412,929))
lower=piece((492,839,675,967),(627,890),(526,934))
tool=piece((709,820,817,971),(790,840),(751,952))
lever=piece((855,785,970,984),(882,950))
monitor=piece((977,814,1209,983),(1092,899))
eco=piece((1234,872,1372,939),(1303,906))
lamp=piece((1408,840,1503,942),(1456,890))
# The R3 console is pre-composed art from the approved static prototype.
# Technical crop assembled independently: no native game art distributed.
console_patch=Image.open(Path(__file__).resolve().parent/'art/console_r3_patch.png').convert('RGBA')
CONSOLE_RECT=(925,340,1200,733)
assert console_patch.size==(CONSOLE_RECT[2]-CONSOLE_RECT[0],CONSOLE_RECT[3]-CONSOLE_RECT[1])
FOOTPRINT_W,H=1200,800
W=FOOTPRINT_W  # translated calibration grid fits within the existing 6x4 canvas
ORIGIN=(600,800)
NAME='rds_robot_dock'
SHIFT=(-167,81)
parts={}
def register(n,img,pivot):
    img=img.copy()
    img.putalpha(img.getchannel('A').point(lambda v:0 if v<25 else v))
    x0,y0,x1,y1=img.getbbox()
    parts[n]=(img.crop((x0,y0,x1,y1)),((x0+x1)/2-pivot[0],(y0+y1)/2-pivot[1],x1-x0,y1-y0))
body=Image.new('RGBA',sheet.size)
body.alpha_composite(base,(175,0))
# Replace only the right-hand console in world canvas coordinates.
# Clear the old console/lever mount before applying the transparent replacement.
x0,y0,x1,y1=CONSOLE_RECT
box=(x0-SHIFT[0],y0-SHIFT[1],x1-SHIFT[0],y1-SHIFT[1])
body.paste((0,0,0,0),box)
body.alpha_composite(console_patch,(box[0],box[1]))
register('body',body,(ORIGIN[0]-SHIFT[0],ORIGIN[1]-SHIFT[1]))
for n,p in [('mount',mount),('upper',upper),('lower',lower),('tool',tool),('lever',lever),('monitor',monitor),('eco',eco),('beacon',lamp)]:
    register(n,p[0],p[1])
# Original UI and placement art are saved before the diagnostic overlay is applied.
# This overlay is deliberately flat, opaque and unanimated for easy frame reading.
CAL_RECT=(850,515,1158,704)  # Alpha.112h rectangle shifted exactly -200 px (one reference cell)
def calibration_panel():
    x0,y0,x1,y1=CAL_RECT
    w,h=x1-x0,y1-y0
    im=Image.new('RGBA',(w,h),(0,0,0,0))
    d=ImageDraw.Draw(im)
    d.rounded_rectangle((0,0,w-1,h-1),radius=7,fill='#232f2c',outline='#302e27',width=4)
    d.rounded_rectangle((4,4,w-5,h-5),radius=4,outline='#d8ca9c',width=3)
    font=ImageFont.load_default(size=23)
    left,top,right,bottom=10,10,w-10,h-10
    row_colors=('#516d50','#3e6970','#666a40')
    for row in range(3):
        ya=top+(bottom-top)*row//3
        yb=top+(bottom-top)*(row+1)//3
        for col in range(6):
            xa=left+(right-left)*col//6
            xb=left+(right-left)*(col+1)//6
            d.rectangle((xa,ya,xb-1,yb-1), fill=row_colors[row],outline='#d4e7cc',width=2)
            d.text(((xa+xb)/2,(ya+yb)/2),f"{'ABC'[row]}{col+1}",font=font,anchor='mm',fill='#ffffff',stroke_width=1,stroke_fill='#182824')
    return im

def elem(n,x=0,y=0,a=0,scale=1):
    c,s=math.cos(math.radians(a))*scale,math.sin(math.radians(a))*scale
    return n,(c,s,-s,c,x,y)
def joint(n,part,pos,angle,scale):
    x,y=pos
    es=elem(n,x+SHIFT[0]-ORIGIN[0],y+SHIFT[1]-ORIGIN[1],angle,scale)
    tip=part[2]
    if tip is None:return es,pos
    c,s=math.cos(math.radians(angle))*scale,math.sin(math.radians(angle))*scale
    return es,(x+c*tip[0]-s*tip[1],y+s*tip[0]+c*tip[1])
def pose(active=0,work=0,pull=0,service=False):
    es=[elem('body')]
    e,j=joint('mount',mount,(834,219),0,.68);es.append(e)
    e,j=joint('upper',upper,j,-10+active*17+work*17,.75);es.append(e)
    e,j=joint('lower',lower,j,1-active*12+work*18,.75);es.append(e)
    e,j=joint('tool',tool,j,-6+active*13-work*14,.72);es.append(e)
    if service:
        e,_=joint('monitor',monitor,(1191,386),0,.78);es.append(e)
        e,_=joint('beacon',lamp,(1215,49),0,.74);es.append(e)
    e,_=joint('eco',eco,(390,274),0,.70);es.append(e)
    return es
def render(es):
    im=Image.new('RGBA',(W,H))
    for n,m in es:
        img,(cx,cy,w,h)=parts[n]; c,s,ns,c2,tx,ty=m
        ox=ORIGIN[0]+tx+c*(cx-w/2)+ns*(cy-h/2)
        oy=ORIGIN[1]+ty+s*(cx-w/2)+c2*(cy-h/2)
        det=c*c2-s*ns
        a,b,d,e=c2/det,-ns/det,-s/det,c/det
        layer=img.transform((W,H),Image.Transform.AFFINE,(a,b,-a*ox-b*oy,d,e,-d*ox-e*oy),resample=Image.Resampling.BICUBIC)
        im.alpha_composite(layer)
    return im
def smooth(x):
    x=max(0,min(1,x)); return x*x*(3-2*x)
off=pose()
full_dock=render(off).crop((0,0,FOOTPRINT_W,H))
register('place',full_dock,ORIGIN)
icon=full_dock.crop(full_dock.getbbox());icon.thumbnail((208,208),Image.Resampling.LANCZOS)
iw,ih=icon.size
parts['ui']=(icon,(0.,0.,iw,ih))
# Retain the previous icon, placement preview, pivots, and other symbols.
# Only the body used by built-dock animations receives the grid.
grid=calibration_panel()
body.alpha_composite(grid,(CAL_RECT[0]-SHIFT[0],CAL_RECT[1]-SHIFT[1]))
register('body',body,(ORIGIN[0]-SHIFT[0],ORIGIN[1]-SHIFT[1]))
animations={
 'off':[off],'idle':[off],'on':[off],
 'ui':[[elem('ui')]],'place':[[elem('place')]],'underconstruction':[[elem('place')]],
 'working_pre':[pose(smooth((i-16)/13),0,smooth((i-10)/10),service=i>=20) for i in range(30)],
 'working_loop':[pose(1,math.sin(i*math.tau/32),1,True) for i in range(32)],
 'working_pst':[pose(1-smooth(i/15),0,1-smooth((i-10)/9),service=i<17) for i in range(20)],
 'working_pst_complete':[off],'charging_loop':[off for i in range(30)]
}

# Native synchronized foreground controller reads these clips by postfix.
# Keep the original composite clips as a safe fallback and for placement previews.
ARM_SYMBOLS={'mount','upper','lower','tool'}
for name,frames in list(animations.items()):
    if name not in {'ui','place','underconstruction'}:
        animations[name+'_arm']=[[e for e in frame if e[0] in ARM_SYMBOLS] for frame in frames]

def hash32(s):
    h=0
    for c in s.lower(): h=(h*65599+ord(c))&0xffffffff
    return h
def pack(fmt,*v): return struct.pack('<'+fmt,*v)
def st(s):
    b=s.encode('utf-8'); return pack('I',len(b))+b
def ht(names):
    names=sorted(set(names)); return pack('I',len(names))+b''.join(pack('I',hash32(n))+st(n) for n in names)
def sym(n): return 'ui' if n=='ui' else NAME+'_'+n
def generate(out,preview):
    out.mkdir(parents=True,exist_ok=True)
    atlas=Image.new('RGBA',(2048,2048)); uvs={}; x=y=4; rh=0
    for n,(img,bbox) in sorted(parts.items(),key=lambda t:-t[1][0].height):
        w,h=img.size
        if x+w+4>atlas.width: x=4;y+=rh+8;rh=0
        assert y+h+4<=atlas.height,(n,y,h)
        atlas.alpha_composite(img,(x,y)); uvs[n]=(x/atlas.width,y/atlas.height,(x+w)/atlas.width,(y+h)/atlas.height)
        x+=w+8;rh=max(rh,h)
    atlas.save(out/(NAME+'_0.png'))
    b=bytearray(b'BILD'+pack('III',10,len(parts),len(parts))+st(NAME))
    for n,(img,bbox) in parts.items():
        h=hash32(sym(n)); b+=pack('IIIII',h,h,0,0,1)
        b+=pack('III8f',0,1,0,*bbox,*uvs[n])
    b+=ht(sym(n) for n in parts)
    (out/(NAME+'_build.bytes')).write_bytes(b)
    nf=sum(len(a) for a in animations.values()); ne=sum(len(e) for a in animations.values() for e in a)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(animations)))
    for name,frames in animations.items():
        a+=st(name)+pack('IfI',hash32(NAME),20.,len(frames))
        for es in frames:
            if name=='ui':
                a+=pack('4fI',0,0,iw,ih,len(es))
            elif any(n=='body' for n,_ in es):
                # Restore the original 6x4 render bounds; all element transforms unchanged.
                a+=pack('4fI',(W-FOOTPRINT_W)/2,-H/2,W,H,len(es))
            else:
                a+=pack('4fI',0,-H/2,FOOTPRINT_W,H,len(es))
            for i,(n,m) in enumerate(reversed(es)):
                a+=pack('4I11f',hash32(sym(n)),0,hash32('cell'),i,1,1,1,1,*m,0)
    a+=pack('I',max(len(e) for frames in animations.values() for e in frames))
    a+=ht([NAME,'cell']+[sym(n) for n in parts])
    (out/(NAME+'_anim.bytes')).write_bytes(a)
    if preview: 
        render(off).save(preview)
        render(pose(1,0,0,True)).save(preview.with_name(preview.stem+'_working.png'))
    print(f'{len(parts)} symbols, {len(animations)} animations, {nf} frames, {ne} elements')
if __name__=='__main__':
    p=argparse.ArgumentParser(); p.add_argument('--out',type=Path,required=True);p.add_argument('--preview',type=Path); args=p.parse_args()
    generate(args.out,args.preview)

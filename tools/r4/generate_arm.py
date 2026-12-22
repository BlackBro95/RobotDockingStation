#!/usr/bin/env python3
"""Bake original Lab arm sprites + hydraulic solver into a transform-only KAnim."""
import math,json
from PIL import Image,ImageDraw
from generate_effects import ROOT,load,sha,generate_bank,pack,st,ht,hash32
NAME='rds_r4_hydraulic_arm'; OUT=ROOT.parents[1]/'anim/assets'
S=load(ROOT/'source_manifest.json')['arm']; C=load(ROOT/'calibration.json')
H=C['arm']['hydraulics']; V=H['piston_visual']; P=C['arm_presets']['presets']
parts={**S['parts'],'upper':S['roundUpper']}
# 1.0.2: park the original articulated arm along the right side of the bay.
# Retain the approved solver samples and all service contact timings.
REST_TARGET=(790,430,-90)
PARK_TRANSITION_FRAMES={'battery_cartridge':120,'recovery_disassembly':120,'standby_power_cycle':90}
def add(p,part,a):
    x,y=part['tip'];s=part['scale'];c,t=math.cos(a),math.sin(a)
    return p[0]+s*(c*x-t*y),p[1]+s*(t*x+c*y)
root=S['root'];shoulder=add(root,parts['mount'],0)
l1,l2=[math.hypot(*parts[k]['tip'])*parts[k]['scale'] for k in ('upper','lower')]
def ik(x,y,tilt):
    a=math.radians(tilt); tx,ty=add((0,0),parts['tool'],a)
    dx,dy=x-tx-shoulder[0],y-ty-shoulder[1];d=max(abs(l1-l2)+.001,min(l1+l2-.001,math.hypot(dx,dy)))
    phi=math.atan2(dy,dx); u=phi-math.acos(max(-1,min(1,(l1*l1+d*d-l2*l2)/(2*l1*d))))
    v=math.atan2(d*math.sin(phi)-l1*math.sin(u),d*math.cos(phi)-l1*math.cos(u))
    return (u-math.atan2(*reversed(parts['upper']['tip'])),v-math.atan2(*reversed(parts['lower']['tip'])),a)
def joints(q,park_weight=0.):
    a=ik(*q)
    if park_weight:
        rest=ik(*REST_TARGET)
        a=tuple(x+park_weight*math.atan2(math.sin(y-x),math.cos(y-x)) for x,y in zip(a,rest))
    j=[root,shoulder]
    for k,angle in zip(('upper','lower','tool'),a):j.append(add(j[-1],parts[k],angle))
    return a,j
def elem(k,p,a=0,sx=1,sy=None):
    sy=sx if sy is None else sy;c,s=math.cos(a),math.sin(a)
    return k,(c*sx,s*sx,-s*sy,c*sy,p[0]-600,p[1]-800)
def pose(q,park_weight=0.):
    a,j=joints(q,park_weight)
    es=[elem(k,p,angle,parts[k]['scale']) for k,p,angle in zip(('mount','upper','lower','tool'),j,[0,*a])]
    ap=[shoulder[i]+V['mount_offset_shoulder'][i] for i in range(2)]
    dx,dy=j[3][0]-j[2][0],j[3][1]-j[2][1];l=math.hypot(dx,dy);f,n=V['mount_offset_forearm']
    bp=(j[2][0]+dx*f-dy/l*n,j[2][1]+dy*f+dx/l*n)
    dx,dy=bp[0]-ap[0],bp[1]-ap[1];l=math.hypot(dx,dy);angle=math.atan2(dy,dx);body=min(78,l*.75)
    point=lambda u:(ap[0]+math.cos(angle)*u,ap[1]+math.sin(angle)*u)
    es += [elem('rod',ap,angle,l/100,1),elem('cylinder',ap,angle,body/100,1),elem('seal',point(body),angle),elem('pin',ap),elem('pin',bp)]
    return es
def sample(keys,t):
    i=next((i for i in range(len(keys)-1) if t<keys[i+1][0]),len(keys)-2);a,b=keys[i:i+2]
    u=max(0,min(1,(t-a[0])/(b[0]-a[0])));u=u*u*(3-2*u)
    return [a[j]+(b[j]-a[j])*u for j in (1,2,3)],bool(a[5] and (b[5] or t-a[0]<.22)),i
def limit(x,y,m):
    l=math.hypot(x,y);f=min(1,m/max(l,1e-9));return x*f,y*f
def bake(p,name):
    keys=p['keyframes'];end=keys[-1][0];q=list(keys[0][1:4]);vx=vy=0.;t=0.;dt=1/120
    out=[];settled=[];held=set();hold=0;tick=0;tail=0
    while tick<120*30:
        target,contact,i=sample(keys,t)
        ax,ay=limit((target[0]-q[0])*H['stiffness']-vx*H['damping']*10,(target[1]-q[1])*H['stiffness']-vy*H['damping']*10,H['max_accel_px_s2'])
        vx,vy=limit(vx+ax*dt,vy+ay*dt,H['max_velocity_px_s'])
        damp=.55 if contact else 1
        for j,v in enumerate((vx,vy)):
            nxt=q[j]+v*dt*damp
            if (target[j]-q[j])*(target[j]-nxt)<=0:
                nxt=target[j]
                if j==0:vx=0
                else:vy=0
            q[j]=nxt
        delta=(target[2]-q[2])*min(1,dt*6);m=H['max_tilt_speed_deg_s']*dt;q[2]+=max(-m,min(m,delta))
        err=math.hypot(target[0]-q[0],target[1]-q[1])
        if tick%2==0:
            out.append(tuple(q));settled.append(bool(contact and err<=8))
        # Freeze the preset at first contact until the hydraulic tip arrives,
        # as in Lab runPreset; add a small dwell so contact is visually readable.
        if contact and i not in held:
            hold+=dt
            if (err<=5 and hold>=.18) or hold>=2.5:held.add(i);hold=0
        elif t<end:t=min(end,t+dt*p['speed'])
        else:
            tail+=dt
            if err<.15 and abs(q[2]-target[2])<.15 and tail>.1:break
        tick+=1
    assert tick<120*30
    out.append(tuple(keys[0][1:4]));settled.append(False)
    n=PARK_TRANSITION_FRAMES[name]
    assert len(out)>2*n and not any(settled[:n]) and not any(settled[-n:])
    def transition(i,q):
        if i==0 or i==len(out)-1:return pose(REST_TARGET)
        u=max(0.,1-min(i,len(out)-1-i)/n)
        return pose(q,u*u*(3-2*u))
    return [transition(i,q) for i,q in enumerate(out)],settled
def main():
    images={};entries=[];cal={}
    def register(k,im,pivot):
        w,h=im.size;entries.append(dict(id=k,w=w,h=h,frames=1,pivot=pivot,source='Lab R4',group='arm',mode='static',dynamic=False,note='Articulated transform'))
        cal[k]={'anchors_px':[root],'settings':{'fps':0,'blend':'source-over','layer':0}}
        images[k]=im
    for k,p in parts.items():
        path=ROOT/p['file'];assert sha(path)==p['sha256'];im=Image.open(path).convert('RGBA');assert list(im.size)==p['size'];register(k,im,p['pivot'])
    for k,w,inner,color in [('rod',7,4,V['rod_color']),('cylinder',12,8,V['cylinder_color'])]:
        im=Image.new('RGBA',(100,w));d=ImageDraw.Draw(im);d.rectangle((0,0,99,w-1),fill='#25272b');d.rectangle((0,(w-inner)//2,99,(w-inner)//2+inner-1),fill=color);register(k,im,[0,w/2])
    im=Image.new('RGBA',(6,11));ImageDraw.Draw(im).rounded_rectangle((0,0,5,10),radius=2,fill=V['seal_color']);register('seal',im,[3,5.5])
    im=Image.new('RGBA',(14,14));d=ImageDraw.Draw(im);d.ellipse((0,0,13,13),fill=V['seal_color'],outline='#24262b',width=2);d.ellipse((5,5,8,8),fill=V['rod_color']);register('pin',im,[7,7])
    bank=generate_bank(NAME,entries,cal,OUT,images)
    clips={'rest':[pose(REST_TARGET)]};contacts={}
    for name,p in P.items():
        clips[name],contacts[name]=bake(p,name)
        assert any(contacts[name]) == (name!='standby_power_cycle')
    names={e['id']:NAME+'_'+e['id'] for e in entries};nf=sum(map(len,clips.values()));ne=sum(len(es) for fs in clips.values() for es in fs)
    a=bytearray(b'ANIM'+pack('IIII',5,ne,nf,len(clips)))
    for name,fs in clips.items():
        a+=st(name)+pack('IfI',hash32(NAME),60.,len(fs))
        for es in fs:
            a+=pack('4fI',0,-400,1200,800,len(es))
            for j,(k,m) in enumerate(reversed(es)):
                a+=pack('4I11f',hash32(names[k]),0,hash32('cell'),j,1,1,1,1,*m,0)
    a+=pack('I',9)+ht([NAME,'cell',*names.values()]);(OUT/NAME/(NAME+'_anim.bytes')).write_bytes(a)
    bank.update(animations={k:len(v) for k,v in clips.items()},contacts={k:[i for i,v in enumerate(fs) if v] for k,fs in contacts.items()},fps=60,hydraulics=H,rest_target=REST_TARGET,park_transition_frames=PARK_TRANSITION_FRAMES,note='Baked Lab solver at 120Hz, native transforms at 60Hz; contact hold until tip error <=5px, contact permitted <=8px; original Lab assets only.')
    (ROOT/'arm_manifest.json').write_text(json.dumps(bank,indent=2)+'\n')
    cs=ROOT.parents[1]/'src/Systems/HydraulicArmMap.cs'
    lines=['// Generated by tools/r4/generate_arm.py; zero-based sampled frames.','namespace RobotDockingStation { internal static class HydraulicArmMap {','internal static bool Contact(string clip, int frame) { switch (clip) {']
    for k,fs in contacts.items():
        intervals=[]
        for i,v in enumerate(fs):
            if v:
                if intervals and intervals[-1][1]==i-1:intervals[-1][1]=i
                else:intervals.append([i,i])
        lines.append('case "'+k+'": return '+(' || '.join(f'(frame >= {a} && frame <= {b})' for a,b in intervals) or 'false')+';')
    lines.append('default: return false; } } } }');cs.write_text('\n'.join(lines)+'\n')
    print('Arm:',bank['atlas'],bank['animations'],{k:sum(v) for k,v in contacts.items()})
if __name__=='__main__':main()

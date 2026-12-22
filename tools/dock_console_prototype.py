"""Alpha.112j: deterministic original dual-console geometry in RDS world pixels.

No interaction/game assets: decorative panel markings, not functional UI.
Calibration centers: B1(884,609), B2(932,609), A4(1028,553),
A5(1076,553), B4(1028,609), B5(1076,609), B6(1124,609).
"""
from pathlib import Path
from PIL import Image, ImageDraw
ART = Path(__file__).resolve().parent / "art"
S=3

def console_layer():
    # Region y>=515 only; all other existing art remains untouched.
    im=Image.new("RGBA",(1200*S,800*S))
    d=ImageDraw.Draw(im)
    def rr(box,r,fill,outline=None,width=1):
        d.rounded_rectangle(tuple(v*S for v in box),radius=r*S,fill=fill,outline=outline,width=width*S)
    def poly(points,fill,outline=None,width=1):
        pts=[(x*S,y*S) for x,y in points]
        d.polygon(pts,fill=fill)
        if outline: d.line(pts+[pts[0]],fill=outline,width=width*S,joint="curve")
    def ln(points,fill,width=1):
        d.line([(x*S,y*S) for x,y in points],fill=fill,width=width*S,joint="curve")
    def el(box,fill,outline=None,width=1):
        d.ellipse(tuple(v*S for v in box),fill=fill,outline=outline,width=width*S)
    # Original lower RDS housing retained; rebuild only the backplate occluded
    # by the previous screen and indicator stack. This is not a native game asset.
    poly([(928,515),(1134,515),(1134,610),(1123,642),(928,642)],"#827f67","#332e24",5)
    poly([(937,517),(959,517),(959,625),(937,625)],"#b1a48a")
    poly([(965,517),(1125,517),(1125,615),(964,615)],"#716e5a")
    for y in (548,565,582):
        rr((989,y,1084,y+8),4,"#34352e","#b3ab8c",2)
    # RDS-owned chassis from rev3, not the old selector or previous touch interface.
    housing=Image.open(ART/"console_base_housing.png").convert("RGBA")
    im.alpha_composite(housing.resize((housing.width*S,housing.height*S),Image.Resampling.LANCZOS),(925*S,619*S))
    # Left auxiliary mounting bracket from main bay edge to the right module.
    poly([(925,579),(985,579),(985,643),(966,664),(941,664),(941,647),(912,647),(912,594)],"#827760","#322c24",5)
    ln([(931,585),(975,585),(975,636)],"#dcc3a0",3)
    # 1: compact main touch display, B1 and B2. No lever.
    poly([(863,567),(970,567),(979,578),(964,650),(851,650),(843,638),(854,579)],"#493f30","#302921",5)
    poly([(860,565),(965,565),(974,576),(959,644),(845,644),(849,628)],"#cebd9a","#392e23",4)
    poly([(864,576),(963,576),(951,634),(856,634)],"#23382e","#292a22",4)
    # Controls centered on calibrated B1/B2 rather than rigid perspective distortion.
    for x in (884,932):
        rr((x-18,590,x+18,628),6,"#426e50","#86aa7a",2)
        rr((x-13,595,x+13,606),3,"#93c48b")
        ln([(x-12,615),(x-4,615),(x,610),(x+5,619),(x+12,613)],"#c0d9a2",2)
    ln([(864,580),(959,580)],"#698568",2)
    # 2: continuous palm touch field + B6 finger button, separate right module.
    poly([(1000,527),(1154,527),(1167,540),(1167,645),(1154,659),(984,659),(979,646),(987,542)],"#453b2d","#302921",5)
    poly([(996,525),(1153,525),(1162,536),(1162,644),(1150,653),(985,653),(984,640)],"#ccba94","#382c23",4)
    # Green continuous area spans A4/A5/B4/B5. Right edge is not part of it.
    rr((996,535,1098,640),9,"#22362b","#393b2b",4)
    rr((1002,541,1092,634),5,"#344c38","#668968",2)
    # Broad palm-sensitive diagram; no separate buttons on each gesture region.
    el((1011,548,1084,625),"#3e684b","#95bc81",3)
    el((1022,559,1073,614),None,"#729e73",2)
    el((1036,573,1059,598),"#9bbd83","#aacb94",2)
    for x,y,sx,sy in ((1047,550,1047,557),(1047,618,1047,626),(1014,587,1021,587),(1075,587,1083,587)):
        ln([(x,y),(sx,sy)],"#b2d294",2)
    # Dedicated B6 button, centered exactly on native reach reference.
    rr((1105,540,1151,575),5,"#343932","#44392c",3)
    for x,c in ((1113,"#8ab36e"),(1128,"#ceb456"),(1143,"#a86b51")):
        el((x-4,551,x+4,559),c,"#2e2e25",1)
    el((1102,587,1146,631),"#5e533a","#312b23",4)
    el((1106,591,1142,627),"#c4a04f","#e3c46e",3)
    el((1111,596,1137,622),"#bc9847","#8c713d",1)
    ln([(1124,601),(1124,610)],"#f0d593",3)
    el((1117,604,1131,619),None,"#f0d593",2)
    # Joint alignment reference near the chassis, no mechanical moving pieces.
    for x,y in ((991,647),(1154,647),(855,638),(962,573)):
        el((x-4,y-4,x+4,y+4),"#8e8270","#312d24",2)
    return im.resize((1200,800),Image.Resampling.LANCZOS)

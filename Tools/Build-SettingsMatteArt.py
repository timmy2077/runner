"""Independent, flat settings assets; existing authored sprites are never overwritten."""
from pathlib import Path
from PIL import Image, ImageDraw
import math

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Resources/JourneyUI/SettingsMatte'
OUT.mkdir(parents=True,exist_ok=True)
S=4; GOLD='#B9854B'; INK='#68462D'; PAPER='#FFF9DE'
def save(name,size,paint):
    p=OUT/(name+'.png')
    if p.exists():return
    im=Image.new('RGBA',(size[0]*S,size[1]*S));d=ImageDraw.Draw(im);paint(d);im.save(p)
def rounded(d,box,r,fill,stroke=INK,width=1.5):
    d.rounded_rectangle(tuple(round(v*S) for v in box),radius=round(r*S),fill=fill,outline=stroke,width=round(width*S))
def button(d):
    rounded(d,(2,2,198,62),13,GOLD,width=2)
    d.rounded_rectangle((5*S,5*S,195*S,59*S),radius=10*S,outline=PAPER,width=S)
save('Button',(200,64),button)
save('Panel',(240,200),lambda d:rounded(d,(1,1,239,199),12,PAPER,GOLD,1.5))
save('LanguageTrack',(200,64),lambda d:rounded(d,(2,2,198,62),13,'#EADFC0',GOLD,1.5))
save('Badge',(88,88),lambda d:rounded(d,(2,2,86,86),42,PAPER,GOLD,1.5))
def close(d):
    rounded(d,(2,2,58,58),28,GOLD,INK,1.5)
    d.ellipse((5*S,5*S,55*S,55*S),outline=PAPER,width=S)
    d.line((22*S,22*S,38*S,38*S),fill=PAPER,width=3*S)
    d.line((38*S,22*S,22*S,38*S),fill=PAPER,width=3*S)
save('CloseButton',(60,60),close)
save('Track',(180,16),lambda d:rounded(d,(1,1,179,15),7,'#E7DABB',GOLD,1))
save('Fill',(180,16),lambda d:rounded(d,(1,1,179,15),7,GOLD,GOLD,1))
def knob(d):
    rounded(d,(2,2,34,34),16,PAPER,INK,1.5)
    d.line((15*S,12*S,15*S,24*S),fill=GOLD,width=S)
    d.line((21*S,12*S,21*S,24*S),fill=GOLD,width=S)
save('Handle',(36,36),knob)
def gear(d):
    pts=[]
    for i in range(48):
        a=i*math.pi/24;r=21 if i%6 in (1,2,3,4) else 16
        pts.append(((28+r*math.cos(a))*S,(28+r*math.sin(a))*S))
    d.polygon(pts,fill=INK);d.ellipse((20*S,20*S,36*S,36*S),fill=PAPER)
save('GearIcon',(56,56),gear)
def icon(d,kind):
    c=PAPER;w=2*S
    def line(pts):d.line([(x*S,y*S) for x,y in pts],fill=c,width=w,joint='curve')
    if kind=='Contact':
        d.rounded_rectangle((6*S,10*S,34*S,30*S),radius=2*S,outline=c,width=w);line([(6,10),(20,22),(34,10)])
    elif kind=='Manual':
        line([(20,9),(20,32)]);line([(20,12),(12,8),(5,8),(5,29),(12,29),(20,33),(28,29),(35,29),(35,8),(28,8),(20,12)])
    elif kind=='ClearSave':
        line([(9,13),(31,13)]);line([(12,13),(14,33),(27,33),(29,13)]);line([(15,8),(25,8)]);line([(18,18),(18,28)]);line([(23,18),(23,28)])
    elif kind=='ManualSave':
        line([(8,7),(29,7),(33,11),(33,33),(8,33),(8,7)]);line([(14,7),(14,16),(27,16),(27,7)]);line([(14,33),(14,23),(27,23),(27,33)])
    else:
        line([(18,7),(8,7),(8,33),(18,33)]);line([(18,20),(33,20)]);line([(27,14),(33,20),(27,26)])
for kind in ['Contact','Manual','ClearSave','ManualSave','Exit']:save(kind+'Icon',(40,40),lambda d,k=kind:icon(d,k))
print('Prepared matte settings assets.')

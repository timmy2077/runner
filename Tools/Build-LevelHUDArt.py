"""First-use flat UI shapes. Existing authored artwork and metadata are preserved."""
from pathlib import Path
from PIL import Image, ImageDraw
import math, re, uuid

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Resources/JourneyUI/LevelHUD'
OUT.mkdir(parents=True,exist_ok=True)
TEMPLATE=(ROOT/'Assets/Resources/JourneyUI/MainMenuReference/Infancy.png.meta').read_text()
S=3
WHITE='#FFFFFF'; PAPER='#FFF2D1'; GOLD='#B9854B'; INK='#68462D'

def save(name,size,paint):
    target=OUT/(name+'.png')
    if not target.exists():
        im=Image.new('RGBA',(size[0]*S,size[1]*S));paint(ImageDraw.Draw(im));im.save(target)
    meta=target.with_suffix('.png.meta')
    if not meta.exists():
        text=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,TEMPLATE,flags=re.M)
        text=re.sub(r'  spriteID: .*','  spriteID: '+uuid.uuid4().hex,text)
        text=re.sub(r'  spriteBorder: .*','  spriteBorder: {x: 0, y: 0, z: 0, w: 0}',text)
        meta.write_text(text)

def poly(d,points,fill):d.polygon([(round(x*S),round(y*S)) for x,y in points],fill=fill)
def rr(d,box,r,fill,outline=None,width=1):
    d.rounded_rectangle(tuple(round(x*S) for x in box),radius=round(r*S),fill=fill,outline=outline,width=round(width*S))

save('RoutePlate',(760,90),lambda d:rr(d,(2,2,758,88),40,'#345B68',WHITE,4))
def skyline(d):
    for x,w,h in [(8,68,16),(62,58,24),(108,48,38),(151,77,27),(223,52,17),(268,64,30),(325,60,22),(379,72,40),(445,63,28),(502,62,20),(559,47,34),(601,73,23),(668,60,17),(718,32,27)]:
        rr(d,(x,44-h,x+w,52),5,'#527C86')
save('Skyline',(760,56),skyline)
save('RemainingTag',(244,42),lambda d:rr(d,(2,2,242,40),18,PAPER,WHITE,3))
save('CardPlate',(266,130),lambda d:rr(d,(3,3,263,127),17,PAPER,WHITE,5))
save('NameTag',(138,38),lambda d:poly(d,[(4,7),(132,1),(137,31),(8,37)],'#E6C69B'))
save('RoleBadge',(80,27),lambda d:rr(d,(1,1,79,26),12,GOLD,WHITE,2))
save('MeterTrack',(110,16),lambda d:rr(d,(1,1,109,15),6,'#5D5144'))
save('MeterFill',(110,16),lambda d:rr(d,(1,1,109,15),6,'#86A666'))
save('Node',(16,16),lambda d:d.ellipse((2*S,2*S,14*S,14*S),fill=WHITE))
def gear_points(cx,cy,r):
    return [(cx+math.cos(i*math.pi/24)*r*(1 if i%6 in (1,2,3,4) else .76),cy+math.sin(i*math.pi/24)*r*(1 if i%6 in (1,2,3,4) else .76)) for i in range(48)]
def gears(d):
    for cx,cy,r in [(40,39,35),(74,70,23)]:
        poly(d,gear_points(cx,cy,r+4),WHITE);poly(d,gear_points(cx,cy,r),GOLD)
        d.ellipse(tuple(round(v*S) for v in (cx-r*.26,cy-r*.26,cx+r*.26,cy+r*.26)),fill=WHITE)
save('SettingsGears',(104,102),gears)
print('Prepared matte level HUD shapes, warm ochre gears and white outlines.')

"""First-time native, matte menu sprites and crops of existing six-stage artwork."""
from pathlib import Path
from PIL import Image, ImageDraw
import math
import random

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources/JourneyUI/MainMenuReference'
OUT.mkdir(parents=True, exist_ok=True)
S = 4
INK = '#68422D'
CREAM = '#FFF6D9'

def sprite(name, size, painter):
    path = OUT / (name + '.png')
    if path.exists():
        return
    image = Image.new('RGBA', (size[0]*S, size[1]*S))
    painter(image, ImageDraw.Draw(image))
    image.save(path)

def paper(image, draw):
    # Irregular edges, solid stock color, no lighting or glossy texture.
    points = [(9,3),(28,4),(45,2),(65,4),(83,3),(98,6),(99,25),(97,42),
              (100,61),(98,79),(99,98),(97,120),(99,140),(97,162),(98,186),
              (95,204),(79,202),(63,205),(46,203),(29,206),(11,203),
              (5,200),(7,180),(5,161),(7,140),(5,117),(7,97),(5,77),
              (7,56),(5,36),(7,17)]
    points = [(x*S,y*S) for x,y in points]
    draw.polygon(points, fill='#FFF4D7')
    draw.line(points+[points[0]], fill='#B7956B', width=6, joint='curve')
    draw.ellipse((48*S,9*S,58*S,19*S),fill='#68422D')
    draw.ellipse((50*S,10*S,56*S,16*S),fill='#B68C60')
sprite('HangingPaper',(104,208),paper)

def paper_backing(image, draw):
    # A solid offset backing, not a lighting effect or soft shadow.
    source = Image.open(OUT / 'HangingPaper.png').convert('RGBA')
    image.paste('#B9854B', (0, 0, image.width, image.height))
    image.putalpha(source.getchannel('A'))
sprite('PaperBacking',(104,208),paper_backing)

def rope(image, draw):
    pts=[(14,0),(16,15),(13,33),(17,49),(15,67),(15,81)]
    draw.line([(x*S,y*S) for x,y in pts],fill='#86503A',width=5*S,joint='curve')
    draw.ellipse((11*S,77*S,19*S,85*S),fill='#86503A')
sprite('HangingCord',(30,88),rope)

def plate(image, draw):
    pts=[(12,5),(35,3),(66,6),(76,17),(78,39),(74,66),(62,76),(32,78),(11,73),(4,60),(3,34),(7,14)]
    draw.polygon([(x*S,y*S) for x,y in pts],fill='#984B24')
    draw.line([(x*S,y*S) for x,y in pts+[pts[0]]],fill='#784025',width=2*S,joint='curve')
sprite('IconPlate',(82,82),plate)

def gear(image, draw):
    pts=[]
    for i in range(48):
        a=i*math.pi/24
        r=25 if i%6 in (1,2,3,4) else 19
        pts.append(((32+r*math.cos(a))*S,(32+r*math.sin(a))*S))
    draw.polygon(pts,fill=CREAM)
    draw.ellipse((22*S,22*S,42*S,42*S),fill='#984B24')
sprite('SettingsIcon',(64,64),gear)

def speaker(image, draw, muted=False):
    draw.rounded_rectangle((9*S,25*S,21*S,40*S),radius=3*S,fill=CREAM)
    draw.polygon([(18*S,25*S),(33*S,13*S),(33*S,52*S),(18*S,40*S)],fill=CREAM)
    if muted:
        draw.line((43*S,24*S,57*S,42*S),fill=CREAM,width=4*S)
        draw.line((57*S,24*S,43*S,42*S),fill=CREAM,width=4*S)
    else:
        draw.arc((25*S,16*S,50*S,49*S),-58,58,fill=CREAM,width=4*S)
        draw.arc((26*S,6*S,62*S,59*S),-56,56,fill=CREAM,width=4*S)
sprite('SoundOnIcon',(64,64),speaker)
sprite('SoundOffIcon',(64,64),lambda im,d: speaker(im,d,True))

def person(image,draw):
    draw.ellipse((22*S,8*S,42*S,29*S),fill=CREAM)
    draw.polygon([(20*S,36*S),(44*S,36*S),(54*S,56*S),(10*S,56*S)],fill=CREAM)
    draw.ellipse((19*S,31*S,45*S,47*S),fill=CREAM)
sprite('AboutIcon',(64,64),person)

def close(image,draw):
    draw.line((16*S,16*S,48*S,48*S),fill=CREAM,width=6*S)
    draw.line((48*S,16*S,16*S,48*S),fill=CREAM,width=6*S)
sprite('CloseIcon',(64,64),close)

def ground(image,draw):
    draw.ellipse((-300*S,30*S,1600*S,540*S),fill='#F0E2BB')
    draw.rectangle((0,180*S,1280*S,240*S),fill='#F0E2BB')
    draw.ellipse((500*S,145*S,1700*S,510*S),fill='#E6D2A3')
sprite('Ground',(1280,240),ground)

def about_paper(image, draw):
    draw.rounded_rectangle((4*S,4*S,616*S,296*S),radius=16*S,fill=CREAM,outline=INK,width=2*S)
sprite('AboutPaper',(620,300),about_paper)

stages=[('Infancy','婴儿动画/待机/婴儿_待机.png'),('Childhood','童年动画/待机/童年_待机.png'),
        ('Adolescence','少年动画/待机/少年小尺寸.png'),('Youth','青年动画/待机/青年_待机.png'),
        ('MiddleAge','中年动画/待机/中年_待机.png'),('OldAge','老年动画/待机/老年_待机.png')]
for name,relative in stages:
    dest=OUT/(name+'.png')
    if dest.exists():
        continue
    image=Image.open(ROOT/'Assets/Sprite'/relative).convert('RGBA')
    image=image.crop(image.getchannel('A').getbbox())
    image.thumbnail((768,1024),Image.Resampling.LANCZOS)
    canvas=Image.new('RGBA',(image.width+16,image.height+16))
    canvas.alpha_composite(image,(8,8))
    canvas.save(dest)
print(OUT)

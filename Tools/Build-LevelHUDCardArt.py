"""Reference-proportioned editable HUD card layers and crops of existing project portraits."""
from pathlib import Path
from PIL import Image, ImageDraw
import re, uuid

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'Assets/Resources/JourneyUI/LevelHUD'
TEMPLATE=(OUT/'CardPlate.png.meta').read_text()
S=4; PAPER='#FFF1CF'; EDGE='#F3D5A4'; INK='#604831'; TEAL='#55949B'

def metadata(path):
    meta=path.with_suffix('.png.meta')
    if not meta.exists():
        text=re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex,TEMPLATE,flags=re.M)
        text=re.sub(r'  spriteID: .*','  spriteID: '+uuid.uuid4().hex,text)
        meta.write_text(text)

def save(name,size,paint):
    path=OUT/(name+'.png')
    if not path.exists():
        image=Image.new('RGBA',(size[0]*S,size[1]*S));paint(ImageDraw.Draw(image));image.save(path)
    metadata(path)

def poly(d,pts,fill,stroke=None,width=1):
    points=[(round(x*S),round(y*S)) for x,y in pts];d.polygon(points,fill=fill)
    if stroke:d.line(points+[points[0]],fill=stroke,width=round(width*S),joint='curve')
def rr(d,box,r,fill,stroke=None,width=1):
    d.rounded_rectangle(tuple(round(x*S) for x in box),radius=round(r*S),fill=fill,outline=stroke,width=round(width*S))

# White nine-slice masks: colors remain editable on the prefab's Image components.
for name,radius in [('RoundedCardOuter',10),('RoundedCardInner',7)]:
    is_new=not (OUT/(name+'.png')).exists()
    save(name,(32,32),lambda d,r=radius:rr(d,(0,0,31.75,31.75),r,'#FFFFFF'))
    if is_new:
        meta=OUT/(name+'.png.meta')
        settings=meta.read_text()
        settings=re.sub(r'  spritePixelsToUnits: .*','  spritePixelsToUnits: 400',settings)
        border=radius*S
        settings=re.sub(r'  spriteBorder: .*',f'  spriteBorder: {{x: {border}, y: {border}, z: {border}, w: {border}}}',settings)
        meta.write_text(settings)

def plate(d):
    poly(d,[(38,20),(163,13),(191,13),(223,19),(228,29),(232,118),(226,129),(46,132),(35,127),(31,118),(32,31)],PAPER,'#FFFFFF',5)
    poly(d,[(39,23),(163,16),(191,16),(220,22),(225,31),(229,116),(223,126),(47,129),(38,124),(34,116),(35,33)],PAPER,EDGE,1.5)
save('ReferenceCardPlate',(247,137),plate)

def checker(d):
    for row in range(5):
        for col in range(8):
            if (row+col)%2==0:
                d.rectangle((col*8*S,row*8*S,(col+1)*8*S,(row+1)*8*S),fill=TEAL)
save('ReferenceChecker',(64,40),checker)
save('ReferenceNameTag',(100,39),lambda d:poly(d,[(4,8),(94,1),(99,30),(8,38)],'#E4C18C'))

def level(d):
    rr(d,(2,2,56,52),17,'#FFE6AA',PAPER,3)
    poly(d,[(6,18),(12,6),(18,18)],'#E9B35E')
save('ReferenceLevelBadge',(58,54),level)
save('ReferenceMeterTrack',(116,34),lambda d:rr(d,(1,1,115,33),8,'#574640',PAPER,3))
save('ReferenceMeterFill',(116,34),lambda d:rr(d,(3,3,113,31),6,'#76A45C'))
save('ReferenceResourceBadge',(70,30),lambda d:poly(d,[(7,3),(59,0),(68,8),(67,27),(10,30),(0,24),(0,11)],TEAL))
def drop(d):
    poly(d,[(11,1),(18,11),(19,17),(16,23),(10,25),(4,23),(1,18),(2,12)],PAPER)
    d.ellipse((9*S,10*S,17*S,18*S),fill=TEAL)
save('ReferenceDrop',(20,26),drop)
def shield(d):
    poly(d,[(1,3),(10,0),(19,3),(18,14),(15,21),(10,26),(5,21),(2,14)],PAPER)
    poly(d,[(5,6),(10,4),(15,6),(14,13),(12,18),(10,20),(8,18),(6,13)],(0,0,0,0))
save('ReferenceShield',(20,26),shield)

for name,fraction in [('Infancy',.61),('Childhood',.46),('Adolescence',.49),('Youth',.42),('MiddleAge',.43),('OldAge',.40)]:
    path=OUT/('Head'+name+'.png')
    if not path.exists():
        source=Image.open(ROOT/'Assets/Resources/JourneyUI/MainMenuReference'/(name+'.png')).convert('RGBA')
        head=source.crop((0,0,source.width,round(source.height*fraction)))
        bounds=head.getchannel('A').getbbox();head=head.crop(bounds)
        padded=Image.new('RGBA',(head.width+12,head.height+12));padded.alpha_composite(head,(6,6));padded.save(path)
    metadata(path)
print('Prepared reference card silhouette, checker patch, circle badge, wide health meter and project head crops.')

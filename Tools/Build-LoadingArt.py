"""First-use flat vector-style loading artwork and exact character alpha silhouettes."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops
import math, re, uuid, sys

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources/JourneyUI/LoadingReference'
OUT.mkdir(parents=True, exist_ok=True)
TEMPLATE = (ROOT/'Assets/Resources/JourneyUI/MainMenuReference/Infancy.png.meta').read_text()
S = 3
GOLD = (185, 133, 75, 255)
SILHOUETTE_COLOR = (255, 255, 255, 255)

def save(name, size, paint, tint=None):
    path = OUT / (name + '.png')
    if (not path.exists() or (name == 'Earth' and '--rebuild-earth' in sys.argv)
            or (name.endswith('Silhouette') and '--rebuild-silhouettes' in sys.argv)):
        im = Image.new('RGBA', (size[0]*S, size[1]*S))
        paint(im, ImageDraw.Draw(im))
        im=im.resize(size, Image.Resampling.LANCZOS)
        if tint is not None:
            colored=Image.new('RGBA',im.size,tint)
            colored.putalpha(im.getchannel('A'))
            im=colored
        im.save(path)
    meta = path.with_suffix('.png.meta')
    if not meta.exists():
        value = re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex, TEMPLATE, flags=re.M)
        value = re.sub(r'  spriteID: .*', '  spriteID: '+uuid.uuid4().hex, value)
        value = re.sub(r'  spriteBorder: .*', '  spriteBorder: {x: 0, y: 0, z: 0, w: 0}', value)
        meta.write_text(value)

def poly(d, points, color, outline=None, width=1):
    points = [(round(x*S), round(y*S)) for x,y in points]
    d.polygon(points, fill=color)
    if outline: d.line(points+[points[0]], fill=outline, width=round(width*S), joint='curve')

def earth(im, d):
    d.ellipse((8*S,8*S,632*S,632*S),fill='white')
    d.ellipse((24*S,24*S,616*S,616*S),fill='black')
    d.ellipse((37*S,37*S,603*S,603*S),fill='#4A95C9')
    land = Image.new('RGBA', im.size)
    draw = ImageDraw.Draw(land)
    def project(lon, lat):
        a,b=math.radians(lon-20),math.radians(lat)
        tilt=math.radians(13)
        return (320+282*math.cos(b)*math.sin(a),
                320-282*(math.cos(tilt)*math.sin(b)-math.sin(tilt)*math.cos(b)*math.cos(a)))
    continents = [
        [(-17,36),(-5,36),(3,37),(11,37),(15,32),(25,31),(33,30),(35,23),(43,12),(51,11),(48,2),(42,-6),(40,-13),(35,-21),(31,-29),(25,-35),(18,-34),(13,-25),(11,-16),(8,-5),(1,5),(-8,5),(-16,13),(-17,22),(-14,29)],
        [(-10,36),(-10,43),(-3,44),(-5,49),(2,51),(8,55),(5,60),(13,69),(28,71),(34,65),(47,68),(68,72),(90,74),(110,70),(108,55),(105,45),(110,37),(102,24),(107,20),(103,9),(99,6),(94,18),(86,22),(80,8),(74,10),(68,24),(60,25),(57,18),(48,13),(43,16),(37,29),(33,31),(30,39),(23,40),(24,35),(20,39),(16,41),(13,45),(9,43),(7,44),(2,42),(-1,37)],
        [(-10,51),(-6,59),(-2,58),(0,52),(-5,50)],
        [(47,-13),(50,-16),(49,-23),(45,-26),(44,-20)],
        [(-62,60),(-48,60),(-35,68),(-27,78),(-42,82),(-58,76)],
        [(-70,10),(-60,8),(-50,1),(-40,-7),(-36,-15),(-43,-22),(-48,-30),(-55,-48),(-64,-55),(-68,-48),(-70,-25),(-77,-12),(-78,0)],
    ]
    for coast in continents: poly(draw,[project(x,y) for x,y in coast],'#76A963','black',10)
    mask = Image.new('L', im.size)
    ImageDraw.Draw(mask).ellipse((38*S,38*S,602*S,602*S),fill=255)
    land.putalpha(ImageChops.multiply(land.getchannel('A'),mask))
    im.alpha_composite(land)
    ImageDraw.Draw(im).ellipse((30*S,30*S,610*S,610*S),outline='black',width=12*S)
save('Earth',(640,640),earth)

def pattern(im,d):
    n=192
    for shift in (-n,0,n,2*n):
        d.line([(shift*S,0),((shift+n)*S,n*S)],fill=(255,255,255,23),width=S)
        d.line([(shift*S,n*S),((shift+n)*S,0)],fill=(255,255,255,23),width=S)
    for x,y in [(0,0),(96,96),(192,0),(0,192),(192,192)]:
        d.line([((x-2)*S,(y-2)*S),((x+2)*S,(y+2)*S)],fill=(255,255,255,70),width=S)
        d.line([((x-2)*S,(y+2)*S),((x+2)*S,(y-2)*S)],fill=(255,255,255,70),width=S)
save('DiamondPattern',(192,192),pattern)

def sparkle(im,d):
    poly(d,[(32,1),(38,23),(44,28),(63,32),(44,37),(38,43),(32,63),(26,43),(20,37),(1,32),(20,28),(26,23)],'white')
save('Sparkle',(64,64),sparkle)

def pot(im,d):
    ink='#493327';paper='#FFF4DF'
    d.ellipse((9*S,43*S,39*S,76*S),fill=paper,outline=ink,width=4*S)
    d.ellipse((89*S,43*S,119*S,76*S),fill=paper,outline=ink,width=4*S)
    d.rounded_rectangle((26*S,40*S,102*S,107*S),radius=28*S,fill=paper,outline=ink,width=4*S)
    d.ellipse((57*S,6*S,72*S,22*S),fill=paper,outline=ink,width=4*S)
    d.pieslice((28*S,13*S,100*S,73*S),180,360,fill=paper,outline=ink,width=4*S)
    d.rounded_rectangle((22*S,38*S,106*S,49*S),radius=5*S,fill=paper,outline=ink,width=4*S)
    d.rounded_rectangle((51*S,57*S,61*S,82*S),radius=4*S,fill=GOLD)
    d.ellipse((54*S,87*S,62*S,95*S),fill=GOLD)
save('PotBadge',(128,116),pot)

def capsule(im,d): d.rounded_rectangle((0,0,1024*S-1,16*S-1),radius=8*S,fill='white')
save('ProgressCapsule',(1024,16),capsule)

for name in ['Infancy','Childhood','Adolescence','Youth','MiddleAge','OldAge']:
    src=Image.open(ROOT/f'Assets/Resources/JourneyUI/MainMenuReference/{name}.png').convert('RGBA')
    silhouette=Image.new('RGBA',src.size,SILHOUETTE_COLOR)
    silhouette.putalpha(src.getchannel('A'))
    silhouette=silhouette.crop(silhouette.getbbox())
    save(name+'Silhouette',silhouette.size,lambda im,d,silhouette=silhouette: im.alpha_composite(silhouette.resize(im.size,Image.Resampling.LANCZOS)),tint=SILHOUETTE_COLOR)
    final=Image.open(OUT/(name+'Silhouette.png')).convert('RGBA')
    assert all(rgb[:3]==SILHOUETTE_COLOR[:3] for rgb in final.get_flattened_data() if rgb[3]>0)

folder=OUT.with_suffix('.meta')
if not folder.exists(): folder.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
print('PASS: Earth, pattern, sparkle, pot badge, capsule and six white silhouettes; existing files preserved unless explicitly rebuilding.')

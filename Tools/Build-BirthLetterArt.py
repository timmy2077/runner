"""First creation of flat editable envelope layers; existing art is never overwritten."""
from pathlib import Path
from PIL import Image, ImageDraw
import argparse
import shutil
import uuid

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--repair-front-fold', action='store_true', help='Explicitly replace only EnvelopeFront, retaining its metadata and backing up the old image.')
parser.add_argument('--repair-front-bottom', action='store_true', help='Remove the duplicate front bottom outline; preserve the back plate border, metadata and a backup.')
args = parser.parse_args()

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources/JourneyUI/BirthLetter'
OUT.mkdir(parents=True, exist_ok=True)
S = 3
GOLD, DARK, PAPER, WHITE = '#B9854B', '#76522F', '#FFF3D3', '#FFFFFF'

def layer(name, size, draw):
    path = OUT / (name + '.png')
    if path.exists():
        if not ((args.repair_front_fold or args.repair_front_bottom) and name == 'EnvelopeFront'): return
        backup = ROOT / ('outputs/naming-system/EnvelopeFront.before-bottom-fix.png' if args.repair_front_bottom else 'outputs/naming-system/EnvelopeFront.before-fold-fix.png')
        backup.parent.mkdir(parents=True, exist_ok=True)
        if not backup.exists(): shutil.copy2(path, backup)
    im = Image.new('RGBA', (size[0]*S, size[1]*S))
    d = ImageDraw.Draw(im)
    def poly(points, fill, stroke=None, width=1):
        p = [(round(x*S), round(y*S)) for x,y in points]
        d.polygon(p, fill=fill)
        if stroke: d.line(p+[p[0]], fill=stroke, width=width*S, joint='curve')
    def line(points, color, width): d.line([(int(x*S),int(y*S)) for x,y in points], fill=color, width=width*S, joint='curve')
    def rounded(box, radius, fill, outline=None, width=1):
        d.rounded_rectangle(tuple(int(x*S) for x in box), radius*S, fill=fill, outline=outline, width=width*S)
    draw(poly,line,rounded,d)
    im.save(path)
    if (OUT/(name+'.png.meta')).exists(): return
    guid=uuid.uuid4().hex
    (OUT/(name+'.png.meta')).write_text(f'''fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 12
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureType: 8
  textureShape: 1
  sRGBTexture: 1
  alphaIsTransparency: 1
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: 1
  spritePixelsToUnits: 100
  spriteMeshType: 1
  spriteExtrude: 1
  spritePivot: {{x: 0.5, y: 0.5}}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  maxTextureSize: 2048
  textureCompression: 0
  compressionQuality: 100
  platformSettings: []
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 5e97eb03825dee720800000000000000
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
  userData:
  assetBundleName:
  assetBundleVariant:
''',encoding='utf-8')

def back(p,l,r,d):
    r((3,3,577,347),12,WHITE)
    r((10,10,570,340),8,DARK)
    r((13,13,567,337),6,GOLD)
layer('EnvelopeBack',(580,350),back)

def flap(p,l,r,d):
    p([(5,226),(290,5),(575,226)],WHITE,WHITE,8)
    p([(16,222),(290,17),(564,222)],GOLD,DARK,3)
    l([(40,216),(290,37),(540,216)],'#D5AB76',4)
layer('EnvelopeFlap',(580,235),flap)

def front(p,l,r,d):
    p([(12,12),(290,198),(568,12),(568,337),(12,337)],GOLD)
    l([(13,15),(290,198),(567,15)],'#D5AB76',5)
    # The lower flap seam must meet below the V-shaped opening (tip y=198).
    # Keep a gap so its stroke never adds opaque pixels to the transparent mouth.
    l([(15,331),(290,207),(565,331)],DARK,3)
    # EnvelopeBack already owns the bottom outer outline. An inset horizontal
    # white stroke here exposed the back plate's gold/dark pixels below it.
    l([(13,15),(13,337)],WHITE,6)
    l([(567,337),(567,15)],WHITE,6)
layer('EnvelopeFront',(580,350),front)

def paper(p,l,r,d):
    r((2,2,548,348),8,WHITE)
    r((8,8,542,342),5,GOLD)
    r((11,11,539,339),3,PAPER)
layer('LetterPaper',(550,350),paper)

def badge(p,l,r,d):
    d.ellipse((3*S,3*S,89*S,89*S), fill=WHITE)
    d.ellipse((8*S,8*S,84*S,84*S), fill=PAPER, outline=GOLD,width=2*S)
    r((25,40,67,66),2,GOLD)
    r((22,32,70,43),2,'#D5AB76',DARK,1)
    r((42,32,50,67),0,PAPER)
    l([(46,31),(30,23),(28,28),(46,35),(63,27),(60,23),(46,31)],GOLD,4)
layer('GiftSeal',(92,92),badge)
if not (OUT.parent/'BirthLetter.meta').exists():
    (OUT.parent/'BirthLetter.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf-8')
print('Prepared matte gold envelope, cream paper, white outline and gift seal layers.')

"""Extract reusable UI chrome from the supplied reference; keep game text dynamic."""
from pathlib import Path
import argparse
import re
import uuid
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--reference', default='C:/Users/chensiman/Downloads/default.jpg')
parser.add_argument('--rebuild-card-frame', action='store_true', help='Explicitly replace the current authored CardFrame with the old reference extraction.')
args = parser.parse_args()
source = Image.open(args.reference).convert('RGBA')
out = ROOT / 'Assets/Resources/JourneyUI/EventChoice'
meta_template = (ROOT / 'Assets/Sprite/角色动画/少年动画/待机/普通形态/少年小尺寸.png.meta').read_text(encoding='utf-8')

def folder(path):
    if not path.exists():
        folder(path.parent)
        path.mkdir()
        Path(str(path)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')

def save(name, image, border=(0, 0, 0, 0)):
    folder(out)
    path = out / (name+'.png')
    image.save(path)
    meta = Path(str(path)+'.meta')
    guid = re.search(r'^guid: (\w+)', meta.read_text(encoding='utf-8'), re.M)[1] if meta.exists() else uuid.uuid4().hex
    text = re.sub(r'^guid: \w+', 'guid: '+guid, meta_template, flags=re.M)
    text = text.replace('enableMipMap: 1', 'enableMipMap: 0')
    text = re.sub(r'  spriteBorder: .*', f'  spriteBorder: {{x: {border[0]}, y: {border[1]}, z: {border[2]}, w: {border[3]}}}', text)
    text = re.sub(r'    spriteID: \w+', '    spriteID: '+uuid.uuid4().hex, text)
    meta.write_text(text, encoding='utf-8')

# Preserve the original curved top, gold line, diamond ornaments and curved foot.
card = source.crop((28, 840, 430, 1640))
for y in range(32, 103):
    # Blank header strip beside the original lettering, with its vertical gradient.
    row = card.crop((26, y, 41, y+1)).resize((208, 1))
    card.paste(row, (97, y))
draw = ImageDraw.Draw(card)
draw.rectangle((28, 147, 373, 710), fill=(235, 232, 219, 255))
# Mask only the card silhouette, leaving transparent exterior rather than game pixels.
mask = Image.new('L', card.size)
ImageDraw.Draw(mask).polygon([(9,42),(19,28),(65,16),(125,9),(196,7),(274,11),(344,20),(383,32),(395,45),(395,755),(387,773),(342,784),(260,797),(190,799),(104,791),(38,777),(13,767),(9,752)], fill=255)
card.putalpha(mask.filter(ImageFilter.GaussianBlur(.65)))
if args.rebuild_card_frame or not (out / 'CardFrame.png').exists():
    save('CardFrame', card, (42, 74, 42, 154))

button = source.crop((438, 1805, 844, 1955))
# Preserve corner bevels and the bottom diamond band; replace the caption/crown.
for y in range(27, 109):
    row = button.crop((31, y, 55, y+1)).resize((300, 1))
    button.paste(row, (57, y))
mask = Image.new('L', button.size)
ImageDraw.Draw(mask).rounded_rectangle((2, 3, 402, 145), radius=33, fill=255)
button.putalpha(mask.filter(ImageFilter.GaussianBlur(.8)))
save('ConfirmButton', button, (48, 42, 48, 42))

line = source.crop((185, 664, 422, 716))
alpha = Image.new('L', line.size)
ap = alpha.load(); px = line.load()
for y in range(line.height):
    for x in range(line.width):
        r,g,b,_ = px[x,y]
        ap[x,y] = min(255, max(0, (min(r,g,b)-86)*3))
line.putalpha(alpha)
save('HeadingFlourish', line)

# Small seamless halftone overlay, separate from the dimmed live game background.
dots = Image.new('RGBA', (16,16))
draw = ImageDraw.Draw(dots)
draw.ellipse((2,2,4,4), fill=(152,169,191,30))
draw.ellipse((10,10,12,12), fill=(152,169,191,30))
save('Halftone', dots)

# Reuse the supplied reference illustrations for the three generic cards.
# Flood only the surrounding cream paper; enclosed light areas remain opaque.
def cutout(bounds, paper=(235,232,219), tolerance=55):
    from collections import deque
    art = source.crop(bounds)
    w,h = art.size
    px = art.load()
    background = Image.new("L", art.size)
    bp = background.load()
    queue = deque([(x,0) for x in range(w)]+[(x,h-1) for x in range(w)]
                  +[(0,y) for y in range(h)]+[(w-1,y) for y in range(h)])
    while queue:
        x,y = queue.popleft()
        if not (0 <= x < w and 0 <= y < h) or bp[x,y]:
            continue
        r,g,b,_ = px[x,y]
        if max(abs(r-paper[0]),abs(g-paper[1]),abs(b-paper[2])) > tolerance:
            continue
        bp[x,y] = 255
        queue.extend(((x-1,y),(x+1,y),(x,y-1),(x,y+1)))
    art.putalpha(ImageOps.invert(background).filter(ImageFilter.GaussianBlur(.35)))
    return art
save("Guard", cutout((110,1000,346,1225)))
save("Observe", cutout((532,1000,769,1225)))
save("Recovery", cutout((940,1000,1175,1225)))
save("Crown", cutout((532,1834,607,1913), (84,185,167), 48))
print("Extracted reusable reference UI chrome and illustrations into", out)

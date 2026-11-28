from pathlib import Path
from collections import deque
import hashlib
import json
import re
import uuid
import numpy as np
from PIL import Image, ImageDraw

root = Path(__file__).resolve().parent.parent
source = Path('C:/Users/chensiman/Downloads/少年跑步_横版_帧图片/少年跑步_横版')
destination = root / 'Assets/Sprite/少年动画/跑步'
qa = root / 'outputs/boy-run-import'
qa.mkdir(exist_ok=True)
files = sorted(source.glob('*.png'))
assert files
if destination.exists():
    prior = json.loads((qa/'report.json').read_text(encoding='utf-8'))
    assert prior['filenames'] == [f.name for f in files]
original_hashes = {f.name: hashlib.sha256(f.read_bytes()).hexdigest() for f in files}
processed = []
bounds = []
for f in files:
    rgb = np.asarray(Image.open(f).convert('RGB')).copy()
    maximum = rgb.max(axis=2)
    h, w = maximum.shape
    # Flood the exterior up to the white sticker outline. Dark features inside
    # the character remain protected by that outline.
    accessible = maximum < 128
    exterior = np.zeros((h, w), dtype=bool)
    queue = deque()
    for x in range(w):
        for y in (0, h-1):
            if accessible[y, x] and not exterior[y, x]:
                exterior[y, x] = True
                queue.append((y, x))
    for y in range(h):
        for x in (0, w-1):
            if accessible[y, x] and not exterior[y, x]:
                exterior[y, x] = True
                queue.append((y, x))
    while queue:
        y, x = queue.popleft()
        for ny, nx in ((y-1,x), (y+1,x), (y,x-1), (y,x+1)):
            if 0 <= ny < h and 0 <= nx < w and accessible[ny,nx] and not exterior[ny,nx]:
                exterior[ny,nx] = True
                queue.append((ny,nx))
    alpha = np.full((h,w), 255, dtype=np.uint8)
    # Remove black also from gaps enclosed by bent arms and legs.
    alpha[maximum <= 32] = 0
    edge = exterior & (maximum > 32)
    alpha[edge] = maximum[edge]
    # The antialiased perimeter is white against black. Unmatte those edge
    # pixels so they do not retain a dark fringe over a bright game scene.
    corrected = rgb.astype(np.float32)
    corrected[edge] *= (255.0 / maximum[edge])[:,None]
    corrected = np.clip(np.rint(corrected), 0, 255).astype(np.uint8)
    corrected[alpha == 0] = 0
    rgba = np.dstack((corrected, alpha))
    image = Image.fromarray(rgba)
    bounds.append(image.getchannel('A').getbbox())
    processed.append(image)
left = max(0, min(b[0] for b in bounds)-4)
top = max(0, min(b[1] for b in bounds)-4)
right = min(w, max(b[2] for b in bounds)+4)
bottom = min(h, max(b[3] for b in bounds)+4)
crop = (left,top,right,bottom)
destination.mkdir(exist_ok=True)
folder_guid = uuid.uuid4().hex
if not destination.with_suffix('.meta').exists():
    destination.with_suffix('.meta').write_text(f'fileFormatVersion: 2\nguid: {folder_guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
template = (root/'Assets/Sprite/少年期Boss动画/少年期Boss_00048.png.meta').read_text(encoding='utf-8')
template = re.sub(r'^  alignment: .*$', '  alignment: 9', template, flags=re.M)
template = re.sub(r'^  spritePivot: .*$', '  spritePivot: {x: 0.5, y: 0}', template, flags=re.M)
template = re.sub(r'^  spriteMeshType: .*$', '  spriteMeshType: 0', template, flags=re.M)
# Lossless sprite import avoids artifacts around small outlined characters.
template = re.sub(r'^(    textureCompression:) .*$', r'\1 0', template, flags=re.M)
cropped = []
for f,im in zip(files,processed):
    output = destination/f.name
    im = im.crop(crop)
    im.save(output)
    meta = re.sub(r'^guid: .*$', 'guid: '+uuid.uuid4().hex, template, flags=re.M)
    meta = re.sub(r'^    spriteID: .*$', '    spriteID: '+uuid.uuid4().hex, meta, flags=re.M)
    if not output.with_suffix('.png.meta').exists():
        output.with_suffix('.png.meta').write_text(meta,encoding='utf-8')
    cropped.append(im)
    with Image.open(output) as check:
        assert check.mode == 'RGBA' and check.size == (right-left,bottom-top)
        assert check.getchannel('A').getextrema() == (0,255)
        assert check.getchannel('A').getbbox()[0] >= 4
    assert hashlib.sha256(f.read_bytes()).hexdigest()==original_hashes[f.name]
assert len(list(destination.glob('*.png'))) == len(files)
report = {'source':str(source),'destination':str(destination),'frames':len(files),
          'original_size':[w,h],'common_crop':list(crop),'output_size':[right-left,bottom-top],
          'transparent_background':True,'uniform_pivot':[0.5,0],'pixels_per_unit':100,
          'filenames':[f.name for f in files],'source_sha256':original_hashes}
(qa/'report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
cellw,cellh=220,350
sheet=Image.new('RGB',(cellw*6,cellh*((len(cropped)+5)//6)), '#d9d2bf')
draw=ImageDraw.Draw(sheet)
for n,im in enumerate(cropped):
    x=n%6*cellw;y=n//6*cellh
    for iy in range(y+24,y+cellh,16):
        for ix in range(x,x+cellw,16):
            color='#c8c8c8' if ((ix-x)//16+(iy-y-24)//16)%2 else '#eeeeee'
            draw.rectangle((ix,iy,min(ix+15,x+cellw-1),min(iy+15,y+cellh-1)),fill=color)
    p=im.copy();p.thumbnail((cellw-12,cellh-36),Image.Resampling.LANCZOS)
    sheet.paste(p,(x+(cellw-p.width)//2,y+28),p)
    draw.text((x+6,y+6),files[n].stem.rsplit('_',1)[-1],fill='#35271b')
sheet.save(qa/'裁剪透明检查.png')
print(json.dumps({k:v for k,v in report.items() if k not in ('source_sha256','filenames')},ensure_ascii=True))

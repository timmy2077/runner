"""Prepare approved texture replacements, preserving sprite placement through importer metrics."""
from pathlib import Path
import re, json, hashlib, shutil, colorsys
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'outputs/childhood-book-castle-update'
ART = ROOT / 'Assets/Art/Obstacles/Childhood'
(OUT / 'Before').mkdir(parents=True, exist_ok=True)
(OUT / 'Prepared').mkdir(exist_ok=True)

def clean_border(im):
    rgba = np.array(im.convert('RGBA'))
    rgb = rgba[:, :, :3].astype(np.int16)
    # Remove only the white connected to the outside, retaining enclosed white pages.
    white = (rgb.min(2) > 155) & (rgb.max(2) - rgb.min(2) < 60)
    allowed = (rgba[:, :, 3] < 128) | white
    mask = Image.fromarray((allowed * 255).astype(np.uint8)).copy()
    ImageDraw.floodfill(mask, (0, 0), 128)
    # Source exports can have a translucent hairline separating the white rim
    # from the transparent exterior. Find the large connected white ring by its
    # span, rather than seeding an arbitrary white speck or an interior page.
    remaining = white & (rgba[:, :, 3] > 128)
    h, w = remaining.shape
    for sy, sx in np.argwhere(remaining):
        if not remaining[sy, sx]:
            continue
        component = []
        pending = [(int(sx), int(sy))]
        remaining[sy, sx] = False
        while pending:
            x, y = pending.pop()
            component.append((x, y))
            for nx, ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                if 0 <= nx < w and 0 <= ny < h and remaining[ny, nx]:
                    remaining[ny, nx] = False
                    pending.append((nx, ny))
        if len(component) < 1000:
            continue
        xs, ys = zip(*component)
        if max(xs)-min(xs) > w*.7 and max(ys)-min(ys) > h*.4:
            ImageDraw.floodfill(mask, (int(sx), int(sy)), 128)
    exterior = np.array(mask) == 128
    rgba[exterior] = (0, 0, 0, 0)
    return Image.fromarray(rgba)

def far_colors(im):
    arr = np.array(im)
    rgb = arr[:, :, :3]
    colors, inverse = np.unique(rgb.reshape(-1, 3), axis=0, return_inverse=True)
    table = []
    for color in colors:
        h, s, v = colorsys.rgb_to_hsv(*(color / 255))
        table.append(np.rint(np.array(colorsys.hsv_to_rgb(h, s * .78, min(1, v + .12))) * 255))
    arr[:, :, :3] = np.array(table, dtype=np.uint8)[inverse].reshape(rgb.shape)
    return Image.fromarray(arr)

def trim(im):
    bbox = im.getchannel('A').point(lambda a: 255 if a > 20 else 0).getbbox()
    assert bbox
    return im.crop(bbox), bbox

approved = Image.open(ROOT / 'outputs/obstacle-character-style-preview/block-castle-book-style-preview.png').convert('RGBA')
approved, _ = trim(approved)
plans = []
for name in ['image-0 (50) (1).png', 'image-0 (58) (1).png', 'BlockCastleNear.png', 'BlockCastleFar.png']:
    source = ART / name
    meta = source.with_suffix('.png.meta')
    text = meta.read_text(encoding='utf-8-sig')
    ppu = float(re.search(r'spritePixelsToUnits: ([\d.]+)', text)[1])
    pivot = re.search(r'spritePivot: \{x: ([\d.]+), y: ([\d.]+)', text)
    px, py = map(float, pivot.groups())
    old = Image.open(source).convert('RGBA')
    old_clean = clean_border(old) if name.startswith('image-0') else old
    _, bounds = trim(old_clean)
    replacement = old_clean.crop(bounds) if name.startswith('image-0 (50)') else approved.copy()
    if name == 'BlockCastleFar.png':
        replacement = far_colors(replacement)
    replacement.thumbnail((252, 252), Image.Resampling.LANCZOS)
    final = Image.new('RGBA', (replacement.width + 4, replacement.height + 4))
    final.alpha_composite(replacement, (2, 2))
    # Match the old visible height and lower anchor; no prefab Transform changes required.
    old_visible_height = (bounds[3] - bounds[1]) / ppu
    new_ppu = replacement.height / old_visible_height
    center_x = ((bounds[0] + bounds[2]) / 2 - old.width * px) / ppu
    bottom_y = (old.height - bounds[3] - old.height * py) / ppu
    new_px = ((2 + replacement.width / 2) - center_x * new_ppu) / final.width
    new_py = (2 - bottom_y * new_ppu) / final.height
    assert 0 <= new_px <= 1 and 0 <= new_py <= 1
    for file in [source, meta]:
        backup = OUT / 'Before' / file.name
        if backup.exists():
            assert backup.read_bytes() == file.read_bytes(), 'Protect the original backup.'
        else:
            shutil.copy2(file, backup)
    final.save(OUT / 'Prepared' / name)
    plans.append(dict(path=source.relative_to(ROOT).as_posix(),
                      pngHash=hashlib.sha256(source.read_bytes()).hexdigest(),
                      metaHash=hashlib.sha256(meta.read_bytes()).hexdigest(),
                      guid=re.search(r'^guid: (\w+)', text, re.M)[1],
                      oldSize=old.size, size=final.size,
                      oldBounds=bounds, ppu=new_ppu, pivotX=new_px, pivotY=new_py,
                      originalVisibleHeight=old_visible_height))

prefab = ROOT / 'Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab'
shutil.copy2(prefab, OUT / 'Before/Chunk01.prefab')
(OUT / 'plan.json').write_text(json.dumps({'items': plans, 'prefabHash': hashlib.sha256(prefab.read_bytes()).hexdigest()}, ensure_ascii=False, indent=2), encoding='utf-8')
preview = Image.new('RGBA', (600, 320), '#EEE9DE')
for index, name in enumerate(['image-0 (50) (1).png', 'image-0 (58) (1).png']):
    im = Image.open(OUT / 'Prepared' / name)
    preview.alpha_composite(im, (index * 300 + (300 - im.width) // 2, (320 - im.height) // 2))
preview.convert('RGB').save(OUT / 'prepared-preview.jpg', quality=95)
print(json.dumps(plans, ensure_ascii=False, indent=2))

"""Prepare the approved generated sheet for the Childhood prefab; never writes into Assets."""
from pathlib import Path
import colorsys
import json
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'outputs/childhood-obstacle-restyle'
PREPARED = OUT / 'Prepared'
PREPARED.mkdir(exist_ok=True)
SOURCE = Image.open(OUT / 'restyled-props.png').convert('RGBA')
assert SOURCE.size == (1536, 1024), 'Review layout before preparing a different source sheet.'

# Restrict the opaque faces to matte colors; keep alpha antialiasing at the silhouettes.
PALETTE = ['765C4A', 'B9654E', '9F5948', 'B9854B', 'D4AA6C',
           'FFF8E8', 'F0DCB8', '50877C', '47766D', '879568', '5C4D45']
palette = np.array([tuple(bytes.fromhex(h)) for h in PALETTE], dtype=np.int16)
pixels = np.array(SOURCE)
rgb = pixels[:, :, :3].astype(np.int16)
distance = ((rgb[:, :, None, :].astype(np.int32) - palette[None, None, :, :]) ** 2).sum(axis=3)
pixels[:, :, :3] = palette[np.argmin(distance, axis=2)].astype(np.uint8)
alpha = pixels[:, :, 3].astype(np.float32)
alpha[alpha < 8] = 0
pixels[:, :, 3] = np.clip(np.rint(alpha * 255 / 253), 0, 255).astype(np.uint8)
flat = Image.fromarray(pixels)

# Raise the suspended seat and shorten both ropes without stretching the frame or feet.
seat_mask = Image.new('L', flat.size)
ImageDraw.Draw(seat_mask).polygon([
    (1196, 418), (1237, 418), (1239, 489), (1269, 547),
    (1296, 551), (1299, 485), (1339, 487), (1343, 545),
    (1374, 594), (1379, 666), (1294, 710), (1143, 609),
    (1143, 570), (1168, 551), (1194, 491),
], fill=255)
seat = Image.new('RGBA', flat.size)
seat.paste(flat, (0, 0), seat_mask)
frame = flat.copy()
frame.paste((0, 0, 0, 0), (0, 0, flat.width, flat.height), seat_mask)
erase = ImageDraw.Draw(frame)
erase.rectangle((1196, 201, 1229, 443), fill=(0, 0, 0, 0))
erase.rectangle((1303, 278, 1338, 513), fill=(0, 0, 0, 0))
draw = ImageDraw.Draw(frame)
for x, top, bottom in [(1211, 201, 430 - 143), (1320, 278, 501 - 143)]:
    draw.line((x, top, x, bottom), fill='#765C4A', width=21)
    draw.line((x, top, x, bottom), fill='#FFF8E8', width=10)
shifted = Image.new('RGBA', flat.size)
shifted.alpha_composite(seat, (0, -143))
frame.alpha_composite(shifted)

def cut(image, region, compress_x, size):
    result = image.crop(region)
    bbox = result.getchannel('A').point(lambda a: 255 if a > 12 else 0).getbbox()
    assert bbox, 'Empty sprite.'
    result = result.crop(bbox)
    if compress_x != 1:
        result = result.resize((round(result.width * compress_x), result.height), Image.Resampling.LANCZOS)
    result.thumbnail((size - 4, size - 4), Image.Resampling.LANCZOS)
    padded = Image.new('RGBA', (result.width + 4, result.height + 4))
    padded.alpha_composite(result, (2, 2))
    return padded

items = [
    dict(role='BlockCastle', worldHeight=1.35, pivotY=.05, collisionWidth=.85, collisionHeight=1.25, collisionBottom=0, maxSize=256),
    dict(role='ToyCar', worldHeight=1.05, pivotY=.05, collisionWidth=.65, collisionHeight=.90, collisionBottom=0, maxSize=256),
    dict(role='Swing', worldHeight=3.60, pivotY=.11, collisionWidth=.50, collisionHeight=.30, collisionBottom=1.40, maxSize=512),
]
images = [cut(flat, (0, 0, 512, 1024), .72, 256),
          cut(flat, (512, 0, 1024, 1024), .70, 256),
          cut(frame, (1024, 0, 1536, 1024), .50, 512)]

# Build the color lookup from the immutable original pixels (avoid remapping twice).
def farther(im):
    arr = np.array(im)
    source_rgb = arr[:, :, :3].copy()
    colors, inverse = np.unique(source_rgb.reshape(-1, 3), axis=0, return_inverse=True)
    table = []
    for color in colors:
        h, s, v = colorsys.rgb_to_hsv(*(color / 255))
        table.append(np.rint(np.array(colorsys.hsv_to_rgb(h, s * .78, min(1, v + .12))) * 255))
    arr[:, :, :3] = np.array(table, dtype=np.uint8)[inverse].reshape(source_rgb.shape)
    return Image.fromarray(arr)

preview = Image.new('RGBA', (900, 650), '#EEE9DE')
for index, (spec, im) in enumerate(zip(items, images)):
    im.save(PREPARED / (spec['role'] + 'Near.png'))
    far = farther(im)
    far.save(PREPARED / (spec['role'] + 'Far.png'))
    for row, sprite in enumerate([im, far]):
        thumb = sprite.copy(); thumb.thumbnail((260, 290))
        preview.alpha_composite(thumb, (index * 300 + 150 - thumb.width // 2, row * 325 + 305 - thumb.height))
(OUT / 'prepared-assets.json').write_text(json.dumps({'items': items}, indent=2), encoding='utf-8')
preview.convert('RGB').save(OUT / 'prepared-preview.jpg', quality=95)
print(json.dumps({spec['role']: im.size for spec, im in zip(items, images)}, indent=2))

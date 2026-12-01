"""Finish the approved generated card art without changing its Unity sprite identity."""
from pathlib import Path
from collections import deque
import argparse
import json
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--input', default=str(ROOT / 'outputs/card-frame-sticker/CardFrame.generated.png'))
parser.add_argument('--output', default=str(ROOT / 'Assets/Resources/JourneyUI/EventChoice/CardFrame.png'))
parser.add_argument('--header-color', default='#3264A0', help='Flat matte header color in #RRGGBB format.')
parser.add_argument('--preview-directory', default=str(ROOT / 'outputs/card-frame-sticker'))
args = parser.parse_args()
color_hex = args.header_color.lstrip('#')
if len(color_hex) != 6:
    parser.error('--header-color must be #RRGGBB')
header_color = tuple(int(color_hex[i:i+2], 16) for i in (0, 2, 4))
source = Image.open(args.input).convert('RGBA')
pixels = np.array(source)
h, w = pixels.shape[:2]
r, g, b, alpha = (pixels[:, :, i] for i in range(4))
dark = (r < 110) & (g < 75) & (b < 65) & (alpha > 200)

# Follow the continuous ink contour, excluding disconnected generation speckles.
remaining = dark.copy()
largest = []
while remaining.any():
    y, x = np.argwhere(remaining)[0]
    queue = deque([(int(x), int(y))])
    remaining[y, x] = False
    component = []
    while queue:
        x, y = queue.popleft()
        component.append((x, y))
        for nx, ny in ((x-1, y), (x+1, y), (x, y-1), (x, y+1)):
            if 0 <= nx < w and 0 <= ny < h and remaining[ny, nx]:
                remaining[ny, nx] = False
                queue.append((nx, ny))
    if len(component) > len(largest):
        largest = component
assert len(largest) > w * 20, 'No continuous card outline found.'
rows = {}
for x, y in largest:
    low, high = rows.get(y, (w, -1))
    rows[y] = (min(low, x), max(high, x))
silhouette = Image.new('L', (w, h))
draw = ImageDraw.Draw(silhouette)
for y, (left, right) in rows.items():
    draw.line((left, y, right, y), fill=255)

# A closed cream region is safe to flatten; ink and blue header remain intact.
blue = (b.astype(float) > r.astype(float) * 1.4) & (b.astype(float) > g.astype(float) * 1.15) & (b > 110)
allowed = (~dark & ~blue & (np.array(silhouette) > 0)).astype('uint8') * 255
region = Image.fromarray(allowed).copy()
ImageDraw.floodfill(region, (w//2, h//2), 128)
interior = np.array(region) == 128
assert interior.sum() > w * h * .45, 'Blank panel region is too small.'
pixels[interior, :3] = (255, 244, 223)

# The header is one enclosed region. Flatten every highlight and shadow to a
# quieter matte blue, including pale glints that a color threshold would miss.
header_region = Image.fromarray(((~dark) & (np.array(silhouette) > 0)).astype('uint8') * 255).copy()
ImageDraw.floodfill(header_region, (w//2, round(h * .10)), 128)
header = np.array(header_region) == 128
assert w * h * .07 < header.sum() < w * h * .22, 'Blue header region is invalid.'
pixels[header, :3] = header_color
pixels[:, :, 3] = 255
opaque = Image.fromarray(pixels)

# Reconstruct a clean, evenly thick white sticker border with transparent exterior.
radius = max(3, round(w * .016))
white_mask = silhouette.filter(ImageFilter.MaxFilter(radius * 2 + 1)).filter(ImageFilter.GaussianBlur(.7))
finished = Image.new('RGBA', (w, h), (255, 255, 255, 0))
finished.putalpha(white_mask)
finished.paste(opaque, (0, 0), silhouette)
finished = finished.resize((402, 800), Image.Resampling.LANCZOS)
destination = Path(args.output)
destination.parent.mkdir(parents=True, exist_ok=True)
finished.save(destination)


def sliced(image, size, multiplier=1.45):
    """Preview the project's Unity Sliced Image at its authored border multiplier."""
    width, height = size
    left, bottom, right, top = (42, 74, 42, 154)
    sx = (0, left, image.width-right, image.width)
    sy = (0, top, image.height-bottom, image.height)
    dx = (0, round(left/multiplier), width-round(right/multiplier), width)
    dy = (0, round(top/multiplier), height-round(bottom/multiplier), height)
    result = Image.new('RGBA', size)
    for row in range(3):
        for column in range(3):
            patch = image.crop((sx[column], sy[row], sx[column+1], sy[row+1]))
            patch = patch.resize((dx[column+1]-dx[column], dy[row+1]-dy[row]), Image.Resampling.LANCZOS)
            result.paste(patch, (dx[column], dy[row]))
    return result


output = Path(args.preview_directory)
output.mkdir(parents=True, exist_ok=True)
sliced(finished, (300, 400)).save(output / 'CardFrame-300x400.png')
preview = Image.new('RGBA', (1000, 620), (44, 48, 57, 255))
preview.alpha_composite(sliced(finished, (300, 400)), (90, 110))
preview.alpha_composite(sliced(finished, (372, 402)), (530, 110))
preview.convert('RGB').save(output / 'nine-slice-preview.png')
assert finished.getpixel((201, 400)) == (255, 244, 223, 255)
assert finished.getpixel((0, 0))[3] == 0
report = {
    'source_dimensions': [w, h], 'final_dimensions': list(finished.size),
    'original_vest_blue_reference': '#3878D0',
    'header_color': '#' + color_hex.upper(), 'header_finish': 'flat_matte_no_highlights',
    'panel_color': '#FFF4DF',
    'alpha_extrema': list(finished.getchannel('A').getextrema()),
    'sprite_border_left_bottom_right_top': [42, 74, 42, 154],
    'pixels_per_unit_multiplier': 1.45,
    'preview_sizes': [[300, 400], [372, 402]],
    'original_meta_preserved': True,
}
(output / 'preparation.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps(report, indent=2))

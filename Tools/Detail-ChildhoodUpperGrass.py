"""Sample the existing middle grass seam into the upper edge; no generated repaint."""
from pathlib import Path
import hashlib
import json
import shutil
import numpy as np
from PIL import Image, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parent.parent
SOURCE = ROOT / 'Assets/Art/StageMaps/Childhood.png'
OUT = ROOT / 'outputs/childhood-upper-grass'
OUT.mkdir(parents=True, exist_ok=True)
backup = OUT / 'Childhood.before.png'
if not backup.exists():
    shutil.copy2(SOURCE, backup)
base = Image.open(backup).convert('RGBA')
assert base.size == (1672, 941)

# Use exactly the source landscape's small leaf strokes, color layers and flowers.
# Turning the central seam over makes its grass tips reach down into the far lane.
strip = ImageOps.flip(base.crop((0, 736, base.width, 778)))
arr = np.array(strip)
rgb = arr[:, :, :3].astype(float)
green = (rgb[:, :, 1] > rgb[:, :, 0] * .91) & (rgb[:, :, 1] > rgb[:, :, 2] * 1.2)
mask = np.zeros(green.shape, dtype=np.uint8)
for x in range(base.width):
    ys = np.flatnonzero(green[:, x])
    if len(ys):
        # Include enclosed white flowers, but not the yellow path outside the grass.
        mask[ys.min():ys.max()+1, x] = 255
strip.putalpha(Image.fromarray(mask).filter(ImageFilter.GaussianBlur(.45)))
strip = strip.resize((base.width, 34), Image.Resampling.LANCZOS)
arr = np.array(strip)
alpha = arr[:, :, 3].astype(float) / 255
row = np.arange(strip.height)[:, None]
alpha *= np.clip((row-1)/8, 0, 1)
# Preserve the original tile edges exactly, tapering the change into both sides.
edge = np.minimum(np.arange(base.width), np.arange(base.width)[::-1])
alpha *= np.clip((edge-3)/24, 0, 1)[None, :]
arr[:, :, 3] = np.rint(alpha*255).astype(np.uint8)
strip = Image.fromarray(arr)
result = base.copy()
result.alpha_composite(strip, (0, 613))
result.save(OUT / 'Childhood.png')

before = np.array(base)
after = np.array(result)
changed = np.any(before != after, axis=2)
ys, xs = np.where(changed)
assert not changed[:613].any() and not changed[647:].any()
assert np.array_equal(before[:, :4], after[:, :4]) and np.array_equal(before[:, -4:], after[:, -4:])
result.crop((0, 590, 1672, 665)).resize((1672, 150)).save(OUT / 'upper-after.png')
comparison = Image.new('RGB', (1672, 300))
comparison.paste(base.crop((0, 590, 1672, 665)).resize((1672, 150)), (0, 0))
comparison.paste(result.crop((0, 590, 1672, 665)).resize((1672, 150)), (0, 150))
comparison.save(OUT / 'comparison.jpg', quality=96)
(OUT / 'validation.json').write_text(json.dumps({
    'sourceHash': hashlib.sha256(backup.read_bytes()).hexdigest(),
    'resultHash': hashlib.sha256((OUT/'Childhood.png').read_bytes()).hexdigest(),
    'size': result.size, 'changedBounds': [int(xs.min()), int(ys.min()), int(xs.max()+1), int(ys.max()+1)],
    'changedPixels': int(changed.sum()), 'tileEdgesUnchanged': True,
    'method': 'Existing middle-seam texture compositing; no AI generation.'
}, ensure_ascii=False, indent=2), encoding='utf-8')
print((OUT / 'validation.json').read_text(encoding='utf-8'))

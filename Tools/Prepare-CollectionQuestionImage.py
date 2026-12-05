"""Clean the generated question PNG; preserve its hook and separate dot.

The project sprite is a white alpha silhouette, tinted by each Unity Image.
This script only prepares the supplied generated bitmap; it creates no font.
"""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
source = Image.open(ROOT / 'outputs/collection-question-image/generated-question.png').convert('RGBA')
alpha = source.getchannel('A').point(lambda v: 255 if v >= 245 else 0)
alpha = alpha.filter(ImageFilter.MedianFilter(15))
alpha.thumbnail((600, 660), Image.Resampling.LANCZOS)
pixels = np.array(alpha) >= 128
visited = np.zeros_like(pixels)
parts = []
for y, x in zip(*np.where(pixels)):
    if visited[y, x]:
        continue
    queue, component = [(y, x)], []
    visited[y, x] = True
    while queue:
        cy, cx = queue.pop()
        component.append((cy, cx))
        for ny, nx in ((cy-1, cx), (cy+1, cx), (cy, cx-1), (cy, cx+1)):
            if 0 <= ny < pixels.shape[0] and 0 <= nx < pixels.shape[1] and pixels[ny, nx] and not visited[ny, nx]:
                visited[ny, nx] = True
                queue.append((ny, nx))
    parts.append(component)
parts.sort(key=len, reverse=True)
assert len(parts) >= 2 and len(parts[1]) > 1000, 'Expected separate hook and dot'
clean = np.zeros_like(pixels, dtype=np.uint8)
for component in parts[:2]:
    for y, x in component:
        clean[y, x] = 255
mask = Image.fromarray(clean).filter(ImageFilter.GaussianBlur(.6))
mask = mask.crop(mask.getbbox())
mask.thumbnail((176, 240), Image.Resampling.LANCZOS)
canvas = Image.new('L', (192, 256))
canvas.paste(mask, ((192-mask.width)//2, (256-mask.height)//2))
sprite = Image.new('RGBA', canvas.size, 'white')
sprite.putalpha(canvas)
path = ROOT / 'Assets/Resources/JourneyUI/CollectionBook/UnknownQuestion.png'
sprite.save(path)
preview = Image.new('RGBA', canvas.size, '#F4E9CD')
tint = Image.new('RGBA', canvas.size, '#BCA277')
tint.putalpha(canvas)
preview.alpha_composite(tint)
preview.save(ROOT / 'outputs/collection-question-image/QuestionPreview.png')
print(f'Saved {path} ({sprite.width}x{sprite.height}); kept two silhouette components.')

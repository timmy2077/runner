"""Export six matte card headers with colors based on the supplied life-stage clothing."""
from pathlib import Path
import hashlib
import json
import re
import subprocess
import sys
import uuid
import zipfile
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'Assets/Resources/JourneyUI/EventChoice/StageFrames'
OUTPUT = ROOT / 'outputs/stage-card-frames'
PALETTE = [
    ('Infancy', '幼儿', '幼儿 (1).png', '#D87078', '#D87078'),
    ('Childhood', '童年', '小孩 (1).png', '#F0D038', '#D4B536'),
    ('Adolescence', '少年', '少年 (1).png', '#3878D0', '#3264A0'),
    ('YoungAdult', '青年', '青年 (1).png', '#406040', '#406040'),
    ('MiddleAge', '中年', '中年 (2) (1).png', '#784028', '#784028'),
    ('OldAge', '老年', '老人 (1).png', '#988880', '#988880'),
]


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


ASSETS.mkdir(parents=True, exist_ok=True)
OUTPUT.mkdir(parents=True, exist_ok=True)
folder_meta = ASSETS.with_suffix('.meta')
if not folder_meta.exists():
    folder_meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n', encoding='utf-8')
base = ROOT / 'Assets/Resources/JourneyUI/EventChoice/CardFrame.png'
base_hash, base_meta_hash = digest(base), digest(base.with_suffix('.png.meta'))
template = base.with_suffix('.png.meta').read_text(encoding='utf-8-sig')
base_pixels = Image.open(base).convert('RGBA')
sheet = Image.new('RGB', (1020, 1000), (43, 47, 55))
draw = ImageDraw.Draw(sheet)
font = ImageFont.truetype(str(ROOT / 'Assets/Fronts/MISANS-NORMAL.TTF'), 25)
small = ImageFont.truetype(str(ROOT / 'Assets/Fronts/MISANS-NORMAL.TTF'), 20)
records = []
for index, (stage, label, source, sampled, color) in enumerate(PALETTE):
    asset = ASSETS / f'CardFrame_{stage}.png'
    preview = OUTPUT / stage
    subprocess.run([
        sys.executable, str(ROOT / 'Tools/Prepare-CardFrameSticker.py'),
        '--output', str(asset), '--header-color', color, '--preview-directory', str(preview),
    ], check=True, stdout=subprocess.DEVNULL)
    meta = asset.with_suffix('.png.meta')
    if not meta.exists():
        text = re.sub(r'^guid: \w+', 'guid: ' + uuid.uuid4().hex, template, flags=re.M)
        text = re.sub(r'    spriteID: \w+', '    spriteID: ' + uuid.uuid4().hex, text)
        meta.write_text(text, encoding='utf-8')
    result = Image.open(asset).convert('RGBA')
    assert result.size == base_pixels.size == (402, 800)
    assert result.getchannel('A').tobytes() == base_pixels.getchannel('A').tobytes()
    assert result.crop((0, 155, 402, 800)).tobytes() == base_pixels.crop((0, 155, 402, 800)).tobytes()
    assert result.getpixel((201, 60))[:3] == tuple(bytes.fromhex(color[1:]))
    assert 'spriteBorder: {x: 42, y: 74, z: 42, w: 154}' in meta.read_text('utf-8')
    card = Image.open(preview / 'CardFrame-300x400.png').convert('RGBA')
    x, y = 20 + (index % 3) * 340, 24 + (index // 3) * 490
    sheet.paste(card, (x, y), card)
    draw.text((x + 150, y + 415), label, font=font, anchor='mt', fill=(248, 243, 230))
    draw.text((x + 150, y + 450), color, font=small, anchor='mt', fill=(192, 199, 210))
    records.append({'stage': stage, 'label': label, 'reference_image': source,
                    'clothing_reference_color': sampled, 'header_color': color,
                    'asset': str(asset.relative_to(ROOT)).replace('\\', '/')})
    print(f'{label}: {asset.name} {color}', flush=True)

assert digest(base) == base_hash and digest(base.with_suffix('.png.meta')) == base_meta_hash
sheet.save(OUTPUT / 'StageFrames-overview.png')
(OUTPUT / 'palette.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf-8')
with zipfile.ZipFile(OUTPUT / 'StageCardFrames.zip', 'w', zipfile.ZIP_DEFLATED) as archive:
    for record in records:
        path = ROOT / record['asset']
        archive.write(path, path.name)
    archive.write(OUTPUT / 'palette.json', 'palette.json')
print('PASS: six frame variants; only header colors differ; alpha, body, dimensions, slicing and original asset preserved.')

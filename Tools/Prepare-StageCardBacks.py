"""Extract original lettering and prepare generated text-free stage backs. Explicit --install only."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import uuid
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/Resources/JourneyUI/CardDeck'
OUT = ROOT / 'outputs/card-stage-backs'
STAGES = ['Infancy', 'Childhood', 'Adolescence', 'YoungAdult', 'MiddleAge', 'OldAge']
LABELS = ['幼年期', '童年期', '少年期', '青年期', '中年期', '老年期']
COLORS = ['#D87078', '#D4B536', '#3264A0', '#406040', '#784028', '#988880']


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def extract(source):
    a = np.array(source.convert('RGB'))
    height, width = a.shape[:2]
    roi = np.zeros((height, width), bool)
    roi[640:930, 65:960] = True
    r, g, b = [a[:, :, i].astype(float) for i in range(3)]
    core = roi & (r > 210) & (g > 220) & (b-r < 40)
    region = np.array(Image.fromarray(core.astype('uint8')*255).filter(ImageFilter.MaxFilter(7))) > 0
    background = np.full((height, width), np.nan, dtype=np.float32)
    blue = roi & (b-r > 60) & (r < 185)
    for distance in [1, 2, 3, 5, 8, 12]:
        for dy, dx in [(0, distance), (0, -distance), (distance, 0), (-distance, 0),
                       (distance, distance), (-distance, -distance)]:
            value = np.roll(r, (dy, dx), (0, 1))
            valid = np.roll(blue, (dy, dx), (0, 1)) & region & np.isnan(background)
            background[valid] = value[valid]
    background = np.nan_to_num(background, nan=100)
    alpha = np.clip((r-background)/(255-background), 0, 1)*region
    alpha[alpha < .03] = 0
    rgba = np.full((height, width, 4), 255, dtype='uint8')
    rgba[:, :, 3] = np.rint(alpha*255).astype('uint8')
    return Image.fromarray(rgba)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    source_path = ART / 'CardBack.png'
    original = OUT / 'CardBackOriginal.png'
    if not original.exists():
        original.write_bytes(source_path.read_bytes())
    if sha(source_path) != sha(original):
        raise RuntimeError('Original blue back changed; preserve current art and review extraction first.')
    source = Image.open(original).convert('RGBA')
    if source.size != (1010, 1558):
        raise RuntimeError('Original source size changed; review lettering bounds first.')
    title = extract(source)
    title.save(OUT / 'CardBackLettering.png')
    title.crop(title.getbbox()).save(OUT / 'TitleInk.png')
    outputs = {ART / 'CardBackLettering.png': OUT / 'CardBackLettering.png'}
    compositions = []
    for stage in STAGES:
        if stage == 'Adolescence':
            compositions.append(source.copy())
            continue
        generated = OUT / 'generated' / (stage + '.png')
        if not generated.exists():
            raise RuntimeError('Missing generated text-free background: ' + str(generated))
        background = Image.open(generated).convert('RGBA').resize(source.size, Image.Resampling.LANCZOS)
        name = 'CardBack' + stage + 'Background.png'
        background.save(OUT / name)
        outputs[ART / name] = OUT / name
        combined = Image.alpha_composite(background, title)
        combined.save(OUT / ('CardBack' + stage + '.png'))
        compositions.append(combined)
    sheet = Image.new('RGB', (1200, 1250), (39, 48, 49))
    draw = ImageDraw.Draw(sheet)
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 22)
    for index, composition in enumerate(compositions):
        composition.thumbnail((365, 563), Image.Resampling.LANCZOS)
        x, y = (index % 3)*400 + 17, (index // 3)*625
        draw.text((x, y+8), LABELS[index]+' · '+COLORS[index], fill=COLORS[index], font=font)
        sheet.paste(composition, (x, y+45), composition)
    sheet.save(OUT / 'SixStageBacks.png')
    manifest_path = OUT / 'installed-hashes.json'
    installed = json.loads(manifest_path.read_text()) if manifest_path.exists() else {}
    if args.install:
        template = Path(str(source_path)+'.meta').read_text(encoding='utf-8-sig')
        for destination, prepared in outputs.items():
            if destination.exists() and sha(destination) not in (sha(prepared), installed.get(destination.name)):
                raise RuntimeError('Preserve newer user edit: ' + str(destination))
        for destination, prepared in outputs.items():
            destination.write_bytes(prepared.read_bytes())
            meta = Path(str(destination)+'.meta')
            if not meta.exists():
                text = re.sub(r'(?m)^guid: .*', 'guid: '+uuid.uuid4().hex, template)
                text = re.sub(r'(?m)^(\s*)spriteID: .*', lambda m: m[1]+'spriteID: '+uuid.uuid4().hex, text)
                meta.write_text(text, encoding='utf-8')
            installed[destination.name] = sha(destination)
        manifest_path.write_text(json.dumps(installed, indent=2), encoding='utf-8')
    (OUT / 'manifest.json').write_text(json.dumps({
        'sourceSha256': sha(original), 'titleBounds': title.getbbox(), 'size': source.size,
        'model': 'gpt-image-2.5-sunburst', 'installed': args.install,
        'backgrounds': [path.name for path in outputs if 'Background' in path.name],
        'blueBackPreserved': True,
    }, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Prepared five text-free backgrounds plus original transparent white lettering. Installed:', args.install)


if __name__ == '__main__':
    main()

"""Resize the five supplied head drawings; --install explicitly updates existing Sprites."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageChops
import argparse, hashlib, json, shutil, zipfile

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/provided-heads-150x150'
ART = ROOT / 'Assets/Resources/JourneyUI/LevelHUD'
SOURCES = {'OldAge': 40, 'Youth': 39, 'Adolescence': 36, 'MiddleAge': 35, 'Infancy': 33}

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--install', action='store_true')
    parser.add_argument('--source-dir', type=Path, default=Path('C:/Users/chensiman/Downloads'))
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT / 'before-install'
    backup.mkdir(exist_ok=True)
    childhood = sha(ART / 'HeadChildhood.png')
    report = {}
    for stage, number in SOURCES.items():
        src = args.source_dir / f'image-0 ({number}).png'
        im = Image.open(src).convert('RGBA')
        # Keep the central head, discard disconnected background specks,
        # and preserve the antialiased edge around its existing white outline.
        mask = im.getchannel('A').point(lambda a: 255 if a >= 128 else 0)
        seed = (im.width // 2, im.height // 2)
        assert mask.getpixel(seed) == 255, f'Head center is transparent: {src}'
        ImageDraw.floodfill(mask, seed, 128, thresh=0)
        mask = mask.point(lambda a: 255 if a == 128 else 0).filter(ImageFilter.MaxFilter(7))
        im.putalpha(ImageChops.multiply(im.getchannel('A'), mask))
        im = im.crop(im.getchannel('A').getbbox())
        im.thumbnail((116, 110), Image.Resampling.LANCZOS)
        canvas = Image.new('RGBA', (150, 150))
        canvas.alpha_composite(im, ((150-im.width)//2, (150-im.height)//2))
        dst = OUT / f'Head{stage}.png'
        canvas.save(dst)
        target = ART / dst.name
        old = backup / dst.name
        if not old.exists():
            shutil.copy2(target, old)
        report[dst.name] = {'source': str(src), 'source_sha256': sha(src),
                            'image_sha256': sha(dst), 'meta_sha256': sha(target.with_suffix('.png.meta'))}
    if args.install:
        # Validate every destination before making any project changes.
        for name in report:
            if sha(ART/name) not in (sha(backup/name), sha(OUT/name)):
                raise RuntimeError(f'Preserve newer user edit: {name}')
        for name, data in report.items():
            shutil.copy2(OUT/name, ART/name)
            assert sha((ART/name).with_suffix('.png.meta')) == data['meta_sha256']
    assert sha(ART/'HeadChildhood.png') == childhood
    report['installed'] = args.install
    (OUT/'validation.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    sheet = Image.new('RGB', (750, 180), '#65858a')
    for i, stage in enumerate(SOURCES):
        im = Image.open(OUT/f'Head{stage}.png')
        sheet.paste(im, (i*150, 0), im)
        ImageDraw.Draw(sheet).text((i*150+30, 156), stage, fill='white')
    sheet.save(OUT/'preview.png')
    with zipfile.ZipFile(OUT/'HeadAvatars-150x150.zip', 'w', zipfile.ZIP_DEFLATED) as archive:
        for stage in SOURCES:
            p = OUT/f'Head{stage}.png'
            archive.write(p, p.name)
    print('Prepared five 150x150 RGBA heads. Childhood unchanged. Installed:', args.install)

if __name__ == '__main__':
    main()

"""Explicitly resize the six card item icons; retain canvas, alpha, GUID and UI layout."""
import argparse
import hashlib
import json
import re
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/Resources/JourneyUI/CardDeck'
OUT = ROOT / 'outputs/card-item-icon-optimization'
NAMES = ['奶瓶', '风车', '足球', '电脑', '公文包', '拐杖']


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT / 'originals'
    backup.mkdir(exist_ok=True)
    records = []
    protected = {str(p.relative_to(ROOT)): sha(p) for p in ART.iterdir()
                 if p.is_file() and p.name not in {n+s for n in NAMES for s in ['.png', '.png.meta']}}
    sheet = Image.new('RGBA', (6*280, 280), '#F6ECD7')
    for index, name in enumerate(NAMES):
        path = ART / (name+'.png')
        meta = path.with_suffix('.png.meta')
        old = Image.open(path).convert('RGBA')
        if old.size != (1024, 1024):
            raise RuntimeError(f'{name}: expected original 1024x1024; preserve subsequent edits.')
        original_meta = meta.read_text(encoding='utf-8-sig')
        guid = re.search(r'^guid: (\w+)', original_meta, re.M)[1]
        resized = old.resize((256, 256), Image.Resampling.LANCZOS)
        destination = OUT / path.name
        resized.save(destination, optimize=True)
        revised_meta = re.sub(r'(?m)^(\s*maxTextureSize:) \d+', r'\g<1> 256', original_meta)
        for src in [path, meta]:
            saved = backup / src.name
            if saved.exists() and sha(saved) != sha(src):
                raise RuntimeError(f'Backup mismatch: {src.name}; preserve existing backup.')
            if not saved.exists():
                saved.write_bytes(src.read_bytes())
        if args.install:
            path.write_bytes(destination.read_bytes())
            meta.write_text(revised_meta, encoding='utf-8', newline='\n')
            assert re.search(r'^guid: (\w+)', meta.read_text(), re.M)[1] == guid
        records.append(dict(name=name, before=list(old.size), after=list(resized.size),
                            original_bytes=(backup/path.name).stat().st_size,
                            optimized_bytes=destination.stat().st_size, guid=guid,
                            rgba_bytes_before=1024*1024*4, rgba_bytes_after=256*256*4))
        sheet.alpha_composite(resized, (index*280+12, 0))
        ImageDraw.Draw(sheet).text((index*280+80, 259), f'{index+1} / 256 x 256', fill='#664B31')
    for relative, digest in protected.items():
        assert sha(ROOT / relative) == digest, f'Unrelated card asset changed: {relative}'
    sheet.convert('RGB').save(OUT/'SixItemIcons.png')
    report = dict(installed=args.install, icons=records, unchanged_other_assets=len(protected),
                  rgba_total_before=sum(r['rgba_bytes_before'] for r in records),
                  rgba_total_after=sum(r['rgba_bytes_after'] for r in records),
                  source_bytes_before=sum(r['original_bytes'] for r in records),
                  source_bytes_after=sum(r['optimized_bytes'] for r in records))
    (OUT/'optimization.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({k:v for k,v in report.items() if k!='icons'}))


if __name__ == '__main__':
    main()

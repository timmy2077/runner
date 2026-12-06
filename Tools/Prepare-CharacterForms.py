"""Record source frame geometry and prepare pose sheets without changing authored assets."""
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
DEFINITIONS = json.loads((ROOT / 'Tools/CharacterFormDefinitions.json').read_text(encoding='utf-8'))
ACTION_NAMES = {'待机': 'Idle', '跑步': 'Run', '跳跃': 'Jump', '滑铲': 'Slide', '切近道': 'LaneNear', '切远道': 'LaneFar'}


def main():
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 20)
    for form in DEFINITIONS['forms']:
        base = ROOT / 'Assets/Sprite/角色动画' / form['stage']
        out = ROOT / 'outputs/character-forms' / form['id']; out.mkdir(parents=True, exist_ok=True)
        snapshot = out / 'source-baseline.json'
        if snapshot.exists():
            raise RuntimeError(f'Baseline already exists; refusing to replace: {snapshot}')
        original_hashes = {str(p.relative_to(ROOT)).replace('\\', '/'): hashlib.sha256(p.read_bytes()).hexdigest()
            for d in base.iterdir() if d.is_dir() for p in (d / '普通形态').rglob('*') if p.is_file()}
        actions = []
        for action, english in ACTION_NAMES.items():
            files = sorted((base / action / '普通形态').glob('*.png'))
            if not files:
                continue
            frames = []
            cols = 4 if len(files) > 1 else 1; rows = math.ceil(len(files) / cols)
            sheet = Image.new('RGB', (cols * 512, rows * 512), (48, 215, 175))
            preview = Image.new('RGB', (cols * 256, rows * 280), (230, 234, 239)); draw = ImageDraw.Draw(preview)
            for i, file in enumerate(files):
                im = Image.open(file).convert('RGBA'); bounds = im.getchannel('A').getbbox()
                frames.append({'original': str(file.relative_to(ROOT)).replace('\\', '/'), 'size': im.size, 'bbox': bounds})
                sheet.paste(im, ((i % cols) * 512 + (512 - im.width) // 2,
                    (i // cols) * 512 + (512 - im.height) // 2), im)
                thumb = im.copy(); thumb.thumbnail((246, 242))
                preview.paste(thumb, ((i % cols) * 256 + (256 - thumb.width) // 2, (i // cols) * 280 + 4), thumb)
                draw.text(((i % cols) * 256 + 12, (i // cols) * 280 + 248), f'{action} {i+1:02}', font=font, fill=(35, 45, 55))
            sheet.save(out / f'{english}-poses.png'); preview.save(out / f'{english}-reference.png')
            actions.append({'action': action, 'name': english, 'count': len(files), 'cols': cols, 'rows': rows, 'frames': frames})
        snapshot.write_text(json.dumps({'definition': form, 'model': DEFINITIONS['model'], 'actions': actions,
            'originalHashes': original_hashes}, ensure_ascii=False, indent=2), encoding='utf-8')
        print(form['id'], ', '.join(f"{a['name']}={a['count']}" for a in actions), 'original files:', len(original_hashes))


if __name__ == '__main__':
    main()

"""Slice approved student sheets, match existing sprite geometry, and clone animation assets."""
import hashlib
import json
import re
import uuid
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / 'Assets/Sprite/角色动画/少年动画'
OUT = ROOT / 'outputs/student-form-animation'
SOURCE = Path('C:/Users/chensiman/Downloads/image-0 (11).png')
NAMES = {'待机': 'Idle', '跑步': 'Run', '跳跃': 'Jump', '滑铲': 'Slide', '切近道': 'LaneNear', '切远道': 'LaneFar'}


def guid(path):
    return re.search(r'^guid: ([a-f0-9]{32})', path.read_text(encoding='utf-8-sig'), re.M)[1]


def folder(path):
    path.mkdir(parents=True, exist_ok=True)
    meta = Path(str(path) + '.meta')
    if not meta.exists():
        meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def largest(mask):
    # Four-connected components without requiring a separate CV installation.
    height, width = mask.shape
    remaining = mask.ravel().copy(); biggest = []
    for seed in np.flatnonzero(remaining):
        if not remaining[seed]:
            continue
        stack = [int(seed)]; remaining[seed] = False; component = []
        while stack:
            at = stack.pop(); component.append(at); x = at % width
            neighbors = []
            if x: neighbors.append(at - 1)
            if x < width - 1: neighbors.append(at + 1)
            if at >= width: neighbors.append(at - width)
            if at < width * (height - 1): neighbors.append(at + width)
            for neighbor in neighbors:
                if remaining[neighbor]:
                    remaining[neighbor] = False; stack.append(neighbor)
        if len(component) > len(biggest): biggest = component
    if not biggest:
        raise ValueError('No character detected')
    result = np.zeros(mask.size, dtype=np.uint8); result[biggest] = 255
    return np.array(Image.fromarray(result.reshape(mask.shape)).filter(ImageFilter.MaxFilter(3))) > 0


def cutout(im, mint=True):
    rgba_input = np.array(im.convert('RGBA'))
    if (rgba_input[:, :, 3] < 10).mean() > .05:
        mask = largest(rgba_input[:, :, 3] > 48)
        rgba_input[~mask] = 0
        rgba_input[rgba_input[:, :, 3] < 12] = 0
        result = Image.fromarray(rgba_input)
        return result.crop(result.getchannel('A').getbbox())
    arr = np.array(im.convert('RGB')).astype(np.int16)
    if mint:
        background = (arr[:, :, 1] > arr[:, :, 0] + 25) & (arr[:, :, 2] > arr[:, :, 0] + 15) & (arr[:, :, 1] > arr[:, :, 2] + 12)
    else:
        # Cream source paper is not the white sticker border.
        corner = np.median(np.concatenate([arr[:24, :24].reshape(-1, 3), arr[:24, -24:].reshape(-1, 3)]), axis=0)
        background = np.linalg.norm(arr - corner, axis=2) < 23
    foreground = largest(~background) & ~background
    alpha = foreground.astype(np.uint8) * 255
    rgba = np.dstack([arr.astype(np.uint8), alpha])
    rgba[alpha == 0, :3] = 0
    result = Image.fromarray(rgba)
    bbox = result.getchannel('A').getbbox()
    assert bbox and bbox[2] - bbox[0] > 35 and bbox[3] - bbox[1] > 35
    return result.crop(bbox)


def replace_meta(source, target):
    text = source.read_text(encoding='utf-8-sig')
    new = uuid.uuid4().hex
    text = re.sub(r'^guid: [a-f0-9]{32}', 'guid: ' + new, text, count=1, flags=re.M)
    text = re.sub(r'spriteID: [a-f0-9]{32}', 'spriteID: ' + uuid.uuid4().hex, text)
    target.write_text(text, encoding='utf-8')
    return new


def write_previews(previews):
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 22)
    def place(frame, action, stage, center, floor):
        meta = next((BASE / action / '学生形态').glob('*.png.meta')).read_text(encoding='utf-8')
        ppu = float(re.search(r'spritePixelsToUnits: ([\d.]+)', meta)[1])
        box = frame.getchannel('A').getbbox()
        sprite = frame.crop(box)
        # The original actions use different texture resolutions/PPU. Preview world size.
        size = (round(sprite.width * 100 / ppu), round(sprite.height * 100 / ppu))
        sprite = sprite.resize(size, Image.Resampling.LANCZOS)
        stage.paste(sprite, (center - sprite.width // 2, floor - sprite.height), sprite)
    for action, frames in previews.items():
        gifs = []
        for frame in frames:
            stage = Image.new('RGB', (360, 380), (233, 237, 241))
            place(frame, action, stage, 180, 335)
            ImageDraw.Draw(stage).text((180, 350), action, font=font, fill=(50, 55, 65), anchor='mt')
            gifs.append(stage)
        gifs[0].save(OUT / f'{NAMES[action]}-preview.gif', save_all=True, append_images=gifs[1:], duration=84 if len(gifs)==12 else 100, loop=0)
    combined = []
    actions = list(NAMES)
    for i in range(12):
        stage = Image.new('RGB', (1080, 760), (233, 237, 241)); draw = ImageDraw.Draw(stage)
        for cell, action in enumerate(actions):
            frames = previews[action]; frame = frames[min(len(frames)-1, int(i*len(frames)/12))]
            center = (cell%3)*360 + 180; floor = (cell//3)*380 + 335
            place(frame, action, stage, center, floor)
            draw.text((center, floor+15), action, font=font, fill=(50, 55, 65), anchor='mt')
        combined.append(stage)
    combined[0].save(OUT / 'Student-all-actions.gif', save_all=True, append_images=combined[1:], duration=100, loop=0)
    combined[0].save(OUT / 'Student-preview.png')


def main():
    metrics = json.loads((OUT / 'reference-metrics.json').read_text(encoding='utf-8'))
    for action, name in NAMES.items():
        target = BASE / action / '学生形态'
        if target.exists():
            raise RuntimeError(f'Refusing to overwrite existing authored assets: {target}')
        if action != '待机' and not (OUT / f'{name}-student-sheet.png').exists():
            raise RuntimeError(f'Missing sheet: {name}')
    mapping = {}; report = []; previews = {}
    for action, name in NAMES.items():
        folder(BASE / action / '学生形态')
        sheet = Image.open(OUT / f'{name}-student-sheet.png') if action != '待机' else None
        frames = metrics[action]; cols = 4; rows = (len(frames) + 3) // 4
        final_frames = []
        for i, item in enumerate(frames):
            original = BASE / action / '普通形态' / Path(item['path']).name
            assert Image.open(original).size == tuple(item['size'])
            if sheet is not None:
                x, y = i % cols, i // cols
                cell = sheet.crop((round(x * sheet.width / cols), round(y * sheet.height / rows),
                    round((x + 1) * sheet.width / cols), round((y + 1) * sheet.height / rows)))
                sprite = cutout(cell)
            else:
                sprite = cutout(Image.open(SOURCE), mint=False)
            box = item['bbox']; width, height = box[2] - box[0], box[3] - box[1]
            resized = sprite.resize((width, height), Image.Resampling.LANCZOS)
            canvas = Image.new('RGBA', tuple(item['size']))
            canvas.paste(resized, (box[0], box[1]))
            assert canvas.getchannel('A').getbbox() == tuple(box), (action, i, canvas.getbbox(), box)
            target = BASE / action / '学生形态' / f'BoyStudent{name}_{i+1:02d}.png'
            canvas.save(target)
            meta = Path(str(target) + '.meta')
            mapping[guid(Path(str(original) + '.meta'))] = replace_meta(Path(str(original) + '.meta'), meta)
            report.append({'action': action, 'frame': i + 1, 'original': str(original.relative_to(ROOT)),
                'student': str(target.relative_to(ROOT)), 'canvas': item['size'], 'alphaBounds': box,
                'sourceSha256': hashlib.sha256(original.read_bytes()).hexdigest()})
            final_frames.append(canvas)
        previews[action] = final_frames
    # Retain all timing, looping, key bindings, state-machine parameters and transitions.
    clip_folder = BASE / '动画片段/学生形态'; folder(clip_folder)
    for source in sorted((BASE / '动画片段/普通形态').glob('*.anim')):
        target = clip_folder / source.name
        text = source.read_text(encoding='utf-8-sig')
        for before, after in mapping.items():
            text = text.replace(before, after)
        target.write_text(text, encoding='utf-8')
        mapping[guid(Path(str(source) + '.meta'))] = replace_meta(Path(str(source) + '.meta'), Path(str(target) + '.meta'))
    ctrl_folder = BASE / '动画控制器/学生形态'; folder(ctrl_folder)
    source = BASE / '动画控制器/普通形态/Resources/JourneyArt/BoyLocomotion.controller'
    target = ctrl_folder / 'BoyStudentLocomotion.controller'
    text = source.read_text(encoding='utf-8-sig')
    for before, after in mapping.items():
        text = text.replace(before, after)
    text = text.replace('m_Name: BoyLocomotion', 'm_Name: BoyStudentLocomotion', 1)
    target.write_text(text, encoding='utf-8')
    replace_meta(Path(str(source) + '.meta'), Path(str(target) + '.meta'))
    # Preview files stay outside Assets so only production resources are imported.
    write_previews(previews)
    (OUT / 'installed-frames.json').write_text(json.dumps({'frames': report, 'guidMapping': mapping,
        'count': len(report), 'animationClips': 10}, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f'Installed {len(report)} transparent sprites, 10 animation clips and student controller.')


if __name__ == '__main__':
    main()

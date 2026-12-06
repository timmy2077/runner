"""Install separate form sprites/clips/controllers from approved generated sheets."""
import argparse
import hashlib
import importlib.util
import json
import math
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('student_asset_helpers', ROOT / 'Tools/Build-StudentAnimations.py')
helpers = importlib.util.module_from_spec(spec); spec.loader.exec_module(helpers)
DEFINITIONS = json.loads((ROOT / 'Tools/CharacterFormDefinitions.json').read_text(encoding='utf-8'))


def opaque_shape(im, source=False):
    """Remove backdrop/specks, smooth alpha and decontaminate only the white outer stroke."""
    rgba = np.array(im.convert('RGBA')); rgb = rgba[:, :, :3].astype(np.int16)
    has_alpha = (rgba[:, :, 3] < 16).mean() > .05
    if has_alpha:
        valid = rgba[:, :, 3] >= 96
    elif source:  # The supplied frog reference has its black background baked in.
        raw = Image.fromarray((np.max(rgb, axis=2) > 75).astype(np.uint8) * 255)
        raw = raw.filter(ImageFilter.MedianFilter(3))
        outside = raw.copy(); ImageDraw.floodfill(outside, (0, 0), 128, thresh=0)
        valid = np.array(outside) != 128
    else:
        bg = ((rgb[:, :, 1] > rgb[:, :, 0] + 25) & (rgb[:, :, 2] > rgb[:, :, 0] + 15)
            & (rgb[:, :, 1] > rgb[:, :, 2] + 12))
        valid = ~bg
    # A single connected character, with holes between limbs left transparent.
    keep = helpers.largest(valid) & valid
    mask = Image.fromarray(keep.astype(np.uint8) * 255)
    mask = mask.filter(ImageFilter.MedianFilter(3)).filter(ImageFilter.GaussianBlur(.65))
    hi = mask.resize((im.width * 4, im.height * 4), Image.Resampling.BICUBIC).point(lambda x: 255 if x >= 128 else 0)
    alpha = np.array(hi.resize(im.size, Image.Resampling.LANCZOS)); alpha[alpha < 4] = 0; alpha[alpha > 251] = 255
    interior = np.array(Image.fromarray(alpha).filter(ImageFilter.MinFilter(5)))
    rgba[:, :, 3] = alpha
    rgba[(alpha > 0) & (interior < 245), :3] = 255  # Remove mint/black contamination in the white stroke.
    rgba[alpha == 0] = 0
    result = Image.fromarray(rgba); box = result.getchannel('A').getbbox()
    if not box or box[2] - box[0] < 45 or box[3] - box[1] < 45:
        raise RuntimeError('Missing or truncated character in generated cell')
    return result.crop(box)


def load_baseline(definition):
    out = ROOT / 'outputs/character-forms' / definition['id']
    return out, json.loads((out / 'source-baseline.json').read_text(encoding='utf-8'))


def verify_originals(baseline):
    for relative, expected in baseline['originalHashes'].items():
        if hashlib.sha256((ROOT / relative).read_bytes()).hexdigest() != expected:
            raise RuntimeError(f'Original asset changed since preparation: {relative}')


def aligned_frames(definition, action, out):
    sheet = Image.open(out / f"{action['name']}-generated.png") if action['name'] != 'Idle' else None
    result = []
    for i, source_frame in enumerate(action['frames']):
        if sheet is None:
            cut = opaque_shape(Image.open(definition['source']), source=True)
        else:
            x, y = i % action['cols'], i // action['cols']
            cell = sheet.crop((round(x * sheet.width / action['cols']), round(y * sheet.height / action['rows']),
                round((x + 1) * sheet.width / action['cols']), round((y + 1) * sheet.height / action['rows'])))
            cut = opaque_shape(cell)
        box = source_frame['bbox']; target_size = (box[2] - box[0], box[3] - box[1])
        sprite = cut.resize(target_size, Image.Resampling.LANCZOS)
        # Ensure filtering introduces no low-alpha specks beyond the measured bounds.
        array = np.array(sprite); array[:, :, 3][array[:, :, 3] < 3] = 0
        sprite = Image.fromarray(array)
        canvas = Image.new('RGBA', tuple(source_frame['size'])); canvas.paste(sprite, (box[0], box[1]))
        if canvas.getchannel('A').getbbox() != tuple(box):
            raise RuntimeError(f"Visible size mismatch: {definition['id']}/{action['name']}/{i+1}")
        result.append(canvas)
    return result


def previews(definition, baseline, out):
    """Use the actual full canvas and pivot; GIF does not recenter moving poses."""
    base = ROOT / 'Assets/Sprite/角色动画' / definition['stage']
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 22)
    actions = baseline['actions']; images = {}; timing = {}
    for action in actions:
        folder = base / action['action'] / definition['form']
        files = sorted(folder.glob('*.png'))
        if not files:
            if action['name'] != 'Idle' and not (out / f"{action['name']}-generated.png").exists():
                continue
            frames = aligned_frames(definition, action, out)
        else:
            frames = [Image.open(f).convert('RGBA') for f in files]
        images[action['name']] = frames
        clip_path = base / '动画片段/普通形态' / f"{action['action']}.anim"
        text = clip_path.read_text(encoding='utf-8-sig') if clip_path.exists() else ''
        end = float(re.search(r'm_StopTime: ([\d.]+)', text)[1]) if text else .8
        timing[action['name']] = max(20, round(end / len(frames) * 1000))
    def place(stage, frame, action, center, floor):
        original_meta = Path(str(ROOT / action['frames'][0]['original']) + '.meta').read_text(encoding='utf-8-sig')
        ppu = float(re.search(r'spritePixelsToUnits: ([\d.]+)', original_meta)[1])
        pivot = re.search(r'spritePivot: \{x: ([\d.]+), y: ([\d.]+)\}', original_meta)
        px, py = float(pivot[1]), float(pivot[2]); scale = 92 / ppu
        resized = frame.resize((round(frame.width * scale), round(frame.height * scale)), Image.Resampling.LANCZOS)
        stage.paste(resized, (round(center - frame.width * px * scale), round(floor - frame.height * (1 - py) * scale)), resized)
    for action in actions:
        if action['name'] not in images: continue
        gifs = []
        for frame in images[action['name']]:
            stage = Image.new('RGB', (360, 380), (231, 235, 240))
            place(stage, frame, action, 180, 330)
            ImageDraw.Draw(stage).text((180, 350), action['action'], font=font, fill=(45, 50, 60), anchor='mt'); gifs.append(stage)
        gifs[0].save(out / f"{action['name']}-preview.gif", save_all=True, append_images=gifs[1:], duration=timing[action['name']], loop=0)
    available = [a for a in actions if a['name'] in images]; rows = math.ceil(len(available) / 3)
    combined = []
    for tick in range(20):
        stage = Image.new('RGB', (1080, rows * 380), (231, 235, 240)); draw = ImageDraw.Draw(stage)
        for i, action in enumerate(available):
            frames = images[action['name']]; frame = frames[min(len(frames)-1, int(tick * len(frames) / 20))]
            center = i % 3 * 360 + 180; floor = i // 3 * 380 + 330
            place(stage, frame, action, center, floor)
            draw.text((center, floor + 20), action['action'], font=font, fill=(45, 50, 60), anchor='mt')
        combined.append(stage)
    if combined:
        combined[0].save(out / 'All-actions-preview.gif', save_all=True, append_images=combined[1:], duration=80, loop=0)
        combined[0].save(out / 'Overview.png')


def install(definition):
    out, baseline = load_baseline(definition); verify_originals(baseline)
    base = ROOT / 'Assets/Sprite/角色动画' / definition['stage']; form = definition['form']
    # Preflight the whole form before making any production directories.
    for action in baseline['actions']:
        if (base / action['action'] / form).exists(): raise RuntimeError(f'Already authored: {action["action"]}/{form}')
        if action['name'] != 'Idle' and not (out / f"{action['name']}-generated.png").exists(): raise RuntimeError(f'Missing sheet {action["name"]}')
    mapping = {}; report = []; prepared = {}
    for action in baseline['actions']: prepared[action['name']] = aligned_frames(definition, action, out)
    for action in baseline['actions']:
        destination = base / action['action'] / form; helpers.folder(destination)
        for i, (source_frame, frame) in enumerate(zip(action['frames'], prepared[action['name']])):
            original = ROOT / source_frame['original']; target = destination / f"{definition['prefix']}{action['name']}_{i+1:02d}.png"
            frame.save(target)
            mapping[helpers.guid(Path(str(original) + '.meta'))] = helpers.replace_meta(Path(str(original) + '.meta'), Path(str(target) + '.meta'))
            report.append({'original': str(original.relative_to(ROOT)).replace('\\', '/'),
                'variant': str(target.relative_to(ROOT)).replace('\\', '/'), 'action': action['action'],
                'frame': i + 1, 'canvas': source_frame['size'], 'alphaBounds': source_frame['bbox']})
    target_clips = base / '动画片段' / form; helpers.folder(target_clips)
    clip_sources = sorted((base / '动画片段/普通形态').glob('*.anim'))
    for source in clip_sources:
        target = target_clips / source.name; text = source.read_text(encoding='utf-8-sig')
        for old, new in mapping.items(): text = text.replace(old, new)
        target.write_text(text, encoding='utf-8')
        mapping[helpers.guid(Path(str(source) + '.meta'))] = helpers.replace_meta(Path(str(source) + '.meta'), Path(str(target) + '.meta'))
    controllers = list((base / '动画控制器/普通形态').glob('*.controller')); assert len(controllers) == 1
    source = controllers[0]; dest = base / '动画控制器' / form; helpers.folder(dest)
    controller = dest / f"{definition['prefix']}Locomotion.controller"; text = source.read_text(encoding='utf-8-sig')
    for old, new in mapping.items(): text = text.replace(old, new)
    # Controller root can be Unicode escaped; preserve all state names and parameters.
    text = re.sub(r'(AnimatorController:\n(?:.*\n)*?  m_Name:) [^\n]+', r'\1 ' + definition['prefix'] + 'Locomotion', text, count=1)
    controller.write_text(text, encoding='utf-8'); helpers.replace_meta(Path(str(source) + '.meta'), Path(str(controller) + '.meta'))
    (out / 'installed-frames.json').write_text(json.dumps({'definition': definition, 'frames': report, 'guidMapping': mapping,
        'count': len(report), 'clipCount': len(clip_sources), 'controller': str(controller.relative_to(ROOT)).replace('\\', '/'),
        'originalController': str(source.relative_to(ROOT)).replace('\\', '/')}, ensure_ascii=False, indent=2), encoding='utf-8')
    previews(definition, baseline, out); verify_originals(baseline)
    print(f"Installed {definition['id']}: {len(report)} transparent sprites, {len(clip_sources)} clips and one independent controller.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--id', choices=[f['id'] for f in DEFINITIONS['forms']])
    parser.add_argument('--preview-only', action='store_true')
    args = parser.parse_args()
    for definition in DEFINITIONS['forms']:
        if args.id and args.id != definition['id']: continue
        if args.preview_only:
            out, baseline = load_baseline(definition); previews(definition, baseline, out)
        else: install(definition)


if __name__ == '__main__': main()

"""Prepare editable opening sprites from approved generated in-betweens.

Run explicitly; never invoked automatically by the editor or runtime.
"""
from pathlib import Path
from collections import deque
import hashlib
import json
import math
import re
import uuid
import zipfile

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

PROJECT = Path(__file__).resolve().parents[1]
WORK = PROJECT / 'outputs/图鉴开书动画'
ASSET_ROOT = PROJECT / 'Assets/Resources/JourneyUI/CollectionBook'
FRAMES = ASSET_ROOT / 'OpeningFrames'
CANVAS = (1792, 1408)


def largest_component(mask):
    remaining = mask.copy()
    best = []
    height, width = mask.shape
    for y, x in zip(*np.nonzero(mask)):
        if not remaining[y, x]:
            continue
        queue = deque([(int(y), int(x))])
        remaining[y, x] = False
        part = []
        while queue:
            cy, cx = queue.popleft()
            part.append((cy, cx))
            for yy, xx in ((cy-1, cx), (cy+1, cx), (cy, cx-1), (cy, cx+1)):
                if 0 <= yy < height and 0 <= xx < width and remaining[yy, xx]:
                    remaining[yy, xx] = False
                    queue.append((yy, xx))
        if len(part) > len(best):
            best = part
    result = np.zeros(mask.shape, bool)
    if best:
        yy, xx = zip(*best)
        result[yy, xx] = True
    return result


def clean_alpha(image):
    rgba = np.asarray(image.convert('RGBA')).copy()
    alpha = rgba[:, :, 3]
    if alpha.min() == 255:
        maximum = rgba[:, :, :3].max(axis=2)
        flood = Image.fromarray((maximum < 190).astype(np.uint8)*255)
        for point in ((0, 0), (image.width-1, 0), (0, image.height-1), (image.width-1, image.height-1)):
            if flood.getpixel(point) == 255:
                ImageDraw.floodfill(flood, point, 128)
        core = largest_component(np.asarray(flood) != 128)
        near = np.asarray(Image.fromarray(core.astype(np.uint8)*255).filter(ImageFilter.MaxFilter(5))) > 0
        fringe = near & ~core & (maximum > 8)
        alpha[:] = 0
        alpha[core] = 255
        alpha[fringe] = np.clip(np.rint(maximum[fringe].astype(float)/250*255), 0, 255).astype(np.uint8)
        colors = rgba[:, :, :3].astype(float)
        colors[fringe] *= (255/np.maximum(alpha[fringe].astype(float), 1))[:, None]
        rgba[:, :, :3] = np.clip(np.rint(colors), 0, 255).astype(np.uint8)
    else:
        core = largest_component(alpha >= 128)
        near = np.asarray(Image.fromarray(core.astype(np.uint8)*255).filter(ImageFilter.MaxFilter(5))) > 0
        alpha[~near] = 0
        alpha[alpha < 5] = 0
        alpha[alpha > 250] = 255
    rgba[alpha == 0, :3] = 0
    return Image.fromarray(rgba)


def core_bounds(image):
    return image.getchannel('A').point(lambda a: 255 if a >= 128 else 0).getbbox()


def paper_band(image, spine):
    """Measure the exposed cream strip near the fixed right edge."""
    arr = np.asarray(image).astype(float)
    red, green, blue, alpha = (arr[:, :, i] for i in range(4))
    mask = (red > 205) & (green > 170) & (blue > 90) & (red-blue > 12) & (green-blue > 8) & (alpha > 180)
    box = core_bounds(image)
    page_width = box[2] - spine
    measurements = []
    for ratio in (0.90, 0.92, 0.94):
        x = min(image.width-1, round(spine + ratio*page_width))
        ys = np.flatnonzero(mask[:, x])
        if len(ys) > 40:
            measurements.append((float(np.quantile(ys, .01)), float(np.quantile(ys, .99))))
    # Some generated frames have a much wider shaded outer page stack.
    # Sample farther inside the paper before falling back to the silhouette.
    if not measurements:
        for ratio in (0.70, 0.75, 0.80):
            x = min(image.width-1, round(spine + ratio*page_width))
            ys = np.flatnonzero(mask[:, x])
            if len(ys) > 40:
                measurements.append((float(np.quantile(ys, .01)), float(np.quantile(ys, .99))))
    if not measurements:
        return float(box[1]), float(box[3])
    return tuple(np.median(measurements, axis=0))


def right_page_band(image, spine):
    alpha = np.asarray(image.getchannel('A'))
    right = core_bounds(image)[2]
    measurements = []
    for ratio in (.60, .65, .70):
        x = min(image.width-1, round(spine + ratio*(right-spine)))
        ys = np.flatnonzero(alpha[:, x] >= 128)
        if len(ys):
            measurements.append((int(ys[0]), int(ys[-1])))
    return tuple(np.median(measurements, axis=0))


def endpoint(name):
    with Image.open(WORK / f'{name}_aligned.png') as image:
        result = Image.new('RGBA', CANVAS)
        result.alpha_composite(image.convert('RGBA'), (0, 160))
        return result


def checker(size):
    result = Image.new('RGB', size, '#eeeae4')
    draw = ImageDraw.Draw(result)
    for y in range(0, size[1], 24):
        for x in range(0, size[0], 24):
            if (x//24 + y//24) % 2:
                draw.rectangle((x, y, x+23, y+23), fill='#d4d0ca')
    return result


def sprite_meta(path):
    meta = Path(str(path)+'.meta')
    if meta.exists():
        return
    template = (ASSET_ROOT / 'OpenBook.png.meta').read_text(encoding='utf-8')
    template = re.sub(r'^guid: \w+', f'guid: {uuid.uuid4().hex}', template, flags=re.MULTILINE)
    template = re.sub(r'(textureCompression: )\d+', r'\g<1>0', template)
    meta.write_text(template, encoding='utf-8')


def main():
    manifest = json.loads((WORK / 'source_manifest.json').read_text(encoding='utf-8'))
    for item in manifest.values():
        assert hashlib.sha256(Path(item['path']).read_bytes()).hexdigest() == item['sha256']
    FRAMES.mkdir(parents=True, exist_ok=True)
    folder_meta = Path(str(FRAMES)+'.meta')
    if not folder_meta.exists():
        folder_meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')

    closed, opened = endpoint('ClosedBook'), endpoint('OpenBook')
    closed_paper = paper_band(closed, 896)
    open_paper = paper_band(opened, 896)
    closed_right, open_right = core_bounds(closed)[2], core_bounds(opened)[2]
    sequence = [
        ('generated_pair_1.png', 0, 7), ('generated_pair_1.png', 1, 20),
        ('generated_pair_2.png', 0, 38), ('refined_hinge_pair.png', 0, 65),
        ('refined_hinge_pair.png', 1, 88), ('generated_pair_3.png', 1, 101),
        ('generated_pair_4.png', 0, 123), ('generated_pair_4.png', 1, 146),
        ('generated_pair_5.png', 0, 166), ('generated_pair_5.png', 1, 177),
    ]
    frames = [closed]
    report = []
    for file, row, angle in sequence:
        with Image.open(WORK / file) as pair:
            image = clean_alpha(pair.crop((0, round(row*pair.height/2), pair.width, round((row+1)*pair.height/2))))
        box = core_bounds(image)
        source_spine = image.width/2
        source_top, source_bottom = paper_band(image, source_spine)
        transition = min(1, angle/88)
        target_top = closed_paper[0]*(1-transition) + open_paper[0]*transition
        target_bottom = closed_paper[1]*(1-transition) + open_paper[1]*transition
        target_right = closed_right*(1-transition) + open_right*transition
        if angle >= 65:
            # Once the cover clears this strip, align the paper's silhouette
            # rather than its variable painted shadow. This prevents pulsation.
            source_top, source_bottom = right_page_band(image, source_spine)
            target_top, target_bottom = right_page_band(opened, 896)
        scale_y = (target_bottom-target_top)/(source_bottom-source_top)
        scale_right = (target_right-896)/(box[2]-source_spine)
        target_left_width = 44 if angle < 90 else max(20, (open_right-896)*abs(math.cos(math.radians(angle))))
        scale_left = target_left_width/max(1, source_spine-box[0])
        result = Image.new('RGBA', CANVAS)
        for left, scale in ((True, scale_left), (False, scale_right)):
            offset_x = source_spine - 896/scale if left else source_spine
            half = image.transform((896, CANVAS[1]), Image.Transform.AFFINE,
                (1/scale, 0, offset_x, 0, 1/scale_y, source_top-target_top/scale_y),
                Image.Resampling.BICUBIC)
            result.alpha_composite(half, (0 if left else 896, 0))
        bounds = core_bounds(result)
        assert bounds and bounds[0] > 1 and bounds[1] > 1 and bounds[2] < CANVAS[0]-1 and bounds[3] < CANVAS[1]-1, (file, row, bounds)
        frames.append(result)
        report.append({'source': file, 'row': row, 'angle': angle, 'paper_band_source': [source_top, source_bottom], 'paper_band_output': [target_top, target_bottom], 'bounds': bounds})
    frames.append(opened)
    assert len(frames) == 12
    paths = []
    for index, frame in enumerate(frames, 1):
        path = FRAMES / f'BookOpening_{index:02d}.png'
        frame.save(path)
        sprite_meta(path)
        with Image.open(path) as check:
            assert check.size == CANVAS and check.mode == 'RGBA' and check.getchannel('A').getextrema() == (0, 255)
            check.load()
        paths.append(path)

    preview_frames = []
    sheet = checker((4*448, 3*376))
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 18)
    draw = ImageDraw.Draw(sheet)
    for index, frame in enumerate(frames):
        small = frame.resize((448, 352), Image.Resampling.LANCZOS)
        xy = ((index % 4)*448, (index//4)*376)
        sheet.paste(small, xy, small)
        draw.text((xy[0]+12, xy[1]+352), f'{index+1:02d}', fill='#33281e', font=font)
        preview = checker((896, 704))
        small = frame.resize((896, 704), Image.Resampling.LANCZOS)
        preview.paste(small, (0, 0), small)
        preview_frames.append(preview)
    sheet.save(WORK / '开书12帧总览.jpg', quality=94)
    gif = WORK / '图鉴开书_预览.gif'
    preview_frames[0].save(gif, save_all=True, append_images=preview_frames[1:],
        duration=[450]+[70]*10+[1000], loop=0, disposal=2)
    with Image.open(gif) as check:
        assert check.n_frames == 12
        for index in range(12): check.seek(index); check.load()
    # Small PNG contact sheet is convenient for texture inspection in the editor.
    sheet_png = WORK / 'BookOpening_Sheet.png'
    sprite_sheet = Image.new('RGBA', (4*896, 3*704))
    for index, frame in enumerate(frames):
        sprite_sheet.alpha_composite(frame.resize((896, 704), Image.Resampling.LANCZOS), ((index % 4)*896, (index//4)*704))
    sprite_sheet.save(sheet_png)
    archive = WORK / '图鉴开书_12帧透明PNG.zip'
    with zipfile.ZipFile(archive, 'w', zipfile.ZIP_DEFLATED) as output:
        for path in paths: output.write(path, '透明PNG/'+path.name)
        output.write(gif, gif.name)
        output.write(sheet_png, sheet_png.name)
        output.write(WORK/'开书12帧总览.jpg', '开书12帧总览.jpg')
    with zipfile.ZipFile(archive) as check:
        assert check.testzip() is None
        assert len(check.namelist()) == 15
    (WORK / 'alignment_report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    for item in manifest.values():
        assert hashlib.sha256(Path(item['path']).read_bytes()).hexdigest() == item['sha256']
    print('PASS: 12 RGBA sprites, 1792x1408; sprite metadata, preview GIF, sheet and ZIP verified; endpoints unchanged.')


if __name__ == '__main__':
    main()

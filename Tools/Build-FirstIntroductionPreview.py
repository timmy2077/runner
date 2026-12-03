"""Assemble restored original playback and a scrub demo from real Unity frames."""
from pathlib import Path
import subprocess
import sys
from PIL import Image, ImageDraw

project = Path(__file__).resolve().parents[1]
folder = project / 'outputs/first-journey-scroll'
paths = sorted((folder / 'Frames').glob('Frame*.png'))
if len(paths) != 61:
    raise SystemExit(f'Expected 61 Unity frames, found {len(paths)}')
samples = [Image.open(paths[i]).convert('RGB').resize((256, 144)) for i in range(0, 61, 4)]
palette_sheet = Image.new('RGB', (1024, 576))
for i, image in enumerate(samples):
    palette_sheet.paste(image, (i % 4 * 256, i // 4 * 144))
palette = palette_sheet.quantize(colors=256, method=Image.Quantize.MEDIANCUT)
frames = []
for path in paths:
    with Image.open(path) as image:
        frames.append(image.convert('RGB').resize((896, 504), Image.Resampling.LANCZOS).quantize(palette=palette, dither=Image.Dither.NONE))
forward_durations = [250] * len(frames)
forward_durations[-1] = 1500
frames[0].save(folder / 'FirstJourneyIntroduction_Restored.gif', save_all=True, append_images=frames[1:],
    duration=forward_durations, loop=0, disposal=2, optimize=False)
animation = frames[::2] + frames[-3::-2]
durations = [100] * len(animation)
durations[30] = 900
durations[-1] = 600
animation[0].save(folder / 'FirstJourneyScroll_DragDemo.gif', save_all=True, append_images=animation[1:],
    duration=durations, loop=0, disposal=2, optimize=False)
contact = Image.new('RGB', (1280, 1134), '#eee8dc')
draw = ImageDraw.Draw(contact)
for cell, index in enumerate([0, 12, 24, 36, 48, 60]):
    x, y = cell % 2 * 640, cell // 2 * 378
    with Image.open(paths[index]) as image:
        contact.paste(image.convert('RGB').resize((640, 360), Image.Resampling.LANCZOS), (x, y+18))
    draw.text((x+8, y+2), f'Time: {index*.25:g}s', fill='#5f4b36')
contact.save(folder / 'ContactSheet.png')
arrow_paths = sorted((folder / 'ArrowFrames').glob('Frame*.png'))
if arrow_paths:
    arrow_frames = []
    arrow_details = []
    for path in arrow_paths[:-1]:
        with Image.open(path) as image:
            arrow_frames.append(image.convert('RGB').resize((896, 504), Image.Resampling.LANCZOS))
            arrow_details.append(image.convert('RGB').crop((1090, 602, 1270, 702)).resize((540, 300), Image.Resampling.LANCZOS))
    for animation, name in [(arrow_frames, 'GoldenNavigation.gif'), (arrow_details, 'GoldenNavigation_Detail.gif')]:
        animation[0].save(folder / name, save_all=True, append_images=animation[1:],
            duration=[30, 30, 40] * (len(animation)//3), loop=0, disposal=2)
sys.path.insert(0, str(project / 'video_deps'))
from imageio_ffmpeg import get_ffmpeg_exe
subprocess.run([get_ffmpeg_exe(), '-y', '-framerate', '4', '-i', str(folder / 'Frames/Frame%02d.png'),
    '-vf', 'tpad=stop_mode=clone:stop_duration=1.5,fps=24,format=yuv420p',
    '-c:v', 'libx264', '-crf', '18', '-movflags', '+faststart',
    str(folder / 'FirstJourneyIntroduction_Restored.mp4')], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
subprocess.run([get_ffmpeg_exe(), '-y', '-framerate', '20', '-i', str(folder / 'Frames/Frame%02d.png'),
    '-filter_complex', '[0:v]split[a][b];[b]reverse[r];[a][r]concat=n=2:v=1:a=0,fps=24,format=yuv420p[out]', '-map', '[out]',
    '-c:v', 'libx264', '-crf', '18', '-movflags', '+faststart',
    str(folder / 'FirstJourneyScroll_DragDemo.mp4')], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
print('Created restored original playback GIF/MP4, separate scrub demo and contact sheet from 61 real Unity animation frames.')

"""Reuse the approved card-back calligraphy for the actual main-menu title sprite."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument('--install', action='store_true', help='Explicitly replace the existing main-menu title PNG, preserving its metadata.')
args = parser.parse_args()
OUT = ROOT/'outputs/main-menu-title-ochre'
OUT.mkdir(parents=True, exist_ok=True)
SOURCE = ROOT/'outputs/card-back/CardBack_FuShengLiuJie_1036x1599.png'
TARGET = ROOT/'Assets/Resources/JourneyUI/MainMenuReference/TitleLogo.png'
source = np.array(Image.open(SOURCE).convert('RGB'))
# The four approved white characters occupy this band; no brush/paper is retained.
crop = source[650:960, 65:995].astype(float)
neutral = np.clip((12-(np.max(crop,axis=2)-np.min(crop,axis=2)))/6,0,1)
mask = np.clip((np.min(crop, axis=2)-205)/45, 0, 1)*neutral
alpha = Image.fromarray(np.rint(mask*255).astype('uint8'))
alpha = alpha.crop(alpha.getbbox())
size = Image.open(TARGET).size
scale = min((size[0]-100)/alpha.width, (size[1]-100)/alpha.height)
alpha = alpha.resize((round(alpha.width*scale),round(alpha.height*scale)),Image.Resampling.LANCZOS)
ink = Image.new('L',size)
ink.paste(alpha,((size[0]-alpha.width)//2,(size[1]-alpha.height)//2))
# Rounded white silhouette border, no shadow, highlight, or gradient.
radius = 15
expanded = np.array(ink.filter(ImageFilter.MaxFilter(radius*2+1)),dtype=float)
expanded_image = Image.fromarray(expanded.astype('uint8')).filter(ImageFilter.GaussianBlur(.65))
back = Image.new('RGBA',size,(255,255,255,0));back.putalpha(expanded_image)
front = Image.new('RGBA',size,(185,133,75,0));front.putalpha(ink)
result = Image.alpha_composite(back,front)
result.save(OUT/'TitleLogo_B9854B.png')
meta_hash = hashlib.sha256(Path(str(TARGET)+'.meta').read_bytes()).hexdigest()
if args.install:
    backup = OUT/'TitleLogo.before.png'
    if not backup.exists(): shutil.copy2(TARGET,backup)
    shutil.copy2(OUT/'TitleLogo_B9854B.png',TARGET)
    assert hashlib.sha256(Path(str(TARGET)+'.meta').read_bytes()).hexdigest() == meta_hash
(OUT/'validation.json').write_text(json.dumps({'size':size,'fill':'#B9854B','outline':'#FFFFFF','source':str(SOURCE.relative_to(ROOT)),
    'installed':args.install,'metadataSha256':meta_hash,'noPrefabLayoutChanges':True},ensure_ascii=False,indent=2),encoding='utf-8')
print(OUT/'TitleLogo_B9854B.png')
print('Installed, original metadata retained.' if args.install else 'Preview only.')

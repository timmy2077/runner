"""Derive matte white contours from the authored button alpha; no source artwork changes."""
from pathlib import Path
from PIL import Image, ImageChops
import numpy as np
import math

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT/'Assets/Resources/JourneyUI/MainMenuReference'
OUT = ROOT/'outputs/menu-white-outline'
OUT.mkdir(parents=True, exist_ok=True)
SCALE = 4
RADIUS = 4*SCALE

def dilate(alpha):
    source=np.asarray(alpha)
    result=np.zeros_like(source)
    height,width=source.shape
    for dy in range(-RADIUS,RADIUS+1):
        span=int(math.sqrt(RADIUS*RADIUS-dy*dy))
        for dx in range(-span,span+1):
            y0,y1=max(0,dy),min(height,height+dy)
            x0,x1=max(0,dx),min(width,width+dx)
            np.maximum(result[y0:y1,x0:x1],source[y0-dy:y1-dy,x0-dx:x1-dx],out=result[y0:y1,x0:x1])
    return Image.fromarray(result)

def save(name,alpha,ring=False):
    expanded=dilate(alpha)
    if ring: expanded=ImageChops.subtract(expanded,alpha)
    result=Image.new('RGBA',alpha.size,(255,255,255,0));result.putalpha(expanded)
    target=ART/(name+'.png')
    if target.exists():raise SystemExit(f'Existing authored asset preserved: {target}')
    result.save(target)
    return result

plate=Image.open(ART/'IconPlate.png').convert('RGBA')
mask=Image.new('L',(plate.width+2*RADIUS,plate.height+2*RADIUS))
mask.paste(plate.getchannel('A'),(RADIUS,RADIUS))
icon=save('IconPlateWhiteOutline',mask,ring=True)

paper=Image.open(ART/'HangingPaper.png').convert('RGBA')
backing=Image.open(ART/'PaperBacking.png').convert('RGBA')
size=(paper.width+7*SCALE+2*RADIUS,paper.height+8*SCALE+2*RADIUS)
front=Image.new('L',size);back=Image.new('L',size)
front.paste(paper.getchannel('A'),(RADIUS,RADIUS))
back.paste(backing.getchannel('A'),(RADIUS+7*SCALE,RADIUS+8*SCALE))
tag=save('PaperTagWhiteOutline',ImageChops.lighter(front,back))

preview=Image.new('RGBA',(860,960),'#6CC6F4')
preview.alpha_composite(icon,(35,35));preview.alpha_composite(plate,(35+RADIUS,35+RADIUS))
preview.alpha_composite(tag,(380,30))
preview.alpha_composite(backing,(380+RADIUS+7*SCALE,30+RADIUS+8*SCALE))
preview.alpha_composite(paper,(380+RADIUS,30+RADIUS))
preview.convert('RGB').save(OUT/'sprite-preview.png')
print('Created independent white outline sprites, 4 design units thick.')

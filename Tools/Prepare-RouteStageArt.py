"""First-create tintable HUD layers and normalize existing stage silhouettes.

Existing authored images and metadata are never overwritten. No image model or
font is needed: these are masks of existing art and a simple flat pennant.
"""
from pathlib import Path
import re
import uuid
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT/'Assets/Resources/JourneyUI/LevelHUD'
META = (ART/'RoutePlate.png.meta').read_text()


def save(name, image):
    target=ART/(name+'.png')
    if not target.exists():
        image.save(target)
    meta=target.with_suffix('.png.meta')
    if not meta.exists():
        text=re.sub(r'(?m)^guid: \w+', 'guid: '+uuid.uuid4().hex, META)
        text=re.sub(r'spriteID: \w+', 'spriteID: '+uuid.uuid4().hex, text)
        text=text.replace('maxTextureSize: 2048','maxTextureSize: 1024')
        meta.write_text(text,encoding='utf-8')


plate=Image.open(ART/'RoutePlate.png').convert('RGBA')
array=np.array(plate)
outer=Image.new('RGBA',plate.size,'white');outer.putalpha(plate.getchannel('A'))
save('RouteOutline',outer.resize((760,90),Image.Resampling.LANCZOS))
inside=Image.new('RGBA',plate.size,'white')
inside.putalpha(Image.fromarray(np.where(array[:,:,:3].min(axis=2)<200,array[:,:,3],0).astype(np.uint8)))
save('RouteInterior',inside.resize((760,90),Image.Resampling.LANCZOS))
sky=Image.open(ART/'Skyline.png').convert('RGBA')
mask=Image.new('RGBA',sky.size,'white');mask.putalpha(sky.getchannel('A'))
save('RouteScenery',mask.resize((760,56),Image.Resampling.LANCZOS))

for name in ('Infancy','Childhood','Adolescence','Youth','MiddleAge','OldAge'):
    original=Image.open(ROOT/f'Assets/Resources/JourneyUI/LoadingReference/{name}Silhouette.png').convert('RGBA')
    alpha=original.getchannel('A');alpha=alpha.crop(alpha.getbbox())
    alpha.thumbnail((116,218),Image.Resampling.LANCZOS)
    canvas=Image.new('L',(128,224));canvas.paste(alpha,((128-alpha.width)//2,224-alpha.height))
    sprite=Image.new('RGBA',canvas.size,'white');sprite.putalpha(canvas)
    save('Route'+name,sprite)

# Native flat geometry, drawn at 3x for smooth small-size edges.
s=3
flag=Image.new('RGBA',(96*s,160*s));d=ImageDraw.Draw(flag)
d.rounded_rectangle((6*s,4*s,22*s,158*s),radius=8*s,fill='white')
d.rounded_rectangle((10*s,8*s,18*s,154*s),radius=4*s,fill='#FFF2D1')
d.polygon([(18*s,10*s),(90*s,10*s),(71*s,40*s),(90*s,70*s),(18*s,70*s)],fill='white')
d.polygon([(22*s,16*s),(79*s,16*s),(61*s,40*s),(79*s,64*s),(22*s,64*s)],fill='#B9854B')
save('FinishFlag',flag.resize((96,160),Image.Resampling.LANCZOS))
print('Prepared route masks, six grounded silhouettes, and a matte white-edged finish pennant.')

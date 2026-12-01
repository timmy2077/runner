"""Create the reference flag-shaped back/exit button in warm ochre gold."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import re
import uuid

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources/JourneyUI/SettingsReference'
PREVIEW = ROOT / 'outputs/settings-ui'
OUT.mkdir(parents=True, exist_ok=True)
PREVIEW.mkdir(parents=True, exist_ok=True)
S = 16
SIZE = (64*S, 50*S)
PRIMARY = '#B9854B'

def points(values):
    return [(round(x*S), round(y*S)) for x,y in values]

flag = points([(1,1),(63,1),(55,25),(63,49),(1,49)])
background = Image.new('RGBA',SIZE)
d = ImageDraw.Draw(background)
d.polygon(flag,fill=PRIMARY)
d.line(flag+[flag[0]],fill='#D2AF84',width=round(2.4*S),joint='curve')
inner=points([(3,3),(60,3),(52.7,25),(60,47),(3,47)])
d.line(inner+[inner[0]],fill='#96683B',width=round(.8*S),joint='curve')
# Keep only the frame bevels; the face remains an uninterrupted primary color.
d.polygon(points([(2.3,2.3),(61,2.3),(57,6.2),(2.3,6.2)]),fill='#C89D6B')
d.polygon(points([(2.3,44.7),(57,44.7),(61,47.7),(2.3,47.7)]),fill='#9C6D3D')

arrow = Image.new('RGBA',SIZE)
# Filled outer/inner silhouettes avoid the split seam from a stroked path at
# the starting vertex and produce a continuous, sharp left-facing arrow tip.
a = points([(8.5,22.1),(22.6,9.9),(25.8,11.7),(24.3,17.5),
            (38.4,16.2),(43.5,28.5),(42.4,30.1),(24.2,27.8),
            (24,34.8),(20,34.6)])
d=ImageDraw.Draw(arrow)
shadow=[(x,y+round(1.1*S)) for x,y in a]
d.polygon(shadow,fill='#87603B')
d.polygon(a,fill='#F3E4CB')
inside=points([(11.8,22.1),(22.7,12.8),(21,20.3),(36.8,18.9),
               (40.4,27.2),(21.8,25),(21.5,32.1)])
d.polygon(inside,fill='#A57543')
# A faint inner bevel gives the cream outline the same hand-drawn relief.
d.line(points([(12.6,21.8),(21.7,14.7)]),fill='#FFF4DF',width=round(.65*S))

combined=Image.alpha_composite(background,arrow)
for name,im in [('ExitBackButton',combined),('ExitFlagBackground',background),('ExitBackArrow',arrow)]:
    target=OUT/(name+'.png')
    im.resize((512,400),Image.Resampling.LANCZOS).save(target)
    meta=Path(str(target)+'.meta')
    if not meta.exists():
        template=(OUT/'ExitIcon.png.meta').read_text(encoding='utf-8')
        template=re.sub(r'(?m)^guid: \w+', 'guid: '+uuid.uuid4().hex,template)
        template=re.sub(r'(?m)^  spriteID: \w+', '  spriteID: '+uuid.uuid4().hex,template)
        meta.write_text(template,encoding='utf-8')

preview=Image.new('RGBA',(640,512),'#25262A')
preview.alpha_composite(combined.resize((512,400),Image.Resampling.LANCZOS),(64,56))
preview.convert('RGB').save(PREVIEW/'ochre-exit-button-preview.png')
assert combined.getpixel((30*S,38*S)) == (185,133,75,255)
print('Created 512 x 400 transparent button and independent background/arrow sprites; primary #B9854B.')

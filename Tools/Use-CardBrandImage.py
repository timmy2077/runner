"""Use the original card's lettering as a transparent Brand Image, preserving other prefab blocks."""
from pathlib import Path
import re
import uuid
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
asset = ROOT / 'Assets/Resources/JourneyUI/CardDeck/CardBrandWithArrows.png'
if not asset.exists():
    source = Image.open(Path(r'C:\Users\chensiman\Downloads\浮生游戏素材\卡组\闪卡.png')).convert('RGB')
    pixels = np.array(source.crop((65, 20, 430, 120))).astype(float)
    background = np.array(source.getpixel((70, 20)), dtype=float)
    distance = np.max(np.abs(pixels-background), axis=2)
    alpha = np.clip((distance-3)/10, 0, 1)
    rgb = np.clip((pixels-background*(1-alpha[:,:,None]))/np.maximum(alpha[:,:,None], .001), 0, 255)
    rgba = np.dstack([np.rint(rgb).astype('uint8'),np.rint(alpha*255).astype('uint8')])
    rgba[alpha == 0, :3] = 0
    image = Image.fromarray(rgba)
    image.save(asset)
meta = Path(str(asset)+'.meta')
if not meta.exists():
    template = (ROOT/'Assets/Resources/JourneyUI/CardDeck/足球.png.meta').read_text(encoding='utf-8-sig')
    meta.write_text(re.sub(r'(?m)^guid: .*$', 'guid: '+uuid.uuid4().hex, template),encoding='utf-8')
guid = re.search(r'(?m)^guid: (\w+)',meta.read_text()).group(1)
prefab = ROOT/'Assets/Prefabs/UI/CardSlot.prefab'
original = prefab.read_text(encoding='utf-8-sig')
blocks = re.split(r'(?=^--- !u!)',original,flags=re.M)
go = next(b for b in blocks if '\n  m_Name: Brand\n' in b)
go_id = re.search(r'&([0-9]+)',go).group(1)
components = re.findall(r'component: \{fileID: ([0-9]+)',go)
target_id = components[-1]
old = next(b for b in blocks if b.startswith('--- !u!114 &'+target_id+'\n'))
if 'fe87c0e1cc204ed48ad3b37840f39efc' not in old:
    template = next(b for b in blocks if 'fe87c0e1cc204ed48ad3b37840f39efc' in b)
    new = re.sub(r'^--- !u!114 &\d+', '--- !u!114 &'+target_id,template)
    new = re.sub(r'm_GameObject: \{fileID: \d+\}', 'm_GameObject: {fileID: '+go_id+'}',new)
    new = re.sub(r'm_Sprite: .*', 'm_Sprite: {fileID: 21300000, guid: '+guid+', type: 3}',new)
else:
    new = re.sub(r'm_Sprite: .*', 'm_Sprite: {fileID: 21300000, guid: '+guid+', type: 3}',old)
new = re.sub(r'm_PreserveAspect: \d+', 'm_PreserveAspect: 0',new)
rect_id = components[0]
rect = next(b for b in blocks if b.startswith('--- !u!224 &'+rect_id+'\n'))
new_rect = re.sub(r'm_AnchorMin: .*', 'm_AnchorMin: {x: %.9f, y: %.9f}' % (65/1036,1-120/1599),rect)
new_rect = re.sub(r'm_AnchorMax: .*', 'm_AnchorMax: {x: %.9f, y: %.9f}' % (430/1036,1-20/1599),new_rect)
new_rect = re.sub(r'm_AnchoredPosition: .*', 'm_AnchoredPosition: {x: 0, y: 0}',new_rect)
new_rect = re.sub(r'm_SizeDelta: .*', 'm_SizeDelta: {x: 0, y: 0}',new_rect)
result = original.replace(old,new).replace(rect,new_rect)
assert result.replace(new,old).replace(new_rect,rect) == original
prefab.write_text(result,encoding='utf-8')
print('Brand uses original lettering and both arrows; reference-relative geometry; other prefab blocks unchanged.')
print(asset)

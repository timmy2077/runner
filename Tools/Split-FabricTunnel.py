"""Explicit one-time split; never run automatically from Unity."""
from pathlib import Path
import re
import json
import uuid
import shutil
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/Art/Obstacles/Infancy'
OUT = ROOT / 'outputs/fabric-tunnel-layers'
OUT.mkdir(parents=True, exist_ok=True)
revise = '--revise-layers' in sys.argv
if (OUT / 'installation.json').exists() and not revise:
    raise SystemExit('Already installed; edit the prefabs directly instead of rerunning.')
original = Image.open(ART / '布艺爬行隧道.png').convert('RGBA')
w, h = original.size
# Left/back half of the rim belongs to the cavity, not the front shell.
# Trace only the right INNER arc, continuing beyond top/bottom of the image.
segments = [
    ((82,0),(82,14),(82,28),(82,38)),
    ((82,38),(108,38),(133,78),(134,122)),
    ((134,122),(143,168),(118,211),(94,216)),
    ((94,216),(94,225),(94,235),(94,243)),
]
points = []
for p0, p1, p2, p3 in segments:
    for t in np.linspace(0, 1, 100):
        points.append(tuple(4*((1-t)**3*p0[k]+3*(1-t)**2*t*p1[k]+3*(1-t)*t*t*p2[k]+t**3*p3[k]) for k in (0,1)))
mask = Image.new('L', (w*4,h*4))
ImageDraw.Draw(mask).polygon([(0,0)]+points+[(0,h*4)], fill=255)
mask = mask.resize((w,h), Image.Resampling.LANCZOS)
# At the silhouette, assign the original antialiasing to one layer only.
mask_array = np.asarray(mask).copy()
original_alpha = np.asarray(original.getchannel('A'))
mask_array[original_alpha < 255] = np.where(mask_array[original_alpha < 255] >= 128,255,0)
mask = Image.fromarray(mask_array)
front = original.copy()
front.putalpha(Image.fromarray(np.rint(np.asarray(original.getchannel('A'),dtype=float)*(1-np.asarray(mask,dtype=float)/255)).astype('uint8')))
back = original.copy()
# Overlap under opaque fabric eliminates seams under bilinear filtering.
back_alpha = np.minimum(original_alpha,np.asarray(mask.filter(ImageFilter.MaxFilter(7)))).copy()
back_alpha[(original_alpha < 255) & (mask_array == 0)] = 0
back.putalpha(Image.fromarray(back_alpha.astype('uint8')))
names = ['FabricTunnelBack', 'FabricTunnelFront']
guids = list(json.loads((OUT/'installation.json').read_text())['sprites'].values()) if revise else [uuid.uuid4().hex for _ in names]
template = (ART / '布艺爬行隧道.png.meta').read_text(encoding='utf-8')
for name, guid, img in zip(names,guids,[back,front]):
    dest = ART / (name+'.png')
    if dest.exists() and not revise: raise SystemExit(f'Refusing overwrite: {dest}')
    img.save(dest)
    if revise: continue
    meta = re.sub(r'^guid: .*$', 'guid: '+guid, template, flags=re.M)
    meta = re.sub(r'  spriteID: .*', '  spriteID: '+uuid.uuid4().hex, meta)
    dest.with_suffix('.png.meta').write_text(meta,encoding='utf-8')

if revise:
    composite = Image.alpha_composite(back,front)
    diff = np.abs(np.asarray(original,dtype=int)-np.asarray(composite,dtype=int))
    assert diff.max() <= 1, diff.max()
    preview = Image.new('RGBA',(w*3,h),(222,225,212,255))
    for i,img in enumerate([back,front,composite]): preview.alpha_composite(img,(w*i,0))
    preview.convert('RGB').save(OUT/'layers-preview.png')
    print('Revised rim ownership; reconstruction maximum channel error:',diff.max())
    raise SystemExit(0)

for lane, base_order in [('Near',-15),('Far',-35)]:
    path = ROOT / f'Assets/Prefabs/Obstacles/Infancy/CrawlPassages/FabricTunnel_{lane}.prefab'
    text = path.read_text(encoding='utf-8')
    shutil.copy2(path, OUT / path.name)
    blocks = re.split(r'(?=^--- !u!)',text,flags=re.M)
    art_go = next(b for b in blocks if '\n  m_Name: Artwork\n' in b)
    go_id = re.search(r'&([0-9]+)',art_go)[1]
    transform_id, renderer_id = re.findall(r'component: \{fileID: ([0-9]+)\}',art_go)
    art_transform = next(b for b in blocks if b.startswith('--- !u!4 &'+transform_id+'\n'))
    art_renderer = next(b for b in blocks if b.startswith('--- !u!212 &'+renderer_id+'\n'))
    parent_id = re.search(r'm_Father: \{fileID: ([0-9]+)\}',art_transform)[1]
    hazard_id = re.search(r'&([0-9]+)',next(b for b in blocks if 'laneSelection:' in b))[1]
    root_go = next(b for b in blocks if f'\n  m_Name: FabricTunnel_{lane}\n' in b)
    root_id = re.search(r'&([0-9]+)',root_go)[1]
    fg_go, fg_transform, fg_renderer, component_id = ['714602010000000001','714602010000000002','714602010000000003','714602010000000004']
    mapping = {go_id:fg_go,transform_id:fg_transform,renderer_id:fg_renderer}
    foreground_blocks = art_go+art_transform+art_renderer
    for old,new in mapping.items(): foreground_blocks = foreground_blocks.replace(old,new)
    foreground_blocks = foreground_blocks.replace('m_Name: Artwork','m_Name: Foreground')
    foreground_blocks = foreground_blocks.replace('e7ebdeb86c264d1b973556e6d23cb17d',guids[1]).replace(f'm_SortingOrder: {base_order}', 'm_SortingOrder: 5')
    text = text.replace('m_Name: Artwork','m_Name: Background').replace('e7ebdeb86c264d1b973556e6d23cb17d',guids[0])
    text = text.replace(f'  - {{fileID: {transform_id}}}\n', f'  - {{fileID: {transform_id}}}\n  - {{fileID: {fg_transform}}}\n')
    text = text.replace(root_go,root_go.replace('  m_Layer: 8', f'  - component: {{fileID: {component_id}}}\n  m_Layer: 8'))
    text += foreground_blocks
    text += f'''--- !u!114 &{component_id}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {root_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 6a56cae2685a4a3c829a66518fc73e48, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
  laneHazard: {{fileID: {hazard_id}}}
  foreground: {{fileID: {fg_renderer}}}
  occupiedSortingOrder: 5
  otherLaneSortingOrder: {base_order+1}
'''
    path.write_text(text,encoding='utf-8')

composite = Image.alpha_composite(back,front)
diff = np.abs(np.asarray(original,dtype=int)-np.asarray(composite,dtype=int))
assert diff.max() <= 1, diff.max()
OUT.joinpath('installation.json').write_text(json.dumps({'sprites':dict(zip(names,guids)), 'reconstructionMaxError':int(diff.max()), 'size':[w,h]},indent=2),encoding='utf-8')
preview = Image.new('RGBA',(w*3,h),(222,225,212,255))
for i,img in enumerate([back,front,composite]): preview.alpha_composite(img,(w*i,0))
preview.convert('RGB').save(OUT/'layers-preview.png')
print('Split installed; reconstruction maximum channel error:',diff.max())

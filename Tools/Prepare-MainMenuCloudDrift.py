"""Explicit, one-time split of the two floating clouds in the authored menu image."""
from pathlib import Path
import re
import uuid
import math
import shutil

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / 'Assets/Resources/JourneyUI/MainMenuReference'
PREFAB = ROOT / 'Assets/Prefabs/UI/MainMenu.prefab'
OUT = ROOT / 'outputs/main-menu-cloud-drift'
SOURCE = ART / 'SkyMeadow.png'
NODES = (
    ('CloudHigh', (0, 250, 260, 370), 430, 8100000000000000800, 24.0, 2.0, 12.0),
    ('CloudMid', (185, 365, 355, 445), 525, 8100000000000000810, 30.0, 1.5, 15.0),
)
TARGETS = [ART / 'SkyMeadowClear.png'] + [ART / (n[0] + '.png') for n in NODES]

prefab = PREFAB.read_text(encoding='utf-8-sig')
if any(p.exists() for p in TARGETS) or 'm_Name: CloudHigh\n' in prefab:
    raise SystemExit('Cloud art or prefab nodes already exist; preserve Inspector edits.')

OUT.mkdir(parents=True, exist_ok=True)
source = Image.open(SOURCE).convert('RGB')
pixels = np.asarray(source, dtype=np.float32)
clear = pixels.copy()
clouds = []
for name, (x0, y0, x1, y1), reference_x, *_ in NODES:
    height, width = y1 - y0, x1 - x0
    original = pixels[y0:y1, x0:x1]
    nearby_sky = pixels[y0:y1, reference_x:reference_x + width]
    red_difference = original[:, :, 0] - nearby_sky[:, :, 0]
    matte = np.uint8(np.clip((red_difference - 6) / 55, 0, 1) * 255)
    matte = Image.fromarray(matte, 'L').filter(ImageFilter.MaxFilter(19)).filter(ImageFilter.GaussianBlur(4))
    alpha = np.asarray(matte, dtype=np.float32) / 255
    clear[y0:y1, x0:x1] = original * (1 - alpha[:, :, None]) + nearby_sky * alpha[:, :, None]
    rgba = np.concatenate((original, np.asarray(matte)[:, :, None]), axis=2).astype(np.uint8)
    clouds.append((name, Image.fromarray(rgba, 'RGBA'), x0, y0))

clear_image = Image.fromarray(np.uint8(clear), 'RGB')
clear_image.save(TARGETS[0])
for name, cloud, *_ in clouds:
    cloud.save(ART / (name + '.png'))

template = (ART / 'SkyMeadow.png.meta').read_text(encoding='utf-8-sig')
guids = {}
for target in TARGETS:
    guid = uuid.uuid4().hex
    guids[target.stem] = guid
    meta = re.sub(r'(?m)^guid: \w+', 'guid: ' + guid, template, count=1)
    meta = re.sub(r'(?m)^(\s*spriteID:) \w+', lambda m: m[1] + ' ' + uuid.uuid4().hex, meta)
    target.with_name(target.name + '.meta').write_text(meta, encoding='utf-8')

shutil.copy2(PREFAB, OUT / 'MainMenu.before.prefab')

def replace_block(text, block_type, file_id, edit):
    pattern = rf'(--- !u!{block_type} &{file_id}\n.*?)(?=--- !u!|\Z)'
    result, count = re.subn(pattern, lambda match: edit(match[1]), text, flags=re.S)
    if count != 1:
        raise ValueError(f'Expected one block {block_type} {file_id}, found {count}')
    return result

def set_background_sprite(block):
    original_guid = 'a3bbd0c2ad48d5b41b8c3a3f54470c5e'
    old = f'guid: {original_guid}'
    if old not in block:
        raise ValueError('Main menu background sprite reference changed')
    return block.replace(old, f'guid: {guids["SkyMeadowClear"]}', 1)

prefab = replace_block(prefab, 114, 2491590686392048559, set_background_sprite)

def add_cloud_children(block):
    old = '  m_Children: []\n'
    if old not in block:
        raise ValueError('Background hierarchy changed')
    children = ''.join(f'  - {{fileID: {node[3] + 1}}}\n' for node in NODES)
    return block.replace(old, '  m_Children:\n' + children, 1)

prefab = replace_block(prefab, 224, 7897586959361647569, add_cloud_children)

def cloud_yaml(name, box, base_id, amplitude, bob, cycle):
    x0, y0, x1, y1 = box
    image_width, image_height = source.size
    width, height = 1742.2954, 976.1479
    x, y = x0 * width / image_width, -y0 * height / image_height
    w, h = (x1 - x0) * width / image_width, (y1 - y0) * height / image_height
    go, rect, renderer, image, drift = [base_id + i for i in range(5)]
    return f'''--- !u!1 &{go}
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  serializedVersion: 6
  m_Component:
  - component: {{fileID: {rect}}}
  - component: {{fileID: {renderer}}}
  - component: {{fileID: {image}}}
  - component: {{fileID: {drift}}}
  m_Layer: 0
  m_Name: {name}
  m_TagString: Untagged
  m_Icon: {{fileID: 0}}
  m_NavMeshLayer: 0
  m_StaticEditorFlags: 0
  m_IsActive: 1
--- !u!224 &{rect}
RectTransform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}
  m_LocalPosition: {{x: 0, y: 0, z: 0}}
  m_LocalScale: {{x: 1, y: 1, z: 1}}
  m_ConstrainProportionsScale: 0
  m_Children: []
  m_Father: {{fileID: 7897586959361647569}}
  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}
  m_AnchorMin: {{x: 0, y: 1}}
  m_AnchorMax: {{x: 0, y: 1}}
  m_AnchoredPosition: {{x: {x:.6f}, y: {y:.6f}}}
  m_SizeDelta: {{x: {w:.6f}, y: {h:.6f}}}
  m_Pivot: {{x: 0, y: 1}}
--- !u!222 &{renderer}
CanvasRenderer:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_CullTransparentMesh: 1
--- !u!114 &{image}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: fe87c0e1cc204ed48ad3b37840f39efc, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  m_Material: {{fileID: 0}}
  m_Color: {{r: 1, g: 1, b: 1, a: 1}}
  m_RaycastTarget: 0
  m_RaycastPadding: {{x: 0, y: 0, z: 0, w: 0}}
  m_Maskable: 1
  m_OnCullStateChanged:
    m_PersistentCalls:
      m_Calls: []
  m_Sprite: {{fileID: 21300000, guid: {guids[name]}, type: 3}}
  m_Type: 0
  m_PreserveAspect: 0
  m_FillCenter: 1
  m_FillMethod: 4
  m_FillAmount: 1
  m_FillClockwise: 1
  m_FillOrigin: 0
  m_UseSpriteMesh: 0
  m_PixelsPerUnitMultiplier: 1
--- !u!114 &{drift}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: 83f2f451ec3f469d85aeb96376231290, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  horizontalAmplitude: {amplitude}
  verticalAmplitude: {bob}
  cycleSeconds: {cycle}
'''

for name, box, _, base_id, amplitude, bob, cycle in NODES:
    prefab += cloud_yaml(name, box, base_id, amplitude, bob, cycle)
PREFAB.write_bytes(prefab.encode('utf-8'))

preview = []
for second in range(16):
    frame = clear_image.convert('RGBA')
    for name, image, x0, y0 in clouds:
        node = next(n for n in NODES if n[0] == name)
        _, _, _, _, amplitude, bob, cycle = node
        phase = second * math.tau / cycle
        dx = round(amplitude * math.sin(phase) * source.width / 1742.2954)
        dy = round(bob * (1 - math.cos(phase)) * source.height / 976.1479)
        frame.alpha_composite(image, (x0 + dx, y0 + dy))
    preview.append(frame.convert('RGB').resize((836, 470), Image.Resampling.LANCZOS))
preview[0].save(OUT / 'cloud-drift-preview.gif', save_all=True, append_images=preview[1:], duration=330, loop=0)
print('Prepared editable floating cloud Images and drift components in MainMenu.prefab.')

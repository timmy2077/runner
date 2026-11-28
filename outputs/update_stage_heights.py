"""Apply the approved childhood-based display heights without regenerating artwork."""
from pathlib import Path
import json
import re
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
HEIGHTS = {'婴儿': 1.50, '童年': 2.40, '少年': 3.15, '青年': 3.60, '中年': 3.53, '老年': 3.15}
VISUAL_ID = '7565256726602138364'

def write(path, text):
    # Preserve existing line endings for narrowly scoped YAML/document edits.
    raw = path.read_bytes()
    newline = '\r\n' if b'\r\n' in raw else '\n'
    path.write_bytes(text.replace('\r\n', '\n').replace('\n', newline).encode('utf-8'))

for role, height in HEIGHTS.items():
    path = ROOT / ('Assets/Prefabs/Player.prefab' if role == '少年' else f'Assets/Sprite/{role}动画/预制体/{role}角色.prefab')
    text = path.read_text(encoding='utf-8')
    text, count = re.subn(r'^  routeArtworkHeight: [^\n]+', f'  routeArtworkHeight: {height:g}', text, flags=re.M)
    assert count == 1
    pattern = r'(--- !u!4 &' + VISUAL_ID + r'\n)(.*?)(?=--- !u!)'
    def visual(match):
        block = re.sub(r'  m_LocalScale: [^\n]+', f'  m_LocalScale: {{x: {height/2.64:.9f}, y: {height/2.64:.9f}, z: 1}}', match[2])
        if role == '少年':
            block = re.sub(r'  m_LocalPosition: [^\n]+', f'  m_LocalPosition: {{x: 0, y: {height/2-.5:g}, z: 0}}', block)
        return match[1] + block
    text, count = re.subn(pattern, visual, text, flags=re.S)
    assert count == 1
    write(path, text)

# Inherit the child's prefab visual scale in edit mode as well as at runtime.
path = ROOT / 'Assets/Scenes/Start 2.unity'
text = path.read_text(encoding='utf-8')
text, count = re.subn(r'    - target: \{fileID: ' + VISUAL_ID + r', guid: \w+, type: 3\}\n      propertyPath: m_LocalScale\.[xyz]\n      value: [^\n]*\n      objectReference: [^\n]*\n', '', text)
assert count in (0, 3)
write(path, text)

path = ROOT / 'outputs/setup_six_stage_animations.py'
text = path.read_text(encoding='utf-8')
text = text.replace("16,'青年','青年',2.4)", "16,'青年','青年',3.6)")
text = text.replace("12,'中年',None,2.4)", "12,'中年',None,3.53)")
text = text.replace("10,None,None,2.4)", "10,None,None,3.15)")
old = """    prefab=prefab.replace('  routeArtworkHeight: 2.4',f'  routeArtworkHeight: {height}\\n  artworkReferenceHeight: 2.64')
    prefab=prefab.replace('  m_LocalPosition: {x: 0, y: 0.7, z: 0}','  m_LocalPosition: {x: 0, y: -0.5, z: 0}')
    scale=height/2.64
    prefab=prefab.replace('  m_LocalScale: {x: 0.90909094, y: 0.90909094, z: 1}',f'  m_LocalScale: {{x: {scale:.9f}, y: {scale:.9f}, z: 1}}')"""
new = """    # Match fields/visual identity rather than the boy template's previous height.
    prefab=re.sub(r'^  artworkReferenceHeight: [^\\n]+\\n', '', prefab, flags=re.M)
    prefab,count=re.subn(r'^  routeArtworkHeight: [^\\n]+', lambda m:f'  routeArtworkHeight: {height}\\n  artworkReferenceHeight: 2.64', prefab, flags=re.M)
    assert count==1
    scale=height/2.64
    def configure_visual(match):
        block=re.sub(r'  m_LocalPosition: [^\\n]+', '  m_LocalPosition: {x: 0, y: -0.5, z: 0}', match[2])
        block=re.sub(r'  m_LocalScale: [^\\n]+', f'  m_LocalScale: {{x: {scale:.9f}, y: {scale:.9f}, z: 1}}', block)
        return match[1]+block
    prefab,count=re.subn(r'(--- !u!4 &7565256726602138364\\n)(.*?)(?=--- !u!)', configure_visual, prefab, flags=re.S)
    assert count==1"""
if old in text:
    text = text.replace(old, new)
else:
    assert new in text
write(path, text)

path = ROOT / 'outputs/six-stage-animation/import-manifest.json'
records = json.loads(path.read_text(encoding='utf-8'))
for record in records:
    record['height'] = HEIGHTS[record['role']]
write(path, json.dumps(records, ensure_ascii=False, indent=2) + '\n')

path = ROOT / 'Assets/Documention/五阶段专属动画与预制体说明.md'
text = path.read_text(encoding='utf-8')
old = '- 童年、青年、中年、老年 `Route Artwork Height = 2.4`，以少年原来的显示高度为基准；婴儿爬行使用 **1.5**，保留较低的身形。可在各自预制体上单独调整。'
new = '''- 六时期显示高度以**童年 2.40** 为基准，修改各自预制体的 `Route Artwork Height` 和美术子节点缩放；根节点、碰撞体及相机参数保持原配置。童年场景的旧美术缩放覆盖已移除，编辑视图继承预制体比例。

| 时期 | 显示高度（Unity 世界单位） | 相对童年 |
| --- | ---: | ---: |
| 婴儿（爬行姿态） | 1.50 | 62.5% |
| 童年 | 2.40 | 100% |
| 少年 | 3.15 | 131.25% |
| 青年 | 3.60 | 150% |
| 中年 | 3.53 | 147.08% |
| 老年 | 3.15 | 131.25% |

以上是站立 / 爬行参考姿势的显示高度；滑铲、蜷腿等动作保留姿势本身的高低变化。`Artwork Reference Height = 2.64` 仍是素材参考尺寸，无需随目标身高调整。各场景相机取景可能不同，屏幕上像素高度还取决于相机和分辨率。
'''
if old in text:
    text = text.replace(old, new)
else:
    assert new in text
text = text.replace('`五阶段动画尺寸对照.png`', '`六阶段身高对照.png`')
write(path, text)

path = ROOT / 'Assets/Documention/少年换道与滑铲使用说明.md'
write(path, path.read_text(encoding='utf-8').replace('| Route Artwork Height | 2.4 |', '| Route Artwork Height | 3.15 |'))
path = ROOT / 'Assets/Documention/SCRIPT_INDEX.md'
text = path.read_text(encoding='utf-8').replace('Route Artwork Height 为单张走向插画高度，默认 2.4（相机 Size 5 时占画面高 24%）', 'Route Artwork Height 控制显示高度；六时期预制体按婴儿 1.50、童年 2.40、少年 3.15、青年 3.60、中年 3.53、老年 3.15 配置（脚本新组件默认值仍为 2.4）')
write(path, text)
path = ROOT / 'Assets/Documention/UPGRADE.md'
text = path.read_text(encoding='utf-8')
record = '\n## 六时期身高比例\n\n以童年 2.40 为基准，六时期预制体显示高度依次为：婴儿 1.50（爬行）、童年 2.40、少年 3.15、青年 3.60、中年 3.53、老年 3.15。同步美术子节点缩放、生成脚本及导入记录，并移除童年场景旧的美术缩放覆盖。尺寸表与脚底对齐说明见 [五阶段专属动画与预制体说明](五阶段专属动画与预制体说明.md)。\n'
if '## 六时期身高比例' not in text:
    write(path, text + record)

# Show the actual idle cutouts at a shared world-to-pixel scale and baseline.
font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 24)
small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 19)
def comparison(roles, output):
    image = Image.new('RGB', (240*len(roles), 590), '#e9eef2')
    draw = ImageDraw.Draw(image)
    draw.text((24, 15), '六时期身高 · 童年 2.40 为基准 · 相同显示比例与脚底基线', font=small, fill='#26394b')
    baseline = 465
    draw.line((15, baseline, image.width-15, baseline), fill='#6a8195', width=2)
    for i, role in enumerate(roles):
        path = ROOT / (f'Assets/Sprite/少年动画/待机/少年小尺寸.png' if role == '少年' else f'Assets/Sprite/{role}动画/待机/{role}_待机.png')
        art = Image.open(path).convert('RGBA')
        bbox = art.getchannel('A').point(lambda a: 255 if a > 16 else 0).getbbox()
        art = art.crop(bbox)
        height = round(HEIGHTS[role]*100)
        art = art.resize((round(art.width*height/art.height), height), Image.Resampling.LANCZOS)
        image.paste(art, (i*240+(240-art.width)//2, baseline-height), art)
        draw.text((i*240+120, 487), f'{role}  {HEIGHTS[role]:.2f}', font=font, fill='#26394b', anchor='mt')
        draw.text((i*240+120, 530), '爬行姿态' if role == '婴儿' else f'童年的 {HEIGHTS[role]/2.4:.3g} 倍', font=small, fill='#53697a', anchor='mt')
    image.save(ROOT / 'outputs/six-stage-animation' / output)
comparison(list(HEIGHTS), '六阶段身高对照.png')
comparison([r for r in HEIGHTS if r != '少年'], '五阶段动画尺寸对照.png')
print('Updated six prefab heights, edit-mode scales, generator, manifest, MD and shared-baseline previews.')

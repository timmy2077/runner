"""Import supplied flashcard and build the initial editable route catalogue. Run with bundled Python."""
import json
import sys
if "--rebuild-defaults" not in sys.argv:
    raise SystemExit("Use --rebuild-defaults only to rebuild and replace the sample route/event assets. Edit existing assets in Unity for normal configuration.")
import pathlib
import shutil
import uuid
from collections import deque
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[1]
ART = ROOT / 'Assets/Resources/JourneyArt'
ART.mkdir(parents=True, exist_ok=True)
shutil.copyfile(pathlib.Path.home() / 'Downloads/闪卡.png', ART / 'AdolescentFootballCard.png')
image = Image.open(ART / 'AdolescentFootballCard.png').convert('RGBA')
# The reference card contains one character inside a cream panel. Flood only the
# panel's connected background; preserve white shirt and sticker outline.
portrait = image.crop((250, 185, 750, 1105))
pixels = portrait.load()
w, h = portrait.size
background = pixels[0, h // 2][:3]
queue = deque((x, y) for x in range(w) for y in (0, h-1))
queue.extend((x, y) for y in range(h) for x in (0, w-1))
seen = set()
while queue:
    x, y = queue.popleft()
    if (x, y) in seen: continue
    seen.add((x, y))
    rgb = pixels[x, y][:3]
    if max(abs(rgb[i] - background[i]) for i in range(3)) > 42: continue
    pixels[x, y] = (*rgb, 0)
    for a, b in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
        if 0 <= a < w and 0 <= b < h and (a,b) not in seen: queue.append((a,b))
components = []
visited = set()
for y in range(h):
    for x in range(w):
        if pixels[x,y][3] == 0 or (x,y) in visited: continue
        component = []
        queue = deque([(x,y)])
        visited.add((x,y))
        while queue:
            a,b=queue.popleft(); component.append((a,b))
            for c,d in ((a-1,b),(a+1,b),(a,b-1),(a,b+1)):
                if 0 <= c < w and 0 <= d < h and (c,d) not in visited and pixels[c,d][3] > 0:
                    visited.add((c,d)); queue.append((c,d))
        components.append(component)
largest=max(components,key=len)
for component in components:
    if component is largest: continue
    for x,y in component: pixels[x,y]=(0,0,0,0)
portrait = portrait.crop(portrait.getbbox())
portrait.save(ART / 'RouteCharacterPreview.png')
silhouette = Image.new('RGBA', portrait.size, (255,255,255,0))
silhouette.putalpha(portrait.getchannel('A'))
silhouette.save(ART / 'RouteLockedSilhouette.png')

def meta(path, importer=None):
    target = pathlib.Path(str(path)+'.meta')
    if target.exists():
        return next(line.split(': ')[1] for line in target.read_text(encoding='utf-8').splitlines() if line.startswith('guid:'))
    guid = uuid.uuid4().hex
    if path.is_dir(): text = f'fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n'
    elif path.suffix == '.png':
        text = f'''fileFormatVersion: 2
guid: {guid}
TextureImporter:
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    enableMipMap: 0
  isReadable: 0
  textureType: 8
  textureShape: 1
  spriteMode: 1
  spritePixelsToUnits: 350
  spritePivot: {{x: 0.5, y: 0.5}}
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  alphaIsTransparency: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    wrapU: 1
    wrapV: 1
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    spriteID: {uuid.uuid4().hex}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
  userData:
  assetBundleName:
  assetBundleVariant:
'''
    elif path.suffix == '.asset': text = f'fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n'
    else: text = f'fileFormatVersion: 2\nguid: {guid}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n'
    target.write_text(text, encoding='utf-8')
    return guid

ROUTES = ROOT / 'Assets/Script/Runtime/Routes'
for path in [ROUTES, ART, *ROUTES.glob('*.cs'), *ART.glob('Adolescent*.png'), *ART.glob('Route*.png')]: meta(path)
portrait_guid = meta(ART / 'RouteCharacterPreview.png')
card_guid = meta(ART / 'AdolescentFootballCard.png')
silhouette_guid = meta(ART / 'RouteLockedSilhouette.png')
settings_guid = meta(ROUTES / 'JourneyRouteSettings.cs')
catalogue = [
    (1, 'C', [('explorer','探索自然','小小探索家','想把每一片叶子认清。'), ('artist','学习绘画','画出想象','把脑海里的世界画给你看。'), ('sport','喜欢运动','追风的孩子','和朋友一起跑向风。')]),
    (2, 'T', [('football','奔向球场','少年小智','这是一首简单的歌，没有什么独特，我得到了惩罚啊～'), ('science','钻研科学','未来的研究者','先问为什么，再试一次。'), ('literature','热爱文字','写下青春','把不能说出口的心事写下来。')]),
    (3, 'Y', [('doctor','成为医生','白衣的日常','今天，也想接住一个人的不安。'), ('teacher','成为老师','课堂里的光','让另一个人看见自己的可能。'), ('creator','自由创作','自己的节奏','认真做着喜欢的事情。')]),
    (4, 'M', [('professional','专注事业','深耕这一程','不再赶路，也在向前。'), ('family','陪伴家人','回家的灯','给重要的人留一盏灯。'), ('balance','平衡生活','留白的日子','让责任和自己都有位置。')]),
]
q = lambda s: json.dumps(s, ensure_ascii=False)
header = lambda guid,name: f'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid}, type: 3}}
  m_Name: {name}
  m_EditorClassIdentifier:
'''
route_yaml = header(settings_guid,'JourneyRouteSettings') + '  routes:\n'
event_guid = meta(ROOT / 'Assets/Script/Runtime/Events/LifeEventSettings.cs')
event_yaml = header(event_guid,'LifeEventSettings') + '  events:\n'
colors = [(0.45,0.72,0.45),(0.30,0.57,0.85),(0.25,0.58,0.56),(0.75,0.49,0.31)]
for stage,prefix,entries in catalogue:
    for key,title,card,quote in entries:
        rid=f'{prefix}_{key}'
        description=f'{["","童年","少年","青年","中年"][stage]}的选择：{title}'
        art = f'{{fileID: 21300000, guid: {card_guid}, type: 3}}' if rid == 'T_football' else '{fileID: 0}'
        r,g,b = colors[stage-1]
        route_yaml += f'''  - routeId: {rid}
    stage: {stage}
    title: {q(title)}
    description: {q(description)}
    cardTitle: {q(card)}
    cardQuote: {q(quote)}
    cardSprite: {art}
    characterSprite: {{fileID: 21300000, guid: {portrait_guid}, type: 3}}
    characterAnimator: {{fileID: 0}}
    characterVisualPrefab: {{fileID: 0}}
    usesPreviewArt: {0 if rid == 'T_football' else 1}
    accent: {{r: {r}, g: {g}, b: {b}, a: 1}}
'''
    for slot,kind,progress in [(1,0,.15),(2,1,.35),(3,2,.58)]:
        title = {1:'给自己一份支持',2:'这一次，走向哪里',3:'走过心魔之前'}[slot]
        prompt = {1:'每个人都可以有自己的节奏。选择一份陪你走过这段时期的帮助。',2:'三条路都值得认真走过。你的选择会改变这一时期的角色，并留下一张闪卡。',3:'前方的影子正在靠近。你想怎样照顾此刻的自己？'}[slot]
        event_yaml += f'''  - eventId: {prefix}0{slot}
    stage: {stage}
    kind: {kind}
    triggerProgress: {progress}
    title: {q(title)}
    prompt: {q(prompt)}
    options:
'''
        for index in range(3):
            if slot == 2:
                key,answer,trait,quote = entries[index]
                rid=f'{prefix}_{key}'
                effect='切换这一时期的角色，获得对应闪卡并加入图鉴。'
                benefit,amount=0,0
            else:
                rid=''
                answer,trait,effect,benefit,amount=[('允许别人帮助我','一次守护','本期抵挡一次障碍接触，随后短暂保护。',1,1),('先看清前面的路','多一点观察','本期 Boss 危险预告延长0.5秒。',2,.5),('留一点喘息的时间','从容起步','本期每次抉择后继续前行，保护3秒。',3,3)][index]
                if slot==3 and index==2: effect='本期每次抉择后继续前行，保护3秒。'
            event_yaml += f'''    - optionId: {prefix}0{slot}_{'ABC'[index]}
      answer: {q(answer)}
      traitName: {q(trait)}
      plannedEffect: {q(effect)}
      resultText: {q('这一次，你选择了'+answer+'。')}
      narrativeFlag: {q(rid)}
      routeId: {q(rid)}
      benefit: {benefit}
      benefitAmount: {amount}
'''
event_yaml += '''  scheduleByProgress: 1
  resumeCountdownSeconds: 3
  keyboardShortcuts: 1
  verboseLogging: 0
  cardFontSize: 24
  backdropOpacity: 0.96
  fontOverride: {fileID: 0}
'''
route_path=ROOT/'Assets/Resources/JourneyRouteSettings.asset'
route_yaml += f'  lockedSilhouette: {{fileID: 21300000, guid: {silhouette_guid}, type: 3}}\n'
route_path.write_text(route_yaml,encoding='utf-8'); meta(route_path)
(ROOT/'Assets/Resources/LifeEventSettings.asset').write_text(event_yaml,encoding='utf-8')
print('Built 12 route definitions, 12 events, reference card and reusable preview portrait.')

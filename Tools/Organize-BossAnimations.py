"""Explicit, GUID-preserving Boss animation folder migration. Preview by default."""
import argparse
import hashlib
import json
import re
import uuid
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/boss-animation-organization'
BASE = 'Assets/Sprite/Boss动画'
MOVES = [
    ('童年期Boss/Pounce', '童年期/黑影怪/扑袭'),
    ('童年期Boss', '童年期/黑影怪/待机'),
    ('少年期Boss动画', '少年期/试卷龙/小龙/待机'),
    ('小龙哈气_帧图片', '少年期/试卷龙/小龙/哈气攻击'),
    ('少年期Boss动画2', '少年期/试卷龙/大龙/待机'),
    ('大龙哈气_帧图片', '少年期/试卷龙/大龙/哈气攻击'),
    ('大龙仰天长笑_帧图片', '少年期/试卷龙/大龙/仰天长笑预告'),
    ('青年期Boss 1', '青年期/路牌巨人/普通形态/待机'),
    ('青年期Boss_暴走1', '青年期/路牌巨人/暴走形态/待机'),
    ('青年期boss1_列车', '青年期/路牌巨人/共用攻击/列车'),
    ('龙卷风_帧图片', '中年期/时间旋风/小旋风/待机'),
    ('大龙卷风', '中年期/时间旋风/大旋风/待机'),
]
MAPPING = [('Assets/Sprite/' + old, BASE + '/' + new) for old, new in MOVES]


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def remap(path):
    for old, new in sorted(MAPPING, key=lambda pair: len(pair[0]), reverse=True):
        if path == old + '.meta': return new + '.meta'
        if path == old or path.startswith(old + '/'): return new + path[len(old):]
    return path


def folder(path):
    if path.exists(): return
    if not path.resolve().is_relative_to((ROOT / 'Assets').resolve()):
        raise RuntimeError('Folder outside Assets: ' + str(path))
    folder(path.parent)
    path.mkdir()
    Path(str(path) + '.meta').write_text(
        f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n'
        '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def update_source(relative):
    path = ROOT / relative
    raw = path.read_bytes()
    text = raw.decode('utf-8-sig')
    for old, new in sorted(MAPPING, key=lambda pair: len(pair[0]), reverse=True):
        text = text.replace(old, new)
    if relative.endswith('GhostPounceWorkshop.cs'):
        text = text.replace('AssetDatabase.CreateFolder("' + BASE + '/童年期/黑影怪/待机", "Pounce")',
                            'AssetDatabase.CreateFolder("' + BASE + '/童年期/黑影怪", "扑袭")')
    if relative.endswith('BossPrefabTools.cs'):
        text = text.replace('"童年期Boss", "少年期Boss动画", "少年期Boss动画2"',
            '"Boss动画/童年期/黑影怪/待机", "Boss动画/少年期/试卷龙/小龙/待机", "Boss动画/少年期/试卷龙/大龙/待机"')
    if text != raw.decode('utf-8-sig'):
        backup = OUT / 'Before' / relative
        backup.parent.mkdir(parents=True, exist_ok=True)
        backup.write_bytes(raw)
        if b'\r\n' in raw: text = text.replace('\r\n', '\n').replace('\n', '\r\n')
        path.write_bytes((b'\xef\xbb\xbf' if raw.startswith(b'\xef\xbb\xbf') else b'') + text.encode('utf-8'))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    if (OUT / 'applied.json').exists() or (ROOT / BASE).exists():
        raise RuntimeError('Already organized; refusing to overwrite authored folders.')
    inventory = {}
    for old, new in MAPPING:
        source = ROOT / old
        if not source.is_dir() or not Path(str(source) + '.meta').exists():
            raise RuntimeError('Missing source directory or meta: ' + old)
        if (ROOT / new).exists() or Path(str(ROOT / new) + '.meta').exists():
            raise RuntimeError('Destination exists: ' + new)
        for file in [Path(str(source) + '.meta'), *[p for p in source.rglob('*') if p.is_file()]]:
            relative = file.relative_to(ROOT).as_posix()
            inventory[relative] = {'target': remap(relative), 'sha256': digest(file)}
    counts = dict(Counter(Path(p).suffix for p in inventory))
    print(json.dumps({'folders': len(MAPPING), 'files': len(inventory), 'types': counts, 'apply': args.apply}, ensure_ascii=False))
    if not args.apply: return
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'baseline.json').write_text(json.dumps(inventory, ensure_ascii=False, indent=2), encoding='utf-8')
    for old, new in MAPPING:  # Child Pounce first, before its parent directory.
        source, target = ROOT / old, ROOT / new
        folder(target.parent)
        Path(str(source) + '.meta').rename(Path(str(target) + '.meta'))
        source.rename(target)
    for old, info in inventory.items():
        if digest(ROOT / info['target']) != info['sha256']:
            raise RuntimeError('Moved asset or metadata changed: ' + old)
    for path in ['Assets/Editor/GhostPounceWorkshop.cs', 'Assets/Editor/BossPrefabTools.cs', 'Tools/Configure-BossArena.cs']:
        update_source(path)
    doc = ROOT / 'Assets/Documention/Boss动画目录使用指引.md'
    if doc.exists(): raise RuntimeError('Documentation already exists; preserve authored file')
    rows = '\n'.join('| `' + old + '` | `' + new + '` |' for old, new in MOVES)
    doc.write_text('''# Boss 动画目录使用指引

Boss 逐帧素材统一放在 `Assets/Sprite/Boss动画/`，按时期、Boss、形态和动作分类。每个动作目录保留原 PNG、AnimationClip 和旧 AnimatorController，文件名不改；图片、动画与 metadata 字节不改，GUID 保持不变。

| 时期 | Boss | 动作分类 |
| --- | --- | --- |
| 童年期 | 黑影怪 | 待机、扑袭 |
| 少年期 | 试卷龙 | 小龙／大龙的待机、哈气攻击；大龙另有仰天长笑预告 |
| 青年期 | 路牌巨人 | 普通形态／暴走形态的待机；共用攻击／列车 |
| 中年期 | 时间旋风 | 小旋风／大旋风的待机旋转 |

## 在 Unity 中编辑

1. Project 进入 `Assets/Sprite/Boss动画`，展开相应时期、形态和动作。
2. `.png` 是帧图，`.anim` 是动画片段；在 Animation 窗口打开片段可直接调帧顺序与时间。
3. 正式关卡使用 `Assets/Resources/Boss/Campaign` 中的 BossDefinition，修改对应 Forms → Animations 插槽即可换动作。无需重新生成 Boss 预制体。
4. 通用控制器仍在 `Assets/Animation/Boss/UniversalBoss.controller`。动作目录保留的旧控制器用于原资源预览，不替换正式公用控制器。
5. 黑影怪扑袭的原片段仍保留原绑定路径；正式战斗用的重绑定版本仍在 `Assets/Animation/Boss/Campaign/GhostPounceCombat.anim`，不要互换。
6. 中旋风目前只有静态外观 `Assets/Art/Boss/MediumWhirlwind.png`，没有独立动画序列，因此未编造新的中旋风动画目录。

## 旧目录对照

旧目录均原位于 `Assets/Sprite/`；新目录均相对于 `Assets/Sprite/Boss动画/`。

| 原目录 | 新目录 |
| --- | --- |
''' + rows + '''

本次是目录整理，不重建预制体、不改变 Boss 血量、攻击、动画内容或关卡配置。编辑器黑影怪工具、示例 Boss 创建工具及 BossArena 配置工具的硬编码路径已同步更新。

`Tools/Organize-BossAnimations.py` 默认只预览，显式 `--apply` 才迁移；已整理后拒绝重复覆盖。哈希清单与迁移报告在 `outputs/boss-animation-organization`。日常直接在 Unity 编辑资产，不重复运行迁移工具。
''', encoding='utf-8')
    Path(str(doc) + '.meta').write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
    campaign_doc = ROOT / 'Assets/Documention/Boss专属关卡与过场流程.md'
    text = campaign_doc.read_text(encoding='utf-8-sig')
    replacements = {
        '| 童年：黑影怪 |': '| 童年：黑影怪 | `Assets/Sprite/Boss动画/童年期/黑影怪/`，待机／扑袭 | 原 idle 与 GhostPounce；正式战斗使用 `Assets/Animation/Boss/Campaign/GhostPounceCombat.anim`，原动画内容不改。 |',
        '| 少年：试卷长龙 |': '| 少年：试卷长龙 | `Boss动画/少年期/试卷龙/`，小龙 → 大龙 | 各形态的待机／哈气攻击；大龙另有仰天长笑预告。 |',
        '| 青年：路牌巨人 |': '| 青年：路牌巨人 | `Boss动画/青年期/路牌巨人/`，普通形态 → 暴走形态 | 各形态待机；攻击使用共用攻击／列车。 |',
        '| 中年：时间旋风 |': '| 中年：时间旋风 | `Boss动画/中年期/时间旋风/`，小旋风 → 中旋风静态图 → 大旋风 | 小／大旋风的待机旋转循环；中旋风静态图仍在 `Assets/Art/Boss/MediumWhirlwind.png`。 |',
    }
    text = '\n'.join(next((new for prefix, new in replacements.items() if line.startswith(prefix)), line) for line in text.split('\n'))
    campaign_doc.write_text(text, encoding='utf-8')
    with (ROOT / 'Assets/Documention/SCRIPT_INDEX.md').open('a', encoding='utf-8') as stream:
        stream.write('\n\n## 2026-12-07 Boss 动画目录归类\n\n| 工具 | 用途 |\n| --- | --- |\n| `Tools/Organize-BossAnimations.py` | 显式整理 11 个 Boss 素材根目录及黑影怪 Pounce 子目录至 `Assets/Sprite/Boss动画`，按四时期／形态／动作分类，连同 metadata 移动并逐文件核对 SHA-256；更新三个编辑器／配置工具的旧路径。默认预览，`--apply` 才执行，已整理拒绝覆盖，不自动运行或重建预制体。 |\n\n未新增运行时组件。配置与旧目录对照见[Boss动画目录使用指引](Boss动画目录使用指引.md)。\n')
    result = {'verified': True, 'movedFiles': len(inventory), 'types': counts, 'folders': dict(MOVES)}
    (OUT / 'applied.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Moved assets and folder metadata verified byte-for-byte; source paths and Chinese documentation updated.')


if __name__ == '__main__': main()

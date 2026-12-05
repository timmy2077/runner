"""Curate CC0 audio and deterministic sound-design candidates; never bind game events."""
from pathlib import Path
import csv
import hashlib
import html
import io
import json
import shutil
import sys
import uuid
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
SOURCES = ROOT / 'outputs/game-sfx-sourcing'
sys.path.insert(0, str(SOURCES / 'python-deps'))
import numpy as np
import soundfile as sf

PACK = ROOT / 'outputs/game-sfx-pack'
ASSETS = ROOT / 'Assets/Audio/JourneySFX'
RATE = 44100
RNG = np.random.default_rng(20261205)
ITEMS = []
CACHE = {}


def normalize(x, peak=.65):
    x = np.asarray(x, dtype=np.float64).reshape(-1).copy()
    assert x.size and np.isfinite(x).all()
    x -= np.mean(x)
    amplitude = np.max(np.abs(x))
    if amplitude > 1e-9:
        x *= peak / amplitude
    edge = min(len(x) // 4, int(.004 * RATE))
    if edge:
        x[:edge] *= np.linspace(0, 1, edge)
        x[-edge:] *= np.linspace(1, 0, edge)
    return x


def resample(x, length):
    return np.interp(np.linspace(0, len(x) - 1, max(1, int(length))), np.arange(len(x)), x)


def source(slug, name, speed=1):
    key = (slug, name)
    if key not in CACHE:
        member = 'Audio/' + name + '.ogg'
        with ZipFile(SOURCES / (slug + '.zip')) as archive:
            signal, rate = sf.read(io.BytesIO(archive.read(member)), always_2d=True)
        signal = signal.mean(axis=1)
        signal = resample(signal, len(signal) * RATE / rate)
        CACHE[key] = signal
    signal = CACHE[key].copy()
    if speed != 1:
        signal = resample(signal, len(signal) / speed)
    return signal, {'pack': slug, 'member': 'Audio/' + name + '.ogg',
                    'page': 'https://kenney.nl/assets/' + slug, 'license': 'CC0-1.0', 'speed': speed}


def noise(duration, low=120, high=5000):
    n = int(RATE * duration)
    data = RNG.normal(0, 1, n)
    frequencies = np.fft.rfftfreq(n, 1 / RATE)
    spectrum = np.fft.rfft(data)
    gain = (1 - np.exp(-(frequencies / max(1, low)) ** 4)) * np.exp(-(frequencies / high) ** 4)
    data = np.fft.irfft(spectrum * gain, n)
    return data / max(np.max(np.abs(data)), 1e-9)


def swoosh(duration=.32, reverse=False, low=200, high=4400):
    t = np.linspace(0, 1, int(RATE * duration), endpoint=False)
    envelope = np.sin(np.pi * t) ** 2 * (.4 + .6 * t)
    result = noise(duration, low, high) * envelope
    return result[::-1] if reverse else result


def chirp(start, end, duration, decay=5):
    t = np.arange(int(RATE * duration)) / RATE
    f = start * np.exp(np.log(end / start) * t / duration)
    phase = 2 * np.pi * np.cumsum(f) / RATE
    envelope = (1 - np.exp(-t / .006)) * np.exp(-t * decay / duration)
    return (np.sin(phase) + .16 * np.sin(2 * phase)) * envelope


def mix(*layers):
    size = max(int(offset * RATE) + len(signal) for offset, signal, gain in layers)
    result = np.zeros(size)
    for offset, signal, gain in layers:
        start = int(offset * RATE)
        result[start:start + len(signal)] += signal * gain
    return result


def chime(notes, step=.12, duration=.55):
    return mix(*[(i * step, chirp(note, note * .998, duration, 5), .62 ** (i * .2)) for i, note in enumerate(notes)])


def ghost(duration=1.0, rising=True):
    n = int(duration * RATE)
    t = np.arange(n) / RATE
    base = 135 + (55 if rising else -55) * (t / duration)
    phase = np.cumsum(2 * np.pi * base / RATE)
    envelope = np.sin(np.pi * t / duration) ** 1.4
    return envelope * (.45 * np.sin(phase + .6 * np.sin(2 * np.pi * 3 * t)) +
                       .16 * np.sin(phase * 1.49) + .3 * noise(duration, 250, 1500))


def water(kind):
    if kind == 'charge':
        return mix((0, swoosh(.65, low=160, high=2500), .5),
                   (.1, chirp(160, 480, .5, .8), .25))
    if kind == 'shot':
        return mix((0, chirp(650, 120, .19, 5), .7), (0, noise(.16, 450, 4300) * np.exp(-np.linspace(0, 7, int(.16 * RATE))), .5))
    if kind == 'fly':
        return mix((0, swoosh(.26, low=500, high=3200), .4), (.04, chirp(750, 500, .2, 3), .14))
    layers = [(0, noise(.36, 180, 6000) * np.exp(-np.linspace(0, 7, int(.36 * RATE))), .45)]
    for i in range(8):
        freq = RNG.uniform(430, 1700)
        layers.append((RNG.uniform(0, .19), chirp(freq, freq * .45, RNG.uniform(.04, .13)), RNG.uniform(.08, .3)))
    return mix(*layers)


def add(category, key, label, signal, sources=None, notes='', peak=.62, loop=False):
    assert key not in {item['key'] for item in ITEMS}, key
    relative = category + '/' + key + '.wav'
    path = PACK / 'Audio' / relative
    path.parent.mkdir(parents=True, exist_ok=True)
    signal = normalize(signal, peak)
    if loop:
        # Match both value and local texture across the loop boundary using a crossfade.
        n = min(RATE, len(signal) // 4)
        head, tail = signal[:n].copy(), signal[-n:].copy()
        blended = tail * np.linspace(1, 0, n) + head * np.linspace(0, 1, n)
        signal = np.concatenate((blended, signal[n:-n]))
        signal[-1] = signal[0]
    sf.write(path, signal, RATE, subtype='PCM_16')
    ITEMS.append({'key': key, 'category': category, 'label': label, 'file': relative,
                  'duration': round(len(signal) / RATE, 3), 'sample_rate': RATE, 'channels': 1,
                  'loop': loop, 'kind': 'CC0素材整理/处理' if sources else '原创程序合成候选',
                  'sources': sources or [], 'notes': notes,
                  'sha256': hashlib.sha256(path.read_bytes()).hexdigest()})


def sourced(category, key, label, pack, name, speed=1, peak=.62, notes=''):
    signal, origin = source(pack, name, speed)
    add(category, key, label, signal, [origin], notes, peak)


def build():
    assert not ASSETS.exists(), 'Refusing to overwrite an existing curated/edited asset folder.'
    assert not (PACK / 'manifest.json').exists(), 'Refusing to overwrite an existing curated pack.'
    PACK.mkdir(parents=True, exist_ok=True)
    # Natural one-shot families, for animation-timed steps rather than an endless loop.
    for material, label, source_material, speed in [
        ('Wood', '木地板脚步', 'wood', 1), ('Dirt', '土路脚步候选', 'grass', .95),
        ('Track', '塑胶跑道脚步候选', 'carpet', 1.12),
        ('Gravel', '轨道碎石脚步候选', 'snow', 1.12), ('Asphalt', '沥青脚步候选', 'concrete', 1)]:
        for i in range(4):
            sourced('01_Footsteps', f'Footstep_{material}_{i+1:02}', label + f' {i+1}',
                    'impact-sounds', f'footstep_{source_material}_{i:03}', speed=speed, peak=.46,
                    notes='来自 ' + source_material + ' 接触声；材质为选用建议，需结合画面试听。')
    for i in range(3):
        sourced('01_Footsteps', f'Infant_Crawl_{i+1:02}', f'幼儿爬行触地候选 {i+1}',
                'impact-sounds', f'impactSoft_medium_{i:03}', speed=1.15, peak=.35)
        sourced('01_Footsteps', f'Elder_Cane_{i+1:02}', f'老人拐杖落地候选 {i+1}',
                'impact-sounds', f'impactWood_light_{i:03}', speed=.9, peak=.39)

    add('02_Player', 'Jump', '起跳轻风', mix((0, swoosh(.2), .45), (0, chirp(180, 460, .18, 3), .2)), peak=.5)
    add('02_Player', 'DoubleJump', '二段跳轻风', mix((0, swoosh(.24), .4), (.02, chirp(320, 700, .2), .25)), peak=.52)
    sourced('02_Player', 'Land_Soft', '轻落地', 'impact-sounds', 'impactSoft_medium_003', peak=.5)
    sourced('02_Player', 'Land_Heavy', '重落地', 'impact-sounds', 'impactSoft_heavy_000', speed=.9, peak=.62)
    add('02_Player', 'Sprint_Start', '冲刺起势', swoosh(.42, high=4000), peak=.5)
    for key, label, reverse in [('Lane_Far', '切远道', False), ('Lane_Near', '切近道', True)]:
        cloth, origin = source('rpg-audio', 'cloth1' if not reverse else 'cloth2', 1.25)
        add('02_Player', key, label, mix((0, swoosh(.25, reverse), .2), (0, cloth, .6)), [origin], peak=.46)
    cloth, origin = source('rpg-audio', 'cloth3', .85)
    add('02_Player', 'Slide', '滑铲布料摩擦', mix((0, cloth, .55), (0, swoosh(.5, low=300, high=2300), .3)), [origin], peak=.48)
    sourced('02_Player', 'Player_Hit', '角色受击', 'impact-sounds', 'impactPunch_medium_001', speed=.85, peak=.68)
    sourced('02_Player', 'Obstacle_Bump', '障碍碰撞', 'impact-sounds', 'impactSoft_heavy_002', peak=.6)
    add('02_Player', 'Fall', '坠落提示', mix((0, chirp(300, 70, .65, 2.8), .5), (0, swoosh(.5, True), .15)), peak=.5)
    add('02_Player', 'Death', '死亡短提示', chime([330, 247, 165], .18, .8), notes='短音效，不是背景音乐。', peak=.52)
    add('02_Player', 'Memory_Pickup', '拾取记忆碎片', chime([880, 1320], .06, .4), peak=.48)
    add('02_Player', 'Skill_Unlock', '能力解锁', chime([440, 660, 880], .1, .55), peak=.52)

    add('03_Boss', 'Ghost_Peek', '幽灵探头', ghost(.55), peak=.35)
    add('03_Boss', 'Ghost_Enter', '幽灵入场', ghost(1.1), peak=.5)
    add('03_Boss', 'Attack_Warning', 'Boss攻击预警', chime([700, 700], .16, .15), notes='与攻击动画预警同步；优先于装饰声。', peak=.65)
    for key, label, kind, peak in [('Water_Charge', '水弹蓄力', 'charge', .5), ('Water_Shot', '水弹发射', 'shot', .6),
                                   ('Water_Fly', '水弹掠过', 'fly', .28), ('Water_Splash', '水弹破裂水花', 'splash', .55)]:
        add('03_Boss', key, label, water(kind), notes='原创合成的卡通水感候选，并非真实录制。', peak=peak)
    hit, origin = source('impact-sounds', 'impactSoft_medium_001')
    add('03_Boss', 'Water_HitPlayer', '水弹命中角色', mix((0, water('splash'), .6), (0, hit, .45)), [origin], notes='CC0闷响与原创水花混合。', peak=.67)
    add('03_Boss', 'Shadow_Stretch', '阴影伸展攻击', mix((0, ghost(.65, False), .55), (0, swoosh(.55, low=70, high=1000), .4)), peak=.5)
    add('03_Boss', 'Ghost_Hit', '幽灵受击', mix((0, hit, .6), (0, ghost(.3, False), .4)), [origin], peak=.56)
    add('03_Boss', 'Ghost_Transform', 'Boss形态变化', mix((0, ghost(1.05), .65), (.1, swoosh(.85), .2)), peak=.62)
    add('03_Boss', 'Ghost_Defeat', 'Boss击败提示', mix((0, ghost(.8, False), .4), (.15, chime([330, 495, 660]), .45)), peak=.58)
    add('03_Boss', 'Ghost_Leave', '幽灵消散退场', ghost(.85, False), peak=.4)
    add('03_Boss', 'Elder_Encounter', '老年期特殊遭遇', chime([196, 294], .4, 1.4), peak=.42)

    book, book_origin = source('rpg-audio', 'bookFlip1', 1.1)
    add('04_ChoiceCards', 'Choice_Open', '抉择界面展开', mix((0, book, .6), (0, swoosh(.2), .2)), [book_origin], peak=.48)
    sourced('04_ChoiceCards', 'Choice_Select', '点选抉择卡片', 'interface-sounds', 'select_002', peak=.4)
    sourced('04_ChoiceCards', 'Choice_Confirm', '确认抉择', 'interface-sounds', 'confirmation_002', peak=.5)
    add('04_ChoiceCards', 'Choice_Result', '抉择结果展开', mix((0, book, .5), (.05, chime([392, 494], .12, .4), .25)), [book_origin], peak=.45)
    add('04_ChoiceCards', 'Route_Decided', '走向确定', mix((0, swoosh(.4), .25), (.08, chime([330, 440, 660]), .6)), peak=.53)
    add('04_ChoiceCards', 'Character_Change', '走向角色替换', swoosh(.36, high=3300), peak=.46)
    sourced('04_ChoiceCards', 'Flashcard_Appear', '闪卡甩入', 'rpg-audio', 'bookFlip2', speed=1.3, peak=.46)
    add('04_ChoiceCards', 'Flashcard_New', '首次收录闪卡', chime([523.25, 659.25, 783.99, 1046.5], .085, .5), peak=.52)

    for key, label, name in [
        ('UI_Click', '按钮点击', 'click_003'), ('UI_Back', '返回', 'back_001'),
        ('UI_Open', '界面打开', 'open_002'), ('UI_Close', '界面关闭', 'close_002'),
        ('UI_Pause', '暂停', 'toggle_001'), ('UI_Resume', '恢复', 'toggle_002'),
        ('UI_Slider', '音量滑条轻刻度', 'tick_001'), ('UI_Error', '操作暂不可用', 'error_002'),
        ('Name_Confirm', '确认名字', 'confirmation_001')]:
        sourced('05_UI', key, label, 'interface-sounds', name, peak=.42)
    add('05_UI', 'Countdown_Tick', '倒计时普通一声', chime([660], duration=.16), peak=.44)
    add('05_UI', 'Countdown_Go', '倒计时结束', chime([880, 1100], step=.06, duration=.24), peak=.52)

    for key, label, name, speed in [
        ('Scroll_Unroll', '开场长卷展开候选', 'bookOpen', .75),
        ('Envelope_Arrive', '信封甩入', 'cloth2', 1.0),
        ('Envelope_Land', '信封落定', 'bookPlace1', 1.1),
        ('Envelope_Open', '信封展开候选', 'bookOpen', 1.15),
        ('Letter_Pull', '信纸抽出', 'bookFlip3', .9),
        ('Book_Open', '图鉴开书', 'bookOpen', 1), ('Book_Close', '图鉴合书', 'bookClose', 1),
        ('Book_Page_01', '图鉴翻页 1', 'bookFlip1', 1), ('Book_Page_02', '图鉴翻页 2', 'bookFlip2', 1),
        ('Book_Page_03', '图鉴翻页 3', 'bookFlip3', 1),
        ('Card_Pick', '小卡片拿起候选', 'bookFlip1', 1.45),
        ('Card_Flip', '3D卡片翻面', 'bookFlip2', 1.4), ('Card_Put', '卡片放回', 'bookPlace2', 1.3)]:
        sourced('06_PaperBook', key, label, 'rpg-audio', name, speed=speed, peak=.45,
                notes='长卷、信封、卡片复用经变速的书纸素材，属于首次选型候选。' if key.startswith(('Scroll', 'Envelope', 'Letter', 'Card')) else '')
    seal, seal_origin = source('interface-sounds', 'click_001', .8)
    add('06_PaperBook', 'GiftSeal_Break', '点击封蜡候选', mix((0, seal, .55), (0, noise(.09, 800, 5000) * np.exp(-np.linspace(0, 9, int(.09 * RATE))), .1)), [seal_origin], peak=.46)
    add('06_PaperBook', 'Card_Expand3D', '进入3D卡片展示', mix((0, book, .4), (.02, swoosh(.22), .25)), [book_origin], peak=.47)
    add('07_Journey', 'Stage_Complete', '时期完成短提示', chime([392, 494, 587, 784], .13, .65), peak=.56)
    add('07_Journey', 'Stage_Transition', '进入下一时期', mix((0, swoosh(.65), .25), (.1, chime([330, 440, 495], .18, .7), .5)), peak=.48)
    add('07_Journey', 'Rebirth', '重生提示', chime([262, 392, 523], .22, .9), peak=.46)

    # Optional low-detail ambient sketches. Clearly distinguish synth sketches from field recordings.
    for key, label in [('Room', '卧室轻风底声'), ('Schoolyard', '操场轻风底声'),
                       ('Station', '车站远处列车底声'), ('City', '城市远处交通底声'),
                       ('Riverside', '河边风水底声'), ('ParkBirds', '公园鸟鸣候选')]:
        duration = 9
        t = np.arange(int(duration * RATE)) / RATE
        base = noise(duration, 45 if key in ('Station', 'City') else 150,
                     1100 if key in ('Room', 'City') else 2600)
        base *= .14 + .07 * np.sin(2 * np.pi * t / 4.5)
        if key in ('Station', 'City'):
            base += .035 * np.sin(2 * np.pi * 80 * t) * (.5 + .5 * np.sin(2 * np.pi * t / 9))
        if key == 'Riverside':
            base += noise(duration, 600, 6500) * .1 * (.8 + .2 * np.sin(2 * np.pi * t / 3))
        if key == 'ParkBirds':
            for start in [1.3, 1.65, 4.8, 5.15, 7.2]:
                bird = chirp(RNG.uniform(1700, 2100), RNG.uniform(2800, 3400), .16, 1.5)
                i = int(start * RATE);base[i:i+len(bird)] += bird * .2
        add('08_Ambience_Drafts', 'Ambient_' + key, label, base,
            notes='原创程序合成的环境底声草案，并非真实环境录音；无广播、无儿童人声。建议极低音量试用，可选循环。', peak=.12, loop=True)


def finish():
    licenses = PACK / 'Licenses';licenses.mkdir(exist_ok=True)
    used = sorted({source['pack'] for item in ITEMS for source in item['sources']})
    for slug in used:
        inventory = json.loads((SOURCES / (slug + '-inventory.json')).read_text(encoding='utf-8'))
        (licenses / (slug + '-License.txt')).write_text(inventory['licenses'][0]['text'], encoding='utf-8')
    (licenses / 'Original-Synthesis.txt').write_text(
        'Original procedural sound designs made for this project on 2026-12-05.\n'
        'No sampled third-party recording is used unless listed in manifest.json.\n'
        'Original synthesized audio is provided under CC0 1.0: https://creativecommons.org/publicdomain/zero/1.0/\n'
        'Kenney-derived clips retain the source CC0 license; see the adjacent license files.\n', encoding='utf-8')
    (PACK / 'manifest.json').write_text(json.dumps({'sample_format': 'PCM16 WAV, 44100 Hz, mono',
        'integration': '素材已放入项目，未绑定游戏事件', 'items': ITEMS}, indent=2, ensure_ascii=False), encoding='utf-8')
    columns = ['key', 'category', 'label', 'file', 'duration', 'kind', 'loop', 'notes', 'source']
    with (PACK / '音效清单.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=columns);writer.writeheader()
        for item in ITEMS:
            row = {key: item.get(key, '') for key in columns}
            row['source'] = ' | '.join(s['page'] + ' / ' + s['member'] for s in item['sources']) or '原创程序合成'
            writer.writerow(row)
    groups = {'01_Footsteps': '脚步与爬行', '02_Player': '角色动作', '03_Boss': 'Boss与水弹',
              '04_ChoiceCards': '抉择与闪卡', '05_UI': '界面操作', '06_PaperBook': '信封、书本与卡片',
              '07_Journey': '时期与重生', '08_Ambience_Drafts': '环境底声草案（可选）'}
    parts = ['<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">',
        '<title>浮生六阶 · 音效试听</title><style>body{font:16px system-ui;background:#f4eddc;color:#44392c;max-width:1180px;margin:32px auto;padding:0 20px}h1{font-size:26px}h2{margin-top:32px}input,button{font:inherit;padding:9px;border:1px solid #b9854b;border-radius:6px;background:#fffaf0;color:#44392c}input{width:min(90%,420px)}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(300px,1fr));gap:12px}.item{background:#fffaf0;padding:16px;border:1px solid #d7c6aa;border-radius:10px}.item strong{display:block;margin-bottom:8px}.meta{font-size:13px;color:#766655;line-height:1.6}audio{width:100%;margin:10px 0}a{color:#775421}summary{cursor:pointer}small{font-size:13px}</style>',
        '<h1>浮生六阶 · 音效试听素材包</h1>',
        f'<p>{len(ITEMS)} 个 WAV。CC0 素材及原创合成候选；已放进项目，尚未接入播放。推荐先听角色、预警、水弹和纸张。</p>',
        '<p><input id="search" placeholder="搜索中文用途或英文文件名"> <button id="stop">停止播放</button></p>',
        '<p><small>每次只播放一个声音。环境草案不是实地录音；土路／塑胶／碎石脚步是替代候选。音量请从较低开始。</small></p>']
    for category, title in groups.items():
        parts.append('<section><h2>' + title + '</h2><div class="grid">')
        for item in (x for x in ITEMS if x['category'] == category):
            label = html.escape(item['label']);key=html.escape(item['key']);path='Audio/' + item['file']
            parts.append(f'<article class="item" data-search="{label} {key}"><strong>{label}</strong>'
                f'<div class="meta">{key} · {item["duration"]:.2f} 秒<br>{item["kind"]}</div>'
                f'<audio controls preload="none" src="{path}" {"loop" if item["loop"] else ""}></audio>'
                f'<div><a href="{path}" download>下载 WAV</a></div>'
                f'<div class="meta">{html.escape(item["notes"])}</div></article>')
        parts.append('</div></section>')
    parts.append('<script>const clips=[...document.querySelectorAll("audio")];clips.forEach(a=>{a.volume=.5;a.addEventListener("play",()=>clips.forEach(b=>{if(a!==b)b.pause()}))});document.querySelector("#stop").onclick=()=>clips.forEach(a=>{a.pause();a.currentTime=0});document.querySelector("#search").oninput=e=>{const q=e.target.value.trim().toLowerCase();document.querySelectorAll(".item").forEach(a=>a.hidden=!a.dataset.search.toLowerCase().includes(q))};</script></html>')
    (PACK / '音效试听.html').write_text('\n'.join(parts), encoding='utf-8')

    ASSETS.mkdir(parents=True)
    shutil.copytree(PACK / 'Audio', ASSETS, dirs_exist_ok=True)
    shutil.copytree(licenses, ASSETS / 'Licenses')
    for name in ('manifest.json', '音效清单.csv'):
        shutil.copy2(PACK / name, ASSETS / name)
    folder_meta = 'fileFormatVersion: 2\nguid: {guid}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    audio_meta = '''fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 0
    quality: 1
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {{}}
  forceToMono: 1
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: JourneySFX curated candidate; bind explicitly in Inspector.
  assetBundleName: 
  assetBundleVariant: 
'''
    for directory in [ASSETS.parent, ASSETS] + [p for p in ASSETS.rglob('*') if p.is_dir()]:
        meta = Path(str(directory) + '.meta')
        if not meta.exists():meta.write_text(folder_meta.format(guid=uuid.uuid4().hex), encoding='utf-8')
    for path in ASSETS.rglob('*'):
        if not path.is_file() or path.suffix == '.meta':continue
        meta = Path(str(path) + '.meta')
        if meta.exists():continue
        if path.suffix == '.wav':text=audio_meta.format(guid=uuid.uuid4().hex)
        else:text='fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
        meta.write_text(text, encoding='utf-8')

    # Meaningful media checks: decode every deliverable, detect clipping, missing data and drift.
    for item in ITEMS:
        path=ASSETS/item['file'];data,rate=sf.read(path)
        assert rate==RATE and data.ndim==1 and len(data)>200 and np.isfinite(data).all(), path
        assert np.max(np.abs(data))<.99 and np.max(np.abs(data))>.02,path
        assert hashlib.sha256(path.read_bytes()).hexdigest()==item['sha256'],path
        if item['loop']:assert abs(data[-1]-data[0])<1/32768
    report={'audio_count':len(ITEMS),'cc0_derived_count':sum(bool(x['sources']) for x in ITEMS),
            'synthesized_count':sum(not x['sources'] for x in ITEMS),'wav_format':'44100 Hz / PCM16 / mono',
            'used_source_packs':used,'all_decode':True,'all_peaks_below_0_99':True,
            'game_events_bound':False,'categories':{k:sum(x['category']==k for x in ITEMS) for k in groups}}
    (PACK/'verification.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf-8')
    # A compact preview reel, with a CSV cue sheet, complements the individual browser players.
    selected=['UI_Click','Book_Open','Book_Page_01','GiftSeal_Break','Jump','DoubleJump','Sprint_Start','Slide',
              'Footstep_Wood_01','Footstep_Dirt_01','Footstep_Asphalt_01','Infant_Crawl_01','Elder_Cane_01',
              'Attack_Warning','Ghost_Enter','Water_Charge','Water_Shot','Water_Splash','Ghost_Leave',
              'Choice_Confirm','Flashcard_New','Stage_Complete','Rebirth']
    reel=[];cursor=0;cues=[]
    for key in selected:
        item=next(x for x in ITEMS if x['key']==key);data,rate=sf.read(PACK/'Audio'/item['file'])
        cues.append({'start_seconds':round(cursor,2),'label':item['label'],'key':key})
        reel.extend([data,np.zeros(int(.55*RATE))]);cursor+=(len(data)/RATE)+.55
    sf.write(PACK/'重点音效串听.wav',np.concatenate(reel),RATE,subtype='PCM_16')
    with (PACK/'串听时间表.csv').open('w',encoding='utf-8-sig',newline='') as stream:
        writer=csv.DictWriter(stream,fieldnames=['start_seconds','label','key']);writer.writeheader();writer.writerows(cues)
    archive=ROOT/'outputs/浮生六阶_音效素材包_第一版.zip'
    assert not archive.exists()
    with ZipFile(archive,'w',ZIP_DEFLATED) as z:
        for path in PACK.rglob('*'):
            if path.is_file():z.write(path,'浮生六阶_音效素材包/'+path.relative_to(PACK).as_posix())
    print(json.dumps(report,ensure_ascii=False))
    print(str(archive))


if __name__ == '__main__':
    build()
    finish()

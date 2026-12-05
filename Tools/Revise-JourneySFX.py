"""Explicit eight-clip revision, with protected backups and refreshed delivery previews."""
from pathlib import Path
import csv
import hashlib
import html
import importlib.util
import json
import re
import shutil
import wave
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('journey_sfx', ROOT / 'Tools/Build-JourneySFX.py')
sound = importlib.util.module_from_spec(spec)
spec.loader.exec_module(sound)
np, sf, RATE = sound.np, sound.sf, sound.RATE
PACK = ROOT / 'outputs/game-sfx-pack'
ASSETS = ROOT / 'Assets/Audio/JourneySFX'
REVIEW = ROOT / 'outputs/game-sfx-revision02'
KEYS = ['Death', 'Jump', 'Skill_Unlock', 'Attack_Warning', 'Ghost_Defeat', 'UI_Back', 'UI_Open', 'UI_Close']
TOKEN = '20261205-r02'


def soft_filter(signal, cutoff=3000):
    frequencies = np.fft.rfftfreq(len(signal), 1 / RATE)
    return np.fft.irfft(np.fft.rfft(signal) * np.exp(-(frequencies / cutoff) ** 4), len(signal))


def airy_sweep(duration, first, last, width=.22):
    """Moving resonant air, rather than a low sine-wave jump beep."""
    count = int(RATE * duration)
    white = sound.RNG.normal(0, 1, count)
    result, weights = np.zeros(count), np.zeros(count)
    window_size, hop = 1024, 192
    window = np.hanning(window_size)
    frequencies = np.fft.rfftfreq(window_size, 1 / RATE)
    for offset in range(-window_size + hop, count, hop):
        fraction = np.clip((offset + window_size / 2) / count, 0, 1)
        center = first * (last / first) ** fraction
        buffer = np.zeros(window_size)
        lo, hi = max(0, offset), min(count, offset + window_size)
        start, end = lo - offset, hi - offset
        buffer[start:end] = white[lo:hi]
        spectrum = np.fft.rfft(buffer * window)
        band = np.exp(-.5 * ((frequencies - center) / (center * width)) ** 2)
        frame = np.fft.irfft(spectrum * band, window_size) * window
        result[lo:hi] += frame[start:end]
        weights[lo:hi] += window[start:end] ** 2
    result /= np.maximum(weights, .02)
    t = np.linspace(0, 1, count, endpoint=False)
    envelope = (1 - np.exp(-t * 28)) * np.exp(-t * 3.6) * np.sin(np.pi * t) ** .55
    result *= envelope
    return result / max(np.max(np.abs(result)), 1e-9)


def bell(frequency, duration=.55, brightness=.2):
    t = np.arange(int(duration * RATE)) / RATE
    attack = 1 - np.exp(-t / .003)
    result = np.zeros_like(t)
    for multiple, gain, decay in [(1, .85, 5), (2.01, brightness, 9), (3.98, brightness * .35, 15)]:
        result += gain * np.sin(2 * np.pi * frequency * multiple * t) * np.exp(-t * decay / duration)
    return result * attack


def tail(signal, delay=.07, gain=.16, repeats=2):
    return sound.mix(*[(delay * i, signal, gain ** i) for i in range(repeats + 1)])


def make_clips():
    clips = {}
    # A single low, soft impact and descending breath, with no three-note failure jingle.
    t = np.arange(int(.7 * RATE)) / RATE
    low = np.sin(2 * np.pi * (115 * t - 32 * t * t)) * np.exp(-t * 9) * (1 - np.exp(-t * 200))
    death = sound.mix((0, low, .72), (.035, airy_sweep(.65, 850, 220, .45), .23))
    clips['Death'] = (death, [], '短促低沉落音＋渐弱气息，无旋律式失败提示。', .53)

    # The requested audible "xiu~": narrow air resonance follows an upward flick and a soft release.
    jump = sound.mix((0, airy_sweep(.24, 1050, 2850, .12), .8),
                     (.025, airy_sweep(.24, 2100, 950, .19), .32),
                     (0, sound.swoosh(.19, low=550, high=5000), .15))
    clips['Jump'] = (jump, [], '咻～：短促上扬的带气声哨音，轻尾音，无低频弹簧音。', .49)

    unlock = sound.mix((0, airy_sweep(.3, 850, 2200, .5), .12),
                       (.02, bell(659.25, .48, .17), .43),
                       (.10, bell(987.77, .48, .14), .3),
                       (.19, bell(1318.5, .58, .12), .24))
    clips['Skill_Unlock'] = (tail(unlock, .055, .12), [], '清亮解锁：轻铃逐层展开，短闪光尾音，减少电子蜂鸣感。', .52)

    # Two nonmusical, dry knocks with distinct timing; audible without a piercing alarm.
    n = int(.105 * RATE);t = np.arange(n) / RATE
    knock = (np.sin(2 * np.pi * 790 * t) + .38 * np.sin(2 * np.pi * 1220 * t)) * np.exp(-t * 64)
    knock *= 1 - np.exp(-t * 2200)
    knock += sound.noise(.105, 700, 3600) * np.exp(-t * 90) * .15
    warning = sound.mix((0, knock, .72), (.145, sound.resample(knock, len(knock) / 1.07), .85))
    clips['Attack_Warning'] = (warning, [], '笃、笃：两次清晰短敲击，第二下略紧，非旋律、无尖锐长鸣。', .64)

    # A release puff followed by a warm resolving glint; no ghost groan underneath.
    defeat = sound.mix((0, sound.swoosh(.36, low=220, high=2800), .16),
                       (.07, bell(523.25, .68, .12), .42),
                       (.15, bell(783.99, .7, .12), .3),
                       (.27, bell(1046.5, .85, .1), .23),
                       (.27, bell(1318.5, .85, .08), .13))
    clips['Ghost_Defeat'] = (tail(defeat, .075, .12), [], '驱散后轻亮收束：气流散开＋柔和和声音，去掉原幽灵低吟。', .54)

    click, click_origin = sound.source('impact-sounds', 'impactSoft_medium_004', 1.18)
    click = soft_filter(click, 2300)
    back = sound.mix((0, click, .6), (0, airy_sweep(.12, 1350, 550, .5), .1))
    clips['UI_Back'] = (back, [click_origin], '轻柔回退：短布面触碰，带很轻的下收气流。', .38)

    opening, open_origin = sound.source('rpg-audio', 'cloth1', 1.25)
    opening = soft_filter(opening, 2900)
    # Keep menu feedback short even if the source recording has a long release.
    opening = opening[:int(.23 * RATE)]
    opening *= np.sin(np.linspace(0, np.pi, len(opening))) ** .7
    ui_open = sound.mix((0, opening, .45), (0, airy_sweep(.22, 700, 1750, .65), .19))
    clips['UI_Open'] = (ui_open, [open_origin], '轻布面展开＋微上扬气流，替换原电子打开声。', .4)

    closing, close_origin = sound.source('rpg-audio', 'cloth2', 1.35)
    closing = soft_filter(closing, 2100)[:int(.21 * RATE)]
    closing *= np.sin(np.linspace(0, np.pi, len(closing))) ** .7
    ui_close = sound.mix((0, closing, .4), (0, airy_sweep(.19, 1300, 520, .6), .15),
                         (.11, click[:int(.10 * RATE)], .15))
    clips['UI_Close'] = (ui_close, [close_origin, click_origin], '轻布面收拢＋柔和落定，与打开成对、略向下收。', .38)
    return clips


def update_preview(items):
    page = PACK / '音效试听.html'
    text = page.read_text(encoding='utf-8')
    assert 'id="revision02"' not in text, 'Revision already applied.'
    by_key = {item['key']: item for item in items}
    pattern = r'<article class="item" data-search="([^"]+)">.*?</article>'

    def article(match):
        block = match.group()
        key = match.group(1).split()[-1]
        if key not in KEYS:
            return block
        item = by_key[key]
        block = block.replace('<article class="item"', '<article class="item" data-revised="1"')
        block = re.sub(r'<strong>.*?</strong>', '<strong>' + html.escape(item['label']) + ' · 已更新</strong>', block, count=1)
        block = re.sub(r'<div class="meta">.*?</div>',
                       f'<div class="meta">{key} · {item["duration"]:.2f} 秒<br>{item["kind"]}</div>', block, count=1)
        block = re.sub(r'<div class="meta">[^<>]*</div></article>$',
                       '<div class="meta">' + html.escape(item['notes']) + '</div></article>', block)
        # File name is unchanged for Unity references, version query invalidates cached audio.
        block = re.sub(r'((?:src|href)="Audio/[^"?]+\.wav)"', r'\1?v=' + TOKEN + '"', block)
        return block

    text = re.sub(pattern, article, text, flags=re.S)
    assert text.count('data-revised="1"') == 8
    notice = ('<div id="revision02"><p><strong>本轮已更新 8 项：</strong>死亡、起跳（咻～）、能力解锁、Boss攻击预警、Boss击败、返回、界面打开、界面关闭。</p>'
              '<p><button id="revisedOnly">只听本轮 8 项</button> <button id="showAll">显示全部</button> '
              '<a href="本轮8项试听.html">打开八项集中试听</a></p></div>')
    text = text.replace('<section>', notice + '<section>', 1)
    script = ('<script>document.querySelector("#revisedOnly").onclick=()=>{document.querySelector("#search").value="";'
              'document.querySelectorAll(".item").forEach(a=>a.hidden=a.dataset.revised!=="1")};'
              'document.querySelector("#showAll").onclick=()=>{document.querySelector("#search").value="";'
              'document.querySelectorAll(".item").forEach(a=>a.hidden=false)};</script>')
    text = text.replace('</html>', script + '</html>')
    page.write_text(text, encoding='utf-8')
    # A small focused page makes the requested replacement sounds easy to find.
    focused = ['<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">',
               '<title>浮生六阶 · 本轮八项音效</title><style>body{font:16px system-ui;max-width:760px;margin:32px auto;padding:0 20px;background:#f4eddc;color:#44392c}article{padding:16px;margin:12px 0;background:#fffaf0;border:1px solid #d7c6aa;border-radius:10px}audio{width:100%}p{line-height:1.7}small{color:#766655}a{color:#775421}</style>',
               '<h1>本轮八项音效</h1><p>项目素材、总试听页与下载包已同步更新。<a href="音效试听.html">全部音效</a></p>']
    for key in KEYS:
        item = by_key[key]
        focused.append('<article><h3>' + html.escape(item['label']) + '</h3><p>' + html.escape(item['notes']) +
                       '</p><audio controls preload="none" src="Audio/' + item['file'] + '?v=' + TOKEN + '"></audio>' +
                       f'<small>{key} · {item["duration"]:.2f} 秒</small></article>')
    focused.append('<script>const clips=[...document.querySelectorAll("audio")];clips.forEach(a=>{a.volume=.5;a.onplay=()=>clips.forEach(b=>{if(b!==a)b.pause()})});</script></html>')
    (PACK / '本轮8项试听.html').write_text('\n'.join(focused), encoding='utf-8')


def main():
    assert not REVIEW.exists(), 'Keep the previous revision backup; do not overwrite it.'
    manifest = json.loads((PACK / 'manifest.json').read_text(encoding='utf-8'))
    items = manifest['items']
    assert len(items) == 97
    by_key = {item['key']: item for item in items}
    clips = make_clips()
    assert set(clips) == set(KEYS)
    # Preflight every original before creating the backup or changing any files.
    original_hashes, meta_hashes = {}, {}
    for item in items:
        asset = ASSETS / item['file']
        sha = hashlib.sha256(asset.read_bytes()).hexdigest()
        assert sha == item['sha256'], 'Asset edited since manifest: ' + item['key']
        assert asset.read_bytes() == (PACK / 'Audio' / item['file']).read_bytes()
        original_hashes[item['key']] = sha
        meta_hashes[item['key']] = hashlib.sha256(Path(str(asset) + '.meta').read_bytes()).hexdigest()
    REVIEW.mkdir(parents=True)
    for name in ['manifest.json', '音效清单.csv', '音效试听.html', 'verification.json', '重点音效串听.wav', '串听时间表.csv']:
        shutil.copy2(PACK / name, REVIEW / name)
    for key in KEYS:
        relative = by_key[key]['file']
        backup = REVIEW / 'Before' / relative
        backup.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(ASSETS / relative, backup)
        shutil.copy2(Path(str(ASSETS / relative) + '.meta'), Path(str(backup) + '.meta'))

    for key in KEYS:
        signal, sources, notes, peak = clips[key]
        item = by_key[key]
        signal = sound.normalize(signal, peak)
        sf.write(PACK / 'Audio' / item['file'], signal, RATE, subtype='PCM_16')
        shutil.copy2(PACK / 'Audio' / item['file'], ASSETS / item['file'])
        item.update(duration=round(len(signal) / RATE, 3), sources=sources, notes=notes,
                    kind='CC0素材整理/处理' if sources else '原创程序合成候选', revision=TOKEN,
                    sha256=hashlib.sha256((ASSETS / item['file']).read_bytes()).hexdigest())
    by_key['Jump']['label'] = '起跳咻声'
    manifest['last_revision'] = {'id': TOKEN, 'keys': KEYS}
    (PACK / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf-8')
    columns = ['key', 'category', 'label', 'file', 'duration', 'kind', 'loop', 'notes', 'source']
    with (PACK / '音效清单.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=columns);writer.writeheader()
        for item in items:
            row = {column: item.get(column, '') for column in columns}
            row['source'] = ' | '.join(s['page'] + ' / ' + s['member'] for s in item['sources']) or '原创程序合成'
            writer.writerow(row)
    for name in ['manifest.json', '音效清单.csv']:
        shutil.copy2(PACK / name, ASSETS / name)
    update_preview(items)

    # Rebuild the existing reel from the existing cue order so the eight updated sounds
    # cannot leave an out-of-date recording elsewhere in the delivery.
    with (REVIEW / '串听时间表.csv').open(encoding='utf-8-sig', newline='') as stream:
        order = [row['key'] for row in csv.DictReader(stream)]
    reels = {'重点音效串听': order, '本轮8项串听': KEYS}
    for name, order in reels.items():
        layers, cues, cursor = [], [], 0
        for key in order:
            item = by_key[key];data, rate = sf.read(ASSETS / item['file'])
            cues.append({'start_seconds': round(cursor, 2), 'label': item['label'], 'key': key})
            layers.extend([data, np.zeros(int(.65 * RATE))]);cursor += len(data) / RATE + .65
        sf.write(PACK / (name + '.wav'), np.concatenate(layers), RATE, subtype='PCM_16')
        cue_name = '串听时间表.csv' if name == '重点音效串听' else '本轮8项时间表.csv'
        with (PACK / cue_name).open('w', encoding='utf-8-sig', newline='') as stream:
            writer = csv.DictWriter(stream, fieldnames=['start_seconds', 'label', 'key']);writer.writeheader();writer.writerows(cues)

    report = json.loads((PACK / 'verification.json').read_text(encoding='utf-8'))
    metrics = []
    for item in items:
        path = ASSETS / item['file'];data, rate = sf.read(path)
        assert rate == RATE and data.ndim == 1 and np.isfinite(data).all()
        assert .02 < np.max(np.abs(data)) < .99
        assert hashlib.sha256(Path(str(path) + '.meta').read_bytes()).hexdigest() == meta_hashes[item['key']]
        if item['key'] not in KEYS:
            assert hashlib.sha256(path.read_bytes()).hexdigest() == original_hashes[item['key']]
        else:
            assert hashlib.sha256(path.read_bytes()).hexdigest() != original_hashes[item['key']]
            assert abs(data[0]) < .002 and abs(data[-1]) < .002
            metrics.append({'key': item['key'], 'duration': item['duration'],
                            'peak': round(float(np.max(np.abs(data))), 4),
                            'rms': round(float(np.sqrt(np.mean(data * data))), 4),
                            'sha256': item['sha256']})
    report.update(last_revision=TOKEN, changed_keys=KEYS, unchanged_audio_count=89, all_meta_preserved=True,
                  cc0_derived_count=sum(bool(i['sources']) for i in items), synthesized_count=sum(not i['sources'] for i in items))
    (PACK / 'verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    (REVIEW / 'revision-verification.json').write_text(json.dumps({'changed': metrics, 'checks': report}, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({'revised': metrics, 'unchanged': 89, 'metas_preserved': 97}, ensure_ascii=False))


if __name__ == '__main__':
    main()

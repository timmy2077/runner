"""Explicit charge-warning and defeated-wail replacements; preserve all other audio."""
from pathlib import Path
import csv
import hashlib
import html
import importlib.util
import json
import re
import shutil
import sys
from zipfile import ZipFile, ZIP_DEFLATED

ROOT = Path(__file__).resolve().parents[1]
spec = importlib.util.spec_from_file_location('revision_sound', ROOT / 'Tools/Revise-JourneySFX.py')
rev = importlib.util.module_from_spec(spec);spec.loader.exec_module(rev)
sound, np, sf, RATE = rev.sound, rev.np, rev.sf, rev.RATE
PACK = ROOT / 'outputs/game-sfx-pack'
ASSETS = ROOT / 'Assets/Audio/JourneySFX'
REVIEW = ROOT / 'outputs/game-sfx-boss-revision03'
TOKEN = '20261205-boss-r03'
KEYS = ['Attack_Warning', 'Ghost_Defeat']


def envelope(duration, attack=.04, release=.1):
    n = int(RATE * duration);result = np.ones(n)
    a, r = int(RATE * attack), int(RATE * release)
    result[:a] = np.sin(np.linspace(0, np.pi / 2, a)) ** 2
    result[-r:] = np.cos(np.linspace(0, np.pi / 2, r)) ** 2
    return result


def charge():
    duration = 2.0;t = np.arange(int(duration * RATE)) / RATE;p = t / duration
    frequency = 125 * (7 ** (p ** 1.25))
    phase = np.cumsum(2 * np.pi * frequency / RATE)
    # A restrained hum builds continuously; the pulsing tightens as energy accumulates.
    hum = (np.sin(phase) * .6 + np.sin(phase * 1.006 + .5) * .2 +
           np.sin(phase * 2) * (.06 + .1 * p) + np.sin(phase * 3) * (.02 + .06 * p))
    pulse_phase = 2 * np.pi * (2.5 * t + 2.4 * t * t)
    pulse = .88 + .12 * np.sin(pulse_phase)
    air = sound.noise(duration, 450, 4200)
    growth = .035 + .965 * p ** 1.35
    signal = (hum * pulse + air * (.035 + .16 * p)) * growth
    return signal * envelope(duration, .09, .10)


def continuous_charge():
    duration = 5.0
    t = np.arange(int(duration * RATE)) / RATE
    p = t / duration
    frequency = 100 * 9 ** (p ** 1.15)
    phase = np.cumsum(2 * np.pi * frequency / RATE)
    # All partials share the same phase: no detuned beating, rhythmic gating or gaps.
    hum = (.75 * np.sin(phase) + (.09 + .09 * p) * np.sin(2 * phase) +
           (.025 + .055 * p) * np.sin(3 * phase))
    air = sound.noise(duration, 500, 3800) * (.015 + .07 * p)
    growth = .055 + .945 * p ** 1.2
    return (hum + air) * growth * envelope(duration, .07, .06)


def wail():
    # A non-verbal, ghost-like voiced cry. Formants suggest an open vowel without speech.
    duration = 1.65;t = np.arange(int(duration * RATE)) / RATE;p = t / duration
    frequency = np.interp(p, [0, .12, .3, .62, 1], [330, 460, 375, 245, 115])
    vibrato = (5 + 9 * np.sin(np.pi * p)) * np.sin(2 * np.pi * (4.3 * t + .6 * t * t))
    frequency += vibrato
    phase = np.cumsum(2 * np.pi * frequency / RATE)
    voice = np.zeros_like(t)
    for harmonic in range(1, 15):
        hz = frequency * harmonic
        formants = (.7 * np.exp(-.5 * ((hz - 720) / 260) ** 2) +
                    .32 * np.exp(-.5 * ((hz - 1180) / 300) ** 2) +
                    .08 * np.exp(-.5 * ((hz - 2200) / 450) ** 2))
        voice += np.sin(phase * harmonic + .06 * harmonic) * (formants + .12) / harmonic ** .8
    breath = sound.noise(duration, 250, 2900)
    cry_shape = (1 - np.exp(-t / .075)) * np.exp(-t * 1.55) * (1 - p) ** .45
    tremble = .89 + .11 * np.sin(2 * np.pi * 7.2 * t)
    dry = (voice * tremble + breath * .11) * cry_shape * envelope(duration, .06, .24)
    result = rev.tail(dry, .105, .22, 3)
    return rev.soft_filter(result, 3500)


def main():
    global REVIEW, TOKEN, KEYS
    continuous = '--continuous-charge' in sys.argv
    if continuous:
        REVIEW = ROOT / 'outputs/game-sfx-charge-revision04'
        TOKEN = '20261205-charge-r04'
        KEYS = ['Attack_Warning']
    assert not REVIEW.exists(), 'Preserve an existing revision backup.'
    manifest = json.loads((PACK / 'manifest.json').read_text(encoding='utf-8'))
    items = manifest['items'];by_key = {i['key']: i for i in items}
    before, metas = {}, {}
    for item in items:
        asset = ASSETS / item['file'];digest = hashlib.sha256(asset.read_bytes()).hexdigest()
        assert digest == item['sha256'], 'Asset was edited: ' + item['key']
        assert asset.read_bytes() == (PACK / 'Audio' / item['file']).read_bytes()
        before[item['key']] = digest
        metas[item['key']] = Path(str(asset) + '.meta').read_bytes()
    REVIEW.mkdir(parents=True)
    for name in ['manifest.json', 'verification.json', '音效试听.html', '本轮8项试听.html', '音效清单.csv']:
        shutil.copy2(PACK / name, REVIEW / name)
    changes = {
        'Attack_Warning': (charge(), 'Boss攻击预警·蓄力', '约两秒的嗡鸣蓄力：由低到高、由弱到强，末段脉动加快；没有敲击或末尾爆炸。', .62, 'Boss攻击预警_蓄力版.wav'),
        'Ghost_Defeat': (wail(), 'Boss击败·悲鸣', '无语言的幽灵悲鸣：起声微扬，颤抖下沉并逐渐消散；原创合成人声感，不含真人录音。', .57, 'Boss击败_悲鸣版.wav')}
    if continuous:
        changes = {'Attack_Warning': (continuous_charge(), 'Boss攻击预警·连续长蓄力',
            '5秒连续长蓄力：嗡鸣音调和能量平滑上升，全程持续发声，无脉冲、节拍或中途停顿。',
            .62, 'Boss攻击预警_连续长蓄力.wav')}
    for key, (signal, label, notes, peak, exported) in changes.items():
        item = by_key[key];asset = ASSETS / item['file']
        backup = REVIEW / 'Before' / item['file'];backup.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(asset, backup)
        signal = sound.normalize(signal, peak)
        sf.write(PACK / 'Audio' / item['file'], signal, RATE, subtype='PCM_16')
        shutil.copy2(PACK / 'Audio' / item['file'], asset)
        shutil.copy2(asset, REVIEW / exported)
        item.update(label=label, notes=notes, sources=[], kind='原创程序合成候选', revision=TOKEN,
                    duration=round(len(signal) / RATE, 3), sha256=hashlib.sha256(asset.read_bytes()).hexdigest())
    manifest['last_revision'] = {'id': TOKEN, 'keys': KEYS}
    (PACK / 'manifest.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf-8')
    columns = ['key', 'category', 'label', 'file', 'duration', 'kind', 'loop', 'notes', 'source']
    with (PACK / '音效清单.csv').open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=columns);writer.writeheader()
        for item in items:
            row = {c: item.get(c, '') for c in columns}
            row['source'] = ' | '.join(s['page'] + ' / ' + s['member'] for s in item['sources']) or '原创程序合成'
            writer.writerow(row)
    for name in ['manifest.json', '音效清单.csv']:
        shutil.copy2(PACK / name, ASSETS / name)

    # Update both pages already used by the user; only these two audio URLs change version.
    for name in ['音效试听.html', '本轮8项试听.html']:
        page = PACK / name;text = page.read_text(encoding='utf-8')
        pattern = r'<article\b[^>]*>.*?</article>'
        def replace(match):
            block = match.group()
            for key in KEYS:
                item = by_key[key]
                if 'Audio/' + item['file'] not in block:continue
                if '<h3>' in block:
                    block = re.sub(r'<h3>.*?</h3>', '<h3>' + html.escape(item['label']) + '</h3>', block)
                    block = re.sub(r'<p>.*?</p>', '<p>' + html.escape(item['notes']) + '</p>', block)
                    block = re.sub(r'<small>.*?</small>', f'<small>{key} · {item["duration"]:.2f} 秒</small>', block)
                else:
                    block = re.sub(r'<strong>.*?</strong>', '<strong>' + html.escape(item['label']) + ' · 已更新</strong>', block)
                    block = re.sub(r'<div class="meta">.*?</div>', f'<div class="meta">{key} · {item["duration"]:.2f} 秒<br>{item["kind"]}</div>', block, count=1)
                    block = re.sub(r'<div class="meta">[^<>]*</div></article>$', '<div class="meta">' + html.escape(item['notes']) + '</div></article>', block)
                url = 'Audio/' + item['file']
                block = re.sub(re.escape(url) + r'(?:\?v=[^"<>]+)?', url + '?v=' + TOKEN, block)
            return block
        text = re.sub(pattern, replace, text, flags=re.S)
        assert text.count('?v=' + TOKEN) == len(KEYS) * (2 if name == '音效试听.html' else 1)
        page.write_text(text, encoding='utf-8')

    for reel_name, cue_name in [('重点音效串听', '串听时间表.csv'), ('本轮8项串听', '本轮8项时间表.csv')]:
        with (PACK / cue_name).open(encoding='utf-8-sig', newline='') as stream:
            order = [row['key'] for row in csv.DictReader(stream)]
        layers, cues, cursor = [], [], 0
        for key in order:
            item = by_key[key];data, _ = sf.read(ASSETS / item['file'])
            cues.append({'start_seconds': round(cursor, 2), 'label': item['label'], 'key': key})
            layers.extend([data, np.zeros(int(.65 * RATE))]);cursor += len(data) / RATE + .65
        sf.write(PACK / (reel_name + '.wav'), np.concatenate(layers), RATE, subtype='PCM_16')
        with (PACK / cue_name).open('w', encoding='utf-8-sig', newline='') as stream:
            writer = csv.DictWriter(stream, fieldnames=['start_seconds', 'label', 'key']);writer.writeheader();writer.writerows(cues)

    checks = []
    for item in items:
        asset = ASSETS / item['file'];data, rate = sf.read(asset)
        assert rate == RATE and data.ndim == 1 and np.isfinite(data).all()
        assert Path(str(asset) + '.meta').read_bytes() == metas[item['key']]
        assert asset.read_bytes() == (PACK / 'Audio' / item['file']).read_bytes()
        assert np.max(np.abs(data)) < .99
        digest = hashlib.sha256(asset.read_bytes()).hexdigest()
        if item['key'] not in KEYS:assert digest == before[item['key']]
        else:
            assert digest != before[item['key']] and abs(data[0]) < .002 and abs(data[-1]) < .002
            check = {'key': item['key'], 'duration': item['duration'], 'peak': float(np.max(np.abs(data))), 'sha256': digest}
            if item['key'] == 'Attack_Warning':
                early = data[int(.05 * len(data)):int(.25 * len(data))]
                late = data[int(.7 * len(data)):int(.9 * len(data))]
                ratio = float(np.sqrt(np.mean(late ** 2)) / np.sqrt(np.mean(early ** 2)))
                assert ratio > 3, 'Charge must build audibly in level.'
                check['late_early_rms_ratio'] = ratio
                if continuous:
                    window = int(.05 * RATE)
                    interior = data[int(.1 * RATE):-int(.1 * RATE)]
                    rms = np.array([np.sqrt(np.mean(interior[i:i+window] ** 2))
                                    for i in range(0, len(interior) - window, window)])
                    # Every 50ms block stays audible, with no rhythmic drop in level.
                    assert rms.min() > .01, 'Interior silence in continuous charge.'
                    assert (rms[1:] / rms[:-1]).min() > .9, 'Unexpected interruption/pulsing.'
                    check['min_interior_50ms_rms'] = float(rms.min())
                    check['min_adjacent_rms_ratio'] = float((rms[1:] / rms[:-1]).min())
            checks.append(check)
    report = json.loads((PACK / 'verification.json').read_text(encoding='utf-8'))
    unchanged = len(items) - len(KEYS)
    report.update(last_revision=TOKEN, changed_keys=KEYS, unchanged_audio_count=unchanged, all_meta_preserved=True)
    (PACK / 'verification.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    (REVIEW / 'verification.json').write_text(json.dumps({'checks': checks, 'unchanged': unchanged, 'metas_preserved': len(items)}, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({'checks': checks, 'unchanged': unchanged, 'metas_preserved': len(items)}, ensure_ascii=False))


if __name__ == '__main__':
    main()

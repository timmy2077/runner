"""Install only reviewed stage-map assets and the exact references changed in QA."""
from pathlib import Path
import hashlib
import json
import re
import shutil

ROOT = Path(__file__).resolve().parents[1]
QA = ROOT / 'Logs/JourneyValidation/FirstIntroductionScrollQA'
OUT = ROOT / 'outputs/stage-map-installation'
KEYS = ['Infancy', 'Childhood', 'Adolescence', 'YoungAdult', 'MiddleAge', 'OldAge']
NAMES = ['幼年期', '童年期', '少年期', '青年期', '中年期', '老年期']


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return path.read_bytes().decode('utf-8-sig')


def unique(pattern, text):
    matches = list(re.finditer(pattern, text, re.M | re.S))
    assert len(matches) == 1, f'Expected one occurrence of {pattern!r}: {len(matches)}'
    return matches[0]


def replace(pattern, target, source):
    a, b = unique(pattern, target), unique(pattern, source)
    return target[:a.start()] + b.group() + target[a.end():]


def main():
    assert 'STAGE MAP RUNTIME PASSED' in read(OUT / 'runtime-validation.txt')
    assert 'STAGE MAP INSTALLATION PASSED' in read(OUT / 'unity-installation.log')
    assert not (ROOT / 'Assets/Art/StageMaps').exists(), 'Refusing to overwrite edited maps.'
    assert not (ROOT / 'Assets/Prefabs/StageMaps').exists(), 'Refusing to overwrite edited prefabs.'
    manifest = {'files': [], 'maps': []}
    pending = []
    settings = 'Assets/Resources/LifeJourneySettings.asset'
    original, qa = read(ROOT / settings), read(QA / settings)
    pattern = r'^    backgroundPrefab: \{[^\r\n]*\}'
    current, reviewed = list(re.finditer(pattern, original, re.M)), re.findall(pattern, qa, re.M)
    assert len(current) == len(reviewed) == 6
    patched = original
    for match, value in reversed(list(zip(current, reviewed))):
        patched = patched[:match.start()] + value + patched[match.end():]
    pending.append((settings, original, patched))
    for i, key in enumerate(KEYS):
        relative = f'Assets/Scenes/Start{" " + str(i + 1) if i else ""}.unity'
        original, qa = read(ROOT / relative), read(QA / relative)
        # The first scene predates several optional serialized Spawner flags. Replace only
        # prefab reference tokens, leaving all counts, flags and line endings untouched.
        block = r'^  difficultyLevels:\r?\n.*?(?=^  [A-Za-z])'
        current, source = unique(block, original), unique(block, qa)
        refs = r'\{fileID: -?\d+, guid: [0-9a-f]{32}, type: 3\}'
        old_refs, new_refs = list(re.finditer(refs, current.group())), re.findall(refs, source.group())
        assert len(old_refs) == len(new_refs) > 0
        edited = current.group()
        for match, value in reversed(list(zip(old_refs, new_refs))):
            edited = edited[:match.start()] + value + edited[match.end():]
        patched = original[:current.start()] + edited + original[current.end():]
        for identifier in (800000000000000202, 800000000000000302):
            block = rf'^--- !u!4 &{identifier}\r?\nTransform:\r?\n.*?(?=^---)'
            current, source = unique(block, patched), unique(block, qa)
            edited = replace(r'^  m_LocalPosition: \{[^\r\n]*\}', current.group(), source.group())
            patched = patched[:current.start()] + edited + patched[current.end():]
        pending.append((relative, original, patched))
        source = ROOT / f'outputs/six-scenes-seam-fix/六时期_左右循环修复版/{NAMES[i]}地图_左右循环版.png'
        installed = QA / f'Assets/Art/StageMaps/{key}.png'
        assert sha(source) == sha(installed), 'Map image pixels changed during import.'
        manifest['maps'].append({'stage': key, 'source': str(source.relative_to(ROOT)), 'sha256': sha(source)})

    # Prepare every patch before any writes, then preserve the pre-install configurations.
    for relative, original, patched in pending:
        backup = OUT / 'before' / relative
        assert not backup.exists(), 'Existing installation backup must be preserved.'
        backup.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(ROOT / relative, backup)
        manifest['files'].append({'path': relative, 'before': sha(ROOT / relative)})
    for parent in ('Assets/Art', 'Assets/Prefabs'):
        (ROOT / parent).mkdir(parents=True, exist_ok=True)
        meta = parent + '.meta'
        if not (ROOT / meta).exists():
            shutil.copy2(QA / meta, ROOT / meta)
        relative = parent + '/StageMaps'
        shutil.copytree(QA / relative, ROOT / relative)
        shutil.copy2(QA / (relative + '.meta'), ROOT / (relative + '.meta'))
    for relative, original, patched in pending:
        assert read(ROOT / relative) == original, 'File changed during installation; refusing to overwrite.'
        raw = (ROOT / relative).read_bytes()
        (ROOT / relative).write_bytes((b'\xef\xbb\xbf' if raw.startswith(b'\xef\xbb\xbf') else b'') + patched.encode('utf-8'))
        next(item for item in manifest['files'] if item['path'] == relative)['after'] = sha(ROOT / relative)
    for directory in ('Assets/Art/StageMaps', 'Assets/Prefabs/StageMaps'):
        for path in (ROOT / directory).rglob('*'):
            if path.is_file():
                assert sha(path) == sha(QA / path.relative_to(ROOT)), f'Asset differs from reviewed QA: {path}'
    (OUT / 'installed.json').write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding='utf-8')
    print('Installed six stage maps, 16 chunk variants, six fallback background prefabs, and seven configuration patches.')


if __name__ == '__main__':
    main()

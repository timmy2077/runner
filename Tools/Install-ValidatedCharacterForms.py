"""Install only the validated native clips and new visual prefabs, preserving authored assets."""
import hashlib
import json
import re
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/character-forms'


def checksum(path): return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    summary = (OUT / 'unity-validation.txt').read_text(encoding='utf-8')
    if not summary.startswith('CHARACTER FORMS PASSED:'):
        raise RuntimeError('Unity validation has not passed')
    qa = Path((OUT / 'validated-project.txt').read_text(encoding='utf-8'))
    if not qa.resolve().is_relative_to((ROOT / 'Logs/JourneyValidation').resolve()):
        raise RuntimeError('QA project outside intended workspace')
    if (OUT / 'final-verification.json').exists():
        raise RuntimeError('Already installed; refusing to overwrite authored changes')
    definitions = json.loads((ROOT / 'Tools/CharacterFormDefinitions.json').read_text(encoding='utf-8'))
    copies = []; final = []
    for form in definitions['forms']:
        out = OUT / form['id']; baseline = json.loads((out / 'source-baseline.json').read_text(encoding='utf-8'))
        report = json.loads((out / 'installed-frames.json').read_text(encoding='utf-8'))
        for relative, expected in baseline['originalHashes'].items():
            if checksum(ROOT / relative) != expected: raise RuntimeError(f'Original changed: {relative}')
        base = ROOT / 'Assets/Sprite/角色动画' / form['stage']
        for source in (base / '动画片段/普通形态').glob('*.anim'):
            target = base / '动画片段' / form['form'] / source.name
            expected = source.read_text(encoding='utf-8-sig')
            for before, after in report['guidMapping'].items(): expected = expected.replace(before, after)
            if target.read_text(encoding='utf-8') != expected: raise RuntimeError(f'Authored variant changed during QA: {target}')
            tested = qa / target.relative_to(ROOT)
            if not tested.exists(): raise RuntimeError(f'Missing tested clip: {tested}')
            # Unity normalizes serialized floats, so use a tight numerical tolerance.
            native = tested.read_text(encoding='utf-8-sig')
            for field in ['m_SampleRate', 'm_StopTime', 'm_LoopTime']:
                a = float(re.search(r'\b' + field + r': ([\d.]+)', expected)[1])
                b = float(re.search(r'\b' + field + r': ([\d.]+)', native)[1])
                if abs(a - b) > .000001: raise RuntimeError(f'Native clip timing changed: {tested}/{field}')
            if 'isPPtrCurve: 1' not in native: raise RuntimeError(f'Missing native binding: {tested}')
            copies.append((tested, target))
        # Add only previously missing folders/meta/prefabs. Existing normal prefabs are untouched.
        for relative in ['预制体/' + form['form'] + '.meta', '预制体/' + form['form'] + '/' + form['prefix'] + 'Visual.prefab',
            '预制体/' + form['form'] + '/' + form['prefix'] + 'Visual.prefab.meta']:
            target = base / relative
            if target.exists(): raise RuntimeError(f'Authored prefab destination exists: {target}')
            tested = qa / target.relative_to(ROOT)
            if not tested.exists(): raise RuntimeError(f'Missing tested prefab: {tested}')
            copies.append((tested, target))
        final.append({'id': form['id'], 'frames': report['count'], 'clips': report['clipCount'], 'originalFilesPreserved': len(baseline['originalHashes'])})
    backup = OUT / 'BeforeNativeBinding'; backup.mkdir(exist_ok=True)
    for tested, target in copies:
        if target.exists():
            saved = backup / target.relative_to(ROOT); saved.parent.mkdir(parents=True, exist_ok=True); shutil.copy2(target, saved)
        target.parent.mkdir(parents=True, exist_ok=True); shutil.copy2(tested, target)
        if checksum(tested) != checksum(target): raise RuntimeError(f'Installation mismatch: {target}')
    # Recheck every original after installation, and sprite files byte-for-byte against QA.
    for form in definitions['forms']:
        baseline = json.loads((OUT / form['id'] / 'source-baseline.json').read_text(encoding='utf-8'))
        report = json.loads((OUT / form['id'] / 'installed-frames.json').read_text(encoding='utf-8'))
        for relative, expected in baseline['originalHashes'].items():
            if checksum(ROOT / relative) != expected: raise RuntimeError(f'Original changed after install: {relative}')
        for frame in report['frames']:
            for suffix in ['', '.meta']:
                path = Path(frame['variant'] + suffix)
                if checksum(ROOT / path) != checksum(qa / path): raise RuntimeError(f'Frame changed after validation: {path}')
    (OUT / 'final-verification.json').write_text(json.dumps({'verified': True, 'forms': final, 'report': summary}, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps(final, ensure_ascii=False))


if __name__ == '__main__': main()

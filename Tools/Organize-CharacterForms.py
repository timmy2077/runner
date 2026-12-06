"""Explicit, GUID-preserving migration to action/普通形态; never runs on import."""
import argparse
import hashlib
import json
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / 'Assets/Sprite/角色动画'
OUTPUT = ROOT / 'outputs/student-form-animation/folder-migration.json'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    moves = []
    original = {}
    for stage in sorted(BASE.iterdir()):
        if not stage.is_dir():
            continue
        for action in sorted(stage.iterdir()):
            if not action.is_dir():
                continue
            ordinary = action / '普通形态'
            # The user's already-organized near-lane folder is retained as authored.
            for item in sorted(action.iterdir()):
                if item.name in ('普通形态', '普通形态.meta', '学生形态', '学生形态.meta'):
                    continue
                target = ordinary / item.name
                if target.exists():
                    raise RuntimeError(f'Destination exists: {target}')
                files = list(item.rglob('*')) if item.is_dir() else [item]
                for file in files:
                    if file.is_file():
                        dest = target / file.relative_to(item) if item.is_dir() else target
                        original[str(dest.relative_to(ROOT))] = digest(file)
                moves.append((item, target))
    if not args.apply:
        print(f'{len(moves)} items would move; run --apply to install.')
        return
    if OUTPUT.exists():
        raise RuntimeError('Migration report already exists; refusing to overwrite baseline.')
    for source, target in moves:
        assert source.resolve().is_relative_to(BASE.resolve())
        assert target.resolve().is_relative_to(BASE.resolve())
        target.parent.mkdir(exist_ok=True)
        meta = Path(str(target.parent) + '.meta')
        if not meta.exists():
            meta.write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
        source.rename(target)
    for relative, expected in original.items():
        assert digest(ROOT / relative) == expected, f'Changed asset: {relative}'
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(json.dumps({'movedItems': len(moves), 'verifiedFiles': len(original),
        'moves': [{'from': str(a.relative_to(ROOT)), 'to': str(b.relative_to(ROOT))} for a, b in moves],
        'sha256': original}, ensure_ascii=False, indent=2), encoding='utf-8')
    print(f'Moved {len(moves)} items; all {len(original)} asset/meta hashes preserved.')


if __name__ == '__main__':
    main()

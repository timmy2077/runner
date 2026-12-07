"""Install only validated Boss corner assets, refusing concurrent user changes."""
from pathlib import Path
import hashlib
import json
import shutil
import uuid

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/boss-health-corners'
HUD = Path('Assets/Prefabs/UI/GameHUD.prefab')


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    assert not (OUT / 'installed.json').exists(), 'Already installed; protect subsequent edits'
    assert (OUT / 'validation.txt').read_text().startswith('PASS:'), 'Unity rendering must pass first'
    record = json.loads((OUT / 'prepared.json').read_text())
    prepared = OUT / 'Prepared'
    projects = {'Main': ROOT, 'StageMapCleanupQA': ROOT / 'Logs/JourneyValidation/StageMapCleanupQA'}
    for name, base in projects.items():
        assert digest(base / HUD) == record['projects'][name]['sourceSHA256'], name + ' HUD changed; rebase before installing'
        mask = base / 'Assets/Resources/JourneyUI/LevelHUD/BossHealthInnerMask.png'
        assert not mask.exists(), 'Existing user mask must not be overwritten'
    for relative, expected in record['imageHashes'].items():
        assert digest(ROOT / relative) == expected, relative + ' was changed by user'
    installed = {}
    for name, base in projects.items():
        shutil.copy2(prepared / name / HUD, base / HUD)
        selected = []
        for relative in record['assets']:
            legacy = 'BossHealthLegacySolid' in relative
            colors = any('BossHealth' + color + '.png' in relative for color in ['Red', 'Orange', 'Yellow'])
            if (name == 'Main' and legacy) or (name != 'Main' and colors):
                continue
            target = base / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(prepared / relative, target)
            selected.append(relative)
        installed[name] = dict(hudSHA256=digest(base / HUD), assets=selected)
    doc = Path('Assets/Documention/Boss血条圆角修订说明.md')
    meta = ROOT / Path(str(doc) + '.meta')
    if not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n', encoding='utf-8')
    for relative in [doc, Path(str(doc) + '.meta')]:
        shutil.copy2(ROOT / relative, projects['StageMapCleanupQA'] / relative)
    (OUT / 'installed.json').write_text(json.dumps(installed, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Installed validated matching Boss health corners in both HUD variants. Gameplay scripts unchanged.')


if __name__ == '__main__':
    main()

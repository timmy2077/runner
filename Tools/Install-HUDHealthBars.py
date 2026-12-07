"""Install the validated health-bar patch only if the user's HUD is unchanged."""
from pathlib import Path
import hashlib
import json
import shutil

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/hud-health-bars'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    report = json.loads((OUT / 'prepared.json').read_text(encoding='utf-8'))
    assert (OUT / 'validation.txt').read_text(encoding='utf-8').startswith('HUD HEALTH BARS PASSED')
    assert not (OUT / 'installed.json').exists(), 'Already installed; do not overwrite user edits'
    hud = ROOT / 'Assets/Prefabs/UI/GameHUD.prefab'
    assert sha(hud) == report['sourceSHA256'], 'GameHUD changed during validation; rebase before installing'
    relative_paths = [report['sprite'], report['sprite'] + '.meta']
    for relative in relative_paths:
        assert not (ROOT / relative).exists(), 'New asset already exists: ' + relative
        assert (OUT / 'Prepared' / relative).is_file()
    for relative in relative_paths:
        shutil.copy2(OUT / 'Prepared' / relative, ROOT / relative)
    shutil.copy2(OUT / 'Prepared/Assets/Prefabs/UI/GameHUD.prefab', hud)
    report['installedSHA256'] = sha(hud)
    (OUT / 'installed.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
    print('Installed validated GameHUD health bars; original frame and geometry preserved.')

if __name__ == '__main__':
    main()

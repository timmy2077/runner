"""Install only the validated, first-authored infant obstacle layout."""
from pathlib import Path
import hashlib, json, shutil

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/infancy-selected-layout'
QA = ROOT / 'Logs/JourneyValidation/AudioIntegrationQA'

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()

def main():
    assert not (OUT / 'installed.json').exists(), 'Already installed; preserve hand edits'
    assert (OUT / 'validation.txt').read_text().startswith('INFANCY SELECTED LAYOUT PASSED'), 'Unity validation required'
    baseline = json.loads((OUT / 'source-hashes.json').read_text(encoding='utf-8-sig'))
    for relative, expected in baseline.items():
        assert digest(ROOT / relative) == expected, f'Source changed during QA: {relative}'
    household = Path('Assets/Prefabs/Obstacles/Infancy/Household')
    assert not (ROOT / household).exists(), 'Existing household assets must not be overwritten'
    prefabs = list((QA / household).glob('*.prefab'))
    assert len(prefabs) == 22, 'Need 22 editable Near/Far prefabs'
    changes = [Path('Assets/Prefabs/StageMaps/Infancy') / (name + '.prefab') for name in ('Chunk01', 'ChampChunk', 'BoringChunk')]
    for relative in changes:
        backup = OUT / 'Before' / relative
        backup.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(ROOT / relative, backup)
    shutil.copytree(QA / household, ROOT / household)
    shutil.copy2(QA / (str(household) + '.meta'), ROOT / (str(household) + '.meta'))
    for relative in changes:
        shutil.copy2(QA / relative, ROOT / relative)
    modified = {str(p).replace('/', '\\') for p in changes}
    for relative, expected in baseline.items():
        if relative not in modified:
            assert digest(ROOT / relative) == expected, f'Unrelated asset changed: {relative}'
    (OUT / 'installed.json').write_text(json.dumps({'chunks': [str(p) for p in changes], 'newPrefabs': 22, 'selectedItems': 13, 'preservedExistingFiles': len(baseline)-3}, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Installed 13 approved items across three chunks; existing meta GUIDs and other assets preserved.')

if __name__ == '__main__':
    main()

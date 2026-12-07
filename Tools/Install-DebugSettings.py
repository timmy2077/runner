"""Install the first-authored controls after isolated QA; preserve existing assets."""
from pathlib import Path
import hashlib
import json
import shutil
import uuid

ROOT = Path(__file__).resolve().parent.parent
REPORT = ROOT / 'outputs/debug-settings-toggle'
SOURCE = ROOT / 'Logs/JourneyValidation/AudioIntegrationQA'
ACTIVE = ROOT / 'Logs/JourneyValidation/StageMapCleanupQA'


def install():
    assert (REPORT / 'validation.txt').read_text().startswith('PASS:'), 'Unity validation required'
    settings = ROOT / 'Assets/Prefabs/UI/SettingsPanel.prefab'
    expected = (REPORT / 'settings-prefab.sha256').read_text(encoding='utf-8-sig').strip().lower()
    assert hashlib.sha256(settings.read_bytes()).hexdigest() == expected, 'Settings visuals changed after validation'
    prefab = Path('Assets/Resources/JourneyUI/DebugTools/ExtraDebugControls.prefab')
    assert not (ROOT / prefab).exists(), 'Existing user-editable controls must not be replaced'
    for relative in [prefab, Path(str(prefab) + '.meta')]:
        shutil.copy2(SOURCE / relative, ROOT / relative)

    backup = REPORT / 'stage-map-qa-backup'
    changed = []

    def sync(relative, content=None):
        relative = Path(relative)
        target = ACTIVE / relative
        data = (ROOT / relative).read_bytes() if content is None else content.encode('utf-8')
        if target.exists() and target.read_bytes() == data:
            return
        if target.exists():
            old = backup / relative
            old.parent.mkdir(parents=True, exist_ok=True)
            if not old.exists():
                shutil.copy2(target, old)
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(data)
        changed.append(str(relative))

    for name in ['Core/JourneyDebugTools.cs', 'Core/LifeJourneySession.cs',
                 'Generation/LifeCourseGenerator.cs', 'Player/PlayerController.cs',
                 'Routes/JourneyFlashcardCollection.cs', 'UI/JourneySettingsView.cs',
                 'UI/JourneyControlTutorial.cs', 'UI/JourneyDebugExtraControls.cs',
                 'UI/JourneyDebugExtraControls.cs.meta']:
        sync('Assets/Script/Runtime/' + name)
    # This QA has older collection artwork. Add only the missing refresh API,
    # preserving its route definitions and visual handling.
    route = Path('Assets/Script/Runtime/Routes/JourneyFlashcardPanel.cs')
    text = (ACTIVE / route).read_text(encoding='utf-8-sig')
    if 'public void RefreshCollection()' not in text:
        formal = (ROOT / route).read_text(encoding='utf-8-sig')
        start = formal.index('    public void RefreshCollection()')
        end = formal.index('    void ShowDetail(', start)
        text = text.replace('    void ShowDetail(', formal[start:end] + '    void ShowDetail(', 1)
        sync(route, text)
    for name in ['ExtraDebugControls', 'UnlockAllFlashcardsButton']:
        for suffix in ['.prefab', '.prefab.meta']:
            relative = Path('Assets/Resources/JourneyUI/DebugTools/' + name + suffix)
            target = ACTIVE / relative
            if not target.exists():
                sync(relative)
    for path in ['Assets/Resources/JourneyUI/DebugTools.meta']:
        if not (ACTIVE / path).exists():
            sync(path)
    doc = 'Assets/Documention/设置测试入口与调试功能说明.md'
    meta = ROOT / (doc + '.meta')
    if not meta.exists():
        meta.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n', encoding='utf-8')
    sync(doc)
    sync(doc + '.meta')
    (REPORT / 'installation.json').write_text(json.dumps({
        'settings_sha256_unchanged': expected, 'stage_map_qa_targeted_sync': changed,
        'new_editable_prefab': str(prefab)}, ensure_ascii=False, indent=2), encoding='utf-8')
    print('Installed editable controls; SettingsPanel prefab SHA256 unchanged; targeted QA sync backed up.')


if __name__ == '__main__':
    install()

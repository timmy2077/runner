"""Install validated new character cards only; never replace existing UI assets."""
from pathlib import Path
import hashlib,json,shutil,zipfile

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/character-flashcards'
QA=ROOT/'Logs/JourneyValidation/AudioIntegrationQA'

def main():
    assert not (OUT/'installed.json').exists(), 'Already installed; preserve user edits'
    assert (OUT/'validation.txt').read_text().startswith('CHARACTER FLASHCARDS PASSED'), 'Unity validation required'
    protected=json.loads((OUT/'protected-hashes.json').read_text(encoding='utf-8-sig'))
    for relative,expected in protected.items():
        assert hashlib.sha256((ROOT/relative).read_bytes()).hexdigest().upper()==expected, 'Protected source changed: '+relative
    folders=['Assets/Resources/JourneyUI/CardDeck/CharacterCards','Assets/Prefabs/UI/CharacterFlashcards']
    scene='Assets/Scenes/CharacterFlashcardPreview.unity'
    assert len(list((QA/folders[0]).glob('*.png')))==14
    assert len(list((QA/folders[1]).glob('*.prefab')))==12
    for relative in folders+[scene]:
        assert not (ROOT/relative).exists(), 'New target already exists: '+relative
        assert not (ROOT/(relative+'.meta')).exists(), 'Target meta already exists: '+relative
    installed=[]
    for relative in folders:
        shutil.copytree(QA/relative,ROOT/relative)
        shutil.copy2(QA/(relative+'.meta'),ROOT/(relative+'.meta'))
        installed.extend(str(p.relative_to(ROOT)) for p in (ROOT/relative).rglob('*') if p.is_file())
        installed.append(relative+'.meta')
    for relative in [scene,scene+'.meta']:
        shutil.copy2(QA/relative,ROOT/relative);installed.append(relative)
    for relative,expected in protected.items():
        assert hashlib.sha256((ROOT/relative).read_bytes()).hexdigest().upper()==expected
    records=json.loads((OUT/'cards.json').read_text(encoding='utf-8'))
    report={'cards':12,'portraits':12,'weaponIcons':2,'missingWeapons':[c['weapon'] for c in records['cards'] if not c['weaponSprite']], 'files':installed,'preservedExistingAssets':True}
    (OUT/'installed.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    with zipfile.ZipFile(OUT/'角色闪卡12张_可编辑资产.zip','w',zipfile.ZIP_DEFLATED) as archive:
        for relative in installed:archive.write(ROOT/relative,relative)
        archive.write(OUT/'cards.json','cards.json')
    print('Installed 12 editable cards, 12 optimized portraits, 2 available weapon icons and preview scene. Existing UI/configuration preserved.')

if __name__=='__main__':main()

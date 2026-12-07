"""Explicitly merge only the skill controls into the existing user-edited QA HUD."""
from pathlib import Path
import re, shutil, json

ROOT=Path(__file__).resolve().parents[1]
QA=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
REL=Path('Assets/Prefabs/UI/GameHUD.prefab')
OUT=ROOT/'outputs/stage-skill-button'

def blocks(text):
    parts=re.split(r'(?=^--- !u!)',text,flags=re.M)
    return parts[0],{re.search(r'&(-?\d+)',x)[1]:x for x in parts[1:]}

def check_hierarchy(data):
    for key,value in data.items():
        if not value.startswith('--- !u!224'):continue
        children=re.search(r'  m_Children:(.*?)  m_Father:',value,re.S)[1]
        for child in re.findall(r'fileID: (\d+)',children):
            assert re.search(r'm_Father: \{fileID: (\d+)',data[child])[1]==key,(key,child)

def main():
    target=QA/REL
    original=target.read_bytes()
    header,current=blocks(original.decode('utf-8-sig'))
    _,formal=blocks((ROOT/REL).read_text(encoding='utf-8'))
    added={k:v for k,v in formal.items() if k.startswith('8201000000000000')}
    assert added and not (added.keys() & current.keys()),'Skill controls already installed; do not overwrite'
    for key in ['7558395676116811678','3208859566027015195']:
        assert '  m_Children: []' in current[key], 'Preserve existing authored child nodes'
        children=re.search(r'  m_Children:.*?(?=  m_Father:)',formal[key],re.S)[0]
        current[key]=current[key].replace('  m_Children: []\n',children)
    for key in ['1199898020817227745','7837986464449841654']:
        sprite=re.search(r'^  m_Sprite:.*$',formal[key],re.M)[0]
        current[key]=re.sub(r'^  m_Sprite:.*$',sprite,current[key],flags=re.M)
    key='2342735234489150448'
    assert 'm_SizeDelta: {x: 256, y: 116}' in current[key],'User changed control group size; do not overwrite'
    current[key]=current[key].replace('  m_Children:\n','  m_Children:\n  - {fileID: 8201000000000000001}\n',1).replace('m_SizeDelta: {x: 256, y: 116}','m_SizeDelta: {x: 402, y: 116}')
    current.update(added);check_hierarchy(current)
    refs=json.loads((OUT/'installed-references.json').read_text(encoding='utf-8'))
    for name in ['奶瓶','风车','足球','电脑','公文包','拐杖']:
        path=Path('Assets/Resources/JourneyUI/CardDeck')/(name+'.png')
        assert (QA/path).read_bytes()==(ROOT/path).read_bytes(),'Existing item mismatch'
    backup=OUT/'GameHUD-active-before.prefab'
    assert not backup.exists(),'Existing backup; refuse repeat sync'
    backup.write_bytes(original)
    for relative in [*[Path('Assets/Resources/JourneyUI/MobileControls')/(n+'.png') for n in ['ActionButtonBase','JumpIcon','SlideIcon','CooldownDisc']],Path('Assets/Script/Runtime/UI/JourneyStageSkillButtonView.cs'),Path('Assets/Script/Runtime/UI/JourneyButtonClickSound.cs')]:
        for path in [relative,Path(str(relative)+'.meta')]:
            dest=QA/path
            if dest.exists(): assert dest.read_bytes()==(ROOT/path).read_bytes(),'Existing asset differs: '+str(path)
            else: shutil.copy2(ROOT/path,dest)
    assert original==target.read_bytes(),'Editor saved during merge; preserve it'
    target.write_bytes((header+''.join(current.values())).replace('\n','\r\n').encode('utf-8'))
    print('Merged only skill/action icon nodes into active QA; other authored HUD blocks preserved.')

if __name__=='__main__':main()

"""Install only verified route references; never rebuild cards or book layouts."""
from pathlib import Path
import re, json

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/character-flashcard-integration'
TARGET=ROOT/'Assets/Resources/JourneyRouteSettings.asset'

if __name__=='__main__':
    assert (OUT/'validation.txt').read_text(encoding='utf-8').startswith('CHARACTER FLASHCARD INTEGRATION PASS'), 'Validation must pass'
    original=TARGET.read_bytes()
    assert original==(OUT/'JourneyRouteSettings-before.asset').read_bytes(), 'Route settings changed during QA; preserve edits'
    text=original.decode('utf-8-sig').replace('\r\n','\n')
    verified=(OUT/'JourneyRouteSettings-bound.asset').read_text(encoding='utf-8')
    bindings=[]
    for match in re.finditer(r'^  - routeId: (\S+)\n(.*?)(?=^  - routeId:|\Z)',verified,re.M|re.S):
        rid,block=match.groups()
        ref=re.search(r'^    collectionCard: (.+)$',block,re.M)[1]
        bindings.append((rid,ref))
    assert len(bindings)==12
    for rid,ref in bindings:
        pattern=r'(^  - routeId: '+re.escape(rid)+r'\n.*?^    cardSprite: [^\n]*\n)'
        text,count=re.subn(pattern,lambda m:m[1]+'    collectionCard: '+ref+'\n',text,count=1,flags=re.M|re.S)
        assert count==1,rid
    removed=re.sub(r'^    collectionCard: .*\n','',text,flags=re.M)
    assert removed==original.decode('utf-8-sig').replace('\r\n','\n'), 'Only new references may change'
    assert TARGET.read_bytes()==original,'Intervening asset save'
    TARGET.write_bytes(text.replace('\n','\r\n').encode('utf-8'))
    (OUT/'installation.json').write_text(json.dumps({'routeReferences':dict(bindings),'preservedExistingFields':True},indent=2),encoding='utf-8')
    print('Installed 12 verified card references; all existing route IDs and fields preserved.')

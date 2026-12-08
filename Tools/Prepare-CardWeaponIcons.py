"""Import ten supplied weapon sprites and patch only ItemIcon variant overrides."""
from pathlib import Path
from importlib.machinery import SourceFileLoader
import re,json,hashlib
p=SourceFileLoader('cards',str(Path(__file__).with_name('Prepare-CharacterFlashcards.py'))).load_module()
ROOT=p.ROOT;OUT=ROOT/'outputs/card-weapon-icons';PREP=OUT/'Prepared'
assert not (OUT/'prepared.json').exists(), 'Already prepared; preserve edits'
entries=[('ChildPupil','image-0 (87).png','纸飞机'),('ChildHero','image-0 (92).png','玩具拳套'),('TeenStudent','书.png','课本'),('TeenAthlete','image-0 (88).png','接力棒'),('TeenRebel','image-0 (98).png','棒球棍'),('YouthSuit','image-0 (94).png','长柄雨伞'),('YouthUntidy','image-0 (72).png','可乐瓶'),('MiddleWorker','image-0 (96).png','扳手'),('MiddleBelly','image-0 (71).png','酒瓶'),('MiddleAngler','image-0 (97).png','钓鱼竿')]
template=(ROOT/'Assets/Resources/JourneyUI/CardDeck/CharacterCards/ChildFrogWeapon.png.meta').read_text(encoding='utf-8-sig')
records=[];protected={};assets=[]
for ident,file,weapon in entries:
    rel='Assets/Resources/JourneyUI/CardDeck/CharacterCards/'+ident+'Weapon.png'
    assert not (ROOT/rel).exists()
    target=PREP/rel;target.parent.mkdir(parents=True,exist_ok=True)
    p.fit(p.SOURCE/file,(256,256),4).save(target,optimize=True)
    meta=p.meta(template,256);Path(str(target)+'.meta').write_text(meta,encoding='utf-8')
    guid=re.search(r'^guid: (\w+)',meta,re.M)[1];assets.extend([rel,rel+'.meta'])
    card='Assets/Prefabs/UI/CharacterFlashcards/'+ident+'Card.prefab'
    original=(ROOT/card).read_bytes();text=original.decode('utf-8-sig').replace('\r\n','\n')
    protected[card]=hashlib.sha256(original).hexdigest()
    backup=OUT/'Backup'/card;backup.parent.mkdir(parents=True,exist_ok=True);backup.write_bytes(original)
    pattern=r'(?P<head>    - target: \{fileID: 3197932404572519803,[^\n]+\}\n      propertyPath: m_Sprite\n      value: *\n      objectReference: )\{fileID: 0\}'
    text,n=re.subn(pattern,lambda m:m['head']+'{fileID: 21300000, guid: '+guid+', type: 3}',text)
    assert n==1, 'Unexpected existing weapon sprite: '+ident
    pattern=r'(    - target: \{fileID: 3197932404572519803,[^\n]+\}\n      propertyPath: m_Enabled\n      value: )0'
    text,n=re.subn(pattern,r'\g<1>1',text);assert n==1
    dest=PREP/card;dest.parent.mkdir(parents=True,exist_ok=True);dest.write_text(text,encoding='utf-8')
    records.append(dict(card=card,weapon=weapon,source=file,sprite=rel,guid=guid))
OUT.mkdir(parents=True,exist_ok=True)
(OUT/'prepared.json').write_text(json.dumps(dict(records=records,protected=protected,assets=assets),ensure_ascii=False,indent=2),encoding='utf-8')
print('Prepared 10 supplied weapons at 256x256; only sprite reference and enabled changed on cards.')

"""Apply the requested childhood Boss display/entrance settings without rewriting other scene objects."""
from pathlib import Path
import hashlib,json,re
ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/childhood-boss-presentation'
WORK.mkdir(exist_ok=True);(WORK/'Before').mkdir(exist_ok=True)
assert not (WORK/'configuration.json').exists(),'Already configured; preserve later user edits.'
def edit_once(text,pattern,replacement):
    result,count=re.subn(pattern,replacement,text,count=1,flags=re.M);assert count==1,pattern;return result
def set_field(text,name,value,after=None):
    if re.search(r'^    '+name+':',text,re.M):return edit_once(text,r'(^    '+name+r': ).*',lambda m:m[1]+value)
    assert after is not None
    return edit_once(text,r'(^    '+after+r': .*\n)',lambda m:m[1]+'    '+name+': '+value+'\n')
scene=ROOT/'Assets/Scenes/Start 2.unity';original=scene.read_bytes();nl='\r\n' if b'\r\n' in original else '\n'
text=original.decode('utf-8-sig').replace('\r\n','\n')
blocks=re.split(r'(?=^--- !u!)',text,flags=re.M);found=0
for n,block in enumerate(blocks):
    if 'guid: afec30c5777d920448d3752fc36be1e6' not in block:continue
    found+=1
    start=block.index('  difficultyLevels:\n')+len('  difficultyLevels:\n');end=block.index('  shuffleWithinGroups:')
    groups=re.split(r'(?=^  - chunks:)',block[start:end],flags=re.M);kept=[]
    for group in groups:
        if 'd3e5ed3c3be64e547a40684a011f143d' in group:
            group=re.sub(r'^    - .*guid: d3e5ed3c3be64e547a40684a011f143d.*\n','',group,flags=re.M)
            if not re.search(r'^    - ',group,re.M):continue
        kept.append(group)
    block=block[:start]+''.join(kept)+block[end:]
    assert '  bossChunk:' in block
    for name,value in [('bossRevealProgress','0.25'),('bossRevealInsideScreen','1')]:
        if re.search(r'^  '+name+':',block,re.M):block=edit_once(block,r'(^  '+name+r': ).*',lambda m:m[1]+value)
        else:block=edit_once(block,r'(^  bossWarningSeconds: .*\n)',lambda m:m[1]+'  '+name+': '+value+'\n')
    blocks[n]=block
assert found==1
updates=[(scene,(''.join(blocks).replace('\n',nl)).encode('utf-8'))]
settings=ROOT/'Assets/Resources/JourneyDemonSettings.asset';raw=settings.read_bytes();nl='\r\n' if b'\r\n' in raw else '\n'
text=raw.decode('utf-8-sig').replace('\r\n','\n');first,rest=text.split('  - demon: 2',1)
first=set_field(first,'arrivalSeconds','0.5');first=set_field(first,'visualHeight','6.6')
first=set_field(first,'anchorToRightEdge','1','horizontalSway');first=set_field(first,'rightEdgeInset','0.05','anchorToRightEdge');first=set_field(first,'verticalOffset','0','rightEdgeInset')
updates.append((settings,(first+'  - demon: 2'+rest).replace('\n',nl).encode('utf-8')))
boss=ROOT/'Assets/Resources/Boss/Campaign/ChildhoodBoss.asset';raw=boss.read_bytes();nl='\r\n' if b'\r\n' in raw else '\n'
text=raw.decode('utf-8-sig').replace('\r\n','\n');text=set_field(text,'visualHeight','6.6');text=set_field(text,'flipX','1','visualHeight')
updates.append((boss,text.replace('\n',nl).encode('utf-8')))
plan={'changes':[]}
for path,data in updates:
    before=WORK/'Before'/path.name;assert not before.exists();before.write_bytes(path.read_bytes())
    plan['changes'].append({'path':str(path.relative_to(ROOT)),'beforeHash':hashlib.sha256(path.read_bytes()).hexdigest(),'afterHash':hashlib.sha256(data).hexdigest()})
for path,data in updates:path.write_bytes(data)
(WORK/'configuration.json').write_bytes(json.dumps(plan,ensure_ascii=False,indent=2).encode('utf-8'))
print('Childhood only: 3x height 6.6, mirrored form, 5% visible right margin, reveal at 25% inside BossChunk; duplicate ordinary arena removed. Other scene components/stages retained.')

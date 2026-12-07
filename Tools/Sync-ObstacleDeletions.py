"""Apply the reviewed QA deletion list once; keep recoverable copies outside Assets."""
from pathlib import Path
import hashlib
import json
import re
import shutil

ROOT = Path(__file__).resolve().parents[1]
QA = ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
OUT = ROOT/'outputs/obstacle-deletion-sync'
if (OUT/'result.json').exists():
    raise SystemExit('Already applied. Do not repeat deletion synchronization.')
plan = json.loads((OUT/'deletion-plan.json').read_text(encoding='utf-8'))
prefabs = json.loads((OUT/'dependent-prefabs.json').read_text(encoding='utf-8'))
assert len(plan) == 51 and len(prefabs) == 22
for entry in plan:
    assert not (QA/entry['path']).exists(), 'QA restored this asset; re-review required'
    assert Path(entry['path']).name not in ('FabricTunnelBack.png','FabricTunnelFront.png')
for entry in prefabs:
    assert not entry['formalUses'] and not entry['qaUses'], 'Dependent prefab is still placed'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def within(path, root):
    path.resolve().relative_to(root.resolve())

def parse(text):
    pieces = re.split(r'(?=^--- !u!)',text,flags=re.M)
    return pieces[0], {re.match(r'--- !u!\d+ &(\d+)',p)[1]:p for p in pieces[1:]}

chunk = Path('Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab')
updates = []
pruned = []
for root in [ROOT,QA]:
    path = root/chunk
    original = path.read_text(encoding='utf-8-sig')
    header, blocks = parse(original)
    doomed = set()
    names = []
    # Each target is a self-contained lane obstacle, including its hazard/collider.
    def collect(transform):
        block = blocks[transform]
        go = re.search(r'm_GameObject: \{fileID: (\d+)\}',block)[1]
        doomed.add(go)
        doomed.update(re.findall(r'component: \{fileID: (\d+)\}',blocks[go]))
        children = block.split('  m_Children:')[1].split('  m_Father:')[0]
        for child in re.findall(r'fileID: (\d+)',children): collect(child)
    for transform, expected in [('2857585538128565136','FarSwing'),('6830994462799335211','NearSwing'),('5715654864233595717','FarBlockCastle')]:
        go = re.search(r'm_GameObject: \{fileID: (\d+)\}',blocks[transform])[1]
        assert '\n  m_Name: '+expected+'\n' in blocks[go]
        names.append(expected)
        collect(transform)
        parent = re.search(r'm_Father: \{fileID: (\d+)\}',blocks[transform])[1]
        edge = f'  - {{fileID: {transform}}}\n'
        assert edge in blocks[parent]
        blocks[parent] = blocks[parent].replace(edge,'',1)
        blocks[parent] = blocks[parent].replace('  m_Children:\n  m_Father:','  m_Children: []\n  m_Father:')
    old_colliders = sum(v.startswith('--- !u!61 ') for v in blocks.values())
    for key in doomed: del blocks[key]
    assert old_colliders-sum(v.startswith('--- !u!61 ') for v in blocks.values()) == 3
    for block in blocks.values():
        for ref in re.findall(r'\{fileID: (\d+)\}',block):
            assert ref == '0' or ref in blocks, ('Dangling local reference',ref)
    updates.append((root,path,original,header+''.join(blocks.values())))
    pruned.append({'project':'formal' if root==ROOT else 'QA','nodes':names,'blocks':len(doomed),'colliders':3})

removals = [(ROOT/entry['path'],ROOT) for entry in plan]
for entry in prefabs:
    for root in [ROOT,QA]: removals.append((root/entry['path'],root))
removals = [(p,root) for path,root in removals for p in [path,Path(str(path)+'.meta')]]
for path,root in removals:
    within(path,root/'Assets')
    assert path.is_file(), path

# Verify all files that are meant to stay byte-for-byte, including their GUID metadata.
retained = {}
removal_paths = {p.resolve() for p,_ in removals}
for root in [ROOT,QA]:
    for folder in ['Assets/Art/Obstacles/Childhood','Assets/Art/Obstacles/Infancy','Assets/Prefabs/Obstacles/Childhood','Assets/Prefabs/Obstacles/Infancy']:
        for path in (root/folder).rglob('*'):
            if path.is_file() and path.resolve() not in removal_paths: retained[path]=sha(path)

backups = []
for path,root in removals:
    label = 'formal' if root==ROOT else 'QA'
    backup = OUT/'backup'/label/path.relative_to(root)
    within(backup,OUT/'backup')
    assert not backup.exists(), backup
    backup.parent.mkdir(parents=True,exist_ok=True)
    shutil.copy2(path,backup)
    assert sha(backup)==sha(path)
    backups.append({'project':label,'path':path.relative_to(root).as_posix(),'sha256':sha(path)})
for root,path,original,result in updates:
    backup = OUT/'backup'/('formal' if root==ROOT else 'QA')/path.relative_to(root)
    backup.parent.mkdir(parents=True,exist_ok=True)
    shutil.copy2(path,backup)
    assert original==path.read_text(encoding='utf-8-sig'), 'Intervening editor save'

# All backups/guards are complete before mutating any asset.
for root,path,original,result in updates: path.write_text(result,encoding='utf-8')
for path,root in removals: path.unlink()

deleted_guids = {entry['guid'] for entry in plan+prefabs}
pattern = re.compile(rb'guid: ([0-9a-f]{32})')
leftovers = []
for root in [ROOT,QA]:
    for path in (root/'Assets').rglob('*'):
        if not path.is_file() or path.suffix not in ['.prefab','.unity','.asset','.mat','.anim','.controller','.overrideController','.playable']: continue
        found = {g.decode() for g in pattern.findall(path.read_bytes())}&deleted_guids
        if found: leftovers.append(str(path))
assert not leftovers, leftovers
assert all(path.exists() and sha(path)==digest for path,digest in retained.items()), 'Retained asset changed'
assert (ROOT/'Assets/Art/Obstacles/Infancy/FabricTunnelBack.png').exists()
assert (ROOT/'Assets/Art/Obstacles/Infancy/FabricTunnelFront.png').exists()
result = {'removedImages':51,'removedChildhoodImages':40,'removedInfancyImages':11,'removedUnusedPrefabPairs':22,
          'prefabsRemovedFrom':['formal','QA'],'prunedChunkNodes':pruned,'remainingDeletedGuidReferences':len(leftovers),
          'retainedFilesVerified':len(retained),'backups':backups}
(OUT/'result.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf-8')
print('PASS: 51 obsolete PNGs + metadata removed from formal Assets; 22 unused prefabs + metadata removed from both projects.')
print('Removed 3 obsolete obstacle subtrees/colliders in each Childhood Chunk01. Deleted GUID references: 0.')
print('Retained files unchanged:',len(retained))

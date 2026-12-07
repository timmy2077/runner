"""Explicitly merge the user's saved tutorial subtree, preserving other HUD edits."""
from pathlib import Path
import re
import shutil
import json

ROOT = Path(__file__).resolve().parents[1]
QA = ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
REL = Path('Assets/Prefabs/UI/GameHUD.prefab')
OUT = ROOT/'outputs/control-tutorial'
OUT.mkdir(parents=True,exist_ok=True)
if (OUT/'installation.json').exists():
    raise SystemExit('Already configured; edit the prefab/components directly.')

def parse(text):
    chunks=re.split(r'(?=^--- !u!)',text,flags=re.M)
    return chunks[0],{re.match(r'--- !u!\d+ &(\d+)',c)[1]:c for c in chunks[1:]}

def write(path,header,blocks):
    path.write_text(header+''.join(blocks.values()),encoding='utf-8')

saved=(QA/REL).read_text(encoding='utf-8-sig')
formal=(ROOT/REL).read_text(encoding='utf-8-sig')
shutil.copy2(QA/REL,OUT/'GameHUD-user-before.prefab')
shutil.copy2(ROOT/REL,OUT/'GameHUD-formal-before.prefab')
sh,source=parse(saved)
fh,target=parse(formal)

# Import only TouchControls and descendants. Keep formal non-control HUD content.
touch='1318765151456285787'
def subtree(transform):
    result={transform}
    go=re.search(r'm_GameObject: \{fileID: (\d+)\}',source[transform])[1]
    result.add(go)
    result.update(re.findall(r'component: \{fileID: (\d+)\}',source[go]))
    children=source[transform].split('  m_Children:')[1].split('  m_Father:')[0]
    for child in re.findall(r'fileID: (\d+)',children): result.update(subtree(child))
    return result

selected=subtree(touch)
old_parent=re.search(r'm_Father: \{fileID: (\d+)\}',target[touch])[1]
new_parent=re.search(r'm_Father: \{fileID: (\d+)\}',source[touch])[1]
for key in selected:
    block=source[key]
    if key in target and block.startswith('--- !u!1 '):
        # Keep formal click-sound components absent from the older QA checkout.
        present=set(re.findall(r'component: \{fileID: (\d+)\}',block))
        for component in re.findall(r'component: \{fileID: (\d+)\}',target[key]):
            if component not in present:
                block=block.replace('  m_Layer:',f'  - component: {{fileID: {component}}}\n  m_Layer:',1)
    target[key]=block
if old_parent!=new_parent:
    target[old_parent]=target[old_parent].replace(f'  - {{fileID: {touch}}}\n','')
    target[new_parent]=target[new_parent].replace('  m_Father:',f'  - {{fileID: {touch}}}\n  m_Father:',1)

component_id='718302091200000001'
root_id=re.search(r'm_GameObject: \{fileID: (\d+)\}',target[new_parent])[1]
binding=f'''--- !u!114 &{component_id}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {root_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: c29dd657e8844eb2a20b25343427b395, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
  black: {{fileID: 1478876042532153528}}
  up: {{fileID: 284614217092275313}}
  down: {{fileID: 5816680956839545804}}
  point: {{fileID: 7198778190800560730}}
  descriptionLeft: {{fileID: 4199658501754854345}}
  descriptionRight: {{fileID: 1946703773619010845}}
  jumpButton: {{fileID: 1679236449920472265}}
  slideButton: {{fileID: 8682181011719561676}}
  onStepCompleted:
    m_PersistentCalls:
      m_Calls: []
'''
# Resolve existing Button component IDs instead of assuming renderer IDs.
for field,go in [('jumpButton','3064237929916295522'),('slideButton','6676673379188993315')]:
    candidates=re.findall(r'component: \{fileID: (\d+)\}',target[go])
    button=next(cid for cid in candidates if 'guid: 4e29b1a8efbd4b44bb3f3716e73f07ff' in target[cid])
    binding=re.sub(rf'  {field}:.*',f'  {field}: {{fileID: {button}}}',binding)

new_go_ids=['1478876042532153528','284614217092275313','5816680956839545804','7198778190800560730','74825809113598670','9094758755918751404']
for blocks in [target,source]:
    assert component_id not in blocks
    blocks[root_id]=blocks[root_id].replace('  m_Layer:',f'  - component: {{fileID: {component_id}}}\n  m_Layer:',1)
    blocks[component_id]=binding
    for key in new_go_ids:
        blocks[key]=blocks[key].replace('  m_IsActive: 1','  m_IsActive: 0')
        for cid in re.findall(r'component: \{fileID: (\d+)\}',blocks[key]):
            blocks[cid]=blocks[cid].replace('  m_RaycastTarget: 1','  m_RaycastTarget: 0')
    # All serialized local references must resolve (except Unity's fileID 0).
    for block in blocks.values():
        for ref in re.findall(r'\{fileID: (\d+)\}',block):
            assert ref=='0' or ref in blocks, ('Dangling reference',ref)

arrow=Path('Assets/Resources/JourneyUI/MobileControls/ArrowWhiteTransparent.png')
for path in [arrow,Path(str(arrow)+'.meta')]:
    if not (ROOT/path).exists(): shutil.copy2(QA/path,ROOT/path)

# Check for intervening editor saves before mutation.
assert saved==(QA/REL).read_text(encoding='utf-8-sig')
assert formal==(ROOT/REL).read_text(encoding='utf-8-sig')
write(ROOT/REL,fh,target)
write(QA/REL,sh,source)
(OUT/'installation.json').write_text(json.dumps({'migratedBlocks':len(selected),'source':str(QA/REL),'formal':str(ROOT/REL),'component':component_id},indent=2),encoding='utf-8')
print('Configured formal + user-edited HUD; migrated',len(selected),'control blocks; preserved other HUD content.')

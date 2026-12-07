"""Explicit migration of four existing slide prefabs to user-authored front/back art."""
from pathlib import Path
import json,re,hashlib,shutil

ROOT=Path(__file__).resolve().parents[1]
WORK=ROOT/'outputs/slide-obstacle-layers'
QA=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
assert not (WORK/'installation.json').exists(),'Already installed; edit prefabs directly.'
plan=json.loads((WORK/'alignment.json').read_text(encoding='utf-8'))
guid=lambda p:re.search(r'^guid: (\w+)',p.read_text(encoding='utf-8-sig'),re.M)[1]
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
script_guid=guid(ROOT/'Assets/Script/Runtime/Presentation/JourneyPassageLayers.cs.meta')
changes=[];kept=[]

def vector(block,key):
    return [float(n) for n in re.search(r'  '+key+r': \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',block).groups()]

def set_vector(block,key,values):
    value='{x: %.9g, y: %.9g, z: %.9g}'%tuple(values)
    return re.sub(r'(^  '+key+r': ).*',lambda m:m[1]+value,block,flags=re.M)

for item in plan['items']:
    for layer in item['layers']:
        meta=ROOT/(layer['path']+'.meta');text=meta.read_text(encoding='utf-8-sig')
        assert 'spritePixelsToUnits: 100' in text and 'spritePivot: {x: 0.5, y: 0.5}' in text
        new=re.sub(r'maxTextureSize: \d+','maxTextureSize: 4096',text)
        new=re.sub(r'textureCompression: \d+','textureCompression: 0',new)
        changes.append((meta,new.encode('utf-8')))
        qa_image=QA/layer['path'];qa_meta=Path(str(qa_image)+'.meta')
        assert not qa_image.exists() and not qa_meta.exists(),'Preserve existing QA cutouts.'
        changes.extend([(qa_image,(ROOT/layer['path']).read_bytes()),(qa_meta,new.encode('utf-8'))])
        kept.append(ROOT/layer['path'])
    for lane in ('Near','Far'):
        relative=Path(f'Assets/Prefabs/Obstacles/Childhood/SchoolSet/Slide/{item["id"]}_{lane}.prefab')
        for project in (ROOT,QA):
            path=project/relative;text=path.read_text(encoding='utf-8-sig')
            assert script_guid not in text,'Already layered.'
            blocks=re.split(r'(?=^--- !u!)',text,flags=re.M)
            art_go=next(b for b in blocks if '\n  m_Name: Artwork\n' in b)
            go_id=re.search(r'&([0-9]+)',art_go)[1]
            tid,rid=re.findall(r'component: \{fileID: ([0-9]+)\}',art_go)
            tr=next(b for b in blocks if b.startswith(f'--- !u!4 &{tid}\n'))
            renderer=next(b for b in blocks if b.startswith(f'--- !u!212 &{rid}\n'))
            parent=re.search(r'm_Father: \{fileID: ([0-9]+)\}',tr)[1]
            hazard=next(b for b in blocks if '\n  laneSelection:' in b)
            hid=re.search(r'&([0-9]+)',hazard)[1]
            root_go_id=re.search(r'm_GameObject: \{fileID: ([0-9]+)\}',hazard)[1]
            root_go=next(b for b in blocks if b.startswith(f'--- !u!1 &{root_go_id}\n'))
            original_position=vector(tr,'m_LocalPosition');original_scale=vector(tr,'m_LocalScale')
            order=int(re.search(r'm_SortingOrder: (-?\d+)',renderer)[1])
            w,h=item['originalSize']
            fg_go,fg_tr,fg_renderer,component=['778612070000000001','778612070000000002','778612070000000003','778612070000000004']
            assert all('&'+n not in text for n in (fg_go,fg_tr,fg_renderer,component))
            result=text
            for index,layer in enumerate(item['layers']):
                nw,nh=layer['sourceSize'];s=layer['scale']
                offset=[(layer['x']+nw*s/2-w/2)/100,(h-layer['y']-nh*s/2)/100,0]
                pos=[original_position[k]+offset[k]*original_scale[k] for k in range(3)]
                scale=[original_scale[0]*s,original_scale[1]*s,original_scale[2]]
                layer_go=art_go.replace('m_Name: Artwork','m_Name: '+layer['role'])
                layer_tr=set_vector(set_vector(tr,'m_LocalPosition',pos),'m_LocalScale',scale)
                layer_renderer=re.sub(r'(m_Sprite: \{fileID: 21300000, guid: )\w+',lambda m:m[1]+guid(ROOT/(layer['path']+'.meta')),renderer)
                layer_renderer=re.sub(r'm_SortingOrder: -?\d+','m_SortingOrder: '+str(order if index==0 else 5),layer_renderer)
                if index==0:
                    result=result.replace(art_go,layer_go).replace(tr,layer_tr).replace(renderer,layer_renderer)
                else:
                    extra=layer_go+layer_tr+layer_renderer
                    for old,new in ((go_id,fg_go),(tid,fg_tr),(rid,fg_renderer)):extra=extra.replace(old,new)
                    result+=extra
            result=result.replace(f'  - {{fileID: {tid}}}\n',f'  - {{fileID: {tid}}}\n  - {{fileID: {fg_tr}}}\n')
            root_new=root_go.replace('  m_Layer:',f'  - component: {{fileID: {component}}}\n  m_Layer:',1)
            result=result.replace(root_go,root_new)
            result+=f'''--- !u!114 &{component}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {root_go_id}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}
  m_Name: 
  m_EditorClassIdentifier: 
  laneHazard: {{fileID: {hid}}}
  foreground: {{fileID: {fg_renderer}}}
  occupiedSortingOrder: 5
  otherLaneSortingOrder: {order}
'''
            for b in blocks:
                if b.startswith('--- !u!61') or b==hazard:assert b in result,'Collider and lane hazard must remain unchanged.'
            ids=re.findall(r'^--- !u!\d+ &([0-9]+)',result,re.M)
            assert len(ids)==len(set(ids))
            for ref in re.findall(r'\{fileID: ([0-9]+)\}',result):assert ref=='0' or ref in ids,ref
            changes.append((path,result.encode('utf-8')));kept.append(Path(str(path)+'.meta'))

for suffix in ('','.meta'):
    relative=Path('Assets/Script/Runtime/Presentation/JourneyPassageLayers.cs'+suffix)
    target=QA/relative
    assert not target.exists() or target.read_bytes()==(ROOT/relative).read_bytes(),'Preserve different QA runtime source.'
    if not target.exists():changes.append((target,(ROOT/relative).read_bytes()))

preserved={str(p.relative_to(ROOT)):sha(p) for p in kept}
before={}
for path,data in changes:
    if path.exists():
        backup=WORK/'backup'/path.relative_to(ROOT);backup.parent.mkdir(parents=True,exist_ok=True);shutil.copy2(path,backup)
        before[str(path.relative_to(ROOT))]=sha(path)
for path,data in changes:path.parent.mkdir(parents=True,exist_ok=True);path.write_bytes(data)
for rel,digest in preserved.items():assert sha(ROOT/rel)==digest
(WORK/'installation.json').write_text(json.dumps(dict(before=before,installed={str(p.relative_to(ROOT)):sha(p) for p,_ in changes},preserved=preserved),ensure_ascii=False,indent=2),encoding='utf-8')
print('Updated 4 existing Near/Far prefabs in both projects. User cutout pixels, prefab GUIDs, colliders and lane positions preserved.')

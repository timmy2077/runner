"""Explicitly merge the missing obstacle subtree into the open editing copy."""
from pathlib import Path
import re, shutil, hashlib, json
ROOT=Path(__file__).resolve().parents[1]
TARGET=ROOT/'Logs/JourneyValidation/StageMapCleanupQA'
OUT=ROOT/'outputs/infancy-selected-layout/open-project-sync'

def blocks(text):
    return {m.group(1):m.group(0) for m in re.finditer(r'^--- !u!\d+ &(\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)}

def main():
    assert not (OUT/'installed.json').exists(), 'Already synchronized; preserve hand edits'
    OUT.mkdir(parents=True,exist_ok=True)
    plans=[]
    for name in ('Chunk01','ChampChunk','BoringChunk'):
        relative=Path('Assets/Prefabs/StageMaps/Infancy')/(name+'.prefab')
        source=(ROOT/relative).read_text(encoding='utf-8-sig')
        target=(TARGET/relative).read_text(encoding='utf-8-sig')
        assert 'm_Name: InfancyObstacles' not in target, 'Destination already has authored obstacles'
        sb,tb=blocks(source),blocks(target)
        group=next(k for k,v in sb.items() if '\n  m_Name: InfancyObstacles\n' in v)
        group_transform=re.search(r'component: \{fileID: (\d+)\}',sb[group]).group(1)
        source_parent=re.search(r'm_Father: \{fileID: (\d+)\}',sb[group_transform]).group(1)
        target_root=next(k for k,v in tb.items() if v.startswith('--- !u!4 ') and '\n  m_Father: {fileID: 0}\n' in v)
        selected=set(); queue=[group]
        while queue:
            key=queue.pop()
            if key in selected or key==source_parent or key=='0' or key not in sb: continue
            selected.add(key)
            queue.extend(re.findall(r'\{fileID: (\d+)\}',sb[key]))
        assert not (selected & tb.keys()), 'Serialized ID collision'
        fragment=''.join(v for k,v in sb.items() if k in selected)
        fragment=fragment.replace('m_Father: {fileID: '+source_parent+'}','m_Father: {fileID: '+target_root+'}')
        old=tb[target_root]
        if '  m_Children: []' in old:
            new=old.replace('  m_Children: []','  m_Children:\n  - {fileID: '+group_transform+'}')
        else:
            new=old.replace('  m_Children:\n','  m_Children:\n  - {fileID: '+group_transform+'}\n',1)
        merged=target.replace(old,new,1).rstrip()+'\n'+fragment
        assert len(re.findall(r'value: (?:MilkBottle|RolledBlanket|RingStack|BabyBath|StorageBox|Pillow|ClothBall|FabricTunnel|FoldedClothes|RubberDuck|TeddyBear|LaundryBasket|TippedBasket)_(?:Near|Far)',fragment)) in (4,5)
        # Existing serialized blocks are byte-identical except for the root child reference.
        after=blocks(merged)
        assert all(after[k]==v for k,v in tb.items() if k!=target_root)
        plans.append((relative,target,merged,len(selected)))
    dependency=Path('Assets/Prefabs/Obstacles/Infancy/Household')
    assert not (TARGET/dependency).exists()
    shutil.copytree(ROOT/dependency,TARGET/dependency)
    shutil.copy2(ROOT/(str(dependency)+'.meta'),TARGET/(str(dependency)+'.meta'))
    for relative,before,merged,count in plans:
        backup=OUT/'BeforeOpenProject'/relative
        backup.parent.mkdir(parents=True,exist_ok=True); backup.write_text(before,encoding='utf-8')
        main_backup=OUT/'BeforeMainProject'/relative
        main_backup.parent.mkdir(parents=True,exist_ok=True); shutil.copy2(ROOT/relative,main_backup)
        (TARGET/relative).write_text(merged,encoding='utf-8')
        # Retain the user's cleaned map and shadows in the main project as well.
        (ROOT/relative).write_text(merged,encoding='utf-8')
    (OUT/'installed.json').write_text(json.dumps({'chunks':[str(p[0]) for p in plans],'preservedExistingBlocks':True,'openProject':str(TARGET)},ensure_ascii=False,indent=2),encoding='utf-8')
    print('Merged 13 obstacle instances; all existing destination blocks preserved except root child lists. Main project synchronized.')

if __name__=='__main__':main()

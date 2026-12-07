"""Prepare a white tintable health fill and surgically patch the user's current HUD."""
from pathlib import Path
from PIL import Image
import hashlib,json,re,uuid

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/hud-health-bars'
HUD=ROOT/'Assets/Prefabs/UI/GameHUD.prefab'
ART='Assets/Resources/JourneyUI/LevelHUD/HealthBarWhite.png'

def blocks(text):
    return {m[1]:m[0] for m in re.finditer(r'^--- !u!\d+ &(\d+).*?(?=^--- !u!|\Z)',text,re.M|re.S)}
def guid(path):return re.search(r'^guid: (\w+)',path.read_text(encoding='utf-8-sig'),re.M)[1]
def replace(block,key,value):
    result,count=re.subn(r'(?m)^(  '+re.escape(key)+r':).*$',r'\g<1> '+value,block)
    assert count==1,(key,count)
    return result

def main():
    assert not (OUT/'prepared.json').exists(), 'Already prepared; preserve subsequent user edits'
    OUT.mkdir(parents=True,exist_ok=True)
    source=HUD.read_text(encoding='utf-8-sig');original=blocks(source);updated=dict(original)
    assert 'JourneyHealthBarView' not in source
    sequence=8200000000000001000
    def fresh():
        nonlocal sequence
        sequence+=1;assert str(sequence) not in original;return str(sequence)
    image_guid=uuid.uuid4().hex
    target=OUT/'Prepared'/ART;target.parent.mkdir(parents=True,exist_ok=True)
    old_image=ROOT/'Assets/Resources/JourneyUI/LevelHUD/ReferenceMeterFill.png'
    original_image=Image.open(old_image).convert('RGBA')
    white=Image.new('RGBA',original_image.size,(255,255,255,255));white.putalpha(original_image.getchannel('A'));white.save(target,optimize=True)
    metadata=Path(str(old_image)+'.meta').read_text(encoding='utf-8-sig')
    metadata=re.sub(r'^guid: .*$', 'guid: '+image_guid,metadata,flags=re.M)
    metadata=re.sub(r'(?m)^(\s*maxTextureSize:) \d+',r'\g<1> 512',metadata)
    metadata=re.sub(r'(?m)^(\s*textureCompression:) \d+',r'\g<1> 0',metadata)
    metadata=re.sub(r'(?m)^(\s*spriteID:) .*',r'\g<1> '+uuid.uuid4().hex,metadata)
    Path(str(target)+'.meta').write_text(metadata,encoding='utf-8')
    script_guid=guid(ROOT/'Assets/Script/Runtime/UI/JourneyHealthBarView.cs.meta')
    hud_guid=guid(ROOT/'Assets/Script/Runtime/UI/JourneyLevelHUDView.cs.meta')
    hud_component=next(k for k,b in original.items() if 'guid: '+hud_guid+',' in b)
    records=[]
    for field in ['playerProgress','bossProgress']:
        fill_id=re.search(r'  '+field+r': \{fileID: (\d+)\}',original[hud_component])[1]
        fill=original[fill_id];go_id=re.search(r'm_GameObject: \{fileID: (\d+)\}',fill)[1]
        components=re.findall(r'component: \{fileID: (\d+)\}',original[go_id])
        rect_id,renderer_id=components[:2]
        parent_rect=re.search(r'm_Father: \{fileID: (\d+)\}',original[rect_id])[1]
        parent_go=re.search(r'm_GameObject: \{fileID: (\d+)\}',original[parent_rect])[1]
        new_go,new_rect,new_renderer,new_image,controller=[fresh() for _ in range(5)]
        mapping={go_id:new_go,rect_id:new_rect,renderer_id:new_renderer,fill_id:new_image}
        for old,new in mapping.items():
            cloned=original[old]
            for before,after in mapping.items():
                cloned=re.sub(r'(?<=&)'+before+r'\b',after,cloned)
                cloned=cloned.replace('{fileID: '+before+'}','{fileID: '+after+'}')
            if old==go_id:cloned=replace(cloned,'m_Name','HealthEmpty')
            if old==fill_id:
                cloned=replace(cloned,'m_Sprite','{fileID: 21300000, guid: '+image_guid+', type: 3}')
                cloned=replace(cloned,'m_Type','0');cloned=replace(cloned,'m_FillAmount','1')
                cloned=replace(cloned,'m_Color','{r: 0.54509804, g: 0.52156863, b: 0.5019608, a: 1}')
            updated[new]=cloned
        updated[parent_rect]=updated[parent_rect].replace('  m_Children:\n','  m_Children:\n  - {fileID: '+new_rect+'}\n',1)
        updated[parent_go]=updated[parent_go].replace('  m_Layer:','  - component: {fileID: '+controller+'}\n  m_Layer:',1)
        updated[controller]=f'''--- !u!114 &{controller}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {parent_go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {script_guid}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  fill: {{fileID: {fill_id}}}
  empty: {{fileID: {new_image}}}
  normalColor: {{r: 0.84705883, g: 0.31764707, b: 0.28627452, a: 1}}
  lowColor: {{r: 0.8980392, g: 0.6, b: 0.25882354, a: 1}}
  emptyColor: {{r: 0.54509804, g: 0.52156863, b: 0.5019608, a: 1}}
  lowHealthThreshold: 0.35
'''
        updated[fill_id]=replace(fill,'m_Sprite','{fileID: 21300000, guid: '+image_guid+', type: 3}')
        updated[fill_id]=replace(updated[fill_id],'m_Color','{r: 0.84705883, g: 0.31764707, b: 0.28627452, a: 1}')
        updated[fill_id]=replace(updated[fill_id],'m_FillOrigin','0')
        bound='playerHealthBar' if field=='playerProgress' else 'bossHealthBar'
        updated[hud_component]+=f'  {bound}: {{fileID: {controller}}}\n'
        records.append(dict(role=field,fill=fill_id,empty=new_image,controller=controller))
    result=source[:source.index('--- !u!')]+''.join(updated.values())
    allowed={hud_component}
    for record in records:
        allowed.add(record['fill'])
        rect_id=re.search(r'm_GameObject: \{fileID: (\d+)\}',original[record['fill']])[1]
        rect_id=re.search(r'component: \{fileID: (\d+)\}',original[rect_id])[1]
        parent_rect=re.search(r'm_Father: \{fileID: (\d+)\}',original[rect_id])[1]
        allowed.add(parent_rect);allowed.add(re.search(r'm_GameObject: \{fileID: (\d+)\}',original[parent_rect])[1])
    assert all(updated[k]==v for k,v in original.items() if k not in allowed)
    candidate=OUT/'Prepared/Assets/Prefabs/UI/GameHUD.prefab';candidate.parent.mkdir(parents=True,exist_ok=True);candidate.write_text(result,encoding='utf-8')
    (OUT/'GameHUD.before.prefab').write_bytes(HUD.read_bytes())
    (OUT/'prepared.json').write_text(json.dumps(dict(sourceSHA256=hashlib.sha256(HUD.read_bytes()).hexdigest(),changedBlocks=sorted(allowed),preservedBlocks=len(original)-len(allowed),bindings=records,sprite=ART),indent=2),encoding='utf-8')
    print('Prepared white fill, grey empty layers and two health bindings; preserved all original RectTransforms and unrelated blocks.')

if __name__=='__main__':main()

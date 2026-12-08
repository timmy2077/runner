"""One-time, explicit installer. Route weapons come from cards; never regenerates an existing HUD."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
from collections import deque
import re, uuid, shutil, json

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/stage-skill-button'
ART = ROOT / 'Assets/Resources/JourneyUI/MobileControls'
HUD = ROOT / 'Assets/Prefabs/UI/GameHUD.prefab'
SCRIPT = ROOT / 'Assets/Script/Runtime/UI/JourneyStageSkillButtonView.cs'

def guid(path):
    return re.search(r'^guid: (\w+)', Path(str(path)+'.meta').read_text(), re.M)[1]

def save_texture(name, im):
    path = ART / (name+'.png')
    if path.exists(): raise RuntimeError('Existing artwork: '+str(path))
    im.save(path)
    meta = (ART/'JumpButton.png.meta').read_text()
    meta = re.sub(r'^guid: \w+', 'guid: '+uuid.uuid4().hex, meta, flags=re.M)
    meta = re.sub(r'spriteID: \w+', 'spriteID: '+uuid.uuid4().hex, meta)
    Path(str(path)+'.meta').write_text(meta, encoding='utf-8')
    return guid(path)

def install(path, refs):
    source = path.read_text(encoding='utf-8')
    if 'm_Name: SkillButton\n' in source: raise RuntimeError('SkillButton already installed: '+str(path))
    blocks = re.split(r'(?=^--- !u!)', source, flags=re.M)
    byid = {re.search(r'&(-?\d+)', b)[1]: b for b in blocks[1:]}
    def b(i): return byid[str(i)]
    added=[]
    def clone(old,new,mapping):
        text=b(old)
        text=re.sub(r'(?<=&)'+str(old)+r'\b',str(new),text,count=1)
        for a,z in mapping.items(): text=text.replace('fileID: '+str(a)+'}', 'fileID: '+str(z)+'}')
        return text
    def value(text,key,val): return re.sub(r'^  '+re.escape(key)+r':.*$', '  '+key+': '+val,text,flags=re.M)
    def image_node(start,name,parent,sprite,size=80,active=1,color='{r: 1, g: 1, b: 1, a: 0.78431374}',radial=False,text_template=None):
        ids=[start+i for i in range(4)]
        go=clone(3064237929916295522,ids[0],{3064237929916295522:ids[0],7558395676116811678:ids[1],6536135907564244407:ids[2],1199898020817227745:ids[3]})
        go=re.sub(r'^  - component: \{fileID: (8349983769201870145|8100000000000000001)\}\n','',go,flags=re.M)
        go=value(value(go,'m_Name',name),'m_IsActive',str(active))
        rt=clone(7558395676116811678,ids[1],{3064237929916295522:ids[0],2342735234489150448:parent})
        rt=value(value(value(rt,'m_AnchorMin','{x: 0.5, y: 0.5}'),'m_AnchorMax','{x: 0.5, y: 0.5}'),'m_SizeDelta',f'{{x: {size}, y: {size}}}')
        rt=re.sub(r'  m_Children:.*?(?=  m_Father:)', '  m_Children: []\n',rt,flags=re.S)
        cr=clone(6536135907564244407,ids[2],{3064237929916295522:ids[0]})
        if text_template:
            img=clone(text_template,ids[3],{re.search(r'm_GameObject: \{fileID: (\d+)',b(text_template))[1]:ids[0]})
            for key,val in {'m_text':'5','m_fontSize':'36','m_fontSizeBase':'36','m_enableAutoSizing':'0','m_fontStyle':'0','m_HorizontalAlignment':'2','m_VerticalAlignment':'512','m_RaycastTarget':'0','m_fontColor':'{r: 1, g: 1, b: 1, a: 1}','m_fontColor32':'{serializedVersion: 2, rgba: 4294967295}'}.items(): img=value(img,key,val)
            img=re.sub(r'(m_fontColor32: \{[^\n]+\})\n    serializedVersion: 2\n    rgba: \d+',r'\1',img)
        else:
            img=clone(1199898020817227745,ids[3],{3064237929916295522:ids[0]})
            img=value(value(value(img,'m_Sprite',f'{{fileID: 21300000, guid: {sprite}, type: 3}}' if sprite else '{fileID: 0}'),'m_RaycastTarget','0'),'m_Color',color)
            if sprite is None: img=value(img,'m_Enabled','0')
            if radial:
                for key,val in {'m_Type':'3','m_FillMethod':'4','m_FillOrigin':'2','m_FillAmount':'0'}.items(): img=value(img,key,val)
        added.extend([go,rt,cr,img]);return ids
    # Keep existing controls' authored blocks and event bindings, replacing only the baked image.
    for rt,img,start,name in [(7558395676116811678,1199898020817227745,8201000000000000100,'JumpIcon'),(3208859566027015195,7837986464449841654,8201000000000000200,'SlideIcon')]:
        ids=image_node(start,'Icon',rt,refs[name])
        byid[str(rt)]=b(rt).replace('  m_Children: []','  m_Children:\n  - {fileID: '+str(ids[1])+'}')
        byid[str(img)]=value(b(img),'m_Sprite',f'{{fileID: 21300000, guid: {refs["ActionButtonBase"]}, type: 3}}')
    skill=[8201000000000000000+i for i in range(7)]
    old=[3064237929916295522,7558395676116811678,6536135907564244407,1199898020817227745,8349983769201870145,8100000000000000001]
    mapping=dict(zip(old,skill))
    for a,z in zip(old,skill):
        # Clone from the untouched input, so the new skill has its own children only.
        text=clone(a,z,mapping)
        if a==old[0]:
            text=value(text,'m_Name','SkillButton').replace('  m_Layer: 5','  - component: {fileID: '+str(skill[6])+'}\n  m_Layer: 5')
            text=value(text,'m_IsActive','0')
        if a==old[1]: text=re.sub(r'  m_Children:\n  - \{fileID: \d+\}', '  m_Children: []',text)
        added.append(text)
    icon=image_node(8201000000000000300,'Icon',skill[1],None,80,color='{r: 1, g: 1, b: 1, a: 1}')
    fill=image_node(8201000000000000400,'CooldownFill',skill[1],refs['CooldownDisc'],106,0,'{r: 0.1, g: 0.075, b: 0.05, a: 0.7}',True)
    tmp_id=next(k for k,v in byid.items() if 'm_text: 12/12\n' in v)
    label=image_node(8201000000000000500,'CooldownText',skill[1],None,100,0,text_template=tmp_id)
    for n,text in enumerate(added):
        if text.startswith('--- !u!224 &'+str(skill[1])+'\n'):
            added[n]=text.replace('  m_Children: []','  m_Children:\n'+''.join('  - {fileID: '+str(i)+'}\n' for i in [icon[1],fill[1],label[1]]).rstrip())
    component=b(8100000000000000001).replace('&8100000000000000001','&'+str(skill[6])).replace('fileID: 3064237929916295522}', 'fileID: '+str(skill[0])+'}').replace('bb03c8d63afe4a1e9cda6cfa24f78914',refs['script'])
    component=component[:component.index('  soundKey:')]+f'  icon: {{fileID: {icon[3]}}}\n  onSkillClicked:\n    m_PersistentCalls:\n      m_Calls: []\n  cooldownSeconds: 5\n  cooldownFill: {{fileID: {fill[3]}}}\n  cooldownText: {{fileID: {label[3]}}}\n'
    added.append(component)
    parent=b(2342735234489150448)
    parent=parent.replace('  m_Children:\n','  m_Children:\n  - {fileID: '+str(skill[1])+'}\n').replace('m_SizeDelta: {x: 256, y: 116}','m_SizeDelta: {x: 402, y: 116}')
    byid['2342735234489150448']=parent
    for key,text in byid.items():
        if 'guid: 30649d3a9faa99c48a7b1166b86bf2a0' in text and 'fileID: 2342735234489150448}' in text:
            byid[key]=value(text,'m_ChildAlignment','5')
    result=blocks[0]+''.join(byid[re.search(r'&(-?\d+)', x)[1]] for x in blocks[1:])+''.join(added)
    backup=OUT/('GameHUD-'+('main' if path==HUD else 'active')+'-before.prefab')
    if backup.exists(): raise RuntimeError('Backup already exists')
    shutil.copy2(path,backup)
    path.write_bytes(result.replace('\n','\r\n').encode('utf-8'))

if __name__=='__main__':
    if 'm_Name: SkillButton\n' in HUD.read_text(): raise RuntimeError('Already installed')
    OUT.mkdir(parents=True,exist_ok=True)
    refs={}
    base=Image.open(ART/'JumpButton.png').convert('RGBA')
    for y in range(512):
        for x in range(512):
            if (x-255.5)**2+(y-255.5)**2 < 230**2: base.putpixel((x,y),(185,133,75,255))
    refs['ActionButtonBase']=save_texture('ActionButtonBase',base)
    for action in ['Jump','Slide']:
        im=Image.open(ART/(action+'Button.png')).convert('RGBA');mask=Image.new('RGBA',im.size)
        for y in range(512):
            for x in range(512):
                if (x-255.5)**2+(y-255.5)**2 < 230**2:
                    r,g,b,a=im.getpixel((x,y));alpha=round(max(0,min(1,(r-185)/70))*255)
                    mask.putpixel((x,y),(255,245,228,alpha))
        # Keep only the connected character, discarding faint circular-rim pixels.
        alpha=mask.getchannel('A');pixels=alpha.load();seen=set();components=[]
        for y in range(512):
            for x in range(512):
                if pixels[x,y]<12 or (x,y) in seen: continue
                q=deque([(x,y)]);seen.add((x,y));comp=[]
                while q:
                    a,b=q.popleft();comp.append((a,b))
                    for c,d in [(a-1,b),(a+1,b),(a,b-1),(a,b+1)]:
                        if 0<=c<512 and 0<=d<512 and pixels[c,d]>=12 and (c,d) not in seen:
                            seen.add((c,d));q.append((c,d))
                components.append(comp)
        keep=Image.new('L',mask.size)
        for xy in max(components,key=len): keep.putpixel(xy,255)
        keep=keep.filter(ImageFilter.MaxFilter(5))
        mask.putalpha(Image.frombytes('L',mask.size,bytes(a if m else 0 for a,m in zip(alpha.tobytes(),keep.tobytes()))))
        mask=mask.crop(mask.getbbox());mask.thumbnail((256,256),Image.Resampling.LANCZOS)
        mask.putdata([(255,245,228,a) if a else (0,0,0,0) for r,g,b,a in mask.getdata()])
        refs[action+'Icon']=save_texture(action+'Icon',mask)
    disc=Image.new('RGBA',(512,512));ImageDraw.Draw(disc).ellipse((0,0,511,511),fill='white')
    refs['CooldownDisc']=save_texture('CooldownDisc',disc)
    scriptmeta=Path(str(SCRIPT)+'.meta')
    if not scriptmeta.exists():
        scriptmeta.write_text((ROOT/'Assets/Script/Runtime/UI/JourneyMobileControls.cs.meta').read_text().replace('dbf20facfd8e4dbbbe33bb481e606fe1',uuid.uuid4().hex),encoding='utf-8')
    refs['script']=guid(SCRIPT)
    install(HUD,refs)
    (OUT/'installed-references.json').write_text(json.dumps(refs,indent=2),encoding='utf-8')
    print('Installed editable HUD, hidden route skill, 80x80 action icons and cooldown.')

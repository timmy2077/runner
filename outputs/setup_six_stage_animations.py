"""Import the other five life-stage animations using the established boy rig."""
from pathlib import Path
from PIL import Image, ImageDraw
import re, json, uuid, hashlib, shutil, statistics

ROOT = Path(__file__).resolve().parents[1]
SOURCE = Path('C:/Users/chensiman/Downloads/六阶动画')
OUT = ROOT/'outputs/six-stage-animation'
OUT.mkdir(parents=True, exist_ok=True)
BOY = ROOT/'Assets/Sprite/少年动画'
META = (BOY/'跳跃/BoyJump_01.png.meta').read_text(encoding='utf-8')
CLIP = (BOY/'动画片段/跳跃起跳.anim').read_text(encoding='utf-8')
CONTROLLER = (BOY/'动画控制器/Resources/JourneyArt/BoyLocomotion.controller').read_text(encoding='utf-8')
PREFAB = (ROOT/'Assets/Prefabs/Player.prefab').read_text(encoding='utf-8')
OLD_PLAYER_GUID = '5664431ba432b664faf677b98fb29a26'
OLD_IDLE_GUID = 'f96275d55a12d864484e592917f30bc1'
OLD_CONTROLLER_GUID = 'dbf7465178554708bda90caa99608c27'

def get_guid(path):
    meta = Path(str(path)+'.meta')
    return re.search(r'^guid: (\w+)',meta.read_text(encoding='utf-8'),re.M)[1] if meta.exists() else uuid.uuid4().hex

def folder(path):
    if not path.exists():
        folder(path.parent);path.mkdir()
        Path(str(path)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')

def native(path, text, fileid):
    folder(path.parent);g=get_guid(path);path.write_text(text,encoding='utf-8')
    importer='PrefabImporter' if path.suffix=='.prefab' else 'NativeFormatImporter'
    main='' if path.suffix=='.prefab' else f'  mainObjectFileID: {fileid}\n'
    Path(str(path)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {g}\n{importer}:\n  externalObjects: {{}}\n{main}  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
    return g

def bounds(image):
    b=image.getchannel('A').point(lambda v:255 if v>16 else 0).getbbox()
    assert b, 'Empty image'
    return b

def normalized(image, factor):
    b=bounds(image);cut=image.crop(b)
    cut=cut.resize((round(cut.width*factor),round(cut.height*factor)),Image.Resampling.LANCZOS)
    x=round((512-cut.width)/2);y=480-cut.height
    assert x>=0 and y>=0, (image.size,b,factor,cut.size)
    result=Image.new('RGBA',(512,512));result.alpha_composite(cut,(x,y))
    return result

def sprite(path, image):
    folder(path.parent);g=get_guid(path);image.save(path)
    text=re.sub(r'^guid: \w+',f'guid: {g}',META,flags=re.M)
    text=re.sub(r'    spriteID: \w+',f'    spriteID: {uuid.uuid4().hex}',text)
    Path(str(path)+'.meta').write_text(text,encoding='utf-8')
    return g

def clip(path, sprites, duration, loop=False, times=None):
    name=path.stem;refs=[f'{{fileID: 21300000, guid: {g}, type: 3}}' for g in sprites]
    if times is None:times=[i*duration/len(sprites) for i in range(len(sprites))]
    curve='  m_PPtrCurves:\n  - serializedVersion: 2\n    curve:\n'+''.join(f'    - time: {t:.9f}\n      value: {ref}\n' for t,ref in zip(times,refs))
    curve+=f'    - time: {duration:.9f}\n      value: {refs[-1]}\n    attribute: m_Sprite\n    path: \n    classID: 212\n    script: {{fileID: 0}}\n    flags: 2\n'
    text=re.sub(r'^  m_Name: .*$',f'  m_Name: {name}',CLIP,flags=re.M)
    text=re.sub(r'  m_PPtrCurves:.*?(?=  m_SampleRate:)',lambda m:curve,text,flags=re.S)
    text=re.sub(r'    m_StopTime: .*',f'    m_StopTime: {duration:.9f}',text)
    text=text.replace('m_LoopTime: 0','m_LoopTime: '+str(int(loop)))
    return native(path,text,7400000)

def load_sheet(path, rows):
    image=Image.open(path).convert('RGBA')
    assert image.size==(2048,512*rows),(path,image.size)
    return [image.crop((i%4*512,i//4*512,i%4*512+512,i//4*512+512)) for i in range(rows*4)]

def preview(role, action, frames, duration):
    cols=4;thumb=160;rows=(len(frames)+cols-1)//cols
    overview=Image.new('RGB',(cols*thumb,rows*(thumb+20)),(80,105,115));draw=ImageDraw.Draw(overview)
    for i,im in enumerate(frames):
        small=im.resize((thumb,thumb));x=i%cols*thumb;y=i//cols*(thumb+20)
        overview.paste(small,(x,y),small);draw.text((x+5,y+thumb),f'{i+1:02}',fill='white')
    overview.save(OUT/f'{role}-{action}-overview.png')
    gifs=[]
    for im in frames:
        bg=Image.new('RGB',(512,512),(80,105,115));bg.paste(im,mask=im.getchannel('A'));gifs.append(bg)
    gifs[0].save(OUT/f'{role}-{action}-preview.gif',save_all=True,append_images=gifs[1:],duration=round(duration*1000/len(gifs)),loop=0)

def prune_controller(text, jump, slide):
    remove_states=set();remove_transitions=set()
    if not jump:
        remove_states.update(range(110200002,110200007))
        remove_transitions.update(range(110100010,110100015));remove_transitions.update(range(110100020,110100030))
    if not slide:remove_states.add(110200009);remove_transitions.update([110100052,110100064,110100065])
    result=[]
    for block in re.split(r'(?=--- !u!)',text):
        match=re.match(r'--- !u!\d+ &(\d+)',block)
        if match and int(match[1]) in remove_states|remove_transitions:continue
        for sid in remove_states:
            block=re.sub(r'  - serializedVersion: 1\n    m_State: \{fileID: '+str(sid)+r'\}\n    m_Position: [^\n]+\n','',block)
        for tid in remove_transitions:block=block.replace(f'  - {{fileID: {tid}}}\n','')
        result.append(block)
    return ''.join(result)

roles=[
    ('婴儿',0,'幼儿','幼儿爬行','爬行',18,None,None,1.5),
    ('童年',1,'小孩','童年跑步','跑步',12,'童年','童年',2.4),
    ('青年',3,'青年','青年跑步','跑步',16,'青年','青年',3.6),
    ('中年',4,'中年','中年跑步','跑步',12,'中年',None,3.53),
    ('老年',5,'老人','老人拄杖走路','行走',10,None,None,3.15)
]
all_records=[]
for role,index,sheet_role,run_dir,move_name,fps,jump_role,slide_role,height in roles:
    base=ROOT/f'Assets/Sprite/{role}动画';folder(base)
    clips={};groups={};records=[]
    source_hashes={}
    def record_source(path): source_hashes[str(path)]=hashlib.sha256(path.read_bytes()).hexdigest()
    def export(action, images, reference, paths, duration):
        factor=396/reference
        frames=[normalized(im,factor) for im in images]
        guids=[]
        for i,im in enumerate(frames):
            p=base/action/f'{role}_{action}_{i+1:02}.png';guids.append(sprite(p,im))
            records.append({'asset':str(p.relative_to(ROOT)),'guid':guids[-1],'alpha_bounds':bounds(im),'source':str(paths[i])})
        preview(role,action,frames,duration)
        groups[action]=guids
        return guids

    for action,subdir in [('切近道','切近道'),('切远道','切远道')]:
        source=SOURCE/subdir/f'{sheet_role}{action}.png';record_source(source);images=load_sheet(source,3)
        b=bounds(images[0]);refs=export(action,images,b[3]-b[1],[source]*12,.6)
        clips[action]=clip(base/f'动画片段/{action}.anim',refs,1)
        if action=='切近道':idle_image=normalized(images[0],396/(b[3]-b[1]))
    idle=sprite(base/f'待机/{role}_待机.png',idle_image)
    clips['待机']=clip(base/'动画片段/待机.anim',[idle],1)
    paths=sorted((SOURCE/run_dir).glob('*.png'))
    images=[]
    for p in paths:record_source(p);images.append(Image.open(p).convert('RGBA'))
    reference=statistics.median(bounds(im)[3]-bounds(im)[1] for im in images)
    move=export(move_name,images,reference,paths,len(images)/fps)
    clips['移动']=clip(base/f'动画片段/{move_name}.anim',move,len(images)/fps,True)
    if jump_role:
        source=SOURCE/'跳跃'/f'{jump_role}_跳跃_4列2行_2048x1024.png';record_source(source);images=load_sheet(source,2)
        b=bounds(images[7]);refs=export('跳跃',images,b[3]-b[1],[source]*8,.8)
        phases=[('跳跃起跳',[0,1],.08,[0,.04]),('跳跃上升',[2],1,None),('跳跃最高点',[3],1,None),('跳跃下落',[4],1,None),('跳跃落地',[5,6,7],.2,[0,.06,.12])]
        for name,ids,duration,times in phases:clips[name]=clip(base/f'动画片段/{name}.anim',[refs[i] for i in ids],duration,times=times)
    if slide_role:
        source=SOURCE/'滑铲'/f'{slide_role}滑铲.png';record_source(source);images=load_sheet(source,3)
        b=bounds(images[0]);refs=export('滑铲',images,b[3]-b[1],[source]*12,.72)
        clips['滑铲']=clip(base/'动画片段/滑铲.anim',refs,1)

    controller=prune_controller(CONTROLLER,bool(jump_role),bool(slide_role)).replace('m_Name: BoyLocomotion',f'm_Name: {role}动作')
    boy_clip_names={'待机':'待机','移动':'跑步','切近道':'切近道','切远道':'切远道','滑铲':'滑铲',**{n:n for n in ['跳跃起跳','跳跃上升','跳跃最高点','跳跃下落','跳跃落地']}}
    for key,g in clips.items():controller=controller.replace(get_guid(BOY/f'动画片段/{boy_clip_names[key]}.anim'),g)
    cg=native(base/f'动画控制器/{role}动作.controller',controller,9100000)
    prefab=PREFAB.replace(OLD_IDLE_GUID,idle).replace(OLD_CONTROLLER_GUID,cg)
    prefab=prefab.replace('  m_Name: Player',f'  m_Name: {role}角色',1)
    # Match fields/visual identity rather than the boy template's previous height.
    prefab=re.sub(r'^  artworkReferenceHeight: [^\n]+\n', '', prefab, flags=re.M)
    prefab,count=re.subn(r'^  routeArtworkHeight: [^\n]+', lambda m:f'  routeArtworkHeight: {height}\n  artworkReferenceHeight: 2.64', prefab, flags=re.M)
    assert count==1
    scale=height/2.64
    def configure_visual(match):
        block=re.sub(r'  m_LocalPosition: [^\n]+', '  m_LocalPosition: {x: 0, y: -0.5, z: 0}', match[2])
        block=re.sub(r'  m_LocalScale: [^\n]+', f'  m_LocalScale: {{x: {scale:.9f}, y: {scale:.9f}, z: 1}}', block)
        return match[1]+block
    prefab,count=re.subn(r'(--- !u!4 &7565256726602138364\n)(.*?)(?=--- !u!)', configure_visual, prefab, flags=re.S)
    assert count==1
    pg=native(base/f'预制体/{role}角色.prefab',prefab,0)

    scene=ROOT/'Assets/Scenes'/('Start.unity' if index==0 else f'Start {index+1}.unity')
    backup=OUT/'scene-backup'/scene.name;backup.parent.mkdir(exist_ok=True)
    if not backup.exists():shutil.copy2(scene,backup)
    text=scene.read_text(encoding='utf-8');assert OLD_PLAYER_GUID in text or pg in text
    text=text.replace(OLD_PLAYER_GUID,pg)
    # Remove only obsolete sprite overrides; retain authored physics, sorting and positions.
    text=re.sub(r'    - target: \{fileID: (?:2805115814332403312|8838793421427548873), guid: '+pg+r', type: 3\}\n      propertyPath: (?:defaultArtwork|m_Sprite)\n      value:[^\n]*\n      objectReference: [^\n]*\n','',text)
    scene.write_text(text,encoding='utf-8')
    for path,digest in source_hashes.items():assert hashlib.sha256(Path(path).read_bytes()).hexdigest()==digest
    all_records.append({'role':role,'stage':index,'scene':str(scene.relative_to(ROOT)),'prefab':str((base/f'预制体/{role}角色.prefab').relative_to(ROOT)),'prefab_guid':pg,'controller_guid':cg,'idle_guid':idle,'height':height,'ppu':150,'reference_height':2.64,'canvas':[512,512],'pivot':[256,32],'move':move_name,'fps':fps,'counts':{a:len(g) for a,g in groups.items()},'clips':clips,'frames':records,'source_hashes':source_hashes})

(OUT/'import-manifest.json').write_text(json.dumps(all_records,ensure_ascii=False,indent=2),encoding='utf-8')
print('Created 5 dedicated player prefabs/controllers,',sum(sum(r['counts'].values())+1 for r in all_records),'sprites and',sum(len(r['clips']) for r in all_records),'clips; connected five stage scenes. Original downloads unchanged.')

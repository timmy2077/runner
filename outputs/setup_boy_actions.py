"""Slice supplied 4x3 sheets, retain pose proportions, and extend locomotion assets."""
from pathlib import Path
from PIL import Image, ImageDraw
import uuid, re, json, hashlib, shutil

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'outputs/boy-actions'
OUT.mkdir(parents=True, exist_ok=True)

def guid(path):
    meta = Path(str(path) + '.meta')
    if meta.exists():
        return re.search(r'^guid: (\w+)', meta.read_text(encoding='utf-8'), re.M)[1]
    return uuid.uuid4().hex

def native(path, body, fileid):
    g = guid(path)
    path.write_text(body, encoding='utf-8')
    Path(str(path)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: {fileid}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')
    return g

def folder(path):
    path.mkdir(parents=True, exist_ok=True)
    if not Path(str(path)+'.meta').exists():
        Path(str(path)+'.meta').write_text(f'fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')

base_meta = (ROOT/'Assets/Sprite/少年动画/跳跃/BoyJump_01.png.meta').read_text(encoding='utf-8')
base_clip = (ROOT/'Assets/Sprite/少年动画/动画片段/跳跃起跳.anim').read_text(encoding='utf-8')
controller_path = ROOT/'Assets/Sprite/少年动画/动画控制器/Resources/JourneyArt/BoyLocomotion.controller'
backup = OUT/'BoyLocomotion.before-actions.controller.txt'
if not backup.exists(): shutil.copy2(controller_path, backup)
manifest = []
clips = []
for name, source in [('BoyLaneNear','切近道/少年切近道.png'), ('BoyLaneFar','切远道/少年切远道.png'), ('BoySlide','滑铲/少年双脚滑铲.png')]:
    src = Path('C:/Users/chensiman/Downloads')/source
    sheet = Image.open(src).convert('RGBA')
    assert sheet.size == (2048,1536)
    target = ROOT/'Assets/Sprite/少年动画'/{'BoyLaneNear':'切近道','BoyLaneFar':'切远道','BoySlide':'滑铲'}[name]
    folder(target)
    # All poses in a sheet use a single factor; never stretch the crouched poses.
    reference = sheet.crop((0,0,512,512)).getchannel('A').point(lambda a: 255 if a>16 else 0).getbbox()
    scale = 396/(reference[3]-reference[1])
    refs, frames = [], []
    overview = Image.new('RGB',(1024,768),(90,111,125))
    draw = ImageDraw.Draw(overview)
    records = []
    for i in range(12):
        x,y = i%4*512,i//4*512
        frame = sheet.crop((x,y,x+512,y+512))
        box = frame.getchannel('A').point(lambda a: 255 if a>16 else 0).getbbox()
        assert box is not None
        cut = frame.crop(box)
        cut = cut.resize((round(cut.width*scale),round(cut.height*scale)),Image.Resampling.LANCZOS)
        image = Image.new('RGBA',(512,512))
        px,py = round(256+(box[0]-256)*scale),480-cut.height
        assert px >= 0 and px+cut.width <=512 and py>=0
        image.alpha_composite(cut,(px,py))
        path=target/f'{name}_{i+1:02}.png'
        image.save(path)
        g=guid(path)
        meta=re.sub(r'^guid: \w+',f'guid: {g}',base_meta,flags=re.M)
        meta=re.sub(r'    spriteID: \w+',f'    spriteID: {uuid.uuid4().hex}',meta)
        Path(str(path)+'.meta').write_text(meta,encoding='utf-8')
        refs.append(f'{{fileID: 21300000, guid: {g}, type: 3}}')
        overview.paste(image.resize((256,256)),(i%4*256,i//4*256),image.resize((256,256)))
        draw.text((i%4*256+8,i//4*256+8),str(i+1),fill='white')
        frames.append(image)
        records.append({'frame':i+1,'cell':[x,y,512,512],'source_alpha_bounds':box,'output_alpha_bounds':image.getbbox(),'guid':g})
    overview.save(OUT/f'{name}-overview.png')
    previews=[]
    for im in frames:
        bg=Image.new('RGB',(512,512),(90,111,125)); bg.paste(im,mask=im.getchannel('A'));previews.append(bg)
    previews[0].save(OUT/f'{name}-preview.gif',save_all=True,append_images=previews[1:],duration=60 if name=='BoySlide' else 50,loop=0)
    # Unit-duration clips are sampled by the runtime's normalized ActionProgress.
    curve='  m_PPtrCurves:\n  - serializedVersion: 2\n    curve:\n'+''.join(f'    - time: {i/12:.9f}\n      value: {r}\n' for i,r in enumerate(refs))+'    - time: 1\n      value: '+refs[-1]+'\n    attribute: m_Sprite\n    path: \n    classID: 212\n    script: {fileID: 0}\n    flags: 2\n'
    clip_name = {'BoyLaneNear':'切近道','BoyLaneFar':'切远道','BoySlide':'滑铲'}[name]
    clip=base_clip.replace('m_Name: 跳跃起跳','m_Name: '+clip_name)
    clip=re.sub(r'  m_PPtrCurves:.*?(?=  m_SampleRate:)',lambda m:curve,clip,flags=re.S)
    clip=clip.replace('m_StopTime: 0.08','m_StopTime: 1')
    clips.append(native(ROOT/f'Assets/Sprite/少年动画/动画片段/{clip_name}.anim',clip,7400000))
    manifest.append({'name':name,'source':str(src),'sha256':hashlib.sha256(src.read_bytes()).hexdigest(),'layout':[4,3],'scale':scale,'frames':records})

# Preserve all previous states, clips and identifiers, only add guarded action states.
text=backup.read_text(encoding='utf-8')
params=''
for name,kind in [('ActionPhase',3),('ActionProgress',1)]:
    params+=f'  - m_Name: {name}\n    m_Type: {kind}\n    m_DefaultFloat: 0\n    m_DefaultInt: 0\n    m_DefaultBool: 0\n    m_Controller: {{fileID: 9100000}}\n'
text=text.replace('  m_AnimatorLayers:',params+'  m_AnimatorLayers:')
guard='  - m_ConditionMode: 6\n    m_ConditionEvent: ActionPhase\n    m_EventTreshold: 0\n'
# Existing locomotion transitions cannot interrupt an action.
text=re.sub(r'(    m_EventTreshold: [^\n]+\n)(  m_DstStateMachine:)',lambda m:m[1]+guard+m[2],text)
children=''.join(f'  - serializedVersion: 1\n    m_State: {{fileID: {110200007+i}}}\n    m_Position: {{x: {260+i*250}, y: 440, z: 0}}\n' for i in range(3))
text=text.replace('  m_ChildStateMachines: []',children+'  m_ChildStateMachines: []')
text=text.replace('  m_AnyStateTransitions:\n','  m_AnyStateTransitions:\n'+''.join(f'  - {{fileID: {110100050+i}}}\n' for i in range(3)))
state_template=re.search(r'--- !u!1102 &110200000\n.*?(?=--- !u!)',text,re.S)[0]
transition_template=re.search(r'--- !u!1101 &110100000\n.*?(?=--- !u!)',text,re.S)[0]
for i,(name,motion) in enumerate(zip(['LaneNear','LaneFar','Slide'],clips)):
    sid,tid=110200007+i,110100050+i
    state=state_template.replace('&110200000','&'+str(sid)).replace('m_Name: Idle','m_Name: '+name)
    state=re.sub(r'  m_Transitions:.*?(?=  m_StateMachineBehaviours:)',lambda m:f'  m_Transitions:\n  - {{fileID: {110100060+i*2}}}\n  - {{fileID: {110100061+i*2}}}\n',state,flags=re.S)
    state=re.sub(r'guid: \w+',f'guid: {motion}',state)
    state=state.replace('m_TimeParameterActive: 0','m_TimeParameterActive: 1').replace('m_TimeParameter: \n','m_TimeParameter: ActionProgress\n')
    text+=state
    transition=transition_template.replace('&110100000','&'+str(tid)).replace('m_DstState: {fileID: 110200001}',f'm_DstState: {{fileID: {sid}}}')
    conditions=f'  m_Conditions:\n  - m_ConditionMode: 6\n    m_ConditionEvent: ActionPhase\n    m_EventTreshold: {i+1}\n'
    transition=re.sub(r'  m_Conditions:.*?(?=  m_DstStateMachine:)',lambda m:conditions,transition,flags=re.S)
    text+=transition
    for j in range(2):
        # Return to Idle/Run only when the action and the jump phase both finish.
        ret=transition_template.replace('&110100000','&'+str(110100060+i*2+j))
        if j==0:
            ret=ret.replace('m_ConditionMode: 1\n    m_ConditionEvent: IsRun','m_ConditionMode: 2\n    m_ConditionEvent: IsRun').replace('m_DstState: {fileID: 110200001}','m_DstState: {fileID: 110200000}')
        text+=ret
controller_path.write_text(text,encoding='utf-8')
(OUT/'slice-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
print('Prepared 36 transparent frames, 3 action clips and 3 guarded Animator states.')

from pathlib import Path
from PIL import Image
import uuid,re,json,shutil,hashlib
root=Path('.')
out=root/'outputs/boy-run-setup';out.mkdir(exist_ok=True)
paths=[root/'Assets/Prefabs/Player.prefab']+list((root/'Assets/Sprite/少年动画/跑步').glob('*.png.meta'))
for p in paths:
 backup=out/'backup'/p
 backup.parent.mkdir(parents=True,exist_ok=True)
 if not backup.exists():shutil.copy2(p,backup)
frame_paths=sorted((root/'Assets/Sprite/少年动画/跑步').glob('*.png'));assert len(frame_paths)==12
image_hashes={str(p):hashlib.sha256(p.read_bytes()).hexdigest() for p in frame_paths}
static=Image.open(root/'Assets/Sprite/少年动画/待机/少年小尺寸.png')
height=Image.open(frame_paths[0]).height
ppu=height/static.height*100
for p in frame_paths:
 m=p.with_suffix('.png.meta');s=m.read_text(encoding='utf-8')
 s=re.sub(r'^  spritePixelsToUnits: .*$',f'  spritePixelsToUnits: {ppu:.9f}',s,flags=re.M)
 s=re.sub(r'^  alignment: .*$','  alignment: 0',s,flags=re.M)
 s=re.sub(r'^  spritePivot: .*$','  spritePivot: {x: 0.5, y: 0.5}',s,flags=re.M)
 m.write_text(s,encoding='utf-8')
frame_guids=[re.search(r'^guid: (\w+)',p.with_suffix('.png.meta').read_text(),re.M)[1] for p in frame_paths]
def write_asset(path,text,fileid):
 path=root/path;assert not path.exists(),path
 path.write_text(text,encoding='utf-8');guid=uuid.uuid4().hex
 path.with_suffix(path.suffix+'.meta').write_text(f'fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: {fileid}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
 return guid
base=(root/'Assets/Animation/Run.anim').read_text(encoding='utf-8')
def clip(name,guids,duration):
 refs=[f'{{fileID: 21300000, guid: {g}, type: 3}}' for g in guids]
 curves='  m_PPtrCurves:\n  - serializedVersion: 2\n    curve:\n'+''.join(f'    - time: {i/12:.9f}\n      value: {r}\n' for i,r in enumerate(refs))+'    attribute: m_Sprite\n    path: \n    classID: 212\n    script: {fileID: 0}\n    flags: 2\n'
 s=re.sub(r'  m_PPtrCurves:.*?(?=  m_SampleRate:)',lambda m:curves,base,flags=re.S)
 s=re.sub(r'    pptrCurveMapping:.*?(?=  m_AnimationClipSettings:)',lambda m:'    pptrCurveMapping:\n'+''.join('    - '+r+'\n' for r in refs),s,flags=re.S)
 s=s.replace('  m_Name: Run','  m_Name: '+name)
 s=re.sub(r'    m_StopTime: .*',f'    m_StopTime: {duration}',s)
 return s
idle_guid=write_asset('Assets/Sprite/少年动画/动画片段/待机.anim',clip('待机',['f96275d55a12d864484e592917f30bc1'],1/12),7400000)
run_guid=write_asset('Assets/Sprite/少年动画/动画片段/跑步.anim',clip('跑步',frame_guids,1),7400000)
controller='''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!91 &9100000
AnimatorController:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: BoyLocomotion
  serializedVersion: 5
  m_AnimatorParameters:
  - m_Name: IsRun
    m_Type: 4
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  - m_Name: IsSlide
    m_Type: 4
    m_DefaultFloat: 0
    m_DefaultInt: 0
    m_DefaultBool: 0
    m_Controller: {fileID: 9100000}
  m_AnimatorLayers:
  - serializedVersion: 5
    m_Name: Base Layer
    m_StateMachine: {fileID: 110700000}
    m_Mask: {fileID: 0}
    m_Motions: []
    m_Behaviours: []
    m_BlendingMode: 0
    m_SyncedLayerIndex: -1
    m_DefaultWeight: 1
    m_IKPass: 0
    m_SyncedLayerAffectsTiming: 0
    m_Controller: {fileID: 9100000}
--- !u!1107 &110700000
AnimatorStateMachine:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_Name: Base Layer
  m_ChildStates:
  - serializedVersion: 1
    m_State: {fileID: 110200000}
    m_Position: {x: 260, y: 80, z: 0}
  - serializedVersion: 1
    m_State: {fileID: 110200001}
    m_Position: {x: 520, y: 80, z: 0}
  m_ChildStateMachines: []
  m_AnyStateTransitions: []
  m_EntryTransitions: []
  m_StateMachineTransitions: {}
  m_StateMachineBehaviours: []
  m_AnyStatePosition: {x: 50, y: 20, z: 0}
  m_EntryPosition: {x: 50, y: 110, z: 0}
  m_ExitPosition: {x: 800, y: 120, z: 0}
  m_ParentStateMachinePosition: {x: 800, y: 20, z: 0}
  m_DefaultState: {fileID: 110200000}
'''
for state_id,state_name,motion,transition in [(110200000,'Idle',idle_guid,110100000),(110200001,'Run',run_guid,110100001)]:
 controller+=f'''--- !u!1102 &{state_id}
AnimatorState:
  serializedVersion: 6
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {state_name}
  m_Speed: 1
  m_CycleOffset: 0
  m_Transitions:
  - {{fileID: {transition}}}
  m_StateMachineBehaviours: []
  m_Position: {{x: 50, y: 50, z: 0}}
  m_IKOnFeet: 0
  m_WriteDefaultValues: 1
  m_Mirror: 0
  m_SpeedParameterActive: 0
  m_MirrorParameterActive: 0
  m_CycleOffsetParameterActive: 0
  m_TimeParameterActive: 0
  m_Motion: {{fileID: 7400000, guid: {motion}, type: 2}}
  m_Tag: 
  m_SpeedParameter: 
  m_MirrorParameter: 
  m_CycleOffsetParameter: 
  m_TimeParameter: 
'''
for tid,condition,dest in [(110100000,1,110200001),(110100001,2,110200000)]:
 controller+=f'''--- !u!1101 &{tid}
AnimatorStateTransition:
  m_ObjectHideFlags: 1
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: 
  m_Conditions:
  - m_ConditionMode: {condition}
    m_ConditionEvent: IsRun
    m_EventTreshold: 0
  m_DstStateMachine: {{fileID: 0}}
  m_DstState: {{fileID: {dest}}}
  m_Solo: 0
  m_Mute: 0
  m_IsExit: 0
  serializedVersion: 3
  m_TransitionDuration: 0
  m_TransitionOffset: 0
  m_ExitTime: 0
  m_HasExitTime: 0
  m_HasFixedDuration: 1
  m_InterruptionSource: 0
  m_OrderedInterruption: 1
  m_CanTransitionToSelf: 0
'''
controller_guid=write_asset('Assets/Sprite/少年动画/动画控制器/Resources/JourneyArt/BoyLocomotion.controller',controller,9100000)
p=root/'Assets/Prefabs/Player.prefab';s=p.read_text(encoding='utf-8');needle='  defaultArtwork: {fileID: 21300000, guid: f96275d55a12d864484e592917f30bc1, type: 3}'
assert s.count(needle)==1
s=s.replace(needle,needle+f'\n  defaultArtworkAnimator: {{fileID: 9100000, guid: {controller_guid}, type: 2}}');p.write_text(s,encoding='utf-8')
for relative,digest in image_hashes.items():assert hashlib.sha256(Path(relative).read_bytes()).hexdigest()==digest
(out/'setup.json').write_text(json.dumps({'frames':len(frame_paths),'static_size':list(static.size),'frame_size':[283,451],'pixels_per_unit':ppu,'sprite_height_units':static.height/100,'fps':12,'duration':1,'controller_guid':controller_guid,'run_guid':run_guid,'idle_guid':idle_guid,'image_pixels_unchanged':True},indent=2),encoding='utf-8')
print('Created Idle/Run clips and controller, connected Player prefab; all 12 frames share static artwork height of 2.64 units, PPU',ppu)

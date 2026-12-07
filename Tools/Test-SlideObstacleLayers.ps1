$ErrorActionPreference='Stop'
$slideRoot=Split-Path -Parent $PSScriptRoot
$slideQA=Join-Path $slideRoot 'Logs/JourneyValidation/FabricTunnelLayersQA'
$slideOutput=Join-Path $slideRoot 'outputs/slide-obstacle-layers'
if(Test-Path -LiteralPath (Join-Path $slideQA 'Temp/UnityLockfile')){throw 'Isolated QA is open; preserve running project.'}
foreach($slideFolder in @('Assets/Editor','Packages','ProjectSettings')){New-Item -ItemType Directory -Force -Path (Join-Path $slideQA $slideFolder)|Out-Null}
$slideFiles=@('Assets/Script/Runtime/Presentation/JourneyPassageLayers.cs','Assets/Script/Runtime/Generation/JourneyLaneHazard.cs')
foreach($slideName in @('足球训练门_滑铲','乒乓球桌_滑铲')){
    foreach($slideLayer in @('底层','顶层')){$slideFiles+=('Assets/Art/Obstacles/Childhood/SchoolSet/'+$slideName+$slideLayer+'.png')}
}
foreach($slideName in @('TrainingGoal','PingPongTable')){
    foreach($slideLane in @('Near','Far')){$slideFiles+=('Assets/Prefabs/Obstacles/Childhood/SchoolSet/Slide/'+$slideName+'_'+$slideLane+'.prefab')}
}
foreach($slideFile in $slideFiles){
    $slideTarget=Join-Path $slideQA ('Assets/'+[IO.Path]::GetFileName($slideFile))
    Copy-Item -LiteralPath (Join-Path $slideRoot $slideFile) -Destination $slideTarget
    Copy-Item -LiteralPath (Join-Path $slideRoot ($slideFile+'.meta')) -Destination ($slideTarget+'.meta')
}
$slideActor=Get-ChildItem -LiteralPath (Join-Path $slideRoot 'Assets/Sprite/角色动画/童年动画/滑铲/普通形态') -Filter '*.png'|Sort-Object Name|Select-Object -Skip 5 -First 1
$slideActorPath=$slideActor.FullName
$slideActorOutput=Join-Path $slideOutput 'actor.png'
$env:JOURNEY_SLIDE_ACTOR_INPUT=$slideActorPath
$env:JOURNEY_SLIDE_ACTOR_OUTPUT=$slideActorOutput
& 'C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1201-1055-0_26.1201.1055.0_x64__3k8sg7r9htsxt/dependencies/python/python.exe' -c "import os;from PIL import Image;im=Image.open(os.environ['JOURNEY_SLIDE_ACTOR_INPUT']).convert('RGBA');im.crop(im.getchannel('A').getbbox()).save(os.environ['JOURNEY_SLIDE_ACTOR_OUTPUT'])"
if($LASTEXITCODE -ne 0){throw 'Actor preview preparation failed'}
Copy-Item -LiteralPath $slideActorOutput -Destination (Join-Path $slideQA 'Assets/SlideActor.png')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-SlideObstacleLayers.cs') -Destination (Join-Path $slideQA 'Assets/Editor/SlideObstacleLayersValidation.cs')
@'
using UnityEngine;
public class PlayerController : MonoBehaviour {
    public static PlayerController Instance;
    public int LaneIndex;
    public void HitHazard() { }
}
public class LifeJourneySession : MonoBehaviour {
    public static LifeJourneySession Instance;
    public bool IsPlaying;
}
'@ | Set-Content -LiteralPath (Join-Path $slideQA 'Assets/TestApiStubs.cs') -Encoding utf8
'{"dependencies":{"com.unity.modules.physics2d":"1.0.0"}}'|Set-Content -LiteralPath (Join-Path $slideQA 'Packages/manifest.json') -Encoding utf8
foreach($slideSetting in @('TagManager.asset','ProjectVersion.txt')){Copy-Item -LiteralPath (Join-Path $slideRoot ('ProjectSettings/'+$slideSetting)) -Destination (Join-Path $slideQA ('ProjectSettings/'+$slideSetting))}
$env:JOURNEY_SLIDE_LAYERS_OUTPUT=$slideOutput
$slideArgs=@('-batchmode','-quit','-job-worker-count','2','-projectPath',('"'+$slideQA+'"'),'-executeMethod','SlideObstacleLayersValidation.Run','-logFile',('"'+(Join-Path $slideOutput 'unity-validation.log')+'"'))
$slideProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $slideArgs -WindowStyle Hidden -PassThru
$slideProcess.Id|Set-Content -LiteralPath (Join-Path $slideOutput 'unity.pid')
"Isolated slide-layer QA started: $($slideProcess.Id)"

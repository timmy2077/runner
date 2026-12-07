$ErrorActionPreference = 'Stop'
$tunnelRoot = Split-Path -Parent $PSScriptRoot
$tunnelQa = [IO.Path]::GetFullPath((Join-Path $tunnelRoot 'Logs/JourneyValidation/FabricTunnelLayersQA'))
$tunnelBoundary = [IO.Path]::GetFullPath((Join-Path $tunnelRoot 'Logs/JourneyValidation')).TrimEnd('\')+'\'
if (!$tunnelQa.StartsWith($tunnelBoundary,[StringComparison]::OrdinalIgnoreCase)) { throw 'QA outside validation boundary' }
if (Test-Path -LiteralPath (Join-Path $tunnelQa 'Temp/UnityLockfile')) { throw 'QA project already open' }
$env:JOURNEY_TUNNEL_OUTPUT = Join-Path $tunnelRoot 'outputs/fabric-tunnel-layers'
foreach($directory in @('Assets/Editor','Packages','ProjectSettings')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $tunnelQa $directory) | Out-Null
}
foreach($source in @('Assets/Script/Runtime/Presentation/JourneyPassageLayers.cs','Assets/Script/Runtime/Generation/JourneyLaneHazard.cs',
    'Assets/Art/Obstacles/Infancy/FabricTunnelBack.png','Assets/Art/Obstacles/Infancy/FabricTunnelFront.png',
    'Assets/Prefabs/Obstacles/Infancy/CrawlPassages/FabricTunnel_Near.prefab','Assets/Prefabs/Obstacles/Infancy/CrawlPassages/FabricTunnel_Far.prefab')) {
    $dest = Join-Path $tunnelQa ('Assets/'+[IO.Path]::GetFileName($source))
    Copy-Item -LiteralPath (Join-Path $tunnelRoot $source) -Destination $dest
    Copy-Item -LiteralPath (Join-Path $tunnelRoot ($source+'.meta')) -Destination ($dest+'.meta')
}
$tunnelActor = Get-ChildItem -LiteralPath (Join-Path $tunnelRoot 'Assets/Sprite/角色动画/婴儿动画/爬行/普通形态') -Filter '*.png' | Sort-Object Name | Select-Object -First 1
Copy-Item -LiteralPath $tunnelActor.FullName -Destination (Join-Path $tunnelQa 'Assets/Actor.png')
Copy-Item -LiteralPath ($tunnelActor.FullName+'.meta') -Destination (Join-Path $tunnelQa 'Assets/Actor.png.meta')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-FabricTunnelLayers.cs') -Destination (Join-Path $tunnelQa 'Assets/Editor/FabricTunnelLayersValidation.cs')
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
'@ | Set-Content -LiteralPath (Join-Path $tunnelQa 'Assets/TestApiStubs.cs') -Encoding utf8
'{"dependencies":{"com.unity.modules.physics2d":"1.0.0"}}' | Set-Content -LiteralPath (Join-Path $tunnelQa 'Packages/manifest.json') -Encoding utf8
foreach($settings in @('TagManager.asset','ProjectVersion.txt')) {
    Copy-Item -LiteralPath (Join-Path $tunnelRoot ('ProjectSettings/'+$settings)) -Destination (Join-Path $tunnelQa ('ProjectSettings/'+$settings))
}
$tunnelArgs=@('-batchmode','-quit','-job-worker-count','2','-projectPath',('"'+$tunnelQa+'"'),
    '-executeMethod','FabricTunnelLayersValidation.Run','-logFile',('"'+(Join-Path $env:JOURNEY_TUNNEL_OUTPUT 'unity-validation.log')+'"'))
$tunnelProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $tunnelArgs -WindowStyle Hidden -PassThru
$tunnelProcess.Id | Set-Content -LiteralPath (Join-Path $env:JOURNEY_TUNNEL_OUTPUT 'unity.pid')
Write-Output "Isolated tunnel layer QA started: $($tunnelProcess.Id)"

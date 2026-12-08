$ErrorActionPreference='Stop'
$skillRoot=Split-Path -Parent $PSScriptRoot
$skillQa=Join-Path $skillRoot 'Logs/JourneyValidation/AudioIntegrationQA'
if(Test-Path -LiteralPath (Join-Path $skillQa 'Temp/UnityLockfile')){
    try { $skillLock=[IO.File]::Open((Join-Path $skillQa 'Temp/UnityLockfile'),'Open','ReadWrite','None'); $skillLock.Dispose() }
    catch { throw 'QA is open; preserve running project.' }
}
$skillOutput=Join-Path $skillRoot 'outputs/route-skill-button'
New-Item -ItemType Directory -Path $skillOutput -Force | Out-Null
foreach($relative in @('Assets/Script','Assets/Resources/JourneyUI/MobileControls','Assets/Resources/JourneyUI/CardDeck','Assets/Prefabs/UI/CharacterFlashcards')){
    & robocopy (Join-Path $skillRoot $relative) (Join-Path $skillQa $relative) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $relative"}
}
Copy-Item -LiteralPath (Join-Path $skillRoot 'Assets/Prefabs/UI/GameHUD.prefab') -Destination (Join-Path $skillQa 'Assets/Prefabs/UI/GameHUD.prefab')
foreach($relative in @('Assets/Resources/JourneyRouteSettings.asset','Assets/Resources/JourneyRouteSettings.asset.meta','Assets/Prefabs/UI/CardSlot.prefab','Assets/Prefabs/UI/CardSlot.prefab.meta')){
    Copy-Item -LiteralPath (Join-Path $skillRoot $relative) -Destination (Join-Path $skillQa $relative)
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-StageSkillButton.cs') -Destination (Join-Path $skillQa 'Assets/Editor/StageSkillButtonValidation.cs')
if(Test-Path -LiteralPath (Join-Path $skillOutput 'validation.txt')){Remove-Item -LiteralPath (Join-Path $skillOutput 'validation.txt')}
$env:JOURNEY_SKILL_OUTPUT=$skillOutput
$skillArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$skillQa+'"'),'-executeMethod','StageSkillButtonValidation.Run','-logFile',('"'+(Join-Path $skillOutput 'unity-validation.log')+'"'))
$skillProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $skillArgs -WindowStyle Hidden -PassThru
$skillProcess.Id | Set-Content -LiteralPath (Join-Path $skillOutput 'unity.pid')
"Skill button QA started: $($skillProcess.Id)"

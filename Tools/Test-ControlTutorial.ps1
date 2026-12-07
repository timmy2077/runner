$ErrorActionPreference = 'Stop'
$tutorialRoot = Split-Path -Parent $PSScriptRoot
$tutorialQa = [IO.Path]::GetFullPath((Join-Path $tutorialRoot 'Logs/JourneyValidation/AudioIntegrationQA'))
$tutorialBoundary = [IO.Path]::GetFullPath((Join-Path $tutorialRoot 'Logs/JourneyValidation')).TrimEnd('\')+'\'
if (!$tutorialQa.StartsWith($tutorialBoundary,[StringComparison]::OrdinalIgnoreCase)) { throw 'QA outside validation directory' }
if (Test-Path -LiteralPath (Join-Path $tutorialQa 'Temp/UnityLockfile')) { throw 'QA project already open' }
$tutorialOutput=Join-Path $tutorialRoot 'outputs/control-tutorial'
New-Item -ItemType Directory -Force -Path $tutorialOutput | Out-Null
# Reuse the closed, cached audio QA project. Never mirror over the user's active QA.
& robocopy (Join-Path $tutorialRoot 'Assets/Script') (Join-Path $tutorialQa 'Assets/Script') /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Runtime source copy failed' }
foreach($relative in @('Assets/Prefabs/UI/GameHUD.prefab','Assets/Prefabs/UI/GameHUD.prefab.meta',
    'Assets/Resources/JourneyUI/MobileControls/ArrowWhiteTransparent.png','Assets/Resources/JourneyUI/MobileControls/ArrowWhiteTransparent.png.meta')) {
    Copy-Item -LiteralPath (Join-Path $tutorialRoot $relative) -Destination (Join-Path $tutorialQa $relative)
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-ControlTutorial.cs') -Destination (Join-Path $tutorialQa 'Assets/Editor/ControlTutorialValidation.cs')
$env:JOURNEY_TUTORIAL_OUTPUT=$tutorialOutput
$tutorialArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$tutorialQa+'"'),'-executeMethod','ControlTutorialValidation.Run',
    '-logFile',('"'+(Join-Path $tutorialOutput 'unity-validation.log')+'"'))
$tutorialProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $tutorialArgs -WindowStyle Hidden -PassThru
$tutorialProcess.Id | Set-Content -LiteralPath (Join-Path $tutorialOutput 'unity.pid')
"Control tutorial integration QA started: $($tutorialProcess.Id)"

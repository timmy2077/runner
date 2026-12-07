$ErrorActionPreference='Stop'
$cardRoot=Split-Path -Parent $PSScriptRoot
$cardQa=Join-Path $cardRoot 'Logs/JourneyValidation/AudioIntegrationQA'
if(Test-Path -LiteralPath (Join-Path $cardQa 'Temp/UnityLockfile')){
    # Failed compilation can leave an unlocked lock file; an active editor holds it exclusively.
    $cardLock=[IO.File]::Open((Join-Path $cardQa 'Temp/UnityLockfile'),'Open','ReadWrite','None')
    $cardLock.Dispose()
}
$cardOutput=Join-Path $cardRoot 'outputs/character-flashcard-integration'
New-Item -ItemType Directory -Force -Path $cardOutput | Out-Null
if(Test-Path -LiteralPath (Join-Path $cardOutput 'validation.txt')){Remove-Item -LiteralPath (Join-Path $cardOutput 'validation.txt')}
foreach($relative in @('Assets/Script','Assets/Resources/JourneyUI','Assets/Prefabs/UI')){
    & robocopy (Join-Path $cardRoot $relative) (Join-Path $cardQa $relative) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $relative"}
}
foreach($relative in @('Assets/Resources/JourneyRouteSettings.asset','Assets/Resources/JourneyRouteSettings.asset.meta','Assets/Resources/JourneyCardSkinCatalog.asset','Assets/Resources/JourneyUIPrefabs.asset')){
    Copy-Item -LiteralPath (Join-Path $cardRoot $relative) -Destination (Join-Path $cardQa $relative)
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-CharacterFlashcardIntegration.cs') -Destination (Join-Path $cardQa 'Assets/Editor/CharacterFlashcardIntegrationValidation.cs')
$env:JOURNEY_CHARACTER_INTEGRATION_OUTPUT=$cardOutput
$cardArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$cardQa+'"'),'-executeMethod','CharacterFlashcardIntegrationValidation.Run','-logFile',('"'+(Join-Path $cardOutput 'unity-validation.log')+'"'))
$cardProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $cardArgs -WindowStyle Hidden -PassThru
$cardProcess.Id | Set-Content -LiteralPath (Join-Path $cardOutput 'unity.pid')
"Character card integration QA started: $($cardProcess.Id)"

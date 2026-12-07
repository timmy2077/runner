$ErrorActionPreference='Stop'
$cornerRoot=Split-Path -Parent $PSScriptRoot
$cornerQa=Join-Path $cornerRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$cornerOut=Join-Path $cornerRoot 'outputs/boss-health-corners'
$cornerLock=Join-Path $cornerQa 'Temp/UnityLockfile'
if(Test-Path $cornerLock){$cornerHandle=[IO.File]::Open($cornerLock,'Open','ReadWrite','None');$cornerHandle.Dispose()}
$cornerPrepared=Join-Path $cornerOut 'Prepared'
$cornerRecord=Get-Content (Join-Path $cornerOut 'prepared.json') -Raw | ConvertFrom-Json
foreach($cornerFolder in @('Assets/Script','Assets/Prefabs/UI','Assets/Resources')){
    & robocopy (Join-Path $cornerRoot $cornerFolder) (Join-Path $cornerQa $cornerFolder) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw 'QA copy failed'}
}
foreach($cornerAsset in $cornerRecord.assets){
    Copy-Item -LiteralPath (Join-Path $cornerPrepared $cornerAsset) -Destination (Join-Path $cornerQa $cornerAsset)
}
Copy-Item -LiteralPath (Join-Path $cornerPrepared 'Main/Assets/Prefabs/UI/GameHUD.prefab') -Destination (Join-Path $cornerQa 'Assets/Prefabs/UI/GameHUD.prefab')
$cornerCases=Join-Path $cornerQa 'Assets/CornerValidation'
New-Item -ItemType Directory -Force -Path $cornerCases | Out-Null
Copy-Item -LiteralPath (Join-Path $cornerPrepared 'StageMapCleanupQA/Assets/Prefabs/UI/GameHUD.prefab') -Destination (Join-Path $cornerCases 'QAHUD.prefab')
Copy-Item -LiteralPath (Join-Path $cornerOut 'backup/Main/Assets/Prefabs/UI/GameHUD.prefab') -Destination (Join-Path $cornerCases 'MainBefore.prefab')
Copy-Item -LiteralPath (Join-Path $cornerOut 'backup/StageMapCleanupQA/Assets/Prefabs/UI/GameHUD.prefab') -Destination (Join-Path $cornerCases 'QABefore.prefab')
$cornerBefore=Join-Path $cornerCases 'QABefore.prefab'
[IO.File]::WriteAllText($cornerBefore,[IO.File]::ReadAllText($cornerBefore).Replace("`r`r`n","`r`n"),(New-Object Text.UTF8Encoding $false))
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Test-BossHealthCorners.cs') -Destination (Join-Path $cornerQa 'Assets/Editor/BossHealthCornersValidation.cs')
$env:JOURNEY_HEALTH_CORNERS_OUTPUT=$cornerOut
$cornerArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$cornerQa+'"'),'-executeMethod','BossHealthCornersValidation.Run','-logFile',('"'+(Join-Path $cornerOut 'unity-validation.log')+'"'))
$cornerProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $cornerArgs -WindowStyle Hidden -PassThru
"Boss health corner validation started: $($cornerProcess.Id)"

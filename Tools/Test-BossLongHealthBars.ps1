$ErrorActionPreference='Stop'
$healthRoot=Split-Path -Parent $PSScriptRoot
$healthQa=Join-Path $healthRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$healthOut=Join-Path $healthRoot 'outputs/boss-long-health-bars'
if(Test-Path (Join-Path $healthQa 'Temp/UnityLockfile')){$healthLock=[IO.File]::Open((Join-Path $healthQa 'Temp/UnityLockfile'),'Open','ReadWrite','None');$healthLock.Dispose()}
foreach($healthFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $healthTarget=[IO.Path]::GetFullPath((Join-Path $healthQa $healthFolder))
    if(-not $healthTarget.StartsWith(([IO.Path]::GetFullPath($healthQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project'}
    & robocopy (Join-Path $healthRoot $healthFolder) $healthTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Mirror failed: $healthFolder"}
}
Copy-Item -LiteralPath (Join-Path $healthOut 'Prepared/Assets/Prefabs/UI/GameHUD.prefab') -Destination (Join-Path $healthQa 'Assets/Prefabs/UI/GameHUD.prefab')
foreach($healthFile in @('BossHealthRed.png','BossHealthRed.png.meta','BossHealthOrange.png','BossHealthOrange.png.meta','BossHealthYellow.png','BossHealthYellow.png.meta')){
    Copy-Item -LiteralPath (Join-Path $healthOut ('Prepared/Assets/Resources/JourneyUI/LevelHUD/'+$healthFile)) -Destination (Join-Path $healthQa ('Assets/Resources/JourneyUI/LevelHUD/'+$healthFile))
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Test-BossLongHealthBars.cs') -Destination (Join-Path $healthQa 'Assets/Editor/HUDHealthBarValidation.cs')
$healthArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$healthQa+'"'),'-executeMethod','BossLongHealthBarValidation.Run','-healthBarsOutput',('"'+$healthOut+'"'),'-logFile',('"'+(Join-Path $healthOut 'unity-validation.log')+'"'))
$healthProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $healthArgs -WindowStyle Hidden -PassThru
Write-Output "HUD health isolated test started: PID $($healthProcess.Id)"

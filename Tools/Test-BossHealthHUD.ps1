$ErrorActionPreference='Stop'
$bossHudRoot=Split-Path -Parent $PSScriptRoot
$bossHudQa=Join-Path $bossHudRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$bossHudOutput=Join-Path $bossHudRoot 'outputs/boss-health-hud'
if(Test-Path -LiteralPath (Join-Path $bossHudQa 'Temp/UnityLockfile')){throw 'QA project appears open; preserve running project.'}
New-Item -ItemType Directory -Path $bossHudOutput -Force | Out-Null
$bossHudPrefab=Join-Path $bossHudRoot 'Assets/Prefabs/UI/GameHUD.prefab'
if(Test-Path -LiteralPath (Join-Path $bossHudOutput 'source-sha256.txt')){
    if((Get-Content -LiteralPath (Join-Path $bossHudOutput 'source-sha256.txt') -Raw).Trim() -ne (Get-FileHash -LiteralPath $bossHudPrefab -Algorithm SHA256).Hash){throw 'Source HUD changed since QA baseline; preserve user edits.'}
}else{
    (Get-FileHash -LiteralPath $bossHudPrefab -Algorithm SHA256).Hash | Set-Content -LiteralPath (Join-Path $bossHudOutput 'source-sha256.txt')
    Copy-Item -LiteralPath $bossHudPrefab -Destination (Join-Path $bossHudOutput 'GameHUD-before.prefab')
}
foreach($bossHudFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $bossHudTarget=[IO.Path]::GetFullPath((Join-Path $bossHudQa $bossHudFolder))
    if(-not $bossHudTarget.StartsWith(([IO.Path]::GetFullPath($bossHudQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project.'}
    & robocopy (Join-Path $bossHudRoot $bossHudFolder) $bossHudTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $bossHudFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-BossHealthHUD.cs') -Destination (Join-Path $bossHudQa 'Assets/Editor/BossHealthHUDValidation.cs')
$bossHudArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$bossHudQa+'"'),'-executeMethod','BossHealthHUDValidation.Run','-bossHUDOutput',('"'+$bossHudOutput+'"'),'-logFile',('"'+(Join-Path $bossHudOutput 'unity-validation.log')+'"'))
$bossHudProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $bossHudArgs -WindowStyle Hidden -PassThru
Write-Output "Boss health HUD QA PID $($bossHudProcess.Id)."
$bossHudDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $bossHudProcess.HasExited){
    if([DateTime]::UtcNow -gt $bossHudDeadline){Stop-Process -Id $bossHudProcess.Id;throw 'Boss HUD QA timeout; inspect log.'}
    Start-Sleep -Seconds 2
    $bossHudProcess.Refresh()
}
if($bossHudProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $bossHudOutput 'validation.txt') -Pattern '^BOSS HEALTH HUD PASSED' -Quiet)){throw 'Boss HUD QA failed; inspect validation.txt and unity-validation.log.'}
Get-Content -LiteralPath (Join-Path $bossHudOutput 'validation.txt')

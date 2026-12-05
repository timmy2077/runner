$ErrorActionPreference='Stop'
$overlayRoot=Split-Path -Parent $PSScriptRoot
$overlayQa=Join-Path $overlayRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$overlayOutput=Join-Path $overlayRoot 'outputs/settings-overlay'
New-Item -ItemType Directory -Path $overlayQa,$overlayOutput -Force | Out-Null
$overlayPrefab=Join-Path $overlayRoot 'Assets/Prefabs/UI/MainMenu.prefab'
$overlayHash=(Get-FileHash -LiteralPath $overlayPrefab).Hash
foreach($overlayFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $overlayTarget=[IO.Path]::GetFullPath((Join-Path $overlayQa $overlayFolder))
    if(-not $overlayTarget.StartsWith(([IO.Path]::GetFullPath($overlayQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside intended workspace.'}
    & robocopy (Join-Path $overlayRoot $overlayFolder) $overlayTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA copy failed: $overlayFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-SettingsOverlay.cs') -Destination (Join-Path $overlayQa 'Assets/Editor/SettingsOverlayValidation.cs')
$overlayLog=Join-Path $overlayOutput 'unity-validation.log'
$overlayArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$overlayQa+'"'),'-executeMethod','SettingsOverlayValidation.Run','-overlayOutput',('"'+$overlayOutput+'"'),'-logFile',('"'+$overlayLog+'"'))
$overlayProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $overlayArgs -WindowStyle Hidden -PassThru
Write-Output "Settings overlay isolated validation started (PID $($overlayProcess.Id))."
$overlayDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $overlayProcess.HasExited){
    if([DateTime]::UtcNow -gt $overlayDeadline){Stop-Process -Id $overlayProcess.Id;throw "Settings overlay QA timeout: $overlayLog"}
    Start-Sleep -Seconds 2;$overlayProcess.Refresh()
}
if($overlayProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $overlayLog -Pattern '^SETTINGS OVERLAY VALIDATION PASSED' -Quiet)){throw "Settings overlay QA failed: $overlayLog"}
if((Get-FileHash -LiteralPath $overlayPrefab).Hash -ne $overlayHash){throw 'MainMenu changed during validation.'}
Get-Content -LiteralPath (Join-Path $overlayOutput 'validation.txt')

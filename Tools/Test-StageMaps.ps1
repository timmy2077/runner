$ErrorActionPreference = 'Stop'
$mapRoot = Split-Path -Parent $PSScriptRoot
$mapQa = Join-Path $mapRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$mapOutput = Join-Path $mapRoot 'outputs/stage-map-installation'
New-Item -ItemType Directory -Path $mapQa,$mapOutput -Force | Out-Null
foreach ($folder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $target = [IO.Path]::GetFullPath((Join-Path $mapQa $folder))
    if (-not $target.StartsWith(([IO.Path]::GetFullPath($mapQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside workspace.' }
    & robocopy (Join-Path $mapRoot $folder) $target /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $folder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-StageMaps.cs') -Destination (Join-Path $mapQa 'Assets/Editor/StageMapValidation.cs')
$mapLog = Join-Path $mapOutput 'unity-runtime.log'
$mapArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$mapQa+'"'),'-executeMethod','StageMapValidation.Run','-stageMapOutput',('"'+$mapOutput+'"'),'-logFile',('"'+$mapLog+'"'))
$mapProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $mapArgs -WindowStyle Hidden -PassThru
Write-Output "Stage map runtime verification started (PID $($mapProcess.Id))."
$mapDeadline = [DateTime]::UtcNow.AddMinutes(5)
while (-not $mapProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $mapDeadline) { Stop-Process -Id $mapProcess.Id; throw "Stage map runtime timeout: $mapLog" }
    Start-Sleep -Seconds 2
    $mapProcess.Refresh()
}
if ($mapProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $mapLog -Pattern '^STAGE MAP RUNTIME PASSED' -Quiet)) { throw "Stage map runtime failed: $mapLog" }
Get-Content -LiteralPath (Join-Path $mapOutput 'runtime-validation.txt')

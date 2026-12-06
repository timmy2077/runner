$ErrorActionPreference = 'Stop'
$cleanupRoot = Split-Path -Parent $PSScriptRoot
$cleanupQa = Join-Path $cleanupRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$cleanupOutput = Join-Path $cleanupRoot 'outputs/stage-map-cleanup'
if (Test-Path -LiteralPath (Join-Path $cleanupOutput 'applied.json')) { throw 'Already installed; preserve current manual edits.' }
New-Item -ItemType Directory -Path $cleanupQa,$cleanupOutput -Force | Out-Null
foreach ($cleanupFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $cleanupTarget = [IO.Path]::GetFullPath((Join-Path $cleanupQa $cleanupFolder))
    if (-not $cleanupTarget.StartsWith(([IO.Path]::GetFullPath($cleanupQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside workspace.' }
    & robocopy (Join-Path $cleanupRoot $cleanupFolder) $cleanupTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $cleanupFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Consolidate-StageMaps.cs') -Destination (Join-Path $cleanupQa 'Assets/Editor/StageMapConsolidation.cs')
$cleanupLog = Join-Path $cleanupOutput 'unity-migration.log'
$cleanupArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$cleanupQa+'"'),'-executeMethod','StageMapConsolidation.Run','-stageMapOutput',('"'+$cleanupOutput+'"'),'-logFile',('"'+$cleanupLog+'"'))
$cleanupProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $cleanupArgs -WindowStyle Hidden -PassThru
Write-Output "Stage map consolidation in isolated checkout (PID $($cleanupProcess.Id))."
$cleanupDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $cleanupProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $cleanupDeadline) { Stop-Process -Id $cleanupProcess.Id; throw 'Migration timeout.' }
    Start-Sleep -Seconds 2
    $cleanupProcess.Refresh()
}
if ($cleanupProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $cleanupLog -Pattern '^STAGE MAP CONSOLIDATION PASSED' -Quiet)) { throw "Migration failed: $cleanupLog" }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-StageMaps.cs') -Destination (Join-Path $cleanupQa 'Assets/Editor/StageMapValidation.cs')
$cleanupLog = Join-Path $cleanupOutput 'unity-runtime.log'
$cleanupArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$cleanupQa+'"'),'-executeMethod','StageMapValidation.Run','-requireIndependentStageMaps','-stageMapOutput',('"'+$cleanupOutput+'"'),'-logFile',('"'+$cleanupLog+'"'))
$cleanupProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $cleanupArgs -WindowStyle Hidden -PassThru
Write-Output "Testing six consolidated stages (PID $($cleanupProcess.Id))."
$cleanupDeadline = [DateTime]::UtcNow.AddMinutes(6)
while (-not $cleanupProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $cleanupDeadline) { Stop-Process -Id $cleanupProcess.Id; throw 'Runtime check timeout.' }
    Start-Sleep -Seconds 2
    $cleanupProcess.Refresh()
}
if ($cleanupProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $cleanupLog -Pattern '^STAGE MAP RUNTIME PASSED' -Quiet)) { throw "Runtime check failed: $cleanupLog" }
Get-Content -LiteralPath (Join-Path $cleanupOutput 'runtime-validation.txt')

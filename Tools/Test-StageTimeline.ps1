$ErrorActionPreference = 'Stop'
$timelineRoot = Split-Path -Parent $PSScriptRoot
$timelineQa = Join-Path $timelineRoot 'Logs/JourneyValidation/CollectionSleevesQA'
$timelineOutput = Join-Path $timelineRoot 'outputs/stage-timeline-items'
New-Item -ItemType Directory -Path $timelineQa,$timelineOutput -Force | Out-Null
$timelineSources = @('Assets/Prefabs/UI/PausePanel.prefab','Assets/Prefabs/UI/StageTransition.prefab','Assets/Script/Runtime/UI/JourneyStageProgressView.cs')
$timelineHashes = @{}
foreach ($timelineSource in $timelineSources) { $timelineHashes[$timelineSource] = (Get-FileHash -LiteralPath (Join-Path $timelineRoot $timelineSource)).Hash }
foreach ($timelineFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $timelineTarget = [IO.Path]::GetFullPath((Join-Path $timelineQa $timelineFolder))
    if (-not $timelineTarget.StartsWith(([IO.Path]::GetFullPath($timelineQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside intended folder.' }
    & robocopy (Join-Path $timelineRoot $timelineFolder) $timelineTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $timelineFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-StageTimeline.cs') -Destination (Join-Path $timelineQa 'Assets/Editor/StageTimelineValidation.cs')
$timelineLog = Join-Path $timelineOutput 'unity-validation.log'
$timelineArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$timelineQa+'"'),'-executeMethod','StageTimelineValidation.Run','-timelineOutput',('"'+$timelineOutput+'"'),'-logFile',('"'+$timelineLog+'"'))
$timelineProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $timelineArgs -WindowStyle Hidden -PassThru
Write-Output "Stage timeline isolated validation started (PID $($timelineProcess.Id))."
$timelineDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $timelineProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $timelineDeadline) { Stop-Process -Id $timelineProcess.Id; throw "Stage timeline QA timeout: $timelineLog" }
    Start-Sleep -Seconds 2
    $timelineProcess.Refresh()
}
if ($timelineProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $timelineLog -Pattern '^STAGE TIMELINE VALIDATION PASSED' -Quiet)) { throw "Stage timeline QA failed: $timelineLog" }
foreach ($timelineSource in $timelineSources) {
    if ((Get-FileHash -LiteralPath (Join-Path $timelineRoot $timelineSource)).Hash -ne $timelineHashes[$timelineSource]) { throw "Source changed during QA: $timelineSource" }
}
Get-Content -LiteralPath (Join-Path $timelineOutput 'validation.txt')

$ErrorActionPreference = 'Stop'
$actionRoot = Split-Path -Parent $PSScriptRoot
$actionQa = Join-Path $actionRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$actionOutput = Join-Path $actionRoot 'outputs/childhood-action-obstacles'
$actionLock = Join-Path $actionQa 'Temp/UnityLockfile'
if (Test-Path -LiteralPath $actionLock) { throw 'QA project appears open; do not overwrite a running project.' }
foreach ($actionFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $actionTarget = [IO.Path]::GetFullPath((Join-Path $actionQa $actionFolder))
    if (-not $actionTarget.StartsWith(([IO.Path]::GetFullPath($actionQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA mirror outside intended folder.' }
    & robocopy (Join-Path $actionRoot $actionFolder) $actionTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA mirror failed: $actionFolder" }
}
$actionPlan = Get-Content -LiteralPath (Join-Path $actionOutput 'plan.json') -Raw | ConvertFrom-Json
$actionArt = Join-Path $actionQa $actionPlan.artFolder
New-Item -ItemType Directory -Path $actionArt -Force | Out-Null
Copy-Item -Path (Join-Path $actionOutput 'Prepared/*') -Destination $actionArt
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-ChildhoodActionObstacles.cs') -Destination (Join-Path $actionQa 'Assets/Editor/ChildhoodActionObstaclesWorkshop.cs')
$actionArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$actionQa+'"'),'-executeMethod','ChildhoodActionObstaclesWorkshop.Run','-actionOutput',('"'+$actionOutput+'"'),'-logFile',('"'+(Join-Path $actionOutput 'unity-validation.log')+'"'))
$actionProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $actionArgs -WindowStyle Hidden -PassThru
Write-Output "Isolated action obstacle authoring and runtime QA started: PID $($actionProcess.Id)."
$actionDeadline = [DateTime]::UtcNow.AddMinutes(9)
while (-not $actionProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $actionDeadline) { Stop-Process -Id $actionProcess.Id; throw 'QA exceeded nine minutes; inspect unity-validation.log.' }
    Start-Sleep -Seconds 2
    $actionProcess.Refresh()
}
if ($actionProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath (Join-Path $actionOutput 'validation.txt') -Pattern '^CHILDHOOD ACTION OBSTACLES PASSED' -Quiet)) { throw 'Action obstacle QA failed; inspect validation.txt and unity-validation.log.' }
Get-Content -LiteralPath (Join-Path $actionOutput 'validation.txt')
# Deliberate installation follows screenshot review via Prepare-ChildhoodActionObstacles.py --install.

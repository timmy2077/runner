param([switch]$PreviewOnly)
$ErrorActionPreference = 'Stop'
$loadingRoot = Split-Path -Parent $PSScriptRoot
$loadingQa = Join-Path $loadingRoot 'Logs/JourneyValidation/DeathReferenceQA'
$loadingOutput = Join-Path $loadingRoot 'outputs/loading-ui'
$loadingPrefab = 'Assets/Prefabs/UI/LoadingPanel.prefab'
New-Item -ItemType Directory -Path $loadingQa,$loadingOutput -Force | Out-Null
$loadingHash = (Get-FileHash -LiteralPath (Join-Path $loadingRoot $loadingPrefab)).Hash
$loadingBackup = Join-Path $loadingOutput 'LoadingPanel.before.prefab'
if (-not (Test-Path -LiteralPath $loadingBackup)) { Copy-Item -LiteralPath (Join-Path $loadingRoot $loadingPrefab) -Destination $loadingBackup }
foreach ($loadingFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $loadingDestination = [IO.Path]::GetFullPath((Join-Path $loadingQa $loadingFolder))
    if (-not $loadingDestination.StartsWith(([IO.Path]::GetFullPath($loadingQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA path outside workspace.' }
    & robocopy (Join-Path $loadingRoot $loadingFolder) $loadingDestination /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $loadingFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-LoadingReferenceUI.cs') -Destination (Join-Path $loadingQa 'Assets/Editor/LoadingReferenceAuthoring.cs')
$loadingLog = Join-Path $loadingOutput 'unity-authoring.log'
$loadingArgs = @('-batchmode','-projectPath',('"'+$loadingQa+'"'),'-executeMethod','LoadingReferenceAuthoring.Run','-loadingOutput',('"'+$loadingOutput+'"'),'-logFile',('"'+$loadingLog+'"'))
if ($PreviewOnly) { $loadingArgs += '-previewOnly' }
$loadingProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $loadingArgs -WindowStyle Hidden -PassThru
Write-Output "Loading prefab authoring started (PID $($loadingProcess.Id))."
$loadingDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $loadingProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $loadingDeadline) { Stop-Process -Id $loadingProcess.Id; throw "Loading authoring timed out: $loadingLog" }
    Start-Sleep -Seconds 2
    $loadingProcess.Refresh()
}
if ($loadingProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $loadingLog -Pattern 'LOADING REFERENCE UI PASSED' -Quiet)) { throw "Loading authoring failed: $loadingLog" }
if ((Get-FileHash -LiteralPath (Join-Path $loadingRoot $loadingPrefab)).Hash -ne $loadingHash) { throw 'LoadingPanel changed during authoring; preserve newer edits and rerun.' }
if (-not $PreviewOnly) { Copy-Item -LiteralPath (Join-Path $loadingQa $loadingPrefab) -Destination (Join-Path $loadingRoot $loadingPrefab) }
if ($PreviewOnly) { Write-Output 'LOADING REFERENCE UI PASSED: preview only; authored prefab preserved.' }
else { Write-Output 'LOADING REFERENCE UI PASSED: installed LoadingPanel; original prefab GUID preserved; actual async loading progress connected.' }

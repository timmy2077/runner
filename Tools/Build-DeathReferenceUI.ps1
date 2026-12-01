$ErrorActionPreference = 'Stop'
$deathRoot = Split-Path -Parent $PSScriptRoot
$deathQa = Join-Path $deathRoot 'Logs/JourneyValidation/DeathReferenceQA'
$deathOutput = Join-Path $deathRoot 'outputs/death-ui'
$deathPrefab = 'Assets/Prefabs/UI/DeathPanel.prefab'
New-Item -ItemType Directory -Path $deathQa,$deathOutput -Force | Out-Null
$deathHash = (Get-FileHash -LiteralPath (Join-Path $deathRoot $deathPrefab)).Hash
$deathBackup = Join-Path $deathOutput 'DeathPanel.before.prefab'
if (-not (Test-Path -LiteralPath $deathBackup)) { Copy-Item -LiteralPath (Join-Path $deathRoot $deathPrefab) -Destination $deathBackup }
foreach ($deathFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $deathDestination = [IO.Path]::GetFullPath((Join-Path $deathQa $deathFolder))
    if (-not $deathDestination.StartsWith(([IO.Path]::GetFullPath($deathQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA path outside workspace.' }
    & robocopy (Join-Path $deathRoot $deathFolder) $deathDestination /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $deathFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-DeathReferenceUI.cs') -Destination (Join-Path $deathQa 'Assets/Editor/DeathReferenceAuthoring.cs')
$deathLog = Join-Path $deathOutput 'unity-authoring.log'
$deathArgs = @('-batchmode','-projectPath',('"'+$deathQa+'"'),'-executeMethod','DeathReferenceAuthoring.Run','-deathOutput',('"'+$deathOutput+'"'),'-logFile',('"'+$deathLog+'"'))
$deathProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $deathArgs -WindowStyle Hidden -PassThru
Write-Output "Death prefab authoring started (PID $($deathProcess.Id))."
$deathDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $deathProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $deathDeadline) { Stop-Process -Id $deathProcess.Id; throw "Death authoring timed out: $deathLog" }
    Start-Sleep -Seconds 2
    $deathProcess.Refresh()
}
if ($deathProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $deathLog -Pattern 'DEATH REFERENCE UI PASSED' -Quiet)) { throw "Death authoring failed: $deathLog" }
if ((Get-FileHash -LiteralPath (Join-Path $deathRoot $deathPrefab)).Hash -ne $deathHash) { throw 'DeathPanel changed during authoring; preserve newer edits and rerun.' }
Copy-Item -LiteralPath (Join-Path $deathQa $deathPrefab) -Destination (Join-Path $deathRoot $deathPrefab)
Write-Output 'DEATH REFERENCE UI PASSED: installed DeathPanel; original prefab GUID preserved.'

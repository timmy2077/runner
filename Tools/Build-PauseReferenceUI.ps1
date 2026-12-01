$ErrorActionPreference = 'Stop'
$pauseRoot = Split-Path -Parent $PSScriptRoot
$pauseQa = Join-Path $pauseRoot 'Logs/JourneyValidation/SettingsReferenceQA'
$pauseOutput = Join-Path $pauseRoot 'outputs/pause-ui'
$pausePrefab = 'Assets/Prefabs/UI/PausePanel.prefab'
New-Item -ItemType Directory -Path $pauseQa,$pauseOutput -Force | Out-Null
$pauseHash = (Get-FileHash -LiteralPath (Join-Path $pauseRoot $pausePrefab)).Hash
$pauseBackup = Join-Path $pauseOutput 'PausePanel.before.prefab'
if (-not (Test-Path -LiteralPath $pauseBackup)) { Copy-Item -LiteralPath (Join-Path $pauseRoot $pausePrefab) -Destination $pauseBackup }
foreach ($pauseFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $pauseDestination = [IO.Path]::GetFullPath((Join-Path $pauseQa $pauseFolder))
    if (-not $pauseDestination.StartsWith(([IO.Path]::GetFullPath($pauseQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA path outside workspace.' }
    & robocopy (Join-Path $pauseRoot $pauseFolder) $pauseDestination /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $pauseFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-PauseReferenceUI.cs') -Destination (Join-Path $pauseQa 'Assets/Editor/PauseReferenceAuthoring.cs')
$pauseLog = Join-Path $pauseOutput 'unity-authoring.log'
$pauseArgs = @('-batchmode','-projectPath',('"'+$pauseQa+'"'),'-executeMethod','PauseReferenceAuthoring.Run','-pauseOutput',('"'+$pauseOutput+'"'),'-logFile',('"'+$pauseLog+'"'))
$pauseProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $pauseArgs -WindowStyle Hidden -PassThru
Write-Output "Pause prefab authoring started (PID $($pauseProcess.Id))."
$pauseDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $pauseProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $pauseDeadline) { Stop-Process -Id $pauseProcess.Id; throw "Pause authoring timed out: $pauseLog" }
    Start-Sleep -Seconds 2
    $pauseProcess.Refresh()
}
if ($pauseProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $pauseLog -Pattern 'PAUSE REFERENCE UI PASSED' -Quiet)) { throw "Pause authoring failed: $pauseLog" }
if ((Get-FileHash -LiteralPath (Join-Path $pauseRoot $pausePrefab)).Hash -ne $pauseHash) { throw 'PausePanel changed during authoring; preserve newer edits and rerun.' }
Copy-Item -LiteralPath (Join-Path $pauseQa $pausePrefab) -Destination (Join-Path $pauseRoot $pausePrefab)
foreach ($pauseMeta in @('Assets/Resources/JourneyUI/PauseReference.meta','Assets/Resources/JourneyUI/PauseReference/StageFootball.png.meta')) {
    Copy-Item -LiteralPath (Join-Path $pauseQa $pauseMeta) -Destination (Join-Path $pauseRoot $pauseMeta)
}
Write-Output 'PAUSE REFERENCE UI PASSED: installed PausePanel and football Sprite metadata; original prefab GUID preserved.'

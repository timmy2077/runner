$ErrorActionPreference = 'Stop'
$debugRoot = Split-Path -Parent $PSScriptRoot
$debugQa = Join-Path $debugRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$debugOutput = Join-Path $debugRoot 'outputs/debug-settings-toggle'
New-Item -ItemType Directory -Force -Path $debugOutput | Out-Null
$debugLockPath = Join-Path $debugQa 'Temp/UnityLockfile'
if (Test-Path -LiteralPath $debugLockPath) {
    # An abandoned lock file is safe; a held lock forbids touching the project.
    $debugLock = [IO.File]::Open($debugLockPath,'Open','ReadWrite','None'); $debugLock.Dispose()
}
(Get-FileHash -LiteralPath (Join-Path $debugRoot 'Assets/Prefabs/UI/SettingsPanel.prefab')).Hash |
    Set-Content -LiteralPath (Join-Path $debugOutput 'settings-prefab.sha256')
foreach ($debugFolder in @('Assets/Script','Assets/Prefabs/UI','Assets/Resources','Assets/Audio','Assets/Art','Assets/Editor')) {
    & robocopy (Join-Path $debugRoot $debugFolder) (Join-Path $debugQa $debugFolder) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $debugFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-DebugSettings.cs') -Destination (Join-Path $debugQa 'Assets/Editor/DebugSettingsValidation.cs')
$env:JOURNEY_DEBUG_SETTINGS_OUTPUT = $debugOutput
$debugArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$debugQa+'"'),'-executeMethod','DebugSettingsValidation.Run',
    '-logFile',('"'+(Join-Path $debugOutput 'unity-validation.log')+'"'))
$debugProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $debugArgs -WindowStyle Hidden -PassThru
$debugProcess.Id | Set-Content -LiteralPath (Join-Path $debugOutput 'unity.pid')
"Settings / test console integration started: $($debugProcess.Id)"

$ErrorActionPreference = 'Stop'
$centeringRoot = Split-Path -Parent $PSScriptRoot
$centeringQa = [IO.Path]::GetFullPath((Join-Path $centeringRoot 'Logs/JourneyValidation/SafeAreaCenteringQA'))
$centeringBoundary = [IO.Path]::GetFullPath((Join-Path $centeringRoot 'Logs/JourneyValidation')).TrimEnd('\') + '\'
if (!$centeringQa.StartsWith($centeringBoundary, [StringComparison]::OrdinalIgnoreCase)) { throw 'QA path outside validation directory' }
if (Test-Path -LiteralPath (Join-Path $centeringQa 'Temp/UnityLockfile')) { throw 'Isolated QA project already open' }
$centeringOutput = Join-Path $centeringRoot 'outputs/safe-area-centering'
foreach ($directory in @('Assets/Editor','Packages','ProjectSettings')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $centeringQa $directory) | Out-Null
}
New-Item -ItemType Directory -Force -Path $centeringOutput | Out-Null
Copy-Item -LiteralPath (Join-Path $centeringRoot 'Assets/Script/Runtime/UI/JourneySafeArea.cs') -Destination (Join-Path $centeringQa 'Assets/JourneySafeArea.cs')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-SafeAreaCentering.cs') -Destination (Join-Path $centeringQa 'Assets/Editor/SafeAreaCenteringValidation.cs')
'{"dependencies":{"com.unity.modules.ui":"1.0.0"}}' | Set-Content -LiteralPath (Join-Path $centeringQa 'Packages/manifest.json') -Encoding utf8
Get-Content -LiteralPath (Join-Path $centeringRoot 'ProjectSettings/ProjectVersion.txt') | Set-Content -LiteralPath (Join-Path $centeringQa 'ProjectSettings/ProjectVersion.txt') -Encoding utf8
$centeringArguments = @('-batchmode','-quit','-job-worker-count','2','-projectPath',('"'+$centeringQa+'"'),
    '-executeMethod','SafeAreaCenteringValidation.Run','-safeAreaOutput',('"'+$centeringOutput+'"'),
    '-logFile',('"'+(Join-Path $centeringOutput 'unity-validation.log')+'"'))
$centeringProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $centeringArguments -WindowStyle Hidden -PassThru
$centeringProcess.Id | Set-Content -LiteralPath (Join-Path $centeringOutput 'unity.pid')
"Safe-area centering QA started: PID $($centeringProcess.Id)"
$centeringDeadline = [DateTime]::UtcNow.AddMinutes(4)
while (!$centeringProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $centeringDeadline) { Stop-Process -Id $centeringProcess.Id; throw 'Safe-area centering QA timed out' }
    Start-Sleep -Seconds 2
    $centeringProcess.Refresh()
}
if ($centeringProcess.ExitCode -ne 0) { throw 'Unity centering validation failed; inspect outputs/safe-area-centering/unity-validation.log' }
Get-Content -LiteralPath (Join-Path $centeringOutput 'validation.txt')

$ErrorActionPreference = 'Stop'
$audioRoot = Split-Path -Parent $PSScriptRoot
$audioQa = Join-Path $audioRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$audioOutput = Join-Path $audioRoot 'outputs/audio-integration'
New-Item -ItemType Directory -Path $audioQa,$audioOutput -Force | Out-Null
foreach ($audioFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $audioTarget = [IO.Path]::GetFullPath((Join-Path $audioQa $audioFolder))
    if (-not $audioTarget.StartsWith(([IO.Path]::GetFullPath($audioQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside intended folder.' }
    & robocopy (Join-Path $audioRoot $audioFolder) $audioTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $audioFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-JourneyAudio.cs') -Destination (Join-Path $audioQa 'Assets/Editor/JourneyAudioValidation.cs')
$audioLog = Join-Path $audioOutput 'unity-validation.log'
$audioArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$audioQa+'"'),'-executeMethod','JourneyAudioValidation.Run','-audioOutput',('"'+$audioOutput+'"'),'-logFile',('"'+$audioLog+'"'))
$audioProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $audioArgs -WindowStyle Hidden -PassThru
Write-Output "Audio isolated Play Mode validation started (PID $($audioProcess.Id))."
$audioDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $audioProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $audioDeadline) { Stop-Process -Id $audioProcess.Id; throw "Audio QA timeout: $audioLog" }
    Start-Sleep -Seconds 2
    $audioProcess.Refresh()
}
if ($audioProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $audioLog -Pattern '^JOURNEY AUDIO VALIDATION PASSED' -Quiet)) { throw "Audio QA failed: $audioLog" }
Get-Content -LiteralPath (Join-Path $audioOutput 'validation.txt')

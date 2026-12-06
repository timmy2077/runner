$ErrorActionPreference='Stop'
$eventRoot=Split-Path -Parent $PSScriptRoot
$eventQa=Join-Path $eventRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$eventOutput=Join-Path $eventRoot 'outputs/event-resume'
New-Item -ItemType Directory -Path $eventQa,$eventOutput -Force | Out-Null
foreach($eventFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $eventTarget=[IO.Path]::GetFullPath((Join-Path $eventQa $eventFolder))
    if(-not $eventTarget.StartsWith(([IO.Path]::GetFullPath($eventQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside workspace.'}
    & robocopy (Join-Path $eventRoot $eventFolder) $eventTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $eventFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-EventResume.cs') -Destination (Join-Path $eventQa 'Assets/Editor/EventResumeValidation.cs')
$eventLog=Join-Path $eventOutput 'unity-validation.log'
$eventArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$eventQa+'"'),'-executeMethod','EventResumeValidation.Run','-eventResumeOutput',('"'+$eventOutput+'"'),'-logFile',('"'+$eventLog+'"'))
$eventProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $eventArgs -WindowStyle Hidden -PassThru
Write-Output "Event resume isolated validation started (PID $($eventProcess.Id))."
$eventDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $eventProcess.HasExited){
    if([DateTime]::UtcNow -gt $eventDeadline){Stop-Process -Id $eventProcess.Id;throw "QA timed out: $eventLog"}
    Start-Sleep -Seconds 2;$eventProcess.Refresh()
}
if($eventProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $eventLog -Pattern '^EVENT RESUME PASSED' -Quiet)){throw "Event resume QA failed: $eventLog"}
Get-Content -LiteralPath (Join-Path $eventOutput 'validation.txt')

$ErrorActionPreference='Stop'
$studentRoot=Split-Path -Parent $PSScriptRoot
$studentQa=Join-Path $studentRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$studentOutput=Join-Path $studentRoot 'outputs/student-form-animation'
$studentLock=Join-Path $studentQa 'Temp/UnityLockfile'
if(Test-Path -LiteralPath $studentLock) {
    $studentHandle=[IO.File]::Open($studentLock,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)
    $studentHandle.Dispose()
}
foreach($studentFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $studentTarget=[IO.Path]::GetFullPath((Join-Path $studentQa $studentFolder))
    if(-not $studentTarget.StartsWith(([IO.Path]::GetFullPath($studentQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside workspace.'}
    & robocopy (Join-Path $studentRoot $studentFolder) $studentTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $studentFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-StudentAnimations.cs') -Destination (Join-Path $studentQa 'Assets/Editor/StudentAnimationValidation.cs')
$studentLog=Join-Path $studentOutput 'unity-validation.log'
$studentArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$studentQa+'"'),'-executeMethod','StudentAnimationValidation.Run','-studentOutput',('"'+$studentOutput+'"'),'-logFile',('"'+$studentLog+'"'))
$studentProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $studentArgs -WindowStyle Hidden -PassThru
Write-Output "Student animation isolated validation started (PID $($studentProcess.Id))."
$studentDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $studentProcess.HasExited){
    if([DateTime]::UtcNow -gt $studentDeadline){Stop-Process -Id $studentProcess.Id;throw "QA timed out: $studentLog"}
    Start-Sleep -Seconds 2;$studentProcess.Refresh()
}
if($studentProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $studentLog -Pattern '^STUDENT ANIMATIONS PASSED' -Quiet)){throw "Student animation QA failed: $studentLog"}
Get-Content -LiteralPath (Join-Path $studentOutput 'unity-validation.txt')

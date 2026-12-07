$ErrorActionPreference='Stop'
$switchRoot=Split-Path -Parent $PSScriptRoot
$switchQa=Join-Path $switchRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$switchOutput=Join-Path $switchRoot 'outputs/button-switch-sound'
if(Test-Path -LiteralPath (Join-Path $switchQa 'Temp/UnityLockfile')){throw 'QA project appears open; preserve running project.'}
foreach($switchFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $switchTarget=[IO.Path]::GetFullPath((Join-Path $switchQa $switchFolder))
    if(-not $switchTarget.StartsWith(([IO.Path]::GetFullPath($switchQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA path outside isolated project.'}
    & robocopy (Join-Path $switchRoot $switchFolder) $switchTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Mirror failed: $switchFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-ButtonSwitchSound.cs') -Destination (Join-Path $switchQa 'Assets/Editor/ButtonSwitchSoundValidation.cs')
$switchArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$switchQa+'"'),'-executeMethod','ButtonSwitchSoundValidation.Run','-buttonSoundOutput',('"'+$switchOutput+'"'),'-logFile',('"'+(Join-Path $switchOutput 'unity-validation.log')+'"'))
$switchProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $switchArgs -WindowStyle Hidden -PassThru
Write-Output "Button switch sound QA PID $($switchProcess.Id)."
$switchDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $switchProcess.HasExited){
    if([DateTime]::UtcNow -gt $switchDeadline){Stop-Process -Id $switchProcess.Id;throw 'Button sound QA timed out.'}
    Start-Sleep -Seconds 2
    $switchProcess.Refresh()
}
if($switchProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $switchOutput 'validation.txt') -Pattern '^BUTTON SWITCH SOUND PASSED' -Quiet)){throw 'Button sound QA failed; inspect output log/report.'}
Get-Content -LiteralPath (Join-Path $switchOutput 'validation.txt')

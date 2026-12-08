$ErrorActionPreference='Stop'
$choiceRoot=Split-Path -Parent $PSScriptRoot
$choiceQa=Join-Path $choiceRoot 'Logs/JourneyValidation/ChoiceMilestonesQA'
$choiceOutput=Join-Path $choiceRoot 'outputs/choice-milestones'
New-Item -ItemType Directory -Path $choiceQa,$choiceOutput -Force | Out-Null
foreach($choiceFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $choiceTarget=[IO.Path]::GetFullPath((Join-Path $choiceQa $choiceFolder))
    if(-not $choiceTarget.StartsWith(([IO.Path]::GetFullPath($choiceQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside workspace.'}
    & robocopy (Join-Path $choiceRoot $choiceFolder) $choiceTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $choiceFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-ChoiceMilestones.cs') -Destination (Join-Path $choiceQa 'Assets/Editor/ChoiceMilestoneValidation.cs')
$choiceLog=Join-Path $choiceOutput 'unity-validation.log'
$choiceArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$choiceQa+'"'),'-executeMethod','ChoiceMilestoneValidation.Run','-choiceOutput',('"'+$choiceOutput+'"'),'-logFile',('"'+$choiceLog+'"'))
$choiceProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $choiceArgs -WindowStyle Hidden -PassThru
Write-Output "Choice milestones validation PID $($choiceProcess.Id)."
$choiceDeadline=[DateTime]::UtcNow.AddMinutes(10)
while(-not $choiceProcess.HasExited){
    if([DateTime]::UtcNow -gt $choiceDeadline){Stop-Process -Id $choiceProcess.Id;throw "QA timed out: $choiceLog"}
    Start-Sleep -Seconds 2;$choiceProcess.Refresh()
}
if($choiceProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $choiceLog -Pattern '^CHOICE MILESTONES PASSED' -Quiet)){throw "QA failed: $choiceLog"}
Get-Content -LiteralPath (Join-Path $choiceOutput 'validation.txt')

$ErrorActionPreference='Stop'
$bossDisplayRoot=Split-Path -Parent $PSScriptRoot
$bossDisplayQa=Join-Path $bossDisplayRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$bossDisplayOutput=Join-Path $bossDisplayRoot 'outputs/childhood-boss-presentation'
if(Test-Path -LiteralPath (Join-Path $bossDisplayQa 'Temp/UnityLockfile')){throw 'QA project appears open; preserve running project.'}
foreach($bossDisplayFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $bossDisplayTarget=[IO.Path]::GetFullPath((Join-Path $bossDisplayQa $bossDisplayFolder))
    if(-not $bossDisplayTarget.StartsWith(([IO.Path]::GetFullPath($bossDisplayQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project.'}
    & robocopy (Join-Path $bossDisplayRoot $bossDisplayFolder) $bossDisplayTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $bossDisplayFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-ChildhoodBossPresentation.cs') -Destination (Join-Path $bossDisplayQa 'Assets/Editor/ChildhoodBossPresentationValidation.cs')
$bossDisplayArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$bossDisplayQa+'"'),'-executeMethod','ChildhoodBossPresentationValidation.Run','-bossPresentationOutput',('"'+$bossDisplayOutput+'"'),'-logFile',('"'+(Join-Path $bossDisplayOutput 'unity-validation.log')+'"'))
$bossDisplayProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $bossDisplayArgs -WindowStyle Hidden -PassThru
Write-Output "Childhood Boss presentation QA PID $($bossDisplayProcess.Id)."
$bossDisplayDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $bossDisplayProcess.HasExited){
    if([DateTime]::UtcNow -gt $bossDisplayDeadline){Stop-Process -Id $bossDisplayProcess.Id;throw 'Boss presentation QA timeout; inspect log.'}
    Start-Sleep -Seconds 2
    $bossDisplayProcess.Refresh()
}
if($bossDisplayProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $bossDisplayOutput 'validation.txt') -Pattern '^CHILDHOOD BOSS PRESENTATION PASSED' -Quiet)){throw 'Boss presentation QA failed; inspect validation.txt and unity-validation.log.'}
Get-Content -LiteralPath (Join-Path $bossDisplayOutput 'validation.txt')

$ErrorActionPreference='Stop'
$infancyRoot=Split-Path -Parent $PSScriptRoot
$infancyQa=Join-Path $infancyRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$infancyOutput=Join-Path $infancyRoot 'outputs/infancy-obstacle-set'
if(Test-Path -LiteralPath (Join-Path $infancyQa 'Temp/UnityLockfile')){throw 'QA project appears open; preserve running project.'}
foreach($infancyFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $infancyTarget=[IO.Path]::GetFullPath((Join-Path $infancyQa $infancyFolder))
    if(-not $infancyTarget.StartsWith(([IO.Path]::GetFullPath($infancyQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project.'}
    & robocopy (Join-Path $infancyRoot $infancyFolder) $infancyTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $infancyFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-InfancyObstaclePrefabs.cs') -Destination (Join-Path $infancyQa 'Assets/Editor/InfancyObstaclePrefabWorkshop.cs')
$infancyArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$infancyQa+'"'),'-executeMethod','InfancyObstaclePrefabWorkshop.Run','-infancyOutput',('"'+$infancyOutput+'"'),'-logFile',('"'+(Join-Path $infancyOutput 'unity-validation.log')+'"'))
$infancyProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $infancyArgs -WindowStyle Hidden -PassThru
Write-Output "Infancy isolated authoring/QA PID $($infancyProcess.Id)."
$infancyDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $infancyProcess.HasExited){
    if([DateTime]::UtcNow -gt $infancyDeadline){Stop-Process -Id $infancyProcess.Id;throw 'Infancy QA timeout; inspect log.'}
    Start-Sleep -Seconds 2
    $infancyProcess.Refresh()
}
if($infancyProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $infancyOutput 'prefab-validation.txt') -Pattern '^INFANCY OBSTACLE PREFABS PASSED' -Quiet)){throw 'Infancy prefab QA failed; inspect prefab-validation.txt and unity-validation.log.'}
Get-Content -LiteralPath (Join-Path $infancyOutput 'prefab-validation.txt')

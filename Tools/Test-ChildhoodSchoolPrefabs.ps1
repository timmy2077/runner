$ErrorActionPreference='Stop'
$schoolRoot=Split-Path -Parent $PSScriptRoot
$schoolQa=Join-Path $schoolRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$schoolOutput=Join-Path $schoolRoot 'outputs/childhood-school-set'
if(Test-Path -LiteralPath (Join-Path $schoolQa 'Temp/UnityLockfile')){throw 'QA project appears open; preserve running project.'}
foreach($schoolFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $schoolTarget=[IO.Path]::GetFullPath((Join-Path $schoolQa $schoolFolder))
    if(-not $schoolTarget.StartsWith(([IO.Path]::GetFullPath($schoolQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project.'}
    & robocopy (Join-Path $schoolRoot $schoolFolder) $schoolTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $schoolFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-ChildhoodSchoolPrefabs.cs') -Destination (Join-Path $schoolQa 'Assets/Editor/ChildhoodSchoolPrefabWorkshop.cs')
$schoolArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$schoolQa+'"'),'-executeMethod','ChildhoodSchoolPrefabWorkshop.Run','-schoolOutput',('"'+$schoolOutput+'"'),'-logFile',('"'+(Join-Path $schoolOutput 'unity-validation.log')+'"'))
$schoolProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $schoolArgs -WindowStyle Hidden -PassThru
Write-Output "ChildhoodSchool isolated authoring/QA PID $($schoolProcess.Id)."
$schoolDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $schoolProcess.HasExited){
    if([DateTime]::UtcNow -gt $schoolDeadline){Stop-Process -Id $schoolProcess.Id;throw 'ChildhoodSchool QA timeout; inspect log.'}
    Start-Sleep -Seconds 2
    $schoolProcess.Refresh()
}
if($schoolProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $schoolOutput 'prefab-validation.txt') -Pattern '^CHILDHOOD SCHOOL PREFABS PASSED' -Quiet)){throw 'ChildhoodSchool prefab QA failed; inspect prefab-validation.txt and unity-validation.log.'}
Get-Content -LiteralPath (Join-Path $schoolOutput 'prefab-validation.txt')

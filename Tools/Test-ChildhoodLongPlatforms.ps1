$ErrorActionPreference='Stop'
$longPlatformRoot=Split-Path -Parent $PSScriptRoot
$longPlatformQa=Join-Path $longPlatformRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$longPlatformOutput=Join-Path $longPlatformRoot 'outputs/childhood-long-platforms'
if(Test-Path -LiteralPath (Join-Path $longPlatformQa 'Temp/UnityLockfile')){throw 'QA project appears open; preserve running project.'}
foreach($longPlatformFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $longPlatformTarget=[IO.Path]::GetFullPath((Join-Path $longPlatformQa $longPlatformFolder))
    if(-not $longPlatformTarget.StartsWith(([IO.Path]::GetFullPath($longPlatformQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project.'}
    & robocopy (Join-Path $longPlatformRoot $longPlatformFolder) $longPlatformTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $longPlatformFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-ChildhoodLongPlatforms.cs') -Destination (Join-Path $longPlatformQa 'Assets/Editor/ChildhoodLongPlatformWorkshop.cs')
$longPlatformArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$longPlatformQa+'"'),'-executeMethod','ChildhoodLongPlatformWorkshop.Run','-longPlatformOutput',('"'+$longPlatformOutput+'"'),'-logFile',('"'+(Join-Path $longPlatformOutput 'unity-validation.log')+'"'))
$longPlatformProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $longPlatformArgs -WindowStyle Hidden -PassThru
Write-Output "ChildhoodSchool isolated authoring/QA PID $($longPlatformProcess.Id)."
$longPlatformDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $longPlatformProcess.HasExited){
    if([DateTime]::UtcNow -gt $longPlatformDeadline){Stop-Process -Id $longPlatformProcess.Id;throw 'ChildhoodSchool QA timeout; inspect log.'}
    Start-Sleep -Seconds 2
    $longPlatformProcess.Refresh()
}
if($longPlatformProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $longPlatformOutput 'prefab-validation.txt') -Pattern '^CHILDHOOD LONG PLATFORMS PASSED' -Quiet)){throw 'ChildhoodSchool prefab QA failed; inspect prefab-validation.txt and unity-validation.log.'}
Get-Content -LiteralPath (Join-Path $longPlatformOutput 'prefab-validation.txt')

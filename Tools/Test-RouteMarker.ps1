$ErrorActionPreference='Stop'
$markerRoot=Split-Path -Parent $PSScriptRoot
$markerQa=Join-Path $markerRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$markerOutput=Join-Path $markerRoot 'outputs/route-marker'
New-Item -ItemType Directory -Path $markerQa,$markerOutput -Force | Out-Null
$markerPrefab=Join-Path $markerRoot 'Assets/Prefabs/UI/GameHUD.prefab'
$markerHash=(Get-FileHash -LiteralPath $markerPrefab).Hash
foreach($markerFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $markerTarget=[IO.Path]::GetFullPath((Join-Path $markerQa $markerFolder))
    if(-not $markerTarget.StartsWith(([IO.Path]::GetFullPath($markerQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside intended workspace.'}
    & robocopy (Join-Path $markerRoot $markerFolder) $markerTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA copy failed: $markerFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-RouteMarker.cs') -Destination (Join-Path $markerQa 'Assets/Editor/RouteMarkerValidation.cs')
$markerLog=Join-Path $markerOutput 'unity-validation.log'
$markerArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$markerQa+'"'),'-executeMethod','RouteMarkerValidation.Run','-markerOutput',('"'+$markerOutput+'"'),'-logFile',('"'+$markerLog+'"'))
$markerProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $markerArgs -WindowStyle Hidden -PassThru
Write-Output "Route marker isolated validation started (PID $($markerProcess.Id))."
$markerDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $markerProcess.HasExited){
    if([DateTime]::UtcNow -gt $markerDeadline){Stop-Process -Id $markerProcess.Id;throw "Route marker QA timeout: $markerLog"}
    Start-Sleep -Seconds 2;$markerProcess.Refresh()
}
if($markerProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $markerLog -Pattern '^ROUTE MARKER VALIDATION PASSED' -Quiet)){throw "Route marker QA failed: $markerLog"}
if((Get-FileHash -LiteralPath $markerPrefab).Hash -ne $markerHash){throw 'GameHUD changed during validation.'}
Get-Content -LiteralPath (Join-Path $markerOutput 'validation.txt')

$ErrorActionPreference = 'Stop'
$mapRoot = Split-Path -Parent $PSScriptRoot
$mapQa = Join-Path $mapRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$mapOutput = Join-Path $mapRoot 'outputs/stage-map-installation'
New-Item -ItemType Directory -Path $mapQa,$mapOutput -Force | Out-Null
foreach ($folder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $target = [IO.Path]::GetFullPath((Join-Path $mapQa $folder))
    if (-not $target.StartsWith(([IO.Path]::GetFullPath($mapQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside workspace.' }
    & robocopy (Join-Path $mapRoot $folder) $target /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $folder" }
}
$art = Join-Path $mapQa 'Assets/Art/StageMaps'
New-Item -ItemType Directory -Path $art -Force | Out-Null
$keys = @('Infancy','Childhood','Adolescence','YoungAdult','MiddleAge','OldAge')
$names = @('幼年期','童年期','少年期','青年期','中年期','老年期')
for ($i=0;$i -lt 6;$i++) {
    Copy-Item -LiteralPath (Join-Path $mapRoot ('outputs/six-scenes-seam-fix/六时期_左右循环修复版/'+$names[$i]+'地图_左右循环版.png')) -Destination (Join-Path $art ($keys[$i]+'.png'))
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Install-StageMaps.cs') -Destination (Join-Path $mapQa 'Assets/Editor/StageMapInstallation.cs')
$mapLog = Join-Path $mapOutput 'unity-installation.log'
$mapArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$mapQa+'"'),'-executeMethod','StageMapInstallation.Run','-stageMapOutput',('"'+$mapOutput+'"'),'-logFile',('"'+$mapLog+'"'))
$mapProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $mapArgs -WindowStyle Hidden -PassThru
Write-Output "Stage map isolated installation started (PID $($mapProcess.Id))."
$mapDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $mapProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $mapDeadline) { Stop-Process -Id $mapProcess.Id; throw "Stage map installation timeout: $mapLog" }
    Start-Sleep -Seconds 2
    $mapProcess.Refresh()
}
if ($mapProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $mapLog -Pattern '^STAGE MAP INSTALLATION PASSED' -Quiet)) { throw "Stage map installation failed: $mapLog" }
Get-Content -LiteralPath (Join-Path $mapOutput 'installation.txt')

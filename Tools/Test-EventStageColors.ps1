$ErrorActionPreference='Stop'
$colorRoot=Split-Path -Parent $PSScriptRoot
$colorQa=Join-Path $colorRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$colorOutput=Join-Path $colorRoot 'outputs/stage-header-colors'
New-Item -ItemType Directory -Path $colorQa,$colorOutput -Force | Out-Null
foreach($colorFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $colorTarget=[IO.Path]::GetFullPath((Join-Path $colorQa $colorFolder))
    if(-not $colorTarget.StartsWith(([IO.Path]::GetFullPath($colorQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside workspace.'}
    & robocopy (Join-Path $colorRoot $colorFolder) $colorTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $colorFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-EventStageColors.cs') -Destination (Join-Path $colorQa 'Assets/Editor/EventStageColorValidation.cs')
$colorLog=Join-Path $colorOutput 'unity-validation.log'
$colorArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$colorQa+'"'),'-executeMethod','EventStageColorValidation.Run','-colorOutput',('"'+$colorOutput+'"'),'-logFile',('"'+$colorLog+'"'))
$colorProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $colorArgs -WindowStyle Hidden -PassThru
Write-Output "Stage header isolated validation started (PID $($colorProcess.Id))."
$colorDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $colorProcess.HasExited){
    if([DateTime]::UtcNow -gt $colorDeadline){Stop-Process -Id $colorProcess.Id;throw "QA timed out: $colorLog"}
    Start-Sleep -Seconds 2;$colorProcess.Refresh()
}
if($colorProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $colorLog -Pattern '^EVENT STAGE COLORS PASSED' -Quiet)){throw "Stage header QA failed: $colorLog"}
Get-Content -LiteralPath (Join-Path $colorOutput 'validation.txt')

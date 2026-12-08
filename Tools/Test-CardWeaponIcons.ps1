$ErrorActionPreference='Stop'
$healthRoot=Split-Path -Parent $PSScriptRoot
$healthQa=Join-Path $healthRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$healthOut=Join-Path $healthRoot 'outputs/card-weapon-icons'
if(Test-Path (Join-Path $healthQa 'Temp/UnityLockfile')){$healthLock=[IO.File]::Open((Join-Path $healthQa 'Temp/UnityLockfile'),'Open','ReadWrite','None');$healthLock.Dispose()}
foreach($healthFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $healthTarget=[IO.Path]::GetFullPath((Join-Path $healthQa $healthFolder))
    if(-not $healthTarget.StartsWith(([IO.Path]::GetFullPath($healthQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project'}
    & robocopy (Join-Path $healthRoot $healthFolder) $healthTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Mirror failed: $healthFolder"}
}
& robocopy (Join-Path $healthOut 'Prepared/Assets') (Join-Path $healthQa 'Assets') /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
if($LASTEXITCODE -ge 8){throw 'Candidate copy failed'}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-CardWeaponIcons.cs') -Destination (Join-Path $healthQa 'Assets/Editor/CharacterFlashcardIntegrationValidation.cs')
$env:JOURNEY_CHARACTER_INTEGRATION_OUTPUT=$healthOut
$healthArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$healthQa+'"'),'-executeMethod','CharacterFlashcardIntegrationValidation.Run','-logFile',('"'+(Join-Path $healthOut 'unity-validation.log')+'"'))
$healthProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $healthArgs -WindowStyle Hidden -PassThru
Write-Output "Weapon icons isolated test PID $($healthProcess.Id)"

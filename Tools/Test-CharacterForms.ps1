$ErrorActionPreference='Stop'
$formsRoot=Split-Path -Parent $PSScriptRoot
$formsQa=$null
foreach($formsCandidate in @('AudioIntegrationQA','BoyActionsQA','SystemQA')) {
    $formsPath=Join-Path $formsRoot "Logs/JourneyValidation/$formsCandidate"
    $formsLock=Join-Path $formsPath 'Temp/UnityLockfile'
    try {
        if(Test-Path -LiteralPath $formsLock){
            $formsHandle=[IO.File]::Open($formsLock,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::None)
            $formsHandle.Dispose()
        }
        $formsQa=$formsPath;break
    } catch { continue }
}
if($null -eq $formsQa){throw 'All cached QA projects in use. Do not overwrite another active test.'}
$formsOutput=Join-Path $formsRoot 'outputs/character-forms'
foreach($formsFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $formsTarget=[IO.Path]::GetFullPath((Join-Path $formsQa $formsFolder))
    if(-not $formsTarget.StartsWith(([IO.Path]::GetFullPath($formsQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside intended folder.'}
    & robocopy (Join-Path $formsRoot $formsFolder) $formsTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $formsFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-CharacterForms.cs') -Destination (Join-Path $formsQa 'Assets/Editor/CharacterFormsValidation.cs')
$formsLog=Join-Path $formsOutput 'unity-validation.log'
$formsArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$formsQa+'"'),'-executeMethod','CharacterFormsValidation.Run','-formsOutput',('"'+$formsOutput+'"'),'-logFile',('"'+$formsLog+'"'))
$formsProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $formsArgs -WindowStyle Hidden -PassThru
Write-Output "Character form isolated validation started (PID $($formsProcess.Id)), $formsQa"
$formsDeadline=[DateTime]::UtcNow.AddMinutes(8)
while(-not $formsProcess.HasExited){
    if([DateTime]::UtcNow -gt $formsDeadline){Stop-Process -Id $formsProcess.Id;throw "QA timed out: $formsLog"}
    Start-Sleep -Seconds 2;$formsProcess.Refresh()
}
if($formsProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $formsLog -Pattern '^CHARACTER FORMS PASSED' -Quiet)){throw "Character forms QA failed: $formsLog"}
[IO.File]::WriteAllText((Join-Path $formsOutput 'validated-project.txt'),$formsQa)
Get-Content -LiteralPath (Join-Path $formsOutput 'unity-validation.txt')

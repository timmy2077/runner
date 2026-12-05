param([switch]$InstallValidatedAssets, [switch]$SealClick, [switch]$LetterArrival, [switch]$EnvelopeSeam)
$ErrorActionPreference = 'Stop'
$birthRoot = Split-Path -Parent $PSScriptRoot
$birthQa = Join-Path $birthRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$birthOutput = Join-Path $birthRoot 'outputs/naming-system'
New-Item -ItemType Directory -Path $birthQa,$birthOutput -Force | Out-Null
$birthProtected = @('Assets/Prefabs/UI/NamingPanel.prefab','Assets/Prefabs/UI/WelcomeLetterPanel.prefab','Assets/Resources/JourneyUIPrefabs.asset','Assets/Resources/JourneyUI/BirthLetter/EnvelopeOpening.anim','Assets/Resources/JourneyUI/BirthLetter/EnvelopeOpening.controller')
if($LetterArrival){foreach($birthClip in @('EnvelopeArrival','EnvelopeSealedIdle','EnvelopeOpenedPose')){$birthProtected += 'Assets/Resources/JourneyUI/BirthLetter/'+$birthClip+'.anim'}}
$birthHashes = @{}
foreach ($birthFile in $birthProtected) {
    $birthPath = Join-Path $birthRoot $birthFile
    $birthHashes[$birthFile] = if (Test-Path -LiteralPath $birthPath) { (Get-FileHash -LiteralPath $birthPath).Hash } else { '' }
}
foreach ($birthFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    & robocopy (Join-Path $birthRoot $birthFolder) (Join-Path $birthQa $birthFolder) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $birthFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-BirthSequence.cs') -Destination (Join-Path $birthQa 'Assets/Editor/BirthSequenceValidation.cs')
$birthLog = Join-Path $birthOutput 'unity-validation.log'
$birthArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$birthQa+'"'),'-executeMethod','BirthSequenceValidation.Run','-birthOutput',('"'+$birthOutput+'"'),'-logFile',('"'+$birthLog+'"'))
if($SealClick){$birthArgs += '-sealClick'}
if($LetterArrival){$birthArgs += '-letterArrival'}
if($EnvelopeSeam){$birthArgs += '-envelopeSeam'}
$birthProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $birthArgs -WindowStyle Hidden -PassThru
Write-Output "Naming / envelope isolated QA started (PID $($birthProcess.Id))."
$birthDeadline = [DateTime]::UtcNow.AddMinutes(8)
while (-not $birthProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $birthDeadline) { Stop-Process -Id $birthProcess.Id; throw "Birth QA timed out: $birthLog" }
    Start-Sleep -Seconds 2
    $birthProcess.Refresh()
}
if ($birthProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $birthLog -Pattern '^BIRTH SEQUENCE VALIDATION PASSED' -Quiet)) { throw "Birth QA failed: $birthLog" }
if ($InstallValidatedAssets) {
    foreach ($birthFile in $birthProtected) {
        $birthPath = Join-Path $birthRoot $birthFile
        $birthHash = if (Test-Path -LiteralPath $birthPath) { (Get-FileHash -LiteralPath $birthPath).Hash } else { '' }
        if ($birthHash -ne $birthHashes[$birthFile]) { throw "Asset changed during QA; preserve user edits: $birthFile" }
    }
    $birthBackup = Join-Path $birthOutput ('backup-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
    foreach ($birthFile in $birthProtected) {
        $birthDestination = Join-Path $birthRoot $birthFile
        if($EnvelopeSeam -and $birthFile -notin @('Assets/Prefabs/UI/WelcomeLetterPanel.prefab','Assets/Resources/JourneyUI/BirthLetter/EnvelopeOpening.anim')){continue}
        if(($SealClick -or $LetterArrival) -and $birthFile -ne 'Assets/Prefabs/UI/WelcomeLetterPanel.prefab' -and $birthFile -notmatch 'Envelope(Arrival|SealedIdle|OpenedPose)\.anim$'){continue}
        $birthSource = Join-Path $birthQa $birthFile
        if ($birthHashes[$birthFile] -ne '') {
            $birthBackupFile=Join-Path $birthBackup $birthFile
            New-Item -ItemType Directory -Path (Split-Path -Parent $birthBackupFile) -Force | Out-Null
            Copy-Item -LiteralPath $birthDestination -Destination $birthBackupFile
        }
        Copy-Item -LiteralPath $birthSource -Destination $birthDestination
        if (-not (Test-Path -LiteralPath ($birthDestination+'.meta'))) { Copy-Item -LiteralPath ($birthSource+'.meta') -Destination ($birthDestination+'.meta') }
    }
    Write-Output 'Installed validated birth assets (SealClick: letter prefab; LetterArrival: letter and presentation clips; EnvelopeSeam: letter and opening clip).'
}
Get-Content -LiteralPath (Join-Path $birthOutput 'validation.txt')

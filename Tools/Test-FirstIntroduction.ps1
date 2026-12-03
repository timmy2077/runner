param([switch]$InstallValidatedAssets, [switch]$UpgradeToHorizontalBrowsing, [switch]$RestoreOriginalAnimation, [switch]$GoldenNavigation, [switch]$ThreeSlowArrows)
$ErrorActionPreference = 'Stop'
$openingRoot = Split-Path -Parent $PSScriptRoot
# Use a dedicated isolated import cache, not the user's open Unity project.
$openingQa = Join-Path $openingRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$openingOutput = Join-Path $openingRoot 'outputs/first-journey-scroll'
New-Item -ItemType Directory -Path $openingQa,$openingOutput -Force | Out-Null
$openingProtected = @('Assets/Prefabs/UI/FirstJourneyIntroduction.prefab','Assets/Resources/JourneyUIPrefabs.asset','Assets/Prefabs/UI/StageIntroduction.prefab','Assets/Resources/JourneyUI/FirstIntroduction/AdvanceArrows.anim')
$openingHashes = @{}
foreach ($openingFile in $openingProtected) {
    $openingPath = Join-Path $openingRoot $openingFile
    $openingHashes[$openingFile] = if (Test-Path -LiteralPath $openingPath) { (Get-FileHash -LiteralPath $openingPath).Hash } else { '' }
}
foreach ($openingFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $openingTarget = [IO.Path]::GetFullPath((Join-Path $openingQa $openingFolder))
    if (-not $openingTarget.StartsWith(([IO.Path]::GetFullPath($openingQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside workspace.' }
    & robocopy (Join-Path $openingRoot $openingFolder) $openingTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $openingFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-FirstIntroduction.cs') -Destination (Join-Path $openingQa 'Assets/Editor/FirstIntroductionValidation.cs')
$openingLog = Join-Path $openingOutput 'unity-validation.log'
$openingArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$openingQa+'"'),'-executeMethod','FirstIntroductionValidation.Run','-openingOutput',('"'+$openingOutput+'"'),'-logFile',('"'+$openingLog+'"'))
if ($UpgradeToHorizontalBrowsing) { $openingArgs += '-upgradeOpeningToHorizontal' }
if ($RestoreOriginalAnimation) { $openingArgs += '-restoreOpeningAnimation' }
if ($GoldenNavigation) { $openingArgs += '-goldenNavigation' }
if ($ThreeSlowArrows) { $openingArgs += '-threeSlowArrows' }
$openingProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $openingArgs -WindowStyle Hidden -PassThru
Write-Output "First opening isolated QA started (PID $($openingProcess.Id))."
$openingDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $openingProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $openingDeadline) { Stop-Process -Id $openingProcess.Id; throw "Opening QA timed out: $openingLog" }
    Start-Sleep -Seconds 2
    $openingProcess.Refresh()
}
if ($openingProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $openingLog -Pattern 'FIRST INTRODUCTION VALIDATION PASSED' -Quiet)) { throw "Opening QA failed: $openingLog" }
if ($InstallValidatedAssets) {
    foreach ($openingFile in $openingProtected) {
        $openingPath = Join-Path $openingRoot $openingFile
        $openingHash = if (Test-Path -LiteralPath $openingPath) { (Get-FileHash -LiteralPath $openingPath).Hash } else { '' }
        if ($openingHash -ne $openingHashes[$openingFile]) { throw "Asset changed during QA; preserve user edits: $openingFile" }
    }
    foreach ($openingFile in @('Assets/Prefabs/UI/FirstJourneyIntroduction.prefab','Assets/Resources/JourneyUIPrefabs.asset')) {
        Copy-Item -LiteralPath (Join-Path $openingQa $openingFile) -Destination (Join-Path $openingRoot $openingFile)
        if (-not (Test-Path -LiteralPath (Join-Path $openingRoot ($openingFile+'.meta')))) {
            Copy-Item -LiteralPath (Join-Path $openingQa ($openingFile+'.meta')) -Destination (Join-Path $openingRoot ($openingFile+'.meta'))
        }
    }
    foreach ($openingFile in @('Assets/Resources/JourneyUI/FirstIntroduction.meta','Assets/Resources/JourneyUI/FirstIntroduction/LifeScroll.png.meta')) {
        if (-not (Test-Path -LiteralPath (Join-Path $openingRoot $openingFile))) {
            Copy-Item -LiteralPath (Join-Path $openingQa $openingFile) -Destination (Join-Path $openingRoot $openingFile)
        }
    }
    foreach($openingName in @('AdvanceChevron.png.meta','AdvanceArrows.anim','AdvanceArrows.anim.meta','AdvanceArrows.controller','AdvanceArrows.controller.meta')) {
        $openingFile = 'Assets/Resources/JourneyUI/FirstIntroduction/'+$openingName
        $openingDestination = Join-Path $openingRoot $openingFile
        if(-not (Test-Path -LiteralPath $openingDestination) -or ($ThreeSlowArrows -and $openingName -eq 'AdvanceArrows.anim')) {
            Copy-Item -LiteralPath (Join-Path $openingQa $openingFile) -Destination $openingDestination
        }
    }
    Write-Output 'Installed validated opening and catalog binding; existing StageIntroduction unchanged.'
}
Get-Content -LiteralPath (Join-Path $openingOutput 'validation.txt')

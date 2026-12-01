param([switch]$InstallValidatedAssets)
$ErrorActionPreference = 'Stop'
$openingRoot = Split-Path -Parent $PSScriptRoot
$openingQa = Join-Path $openingRoot 'Logs/JourneyValidation/CollectionBookQA'
$openingOutput = Join-Path $openingRoot 'outputs/collection-book-opening'
New-Item -ItemType Directory -Path $openingQa,$openingOutput -Force | Out-Null
foreach ($openingFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $openingDestination = [IO.Path]::GetFullPath((Join-Path $openingQa $openingFolder))
    if (-not $openingDestination.StartsWith(([IO.Path]::GetFullPath($openingQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA destination outside workspace.' }
    & robocopy (Join-Path $openingRoot $openingFolder) $openingDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $openingFolder" }
}
$openingManifest = Join-Path $openingQa 'outputs/图鉴开书动画'
New-Item -ItemType Directory -Path $openingManifest -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $openingRoot 'outputs/图鉴开书动画/source_manifest.json') -Destination $openingManifest
$openingPrefab = 'Assets/Prefabs/UI/CollectionBook.prefab'
$openingBefore = (Get-FileHash -LiteralPath (Join-Path $openingRoot $openingPrefab)).Hash
$openingLog = Join-Path $openingOutput 'unity-validation.log'
$openingArgs = @('-batchmode','-projectPath',('"'+$openingQa+'"'),'-executeMethod','JourneyBookOpeningValidation.Run','-bookOpeningOutput',('"'+$openingOutput+'"'),'-logFile',('"'+$openingLog+'"'))
$openingProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $openingArgs -WindowStyle Hidden -PassThru
Write-Output "Opening QA started (PID $($openingProcess.Id))."
$openingDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $openingProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $openingDeadline) { Stop-Process -Id $openingProcess.Id; throw "Opening QA timed out: $openingLog" }
    Start-Sleep -Seconds 2
    $openingProcess.Refresh()
}
if ($openingProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $openingLog -Pattern 'BOOK OPENING VALIDATION PASSED' -Quiet)) { throw "Opening QA failed: $openingLog" }
if ($InstallValidatedAssets) {
    if ((Get-FileHash -LiteralPath (Join-Path $openingRoot $openingPrefab)).Hash -ne $openingBefore) { throw 'Prefab changed during QA; preserve newer user edits and rerun.' }
    $openingAnimationFolder = 'Assets/Animations/UI/CollectionBook'
    New-Item -ItemType Directory -Path (Join-Path $openingRoot $openingAnimationFolder) -Force | Out-Null
    foreach ($openingFile in Get-ChildItem -LiteralPath (Join-Path $openingQa $openingAnimationFolder) -File) {
        $openingTarget = Join-Path (Join-Path $openingRoot $openingAnimationFolder) $openingFile.Name
        if (-not (Test-Path -LiteralPath $openingTarget)) { Copy-Item -LiteralPath $openingFile.FullName -Destination $openingTarget }
    }
    foreach ($openingAsset in @($openingPrefab,'Assets/Animations/UI.meta','Assets/Animations/UI/CollectionBook.meta')) {
        $openingSource = Join-Path $openingQa $openingAsset
        $openingTarget = Join-Path $openingRoot $openingAsset
        if (($openingAsset -eq $openingPrefab -or -not (Test-Path -LiteralPath $openingTarget)) -and (Test-Path -LiteralPath $openingSource)) { Copy-Item -LiteralPath $openingSource -Destination $openingTarget }
    }
    Write-Output 'Installed validated animation assets and edited existing CollectionBook prefab.'
}
Write-Output 'BOOK OPENING VALIDATION PASSED'

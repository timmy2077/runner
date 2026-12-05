param([switch]$InstallValidatedAssets, [switch]$RestyleAsLightbox, [switch]$BookLayoutOnly)
$ErrorActionPreference = 'Stop'
$previewRoot = Split-Path -Parent $PSScriptRoot
$previewQa = Join-Path $previewRoot 'Logs/JourneyValidation/CardPreview3DQA'
$previewOutput = Join-Path $previewRoot 'outputs/card-preview-3d'
New-Item -ItemType Directory -Path $previewQa,$previewOutput -Force | Out-Null
$previewProtected = @('Assets/Prefabs/UI/CollectionBook.prefab','Assets/Prefabs/UI/CardPreview3D.prefab','Assets/Prefabs/UI/CardPreview3DRig.prefab','ProjectSettings/TagManager.asset')
$previewHashes = @{}
foreach ($previewFile in $previewProtected) {
    $previewSource = Join-Path $previewRoot $previewFile
    $previewHashes[$previewFile] = if (Test-Path -LiteralPath $previewSource) { (Get-FileHash -LiteralPath $previewSource).Hash } else { '' }
}
foreach ($previewFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $previewDestination = [IO.Path]::GetFullPath((Join-Path $previewQa $previewFolder))
    if (-not $previewDestination.StartsWith(([IO.Path]::GetFullPath($previewQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA destination outside workspace.' }
    & robocopy (Join-Path $previewRoot $previewFolder) $previewDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $previewFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-CardPreview3D.cs') -Destination (Join-Path $previewQa 'Assets/Editor/CardPreview3DValidation.cs')
$previewLog = Join-Path $previewOutput 'unity-validation.log'
$previewArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$previewQa+'"'),'-executeMethod','CardPreview3DValidation.Run','-cardPreviewOutput',('"'+$previewOutput+'"'),'-logFile',('"'+$previewLog+'"'))
if ($RestyleAsLightbox) { $previewArgs += '-cardPreviewLightbox' }
if ($BookLayoutOnly) { $previewArgs += '-collectionBookLayoutOnly' }
$previewProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $previewArgs -WindowStyle Hidden -PassThru
Write-Output "3D card isolated QA started (PID $($previewProcess.Id))."
$previewDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $previewProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $previewDeadline) { Stop-Process -Id $previewProcess.Id; throw "3D card QA timed out: $previewLog" }
    Start-Sleep -Seconds 2
    $previewProcess.Refresh()
}
if ($previewProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $previewLog -Pattern 'CARD PREVIEW 3D VALIDATION PASSED' -Quiet)) { throw "3D card QA failed: $previewLog" }
if ($InstallValidatedAssets) {
    foreach ($previewFile in $previewProtected) {
        $previewTarget = Join-Path $previewRoot $previewFile
        $previewCurrent = if (Test-Path -LiteralPath $previewTarget) { (Get-FileHash -LiteralPath $previewTarget).Hash } else { '' }
        if ($previewCurrent -ne $previewHashes[$previewFile]) { throw "Asset changed during QA; preserve current edits: $previewFile" }
    }
    foreach ($previewFile in $previewProtected) {
        $previewTarget = Join-Path $previewRoot $previewFile
        $previewSource = Join-Path $previewQa $previewFile
        if ($previewHashes[$previewFile] -ne '' -and $previewFile -eq 'Assets/Prefabs/UI/CollectionBook.prefab') {
            $previewBackup = Join-Path $previewOutput 'CollectionBook.before.prefab'
            if (-not (Test-Path -LiteralPath $previewBackup)) { Copy-Item -LiteralPath $previewTarget -Destination $previewBackup }
        }
        Copy-Item -LiteralPath $previewSource -Destination $previewTarget
        if ((Test-Path -LiteralPath ($previewSource+'.meta')) -and -not (Test-Path -LiteralPath ($previewTarget+'.meta'))) {
            Copy-Item -LiteralPath ($previewSource+'.meta') -Destination ($previewTarget+'.meta')
        }
    }
    $previewArt = 'Assets/Resources/JourneyUI/CardPreview3D'
    New-Item -ItemType Directory -Path (Join-Path $previewRoot $previewArt) -Force | Out-Null
    foreach ($previewFile in Get-ChildItem -LiteralPath (Join-Path $previewQa $previewArt) -File) {
        $previewTarget = Join-Path (Join-Path $previewRoot $previewArt) $previewFile.Name
        if (-not (Test-Path -LiteralPath $previewTarget)) { Copy-Item -LiteralPath $previewFile.FullName -Destination $previewTarget }
    }
    $previewArtMeta = Join-Path $previewRoot ($previewArt+'.meta')
    if (-not (Test-Path -LiteralPath $previewArtMeta)) { Copy-Item -LiteralPath (Join-Path $previewQa ($previewArt+'.meta')) -Destination $previewArtMeta }
    Write-Output 'Installed validated 3D card assets and book binding; existing card layout and metadata preserved.'
}
Get-Content -LiteralPath (Join-Path $previewOutput 'validation.txt')

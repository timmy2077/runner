param([switch]$InstallValidatedAssets)
$ErrorActionPreference = 'Stop'
$cardRoot = Split-Path -Parent $PSScriptRoot
$cardQa = Join-Path $cardRoot 'Logs/JourneyValidation/CollectionBookQA'
$cardOutput = Join-Path $cardRoot 'outputs/card-slot-upgrade'
New-Item -ItemType Directory -Path $cardQa,$cardOutput -Force | Out-Null
foreach ($cardFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $cardDestination = [IO.Path]::GetFullPath((Join-Path $cardQa $cardFolder))
    if (-not $cardDestination.StartsWith(([IO.Path]::GetFullPath($cardQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA destination outside workspace.' }
    & robocopy (Join-Path $cardRoot $cardFolder) $cardDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $cardFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Upgrade-CardSlot.cs') -Destination (Join-Path $cardQa 'Assets/Editor/CardSlotUpgrade.cs')
$cardPrefab = 'Assets/Prefabs/UI/CardSlot.prefab'
$cardBefore = (Get-FileHash -LiteralPath (Join-Path $cardRoot $cardPrefab)).Hash
$cardBook = Join-Path $cardRoot 'Assets/Prefabs/UI/CollectionBook.prefab'
$cardBookBefore = (Get-FileHash -LiteralPath $cardBook).Hash
$cardLog = Join-Path $cardOutput 'unity-validation.log'
$cardArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$cardQa+'"'),'-executeMethod','CardSlotUpgrade.Run','-logFile',('"'+$cardLog+'"'))
$cardProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $cardArgs -WindowStyle Hidden -PassThru
Write-Output "CardSlot QA started (PID $($cardProcess.Id))."
$cardDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $cardProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $cardDeadline) { Stop-Process -Id $cardProcess.Id; throw "CardSlot QA timed out: $cardLog" }
    Start-Sleep -Seconds 2
    $cardProcess.Refresh()
}
if ($cardProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $cardLog -Pattern 'CARD SLOT UPGRADE PASSED' -Quiet)) { throw "CardSlot QA failed: $cardLog" }
if ((Get-FileHash -LiteralPath $cardBook).Hash -ne $cardBookBefore) { throw 'Book changed during QA; do not install over newer work.' }
if ($InstallValidatedAssets) {
    if ((Get-FileHash -LiteralPath (Join-Path $cardRoot $cardPrefab)).Hash -ne $cardBefore) { throw 'CardSlot changed during QA; preserve newer edits.' }
    Copy-Item -LiteralPath (Join-Path $cardQa $cardPrefab) -Destination (Join-Path $cardRoot $cardPrefab)
    foreach ($cardAsset in @('Assets/Resources/JourneyCardSkinCatalog.asset','Assets/Resources/JourneyCardSkinCatalog.asset.meta')) {
        if (-not (Test-Path -LiteralPath (Join-Path $cardRoot $cardAsset))) {
            Copy-Item -LiteralPath (Join-Path $cardQa $cardAsset) -Destination (Join-Path $cardRoot $cardAsset)
        }
    }
    foreach ($cardMeta in Get-ChildItem -LiteralPath (Join-Path $cardQa 'Assets') -Filter '*.meta' -File -Recurse) {
        $cardRelative = $cardMeta.FullName.Substring($cardQa.Length+1)
        $cardTarget = Join-Path $cardRoot $cardRelative
        if (-not (Test-Path -LiteralPath $cardTarget) -and (Test-Path -LiteralPath $cardTarget.Substring(0,$cardTarget.Length-5))) {
            Copy-Item -LiteralPath $cardMeta.FullName -Destination $cardTarget
        }
    }
    Write-Output 'Installed validated CardSlot and missing catalog/metadata; existing book and fonts preserved.'
}
Get-Content -LiteralPath (Join-Path $cardOutput 'validation.txt')

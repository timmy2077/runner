param([switch]$BuildOnly)
$ErrorActionPreference = 'Stop'
$collectionRoot = Split-Path -Parent $PSScriptRoot
$collectionQaRoot = Join-Path $collectionRoot 'Logs/JourneyValidation/CollectionBookQA'
$collectionOutput = Join-Path $collectionRoot 'outputs/collection-book'
New-Item -ItemType Directory -Path $collectionQaRoot,$collectionOutput -Force | Out-Null
foreach ($collectionFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $collectionDestination = [IO.Path]::GetFullPath((Join-Path $collectionQaRoot $collectionFolder))
    $collectionBoundary = [IO.Path]::GetFullPath($collectionQaRoot).TrimEnd('\') + '\'
    if (-not $collectionDestination.StartsWith($collectionBoundary,[StringComparison]::OrdinalIgnoreCase)) { throw 'QA destination is outside the isolated project.' }
    & robocopy (Join-Path $collectionRoot $collectionFolder) $collectionDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $collectionFolder" }
}
$collectionMethod = if ($BuildOnly) { 'JourneyCollectionBookBuilder.BuildBatch' } else { 'JourneyCollectionBookValidation.Run' }
$collectionLog = Join-Path $collectionOutput 'unity-validation.log'
$collectionArguments = @('-batchmode','-projectPath',('"'+$collectionQaRoot+'"'),'-executeMethod',$collectionMethod,'-collectionBookOutput',('"'+$collectionOutput+'"'),'-logFile',('"'+$collectionLog+'"'))
$collectionProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $collectionArguments -WindowStyle Hidden -PassThru
Write-Output "Collection book build and validation started (PID $($collectionProcess.Id))."
$collectionDeadline = [DateTime]::UtcNow.AddMinutes(12)
while (-not $collectionProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $collectionDeadline) { Stop-Process -Id $collectionProcess.Id; throw "Collection book QA timed out. See $collectionLog" }
    Start-Sleep -Seconds 2
    $collectionProcess.Refresh()
}
if ($collectionProcess.ExitCode -ne 0) { throw "Collection book QA failed: $collectionLog" }
$collectionMarker = if ($BuildOnly) { 'COLLECTION BOOK CREATED AND CONNECTED' } else { 'COLLECTION BOOK VALIDATION PASSED' }
if (-not (Select-String -LiteralPath $collectionLog -Pattern $collectionMarker -Quiet)) { throw 'Unity exited without the collection book success marker.' }
foreach ($collectionAsset in @('Assets/Prefabs/UI/CollectionBook.prefab','Assets/Prefabs/UI/CollectionFlashcard.prefab','Assets/Resources/JourneyUIPrefabs.asset')) {
    Copy-Item -LiteralPath (Join-Path $collectionQaRoot $collectionAsset) -Destination (Join-Path $collectionRoot $collectionAsset)
    if (-not (Test-Path -LiteralPath (Join-Path $collectionRoot ($collectionAsset+'.meta')))) {
        Copy-Item -LiteralPath (Join-Path $collectionQaRoot ($collectionAsset+'.meta')) -Destination (Join-Path $collectionRoot ($collectionAsset+'.meta'))
    }
}
# Import metadata is copied only for this task's new assets and scripts.
foreach ($collectionMeta in Get-ChildItem -LiteralPath (Join-Path $collectionQaRoot 'Assets/Resources/JourneyUI/CollectionBook') -Filter '*.meta' -File) {
    $collectionTargetMeta = Join-Path $collectionRoot ('Assets/Resources/JourneyUI/CollectionBook/'+$collectionMeta.Name)
    if (Test-Path -LiteralPath $collectionTargetMeta) {
        $collectionSourceGuid = [regex]::Match([IO.File]::ReadAllText($collectionMeta.FullName),'(?m)^guid: (\w+)').Groups[1].Value
        $collectionTargetGuid = [regex]::Match([IO.File]::ReadAllText($collectionTargetMeta),'(?m)^guid: (\w+)').Groups[1].Value
        if ($collectionSourceGuid -ne $collectionTargetGuid) { throw "New art GUID changed during QA: $collectionTargetMeta" }
    }
    Copy-Item -LiteralPath $collectionMeta.FullName -Destination $collectionTargetMeta
}
foreach ($collectionNewPath in @('Assets/Resources/JourneyUI/CollectionBook','Assets/Script/Runtime/UI/JourneyCollectionBookView.cs','Assets/Script/Runtime/UI/JourneyCollectionCardView.cs','Assets/Editor/JourneyCollectionBookBuilder.cs','Assets/Editor/JourneyCollectionBookValidation.cs')) {
    $collectionMetaPath = $collectionNewPath+'.meta'
    if (-not (Test-Path -LiteralPath (Join-Path $collectionRoot $collectionMetaPath))) {
        Copy-Item -LiteralPath (Join-Path $collectionQaRoot $collectionMetaPath) -Destination (Join-Path $collectionRoot $collectionMetaPath)
    }
}
Write-Output $collectionMarker
Write-Output 'Installed CollectionBook.prefab and CollectionFlashcard.prefab; the original FlashcardCollection.prefab is preserved.'

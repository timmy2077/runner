$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$utf8 = [Text.UTF8Encoding]::new($false)
# Only metadata setup remains. The current project includes authored settings in version control.
foreach ($folder in @('Assets/Script', 'Assets/Editor')) {
    Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -Recurse -Filter *.cs -File | ForEach-Object {
        $metaPath = $_.FullName + '.meta'
        if (-not (Test-Path -LiteralPath $metaPath)) {
            $metadata = "fileFormatVersion: 2`nguid: $([Guid]::NewGuid().ToString('N'))`nMonoImporter:`n  externalObjects: {}`n  serializedVersion: 2`n  defaultReferences: []`n  executionOrder: 0`n  icon: {instanceID: 0}`n  userData:`n  assetBundleName:`n  assetBundleVariant:`n"
            [IO.File]::WriteAllText($metaPath, $metadata, $utf8)
        }
    }
}
foreach ($asset in @('LifeJourneySettings', 'JourneyDemonSettings', 'JourneyGenerationSettings', 'LifeEventSettings', 'JourneyRouteSettings')) {
    $assetPath = Join-Path $projectRoot ('Assets/Resources/' + $asset + '.asset')
    if (-not (Test-Path -LiteralPath $assetPath)) { throw "Missing current settings: $assetPath. Restore this authored resource from version control." }
}
Write-Output 'Current journey resources are present. Metadata setup completed; authored gameplay settings were preserved.'

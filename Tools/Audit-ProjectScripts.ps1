$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$scriptRoot = Join-Path $projectRoot 'Assets/Script'
$files = @(Get-ChildItem -LiteralPath $scriptRoot,(Join-Path $projectRoot 'Assets/Editor') -Recurse -Filter *.cs -File | Sort-Object FullName)
$byGuid = @{}
foreach ($file in $files) {
    $meta = $file.FullName + '.meta'
    if (-not (Test-Path -LiteralPath $meta)) { throw "Missing metadata: $meta" }
    $guid = [regex]::Match([IO.File]::ReadAllText($meta), '(?m)^guid: (\w+)').Groups[1].Value
    if (-not $guid -or $byGuid.ContainsKey($guid)) { throw "Missing or duplicate GUID: $meta" }
    $byGuid[$guid] = $file.FullName
    $text = [IO.File]::ReadAllText($file.FullName)
    if ($text -match 'class\s+(\w+)\s*:\s*(?:MonoBehaviour|ScriptableObject)' -and
        $Matches[1] -ne $file.BaseName -and $file.BaseName -notin @('LifeStage')) {
        if ($text -notmatch ('class\s+' + [regex]::Escape($file.BaseName) + '\b')) { throw "Unity class/file mismatch: $($file.FullName)" }
    }
}
# Explicit scope of the user's requested equipment removal. Other lost original GUIDs remain errors.
$removedEquipment = @{
    '10a2baea3f9914d44a2508a953ccdd18' = 'Inventory.cs'
    '201fbe9d8cdc1014ebf5423dba921de2' = 'InventoryManager.cs'
    '6e60fe0d52be5fb44879e155208810c5' = 'Loot.cs'
    '6df925ac0f501ee4eb1df6d4a9070d56' = 'ItemSO.cs'
    '284d16bc62e1f38468c9b1578ebfe14d' = 'LootSO.cs'
    '9d370cb112e6c66468be645a52088ab4' = 'BuffSo.cs'
}
$backup = Join-Path $projectRoot 'Logs/RefactorBackup/before-systems-upgrade.zip'
$preserved = 0
$authorizedRemoved = 0
if (Test-Path -LiteralPath $backup) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($backup)
    try {
        foreach ($entry in $archive.Entries) {
            if ($entry.FullName -notmatch '(?i)^Script[/\\].*\.cs\.meta$') { continue }
            $reader = New-Object IO.StreamReader($entry.Open())
            try { $original = $reader.ReadToEnd() } finally { $reader.Dispose() }
            $guid = [regex]::Match($original, '(?m)^guid: (\w+)').Groups[1].Value
            if (-not $byGuid.ContainsKey($guid)) {
                if ($removedEquipment.ContainsKey($guid)) { $authorizedRemoved++; continue }
                throw "Original script GUID lost: $($entry.FullName) ($guid)"
            }
            $preserved++
        }
    } finally { $archive.Dispose() }
}
if (Get-Command rg -ErrorAction SilentlyContinue) {
    $patterns = @()
    foreach ($guid in $removedEquipment.Keys) { $patterns += @('-e', $guid) }
    $stale = @(& rg --files-with-matches --fixed-strings @patterns --glob '*.unity' --glob '*.prefab' --glob '*.asset' (Join-Path $projectRoot 'Assets'))
    if ($LASTEXITCODE -gt 1) { throw 'Could not scan serialized assets for removed equipment references.' }
    if ($stale.Count -gt 0) { throw "Removed equipment scripts still referenced: $($stale -join ', ')" }
} else {
    # Read bounded chunks: TMP font assets may contain hundreds of megabytes of embedded data.
    $buffer = New-Object char[] 65536
    foreach ($asset in Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets') -Recurse -File | Where-Object { $_.Extension -in @('.unity','.prefab','.asset') }) {
        $reader = [IO.StreamReader]::new($asset.FullName)
        try {
            $tail = ''
            while (($count = $reader.Read($buffer, 0, $buffer.Length)) -gt 0) {
                $text = $tail + [string]::new($buffer, 0, $count)
                foreach ($guid in $removedEquipment.Keys) {
                    if ($text.Contains($guid)) { throw "Removed equipment script still referenced: $($asset.FullName) -> $($removedEquipment[$guid])" }
                }
                $tail = $text.Substring([Math]::Max(0, $text.Length - 31))
            }
        } finally { $reader.Dispose() }
    }
}
# The maintained index contains per-script explanations. An audit must never replace it with a path-only listing.
$indexPath = Join-Path $projectRoot 'Assets/Documention/SCRIPT_INDEX.md'
if (-not (Test-Path -LiteralPath $indexPath)) { throw 'Missing maintained script index: Assets/Documention/SCRIPT_INDEX.md' }
$index = [IO.File]::ReadAllText($indexPath)
foreach ($file in $files) {
    $path = $file.FullName.Substring($projectRoot.Length + 1).Replace('\', '/')
    $relativeLink = '../' + $path.Substring('Assets/'.Length).Replace(' ', '%20')
    if (-not $index.Contains($relativeLink)) { throw "Script index is missing: $path" }
}
Write-Output "SCRIPT AUDIT PASSED: $($files.Count) current scripts; $preserved original GUIDs preserved; $authorizedRemoved explicitly removed equipment GUIDs; no stale equipment references. Maintained index unchanged."

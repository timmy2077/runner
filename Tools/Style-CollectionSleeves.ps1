param([switch]$SyncCurrentStyle, [switch]$SyncLockedState)
$ErrorActionPreference = 'Stop'
if ($SyncCurrentStyle -and $SyncLockedState) { throw 'Choose one explicit migration.' }
$sleeveRoot = Split-Path -Parent $PSScriptRoot
$sleeveQa = Join-Path $sleeveRoot 'Logs/JourneyValidation/CollectionSleevesQA'
$sleeveOutput = Join-Path $sleeveRoot $(if ($SyncLockedState) { 'outputs/collection-locked-state' } elseif ($SyncCurrentStyle) { 'outputs/collection-style-sync' } else { 'outputs/collection-sleeves' })
$sleeveBook = 'Assets/Prefabs/UI/CollectionBook.prefab'
New-Item -ItemType Directory -Path $sleeveQa,$sleeveOutput -Force | Out-Null
$sleeveHash = (Get-FileHash -LiteralPath (Join-Path $sleeveRoot $sleeveBook)).Hash
Set-Content -LiteralPath (Join-Path $sleeveOutput 'source-book.sha256') -Value $sleeveHash
foreach ($sleeveFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $sleeveDestination = [IO.Path]::GetFullPath((Join-Path $sleeveQa $sleeveFolder))
    if (-not $sleeveDestination.StartsWith(([IO.Path]::GetFullPath($sleeveQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA destination outside workspace.' }
    & robocopy (Join-Path $sleeveRoot $sleeveFolder) $sleeveDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $sleeveFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Style-CollectionSleeves.cs') -Destination (Join-Path $sleeveQa 'Assets/Editor/CollectionSleeveAuthoring.cs')
if ($SyncCurrentStyle) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Sync-CollectionBookStyle.cs') -Destination (Join-Path $sleeveQa 'Assets/Editor/CollectionBookStyleSync.cs') }
if ($SyncLockedState) { Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Sync-CollectionLockedState.cs') -Destination (Join-Path $sleeveQa 'Assets/Editor/CollectionLockedStateSync.cs') }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-CardPreview3D.cs') -Destination (Join-Path $sleeveQa 'Assets/Editor/CardPreview3DValidation.cs')
function Invoke-SleeveUnity([string]$method,[string]$logName,[string]$marker) {
    $sleeveLog = Join-Path $sleeveOutput $logName
    $sleeveArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$sleeveQa+'"'),'-executeMethod',$method,'-cardPreviewOutput',('"'+$sleeveOutput+'"'),'-logFile',('"'+$sleeveLog+'"'))
    if ($SyncCurrentStyle) { $sleeveArgs += @('-collectionBookStyleSynced','-collectionBookLayoutOnly') }
    if ($SyncLockedState) { $sleeveArgs += @('-collectionLockedStateSynced','-collectionBookLayoutOnly') }
    $sleeveProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $sleeveArgs -WindowStyle Hidden -PassThru
    Write-Output "$method started in isolated project (PID $($sleeveProcess.Id))."
    $sleeveDeadline = [DateTime]::UtcNow.AddMinutes(10)
    while (-not $sleeveProcess.HasExited) {
        if ([DateTime]::UtcNow -gt $sleeveDeadline) { Stop-Process -Id $sleeveProcess.Id; throw "Isolated authoring timed out: $sleeveLog" }
        Start-Sleep -Seconds 2
        $sleeveProcess.Refresh()
    }
    if ($sleeveProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $sleeveLog -Pattern $marker -Quiet)) { throw "Isolated Unity failed: $sleeveLog" }
}
if ($SyncLockedState) { Invoke-SleeveUnity 'CollectionLockedStateSync.Run' 'unity-authoring.log' 'COLLECTION LOCKED STATE SYNC PASSED' }
elseif ($SyncCurrentStyle) { Invoke-SleeveUnity 'CollectionBookStyleSync.Run' 'unity-authoring.log' 'COLLECTION BOOK STYLE SYNC PASSED' }
else { Invoke-SleeveUnity 'CollectionSleeveAuthoring.Run' 'unity-authoring.log' 'COLLECTION SLEEVE AUTHORING PASSED' }
Invoke-SleeveUnity 'CardPreview3DValidation.Run' 'unity-validation.log' 'CARD PREVIEW 3D VALIDATION PASSED'
if ((Get-FileHash -LiteralPath (Join-Path $sleeveRoot $sleeveBook)).Hash -ne $sleeveHash) { throw 'Source book changed during QA; preserve current edits.' }
Copy-Item -LiteralPath (Join-Path $sleeveQa $sleeveBook) -Destination (Join-Path $sleeveOutput 'CollectionBook.validated.prefab')
Get-Content -LiteralPath (Join-Path $sleeveOutput 'validation.txt')
Write-Output 'Validated prefab exported for visual review; source prefab has not been overwritten.'

param([ValidateSet('Create','Reorient','Restyle')][string]$Operation = 'Create')
$ErrorActionPreference = 'Stop'
$sampleRoot = Split-Path -Parent $PSScriptRoot
$sampleQa = Join-Path $sampleRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$sampleOutput = Join-Path $sampleRoot $(if ($Operation -eq 'Restyle') { 'outputs/childhood-obstacle-restyle' } elseif ($Operation -eq 'Reorient') { 'outputs/childhood-chunk01-vertical' } else { 'outputs/childhood-chunk01' })
$sampleSource = Join-Path $sampleRoot 'Assets/Prefabs/StageMaps/Childhood/Chunk01.prefab'
New-Item -ItemType Directory -Path $sampleOutput -Force | Out-Null
$sampleHash = (Get-FileHash -LiteralPath $sampleSource).Hash
$sampleMetaHash = (Get-FileHash -LiteralPath ($sampleSource + '.meta')).Hash
@{ prefab = $sampleHash; meta = $sampleMetaHash } | ConvertTo-Json | Set-Content (Join-Path $sampleOutput 'source-hashes.json')
Copy-Item -LiteralPath $sampleSource -Destination (Join-Path $sampleOutput 'Chunk01.before.prefab')
Copy-Item -LiteralPath ($sampleSource + '.meta') -Destination (Join-Path $sampleOutput 'Chunk01.before.prefab.meta')
foreach ($sampleFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $sampleTarget = [IO.Path]::GetFullPath((Join-Path $sampleQa $sampleFolder))
    if (-not $sampleTarget.StartsWith(([IO.Path]::GetFullPath($sampleQa).TrimEnd('\') + '\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA target outside intended folder.' }
    & robocopy (Join-Path $sampleRoot $sampleFolder) $sampleTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $sampleFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-ChildhoodSample.cs') -Destination (Join-Path $sampleQa 'Assets/Editor/ChildhoodSampleWorkshop.cs')
$sampleLog = Join-Path $sampleOutput 'unity-validation.log'
$sampleMethod = if ($Operation -eq 'Restyle') { 'ChildhoodSampleWorkshop.Restyle' } elseif ($Operation -eq 'Reorient') { 'ChildhoodSampleWorkshop.Reorient' } else { 'ChildhoodSampleWorkshop.Run' }
$sampleArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$sampleQa+'"'),'-executeMethod',$sampleMethod,'-childhoodOutput',('"'+$sampleOutput+'"'),'-logFile',('"'+$sampleLog+'"'))
$sampleProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $sampleArgs -WindowStyle Hidden -PassThru
Write-Output "Childhood sample isolated authoring and QA started (PID $($sampleProcess.Id))."
$sampleDeadline = [DateTime]::UtcNow.AddMinutes(8)
while (-not $sampleProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $sampleDeadline) { Stop-Process -Id $sampleProcess.Id; throw "Childhood QA timeout: $sampleLog" }
    Start-Sleep -Seconds 2
    $sampleProcess.Refresh()
}
if ($sampleProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $sampleLog -Pattern '^CHILDHOOD SAMPLE PASSED' -Quiet)) { throw "Childhood sample QA failed: $sampleLog" }
if ((Get-FileHash -LiteralPath $sampleSource).Hash -ne $sampleHash -or (Get-FileHash -LiteralPath ($sampleSource + '.meta')).Hash -ne $sampleMetaHash) { throw 'Source edited during QA: installation stopped.' }
Get-Content -LiteralPath (Join-Path $sampleOutput 'validation.txt')
# Installation is deliberate and separate after screenshots have been reviewed.

$ErrorActionPreference = 'Stop'
$replacementRoot = Split-Path -Parent $PSScriptRoot
$replacementQa = Join-Path $replacementRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$replacementOutput = Join-Path $replacementRoot 'outputs/childhood-book-castle-update'
foreach ($replacementFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $replacementTarget = [IO.Path]::GetFullPath((Join-Path $replacementQa $replacementFolder))
    if (-not $replacementTarget.StartsWith(([IO.Path]::GetFullPath($replacementQa).TrimEnd('\') + '\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA copy target outside intended folder.' }
    & robocopy (Join-Path $replacementRoot $replacementFolder) $replacementTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $replacementFolder" }
}
$replacementPlan = Get-Content (Join-Path $replacementOutput 'plan.json') -Raw | ConvertFrom-Json
foreach ($replacementItem in $replacementPlan.items) {
    Copy-Item -LiteralPath (Join-Path $replacementOutput ('Prepared/' + [IO.Path]::GetFileName($replacementItem.path))) -Destination (Join-Path $replacementQa $replacementItem.path)
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-ChildhoodSample.cs') -Destination (Join-Path $replacementQa 'Assets/Editor/ChildhoodSampleWorkshop.cs')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-BookCastleReplacement.cs') -Destination (Join-Path $replacementQa 'Assets/Editor/BookCastleReplacementQA.cs')
$replacementArgs = @('-batchmode','-job-worker-count','2','-projectPath',('"'+$replacementQa+'"'),'-executeMethod','BookCastleReplacementQA.Run','-childhoodOutput',('"'+$replacementOutput+'"'),'-logFile',('"'+(Join-Path $replacementOutput 'unity-validation.log')+'"'))
$replacementProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $replacementArgs -WindowStyle Hidden -PassThru
Write-Output "Isolated texture verification started: PID $($replacementProcess.Id)"
$replacementProcess.WaitForExit()
if ($replacementProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath (Join-Path $replacementOutput 'unity-validation.log') -Pattern '^CHILDHOOD PREVIEW PASSED' -Quiet)) { throw 'Texture verification failed; inspect unity-validation.log.' }
Get-Content -LiteralPath (Join-Path $replacementOutput 'validation.txt')

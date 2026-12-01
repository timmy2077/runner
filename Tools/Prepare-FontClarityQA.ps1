$ErrorActionPreference = 'Stop'
$fontRoot = Split-Path -Parent $PSScriptRoot
$fontQa = Join-Path $fontRoot 'Logs/JourneyValidation/SettingsReferenceQA'
foreach ($fontFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    & robocopy (Join-Path $fontRoot $fontFolder) (Join-Path $fontQa $fontFolder) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $fontFolder" }
}
# These are obsolete, isolated copies of earlier one-off authors, not project assets.
foreach ($fontOldTool in @('MainMenuReferenceAuthoring.cs','SettingsReferenceAuthoring.cs','PauseReferenceAuthoring.cs')) {
    $fontOldPath = Join-Path $fontQa ('Assets/Editor/'+$fontOldTool)
    if (Test-Path -LiteralPath $fontOldPath) { Remove-Item -LiteralPath $fontOldPath }
    if (Test-Path -LiteralPath ($fontOldPath+'.meta')) { Remove-Item -LiteralPath ($fontOldPath+'.meta') }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-UIFontAssets.cs') -Destination (Join-Path $fontQa 'Assets/Editor/UIFontAssetPreparation.cs')
Copy-Item -LiteralPath (Join-Path $fontRoot 'outputs/font-clarity/font-corpus.txt') -Destination (Join-Path $fontQa 'font-corpus.txt')
$fontArgs = @('-batchmode','-projectPath',('"'+$fontQa+'"'),'-executeMethod','UIFontAssetPreparation.Run','-logFile',('"'+(Join-Path $fontRoot 'outputs/font-clarity/prepare.log')+'"'))
$fontProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $fontArgs -WindowStyle Hidden -PassThru
Write-Output "Font preparation PID $($fontProcess.Id)"

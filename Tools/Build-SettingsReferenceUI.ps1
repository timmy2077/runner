param([switch]$AddAudioSliders,[switch]$ApplyOchreTheme)
$ErrorActionPreference = 'Stop'
$settingsRoot = Split-Path -Parent $PSScriptRoot
$settingsQaRoot = Join-Path $settingsRoot 'Logs/JourneyValidation/SettingsReferenceQA'
$settingsOutput = Join-Path $settingsRoot 'outputs/settings-ui'
New-Item -ItemType Directory -Path $settingsQaRoot,$settingsOutput -Force | Out-Null
foreach ($settingsFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $settingsDestination = [IO.Path]::GetFullPath((Join-Path $settingsQaRoot $settingsFolder))
    $settingsBoundary = [IO.Path]::GetFullPath($settingsQaRoot).TrimEnd('\') + '\'
    if (-not $settingsDestination.StartsWith($settingsBoundary,[StringComparison]::OrdinalIgnoreCase)) { throw 'QA path outside isolated project.' }
    & robocopy (Join-Path $settingsRoot $settingsFolder) $settingsDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $settingsFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-SettingsReferenceUI.cs') -Destination (Join-Path $settingsQaRoot 'Assets/Editor/SettingsReferenceAuthoring.cs')
$settingsBackup = Join-Path $settingsOutput 'SettingsPanel.before.prefab'
if (-not (Test-Path -LiteralPath $settingsBackup)) {
    Copy-Item -LiteralPath (Join-Path $settingsRoot 'Assets/Prefabs/UI/SettingsPanel.prefab') -Destination $settingsBackup
}
$settingsLog = Join-Path $settingsOutput 'unity-authoring.log'
$settingsArguments = @('-batchmode','-projectPath',('"'+$settingsQaRoot+'"'),'-executeMethod','SettingsReferenceAuthoring.Run','-settingsOutput',('"'+$settingsOutput+'"'),'-logFile',('"'+$settingsLog+'"'))
if ($AddAudioSliders) { $settingsArguments += '-addAudioSliders' }
if ($ApplyOchreTheme) { $settingsArguments += '-applyOchreTheme' }
$settingsProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $settingsArguments -WindowStyle Hidden -PassThru
Write-Output "Settings visual authoring started (PID $($settingsProcess.Id))."
$settingsDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $settingsProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $settingsDeadline) { Stop-Process -Id $settingsProcess.Id; throw "Settings authoring timed out: $settingsLog" }
    Start-Sleep -Seconds 2
    $settingsProcess.Refresh()
}
if ($settingsProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $settingsLog -Pattern 'SETTINGS REFERENCE UI PASSED' -Quiet)) { throw "Settings authoring failed: $settingsLog" }
$settingsPrefab = 'Assets/Prefabs/UI/SettingsPanel.prefab'
Copy-Item -LiteralPath (Join-Path $settingsQaRoot $settingsPrefab) -Destination (Join-Path $settingsRoot $settingsPrefab)
$settingsArt = 'Assets/Resources/JourneyUI/SettingsReference'
Copy-Item -LiteralPath (Join-Path $settingsQaRoot ($settingsArt+'.meta')) -Destination (Join-Path $settingsRoot ($settingsArt+'.meta'))
foreach ($settingsMeta in Get-ChildItem -LiteralPath (Join-Path $settingsQaRoot $settingsArt) -Filter '*.meta' -File) {
    Copy-Item -LiteralPath $settingsMeta.FullName -Destination (Join-Path $settingsRoot ($settingsArt+'/'+$settingsMeta.Name))
}
Write-Output 'SETTINGS REFERENCE UI PASSED: installed visual prefab and sprite metadata; runtime scripts unchanged.'

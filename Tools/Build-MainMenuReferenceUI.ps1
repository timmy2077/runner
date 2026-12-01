param([switch]$UpgradeMenuText)
$ErrorActionPreference = 'Stop'
$menuRoot = Split-Path -Parent $PSScriptRoot
$menuQa = Join-Path $menuRoot 'Logs/JourneyValidation/SettingsReferenceQA'
$menuOutput = Join-Path $menuRoot 'outputs/main-menu'
$menuPrefab = 'Assets/Prefabs/UI/MainMenu.prefab'
New-Item -ItemType Directory -Path $menuQa,$menuOutput -Force | Out-Null
$menuHash = (Get-FileHash -LiteralPath (Join-Path $menuRoot $menuPrefab)).Hash
$menuBackup = Join-Path $menuOutput 'MainMenu.before.prefab'
if (-not (Test-Path -LiteralPath $menuBackup)) { Copy-Item -LiteralPath (Join-Path $menuRoot $menuPrefab) -Destination $menuBackup }
foreach ($menuFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $menuDestination = [IO.Path]::GetFullPath((Join-Path $menuQa $menuFolder))
    if (-not $menuDestination.StartsWith(([IO.Path]::GetFullPath($menuQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)) { throw 'QA path outside workspace.' }
    & robocopy (Join-Path $menuRoot $menuFolder) $menuDestination /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $menuFolder" }
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-MainMenuReferenceUI.cs') -Destination (Join-Path $menuQa 'Assets/Editor/MainMenuReferenceAuthoring.cs')
$menuLog = Join-Path $menuOutput 'unity-authoring.log'
$menuArgs = @('-batchmode','-projectPath',('"'+$menuQa+'"'),'-executeMethod','MainMenuReferenceAuthoring.Run','-menuOutput',('"'+$menuOutput+'"'),'-logFile',('"'+$menuLog+'"'))
if ($UpgradeMenuText) { $menuArgs += '-upgradeMenuText' }
$menuProcess = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $menuArgs -WindowStyle Hidden -PassThru
Write-Output "Main menu authoring started (PID $($menuProcess.Id))."
$menuDeadline = [DateTime]::UtcNow.AddMinutes(10)
while (-not $menuProcess.HasExited) {
    if ([DateTime]::UtcNow -gt $menuDeadline) { Stop-Process -Id $menuProcess.Id; throw "Main menu authoring timed out: $menuLog" }
    Start-Sleep -Seconds 2
    $menuProcess.Refresh()
}
if ($menuProcess.ExitCode -ne 0 -or -not (Select-String -LiteralPath $menuLog -Pattern 'MAIN MENU REFERENCE UI PASSED' -Quiet)) { throw "Main menu authoring failed: $menuLog" }
if ((Get-FileHash -LiteralPath (Join-Path $menuRoot $menuPrefab)).Hash -ne $menuHash) { throw 'MainMenu changed during authoring; newer edits preserved.' }
Copy-Item -LiteralPath (Join-Path $menuQa $menuPrefab) -Destination (Join-Path $menuRoot $menuPrefab)
$menuArt = 'Assets/Resources/JourneyUI/MainMenuReference'
Copy-Item -LiteralPath (Join-Path $menuQa ($menuArt+'.meta')) -Destination (Join-Path $menuRoot ($menuArt+'.meta'))
foreach ($menuMeta in Get-ChildItem -LiteralPath (Join-Path $menuQa $menuArt) -Filter '*.meta' -File) {
    Copy-Item -LiteralPath $menuMeta.FullName -Destination (Join-Path $menuRoot ($menuArt+'/'+$menuMeta.Name))
}
$menuFont = Join-Path $menuQa ($menuArt+'/MainMenuHandwritingSDF.asset')
if (Test-Path -LiteralPath $menuFont) { Copy-Item -LiteralPath $menuFont -Destination (Join-Path $menuRoot ($menuArt+'/MainMenuHandwritingSDF.asset')) }
Write-Output 'MAIN MENU REFERENCE UI PASSED: installed MainMenu and sprite metadata with original prefab GUID.'

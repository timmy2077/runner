$ErrorActionPreference='Stop'
$windRoot=Split-Path -Parent $PSScriptRoot
$windQa=Join-Path $windRoot 'Logs/JourneyValidation/FirstIntroductionScrollQA'
$windOutput=Join-Path $windRoot 'outputs/menu-wind'
$windPrefab='Assets/Prefabs/UI/MainMenu.prefab'
New-Item -ItemType Directory -Path $windQa,$windOutput -Force | Out-Null
$windHash=(Get-FileHash -LiteralPath (Join-Path $windRoot $windPrefab)).Hash
foreach($windFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $windTarget=[IO.Path]::GetFullPath((Join-Path $windQa $windFolder))
    if(-not $windTarget.StartsWith(([IO.Path]::GetFullPath($windQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside workspace.'}
    & robocopy (Join-Path $windRoot $windFolder) $windTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw 'QA copy failed.'}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Add-MenuWind.cs') -Destination (Join-Path $windQa 'Assets/Editor/MenuWindAuthoring.cs')
$windLog=Join-Path $windOutput 'unity-validation.log'
$windArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$windQa+'"'),'-executeMethod','MenuWindAuthoring.Run','-logFile',('"'+$windLog+'"'))
$windProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $windArgs -WindowStyle Hidden -PassThru
Write-Output "Menu breeze QA started (PID $($windProcess.Id))."
$windDeadline=[DateTime]::UtcNow.AddMinutes(10)
while(-not $windProcess.HasExited){
    if([DateTime]::UtcNow -gt $windDeadline){Stop-Process -Id $windProcess.Id;throw 'Menu breeze QA timeout.'}
    Start-Sleep -Seconds 2;$windProcess.Refresh()
}
if($windProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath $windLog -Pattern 'MENU WIND PASSED' -Quiet)){throw "Menu breeze QA failed: $windLog"}
if((Get-FileHash -LiteralPath (Join-Path $windRoot $windPrefab)).Hash -ne $windHash){throw 'MainMenu changed during QA; user edits preserved.'}
Copy-Item -LiteralPath (Join-Path $windQa $windPrefab) -Destination (Join-Path $windRoot $windPrefab)
foreach($windName in @('MenuTagBreeze.anim','MenuTagBreeze.anim.meta','MenuTagBreeze.controller','MenuTagBreeze.controller.meta')){
    $windAsset='Assets/Resources/JourneyUI/MainMenuReference/'+$windName
    if(-not(Test-Path -LiteralPath (Join-Path $windRoot $windAsset))){Copy-Item -LiteralPath (Join-Path $windQa $windAsset) -Destination (Join-Path $windRoot $windAsset)}
}
Get-Content -LiteralPath (Join-Path $windOutput 'validation.txt')

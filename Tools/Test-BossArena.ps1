$ErrorActionPreference='Stop'
$arenaRoot=Split-Path -Parent $PSScriptRoot
$arenaQa=Join-Path $arenaRoot 'Logs/JourneyValidation/StageMapCleanupQA'
$arenaOutput=Join-Path $arenaRoot 'outputs/boss-arena'
New-Item -ItemType Directory -Path $arenaQa,$arenaOutput -Force | Out-Null
$arenaBaseline=@{}
Get-ChildItem (Join-Path $arenaRoot 'Assets') -Recurse -File | ForEach-Object {
    $arenaRelative=$_.FullName.Substring($arenaRoot.Length+1).Replace('\','/')
    if($arenaRelative -match '^Assets/(Scenes|Prefabs/UI|Prefabs/StageMaps|Resources|Animation/Boss|Art/Boss)') {
        $arenaBaseline[$arenaRelative]=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
    }
}
$arenaBaseline | ConvertTo-Json | Set-Content (Join-Path $arenaOutput 'source-hashes.json')
foreach($arenaFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')) {
    $arenaTarget=[IO.Path]::GetFullPath((Join-Path $arenaQa $arenaFolder))
    if(-not $arenaTarget.StartsWith(([IO.Path]::GetFullPath($arenaQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA target outside intended folder.'}
    & robocopy (Join-Path $arenaRoot $arenaFolder) $arenaTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA copy failed: $arenaFolder"}
}
New-Item -ItemType Directory -Path (Join-Path $arenaQa 'Assets/Art/Boss') -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $arenaOutput 'MediumWhirlwind.png') -Destination (Join-Path $arenaQa 'Assets/Art/Boss/MediumWhirlwind.png')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Configure-BossArena.cs') -Destination (Join-Path $arenaQa 'Assets/Editor/BossArenaConfiguration.cs')
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Validate-BossArena.cs') -Destination (Join-Path $arenaQa 'Assets/Editor/BossArenaValidation.cs')
$arenaArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$arenaQa+'"'),'-executeMethod','BossArenaConfiguration.Run','-bossArenaOutput',('"'+$arenaOutput+'"'),'-logFile',('"'+(Join-Path $arenaOutput 'unity-validation.log')+'"'))
$arenaProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $arenaArgs -WindowStyle Hidden -PassThru
Write-Output "Boss arena isolated configuration and runtime validation started (PID $($arenaProcess.Id))."
$arenaProcess.WaitForExit()
if($arenaProcess.ExitCode -ne 0 -or -not(Select-String -LiteralPath (Join-Path $arenaOutput 'unity-validation.log') -Pattern '^BOSS ARENA PASSED' -Quiet)){throw 'Boss arena validation failed; inspect outputs/boss-arena/unity-validation.log.'}
Get-Content -LiteralPath (Join-Path $arenaOutput 'validation.txt')

$ErrorActionPreference='Stop'
$layoutRoot=Split-Path -Parent $PSScriptRoot
$layoutQa=Join-Path $layoutRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$layoutOutput=Join-Path $layoutRoot 'outputs/infancy-selected-layout'
if(Test-Path (Join-Path $layoutRoot 'Assets/Prefabs/Obstacles/Infancy/Household')){throw 'Existing authored prefabs must be preserved.'}
if(Test-Path (Join-Path $layoutQa 'Temp/UnityLockfile')){
    $layoutLock=[IO.File]::Open((Join-Path $layoutQa 'Temp/UnityLockfile'),'Open','ReadWrite','None')
    $layoutLock.Dispose()
}
New-Item -ItemType Directory -Force -Path $layoutOutput | Out-Null
$layoutHashes=@{}
foreach($layoutFolder in @('Assets/Prefabs/StageMaps/Infancy','Assets/Prefabs/Obstacles/Infancy','Assets/Art/Obstacles/Infancy')){
    Get-ChildItem -LiteralPath (Join-Path $layoutRoot $layoutFolder) -Recurse -File | ForEach-Object {$layoutHashes[$_.FullName.Substring($layoutRoot.Length+1)]=(Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash}
}
$layoutHashes | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $layoutOutput 'source-hashes.json')
foreach($layoutFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $layoutTarget=[IO.Path]::GetFullPath((Join-Path $layoutQa $layoutFolder))
    if(-not $layoutTarget.StartsWith(([IO.Path]::GetFullPath($layoutQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project.'}
    & robocopy (Join-Path $layoutRoot $layoutFolder) $layoutTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $layoutFolder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-InfancySelectedLayout.cs') -Destination (Join-Path $layoutQa 'Assets/Editor/InfancySelectedLayoutWorkshop.cs')
$layoutArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$layoutQa+'"'),'-executeMethod','InfancySelectedLayoutWorkshop.Run','-infancyLayoutOutput',('"'+$layoutOutput+'"'),'-logFile',('"'+(Join-Path $layoutOutput 'unity-validation.log')+'"'))
$layoutProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $layoutArgs -WindowStyle Hidden -PassThru
Write-Output "Isolated Unity layout QA launched: PID $($layoutProcess.Id)"

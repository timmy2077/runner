$ErrorActionPreference='Stop'
$f8Root=Split-Path -Parent $PSScriptRoot
$f8Qa=Join-Path $f8Root 'Logs/JourneyValidation/AudioIntegrationQA'
$f8Out=Join-Path $f8Root 'outputs/f8-flashcard-unlock'
New-Item -ItemType Directory -Path $f8Out -Force | Out-Null
if(Test-Path (Join-Path $f8Qa 'Temp/UnityLockfile')){
    $f8Lock=[IO.File]::Open((Join-Path $f8Qa 'Temp/UnityLockfile'),'Open','ReadWrite','None');$f8Lock.Dispose()
}
foreach($f8Folder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $f8Target=[IO.Path]::GetFullPath((Join-Path $f8Qa $f8Folder))
    if(-not $f8Target.StartsWith(([IO.Path]::GetFullPath($f8Qa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project'}
    & robocopy (Join-Path $f8Root $f8Folder) $f8Target /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "QA mirror failed: $f8Folder"}
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Test-F8Flashcards.cs') -Destination (Join-Path $f8Qa 'Assets/Editor/F8FlashcardsValidation.cs')
$f8Args=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$f8Qa+'"'),'-executeMethod','F8FlashcardsValidation.Run','-f8FlashcardsOutput',('"'+$f8Out+'"'),'-logFile',('"'+(Join-Path $f8Out 'unity-validation.log')+'"'))
$f8Process=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $f8Args -WindowStyle Hidden -PassThru
Write-Output "F8 flashcard isolated test started: PID $($f8Process.Id)"

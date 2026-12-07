$ErrorActionPreference='Stop'
$cardsRoot=Split-Path -Parent $PSScriptRoot
$cardsQa=Join-Path $cardsRoot 'Logs/JourneyValidation/AudioIntegrationQA'
$cardsOut=Join-Path $cardsRoot 'outputs/character-flashcards'
if(Test-Path (Join-Path $cardsQa 'Temp/UnityLockfile')){
    $cardsLock=[IO.File]::Open((Join-Path $cardsQa 'Temp/UnityLockfile'),'Open','ReadWrite','None');$cardsLock.Dispose()
}
$cardsProtected=@{}
foreach($cardsPath in @('Assets/Prefabs/UI/CardSlot.prefab','Assets/Prefabs/UI/CollectionBook.prefab','Assets/Prefabs/UI/CardPreview3D.prefab','Assets/Resources/JourneyRouteSettings.asset','Assets/Resources/JourneyCardSkinCatalog.asset')){
    $cardsProtected[$cardsPath]=(Get-FileHash -LiteralPath (Join-Path $cardsRoot $cardsPath)).Hash
}
$cardsProtected|ConvertTo-Json|Set-Content -Encoding UTF8 (Join-Path $cardsOut 'protected-hashes.json')
foreach($cardsFolder in @('Assets','Packages','ProjectSettings','Library/PackageCache')){
    $cardsTarget=[IO.Path]::GetFullPath((Join-Path $cardsQa $cardsFolder))
    if(-not $cardsTarget.StartsWith(([IO.Path]::GetFullPath($cardsQa).TrimEnd('\')+'\'),[StringComparison]::OrdinalIgnoreCase)){throw 'QA destination outside isolated project'}
    & robocopy (Join-Path $cardsRoot $cardsFolder) $cardsTarget /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Mirror failed: $cardsFolder"}
}
Copy-Item -LiteralPath (Join-Path $cardsOut 'Prepared/Assets/Resources/JourneyUI/CardDeck/CharacterCards') -Destination (Join-Path $cardsQa 'Assets/Resources/JourneyUI/CardDeck/CharacterCards') -Recurse
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-CharacterFlashcards.cs') -Destination (Join-Path $cardsQa 'Assets/Editor/CharacterFlashcardWorkshop.cs')
$cardsArgs=@('-batchmode','-job-worker-count','2','-projectPath',('"'+$cardsQa+'"'),'-executeMethod','CharacterFlashcardWorkshop.Run','-characterCardsOutput',('"'+$cardsOut+'"'),'-logFile',('"'+(Join-Path $cardsOut 'unity-validation.log')+'"'))
$cardsProcess=Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $cardsArgs -WindowStyle Hidden -PassThru
Write-Output "Character flashcard QA started: PID $($cardsProcess.Id)"

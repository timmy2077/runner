param([switch]$Compact, [switch]$LaneRays, [switch]$ObstacleLanes, [switch]$ChunkEdges, [switch]$MobileLayout, [switch]$EventCards, [switch]$BuildEventUI, [switch]$BuildScreens, [switch]$UIScreens, [switch]$BoyActions, [switch]$BoyJump, [switch]$StageAnimations, [string]$QaDirectory = 'SystemQA')
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$qaRoot = Join-Path $projectRoot ('Logs/JourneyValidation/' + $QaDirectory)
if ($BoyActions -or $BoyJump -or $StageAnimations) { $qaRoot = Join-Path $projectRoot 'Logs/JourneyValidation/BoyActionsQA' }
$outputRoot = Join-Path $projectRoot 'outputs/character-clarity'
if ($Compact) { $outputRoot = Join-Path $outputRoot 'compact256' }
if ($LaneRays) { $outputRoot = Join-Path $projectRoot 'outputs/lane-rays' }
if ($ObstacleLanes) { $outputRoot = Join-Path $projectRoot 'outputs/obstacle-lanes' }
if ($ChunkEdges) { $outputRoot = Join-Path $projectRoot 'outputs/chunk-edges' }
if ($MobileLayout) { $outputRoot = Join-Path $projectRoot 'outputs/mobile-layout' }
if ($EventCards) { $outputRoot = Join-Path $projectRoot 'outputs/event-choice-ui' }
if ($BuildEventUI) { $outputRoot = Join-Path $projectRoot 'outputs/event-choice-ui/prefab-build' }
if ($BuildScreens -or $UIScreens) { $outputRoot = Join-Path $projectRoot 'outputs/ui-prefabs' }
if ($BoyActions) { $outputRoot = Join-Path $projectRoot 'outputs/boy-actions' }
if ($BoyJump) { $outputRoot = Join-Path $projectRoot 'outputs/boy-actions/jump-regression' }
if ($StageAnimations) { $outputRoot = Join-Path $projectRoot 'outputs/six-stage-animation' }
New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
New-Item -ItemType Directory -Path $qaRoot -Force | Out-Null
foreach ($folder in @('Assets', 'Packages', 'ProjectSettings', 'Library/PackageCache')) {
    $qaDestination = [IO.Path]::GetFullPath((Join-Path $qaRoot $folder))
    $qaBoundary = [IO.Path]::GetFullPath($qaRoot).TrimEnd('\') + '\'
    if (-not $qaDestination.StartsWith($qaBoundary, [StringComparison]::OrdinalIgnoreCase)) {
        throw "QA mirror destination is outside the isolated test project: $qaDestination"
    }
    # Remove stale copies of moved assets only inside the isolated project, preserving Unity GUIDs.
    & robocopy (Join-Path $projectRoot $folder) $qaDestination /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "QA copy failed: $folder" }
}
$qaLog = Join-Path $outputRoot 'unity-validation.log'
$method = if ($Compact) { 'JourneyCharacterClarityValidation.RunCompact' } else { 'JourneyCharacterClarityValidation.Run' }
if ($LaneRays) { $method = 'JourneyLaneRailsValidation.Run' }
if ($ObstacleLanes) { $method = 'JourneyObstacleLaneValidation.Run' }
if ($ChunkEdges) { $method = 'JourneyChunkEdgesValidation.Run' }
if ($MobileLayout) { $method = 'JourneyMobileLayoutValidation.Run' }
if ($EventCards) { $method = 'JourneyEventCardValidation.Run' }
if ($BuildEventUI) { $method = 'JourneyEventPanelPrefabBuilder.BuildBatch' }
if ($BuildScreens) { $method = 'JourneyUIPrefabBuilder.BuildBatch' }
if ($UIScreens) { $method = 'JourneyUIPrefabValidation.Run' }
if ($BoyActions) { $method = 'BoyActionsValidation.Run' }
if ($BoyJump) { $method = 'BoyJumpValidation.RunPlaytest' }
if ($StageAnimations) { $method = 'JourneyStageAnimationValidation.Run' }
$arguments = @('-batchmode', '-projectPath', ('"' + $qaRoot + '"'),
    '-executeMethod', $method,
    '-characterClarityOutput', ('"' + $outputRoot + '"'), '-logFile', ('"' + $qaLog + '"'))
if ($BoyJump) { $arguments += @('-boyJumpOutput', ('"' + $outputRoot + '"')) }
$process = Start-Process -FilePath 'C:/Program Files/Unity 2022.3.62f1/Editor/Unity.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
Write-Output "Character render validation started (PID $($process.Id))."
$deadline = [DateTime]::UtcNow.AddMinutes(6)
while (-not $process.HasExited) {
    if ([DateTime]::UtcNow -gt $deadline) { Stop-Process -Id $process.Id; throw "Character validation timed out: $qaLog" }
    Start-Sleep -Seconds 2
    $process.Refresh()
}
if ($process.ExitCode -ne 0) { throw "Character validation failed ($($process.ExitCode)): $qaLog" }
$marker = if ($LaneRays) { 'LANE RAYS VALIDATION PASSED' } else { 'CHARACTER CLARITY VALIDATION PASSED' }
if ($ObstacleLanes) { $marker = 'OBSTACLE LANES VALIDATION PASSED' }
if ($ChunkEdges) { $marker = 'CHUNK EDGES VALIDATION PASSED' }
if ($MobileLayout) { $marker = 'MOBILE LAYOUT VALIDATION PASSED' }
if ($EventCards) { $marker = 'EVENT CARDS VALIDATION PASSED' }
if ($BuildEventUI) { $marker = 'EVENT UI PREFAB BUILT' }
if ($BuildScreens) { $marker = 'UI PREFABS CREATED' }
if ($UIScreens) { $marker = 'UI PREFABS VALIDATION PASSED' }
if ($BoyActions) { $marker = 'BOY ACTIONS VALIDATION PASSED' }
if ($BoyJump) { $marker = 'BOY JUMP PLAYTEST PASSED' }
if ($StageAnimations) { $marker = 'STAGE ANIMATIONS VALIDATION PASSED' }
if (-not (Select-String -LiteralPath $qaLog -Pattern $marker -Quiet)) { throw "Validation marker missing: $qaLog" }
Write-Output $marker

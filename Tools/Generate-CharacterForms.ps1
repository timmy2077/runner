param([switch]$DryRun)
$ErrorActionPreference = 'Stop'
$formRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $formRoot
$formDefinitions = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'CharacterFormDefinitions.json') -Raw | ConvertFrom-Json
$formSkill = 'C:/Users/chensiman/.codex/skills/generating-subyezhi-images/scripts/generate-image.mjs'
$formMotion = @{
    Run = 'A complete run cycle. Arms and legs must alternate naturally exactly as in the pose sheet. Preserve differences between consecutive poses.'
    Jump = 'A jump: anticipation crouch, takeoff, rising, tucked apex, descending, feet contacting floor, landing crouch and standing recovery. Retain each input pose and the different pose heights.'
    Slide = 'A FEET-FIRST slide: standing, crouching, sitting, reclining LOW with legs extended forward, then standing recovery. Middle frames MUST remain low reclining slides, not running.'
    LaneNear = 'A lane change toward the viewer while facing right. Match each original anticipation, push, diagonal step, crossing and recovery pose.'
    LaneFar = 'A lane change away from the viewer while facing right. Match each original anticipation, push, diagonal step, crossing and recovery pose.'
}
# First make a run sheet for each form so the user can see all three designs early.
foreach ($formPass in @('Run','Remaining')) {
    foreach ($formDefinition in $formDefinitions.forms) {
        $formOutput = "outputs/character-forms/$($formDefinition.id)"
        $formBaseline = Get-Content -LiteralPath "$formOutput/source-baseline.json" -Raw | ConvertFrom-Json
        foreach ($formAction in $formBaseline.actions) {
            if ($formAction.name -eq 'Idle') { continue }
            if (($formPass -eq 'Run') -ne ($formAction.name -eq 'Run')) { continue }
            $formTarget = "$formOutput/$($formAction.name)-generated.png"
            if (Test-Path -LiteralPath $formTarget) { Write-Output "Already saved: $formTarget"; continue }
            $formBlank = $formAction.cols * $formAction.rows - $formAction.count
            $formPrompt = @"
Create a production 2D cartoon animation sprite sheet by editing image 1. There are EXACTLY $($formAction.count) original poses in a $($formAction.cols)-column $($formAction.rows)-row grid, read left to right then top to bottom. Keep precisely this cell count, order and placement. The final $formBlank grid cells are EMPTY background and MUST stay empty. Do NOT add extra characters or fill unused cells.
Replace the character identity/costume in EACH pose with the SAME character shown in image 2. Image 1 is ONLY a motion/pose/size reference; image 2 is the CHARACTER identity, age, face, hair, clothes and color reference. $($formDefinition.costume)
$($formMotion[$formAction.name])
Match image 1's exact body pose, arm and leg positions, facing, complete character height, ground contact baseline and cell center in EVERY corresponding frame. Include headwear/hood inside the original total character height. Keep the ORIGINAL body proportions and chibi style; never elongate limbs or enlarge the character. Uniform size from pose to pose except the crouching/airborne height already present in the reference. Do not change the action into the standing pose from image 2.
Thick dark brown clean outlines, CRISP smooth uniform WHITE sticker border, soft flat cartoon colors. Absolutely NO ragged edges, detached specks, fuzzy halo, pixel stair steps, neon glow, motion streaks, props, text, labels, numbers, grid lines, drop shadows or floor. The entire background must be exactly flat solid mint RGB(48,215,175), never black. Draw every character fully inside its own cell. Preserve spaces between limbs. Return one complete sprite sheet.
"@
            $formArgs = @('--model',$formDefinitions.model,'--action','edit','--image',"$formOutput/$($formAction.name)-poses.png",'--image',$formDefinition.source)
            if ($formAction.name -ne 'Run') {
                $formArgs += @('--image',"$formOutput/Run-generated.png")
                $formPrompt += " Image 3 is this same form's approved run sheet: use it ONLY to maintain costume and face consistency, not its run poses or grid."
            }
            $formSize = if ($formAction.rows -eq 2) { '2048x1024' } elseif ($formAction.rows -eq 4) { '2048x2048' } else { '2048x1536' }
            $formArgs += @('--prompt',$formPrompt,'--out',$formTarget,'--size',$formSize,'--quality','high')
            if ($DryRun) { $formArgs += '--dry-run' }
            Write-Output "Generating $($formDefinition.id) / $($formAction.name): $($formAction.count) frames."
            & node --import ./Tools/Image-PngMime.mjs $formSkill @formArgs
            if ($LASTEXITCODE -ne 0) { throw "Generation stopped at $($formDefinition.id)/$($formAction.name). Inspect the error before any resubmission." }
            if ($DryRun) { return }
        }
    }
}

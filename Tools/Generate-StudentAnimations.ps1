$ErrorActionPreference = 'Stop'
$studentRoot = Split-Path -Parent $PSScriptRoot
Set-Location -LiteralPath $studentRoot
$studentSkill = 'C:/Users/chensiman/.codex/skills/generating-subyezhi-images/scripts/generate-image.mjs'
$studentOutput = 'outputs/student-form-animation'
# Explicit user-selected model. No automatic retries; completed sheets are reused.
$studentTasks = @(
    @{Action='跳跃'; Name='Jump'; Count=8; Rows=2; Motion='A jump: anticipation crouch, takeoff, rising, tucked apex, descending, feet contacting floor, landing crouch, standing recovery. Match EACH corresponding input pose exactly.'},
    @{Action='滑铲'; Name='Slide'; Count=12; Rows=3; Motion='A feet-first ground slide: standing, crouching, sitting, reclining with legs forward, fully low sliding, then returning upright. Keep the low reclining poses in cells 5 to 8 exactly as the input, NEVER replace with standing or running.'},
    @{Action='切近道'; Name='LaneNear'; Count=12; Rows=3; Motion='A lane-change toward the viewer while facing right: anticipation, push, diagonal step, crossing, settling into running. Match EACH corresponding input pose and facing exactly.'},
    @{Action='切远道'; Name='LaneFar'; Count=12; Rows=3; Motion='A lane-change away from the viewer while facing right: anticipation, push, diagonal step, crossing, settling into running. Match EACH corresponding input pose and facing exactly.'}
)
foreach ($studentTask in $studentTasks) {
    $studentTarget = "$studentOutput/$($studentTask.Name)-student-sheet.png"
    if (Test-Path -LiteralPath $studentTarget) { Write-Output "Already saved: $studentTarget"; continue }
    $studentPrompt = @"
Edit image 1 as a production 2D animation sprite sheet. Image 1 contains EXACTLY $($studentTask.Count) separate frames in a 4-column $($studentTask.Rows)-row grid read left to right then top to bottom. Preserve every original frame's exact pose, head-to-body proportions, character silhouette size, cell location, brown hair, red cap, face, skin, blue shoes, thick dark brown outline and crisp white sticker border. ONLY replace the blue vest/white shirt/yellow shorts with the school student costume in image 2: closed DARK NAVY LONG-SLEEVE jacket, white stand collar, white cuffs, FOUR gold buttons in one vertical row, matching navy shorts, black socks. Follow image 2 for the exact uniform design and image 3 for consistent rendering across the already-made student run animation. Images 2 and 3 are character/costume references only: DO NOT copy their poses, grid layouts or scale. $($studentTask.Motion) All characters are the exact SAME boy wearing the SAME uniform. Preserve the grid from image 1, including the original varying pose heights. Keep solid mint RGB(48,215,175) background, NO shadows, words, labels, numbers, grid lines, streaks, glows or gradients. Clean matte cartoon sticker sprites with identical face and cap throughout. Output the entire grid with all frames separate and fully visible.
"@
    $studentSize = if ($studentTask.Rows -eq 2) { '2048x1024' } else { '2048x1536' }
    Write-Output "Generating $($studentTask.Name): $($studentTask.Count) frames."
    & node --import ./Tools/Image-PngMime.mjs $studentSkill --model 'gpt-image-2.5-sunburst' --action edit --image "$studentOutput/$($studentTask.Action)-pose-sheet.png" --image 'C:/Users/chensiman/Downloads/image-0 (11).png' --image "$studentOutput/Run-student-sheet.png" --prompt $studentPrompt --out $studentTarget --size $studentSize --quality high
    if ($LASTEXITCODE -ne 0) { throw "Generation stopped: $($studentTask.Name). Inspect error before resubmitting." }
}

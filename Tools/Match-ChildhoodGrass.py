"""Composite the supplied OldAge grass into Childhood; preview by default."""
from pathlib import Path
import argparse
import hashlib
import json
import shutil
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / 'outputs/childhood-oldage-grass'
TARGET = ROOT / 'Assets/Art/StageMaps/Childhood.png'
REFERENCE = ROOT / 'Assets/Art/StageMaps/OldAge.png'

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT / 'Childhood.before.png'
    state = OUT / 'validation.json'
    if state.exists():
        previous = json.loads(state.read_text(encoding='utf-8'))
        if sha(TARGET) == previous['resultHash']:
            raise SystemExit('Already applied; do not overwrite later edits.')
    if not backup.exists():
        shutil.copy2(TARGET, backup)
    if sha(TARGET) != sha(backup):
        raise SystemExit('Target changed after backup; stopped.')
    reference_hash = sha(REFERENCE)
    meta_hash = sha(Path(str(TARGET) + '.meta'))
    base = Image.open(backup).convert('RGBA')
    ref = Image.open(REFERENCE).convert('RGBA')
    assert base.size == ref.size == (1672, 941)
    result = base.copy()

    # Below the lamp/bench feet: transfer grass only, never reference scenery.
    bands = [(626, 666, 614, 654, 3, 10),
             (736, 782, 736, 782, 6, 6),
             (879, 941, 879, 941, 6, 0)]
    for sy0, sy1, ty0, ty1, fade_top, fade_bottom in bands:
        strip = ref.crop((0, sy0, ref.width, sy1)).resize(
            (base.width, ty1 - ty0), Image.Resampling.LANCZOS)
        data = np.array(strip)
        alpha = np.ones(strip.height)
        if fade_top:
            alpha[:fade_top] = np.linspace(0, 1, fade_top)
        if fade_bottom:
            alpha[-fade_bottom:] = np.linspace(1, 0, fade_bottom)
        # Full-width strips: no horizontal feathering, inset, or rounded ends.
        data[:, :, 3] = np.rint(alpha[:, None] * 255).astype(np.uint8)
        result.alpha_composite(Image.fromarray(data), (0, ty0))
    candidate = OUT / 'Childhood.png'
    result.save(candidate)
    before, after = np.array(base), np.array(result)
    changed = np.any(before != after, axis=2)
    allowed = np.zeros(changed.shape, dtype=bool)
    for _, _, y0, y1, _, _ in bands:
        allowed[y0:y1] = True
    assert not (changed & ~allowed).any()
    assert np.array_equal(before[:, :, 3], after[:, :, 3])
    ys, xs = np.where(changed)
    report = dict(sourceHash=sha(backup), referenceHash=reference_hash,
                  resultHash=sha(candidate), size=result.size,
                  changedBounds=[int(xs.min()), int(ys.min()), int(xs.max()+1), int(ys.max()+1)],
                  changedPixels=int(changed.sum()), bands=bands,
                  fullWidth=True, metadataUnchanged=True,
                  method='Existing OldAge grass pixels; no AI generation.')
    state.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    comparison = Image.new('RGB', (1672, 662))
    comparison.paste(base.crop((0, 610, 1672, 941)), (0, 0))
    comparison.paste(result.crop((0, 610, 1672, 941)), (0, 331))
    comparison.save(OUT / 'comparison.png')
    if args.apply:
        assert sha(TARGET) == sha(backup) and sha(REFERENCE) == reference_hash
        shutil.copy2(candidate, TARGET)
        assert sha(Path(str(TARGET) + '.meta')) == meta_hash
    print(json.dumps(report, ensure_ascii=False, indent=2))

if __name__ == '__main__':
    main()

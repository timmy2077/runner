"""Prepare the supplied transparent football as an editable Unity UI Sprite."""
import argparse
from pathlib import Path
from PIL import Image

parser = argparse.ArgumentParser()
parser.add_argument('source', type=Path)
args = parser.parse_args()
root = Path(__file__).resolve().parents[1]
destination = root / 'Assets/Resources/JourneyUI/PauseReference/StageFootball.png'
if destination.exists():
    raise SystemExit('Existing football preserved. Edit the asset directly instead of regenerating it.')
image = Image.open(args.source).convert('RGBA')
image = image.crop(image.getchannel('A').getbbox())
image.thumbnail((496, 496), Image.Resampling.LANCZOS)
canvas = Image.new('RGBA', (512, 512))
canvas.alpha_composite(image, ((512-image.width)//2, (512-image.height)//2))
destination.parent.mkdir(parents=True, exist_ok=True)
canvas.save(destination)
print(destination)

"""One-time extraction of the menu horizon cloud tops; refuses to overwrite authored assets."""
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
ART = ROOT / 'Assets/Resources/JourneyUI/MainMenuReference'
OUT = ROOT / 'outputs/main-menu-cloud-drift'
TARGET_BASE = ART / 'SkyMeadowCloudBankClear.png'
TARGET_CLOUD = ART / 'CloudBank.png'
if TARGET_BASE.exists() or TARGET_CLOUD.exists():
    raise SystemExit('Cloud bank assets already exist; preserve Inspector edits.')

original = np.asarray(Image.open(ART / 'SkyMeadow.png').convert('RGB'), dtype=np.float32)
high_clear = np.asarray(Image.open(ART / 'SkyMeadowClear.png').convert('RGB'), dtype=np.float32)
bank_clear = np.asarray(Image.open(OUT / 'bank2-clear.png').convert('RGB'), dtype=np.float32)
height, width, _ = original.shape

# Only the upper silhouette moves. The cloud roots, field edge, and screen edges
# remain in the original artwork, so a small drift cannot expose empty pixels.
diff = np.max(np.abs(original - bank_clear), axis=2)
cloud_matte = np.clip((diff - 7) / 25, 0, 1)
cloud_matte = np.asarray(Image.fromarray(np.uint8(cloud_matte * 255), 'L').filter(ImageFilter.GaussianBlur(2)), dtype=np.float32) / 255
y = np.arange(height)[:, None]
x = np.arange(width)[None, :]
bottom_fade = np.clip((695 - y) / 58, 0, 1)
edge_fade = np.clip(np.minimum(x, width - 1 - x) / 50, 0, 1)
mask = cloud_matte * bottom_fade * edge_fade
mask[:475, :] = 0
mask[695:, :] = 0

base = high_clear * (1 - mask[:, :, None]) + bank_clear * mask[:, :, None]
rgba = np.concatenate([original, (mask * 255)[:, :, None]], axis=2)
Image.fromarray(np.uint8(np.clip(base, 0, 255)), 'RGB').save(TARGET_BASE)
Image.fromarray(np.uint8(np.clip(rgba, 0, 255)), 'RGBA').crop((0, 475, width, 695)).save(TARGET_CLOUD)

for name, dx in [('bank-preview-initial.png', 0), ('bank-preview-shifted.png', 8)]:
    canvas = Image.open(TARGET_BASE).convert('RGBA')
    canvas.alpha_composite(Image.open(TARGET_CLOUD), (dx, 475))
    canvas.convert('RGB').save(OUT / name)

print('Prepared cloud bank upper silhouette. Add the UI Image to MainMenu.prefab manually.')

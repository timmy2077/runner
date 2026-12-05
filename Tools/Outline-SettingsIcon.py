"""Add a uniform white outside stroke to the authored main-menu gear, once.

Keep sprite dimensions/GUID and original opaque pixels. Re-running refuses to
overwrite a subsequent manual edit; the original remains in outputs.
"""
from pathlib import Path
import hashlib
import json
import numpy as np
from PIL import Image, ImageDraw

ROOT=Path(__file__).resolve().parents[1]


def main():
    source=ROOT/'Assets/Resources/JourneyUI/MainMenuReference/SettingsIcon.png'
    output=ROOT/'outputs/settings-icon-white-outline'
    if output.exists():raise SystemExit('Outline already installed; preserve current edits.')
    original=Image.open(source).convert('RGBA')
    alpha=np.array(original.getchannel('A'))
    assert original.size==(256,256)
    solid=alpha>=128
    inner=solid.copy()
    for dy,dx in [(0,1),(0,-1),(1,0),(-1,0)]:inner &= np.roll(solid,(dy,dx),(0,1))
    boundary=solid & ~inner
    scale=4;radius=6
    mask=original.getchannel('A').resize((1024,1024),Image.Resampling.NEAREST)
    draw=ImageDraw.Draw(mask)
    # Circular dilation follows the silhouette at the same distance in every direction.
    for y,x in zip(*np.nonzero(boundary)):
        cx=x*scale+scale/2;cy=y*scale+scale/2;r=radius*scale
        draw.ellipse((cx-r,cy-r,cx+r,cy+r),fill=255)
    mask=mask.resize(original.size,Image.Resampling.LANCZOS)
    white=Image.new('RGBA',original.size,(255,255,255,0));white.putalpha(mask)
    result=Image.alpha_composite(white,original)
    data=np.array(result)
    assert np.array_equal(data[alpha==255],np.array(original)[alpha==255])
    assert data[:,:,3].any() and not data[0,:,3].any() and not data[-1,:,3].any()
    output.mkdir(parents=True)
    (output/'SettingsIcon.Before.png').write_bytes(source.read_bytes())
    meta=Path(str(source)+'.meta');before_meta=hashlib.sha256(meta.read_bytes()).hexdigest()
    result.save(source)
    result.save(output/'SettingsIcon_WhiteOutline.png')
    preview=Image.new('RGBA',original.size,(33,58,84,255));preview.alpha_composite(result)
    preview.save(output/'SettingsIcon_Preview.png')
    assert hashlib.sha256(meta.read_bytes()).hexdigest()==before_meta
    report=dict(passed=True,size=list(result.size),stroke_color='#FFFFFF',stroke_radius_px=radius,
                original_opaque_pixels_preserved=True,meta_preserved=True,
                prefab_bound='ed23fb3dc8cc1694db98b2e09b31812a' in (ROOT/'Assets/Prefabs/UI/MainMenu.prefab').read_text(encoding='utf-8-sig'))
    (output/'verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(report))


if __name__=='__main__':main()

"""Explicitly match 3D card corners to the authored item tag; preview by default."""
from pathlib import Path
import argparse, hashlib, json, re, shutil, struct
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT/'Assets/Resources/JourneyUI/CardPreview3D'
OUT = ROOT/'outputs/card-corners'
FILES = ['RoundedCard.asset', 'CardHighlightSurface.asset', 'RoundedCardMask.png']

def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('--install', action='store_true')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    backup = OUT/'originals'
    backup.mkdir(exist_ok=True)
    for name in FILES:
        if not (backup/name).exists():
            shutil.copy2(ART/name, backup/name)
    source = ROOT/'Assets/Resources/JourneyUI/CardDeck/专武底.png'
    alpha = Image.open(source).convert('RGBA').getchannel('A')
    aw, ah = alpha.size
    # The tag's authored RectTransform is 46x15, on a 121x186 card.
    # Mirror its right-hand alpha silhouette to all four card corners.
    mask = Image.new('L', (968, 1488), 255)
    corner = alpha.crop((aw//2, 0, aw, ah)).resize((184, 120), Image.Resampling.LANCZOS)
    mask.paste(corner, (968-184, 1488-120))
    mask.paste(corner.transpose(Image.Transpose.FLIP_TOP_BOTTOM), (968-184, 0))
    mask.paste(corner.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (0, 1488-120))
    mask.paste(corner.transpose(Image.Transpose.ROTATE_180), (0, 0))
    image = Image.new('RGBA', mask.size, 'white')
    image.putalpha(mask)
    image.save(OUT/FILES[2])
    # Reuse the meshes' authored topology, depth, bounds, submeshes and GUIDs.
    # Only perimeter XY, associated normals and surface UVs change.
    edge = []
    for y in range(ah):
        row = np.asarray(alpha)[y]
        x = int(np.flatnonzero(row >= 128)[-1])
        a, b = float(row[x]), float(row[x+1]) if x+1 < aw else 0
        edge.append(x+.5+(a-127.5)/(a-b) if a != b else x+1.)
    tr = []
    for i in range(13):
        t = i/12
        right = float(np.interp(t*(ah-1), np.arange(ah), edge))
        tr.append((1.21-(aw-right)/aw*.92, 1.86-.30+t*.30))
    ring = tr + [(-x,y) for x,y in reversed(tr)] + [(-x,-y) for x,y in tr] + [(x,-y) for x,y in reversed(tr)]
    for name in FILES[:2]:
        text = (backup/name).read_text(encoding='utf-8')
        data_match = re.search(r'(_typelessdata: )([0-9a-fA-F]+)', text)
        data = bytearray.fromhex(data_match[2])
        count = int(re.search(r'm_VertexCount: (\d+)', text)[1])
        assert count == 106
        stride = len(data)//count
        assert stride == (32 if name.startswith('CardHighlight') else 24)
        for i,(x,y) in enumerate(ring):
            for side in (0,1):
                struct.pack_into('<ff', data, (2+i*2+side)*stride, x,y)
        vertices = np.array([struct.unpack_from('<fff',data,i*stride) for i in range(count)])
        indices = np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: ([0-9a-fA-F]+)',text)[1]),dtype='<u2').reshape(-1,3)
        normals = np.zeros_like(vertices)
        for a,b,c in indices:
            normal = np.cross(vertices[b]-vertices[a], vertices[c]-vertices[a])
            normals[a] += normal; normals[b] += normal; normals[c] += normal
        normals /= np.maximum(np.linalg.norm(normals,axis=1,keepdims=True),1e-12)
        for i in range(count):
            struct.pack_into('<fff',data,i*stride+12,*normals[i])
            if stride == 32:
                struct.pack_into('<ff',data,i*stride+24,vertices[i,0]/2.42+.5,vertices[i,1]/3.72+.5)
        text = text[:data_match.start(2)] + data.hex() + text[data_match.end(2):]
        (OUT/name).write_text(text,encoding='utf-8')
    previous = OUT/'installed-hashes.json'
    installed = json.loads(previous.read_text()) if previous.exists() else {}
    report = {}
    if args.install:
        for name in FILES:
            if sha(ART/name) not in (sha(backup/name),sha(OUT/name),installed.get(name)):
                raise RuntimeError('Preserve newer authored edit: '+name)
        for name in FILES:
            meta = sha(ART/(name+'.meta'))
            shutil.copy2(OUT/name,ART/name)
            assert sha(ART/(name+'.meta')) == meta
            report[name] = {'image_or_mesh_sha256':sha(ART/name),'meta_sha256':meta}
        previous.write_text(json.dumps({n:sha(ART/n) for n in FILES},indent=2))
    report['source'] = str(source)
    report['installed'] = args.install
    (OUT/'corner-validation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('Matched front/back masks, body and highlight perimeter to item tag alpha. Installed:',args.install)

if __name__ == '__main__':
    main()

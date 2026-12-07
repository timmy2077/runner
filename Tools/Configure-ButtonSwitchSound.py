"""Explicit switch-click synthesis and nonvisual Button component installation; protects prior edits."""
from pathlib import Path
import csv
import hashlib
import io
import json
import re
import uuid
import wave
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT/'outputs/button-switch-sound'
assert not (OUT/'installed.json').exists(), 'Already installed; preserve edits and adjust Inspector instead.'
OUT.mkdir(exist_ok=True)
GUID='bb03c8d63afe4a1e9cda6cfa24f78914'
script=ROOT/'Assets/Script/Runtime/UI/JourneyButtonClickSound.cs'
meta=script.with_suffix('.cs.meta')
if meta.exists():assert ('guid: '+GUID) in meta.read_text(), 'Unexpected script GUID.'
else:meta.write_text('fileFormatVersion: 2\nguid: '+GUID+'\nMonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: -500\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
pending={}
# Short, dry plastic/wood switch: a low contact with a brighter latch 18ms later.
# Original synthesis; no sampled Minecraft audio, melody, reverb or long ringing tail.
rate=44100
t=np.arange(round(.105*rate))/rate
rng=np.random.default_rng(20261207)
signal=np.zeros(len(t))
for offset,gain,base in [(0,.8,720),(.018,1,1190),(.034,.16,870)]:
    u=np.maximum(0,t-offset);active=t>=offset
    attack=1-np.exp(-u/.00023)
    noise=rng.standard_normal(len(t))
    spectrum=np.fft.rfft(noise)
    freq=np.fft.rfftfreq(len(t),1/rate)
    spectrum*=np.exp(-(freq/6200)**4)*(1-np.exp(-(freq/650)**2))
    noise=np.fft.irfft(spectrum,len(t));noise/=np.max(np.abs(noise))
    body=(np.sin(2*np.pi*base*u)*np.exp(-u/.007)
          +.34*np.sin(2*np.pi*base*2.43*u)*np.exp(-u/.0035))
    signal+=active*gain*attack*(.68*body+.6*noise*np.exp(-u/.003))
signal*=np.minimum(1,np.maximum(0,(.105-t)/.008))
signal-=np.mean(signal)
signal[:20]*=np.linspace(0,1,20);signal[-100:]*=np.linspace(1,0,100)
signal*=.76/np.max(np.abs(signal))
buffer=io.BytesIO()
with wave.open(buffer,'wb') as wav:
    wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(rate)
    wav.writeframes(np.round(signal*32767).astype('<i2').tobytes())
wav_path=ROOT/'Assets/Audio/JourneySFX/05_UI/UI_Click.wav'
pending[wav_path]=buffer.getvalue()
button_guid=b'guid: 4e29b1a8efbd4b44bb3f3716e73f07ff'
coverage=[]
paths=sorted((ROOT/'Assets/Prefabs/UI').glob('*.prefab'))+[ROOT/'Assets/Prefabs/Canvas.prefab']
for path in paths:
    raw=path.read_bytes()
    if button_guid not in raw:continue
    nl=b'\r\n' if b'\r\n' in raw else b'\n'
    parts=re.split(rb'(?=^--- !u!)',raw,flags=re.M)
    blocks={int(re.match(rb'--- !u!\d+ &(\d+)',b)[1]):b for b in parts if b.startswith(b'--- !u!')}
    ids=set(blocks);additions=[];count=0
    assert GUID.encode() not in raw, 'Component already installed: '+str(path)
    for block in list(blocks.values()):
        if button_guid not in block:continue
        go=int(re.search(rb'^  m_GameObject: \{fileID: (\d+)\}',block,re.M)[1])
        # Nested prefab overrides inherit the component from their source (e.g. StatCard).
        if b'  m_Component:' not in blocks[go]:continue
        component_id=8100000000000000000+count
        while component_id in ids:component_id+=1
        ids.add(component_id);count+=1
        go_block=blocks[go]
        modified,n=re.subn(rb'(?m)^  m_Layer:',lambda _:b'  - component: {fileID: '+str(component_id).encode()+b'}'+nl+b'  m_Layer:',go_block,count=1)
        assert n==1,(str(path),go,go_block)
        blocks[go]=modified
        additions.append(f'''--- !u!114 &{component_id}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: {go}}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {GUID}, type: 3}}
  m_Name:
  m_EditorClassIdentifier:
  soundKey: UI_Click
'''.encode().replace(b'\n',nl))
    for i,part in enumerate(parts):
        match=re.match(rb'--- !u!\d+ &(\d+)',part)
        if match:parts[i]=blocks[int(match[1])]
    pending[path]=b''.join(parts)+b''.join(additions)
    coverage.append({'prefab':str(path.relative_to(ROOT)),'buttons':count})

settings=ROOT/'Assets/Audio/Resources/JourneyAudioSettings.asset'
raw=settings.read_bytes()
pattern=rb'(?ms)(^  - key: UI_Click\r?\n)(.*?)(?=^  - key:|\Z)'
match=re.search(pattern,raw);assert match
entry=match[0].replace(b'minimumInterval: 0.12',b'minimumInterval: 0.035').replace(b'maximumVoices: 2',b'maximumVoices: 4')
pending[settings]=raw.replace(match[0],entry,1)
manifest=ROOT/'Assets/Audio/JourneySFX/manifest.json'
data=json.loads(manifest.read_text(encoding='utf-8-sig'))
item=next(x for x in data['items'] if x['key']=='UI_Click')
item.update(duration=round(len(t)/rate,6),kind='原创程序合成',sources=[],
            notes='短促干燥的机械开关咔嗒声，双触点，无旋律、混响或长尾；按钮统一反馈。',
            sha256=hashlib.sha256(pending[wav_path]).hexdigest())
pending[manifest]=(json.dumps(data,ensure_ascii=False,indent=2)+'\n').encode()
csv_path=ROOT/'Assets/Audio/JourneySFX/音效清单.csv'
rows=list(csv.DictReader(io.StringIO(csv_path.read_text(encoding='utf-8-sig'))));fields=list(rows[0])
for row in rows:
    if row['key']=='UI_Click':
        for key in ('duration','kind','notes'):row[key]=str(item[key])
        row['source']='原创程序合成（机械开关点击）'
text=io.StringIO(newline='');writer=csv.DictWriter(text,fieldnames=fields);writer.writeheader();writer.writerows(rows)
pending[csv_path]=text.getvalue().encode('utf-8-sig')
# Preview references point to the installed WAV; update just its existing descriptive article.
preview=ROOT/'Assets/Audio/Preview~/音效试听.html'
raw=preview.read_text(encoding='utf-8-sig')
pattern=r'<article class="item" data-search="[^"]* UI_Click">.*?</article>'
old=re.search(pattern,raw);assert old
article=old[0]
article=re.sub(r'UI_Click · [\d.]+ 秒','UI_Click · 0.105 秒',article)
article=article.replace('CC0素材整理/处理','原创程序合成')
article=article.replace('<div class="meta"></div></article>','<div class="meta">'+item['notes']+'</div></article>')
pending[preview]=raw.replace(old[0],article,1).encode()
changes=[]
for path,content in pending.items():
    rel=path.relative_to(ROOT);backup=OUT/'Before'/rel;backup.parent.mkdir(parents=True,exist_ok=True)
    assert not backup.exists();backup.write_bytes(path.read_bytes())
    changes.append({'path':str(rel),'before':hashlib.sha256(path.read_bytes()).hexdigest(),'after':hashlib.sha256(content).hexdigest()})
for path,content in pending.items():path.write_bytes(content)
with wave.open(str(wav_path)) as wav:
    assert wav.getnchannels()==1 and wav.getframerate()==rate and wav.getnframes()==len(t)
assert np.max(np.abs(signal))<1 and abs(float(signal[-1]))<1e-6
(OUT/'installed.json').write_text(json.dumps({'changes':changes,'coverage':coverage,
    'sample_rate':rate,'samples':len(t),'peak':float(np.max(np.abs(signal))),
    'duration':len(t)/rate,'clip_guid_preserved':True},ensure_ascii=False,indent=2),encoding='utf-8')
print('Installed switch click and',sum(x['buttons'] for x in coverage),'button components across',len(coverage),'prefabs; visual components preserved.')

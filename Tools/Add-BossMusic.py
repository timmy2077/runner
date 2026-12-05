"""Explicit one-time Boss score installation; preserve all existing clips and mix settings."""
from pathlib import Path
import csv
import hashlib
import importlib.util
import json
import re
import shutil
import subprocess
import wave
import zipfile

ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('music_builder',ROOT/'Tools/Build-JourneyMusic.py')
b=importlib.util.module_from_spec(spec);spec.loader.exec_module(b)


def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()


def main():
    output=ROOT/'outputs/boss-music05'
    if output.exists():raise SystemExit('Boss music already installed; preserve subsequent Unity edits.')
    asset=b.AUDIO/'Resources/JourneyMusicSettings.asset'
    before=asset.read_text(encoding='utf-8-sig')
    assert not re.search(r'  - context: 9\n',before)
    old=json.loads((b.DEST/'manifest.json').read_text(encoding='utf-8'))
    assert old['count']==8
    track=next(t for t in b.TRACKS if t['key']=='Boss')
    ogg=b.DEST/(track['file']+'.ogg')
    assert not ogg.exists()
    preserved={p:digest(p) for p in b.DEST.glob('*.ogg*')}
    sfx={p:digest(p) for p in (b.AUDIO/'JourneySFX').rglob('*.wav')}
    output.mkdir()
    shutil.copy2(asset,output/'JourneyMusicSettings.Before.asset')
    shutil.copy2(b.DEST/'manifest.json',output/'manifest.Before.json')
    events,parts=b.compose_boss(track)
    b.save_midi(track,events,parts,b.SOURCES/'MIDI'/(track['file']+'.mid'))
    (b.SOURCES/'MIDI'/(track['file']+'.json')).write_text(json.dumps(dict(track,parts=parts,notes=events),ensure_ascii=False),encoding='utf-8')
    pcm=b.render(track,events,parts)
    wav=b.SOURCES/'Masters'/(track['file']+'.wav')
    with wave.open(str(wav),'wb') as f:
        f.setnchannels(2);f.setsampwidth(2);f.setframerate(b.SR)
        f.writeframes((b.np.clip(pcm,-.999,.999)*32767).astype('<i2').tobytes())
    subprocess.run([b.imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-y','-i',str(wav),'-c:a','libvorbis','-q:a','6',str(ogg)],check=True)
    b.meta(ogg)
    raw=subprocess.run([b.imageio_ffmpeg.get_ffmpeg_exe(),'-v','error','-i',str(ogg),'-f','f32le','-ac','2','-ar',str(b.SR),'-'],stdout=subprocess.PIPE,check=True).stdout
    encoded=b.np.frombuffer(raw,dtype='<f4').reshape(-1,2)
    block_rms=b.np.sqrt(b.np.mean(encoded[:len(encoded)//4410*4410].reshape(-1,4410,2)**2,axis=(1,2)))
    assert len(encoded)==len(pcm) and float(b.np.max(b.np.abs(encoded)))<.95
    assert float(b.np.max(b.np.abs(encoded[0]-encoded[-1])))<.01
    assert b.np.count_nonzero(block_rms<1e-5)==0
    item=dict(track,duration=len(pcm)/b.SR,samples=len(pcm),peak=float(b.np.max(b.np.abs(pcm))),
              rms=float(b.np.sqrt(b.np.mean(pcm.astype(b.np.float64)**2))),seam_delta=float(b.np.max(b.np.abs(pcm[0]-pcm[-1]))),
              encoded_peak=float(b.np.max(b.np.abs(encoded))),encoded_seam_delta=float(b.np.max(b.np.abs(encoded[0]-encoded[-1]))),
              silent_100ms_windows=int(b.np.count_nonzero(block_rms<1e-5)),midi_notes=len(events),sha256=digest(ogg),guid=b.guid(ogg))
    manifest=dict(old,count=9,revision='boss-music05',items=old['items']+[item],
                  composition='Independent menu, collection, D-minor Boss cue and six stage cues; ending silent.')
    (b.DEST/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    block=f'  - context: 9\n    label: "Boss战 · {track["title"]}"\n    clip: {{fileID: 8300000, guid: {item["guid"]}, type: 3}}\n    enabled: 1\n    volume: {track["volume"]}\n    loop: 1\n'
    asset.write_text(before.rstrip()+'\n'+block,encoding='utf-8')
    with (b.DEST/'音乐清单.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(['场景','曲名','BPM','时长秒','乐器','情绪','循环','文件'])
        for t in manifest['items']:w.writerow([t['scene'],t['title'],t['bpm'],round(t['duration'],3),t['instruments'],t['mood'],t['loop'],t['file']+'.ogg'])
        w.writerow(['结局','无背景音乐','','','','','',''])
    preview=b.AUDIO/'MusicPreview~/音乐试听.html'
    previous=preview.read_text(encoding='utf-8')
    head=previous[:previous.index('<article>')].replace('八首音乐试听','九首音乐试听').replace('主界面、图鉴与六时期音乐','主界面、图鉴、Boss与六时期音乐')
    head=re.sub(r'<p>.*?</p>','<p>新增 Boss 专属曲《心魔·迎面而来》。主界面、图鉴和六时期保留原曲，结局无背景音乐。游戏内关卡与 Boss 音乐均采用偏低音量。</p>',head,count=1)
    page=head
    for t in manifest['items']:
        page+=f'<article><h2>{t["scene"]} · {t["title"]}</h2><p>{t["instruments"]}<br>{t["mood"]} · {t["bpm"]} BPM · {t["duration"]:.1f} 秒</p><audio controls preload="none" loop src="../JourneyMusic/{t["file"]}.ogg?v=boss-music05"></audio></article>'
    page+='<p>结局无背景音乐。试听为素材原音，游戏按音乐配置音量播放。</p>'+previous[previous.index('<script>'):]
    preview.write_text(page,encoding='utf-8')
    package=b.AUDIO/'Delivery~/浮生六阶_九首含Boss音乐包_第四版.zip'
    with zipfile.ZipFile(package,'w',zipfile.ZIP_DEFLATED) as z:
        for p in b.DEST.rglob('*'):
            if p.is_file() and p.suffix!='.meta':z.write(p,'JourneyMusic/'+p.relative_to(b.DEST).as_posix())
        for p in (b.SOURCES/'MIDI').iterdir():z.write(p,'EditableMIDI/'+p.name)
        z.writestr('音乐试听.html',page.replace('../JourneyMusic/','JourneyMusic/'))
        guide=ROOT/'Assets/Documention/音乐配置与使用指引.md'
        if guide.exists():z.write(guide,guide.name)
    for p,h in preserved.items():assert digest(p)==h
    for p,h in sfx.items():assert digest(p)==h
    assert asset.read_text(encoding='utf-8').startswith(before.rstrip()+'\n')
    report=dict(passed=True,boss=item,existing_tracks_and_guids_preserved=8,sfx_preserved=len(sfx),
                existing_mix_preserved=True,boss_default_source_gain=.34*.65*.8*.7,package=str(package))
    (output/'verification.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
    print('PASS: installed dedicated Boss cue; eight existing tracks, GUIDs and quiet mix preserved.')


if __name__=='__main__':main()

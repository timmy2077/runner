"""Compose distinct menu/collection/Boss cues and six stage cues, retaining editable MIDI.
Explicit first install only. Existing delivered audio/configuration is never overwritten.
Dependencies and SoundFont stay task-local under outputs/music-production.
"""
from pathlib import Path
import csv
import hashlib
import json
import math
import shutil
import subprocess
import sys
import uuid
import wave
import zipfile

ROOT = Path(__file__).resolve().parents[1]
WORK = ROOT / 'outputs/music-production'
sys.path.insert(0, str(WORK / 'python-deps'))
import numpy as np
import mido
import tinysoundfont
import imageio_ffmpeg

SR = 44100
AUDIO = ROOT / 'Assets/Audio'
DEST = AUDIO / 'JourneyMusic'
SOURCES = AUDIO / 'MusicSource~'
SF = WORK / 'sourcing/GeneralUser-GS.sf2'

# A new eight-bar leitmotif in D major, then an answering eight-bar phrase.
A = [
    [(.5,66,.5),(1,69,1),(2,71,1),(3,69,.75)],
    [(0,66,1.5),(1.5,64,.5),(2,62,1.65)],
    [(0,67,1),(1,69,.5),(1.5,71,.5),(2,74,1.6)],
    [(0,73,1),(1,71,.5),(1.5,69,2)],
    [(0,66,1),(1,69,1),(2,76,1),(3,74,.75)],
    [(0,71,1.5),(1.5,69,.5),(2,66,1.65)],
    [(0,64,1),(1,66,1),(2,67,1),(3,71,.75)],
    [(0,69,1.5),(1.5,64,.5),(2,61,.5),(2.5,64,.65)],
]
B = [
    [(0,71,1),(1,74,1),(2,78,1.5)],
    [(0,76,1.5),(1.5,74,.5),(2,73,1),(3,71,.75)],
    [(0,74,1),(1,71,1),(2,69,.75),(3,67,.75)],
    [(0,66,1.5),(1.5,64,.5),(2,69,1.6)],
    [(0,67,1),(1,71,1),(2,74,1),(3,76,.75)],
    [(0,78,1.5),(1.5,76,.5),(2,74,1.6)],
    [(0,73,1),(1,71,1),(2,69,1.6)],
    [(0,66,1),(1,64,1),(2,62,1.6)],
]
# Roots and soft extended voicings; ending resolves instead of turning back.
CHORDS = [
    (38,[62,66,69,73]), (35,[59,62,66,69]), (31,[59,62,66,67]), (33,[61,64,69,71]),
    (42,[57,62,66,69]), (35,[59,62,66,69]), (40,[59,62,64,67]), (33,[61,64,69,71]),
    (35,[59,62,66,69]), (42,[57,61,66,69]), (31,[59,62,67,69]), (38,[57,62,66,69]),
    (31,[59,62,66,67]), (35,[59,62,66,69]), (33,[61,64,67,69]), (38,[62,66,69,74]),
]

TRACKS = [
    dict(key='MainMenu', file='01_MainMenu', title='纸鸢与晨光', bpm=84, style='distinct_menu', bars=32, beats_per_bar=3,
         key_signature='F', loop=True, scene='主界面', instruments='连奏钢琴＋流动分解和弦＋轻弦乐',
         mood='温暖连贯的三拍子，独立于六时期旋律', volume=.72),
    dict(key='Infancy', file='02_Infancy', title='窗边的小小世界', bpm=96, style='infant', bars=32, loop=True,
         scene='幼年期 · 卧室', instruments='音乐盒＋铝板琴／钟琴＋轻拨弦', mood='安全，好奇，轻巧而不催眠', volume=0.32),
    dict(key='Childhood', file='03_Childhood', title='向阳的小脚步', bpm=112, style='child', bars=32, loop=True,
         scene='童年期 · 幼儿园', instruments='马林巴木琴＋尤克里里＋轻打击乐', mood='明亮，活泼，有弹性', volume=0.34),
    dict(key='Adolescence', file='04_Adolescence', title='跑道上的风', bpm=116, style='teen', bars=32, loop=True,
         scene='少年期 · 操场', instruments='钢琴＋木吉他＋轻鼓点', mood='清爽，有冲劲', volume=0.34),
    dict(key='YoungAdult', file='05_YoungAdult', title='开往明天', bpm=108, style='young', bars=32, loop=True,
         scene='青年期 · 车站', instruments='钢琴＋规律轻节奏＋少量暖合成器', mood='出发，忙碌，略有迷茫', volume=0.33),
    dict(key='MiddleAge', file='06_MiddleAge', title='城中负重前行', bpm=92, style='middle', bars=32, loop=True,
         scene='中年期 · 城市', instruments='低音钢琴＋弦乐拨奏＋克制鼓点', mood='有重量，有压力，仍然向前', volume=0.32),
    dict(key='OldAge', file='07_OldAge', title='河边的余温', bpm=76, style='elder', bars=32, loop=True,
         scene='老年期 · 河边公园', instruments='慢钢琴＋单簧管＋大提琴', mood='平静，回望，保留暖意', volume=0.325),
    dict(key='Collection', file='08_Collection', title='纸页间的微光', bpm=72, style='distinct_collection', bars=24,
         beats_per_bar=4, key_signature='Bb', loop=True, scene='图鉴',
         instruments='柔和电钢琴＋颤音琴＋轻弦乐', mood='舒缓安静，独立旋律，适合翻阅卡片', volume=.57),
    dict(key='Boss', context=9, file='09_BossEncounter', title='心魔·迎面而来', bpm=104, style='distinct_boss', bars=32,
         beats_per_bar=4, key_signature='Dm', loop=True, scene='Boss战',
         instruments='低音钢琴＋大提琴＋弦乐＋克制鼓点', mood='紧张而克制，轻声循环，为攻击提示留出空间', volume=.34),
]


def meta(path, folder=False, mono=False):
    p = Path(str(path) + '.meta')
    if p.exists(): return
    if path.suffix == '.ogg':
        body = ('AudioImporter:\n  externalObjects: {}\n  serializedVersion: 7\n  defaultSettings:\n'
                '    serializedVersion: 2\n    loadType: 2\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n'
                '    compressionFormat: 1\n    quality: 0.75\n    conversionMode: 0\n    preloadAudioData: 0\n'
                '  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 1\n  ambisonic: 0\n  3D: 0\n')
    elif mono:
        body = 'MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n'
    elif path.suffix == '.asset':
        body = 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n'
    elif path.suffix in ('.txt', '.csv', '.json', '.md'):
        body = 'TextScriptImporter:\n  externalObjects: {}\n'
    else:
        body = 'DefaultImporter:\n  externalObjects: {}\n'
    p.write_text('fileFormatVersion: 2\nguid: ' + uuid.uuid4().hex + '\n'
                 + ('folderAsset: yes\n' if folder else '') + body
                 + '  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def guid(path):
    import re
    return re.search(r'^guid: (\w+)',Path(str(path)+'.meta').read_text(),re.M)[1]


def compose_menu(track):
    """Independent F-major 3/4 menu composition; never quotes the stage leitmotif."""
    rng = np.random.default_rng(20261205)
    events = []
    parts = {0:dict(program=0,bank=0,label='连奏钢琴旋律',volume=95,pan=58),
             1:dict(program=0,bank=0,label='流动分解和弦',volume=67,pan=72),
             3:dict(program=48,bank=0,label='持续轻弦乐',volume=39,pan=76)}
    # Two contrasting eight-bar phrases, written separately from A/B above.
    phrase_a = [
        [(0,72,.75),(1,69,.5),(1.75,67,.25),(2,65,.7)],
        [(.25,67,.5),(1,69,.75),(2,72,.75)],
        [(0,74,1.4),(1.5,72,.4),(2.25,69,.5)],
        [(0,67,1),(1.5,64,.4),(2,60,.7)],
        [(0,69,.5),(.75,72,.5),(1.5,77,1.15)],
        [(0,76,.7),(1,72,.6),(2,69,.7)],
        [(.25,70,.5),(1,69,.5),(1.75,67,.4),(2.25,64,.5)],
        [(0,65,1.3),(1.5,67,.4),(2.25,60,.5)],
    ]
    phrase_b = [
        [(0,77,1),(1.25,76,.4),(2,72,.75)],
        [(.25,74,.5),(1,72,.5),(1.75,69,.5)],
        [(0,70,.7),(1,74,.7),(2,77,.7)],
        [(0,76,1.25),(1.5,72,.4),(2.25,67,.5)],
        [(0,69,.5),(.75,72,.5),(1.5,74,.5),(2.25,77,.5)],
        [(0,76,.75),(1,72,.5),(2,69,.75)],
        [(0,70,.75),(1,69,.5),(1.75,67,.4),(2.25,64,.5)],
        [(0,65,1.7),(2,60,.7)],
    ]
    harmonies = [(41,[57,60,64,65]),(45,[57,60,64,67]),(46,[58,62,65,69]),(36,[55,60,64,67]),
                 (38,[57,62,65,69]),(33,[57,60,64,67]),(43,[55,58,62,65]),(36,[58,60,64,67]),
                 (38,[57,62,65,69]),(45,[57,60,64,67]),(46,[58,62,65,69]),(36,[55,60,64,67]),
                 (41,[57,60,64,65]),(38,[57,62,65,69]),(43,[55,58,62,65]),(36,[58,60,64,67])]
    def add(ch,beat,pitch,duration,velocity):
        events.append((max(0,beat+float(rng.uniform(-.009,.009))),ch,pitch,duration,int(velocity+rng.integers(-3,4))))
    for bar in range(track['bars']):
        base=bar*3;root,chord=harmonies[bar%16]
        phrase=(phrase_b if 16<=bar<24 else phrase_a)[bar%8]
        for offset,pitch,duration in phrase:
            add(0,base+offset,pitch,duration,65 if bar<16 else 69)
        for i,pitch in enumerate([root+12,chord[0],chord[1],chord[2],chord[1],chord[0]]):
            add(1,base+i*.5,pitch,.88,39 if i==0 else 33)
        for pitch in chord[:3]:events.append((base,3,pitch,3,29))
    return connect_phrases(events,track['bars']*3),parts


def connect_phrases(events,total_beats):
    """Near-legato lead; merge common pad tones so note-off cannot cut their next voice."""
    result=[e for e in events if e[1] not in (0,3)]
    lead=sorted(e for e in events if e[1]==0)
    for i,(beat,ch,pitch,duration,velocity) in enumerate(lead):
        next_beat=lead[i+1][0] if i+1<len(lead) else total_beats+lead[0][0]
        result.append((beat,ch,pitch,max(.08,next_beat-beat-.015),velocity))
    for pitch in sorted({e[2] for e in events if e[1]==3}):
        merged=[]
        for beat,ch,_,duration,velocity in sorted(e for e in events if e[1]==3 and e[2]==pitch):
            if merged and beat<=merged[-1][0]+merged[-1][3]+.02:
                old=merged[-1];merged[-1]=(old[0],ch,pitch,beat+duration-old[0],old[4])
            else:merged.append((beat,ch,pitch,duration,velocity))
        result.extend(merged)
    return sorted(result)


def compose_collection(track):
    """Independent Bb-major 4/4 reading theme with a slow, connected melody."""
    parts={0:dict(program=11,bank=0,label='柔和颤音琴旋律',volume=72,pan=61),
           1:dict(program=4,bank=0,label='电钢琴分解和弦',volume=68,pan=70),
           3:dict(program=48,bank=0,label='轻弦乐长音',volume=34,pan=55)}
    harmonies=[(46,[58,62,65]),(43,[58,62,67]),(39,[58,63,67]),(41,[57,60,65]),
               (38,[57,62,65]),(43,[58,62,67]),(39,[55,58,63]),(41,[57,60,65])]
    phrases=[[(0,62),(1.5,65),(3,70)],[(0,69),(2,67)],
             [(0,67),(1.5,65),(3,63)],[(0,60),(2.5,65)],
             [(0,69),(2,65)],[(0,67),(1.5,70),(3,74)],
             [(0,72),(2,70)],[(0,69),(2,65)],
             [(0,74),(2,70)],[(0,69),(1.5,67),(3,65)],
             [(0,67),(2,63)],[(0,65),(2.5,60)],
             [(0,62),(1.5,65),(3,69)],[(0,70),(2,67)],
             [(0,65),(2,63)],[(0,60),(2,65)]]
    events=[]
    for bar in range(track['bars']):
        base=bar*4;root,chord=harmonies[bar%8]
        for offset,pitch in phrases[bar%16]:events.append((base+offset,0,pitch,1.6,50+bar%3))
        for i,pitch in enumerate([root+12,chord[0],chord[1],chord[2]]):
            events.append((base+i,1,pitch,1.65,37 if i==0 else 31))
        for pitch in chord:events.append((base,3,pitch,4,27))
    return connect_phrases(events,track['bars']*4),parts


def compose_boss(track):
    """Restrained D-minor encounter cue; tension from pulse rather than loudness."""
    parts={0:dict(program=42,bank=0,label='大提琴主题',volume=74,pan=58),
           1:dict(program=0,bank=0,label='低音钢琴脉动',volume=68,pan=69),
           3:dict(program=48,bank=0,label='克制弦乐长音',volume=42,pan=74),
           9:dict(program=0,bank=128,label='低鼓与轻边击',volume=62,pan=64)}
    harmonies=[(38,[50,53,57]),(34,[50,53,58]),(43,[50,55,58]),(33,[49,52,57]),
               (38,[50,53,57]),(41,[48,53,57]),(34,[50,53,58]),(33,[49,52,57])]
    motifs=[[(0,62),(1.5,65),(2.5,64),(3.25,62)],[(0,65),(2,69),(3,67)],
            [(0,67),(1.5,65),(2.5,62)],[(0,64),(2,61),(3,57)],
            [(0,62),(1,69),(2.5,67),(3.25,65)],[(0,65),(2,64),(3,60)],
            [(0,62),(1.5,65),(3,62)],[(0,61),(1.5,64),(3,57)]]
    events=[]
    for bar in range(track['bars']):
        base=bar*4;root,chord=harmonies[bar%8]
        for offset,pitch in motifs[bar%8]:
            events.append((base+offset,0,pitch+(12 if 16<=bar<24 else 0),.9,53+bar%3))
        for i,pitch in enumerate([root,root+12,chord[1],chord[2],root+12,chord[1],chord[2],chord[1]]):
            events.append((base+i*.5,1,pitch,.66,43 if i in (0,4) else 33))
        for pitch in chord:events.append((base,3,pitch+12,4,31))
        for off in (0,2):events.append((base+off,9,36,.12,43))
        for off in (1,3):events.append((base+off,9,37,.10,26))
        if bar%4==3:events.append((base+3.5,9,45,.12,29))
    return connect_phrases(events,track['bars']*4),parts


def compose(track):
    if track['style']=='distinct_menu':return compose_menu(track)
    if track['style']=='distinct_collection':return compose_collection(track)
    if track['style']=='distinct_boss':return compose_boss(track)
    rng = np.random.default_rng(198603 + TRACKS.index(track))
    events = []
    parts = {}

    def part(channel, program, label, volume=95, pan=64, bank=0):
        parts[channel] = dict(program=program, bank=bank, label=label, volume=volume, pan=pan)

    def note(ch, beat, pitch, duration, velocity):
        jitter = float(rng.uniform(-.010,.010))
        events.append((max(0, beat + jitter), ch, int(pitch), max(.05,duration), int(np.clip(velocity+rng.integers(-4,5),1,116))))

    style = track['style']
    lead = {'menu':0, 'infant':10,'child':12,'teen':0,'young':0,'middle':0,'elder':71,'book':0,'ending':0}[style]
    part(0,lead,'主旋律',100,60)
    part(1,0,'钢琴伴奏',82,70)
    if style in ('menu','young','ending'): part(2,48 if style!='young' else 89,'轻弦乐' if style!='young' else '暖合成器',49,75)
    if style=='infant':
        part(2,11,'铝板琴',65,78);part(3,45,'轻拨弦',72,43);part(4,9,'钟琴点缀',47,83)
    if style=='child': part(2,24,'尤克里里',77,42,8)
    if style=='teen': part(2,24,'尼龙木吉他',75,42)
    if style=='middle': part(2,45,'弦乐拨奏',74,43)
    if style=='elder': part(2,42,'大提琴',58,42)
    if style in ('child','teen','young','middle'):
        part(9,0,'轻打击乐',62,64,128)

    bars = track['bars']
    for bar in range(bars):
        base = bar*4
        root, chord = CHORDS[bar % 16]
        if style=='middle':
            # Same melodic contour over lower, darker voicings.
            root = root-1 if root%12 in (1,6,11) else root
            chord = [n-1 if n%12 in (1,6,11) else n for n in chord]
        phrase = (A if bar//8 in (0,1,3) else B)[bar%8]
        lead_shift = 12 if style=='infant' else -12 if style=='middle' else 0
        sparse = style in ('book','ending')
        # Alternate phrases introduce breathing space instead of a continuous lead.
        for index,(offset,pitch,duration) in enumerate(phrase):
            if style=='book' and index%2==1: continue
            if sparse and bar in (3,7,11,15,23,31) and index>1: continue
            if style=='middle' and pitch%12 in (1,6,11): pitch-=1
            vel = 76 if style in ('child','teen') else 65 if style in ('menu','young') else 59
            note(0,base+offset,pitch+lead_shift,duration*(.84 if style=='child' else .95),vel)
            if style=='menu' and bar>=16 and index==0: note(0,base+offset,pitch-12,duration*.8,42)
        # Bass anchors the pulse without taking over the lane feedback.
        bass_pitch=root+12 if style in ('infant','book') else root
        bass_velocity=46 if sparse else 56
        note(1,base,bass_pitch,2.8 if sparse else 1.6,bass_velocity)
        if not sparse and style!='infant': note(1,base+2,root+12,1.4,47)

        if style in ('menu','teen','young','elder'):
            for k, offset in enumerate([0,.5,1,1.5,2,2.5,3,3.5]):
                pitch=chord[[0,1,2,1,0,2,3,2][k]]
                note(1,base+offset,pitch,.7 if style!='elder' else .9,43 if style=='elder' else 48)
        elif style in ('book','ending'):
            for off,pitch in zip([.25,1.25,2.5],chord[:3]): note(1,base+off,pitch,.9,38)
        elif style=='infant':
            for off,pitch in zip([0,1.5,2.5],chord[:3]): note(2,base+off,pitch,.85,42)
            for off,pitch in zip([.5,2.5],[chord[0],chord[2]]): note(3,base+off,pitch,.5,41)
            if bar%4==2: note(4,base+3,chord[3]+12,.55,39)
        elif style=='child':
            for off in [.5,1.5,2.5,3.5]:
                for k,pitch in enumerate(chord[:3]): note(2,base+off+k*.025,pitch,.29,52)
        elif style=='middle':
            for k,off in enumerate([0,.75,1.5,2,2.75,3.5]): note(2,base+off,chord[k%3]-12,.42,50)

        if style=='teen':
            for off in [0,1.5,2.5,3.5]:
                for k,pitch in enumerate(chord[:3]): note(2,base+off+k*.025,pitch-12,.55,49)
        if style in ('menu','young','ending'):
            if bar%2==0 and (style!='ending' or bar<10):
                for pitch in chord[:3]: note(2,base+.12,pitch,7.6,35 if style=='ending' else 43)
        if style=='elder':
            note(2,base,root+12,3.6,42)

        if 9 in parts and (bar>=4 or style=='child'):
            for off in [0,2]: note(9,base+off,36,.10,45 if style!='middle' else 48)
            for off in [1,3]: note(9,base+off,37,.10,32)
            for k in range(8): note(9,base+k*.5,42 if style!='child' else 82,.07,22+(k%2)*7)
            if bar%8==7: note(9,base+3.5,75,.08,26)

    if not track['loop']:
        # A proper tonic cadence, followed by a natural ring-out.
        last=bars*4-4
        events=[e for e in events if e[0]<last]
        for k,pitch in enumerate([38,50,62,66,69,74]): note(1,last+k*.08,pitch,3.7,53-k*2)
        note(0,last+.35,74,3.4,57)
    return sorted(events),parts


def save_midi(track,events,parts,path):
    midi=mido.MidiFile(ticks_per_beat=480)
    tempo=mido.MidiTrack();midi.tracks.append(tempo)
    tempo.append(mido.MetaMessage('track_name',name=track['title']))
    tempo.append(mido.MetaMessage('set_tempo',tempo=mido.bpm2tempo(track['bpm'])))
    tempo.append(mido.MetaMessage('time_signature',numerator=track.get('beats_per_bar',4),denominator=4))
    tempo.append(mido.MetaMessage('key_signature',key=track.get('key_signature','Dm' if track['style']=='middle' else 'D')))
    for ch,part in parts.items():
        tr=mido.MidiTrack();midi.tracks.append(tr)
        tr.append(mido.MetaMessage('track_name',name=part['label']))
        tr.append(mido.Message('control_change',channel=ch,control=0,value=part['bank'] if ch!=9 else 0))
        tr.append(mido.Message('program_change',channel=ch,program=part['program']))
        tr.append(mido.Message('control_change',channel=ch,control=7,value=part['volume']))
        tr.append(mido.Message('control_change',channel=ch,control=10,value=part['pan']))
        ticks=[]
        for beat,channel,pitch,duration,velocity in events:
            if channel==ch:
                ticks.extend([(round(beat*480),1,pitch,velocity),(round((beat+duration)*480),0,pitch,0)])
        last=0
        for tick,on,pitch,velocity in sorted(ticks):
            tr.append(mido.Message('note_on' if on else 'note_off',channel=ch,note=pitch,velocity=velocity,time=tick-last));last=tick
    # Chinese editable track titles are UTF-8 MIDI text meta events.
    midi.charset='utf-8'
    midi.save(path)


def render(track,events,parts):
    synth=tinysoundfont.Synth(gain=-12,samplerate=SR)
    sfid=synth.sfload(str(SF),max_voices=256)
    for ch,part in parts.items():
        synth.program_select(ch,sfid,part['bank'],part['program'],is_drums=ch==9)
        synth.control_change(ch,7,part['volume']);synth.control_change(ch,10,part['pan'])
    seconds=60/track['bpm']
    length=round(track['bars']*track.get('beats_per_bar',4)*seconds*SR)
    # Warm up one full loop so sustained notes and release tails already bridge the seam.
    repetitions=2 if track['loop'] else 1
    total=length*repetitions+(0 if track['loop'] else SR*5)
    schedule=[]
    for rep in range(repetitions):
        for beat,ch,pitch,duration,velocity in events:
            begin=round(beat*seconds*SR)+rep*length
            schedule.extend([(begin,1,ch,pitch,velocity),(round((beat+duration)*seconds*SR)+rep*length,0,ch,pitch,0)])
    output=np.zeros((total,2),dtype=np.float32)
    cursor=0
    for frame,on,ch,pitch,velocity in sorted(schedule):
        frame=min(frame,total)
        if frame>cursor: output[cursor:frame]=np.frombuffer(synth.generate_simple(frame-cursor),dtype=np.float32).reshape(-1,2);cursor=frame
        if frame>=total: break
        if on:synth.noteon(ch,pitch,velocity)
        else:synth.noteoff(ch,pitch)
    if cursor<total: output[cursor:]=np.frombuffer(synth.generate_simple(total-cursor),dtype=np.float32).reshape(-1,2)
    if track['loop']: output=output[length:].copy()
    # A restrained stereo room made from several delayed, damped reflections.
    dry=output.copy()
    for delay,gain in [(.037,.10),(.071,.075),(.113,.053),(.173,.036),(.251,.022)]:
        shift=round(delay*SR)
        if track['loop']: output+=np.roll(dry[:,::-1],shift,axis=0)*gain
        else:output[shift:]+=dry[:-shift,::-1]*gain
    peak=float(np.max(np.abs(output)))
    rms=float(np.sqrt(np.mean(output.astype(np.float64)**2)))
    # Same RMS target across arrangements; preserve headroom for gameplay SFX.
    gain=min(.075/max(rms,1e-9),.76/max(peak,1e-9))
    output*=gain
    if track['loop']:
        # Only 1.5 ms at the end is corrected to the first sample to remove a phase click.
        n=66
        correction=output[0]-output[-1]
        output[-n:]+=np.linspace(0,1,n,dtype=np.float32)[:,None]*correction
    else:
        n=SR*2;output[-n:]*=np.linspace(1,0,n,dtype=np.float32)[:,None]
        output[:441]*=np.linspace(0,1,441,dtype=np.float32)[:,None]
    return output


def main():
    if (DEST/'manifest.json').exists(): raise SystemExit('Existing music delivery preserved; edit clips/configuration in Unity instead.')
    for directory in (DEST,DEST/'Licenses',SOURCES,SOURCES/'MIDI',SOURCES/'Masters',AUDIO/'MusicPreview~'):
        directory.mkdir(parents=True,exist_ok=True)
        if '~' not in str(directory):meta(directory,folder=True)
    license_path=DEST/'Licenses/GeneralUser-GS-License.txt'
    shutil.copy2(WORK/'sourcing/GeneralUser-LICENSE.txt',license_path);meta(license_path)
    ffmpeg=imageio_ffmpeg.get_ffmpeg_exe()
    items=[]
    for track in TRACKS:
        print('Composing/rendering:',track['key'],flush=True)
        events,parts=compose(track)
        midi=SOURCES/'MIDI'/(track['file']+'.mid');save_midi(track,events,parts,midi)
        score=dict(track,parts=parts,notes=events)
        (SOURCES/'MIDI'/(track['file']+'.json')).write_text(json.dumps(score,ensure_ascii=False),encoding='utf-8')
        samples=render(track,events,parts)
        wav=SOURCES/'Masters'/(track['file']+'.wav')
        with wave.open(str(wav),'wb') as f:
            f.setnchannels(2);f.setsampwidth(2);f.setframerate(SR);f.writeframes((np.clip(samples,-.999,.999)*32767).astype('<i2').tobytes())
        ogg=DEST/(track['file']+'.ogg')
        subprocess.run([ffmpeg,'-v','error','-y','-i',str(wav),'-c:a','libvorbis','-q:a','6',str(ogg)],check=True)
        meta(ogg)
        peak=float(np.max(np.abs(samples)));rms=float(np.sqrt(np.mean(samples.astype(np.float64)**2)))
        assert peak<.95 and .018<rms<.12
        if track['loop']:assert float(np.max(np.abs(samples[0]-samples[-1])))<1e-5
        items.append(dict(track,duration=len(samples)/SR,samples=len(samples),peak=peak,rms=rms,
                          seam_delta=float(np.max(np.abs(samples[0]-samples[-1]))),
                          midi_notes=len(events),sha256=hashlib.sha256(ogg.read_bytes()).hexdigest(),guid=guid(ogg)))
        print('  seconds:',round(len(samples)/SR,3),'notes:',len(events),'peak:',round(peak,3),flush=True)
    manifest=dict(count=9,composition='Independent menu, collection and D-minor Boss cue plus six stage cues; rendered with GeneralUser GS 2.0.3.',
                  silent_contexts=['Ending'],
                  source_url='https://github.com/mrbumpy409/GeneralUser-GS',
                  soundfont_sha256=hashlib.sha256(SF.read_bytes()).hexdigest(),
                  license='GeneralUser GS License v2.0 permits private and commercial music creation; see included original license.',items=items)
    manifest_path=DEST/'manifest.json';manifest_path.write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8');meta(manifest_path)
    csvpath=DEST/'音乐清单.csv'
    with csvpath.open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.writer(f);writer.writerow(['场景','曲名','BPM','时长秒','乐器','情绪','循环','文件'])
        for t in items:writer.writerow([t['scene'],t['title'],t['bpm'],round(t['duration'],3),t['instruments'],t['mood'],t['loop'],t['file']+'.ogg'])
        writer.writerow(['结局','无背景音乐','','','','','',''])
    meta(csvpath)
    page='<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>浮生六阶 · 九首音乐试听</title><style>body{font:16px system-ui;background:#f5efdf;color:#44392c;max-width:950px;margin:30px auto;padding:20px}article{background:#fffaf0;border:1px solid #d7c6aa;border-radius:10px;padding:16px;margin:15px 0}audio{width:100%}p{line-height:1.6}button{padding:10px;color:#775421;background:#fffaf0;border:1px solid #b9854b}</style><h1>浮生六阶 · 主界面、图鉴、Boss与六时期音乐</h1><p>主界面为独立 F 大调三拍子连奏旋律，图鉴为独立降 B 大调舒缓旋律。Boss 使用独立战斗音乐，六时期保留各自音乐，结局无背景音乐。MIDI 与分轨音符数据保留在 MusicSource~，可继续编曲。</p><button onclick="document.querySelectorAll(\'audio\').forEach(a=>{a.pause();a.currentTime=0})">停止全部</button>'
    for t in items:page+=f'<article><h2>{t["scene"]} · {t["title"]}</h2><p>{t["instruments"]}<br>{t["mood"]} · {t["bpm"]} BPM · {t["duration"]:.1f} 秒</p><audio controls preload="none" {"loop" if t["loop"] else ""} src="../JourneyMusic/{t["file"]}.ogg"></audio></article>'
    page+='<script>document.querySelectorAll("audio").forEach(a=>{a.volume=.5;a.addEventListener("play",()=>document.querySelectorAll("audio").forEach(b=>{if(a!==b)b.pause()}))})</script></html>'
    (AUDIO/'MusicPreview~/音乐试听.html').write_text(page,encoding='utf-8')
    # Editable catalogue is installed once, after the clips are complete.
    for name in ['JourneyMusicSettings','JourneyMusic']:
        meta(ROOT/f'Assets/Script/Runtime/Audio/{name}.cs',mono=True)
    meta(ROOT/'Assets/Editor/JourneyMusicSettingsEditor.cs',mono=True)
    asset=AUDIO/'Resources/JourneyMusicSettings.asset'
    if not asset.exists():
        text='%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n'
        text+='  m_Script: {fileID: 11500000, guid: '+guid(ROOT/'Assets/Script/Runtime/Audio/JourneyMusicSettings.cs')+', type: 3}\n  m_Name: JourneyMusicSettings\n  m_EditorClassIdentifier: \n'
        text+='  musicEnabled: 1\n  masterVolume: 0.65\n  crossfadeSeconds: 1.4\n  pauseMultiplier: 0.55\n  bossMultiplier: 0.7\n  deathMultiplier: 0.18\n  tracks:\n'
        for index,t in enumerate(items):
            i=t.get('context',index)
            text+=f'  - context: {i}\n    label: "{t["scene"]} · {t["title"]}"\n    clip: {{fileID: 8300000, guid: {t["guid"]}, type: 3}}\n    enabled: 1\n    volume: {t["volume"]}\n    loop: {int(t["loop"])}\n'
        for i,label in [(8,'结局（无背景音乐）')]:
            text+=f'  - context: {i}\n    label: "{label}"\n    clip: {{fileID: 0}}\n    enabled: 0\n    volume: 0\n    loop: 0\n'
        asset.write_text(text,encoding='utf-8');meta(asset)
    zippath=AUDIO/'Delivery~/浮生六阶_九首含Boss音乐包_第四版.zip'
    with zipfile.ZipFile(zippath,'w',zipfile.ZIP_DEFLATED) as z:
        for f in DEST.rglob('*'):
            if f.is_file() and f.suffix!='.meta':z.write(f,'JourneyMusic/'+f.relative_to(DEST).as_posix())
        for f in (SOURCES/'MIDI').iterdir():z.write(f,'EditableMIDI/'+f.name)
        z.writestr('音乐试听.html',page.replace('../JourneyMusic/','JourneyMusic/'))
        guide=ROOT/'Assets/Documention/音乐配置与使用指引.md'
        if guide.exists():z.write(guide,guide.name)
    (WORK/'verification.json').write_text(json.dumps(dict(passed=True,**manifest),ensure_ascii=False,indent=2),encoding='utf-8')
    print('Installed nine music cues including Boss, silent ending, editable MIDI, stereo masters, catalogue, audition page and ZIP.',flush=True)


if __name__=='__main__':main()

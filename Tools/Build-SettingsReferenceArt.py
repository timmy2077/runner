"""Draw editable UI sprite parts using the supplied settings screenshot's geometry."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import math
import sys

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources/JourneyUI/SettingsReference'
OUT.mkdir(parents=True, exist_ok=True)
S = 4
INK = '#64472c'
PRIMARY = '#B9854B'

def save(name, size, paint):
    if '--only-audio' in sys.argv and not name.startswith('Audio'):
        return
    im = Image.new('RGBA', (round(size[0]*S), round(size[1]*S)))
    paint(im, ImageDraw.Draw(im))
    im.save(OUT / (name+'.png'))

def box(im, bounds, radius, colors, border=INK, width=1.4, highlight=True):
    coords = tuple(round(v*S) for v in bounds)
    mask = Image.new('L',im.size)
    ImageDraw.Draw(mask).rounded_rectangle(coords,radius=round(radius*S),fill=255)
    layer = Image.new('RGBA',im.size)
    d = ImageDraw.Draw(layer)
    from PIL import ImageColor
    stops = [ImageColor.getrgb(c) for c in colors]
    for y in range(coords[1],coords[3]+1):
        t = (y-coords[1])/max(1,coords[3]-coords[1])*(len(stops)-1)
        i = min(len(stops)-2,int(t)); f=t-i
        color=tuple(round(stops[i][k]*(1-f)+stops[i+1][k]*f) for k in range(3))+(255,)
        d.line((coords[0],y,coords[2],y), fill=color)
    im.alpha_composite(Image.composite(layer,Image.new('RGBA',im.size),mask))
    d=ImageDraw.Draw(im)
    if highlight:
        inset=2*S
        d.rounded_rectangle(tuple(v+(inset if i<2 else -inset) for i,v in enumerate(coords)),
                            radius=max(1,round((radius-2)*S)),outline='#fff9d8',width=round(.7*S))
    d.rounded_rectangle(coords,radius=round(radius*S),outline=border,width=round(width*S))

def panel(im,d):
    box(im,(2,2,230,280),8,['#fffbdc','#fff6d6'],border=PRIMARY,width=1.3)
save('Panel',(232,282),panel)

def button(im,d):
    box(im,(1,1,197,29),9,['#dcc097',PRIMARY,PRIMARY])
save('GoldButton',(198,30),button)
def contact(im,d):
    box(im,(1,1,197,29),9,['#dcc097',PRIMARY,PRIMARY])
save('ContactButton',(198,30),contact)
def language(im,d):
    box(im,(1,1,197,29),9,['#d8cbb0','#cab997'],highlight=False)
save('LanguageTrack',(198,30),language)
def selected(im,d):
    box(im,(1,1,103,29),9,['#dcc097',PRIMARY,PRIMARY])
save('SelectedLanguage',(104,30),selected)
def title(im,d):
    box(im,(1,1,165,27),14,['#dcc097',PRIMARY,PRIMARY],width=1.1)
save('TitlePill',(166,28),title)
def medallion(im,d):
    box(im,(1,1,49,49),24,['#fffceb','#fff0b5'],border='#8b753e',width=1.2)
save('GearBadge',(50,50),medallion)
def close(im,d):
    box(im,(1,1,33,33),16,['#e5cfac',PRIMARY],border=INK,width=1.2)
    for color,width in [('#694a2c',5),('#ed7851',2.8)]:
        d.line([(11*S,11*S),(23*S,23*S)],fill=color,width=round(width*S))
        d.line([(23*S,11*S),(11*S,23*S)],fill=color,width=round(width*S))
save('CloseButton',(34,34),close)

def gear(im,d):
    pts=[]
    for i in range(48):
        a=2*math.pi*i/48
        r=12 if i%6 in (1,2,3,4) else 9.3
        pts.append(((14+math.cos(a)*r)*S,(14+math.sin(a)*r)*S))
    d.polygon(pts,fill='#dcdac8',outline='#49483e',width=round(1.3*S))
    d.ellipse((8.5*S,8.5*S,19.5*S,19.5*S),fill='#fff8dc',outline='#49483e',width=round(1.2*S))
save('GearIcon',(28,28),gear)

def envelope(im,d):
    layer=Image.new('RGBA',(28*S,24*S)); k=ImageDraw.Draw(layer)
    k.rectangle((3*S,5*S,24*S,19*S),fill='#fffcef',outline='#514b3e',width=round(1.3*S))
    k.line([(3*S,18*S),(13.5*S,10*S),(24*S,18*S)],fill='#514b3e',width=S)
    k.line([(3*S,5*S),(13.5*S,14*S),(24*S,5*S)],fill='#514b3e',width=round(1.3*S))
    im.alpha_composite(layer.rotate(-15,resample=Image.Resampling.BICUBIC))
save('ContactIcon',(28,24),envelope)

def help_icon(im,d):
    # Rounded outlined question mark, drawn as a filled band with a yellow core.
    points=[]
    def bez(a,b,c,e):
        return [tuple(((1-t)**3*a[k]+3*(1-t)**2*t*b[k]+3*(1-t)*t*t*c[k]+t**3*e[k])*S for k in range(2))
                for t in (i/35 for i in range(36))]
    points+=bez((7,8),(6,1),(22,1),(20,9))
    points+=bez((20,9),(19,13),(12,12),(13,17))[1:]
    for color,width in [('#655328',5),('#ffe695',2.7)]:
        d.line(points,fill=color,width=round(width*S),joint='curve')
    d.ellipse((10.6*S,20*S,15.5*S,24.8*S),fill='#ffe695',outline='#655328',width=S)
save('HelpIcon',(28,28),help_icon)

def trash(im,d):
    d.polygon([(5*S,7*S),(20*S,7*S),(18*S,23*S),(7*S,23*S)],fill='#e6e4d8',outline='#575447',width=S)
    d.line((9*S,9*S,10*S,21*S),fill='#a8a694',width=S)
    d.ellipse((4*S,3*S,21*S,9*S),fill='#f9f9ed',outline='#575447',width=round(1.2*S))
    d.ellipse((16*S,15*S,26*S,25*S),fill='#f8f5e9',outline='#575447',width=S)
save('ClearSaveIcon',(28,28),trash)

def floppy(im,d):
    d.polygon([(4*S,3*S),(21*S,3*S),(25*S,7*S),(25*S,25*S),(4*S,25*S)],fill='#83acbe',outline='#4f5b58',width=round(1.1*S))
    d.rectangle((8*S,3*S,20*S,10*S),fill='#e7f3e9',outline='#56605a',width=S)
    d.rectangle((17*S,4*S,19*S,8*S),fill='#6c9bb2')
    d.rectangle((7*S,15*S,22*S,24*S),fill='#fffbda',outline='#56605a',width=round(.7*S))
    for y in (18,21):d.line((9*S,y*S,20*S,y*S),fill='#a5b5ac',width=round(.6*S))
save('ManualSaveIcon',(28,28),floppy)

def exit_icon(im,d):
    d.rectangle((3*S,2*S,18*S,26*S),fill='#c5d0bb',outline='#53533f',width=S)
    d.polygon([(4*S,3*S),(13*S,7*S),(13*S,22*S),(4*S,25*S)],fill='#ffdf7e',outline='#53533f',width=S)
    d.ellipse((9*S,13*S,10.6*S,15*S),fill='#65533c')
    d.polygon([(17*S,9*S),(22*S,9*S),(22*S,6*S),(29*S,13*S),(22*S,20*S),(22*S,17*S),(17*S,17*S)],fill='#e77e58',outline='#53533f',width=S)
save('ExitIcon',(32,28),exit_icon)

def audio_track(im,d):
    box(im,(1,1,139,11),5,['#d8cbb0','#cab997'],width=1.1,highlight=False)
save('AudioTrack',(140,12),audio_track)
def audio_fill(im,d):
    box(im,(1,1,139,11),5,['#dcc097',PRIMARY,PRIMARY],border=INK,width=.7)
save('AudioFill',(140,12),audio_fill)
def audio_handle(im,d):
    box(im,(1,1,21,21),10,['#fff8e8','#f0dab6','#e1bc87'],border=INK,width=1.2)
    d.line((9*S,7*S,9*S,15*S),fill='#b49954',width=round(.7*S))
    d.line((13*S,7*S,13*S,15*S),fill='#b49954',width=round(.7*S))
save('AudioHandle',(22,22),audio_handle)
print('Prepared reference settings sprite parts:',OUT)

"""Prepare the generated book and deterministic editable UI sprite parts."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import math
import sys

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Assets/Resources/JourneyUI/CollectionBook'
OUT.mkdir(parents=True, exist_ok=True)
ARROW_ONLY = '--only-page-arrow' in sys.argv
if not ARROW_ONLY:
    book = Image.open(ROOT / 'outputs/collection-book/book-generated.png').convert('RGBA')
    # Keep the generated cover and contours; clean blank writing areas for crisp UI.
    w,h = book.size
    for bounds in [(130,64,803,839),(832,64,1509,839)]:
        bounds = tuple(round(v * (w/1638 if i%2==0 else h/963)) for i,v in enumerate(bounds))
        mask = Image.new('L',book.size); d = ImageDraw.Draw(mask)
        d.rounded_rectangle(bounds,radius=round(w*.025),fill=255)
        mask = mask.filter(ImageFilter.GaussianBlur(7))
        paper = Image.new('RGBA',book.size)
        for y in range(h):
            t = y/h
            color = (255,round(247-7*t),round(225-12*t),255)
            ImageDraw.Draw(paper).line([(0,y),(w,y)],fill=color)
        book = Image.composite(paper,book,mask)
    book.save(OUT/'OpenBook.png')

S=3
def asset(name,size,paint):
    if ARROW_ONLY and name != 'PageArrow':
        return
    # The two tab portraits are now authored separately; preserve their latest artwork.
    if name in ('PersonIcon','BossIcon') and (OUT/(name+'.png')).exists():
        return
    im=Image.new('RGBA',(size[0]*S,size[1]*S)); d=ImageDraw.Draw(im)
    paint(d,S)
    im.resize(size,Image.Resampling.LANCZOS).save(OUT/(name+'.png'))

def frame(d,s):
    d.rounded_rectangle((3*s,3*s,209*s,325*s),radius=20*s,fill='#eeeddf',outline='#473329',width=3*s)
    d.rounded_rectangle((17*s,39*s,195*s,232*s),radius=10*s,fill='#ffdab7',outline='#473329',width=2*s)
asset('FlashcardFrame',(212,328),frame)

def tab(d,s):
    d.polygon([(22*s,3*s),(140*s,3*s),(140*s,69*s),(22*s,69*s),(3*s,36*s)],fill='white',outline='#3b2923',width=3*s)
asset('SideTab',(144,72),tab)

def badge(d,s):
    pts=[]
    for i in range(32):
        a=math.pi*i/16; r=(34 if i%2==0 else 29)*s
        pts.append((36*s+math.cos(a)*r,36*s+math.sin(a)*r))
    d.polygon(pts,fill='#377fce',outline='#4b4541',width=2*s)
    d.ellipse((15*s,15*s,57*s,57*s),fill='#fdf9ed',outline='#354c66',width=2*s)
asset('StageBadge',(72,72),badge)

def locked(d,s):
    d.rounded_rectangle((3*s,3*s,103*s,161*s),radius=13*s,fill='#d9d8cb',outline='#827c6b',width=2*s)
    d.rounded_rectangle((12*s,12*s,94*s,152*s),radius=9*s,outline='#efeee4',width=2*s)
    d.rounded_rectangle((48*s,54*s,58*s,94*s),radius=3*s,fill='#827c6b')
    d.rounded_rectangle((33*s,69*s,73*s,79*s),radius=3*s,fill='#827c6b')
asset('LockedCard',(106,164),locked)

def person(d,s):
    d.ellipse((24*s,6*s,48*s,30*s),fill='#fff6df',outline='#473329',width=2*s)
    d.rounded_rectangle((11*s,34*s,61*s,63*s),radius=15*s,fill='#fff6df',outline='#473329',width=2*s)
asset('PersonIcon',(72,72),person)

def ghost(d,s):
    d.rounded_rectangle((12*s,9*s,60*s,60*s),radius=23*s,fill='#fff6df',outline='#473329',width=3*s)
    d.polygon([(13*s,47*s),(13*s,65*s),(25*s,57*s),(36*s,65*s),(47*s,57*s),(59*s,65*s),(59*s,47*s)],fill='#fff6df')
    d.ellipse((25*s,28*s,31*s,40*s),fill='#473329'); d.ellipse((41*s,28*s,47*s,40*s),fill='#473329')
asset('BossIcon',(72,72),ghost)

def arrow(d,s):
    # Author the rightward curl, then mirror for the prefab's left-page sprite.
    # The NextPage Image already mirrors this sprite using its authored scale.
    def curve(a,b,c,e):
        return [tuple((1-t)**3*a[k]+3*(1-t)**2*t*b[k]+3*(1-t)*t*t*c[k]+t**3*e[k]
                      for k in range(2)) for t in (i/40 for i in range(41))]
    points = curve((23,56),(4,50),(8,29),(29,24))
    points += [(25,13),(56,9),(48,41),(40,32)]
    points += curve((40,32),(22,33),(15,46),(23,56))[1:]
    points = [((64-x)*s,y*s) for x,y in points]
    d.polygon(points,fill='#fff8ed')
    d.line(points+[points[0]],fill='#fff8ed',width=8*s,joint='curve')
    d.polygon(points,fill='#985c38')
    d.line(points+[points[0]],fill='#493026',width=3*s,joint='curve')
    d.line([(34*s,16*s),(13*s,13*s),(18*s,32*s)],fill='#d29a57',width=2*s,joint='curve')
asset('PageArrow',(64,64),arrow)

def close(d,s):
    d.ellipse((2*s,2*s,54*s,54*s),fill='#f5deba',outline='#4b3026',width=3*s)
    d.line([(20*s,20*s),(36*s,36*s)],fill='#4b3026',width=4*s)
    d.line([(36*s,20*s),(20*s,36*s)],fill='#4b3026',width=4*s)
asset('CloseButton',(56,56),close)
print('Prepared curved page arrow:' if ARROW_ONLY else 'Prepared book and UI sprites:',OUT)

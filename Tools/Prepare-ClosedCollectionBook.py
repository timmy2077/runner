"""Clean generated sticker-edge noise and export the matching closed book sprite."""
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw, ImageFilter

root = Path(__file__).resolve().parents[1]
source = Image.open(root / 'outputs/collection-book/closed-book-generated.png').convert('RGBA')
mask = Image.new('L', source.size)
mask.putdata([255 if a > 100 and r-g > 8 and r-b > 15 else 0
              for r,g,b,a in source.getdata()])
# Keep the contiguous warm book silhouette, fill the cream page interiors, and
# recreate a clean white sticker outline instead of retaining generated speckles.
mask = mask.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.MinFilter(5))
outside = mask.copy()
ImageDraw.floodfill(outside, (0,0), 128)
mask = outside.point(lambda v: 0 if v == 128 else 255)
mask = mask.filter(ImageFilter.GaussianBlur(1.5)).point(lambda v: 255 if v >= 128 else 0)
outline = mask.filter(ImageFilter.MaxFilter(27)).filter(ImageFilter.GaussianBlur(1))
result = Image.new('RGBA',source.size,'white')
result = Image.composite(source, result, mask.filter(ImageFilter.GaussianBlur(.55)))
result.putalpha(outline)
destination = root / 'Assets/Resources/JourneyUI/CollectionBook/ClosedBook.png'
result.save(destination)
print('Saved closed book:',destination)
print('Size:',result.size,'Alpha bounds:',outline.getbbox())

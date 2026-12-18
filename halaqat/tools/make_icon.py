"""Halaqat app icon: stacked vertical episode cards with a play mark, gold on warm dark."""
import sys, os
from PIL import Image, ImageDraw, ImageFilter
S = 1024
def bg(size=S):
    im = Image.new('RGB', (size, size), (11, 10, 15))
    g = Image.new('L', (size, size), 0); d = ImageDraw.Draw(g)
    d.ellipse((-size*0.25, -size*0.35, size*0.95, size*0.75), fill=255)
    g = g.filter(ImageFilter.GaussianBlur(size*0.18))
    warm = Image.new('RGB', (size, size), (120, 58, 12))
    im = Image.composite(warm, im, g.point(lambda v: int(v*0.85)))
    g2 = Image.new('L', (size, size), 0); d2 = ImageDraw.Draw(g2)
    d2.ellipse((size*0.45, size*0.55, size*1.3, size*1.3), fill=255)
    g2 = g2.filter(ImageFilter.GaussianBlur(size*0.2))
    cool = Image.new('RGB', (size, size), (30, 48, 90))
    return Image.composite(cool, im, g2.point(lambda v: int(v*0.6)))
def fg(size=S, scale=1.0):
    im = Image.new('RGBA', (size, size), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    cx, cy = size/2 - size*0.075*scale, size/2 + size*0.04*scale
    w, h = size*0.30*scale, size*0.50*scale; r = size*0.05*scale
    # back cards
    for k, a in ((2, 70), (1, 140)):
        off = size*0.075*k*scale
        box = (cx-w/2+off, cy-h/2-off*0.55, cx+w/2+off, cy+h/2-off*0.55)
        d.rounded_rectangle(box, r, fill=(242, 179, 61, a))
    box = (cx-w/2, cy-h/2, cx+w/2, cy+h/2)
    d.rounded_rectangle(box, r, fill=(242, 179, 61, 255))
    # play triangle (dark)
    t = size*0.11*scale; px = cx + t*0.12
    d.polygon([(px-t*0.5, cy-t*0.62), (px-t*0.5, cy+t*0.62), (px+t*0.62, cy)], fill=(20, 12, 6, 255))
    # progress bar
    by = cy + h/2 - size*0.07*scale
    d.rounded_rectangle((cx-w/2+size*0.04*scale, by, cx+w/2-size*0.04*scale, by+size*0.018*scale), size*0.01, fill=(20, 12, 6, 90))
    d.rounded_rectangle((cx-w/2+size*0.04*scale, by, cx-w/2+size*0.04*scale+(w-size*0.08*scale)*0.62, by+size*0.018*scale), size*0.01, fill=(20, 12, 6, 255))
    return im
out = sys.argv[1]
os.makedirs(out, exist_ok=True)
full = bg().convert('RGBA'); full.alpha_composite(fg(scale=1.15))
full.convert('RGB').save(f'{out}/icon-1024.png')
full.convert('RGB').resize((512, 512), Image.LANCZOS).save(f'{out}/icon-512.png')
bg().save(f'{out}/adaptive-bg.png'); fg(scale=0.82).save(f'{out}/adaptive-fg.png')
print('ok')

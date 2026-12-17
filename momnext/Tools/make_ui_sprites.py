#!/usr/bin/env python3
"""Draws the game's own UI art procedurally (no third-party assets): 9-slice button, panel, pill, ribbon and circle
sprites, glows and rays, and a set of cartoon sticker icons with a thick dark outline. Run once; the PNGs are committed.
Usage: make_ui_sprites.py <out dir>   (Assets/MomNext/Resources/UI). Borders for 9-slicing live in Editor/UiSpriteImport.cs."""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

OUT = sys.argv[1] if len(sys.argv) > 1 else "."
os.makedirs(OUT, exist_ok=True)
S = 4                     # supersampling for icons
INK = (45, 28, 58, 255)   # the outline colour of everything

def save(img, name):
    img.save(os.path.join(OUT, name + ".png"), optimize=True)

def rr(d, box, r, fill):
    d.rounded_rectangle(box, r, fill=fill)

def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(len(a)))

# ---------------- 9-slice frames (drawn at 4x, scaled down for clean anti-aliased edges) ----------------
def frame(w, h, radius, outline, lip, top=(255, 255, 255), bottom=(222, 222, 222), lipc=(150, 150, 150), inner_hi=True):
    W, H, R, O, L = w * S, h * S, radius * S, outline * S, lip * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    rr(d, (0, 0, W - 1, H - 1), R, INK)                                   # outline
    rr(d, (O, O, W - 1 - O, H - 1 - O), max(1, R - O), lipc + (255,))    # lip shows under the face
    face = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    fd = ImageDraw.Draw(face)
    for y in range(H):                                                    # vertical gradient for the face
        t = y / max(1, H - 1)
        fd.line([(0, y), (W, y)], fill=lerp(top, bottom, t) + (255,))
    mask = Image.new("L", (W, H), 0)
    rr(ImageDraw.Draw(mask), (O, O, W - 1 - O, H - 1 - O - L), max(1, R - O), 255)
    img.paste(face, (0, 0), mask)
    if inner_hi:                                                          # a thin bright rim under the top edge
        hi = Image.new("L", (W, H), 0); hd = ImageDraw.Draw(hi)
        rr(hd, (O + 3 * S, O + 3 * S, W - 1 - O - 3 * S, O + 3 * S + R), max(1, R - O - 3 * S), 120)
        rr(hd, (O + 3 * S, O + 6 * S, W - 1 - O - 3 * S, O + 6 * S + R), max(1, R - O - 3 * S), 0)
        white = Image.new("RGBA", (W, H), (255, 255, 255, 255))
        img = Image.composite(white, img, ImageChops.multiply(hi, mask))
    return img.resize((w, h), Image.LANCZOS)

def soft(w, h, radius, alpha=255):
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    m = Image.new("L", (W, H), 0)
    rr(ImageDraw.Draw(m), (0, 0, W - 1, H - 1), radius * S, alpha)
    img.putalpha(m)
    return img.resize((w, h), Image.LANCZOS)

def gloss(w, h, radius):
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (255, 255, 255, 0))
    m = Image.new("L", (W, H), 0); md = ImageDraw.Draw(m)
    rr(md, (0, 0, W - 1, H - 1), radius * S, 255)
    grad = Image.new("L", (W, H), 0); gd = ImageDraw.Draw(grad)
    for y in range(H):
        gd.line([(0, y), (W, y)], fill=int(150 * (1 - y / H) ** 1.4 + 25))
    img.putalpha(ImageChops.multiply(m, grad))
    return img.resize((w, h), Image.LANCZOS)

def circle_btn(n, outline, lip):
    N, O, L = n * S, outline * S, lip * S
    img = Image.new("RGBA", (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse((0, 0, N - 1, N - 1), fill=INK)
    d.ellipse((O, O, N - 1 - O, N - 1 - O), fill=(150, 150, 150, 255))
    face = Image.new("RGBA", (N, N), (0, 0, 0, 0)); fd = ImageDraw.Draw(face)
    for y in range(N):
        fd.line([(0, y), (N, y)], fill=lerp((255, 255, 255), (220, 220, 220), y / N) + (255,))
    m = Image.new("L", (N, N), 0); ImageDraw.Draw(m).ellipse((O, O, N - 1 - O, N - 1 - O - L), fill=255)
    img.paste(face, (0, 0), m)
    hi = Image.new("L", (N, N), 0); ImageDraw.Draw(hi).ellipse((N * .22, N * .1, N * .62, N * .34), fill=110)
    hi = hi.filter(ImageFilter.GaussianBlur(4 * S))
    img = Image.composite(Image.new("RGBA", (N, N), (255, 255, 255, 255)), img, ImageChops.multiply(hi, m))
    return img.resize((n, n), Image.LANCZOS)

def disc(n):
    N = n * S
    img = Image.new("RGBA", (N, N), (255, 255, 255, 0)); m = Image.new("L", (N, N), 0)
    ImageDraw.Draw(m).ellipse((0, 0, N - 1, N - 1), fill=255); img.putalpha(m)
    return img.resize((n, n), Image.LANCZOS)

def ribbon(w, h):
    W, H = w * S, h * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    tail, notch, o = 70 * S, 26 * S, 7 * S
    body_t, body_b = 10 * S, H - 26 * S
    # tails (behind, darker)
    for sx in (1, -1):
        x0 = 0 if sx == 1 else W
        pts = [(x0, body_t + 22 * S), (x0 + sx * tail * 1.25, body_t + 22 * S), (x0 + sx * tail * 1.25, H - 1), (x0, H - 1), (x0 + sx * notch, (body_t + 22 * S + H) / 2)]
        d.polygon(pts, fill=INK)
        inner = [(x0 + sx * o * 1.6, body_t + 22 * S + o), (x0 + sx * (tail * 1.25 - o), body_t + 22 * S + o), (x0 + sx * (tail * 1.25 - o), H - 1 - o), (x0 + sx * o * 1.6, H - 1 - o), (x0 + sx * (notch + o), (body_t + 22 * S + H) / 2)]
        d.polygon(inner, fill=(170, 170, 170, 255))
    rr(d, (tail * .55, body_t, W - tail * .55, body_b), 18 * S, INK)
    face = Image.new("RGBA", (W, H), (0, 0, 0, 0)); fd = ImageDraw.Draw(face)
    for y in range(H):
        fd.line([(0, y), (W, y)], fill=lerp((255, 255, 255), (215, 215, 215), y / H) + (255,))
    m = Image.new("L", (W, H), 0); rr(ImageDraw.Draw(m), (tail * .55 + o, body_t + o, W - tail * .55 - o, body_b - o), 12 * S, 255)
    img.paste(face, (0, 0), m)
    return img.resize((w, h), Image.LANCZOS)

def rays(n, count=16):
    N = n * 2
    img = Image.new("L", (N, N), 0); d = ImageDraw.Draw(img); c = N / 2
    for i in range(count):
        a0 = (i / count) * 2 * math.pi; a1 = a0 + math.pi / count
        d.polygon([(c, c), (c + math.cos(a0) * N, c + math.sin(a0) * N), (c + math.cos(a1) * N, c + math.sin(a1) * N)], fill=255)
    fall = Image.new("L", (N, N), 0); fd = ImageDraw.Draw(fall)
    for r in range(int(c), 0, -2):
        fd.ellipse((c - r, c - r, c + r, c + r), fill=int(255 * (1 - r / c) ** .8))
    a = ImageChops.multiply(img, fall)
    out = Image.new("RGBA", (N, N), (255, 255, 255, 0)); out.putalpha(a)
    return out.resize((n, n), Image.LANCZOS)

def glow(n):
    img = Image.new("L", (n, n), 0); d = ImageDraw.Draw(img); c = n / 2
    for r in range(int(c), 0, -1):
        d.ellipse((c - r, c - r, c + r, c + r), fill=int(255 * (1 - r / c) ** 2))
    out = Image.new("RGBA", (n, n), (255, 255, 255, 0)); out.putalpha(img); return out

def shadow(n, radius, blur):
    img = Image.new("L", (n, n), 0)
    rr(ImageDraw.Draw(img), (blur * 2, blur * 2, n - 1 - blur * 2, n - 1 - blur * 2), radius, 255)
    img = img.filter(ImageFilter.GaussianBlur(blur))
    out = Image.new("RGBA", (n, n), (0, 0, 0, 0)); out.putalpha(img); return out

def vgrad(w, h):
    img = Image.new("RGBA", (w, h), (255, 255, 255, 0)); a = Image.new("L", (w, h))
    ad = ImageDraw.Draw(a)
    for y in range(h): ad.line([(0, y), (w, y)], fill=int(255 * (y / (h - 1)) ** 1.6))
    img.putalpha(a); return img   # transparent at the bottom (row 0 = top in PIL), opaque at the top once flipped in Unity? keep: alpha grows downwards

save(frame(160, 160, 40, 7, 16, top=(255, 255, 255), bottom=(226, 226, 226), lipc=(138, 138, 138)), "ui_button")
save(gloss(128, 64, 30), "ui_gloss")
save(frame(192, 192, 54, 8, 0, top=(255, 255, 255), bottom=(236, 236, 236), lipc=(200, 200, 200)), "ui_panel")
save(soft(64, 64, 22), "ui_soft")
save(frame(128, 96, 48, 6, 0, top=(255, 255, 255), bottom=(232, 232, 232), lipc=(200, 200, 200), inner_hi=False), "ui_pill")
save(soft(64, 40, 20), "ui_pill_fill")
save(circle_btn(192, 9, 14), "ui_circle_btn")
save(disc(128), "ui_circle")
save(ribbon(384, 128), "ui_ribbon")
save(rays(512), "ui_rays")
save(glow(256), "ui_glow")
save(shadow(160, 48, 14), "ui_shadow")
save(vgrad(8, 256).transpose(Image.FLIP_TOP_BOTTOM), "ui_fade_top")   # opaque at the top row, clear at the bottom

# ---------------- sticker icons ----------------
GOLD, GOLD_D, GOLD_L = (255, 203, 64), (230, 146, 22), (255, 236, 150)
CYAN, CYAN_D, CYAN_L = (88, 222, 255), (28, 148, 222), (200, 246, 255)
RED, RED_D = (255, 86, 86), (200, 40, 50)
GREEN, GREEN_D = (98, 214, 92), (40, 150, 60)
ORANGE, PINK, PURPLE, BLUE, BLUE_D = (255, 140, 60), (255, 112, 166), (156, 108, 255), (66, 152, 246), (30, 96, 200)
WHITE, CREAM, BROWN, BROWN_D, GREY, GREY_D = (255, 255, 255), (255, 244, 220), (170, 104, 58), (112, 66, 36), (186, 190, 206), (120, 124, 146)
SKIN, HAIR = (255, 206, 160), (70, 44, 34)

def icon(name, fn, outline=8, hi=True, n=128):
    N = n * S
    layer = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    fn(d, N / 512.0, layer)
    a = layer.split()[3]
    grow = a.point(lambda v: 255 if v > 8 else 0)
    k = max(1, int(outline * S / 2))
    for _ in range(k): grow = grow.filter(ImageFilter.MaxFilter(5))
    base = Image.new("RGBA", (N, N), INK[:3] + (0,)); base.putalpha(grow)
    base.alpha_composite(layer)
    if hi:   # a soft highlight in the upper left, only on the shape
        h = Image.new("L", (N, N), 0); ImageDraw.Draw(h).ellipse((N * .12, N * .06, N * .62, N * .42), fill=70)
        h = h.filter(ImageFilter.GaussianBlur(10 * S))
        h = ImageChops.multiply(h, a)
        white = Image.new("RGBA", (N, N), (255, 255, 255, 255)); white.putalpha(h)
        base.alpha_composite(white)
    # keep a margin: shrink 6% so outlines never touch the edge
    save(base.resize((n, n), Image.LANCZOS), "icon_" + name)

def P(k, pts): return [(x * k, y * k) for x, y in pts]
def E(d, k, box, fill): d.ellipse([v * k for v in box], fill=fill)
def R(d, k, box, r, fill): d.rounded_rectangle([v * k for v in box], r * k, fill=fill)
def L(d, k, pts, w, fill): d.line(P(k, pts), fill=fill, width=int(w * k), joint="curve")
def star_pts(cx, cy, ro, ri, n=5, rot=-90):
    pts = []
    for i in range(n * 2):
        r = ro if i % 2 == 0 else ri; a = math.radians(rot + i * 180 / n)
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    return pts

def coin(d, k, _):
    E(d, k, (46, 46, 466, 466), GOLD_D); E(d, k, (46, 34, 466, 446), GOLD); E(d, k, (106, 90, 406, 390), GOLD_D); E(d, k, (116, 96, 396, 376), GOLD_L)
    d.polygon(P(k, star_pts(256, 238, 110, 50)), fill=GOLD)
def gem(d, k, _):
    top = [(150, 110), (362, 110), (462, 220), (256, 456), (50, 220)]
    d.polygon(P(k, top), fill=CYAN)
    d.polygon(P(k, [(150, 110), (362, 110), (330, 220), (182, 220)]), fill=CYAN_L)
    d.polygon(P(k, [(50, 220), (182, 220), (256, 456)]), fill=CYAN_D)
    d.polygon(P(k, [(330, 220), (462, 220), (256, 456)]), fill=(60, 190, 245))
    d.polygon(P(k, [(182, 220), (330, 220), (256, 456)]), fill=CYAN)
def cart(d, k, _):
    L(d, k, [(40, 110), (110, 110), (160, 330), (400, 330)], 34, GREY_D)
    d.polygon(P(k, [(120, 150), (470, 150), (420, 300), (160, 300)]), fill=ORANGE)
    for x in (210, 290, 370): L(d, k, [(x, 170), (x - 10, 285)], 16, (255, 190, 120))
    E(d, k, (150, 360, 240, 450), GREY_D); E(d, k, (330, 360, 420, 450), GREY_D)
    E(d, k, (175, 385, 215, 425), GREY); E(d, k, (355, 385, 395, 425), GREY)
def gear(d, k, _):
    c = 256
    for i in range(8):
        a = math.radians(i * 45)
        dx, dy = math.cos(a), math.sin(a); px, py = -dy, dx
        pts = [(c + dx * 150 + px * 52, c + dy * 150 + py * 52), (c + dx * 236 + px * 40, c + dy * 236 + py * 40), (c + dx * 236 - px * 40, c + dy * 236 - py * 40), (c + dx * 150 - px * 52, c + dy * 150 - py * 52)]
        d.polygon(P(k, pts), fill=GREY)
    E(d, k, (66, 66, 446, 446), GREY); E(d, k, (176, 176, 336, 336), GREY_D); E(d, k, (206, 206, 306, 306), (90, 92, 110))
def trophy(d, k, _):
    d.arc([v * k for v in (40, 110, 200, 290)], 90, 270, fill=GOLD_D, width=int(34 * k))
    d.arc([v * k for v in (312, 110, 472, 290)], 270, 90, fill=GOLD_D, width=int(34 * k))
    d.chord([v * k for v in (110, -60, 402, 340)], 0, 180, fill=GOLD)
    R(d, k, (110, 60, 402, 150), 10, GOLD)
    R(d, k, (226, 320, 286, 400), 8, GOLD_D); R(d, k, (150, 390, 362, 460), 20, BROWN)
    R(d, k, (190, 408, 322, 440), 8, GOLD_L)
    d.polygon(P(k, star_pts(256, 175, 60, 26)), fill=GOLD_L)
def gift(d, k, _):
    R(d, k, (70, 210, 442, 460), 24, RED); R(d, k, (46, 150, 466, 236), 22, (255, 120, 120))
    R(d, k, (226, 150, 286, 460), 6, GOLD)
    E(d, k, (130, 50, 262, 170), GOLD); E(d, k, (250, 50, 382, 170), GOLD)
    E(d, k, (168, 82, 236, 140), GOLD_D); E(d, k, (276, 82, 344, 140), GOLD_D); E(d, k, (222, 110, 290, 172), GOLD)
def play(d, k, _):
    d.polygon(P(k, [(140, 70), (452, 256), (140, 442)]), fill=WHITE)
def pause(d, k, _):
    R(d, k, (120, 80, 220, 432), 30, WHITE); R(d, k, (292, 80, 392, 432), 30, WHITE)
def speaker(d, k):
    R(d, k, (50, 190, 170, 322), 18, WHITE); d.polygon(P(k, [(140, 196), (290, 76), (290, 436), (140, 316)]), fill=WHITE)
def sound_on(d, k, _):
    speaker(d, k)
    d.arc([v * k for v in (250, 160, 380, 352)], -55, 55, fill=WHITE, width=int(34 * k))
    d.arc([v * k for v in (270, 90, 470, 422)], -55, 55, fill=WHITE, width=int(34 * k))
def sound_off(d, k, _):
    speaker(d, k)
    L(d, k, [(330, 180), (460, 330)], 44, RED); L(d, k, [(460, 180), (330, 330)], 44, RED)
def note(d, k):
    R(d, k, (200, 70, 240, 380), 12, WHITE); R(d, k, (380, 40, 420, 340), 12, WHITE)
    d.polygon(P(k, [(200, 70), (420, 30), (420, 110), (200, 150)]), fill=WHITE)
    E(d, k, (100, 330, 240, 440), WHITE); E(d, k, (280, 290, 420, 400), WHITE)
def music(d, k, _): note(d, k)
def music_off(d, k, _):
    note(d, k); L(d, k, [(60, 60), (452, 452)], 44, RED)
def vibrate(d, k, _):
    R(d, k, (170, 60, 342, 452), 34, BLUE); R(d, k, (192, 100, 320, 390), 12, CYAN_L); E(d, k, (236, 404, 276, 436), WHITE)
    for sx in (-1, 1):
        x = 256 + sx * 150
        L(d, k, [(x, 150), (x + sx * 30, 200), (x, 250), (x + sx * 30, 300), (x, 350)], 22, WHITE)
def back(d, k, _):
    d.polygon(P(k, [(60, 256), (240, 90), (240, 190), (450, 190), (450, 322), (240, 322), (240, 422)]), fill=WHITE)
def close(d, k, _):
    L(d, k, [(110, 110), (402, 402)], 96, WHITE); L(d, k, [(402, 110), (110, 402)], 96, WHITE)
def plus(d, k, _):
    R(d, k, (206, 70, 306, 442), 24, WHITE); R(d, k, (70, 206, 442, 306), 24, WHITE)
def lock(d, k, _):
    d.arc([v * k for v in (140, 50, 372, 300)], 180, 360, fill=GREY, width=int(50 * k))
    R(d, k, (140, 160, 165, 240), 4, GREY); R(d, k, (347, 160, 372, 240), 4, GREY)
    R(d, k, (90, 220, 422, 460), 40, GOLD); E(d, k, (226, 290, 286, 350), BROWN_D); R(d, k, (240, 320, 272, 400), 10, BROWN_D)
def tv_body(d, k):
    L(d, k, [(180, 40), (256, 120)], 22, GREY_D); L(d, k, [(332, 40), (256, 120)], 22, GREY_D)
    R(d, k, (40, 110, 472, 430), 44, PURPLE); R(d, k, (80, 150, 432, 390), 24, CYAN_L)
    R(d, k, (160, 420, 352, 470), 16, PURPLE)
def tv(d, k, _):
    tv_body(d, k); d.polygon(P(k, [(210, 200), (330, 270), (210, 340)]), fill=PURPLE)
def noads(d, k, _):
    tv_body(d, k); d.polygon(P(k, [(210, 200), (330, 270), (210, 340)]), fill=PURPLE)
    d.ellipse([v * k for v in (40, 40, 472, 472)], outline=RED, width=int(44 * k)); L(d, k, [(110, 110), (402, 402)], 44, RED)
def heart(d, k, _):
    E(d, k, (50, 70, 270, 290), RED); E(d, k, (242, 70, 462, 290), RED)
    d.polygon(P(k, [(62, 220), (450, 220), (256, 460)]), fill=RED)
    E(d, k, (110, 120, 190, 190), (255, 160, 160))
def hero(d, k, _):
    R(d, k, (120, 270, 392, 470), 90, ORANGE)
    E(d, k, (140, 50, 372, 282), SKIN)
    d.chord([v * k for v in (130, 30, 382, 230)], 180, 360, fill=HAIR); d.polygon(P(k, [(130, 130), (190, 100), (160, 170)]), fill=HAIR)
    E(d, k, (200, 150, 230, 186), INK); E(d, k, (282, 150, 312, 186), INK)
    d.arc([v * k for v in (210, 170, 302, 240)], 20, 160, fill=INK, width=int(12 * k))
def home(d, k, _):
    R(d, k, (100, 230, 412, 460), 16, CREAM); d.polygon(P(k, [(40, 260), (256, 60), (472, 260)]), fill=RED)
    R(d, k, (220, 320, 292, 460), 10, BROWN); R(d, k, (330, 90, 380, 190), 6, BROWN_D)
def replay(d, k, _):
    d.arc([v * k for v in (80, 80, 432, 432)], 40, 330, fill=WHITE, width=int(70 * k))
    d.polygon(P(k, [(330, 40), (470, 130), (330, 230)]), fill=WHITE)
def globe(d, k, _):
    E(d, k, (46, 46, 466, 466), BLUE)
    d.polygon(P(k, [(140, 110), (240, 90), (250, 170), (180, 230), (200, 300), (130, 290), (100, 200)]), fill=GREEN)
    d.polygon(P(k, [(300, 210), (400, 190), (430, 280), (360, 400), (300, 330)]), fill=GREEN)
    d.arc([v * k for v in (150, 46, 362, 466)], 0, 360, fill=CYAN_L, width=int(10 * k))
def sparkle(d, k, _):
    d.polygon(P(k, star_pts(230, 280, 200, 46, 4, -90)), fill=GOLD)
    d.polygon(P(k, star_pts(400, 110, 90, 24, 4, -90)), fill=GOLD_L)
def flag(d, k, _):
    R(d, k, (90, 40, 130, 470), 12, BROWN)
    d.polygon(P(k, [(130, 60), (290, 40), (440, 90), (420, 300), (280, 260), (130, 290)]), fill=PURPLE)
    d.polygon(P(k, star_pts(285, 165, 58, 24)), fill=GOLD)
def shirt(d, k, _):
    d.polygon(P(k, [(170, 60), (342, 60), (470, 150), (420, 250), (370, 220), (370, 460), (142, 460), (142, 220), (92, 250), (42, 150)]), fill=BLUE)
    d.chord([v * k for v in (196, 10, 316, 120)], 0, 180, fill=CYAN_L)
    R(d, k, (142, 300, 370, 340), 4, (120, 190, 255))
def star(d, k, _):
    d.polygon(P(k, star_pts(256, 270, 236, 104)), fill=GOLD)
    d.polygon(P(k, star_pts(256, 270, 120, 52)), fill=GOLD_L)
def wheel(d, k, _):
    cols = [RED, GOLD, GREEN, BLUE, PINK, ORANGE, PURPLE, CYAN]
    for i in range(8):
        d.pieslice([v * k for v in (46, 46, 466, 466)], i * 45 - 90, (i + 1) * 45 - 90, fill=cols[i])
    E(d, k, (206, 206, 306, 306), CREAM)
    d.polygon(P(k, [(216, 10), (296, 10), (256, 96)]), fill=RED_D)
def check(d, k, _):
    L(d, k, [(80, 270), (200, 390), (440, 120)], 90, GREEN)
def shield(d, k, _):
    d.polygon(P(k, [(256, 40), (440, 110), (420, 300), (256, 470), (92, 300), (72, 110)]), fill=BLUE)
    d.polygon(P(k, [(256, 80), (400, 136), (384, 290), (256, 420)]), fill=BLUE_D)
    L(d, k, [(170, 250), (240, 320), (350, 190)], 44, WHITE)
def info(d, k, _):
    E(d, k, (46, 46, 466, 466), BLUE); E(d, k, (222, 100, 290, 168), WHITE); R(d, k, (222, 200, 290, 410), 20, WHITE)
def book(d, k, _):
    d.polygon(P(k, [(40, 110), (250, 150), (250, 450), (40, 410)]), fill=CREAM)
    d.polygon(P(k, [(472, 110), (262, 150), (262, 450), (472, 410)]), fill=(255, 230, 190))
    for i in range(3):
        y = 210 + i * 60
        L(d, k, [(80, y), (210, y + 10)], 14, GREY_D); L(d, k, [(302, y + 10), (432, y)], 14, GREY_D)
    R(d, k, (244, 140, 268, 460), 8, RED)
def shoe(d, k, _):
    d.polygon(P(k, [(60, 200), (190, 170), (260, 250), (440, 300), (470, 380), (60, 380)]), fill=RED)
    R(d, k, (50, 370, 480, 430), 24, WHITE)
    for x in (170, 220, 270): L(d, k, [(x, 230), (x + 30, 260)], 14, WHITE)
def flame(d, k, _):
    d.polygon(P(k, [(256, 30), (330, 160), (410, 230), (420, 340), (360, 440), (256, 476), (152, 440), (92, 340), (110, 230), (170, 190), (180, 260), (230, 140)]), fill=ORANGE)
    d.polygon(P(k, [(256, 200), (320, 300), (330, 380), (256, 440), (182, 380), (200, 300)]), fill=GOLD)
def paw(d, k, _):
    E(d, k, (130, 230, 382, 450), BROWN)
    for box in ((70, 150, 160, 260), (160, 60, 250, 180), (262, 60, 352, 180), (352, 150, 442, 260)): E(d, k, box, BROWN)
def magnet(d, k, _):
    d.arc([v * k for v in (90, 150, 422, 470)], 0, 180, fill=RED, width=int(110 * k))
    R(d, k, (90, 60, 200, 318), 6, RED); R(d, k, (312, 60, 422, 318), 6, RED)
    R(d, k, (90, 40, 200, 130), 8, GREY); R(d, k, (312, 40, 422, 130), 8, GREY)
def pillow(d, k, _):
    d.polygon(P(k, [(40, 120), (130, 150), (256, 130), (382, 150), (472, 120), (440, 256), (472, 392), (382, 362), (256, 382), (130, 362), (40, 392), (72, 256)]), fill=(214, 196, 255))
    d.polygon(P(k, [(110, 190), (256, 170), (402, 190), (402, 320), (256, 340), (110, 320)]), fill=(236, 226, 255))
def scooter(d, k, _):
    L(d, k, [(330, 70), (380, 380)], 30, GREY_D); L(d, k, [(290, 70), (380, 70)], 30, GREY_D)
    R(d, k, (90, 350, 400, 400), 20, ORANGE)
    E(d, k, (50, 360, 170, 480), GREY_D); E(d, k, (340, 360, 460, 480), GREY_D)
    E(d, k, (85, 395, 135, 445), GREY); E(d, k, (375, 395, 425, 445), GREY)
def chat(d, k, _):
    R(d, k, (40, 70, 472, 360), 90, WHITE); d.polygon(P(k, [(120, 320), (110, 460), (230, 350)]), fill=WHITE)
    for x in (150, 256, 362): E(d, k, (x - 32, 184, x + 32, 248), PURPLE)
def food(d, k, _):
    d.polygon(P(k, [(150, 60), (362, 60), (300, 470), (212, 470)]), fill=(240, 200, 140))
    d.polygon(P(k, [(150, 60), (362, 60), (340, 150), (172, 150)]), fill=GREEN)
    for x, y in ((200, 90), (260, 100), (310, 85)): E(d, k, (x - 26, y - 26, x + 26, y + 26), RED)
    for y in (220, 300, 380): L(d, k, [(195 + (y - 220) * .12, y), (317 - (y - 220) * .12, y - 20)], 12, BROWN)
def dad(d, k, _):
    E(d, k, (100, 110, 412, 460), SKIN)
    d.chord([v * k for v in (90, 40, 422, 300)], 180, 360, fill=BLUE); R(d, k, (60, 150, 330, 190), 18, BLUE_D)
    E(d, k, (180, 250, 216, 290), INK); E(d, k, (296, 250, 332, 290), INK)
    d.polygon(P(k, [(150, 360), (256, 320), (362, 360), (330, 390), (256, 360), (182, 390)]), fill=HAIR)
def cat(d, k, _):
    d.polygon(P(k, [(70, 60), (210, 150), (90, 250)]), fill=ORANGE); d.polygon(P(k, [(442, 60), (302, 150), (422, 250)]), fill=ORANGE)
    E(d, k, (60, 120, 452, 470), ORANGE)
    E(d, k, (150, 230, 220, 310), INK); E(d, k, (292, 230, 362, 310), INK)
    E(d, k, (168, 244, 190, 268), WHITE); E(d, k, (310, 244, 332, 268), WHITE)
    d.polygon(P(k, [(236, 330), (276, 330), (256, 356)]), fill=PINK)
    for s in (-1, 1):
        for dy in (-12, 18): L(d, k, [(256 + s * 60, 350), (256 + s * 190, 350 + dy)], 8, INK)
def dog(d, k, _):
    E(d, k, (80, 90, 432, 450), (214, 160, 108))
    E(d, k, (30, 100, 150, 330), BROWN_D); E(d, k, (362, 100, 482, 330), BROWN_D)
    E(d, k, (170, 210, 230, 280), INK); E(d, k, (282, 210, 342, 280), INK)
    E(d, k, (180, 300, 332, 430), CREAM); E(d, k, (220, 310, 292, 360), INK)
    d.chord([v * k for v in (226, 380, 286, 470)], 0, 180, fill=PINK)
def crown(d, k, _):
    d.polygon(P(k, [(50, 150), (150, 260), (256, 90), (362, 260), (462, 150), (420, 410), (92, 410)]), fill=GOLD)
    R(d, k, (92, 380, 420, 440), 14, GOLD_D)
    for x, c in ((160, RED), (256, CYAN), (352, GREEN)): E(d, k, (x - 30, 300, x + 30, 360), c)
def coins_pile(d, k, _):
    for i, (x, y) in enumerate(((160, 330), (352, 330), (256, 250), (256, 120))):
        E(d, k, (x - 120, y - 40, x + 120, y + 100), GOLD_D); E(d, k, (x - 120, y - 70, x + 120, y + 70), GOLD); E(d, k, (x - 70, y - 40, x + 70, y + 40), GOLD_L)
def arrow_up(d, k, _):
    d.polygon(P(k, [(256, 40), (466, 260), (340, 260), (340, 470), (172, 470), (172, 260), (46, 260)]), fill=GREEN)
def ticket(d, k, _):
    d.polygon(P(k, [(40, 140), (472, 140), (472, 220), (440, 256), (472, 292), (472, 372), (40, 372), (40, 292), (72, 256), (40, 220)]), fill=PINK)
    d.polygon(P(k, star_pts(256, 256, 80, 34)), fill=GOLD)
def hand(d, k, _):
    R(d, k, (200, 40, 280, 300), 40, WHITE); R(d, k, (130, 220, 420, 470), 70, WHITE)
    for x in (280, 340): R(d, k, (x, 180, x + 70, 300), 34, WHITE)

ICONS = dict(coin=coin, gem=gem, cart=cart, gear=gear, trophy=trophy, gift=gift, play=play, pause=pause, sound_on=sound_on,
             sound_off=sound_off, music=music, music_off=music_off, vibrate=vibrate, back=back, close=close, plus=plus, lock=lock,
             tv=tv, noads=noads, heart=heart, hero=hero, home=home, replay=replay, globe=globe, sparkle=sparkle, flag=flag,
             shirt=shirt, star=star, wheel=wheel, check=check, shield=shield, info=info, book=book, shoe=shoe, flame=flame, paw=paw,
             magnet=magnet, pillow=pillow, scooter=scooter, chat=chat, food=food, dad=dad, cat=cat, dog=dog, crown=crown,
             coins_pile=coins_pile, arrow_up=arrow_up, ticket=ticket, hand=hand)
for name, fn in ICONS.items():
    icon(name, fn, hi=name not in ("play", "pause", "close", "plus", "back", "replay", "check", "sound_on", "sound_off", "music", "music_off", "hand"))
print("wrote", len(ICONS), "icons and frames to", OUT)

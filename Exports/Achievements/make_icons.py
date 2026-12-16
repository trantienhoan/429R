"""The Steam achievement icons (2026-12-15): a gold-ringed badge like the old Steam icon, a dark inner disc with a hint
of the group's colour, and in the middle a SILHOUETTE (one cream-gold shape) of the game's own art: the shop's item
icons and Blender renders of the models (icon_src/). Numbers in the game's Socake font.

    python Exports/Achievements/make_icons.py            (system Python with Pillow + numpy; from the repo root)
    python Exports/Achievements/make_icons.py --colour   (the first, full-colour look, into Icons_Colour/)

Writes Icons/<API_NAME>_ACHIEVED.png and <API_NAME>_UNACHIEVED.png (256 x 256: Steam's bulk-upload names; the grey
one is made from the colour one), plus sheet_achieved.png, sheet_locked.png and sheet_64.png to look over.
Silhouettes: each piece of art turns into one solid shape; DETAIL below keeps chosen inner parts as cut-outs (a
pumpkin's face); a thin gap is cut round each piece so overlapping pieces stay apart.
The renders in icon_src/ came from render_model.py (Blender, headless; see its first line).
"""
import math
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
SRC = os.path.join(HERE, "icon_src")
INV = os.path.join(ROOT, "Assets", "Data", "Inventory", "Icons")
SIL = "--colour" not in sys.argv   # silhouette look (default) or the full-colour one
OUT = os.path.join(HERE, "Icons" if SIL else "Icons_Colour")
TAG = "" if SIL else "_colour"
FONT = os.path.join(ROOT, "Assets", "Fonts", "socake", "Socake.ttf")
S = 1024          # work size (drawn big, scaled down for smooth edges)
SIZE = 256        # Steam's recommended size

# Cut-outs kept inside a silhouette, per art name: ("dark", k) = parts darker than k x the piece's middle brightness,
# ("bright", k) = parts brighter than k x it. Art not listed is a plain solid shape.
# ("face", k, warm) = a carved pumpkin face: dark parts plus the yellow glow (eyes, mouth).
DETAIL = {
    "bossbig_20": ("face", 0.3, 0.8), "slime_30": ("dark", 0.6), "fairy_30": ("dark", 0.42), "bee_45": ("dark", 0.42),
    "glove_r_315": ("dark", 0.6), "glove_l_45": ("dark", 0.6), "glove_r_270": ("dark", 0.6),
    "pot_30": ("bright", 1.3), "Pie_Knight_Shield_Legendary": ("bright", 1.3), "Elon_Boong": ("dark", 0.5),
    "Candy_5": ("dark", 0.5), "Candy_7": ("dark", 0.42), "Candy_8": ("dark", 0.5),
}
FILL_TOP, FILL_BOTTOM = (255, 240, 198), (226, 176, 92)   # the silhouette's cream-gold, lighter at the top
CUT = 13                                                  # gap round each piece (px at the 1024 work size)
DARK, LIGHT = (24, 14, 6, 255), (236, 200, 150, 255)       # drawn shapes: dark = a hole, light = solid

# Inner disc colour per group.
GROUP = {
    "story": (34, 92, 46), "gates": (78, 40, 110), "bonus": (128, 66, 18), "fight": (118, 28, 28),
    "break": (104, 70, 36), "grow": (30, 64, 128), "fun": (22, 96, 100),
}


# ---- helpers ----

def sil_piece(im, detail=None):
    """The art as white where it is solid and black where a cut-out goes (alpha kept). The black turns into holes."""
    a = np.asarray(im).astype(np.float32)
    alpha = a[..., 3]
    lum = a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114
    out = np.zeros_like(a)
    out[..., :3] = 255
    out[..., 3] = alpha
    if detail:
        kind, k = detail[0], detail[1]
        solid = alpha > 200
        mid = float(np.median(lum[solid])) if solid.any() else 128.0
        if kind == "face":
            r, g, b = a[..., 0], a[..., 1], a[..., 2]
            hole = (lum < k * mid) | ((g > detail[2] * r) & (b < 0.6 * g) & (lum > 120))
        else:
            hole = (lum < k * mid) if kind == "dark" else (lum > k * mid)
        hole &= solid
        m = Image.fromarray((hole * 255).astype(np.uint8)).filter(ImageFilter.MedianFilter(3 if max(im.size) < 300 else 5))
        out[np.asarray(m) > 127, :3] = 0
    return Image.fromarray(out.astype(np.uint8), "RGBA")


def art(im, name):
    return sil_piece(im, DETAIL.get(name)) if SIL else im


def load_src(name):
    return Image.open(os.path.join(SRC, name + ".png")).convert("RGBA")


def src(name):
    return art(load_src(name), name)


def inv(name, key=False):
    im = Image.open(os.path.join(INV, name + ".png")).convert("RGBA")
    if key:  # the older 128 px icons sit on a flat grey: take it out from the corners
        for xy in [(0, 0), (im.width - 1, 0), (0, im.height - 1), (im.width - 1, im.height - 1)]:
            ImageDraw.floodfill(im, xy, (0, 0, 0, 0), thresh=14)
    return art(im, name)


def trim(im):
    box = im.getchannel("A").point(lambda v: 255 if v > 10 else 0).getbbox()
    return im.crop(box) if box else im


def fit(im, w, h):
    im = trim(im)
    k = min(w / im.width, h / im.height)
    return im.resize((max(1, int(im.width * k)), max(1, int(im.height * k))), Image.LANCZOS)


def rotate(im, deg):
    return trim(im).rotate(deg, resample=Image.BICUBIC, expand=True)


def tint(im, rgb, amount):
    a = np.asarray(im).astype(np.float32)
    a[..., :3] = a[..., :3] * (1 - amount) + np.array(rgb, np.float32) * amount * (a[..., :3].mean(-1, keepdims=True) / 160 + 0.35)
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGBA")


def font(px):
    return ImageFont.truetype(FONT, int(px))


def badge(group):
    inner = np.array(GROUP[group], np.float32)
    if SIL:  # less colour: greyer and darker, the group only a hint
        grey = inner.mean()
        inner = (grey + (inner - grey) * 0.55) * 0.62
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    r = np.hypot(xx - S / 2, yy - S / 2) / (S / 2)
    img = np.zeros((S, S, 4), np.float32)
    # the square behind: near-black with a hint of the group colour
    img[..., :3] = inner * 0.22 + 6
    img[..., 3] = 255
    # inner disc: lighter in the middle
    disc = r < 0.87
    k = np.clip(1 - r / 0.87, 0, 1)[..., None]
    col = inner * (0.55 + 0.9 * k ** 1.3)
    img[disc, :3] = col[disc]
    # gold ring with a top-lit gradient and dark edges
    ring = (r >= 0.86) & (r <= 0.97)
    t = (yy / S)[..., None]
    gold = np.array([255, 226, 120], np.float32) * (1 - t) + np.array([170, 108, 26], np.float32) * t
    edge = np.clip(1 - np.abs(r - 0.915) / 0.055, 0, 1)[..., None] ** 0.6
    img[ring, :3] = (gold * (0.45 + 0.55 * edge))[ring]
    # thin dark lines both sides of the ring
    for rr in (0.86, 0.97):
        line = np.abs(r - rr) < 0.006
        img[line, :3] = np.array([40, 24, 6], np.float32)
    return Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGBA")


def outline_glow(im, rgb=(255, 240, 200), width=10, strength=0.55):
    # only the solid parts glow (a faded edge, like the boss head's, gets none)
    a = im.getchannel("A").point(lambda v: 255 if v > 200 else 0)
    grown = a.filter(ImageFilter.MaxFilter(width * 2 + 1)).filter(ImageFilter.GaussianBlur(width * 0.6))
    g = Image.new("RGBA", im.size, rgb + (0,))
    g.putalpha(grown.point(lambda v: int(v * strength)))
    return g


def paste(base, im, cx, cy, glow=True, shadow=True):
    """Pastes `im` centred at (cx, cy) with a drop shadow and a soft light outline (silhouettes: with a gap round it)."""
    pad = 40
    layer = Image.new("RGBA", (im.width + pad * 2, im.height + pad * 2), (0, 0, 0, 0))
    layer.alpha_composite(im, (pad, pad))
    x, y = int(cx - layer.width / 2), int(cy - layer.height / 2)
    if SIL:
        grown = layer.getchannel("A").point(lambda v: 255 if v > 100 else 0).filter(ImageFilter.GaussianBlur(CUT * 0.55))
        rim = Image.new("RGBA", layer.size, (0, 0, 0, 255))
        rim.putalpha(grown.point(lambda v: 255 if v > 10 else 0))
        base.alpha_composite(rim, (x, y))
        base.alpha_composite(layer, (x, y))
        return
    if shadow:
        sh = Image.new("RGBA", layer.size, (0, 0, 0, 0))
        sh.putalpha(layer.getchannel("A").filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v * 0.6)))
        base.alpha_composite(sh, (x + 6, y + 14))
    if glow:
        base.alpha_composite(outline_glow(layer), (x, y))
    base.alpha_composite(layer, (x, y))


def text(base, s, cy=0.79, px=210, fill=(255, 222, 110)):
    d = ImageDraw.Draw(base)
    f = font(px)
    while d.textlength(s, font=f) > S * 0.62 and px > 60:
        px -= 10
        f = font(px)
    d.text((S / 2, S * cy), s, font=f, fill=fill + (255,), anchor="mm", stroke_width=int(px * 0.09),
           stroke_fill=(48, 22, 6, 255))


def glow_behind(base, rgb, radius=0.36, cx=0.5, cy=0.5, strength=0.85):
    if SIL:
        return
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    r = np.hypot(xx - S * cx, yy - S * cy) / (S * radius)
    a = np.clip(1 - r, 0, 1) ** 1.6 * 255 * strength
    g = np.zeros((S, S, 4), np.uint8)
    g[..., :3] = rgb
    g[..., 3] = a.astype(np.uint8)
    base.alpha_composite(Image.fromarray(g, "RGBA"))


def starburst(base, rgb, points=12, r0=0.2, r1=0.38, cx=0.5, cy=0.47):
    d = ImageDraw.Draw(base)
    pts = []
    for i in range(points * 2):
        a = math.pi * i / points - math.pi / 2
        rr = (r1 if i % 2 == 0 else r0) * S
        pts.append((S * cx + math.cos(a) * rr, S * cy + math.sin(a) * rr))
    d.polygon(pts, fill=rgb + (255,), outline=(60, 30, 6, 255), width=8)


def motion_lines(base, cx, cy, angle_deg, n=3, length=0.2, spread=0.07, rgb=(255, 255, 255)):
    d = ImageDraw.Draw(base)
    a = math.radians(angle_deg)
    dx, dy = math.cos(a), math.sin(a)
    px, py = -dy, dx
    for i in range(n):
        o = (i - (n - 1) / 2) * spread * S
        sx, sy = S * cx + px * o, S * cy + py * o
        L = length * S * (1 - abs(i - (n - 1) / 2) * 0.25)
        d.line([(sx, sy), (sx - dx * L, sy - dy * L)], fill=rgb + (210,), width=22)


def crack(base, cx=0.5, cy=0.46, size=0.3, seed=3):
    rnd = np.random.default_rng(seed)
    d = ImageDraw.Draw(base)
    c = (S * cx, S * cy)
    for k in range(5):
        a = k * 2 * math.pi / 5 + rnd.uniform(-0.3, 0.3)
        pts = [c]
        p = c
        for step in range(4):
            a += rnd.uniform(-0.6, 0.6)
            L = S * size / 4 * rnd.uniform(0.7, 1.2)
            p = (p[0] + math.cos(a) * L, p[1] + math.sin(a) * L)
            pts.append(p)
        d.line(pts, fill=(30, 16, 6, 255), width=26, joint="curve")
        d.line(pts, fill=(255, 245, 220, 255), width=10, joint="curve")


def clover(base, cx=0.5, cy=0.46, r=0.16):
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    c = (S * cx, S * cy)
    d.line([(c[0], c[1]), (c[0] + S * 0.05, c[1] + S * 0.3)], fill=(40, 120, 40, 255), width=34)

    def leaf(fill, grow):
        for k in range(4):
            a = math.pi / 4 + k * math.pi / 2
            ux, uy = math.cos(a), math.sin(a)
            px, py = -uy, ux
            R = r * S
            lobe = R * 0.34 + grow
            for side in (-1, 1):
                ox = c[0] + ux * R * 0.9 + px * side * R * 0.3
                oy = c[1] + uy * R * 0.9 + py * side * R * 0.3
                d.ellipse([ox - lobe, oy - lobe, ox + lobe, oy + lobe], fill=fill)
            tip = (c[0] + ux * grow * 0.5, c[1] + uy * grow * 0.5)
            d.polygon([tip, (c[0] + ux * R * 0.95 + px * (R * 0.6 + grow), c[1] + uy * R * 0.95 + py * (R * 0.6 + grow)),
                       (c[0] + ux * R * 0.95 - px * (R * 0.6 + grow), c[1] + uy * R * 0.95 - py * (R * 0.6 + grow))], fill=fill)
    leaf((20, 70, 20, 255), 10)
    leaf((80, 200, 80, 255), 0)
    paste(base, trim(L), S * cx, S * cy + S * 0.04)


def sphere(base, cx, cy, r, rgb):
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float32)
    dx, dy = (xx - S * cx) / (S * r), (yy - S * cy) / (S * r)
    inside = dx * dx + dy * dy <= 1
    z = np.sqrt(np.clip(1 - dx * dx - dy * dy, 0, 1))
    light = np.clip(0.35 + 0.65 * (z * 0.7 - dx * 0.35 - dy * 0.45), 0, 1.2)
    img = np.zeros((S, S, 4), np.float32)
    img[..., :3] = np.array(rgb, np.float32) * light[..., None]
    spec = np.clip((1 - np.hypot(dx + 0.35, dy + 0.4) / 0.28), 0, 1) ** 2 * 255
    img[..., :3] += spec[..., None]
    img[..., 3] = inside * 255
    layer = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8), "RGBA")
    paste(base, art(trim(layer), "ball"), S * cx, S * cy, glow=False)


def heart(base, cx, cy, r, rgb=(230, 40, 50)):
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    x, y = S * cx, S * cy
    R = S * r
    for ox in (-0.5, 0.5):
        d.ellipse([x + ox * R - R * 0.55, y - R * 0.55, x + ox * R + R * 0.55, y + R * 0.55], fill=rgb + (255,))
    d.polygon([(x - R * 1.02, y + R * 0.12), (x + R * 1.02, y + R * 0.12), (x, y + R * 1.25)], fill=rgb + (255,))
    box = L.getbbox()
    paste(base, art(L.crop(box), "heart"), (box[0] + box[2]) / 2, (box[1] + box[3]) / 2, glow=False)


def jigsaw(base):
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    _jigsaw(ImageDraw.Draw(L))
    paste(base, trim(L), S * 0.5, S * 0.5)


def _jigsaw(d):
    c, h = S * 0.5, S * 0.2
    fill, line = (255, 170, 50, 255), (70, 36, 6, 255)
    d.rounded_rectangle([c - h, c - h - 20, c + h, c + h - 20], radius=24, fill=fill, outline=line, width=12)
    for (ox, oy) in [(0, -1), (1, 0)]:
        x, y = c + ox * h, c - 20 + oy * h
        d.ellipse([x - 62, y - 62, x + 62, y + 62], fill=fill, outline=line, width=12)
    d.ellipse([c - h - 62, c - 20 - 62, c - h + 62, c - 20 + 62], fill=(0, 0, 0, 0), outline=line, width=12)
    d.ellipse([c - h - 50, c - 20 - 50, c - h + 50, c - 20 + 50], fill=(0, 0, 0, 0))
    d.rounded_rectangle([c - h + 6, c - h - 14, c + h - 6, c + h - 26], radius=20, fill=fill)
    for (ox, oy) in [(0, -1), (1, 0)]:
        x, y = c + ox * h, c - 20 + oy * h
        d.ellipse([x - 50, y - 50, x + 50, y + 50], fill=fill)


def crosshair(base, cx=0.5, cy=0.46, r=0.27):
    d = ImageDraw.Draw(base)
    x, y, R = S * cx, S * cy, S * r
    d.ellipse([x - R, y - R, x + R, y + R], outline=(255, 70, 60, 255), width=20)
    for a in range(4):
        ang = a * math.pi / 2
        d.line([(x + math.cos(ang) * R * 0.7, y + math.sin(ang) * R * 0.7), (x + math.cos(ang) * R * 1.2, y + math.sin(ang) * R * 1.2)],
               fill=(255, 70, 60, 255), width=20)


def moon(base, cx=0.67, cy=0.29, r=0.13):
    x, y, R = S * cx, S * cy, S * r
    m = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(m)
    d.ellipse([x - R, y - R, x + R, y + R], fill=255)
    d.ellipse([x - R + R * 0.6, y - R - R * 0.3, x + R + R * 0.6, y + R - R * 0.3], fill=0)
    if not SIL:
        glow = Image.new("RGBA", (S, S), (255, 240, 190, 0))
        glow.putalpha(m.filter(ImageFilter.GaussianBlur(18)).point(lambda v: int(v * 0.6)))
        base.alpha_composite(glow)
    layer = Image.new("RGBA", (S, S), (255, 240, 190, 0))
    layer.putalpha(m)
    base.alpha_composite(layer)


def flame(base, cx, cy, r, rgb=(255, 150, 40), lean=0.0, tall=2.6):
    """One flame tongue: round at the bottom (cx, cy), thinning up a bent path to a tip, with a dark edge so tongues
    stay apart. lean > 0 bends the tip right."""
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    x0, y0, R = S * cx, S * cy, S * r
    steps = 60
    for grow, col in ((12, DARK), (0, rgb + (255,))):
        for i in range(steps + 1):
            t = i / steps
            x = x0 + R * (lean * t * t + 0.35 * math.sin(t * math.pi * 1.5) * t)
            y = y0 - R * tall * t
            rr = R * (1 - t) ** 0.9 + R * 0.04 + grow
            d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=col)
    base.alpha_composite(L)


def flames(base, cx=0.5, cy=0.55):
    d = ImageDraw.Draw(base)
    for i, (ox, h, w, col) in enumerate([(-0.17, 0.32, 0.11, (255, 120, 20)), (0.17, 0.3, 0.11, (255, 120, 20)),
                                         (0, 0.4, 0.14, (255, 90, 10)), (-0.08, 0.26, 0.08, (255, 210, 60)),
                                         (0.09, 0.24, 0.08, (255, 210, 60))]):
        x, y = S * (cx + ox), S * cy
        d.polygon([(x - S * w, y), (x, y - S * h), (x + S * w, y)], fill=col + (235,))
        d.ellipse([x - S * w, y - S * w, x + S * w, y + S * w], fill=col + (235,))


def pins(base):
    d = ImageDraw.Draw(base)
    for i, ox in enumerate([-0.16, 0.0, 0.16]):
        x, y = S * (0.6 + ox * 0.75), S * (0.38 - (0.03 if i == 1 else 0))
        d.ellipse([x - 40, y - 120, x + 40, y - 40], fill=(250, 250, 250, 255), outline=(60, 40, 40, 255), width=8)
        d.ellipse([x - 62, y - 50, x + 62, y + 120], fill=(250, 250, 250, 255), outline=(60, 40, 40, 255), width=8)
        d.rectangle([x - 40, y - 58, x + 40, y - 40], fill=(60, 20, 20, 255) if SIL else (210, 30, 30, 255))


def up_arrow(base, cx=0.5, cy=0.28):
    d = ImageDraw.Draw(base)
    x, y = S * cx, S * cy
    d.polygon([(x, y - 90), (x + 110, y + 30), (x + 45, y + 30), (x + 45, y + 80), (x - 45, y + 80), (x - 45, y + 30),
               (x - 110, y + 30)], fill=(120, 240, 120, 255), outline=(20, 70, 20, 255), width=10)


def beam(base, x0, y0, x1, y1, rgb, width=34):
    d = ImageDraw.Draw(base)
    d.line([(S * x0, S * y0), (S * x1, S * y1)], fill=rgb + (120,), width=width * 2)
    d.line([(S * x0, S * y0), (S * x1, S * y1)], fill=(255, 255, 230, 255), width=width // 2)


def stars(base, pts, rgb=(255, 230, 90)):
    for (cx, cy, r) in pts:
        starburst(base, rgb, points=5, r0=r * 0.45, r1=r, cx=cx, cy=cy)


# ---- the icons ----

def boss_head():
    im = load_src("bossbig_20").crop((486, 168, 714, 396))
    if SIL:  # just the head and its stem: an oval round the head, everything above it
        m = Image.new("L", im.size, 0)
        d = ImageDraw.Draw(m)
        d.ellipse([14, 50, 218, 222], fill=255)
        d.rectangle([90, 0, im.width, 80], fill=255)
        im.putalpha(Image.fromarray(np.minimum(np.asarray(im.getchannel("A")), np.asarray(m))))
        return art(trim(im), "bossbig_20")
    # the body below the head fades out (no hard cut edge)
    a = np.asarray(im).astype(np.float32)
    h = a.shape[0]
    fade = np.clip((h * 0.97 - np.arange(h)) / (h * 0.3), 0, 1)[:, None]
    a[..., 3] *= fade
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def silhouette(base, layer):
    """Turns everything drawn on `layer` into one cream-gold shape (dark parts = holes) with a dark edge and a soft
    shadow, on the badge."""
    a = np.asarray(layer).astype(np.float32)
    lum = a[..., 0] * 0.299 + a[..., 1] * 0.587 + a[..., 2] * 0.114
    m = np.clip((a[..., 3] - 140) / 60, 0, 1) * np.clip((lum - 60) / 30, 0, 1)
    M = Image.fromarray((m * 255).astype(np.uint8), "L")
    shadow = Image.new("L", (S, S), 0)
    shadow.paste(M.filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * 0.6)), (0, 14))
    edge = M.filter(ImageFilter.GaussianBlur(4)).point(lambda v: 255 if v > 24 else 0).filter(ImageFilter.GaussianBlur(1.2))
    for mask, rgb in ((shadow, (0, 0, 0)), (edge, (22, 12, 4))):
        im = Image.new("RGBA", (S, S), rgb + (0,))
        im.putalpha(mask)
        base.alpha_composite(im)
    t = np.linspace(0, 1, S, dtype=np.float32)[:, None, None]
    grad = np.array(FILL_TOP, np.float32) * (1 - t) + np.array(FILL_BOTTOM, np.float32) * t
    fill = np.zeros((S, S, 4), np.uint8)
    fill[..., :3] = np.broadcast_to(grad, (S, S, 3)).astype(np.uint8)
    fill[..., 3] = (m * 255).astype(np.uint8)
    base.alpha_composite(Image.fromarray(fill, "RGBA"))
    return base


def make(api):
    g, draw = ICONS[api]
    if not SIL:
        base = badge(g)
        draw(base)
        return base
    layer = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    draw(layer)
    return silhouette(badge(g), layer)


B = 0.62 * S   # emblem box


def single(im, box=B, cy=0.5, **kw):
    return lambda base: paste(base, fit(im, box, box), S / 2, S * cy, **kw)


def with_text(im, s, box=0.52 * S, cy=0.42):
    def f(base):
        paste(base, fit(im, box, box), S / 2, S * cy)
        text(base, s)
    return f


def ROOFTOP(base):
    """Up on the Roof: the rooftop's pumpkin tree, grown (user 2026-12-16: "the Tree and the moon")."""
    moon(base, cx=0.73, cy=0.26, r=0.1)
    paste(base, fit(src("tree_0"), 0.56 * S, 0.56 * S), S * 0.45, S * 0.57)


def BEAT(base):
    if SIL:  # the sword behind, the head in front (the face stays clear)
        paste(base, fit(rotate(inv("Pie_Knight_Sword_Legendary"), -40), 0.66 * S, 0.66 * S), S * 0.5, S * 0.5)
        paste(base, fit(boss_head(), 0.44 * S, 0.44 * S), S * 0.46, S * 0.54)
        return
    paste(base, fit(boss_head(), 0.56 * S, 0.56 * S), S * 0.5, S * 0.47)
    paste(base, fit(rotate(inv("Pie_Knight_Sword_Legendary"), -40), 0.58 * S, 0.58 * S), S * 0.52, S * 0.52)


def ALLGATES(base):
    paste(base, fit(inv("Green_Seed"), 0.3 * S, 0.3 * S), S * 0.32, S * 0.56)
    paste(base, fit(inv("Yellow_Seed"), 0.3 * S, 0.3 * S), S * 0.68, S * 0.56)
    paste(base, fit(inv("Boss_Seed"), 0.34 * S, 0.34 * S), S * 0.5, S * 0.36)


def SLIMES(base):
    crosshair(base, r=0.3)
    paste(base, fit(src("slime_30"), 0.42 * S, 0.42 * S), S * 0.5, S * 0.47)
    text(base, "HARD", px=170)


def BRIDGE(base):
    d = ImageDraw.Draw(base)
    pts = [(S * (0.12 + i * 0.04), S * (0.6 + 0.05 * math.sin(i * 1.1))) for i in range(10)]
    d.line(pts, fill=(60, 20, 10, 255), width=70, joint="curve")
    d.line(pts, fill=(220, 60, 60, 255), width=46, joint="curve")
    paste(base, fit(src("glove_r_270"), 0.42 * S, 0.42 * S), S * 0.62, S * 0.5)


def BOWLING(base):
    pins(base)
    sphere(base, 0.36, 0.6, 0.16, (230, 240, 255))


def TOTEM(base):
    p = fit(src("pumpkin0_30"), 0.26 * S, 0.26 * S)
    for i, y in enumerate([0.68, 0.5, 0.32]):
        paste(base, p, S * 0.5, S * y, glow=(i == 0))
    stars(base, [(0.5, 0.14, 0.07)])


def KO(base):
    starburst(base, (255, 210, 60), r0=0.22, r1=0.4, cy=0.44)
    paste(base, fit(src("glove_r_315"), 0.46 * S, 0.46 * S), S * 0.5, S * 0.42)
    text(base, "K.O.!", px=200)


def RUNNER(base):
    motion_lines(base, 0.42, 0.42, 0, n=3, length=0.22, spread=0.09)
    paste(base, fit(inv("Candy_4"), 0.36 * S, 0.36 * S), S * 0.58, S * 0.42)
    text(base, "500m", px=190)


def BUGS1000(base):
    paste(base, fit(src("spidertop_160"), 0.3 * S, 0.3 * S), S * 0.3, S * 0.42)
    paste(base, fit(src("bee_45"), 0.3 * S, 0.3 * S), S * 0.7, S * 0.42)
    paste(base, fit(src("roach_45"), 0.34 * S, 0.34 * S), S * 0.5, S * 0.5)
    text(base, "1000", px=170)


def THROW(base):
    motion_lines(base, 0.42, 0.52, -25, n=3, length=0.24, spread=0.08)
    paste(base, fit(rotate(inv("Weapon_Frying_Pan"), -60), 0.5 * S, 0.5 * S), S * 0.58, S * 0.45)


def ARROW(base):
    beam(base, 0.16, 0.78, 0.84, 0.2, (140, 255, 170))
    paste(base, fit(rotate(src("bow_90"), -40), 0.62 * S, 0.62 * S), S * 0.46, S * 0.52, glow=False)


def FAIRY(base):
    glow_behind(base, (150, 255, 120), radius=0.42)
    beam(base, 0.5, 0.5, 0.92, 0.82, (150, 255, 120), width=30)
    paste(base, fit(src("fairy_30"), 0.56 * S, 0.56 * S), S * 0.46, S * 0.46)


def HOT(base):
    if SIL:
        for cx, cy, r, lean, tall in ((0.33, 0.5, 0.085, -1.2, 2.3), (0.67, 0.5, 0.085, 1.2, 2.3), (0.5, 0.46, 0.11, 0.5, 2.7)):
            flame(base, cx, cy, r, lean=lean, tall=tall)
        paste(base, fit(src("glove_r_315"), 0.4 * S, 0.4 * S), S * 0.5, S * 0.6)
        return
    flames(base, cy=0.62)
    paste(base, fit(tint(src("glove_r_315"), (255, 60, 10), 0.35), 0.44 * S, 0.44 * S), S * 0.5, S * 0.47)


def SLAP(base):
    motion_lines(base, 0.36, 0.56, 30, n=3, length=0.18, spread=0.08)
    paste(base, fit(rotate(src("roach_0"), 35), 0.44 * S, 0.44 * S), S * 0.56, S * 0.44)
    stars(base, [(0.78, 0.26, 0.06), (0.26, 0.3, 0.045)])


def BUGBOSSES(base):
    paste(base, fit(src("spidertop_160"), 0.32 * S, 0.32 * S), S * 0.28, S * 0.5)
    paste(base, fit(src("bee_45"), 0.32 * S, 0.32 * S), S * 0.72, S * 0.5)
    paste(base, fit(src("roach_45"), 0.36 * S, 0.36 * S), S * 0.5, S * 0.6)
    stars(base, [(0.5, 0.24, 0.1)], rgb=(255, 215, 70))


def NOSWEAT(base):
    """No Sweat: a sweat drop with a "no" sign over it (user 2026-12-16: "a water drop and a block icon over it")."""
    # The drop: a round bottom and two straight sides up to its tip.
    cx, cy, r, tip = S * 0.5, S * 0.59, S * 0.13, S * 0.27
    th = math.acos(r / tip)  # the sides touch the circle this far round from its top
    pts = [(cx, cy - tip)]
    for i in range(121):
        f = th + i / 120 * (2 * math.pi - 2 * th)
        pts.append((cx + r * math.sin(f), cy - r * math.cos(f)))
    d = ImageDraw.Draw(base)
    drop_rgb = LIGHT if SIL else (90, 170, 235, 255)
    d.polygon(pts, fill=drop_rgb)
    # Its shine, a little cut-out on the lower left.
    sx, sy = cx - r * 0.5, cy + r * 0.05
    d.ellipse([sx - r * 0.13, sy - r * 0.3, sx + r * 0.13, sy + r * 0.3], fill=DARK if SIL else (225, 245, 255, 255))
    # The "no" sign: a ring and a slash (top left to bottom right), a dark gap round them where they cross the drop.
    rx, ry, R, w = S * 0.5, S * 0.5, S * 0.3, S * 0.055
    k = math.sqrt(0.5)
    sign_rgb = LIGHT if SIL else (215, 40, 35, 255)
    for width, rgb in ((w + CUT * 2, DARK), (w, sign_rgb)):
        if SIL or rgb != DARK:
            d.ellipse([rx - R, ry - R, rx + R, ry + R], outline=rgb, width=int(width))
            d.line([(rx - R * k, ry - R * k), (rx + R * k, ry + R * k)], fill=rgb, width=int(width))
    if SIL:
        # (The dark gap's outer half spills past the ring: keep it inside, so the sign's edge stays clean.)
        d.ellipse([rx - R - w, ry - R - w, rx + R + w, ry + R + w], outline=(0, 0, 0, 0), width=int(w * 0.5 + CUT))


def squash(im, k):
    im = trim(im)
    return im.resize((im.width, max(1, int(im.height * k))), Image.LANCZOS)


def splat(base, cx, cy, r, seed=5):
    """A flat splat on the floor: a squashed blob with spikes out to drops."""
    rnd = np.random.default_rng(seed)
    rgb = LIGHT if SIL else (120, 200, 60, 255)
    R = r * S
    L = Image.new("RGBA", (int(R * 2.8), int(R * 2.8)), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    c = L.width / 2
    d.ellipse([c - R, c - R * 0.6, c + R, c + R * 0.6], fill=rgb)
    for i in range(9):
        a = 2 * math.pi * i / 9 + rnd.uniform(-0.25, 0.25)
        far, rr = R * rnd.uniform(1.08, 1.3), R * rnd.uniform(0.08, 0.15)
        x, y = c + math.cos(a) * far, c + math.sin(a) * far * 0.6
        d.line([(c + math.cos(a) * R * 0.8, c + math.sin(a) * R * 0.48), (x, y)], fill=rgb, width=int(rr * 1.2))
        d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=rgb)
    paste(base, trim(L), S * cx, S * cy, glow=False)


def flip_flop(w, h):
    """A flip-flop seen from above, toe up: a foot-shaped sole, the V strap and the toe post."""
    L = Image.new("RGBA", (int(w), int(h)), (0, 0, 0, 0))
    d = ImageDraw.Draw(L)
    sole = LIGHT if SIL else (70, 150, 230, 255)
    strap = DARK if SIL else (240, 240, 245, 255)
    left, right = [], []
    for i in range(41):
        t = i / 40                                   # 0 = toe end, 1 = heel end
        y = h * (0.02 + 0.96 * t)
        half = 0.5 * w * (0.46 + 0.5 * math.exp(-((t - 0.24) / 0.2) ** 2) + 0.28 * math.exp(-((t - 0.84) / 0.14) ** 2))
        half *= math.sqrt(max(0.0, 1 - ((t - 0.5) / 0.5) ** 8))   # rounded ends
        left.append((w / 2 - half, y))
        right.append((w / 2 + half, y))
    d.polygon(left + right[::-1], fill=sole)
    post = (w * 0.47, h * 0.17)
    d.line([(w * 0.12, h * 0.5), post, (w * 0.88, h * 0.5)], fill=strap, width=int(w * 0.1), joint="curve")
    d.ellipse([post[0] - w * 0.07, post[1] - w * 0.07, post[0] + w * 0.07, post[1] + w * 0.07], fill=strap)
    return L


def tally(base, cx, cy, h=0.2):
    """Tally marks: four strokes and one across (counting on)."""
    def f(d, w, hh):
        for i in range(4):
            x = w * (0.14 + 0.24 * i)
            d.line([(x, hh * 0.06), (x - w * 0.04, hh * 0.94)], fill=LIGHT, width=int(w * 0.1))
        d.line([(w * 0.02, hh * 0.72), (w * 0.98, hh * 0.3)], fill=LIGHT, width=int(w * 0.1))
    drawn(base, h * S * 0.9, h * S, S * cx, S * cy, f)


BUG_ART = {"spider": "spidertop_160", "roach": "roach_0", "bee": "bee_45"}
BUG_ROW = [("spider", 0.27, 0.59, 0.095), ("roach", 0.5, 0.6, 0.1), ("bee", 0.73, 0.59, 0.085)]


def HEAD(base, cx, cy, size, seed=0, cracked=True):
    """A round head, pumpkin or snowball alike (no stem, no snow cap): round eyes, a jagged grin, a crack."""
    def f(d, w, h):
        d.ellipse([w * 0.02, h * 0.04, w * 0.98, h * 0.96], fill=LIGHT if SIL else (240, 140, 40, 255))
        hole = DARK
        for ex in (0.31, 0.69):
            d.ellipse([w * (ex - 0.1), h * 0.28, w * (ex + 0.1), h * 0.5], fill=hole)
        teeth = [(0.2, 0.6), (0.3, 0.7), (0.4, 0.63), (0.5, 0.73), (0.6, 0.63), (0.7, 0.7), (0.8, 0.6)]
        top = [(w * x, h * y) for x, y in teeth]
        low = [(w * x, h * (y + 0.09 + 0.1 * (1 - abs(x - 0.5) * 2))) for x, y in reversed(teeth)]
        d.polygon(top + low, fill=hole)
        if cracked:
            rnd = np.random.default_rng(seed)
            x, y = w * 0.6, h * 0.04
            pts = [(x, y)]
            for _ in range(4):
                x += w * rnd.uniform(-0.07, 0.07)
                y += h * 0.055
                pts.append((x, y))
            d.line(pts, fill=hole, width=int(w * 0.035), joint="curve")
    drawn(base, size * S, size * S * 0.9, S * cx, S * cy, f)


def HEADS100(base):
    HEAD(base, 0.28, 0.5, 0.22, seed=1, cracked=False)
    HEAD(base, 0.72, 0.5, 0.22, seed=2, cracked=False)
    HEAD(base, 0.5, 0.43, 0.36, seed=3)
    text(base, "100")


def SLIMES100(base):
    s = src("slime_30")
    paste(base, fit(s, 0.24 * S, 0.24 * S).transpose(Image.FLIP_LEFT_RIGHT), S * 0.27, S * 0.52)
    paste(base, fit(s, 0.24 * S, 0.24 * S), S * 0.73, S * 0.52)
    paste(base, fit(s, 0.4 * S, 0.4 * S), S * 0.5, S * 0.44)
    text(base, "100")


def BUGSMASH(label, bugs, extra=None, flop=(0.63, 0.3, 0.36), flops=None):
    """Squashed bugs in splats, the flip-flop(s) that did it, the count. bugs: (kind, cx, cy, r); flops: (cx, cy,
    size, turn, mirrored)."""
    def f(base):
        for i, (kind, cx, cy, r) in enumerate(bugs):
            splat(base, cx, cy, r, seed=5 + i)
            paste(base, fit(squash(src(BUG_ART[kind]), 0.62), 1.76 * r * S, 1.76 * r * S), S * cx, S * (cy - 0.006))
        if extra:
            extra(base)
        for x, y, size, turn, mirrored in flops or [flop + (50, False)]:
            ff = flip_flop(0.2 * S, 0.5 * S)
            if mirrored:
                ff = ff.transpose(Image.FLIP_LEFT_RIGHT)
            paste(base, fit(rotate(ff, turn), size * S, size * S), S * x, S * y)
        text(base, label, px=190)
    return f


def BREAK_WITH(tool, box=0.36, tool_box=0.42, tool_at=(0.36, 0.4)):
    """A cracked box with the thing that broke it in front (a bat, a fist)."""
    def f(base):
        paste(base, fit(inv("Candy_Box"), box * S, box * S), S * 0.62, S * 0.6)
        crack(base, cx=0.62, cy=0.6, size=0.17)
        paste(base, fit(tool, tool_box * S, tool_box * S), S * tool_at[0], S * tool_at[1])
    return f


def CANDLE(base):
    c = fit(inv("Candle_Land", key=True), 0.5 * S, 0.5 * S)
    cx, cy = S * 0.5, S * 0.56
    paste(base, c, cx, cy)
    a = np.asarray(c.getchannel("A")) > 100
    top = int(np.argmax(a.any(1)))
    xs = np.nonzero(a[top + 2])[0]
    tip_x = cx - c.width / 2 + (xs.mean() if len(xs) else c.width / 2)
    tip_y = cy - c.height / 2 + top
    flame(base, tip_x / S, (tip_y - 0.05 * S) / S, 0.035, rgb=(255, 220, 120))


def SEED(base):
    paste(base, fit(inv("Boss_Seed"), B, B), S * 0.5, S * 0.52)
    stars(base, [(0.27, 0.3, 0.06), (0.75, 0.34, 0.045), (0.72, 0.74, 0.05)])


def BREAK(im, extra=None, txt=None, rot=0):
    def f(base):
        if extra: extra(base)
        cy = 0.42 if txt else 0.5
        paste(base, fit(rotate(im, rot) if rot else im, 0.5 * S, 0.5 * S), S * 0.5, S * cy)
        crack(base, cy=cy, size=0.28)
        if txt: text(base, txt)
    return f


def SHATTER(im, n=5, spread=0.075, seed=11, box=0.48, cy=0.5, shards=5, txt=None, cx=0.5, tool=None):
    """A thing broken into pieces flying apart from its middle (jagged cuts), and a few small shards (user 2026-12-16:
    "some broken stuff in pieces")."""
    def f(base):
        rnd = np.random.default_rng(seed)
        src = fit(im, box * S, box * S)
        w, h = src.size
        c = (w * (0.5 + rnd.uniform(-0.05, 0.05)), h * (0.5 + rnd.uniform(-0.05, 0.05)))
        big = max(w, h)
        a0 = rnd.uniform(0, 2 * math.pi)
        angles = [a0 + 2 * math.pi * k / n + rnd.uniform(-0.22, 0.22) for k in range(n)]
        rays = []
        for a in angles:
            pts = []
            for r, j in ((0.16, 0.3), (0.34, 0.25), (0.55, 0.2), (2.0, 0.0)):
                b = a + rnd.uniform(-j, j)
                pts.append((c[0] + math.cos(b) * r * big, c[1] + math.sin(b) * r * big))
            rays.append(pts)
        mx, my = S * cx, S * cy
        for i in range(n):
            a, b = angles[i], angles[(i + 1) % n] + (2 * math.pi if i == n - 1 else 0)
            mid = (a + b) / 2
            poly = [c] + rays[i] + [(c[0] + math.cos(mid) * 3 * big, c[1] + math.sin(mid) * 3 * big)] + rays[(i + 1) % n][::-1]
            mask = Image.new("L", (w, h), 0)
            ImageDraw.Draw(mask).polygon(poly, fill=255)
            piece = src.copy()
            piece.putalpha(Image.fromarray(np.minimum(np.asarray(src.getchannel("A")), np.asarray(mask))))
            alpha = np.asarray(piece.getchannel("A"))
            ys, xs = np.nonzero(alpha > 100)
            if len(xs) < 50:
                continue
            px, py = xs.mean(), ys.mean()
            box_ = piece.getchannel("A").point(lambda v: 255 if v > 10 else 0).getbbox()
            piece = piece.crop(box_)
            ox, oy = (box_[0] + box_[2]) / 2, (box_[1] + box_[3]) / 2
            way = math.atan2(py - c[1], px - c[0])
            push = spread * S * rnd.uniform(0.8, 1.25)
            piece = piece.rotate(rnd.uniform(-22, 22), resample=Image.BICUBIC, expand=True)
            paste(base, piece, mx + ox - w / 2 + math.cos(way) * push, my + oy - h / 2 + math.sin(way) * push)
        # Small shards flying off round it (above the number, if there is one).
        rgb = LIGHT if SIL else (214, 160, 96, 255)
        for k in range(shards):
            a = a0 + 2 * math.pi * (k + 0.5) / shards + rnd.uniform(-0.3, 0.3)
            if txt and math.sin(a) > 0.35:
                continue
            r = (box * 0.5 + spread * 1.15 + rnd.uniform(0.0, 0.03)) * S
            size = S * rnd.uniform(0.04, 0.055)
            sh = Image.new("RGBA", (int(size * 3), int(size * 3)), (0, 0, 0, 0))
            q = size * 1.5
            tri = [(q + math.cos(t) * size * rnd.uniform(0.6, 1.2), q + math.sin(t) * size * rnd.uniform(0.6, 1.2))
                   for t in (rnd.uniform(0, 6.28) + d + rnd.uniform(-0.3, 0.3) for d in (0, 2.1, 4.2))]
            ImageDraw.Draw(sh).polygon(tri, fill=rgb)
            paste(base, sh, mx + math.cos(a) * r, my + math.sin(a) * r)
        if txt:
            text(base, txt)
        # What broke it, in front (a bat swung in: tool = (art, box, x, y)).
        if tool:
            paste(base, fit(tool[0], tool[1] * S, tool[1] * S), S * tool[2], S * tool[3])
    return f


def SMASH(base):
    """Break Smash: the bat swung into a box that flies apart."""
    motion_lines(base, 0.25, 0.36, -40, length=0.1)
    SHATTER(inv("Candy_Box"), n=4, seed=11, box=0.4, cx=0.6, cy=0.57, spread=0.05, shards=4,
            tool=(rotate(inv("Weapon_Baseball_Bat"), -40), 0.46, 0.37, 0.42))(base)


def PUNCH_BREAK(base):
    """Break Punch: a glove punching a box that flies apart."""
    motion_lines(base, 0.19, 0.5, 0, length=0.07, spread=0.08)
    SHATTER(inv("Candy_Box"), n=4, seed=17, box=0.36, cx=0.65, cy=0.52, spread=0.05, shards=4,
            tool=(src("glove_r_270"), 0.32, 0.36, 0.5))(base)


def THROW_BREAK(base):
    """Yeet!: a thrown box flying in and breaking apart."""
    motion_lines(base, 0.25, 0.56, -20, length=0.1, spread=0.08)
    SHATTER(inv("Paper_Box_0", key=True), n=5, seed=29, box=0.42, cx=0.57, cy=0.48, spread=0.06, shards=5)(base)


def PUZZLE_BIG(base):
    """Picture Perfect 2: the big picture puzzle done (user 2026-12-16: "a big puzzle almost overfill the circle")."""
    L = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    _jigsaw(ImageDraw.Draw(L))
    paste(base, fit(trim(L), 0.72 * S, 0.72 * S), S * 0.49, S * 0.51)


def LEVEL(s, star=False):
    def f(base):
        if star: starburst(base, (255, 210, 60), r0=0.22, r1=0.36, cy=0.5)
        else: up_arrow(base)
        text(base, s, cy=0.56 if not star else 0.52, px=400 if len(s) < 3 else 320)
    return f


def GESTURE(base):
    """Power Pose: the two fists bumping, knuckles to knuckles (user 2026-12-16: "both fists hitting at each other")."""
    starburst(base, (255, 240, 140), points=8, r0=0.1, r1=0.29, cy=0.5)
    g = fit(src("glove_r_270"), 0.36 * S, 0.36 * S)  # side view: cuff on the left, knuckles to the right
    paste(base, g, S * 0.5 - g.width / 2 + S * 0.01, S * 0.52)
    paste(base, g.transpose(Image.FLIP_LEFT_RIGHT), S * 0.5 + g.width / 2 - S * 0.01, S * 0.52)


def SWEET(base):
    paste(base, fit(inv("Candy_5" if SIL else "Candy_1"), 0.24 * S, 0.24 * S), S * 0.3, S * 0.62)
    paste(base, fit(inv("Candy_8" if SIL else "Candy_7"), 0.24 * S, 0.24 * S), S * 0.7, S * 0.62)
    paste(base, fit(art(Image.open(os.path.join(ROOT, "Assets", "Images", "Candy_Icon.png")).convert("RGBA"), "Candy_Icon"),
                    0.5 * S, 0.5 * S), S * 0.5, S * 0.42)
    text(base, "500", px=170, cy=0.82)


def CHAIR(base):
    """You Know Something: the tutorial's first pumpkin cracked by a swung chair."""
    paste(base, fit(src("pumpkin0_30"), 0.36 * S, 0.36 * S), S * 0.62, S * 0.6)
    crack(base, cx=0.62, cy=0.58, size=0.15)
    motion_lines(base, 0.27, 0.6, -35, length=0.12)
    paste(base, fit(rotate(src("chair_300"), -24), 0.4 * S, 0.4 * S), S * 0.39, S * 0.41)


def DEATH(base):
    if SIL:
        SKULL(base)
    else:
        paste(base, fit(inv("Boong_Gun"), 0.56 * S, 0.56 * S), S * 0.5, S * 0.44)
    text(base, "HEE HEE", px=150)


def SECRET(base):
    if SIL:
        WALL(base)
        return
    glow_behind(base, (255, 220, 120), radius=0.3, cy=0.5)
    paste(base, fit(src("door9_0"), 0.6 * S, 0.6 * S), S * 0.5, S * 0.5, glow=False)
    glow_behind(base, (255, 230, 150), radius=0.16, cy=0.5, strength=0.9)


def SHORTCUT(base):
    clover(base)


def drawn(base, w, h, cx, cy, fn):
    """Draws `fn(d, w, h)` on its own layer and pastes it (so it gets the gap and outline like any other piece)."""
    L = Image.new("RGBA", (int(w), int(h)), (0, 0, 0, 0))
    fn(ImageDraw.Draw(L), w, h)
    paste(base, trim(L), cx, cy, glow=False)


def COUCH(base):
    def f(d, w, h):
        d.rounded_rectangle([w * 0.12, h * 0.04, w * 0.88, h * 0.62], radius=w * 0.08, fill=LIGHT)    # back
        d.line([(w * 0.5, h * 0.12), (w * 0.5, h * 0.52)], fill=DARK, width=12)                      # 2 back cushions
        d.rounded_rectangle([w * 0.1, h * 0.5, w * 0.9, h * 0.8], radius=w * 0.05, fill=LIGHT, outline=DARK, width=12)
        d.line([(w * 0.5, h * 0.52), (w * 0.5, h * 0.78)], fill=DARK, width=12)
        for x0 in (0.0, 0.76):                                                                       # arms
            d.rounded_rectangle([w * x0, h * 0.3, w * (x0 + 0.24), h * 0.86], radius=w * 0.08, fill=LIGHT, outline=DARK, width=12)
        for x0 in (0.1, 0.82):                                                                       # legs
            d.rectangle([w * x0, h * 0.86, w * (x0 + 0.08), h * 1.0], fill=LIGHT)
    drawn(base, 0.66 * S, 0.44 * S, S * 0.5, S * 0.52, f)


def WALL(base):
    def f(d, w, h):
        rows, bh = 6, h / 6
        for r in range(rows):
            off = 0 if r % 2 == 0 else -w / 8
            x = off
            while x < w:
                d.rectangle([max(0, x) + 6, r * bh + 6, min(w, x + w / 4) - 6, (r + 1) * bh - 6], fill=LIGHT)
                x += w / 4
        dw, top = w * 0.34, h * 0.32                                                                  # arched doorway
        d.rectangle([w / 2 - dw / 2, top + dw / 2, w / 2 + dw / 2, h], fill=DARK)
        d.ellipse([w / 2 - dw / 2, top, w / 2 + dw / 2, top + dw], fill=DARK)
        cx, cy, r1, r0 = w / 2, top + dw * 0.75, dw * 0.3, dw * 0.08                                  # a sparkle inside
        pts = []
        for i in range(8):
            a = math.pi * i / 4 - math.pi / 2
            rr = r1 if i % 2 == 0 else r0
            pts.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
        d.polygon(pts, fill=LIGHT)
    drawn(base, 0.64 * S, 0.5 * S, S * 0.5, S * 0.5, f)


def SKULL(base):
    def f(d, w, h):
        d.ellipse([w * 0.08, 0, w * 0.92, h * 0.78], fill=LIGHT)                                      # cranium
        d.rounded_rectangle([w * 0.26, h * 0.6, w * 0.74, h * 0.98], radius=w * 0.08, fill=LIGHT)      # jaw
        for x0 in (0.2, 0.56):                                                                       # eyes
            d.ellipse([w * x0, h * 0.36, w * (x0 + 0.24), h * 0.6], fill=DARK)
        d.polygon([(w * 0.5, h * 0.6), (w * 0.44, h * 0.72), (w * 0.56, h * 0.72)], fill=DARK)       # nose
        for x in (0.38, 0.5, 0.62):                                                                  # teeth
            d.line([(w * x, h * 0.8), (w * x, h * 0.98)], fill=DARK, width=12)
    drawn(base, 0.42 * S, 0.44 * S, S * 0.5, S * 0.42, f)


def VALLEY(base):
    sphere(base, 0.36, 0.56, 0.13, (90, 200, 90))
    sphere(base, 0.64, 0.56, 0.13, (230, 200, 70))
    sphere(base, 0.5, 0.36, 0.15, (220, 90, 60))


ICONS = {
    "ROOM_STORAGE": ("story", single(inv("Candy_Box"))),
    "ROOM_BEDROOM": ("story", CANDLE if SIL else single(inv("Hammer_Pillow", key=True))),
    "ROOM_LIVINGROOM": ("story", COUCH if SIL else single(inv("Flip_Flop_R", key=True))),
    "ROOM_PLAYROOM": ("story", single(inv("Elon_Boong")) if SIL else single(inv("Bus_Boong"))),
    "REACH_ROOFTOP": ("story", ROOFTOP),
    "BOSS_FIGHT": ("story", single(src("bossbig_20"), box=0.7 * S) if SIL else single(boss_head(), box=0.66 * S)),
    "BEAT_THE_BOSS": ("story", BEAT),
    "THE_WHOLE_SEED": ("story", SEED),
    "BOSS_AGAIN_3": ("story", with_text(boss_head(), "x3")),
    "FOUND_SHORTCUT": ("story", SHORTCUT),
    "GATE_CAULDRON": ("gates", single(src("pot_30"))),
    "GATE_BOXING": ("gates", single(src("glove_r_315"))),
    "GATE_VALLEY": ("gates", VALLEY),
    "ALL_GATES": ("gates", ALLGATES),
    "SLIMES_HARD": ("gates", SLIMES),
    "SNOWMAN_BRIDGE": ("gates", BRIDGE),
    "BOWLING_ALL": ("gates", BOWLING),
    "TOTEM_TOP": ("bonus", TOTEM),
    "KNOCKOUT": ("bonus", KO),
    "WHACK_PRO": ("bonus", with_text(rotate(inv("Hammer_Tool", key=True), 30), "50")),
    "ROAD_RUNNER": ("bonus", RUNNER),
    "ENEMIES_100": ("fight", with_text(src("roach_45"), "100")),
    "ENEMIES_1000": ("fight", BUGS1000),
    "FIST_KILLS_100": ("fight", with_text(src("glove_r_315"), "100")),
    "WEAPON_KILLS_100": ("fight", with_text(rotate(inv("Weapon_Wooden_Sword"), -35), "100")),
    "THROW_KILL": ("fight", THROW),
    "ARROW_KILL": ("fight", ARROW),
    "FAIRY_POWER": ("fight", FAIRY),
    "HOT_HANDS": ("fight", HOT),
    "SLAP_OFF": ("fight", SLAP),
    "BUG_BOSSES": ("fight", BUGBOSSES),
    "NO_SWEAT": ("fight", NOSWEAT),
    "SLIMES_100": ("fight", SLIMES100),
    "HEADS_100": ("fight", HEADS100),
    "BUGS_500": ("fight", BUGSMASH("500", [("spider", 0.42, 0.55, 0.17)])),
    "BUGS_1000": ("fight", BUGSMASH("1000", [("spider", 0.31, 0.5, 0.13), ("roach", 0.55, 0.62, 0.13)],
                                    flop=(0.67, 0.3, 0.32))),
    "BUGS_2000": ("fight", BUGSMASH("2000", BUG_ROW, flops=[(0.5, 0.3, 0.34, 25, False)])),
    "BUGS_3000": ("fight", BUGSMASH("3000", BUG_ROW, flops=[(0.35, 0.3, 0.32, -25, True), (0.65, 0.3, 0.32, 25, False)])),
    "BUGS_10000": ("fight", BUGSMASH("10,000", [("spider", 0.6, 0.6, 0.13)], flop=(0.67, 0.3, 0.32),
                                     extra=lambda b: tally(b, 0.33, 0.5, 0.26))),
    "FIRST_BREAK": ("break", SHATTER(inv("Candy_Box"))),
    "BREAK_THROW": ("break", THROW_BREAK),
    "BREAK_SMASH": ("break", SMASH),
    "BREAK_PUNCH": ("break", PUNCH_BREAK),
    "BREAK_100": ("break", SHATTER(inv("Candy_Box"), n=6, spread=0.06, seed=23, box=0.4, cy=0.41, shards=7, txt="100")),
    "LEVEL_10": ("grow", LEVEL("10")),
    "LEVEL_21": ("grow", LEVEL("21", star=True)),
    "LEVEL_UP_GESTURE": ("grow", GESTURE),
    "FULL_ARMOR": ("grow", single(src("knight_210"), box=0.68 * S)),
    "LEGENDARY": ("grow", single(rotate(inv("Pie_Knight_Sword_Legendary"), -30), box=0.66 * S)),
    "SWEET_TOOTH": ("grow", SWEET),
    "FIRST_DEATH": ("fun", DEATH),
    "SECRET_ROOM": ("fun", SECRET),
    "PUZZLE": ("fun", lambda b: jigsaw(b)),
    "PUZZLE_BIG": ("fun", PUZZLE_BIG),
    "TUTORIAL_CHAIR": ("fun", CHAIR),
}


def locked(im):
    g = np.asarray(im.convert("L")).astype(np.float32)
    g = 40 + (g - 40) * 0.62
    rgb = np.stack([g, g, g], -1)
    return Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB")


def sheet(images, names, cell, path, label=True):
    cols = 8
    rows = (len(images) + cols - 1) // cols
    lab = 18 if label else 4
    sh = Image.new("RGB", (cols * (cell + 6) + 6, rows * (cell + lab + 6) + 6), (28, 28, 34))
    d = ImageDraw.Draw(sh)
    for i, (im, n) in enumerate(zip(images, names)):
        x, y = 6 + (i % cols) * (cell + 6), 6 + (i // cols) * (cell + lab + 6)
        sh.paste(im.convert("RGB").resize((cell, cell), Image.LANCZOS), (x, y))
        if label: d.text((x, y + cell + 2), n[:24], fill=(230, 230, 230))
    sh.save(path)


def main():
    os.makedirs(OUT, exist_ok=True)
    done, greys = [], []
    for api in ICONS:
        im = make(api).resize((SIZE, SIZE), Image.LANCZOS).convert("RGB")
        im.save(os.path.join(OUT, api + "_ACHIEVED.png"))
        gr = locked(im)
        gr.save(os.path.join(OUT, api + "_UNACHIEVED.png"))
        done.append(im)
        greys.append(gr)
    names = list(ICONS)
    sheet(done, names, 160, os.path.join(HERE, f"sheet_achieved{TAG}.png"))
    sheet(greys, names, 96, os.path.join(HERE, f"sheet_locked{TAG}.png"))
    sheet(done, names, 64, os.path.join(HERE, f"sheet_64{TAG}.png"), label=False)
    print(len(ICONS), "icons ->", OUT)


if __name__ == "__main__":
    main()

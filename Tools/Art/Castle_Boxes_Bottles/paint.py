"""Paints Textures/Castle_Boxes_Bottles.png: cardboard, glass, tape, ribbon, labels. Alpha = how shiny it is.
uv run --python 3.12 --with numpy --with pillow python paint.py"""
import math, os
import numpy as np
from PIL import Image, ImageDraw
from layout import *
HERE = os.path.dirname(os.path.abspath(__file__))
SS = 4
IVORY, SLATE, GOLD, GOLD_DARK, JADE, CRIMSON, INK = '#FFF1C9', '#29384F', '#F4BF52', '#B9782A', '#0A7A58', '#B32A3C', '#1E2A3C'


def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
def shaded(c, s):
    s = np.asarray(s, float)[..., None]
    return np.where(s <= 1, c * s, c + (1 - c) * (s - 1) * 1.15)


out = np.zeros((SIZE, SIZE, 4))


def put(name, colour, shine):
    x, y, w, h = CELLS[name]
    out[y:y + h, x:x + w, :3] = np.clip(colour, 0, 1)
    out[y:y + h, x:x + w, 3] = shine


def within(name):
    """How far down (0 top - 1 foot) and across each pixel is, and how many pixels from the nearest side / top or foot."""
    x, y, w, h = CELLS[name]
    v = np.clip((np.arange(h) + .5 - PAD) / (h - 2 * PAD), 0, 1); u = np.clip((np.arange(w) + .5 - PAD) / (w - 2 * PAD), 0, 1)
    u, v = np.meshgrid(u, v)
    return u, v, np.minimum(u, 1 - u) * (w - 2 * PAD), np.minimum(v, 1 - v) * (h - 2 * PAD)


for n, (c, shine) in RAMPS.items():
    u, v, _, _ = within(n)
    put(n, shaded(rgb(c), LIGHT + (DARK - LIGHT) * v), shine)
for n, (c, shine, top, foot, wide, tall) in PANELS.items():
    u, v, dx, dy = within(n)
    t = v * v * (3 - 2 * v)
    col = rgb(c) * (top + (foot - top) * t)[..., None]
    edge = np.zeros_like(u)
    if wide: edge = np.maximum(edge, np.clip(1.6 - dx / wide, 0, 1))
    if tall: edge = np.maximum(edge, np.clip(1.6 - dy / tall, 0, 1))
    if n.endswith('_in'): edge = edge * (v < .3)
    col = col + (rgb('#FFE9C4') - col) * (edge * (.5 if not n.startswith('jade') else .28))[..., None]
    put(n, col, shine)

# Tape: paper, a little darker along both sides. Ribbon: slate with a gold line near each side.
u, v, dx, dy = within('tape')
put('tape', rgb('#F3E2BB') * (.93 + .07 * np.clip(dx / 12, 0, 1))[..., None] * (1.02 - .06 * v)[..., None], .30)
u, v, dx, dy = within('ribbon')
line = np.clip(1 - np.abs(dx - 15) / 6.5, 0, 1); line = np.clip(line * 2.2, 0, 1)
put('ribbon', rgb(SLATE) * 1.18 + (rgb(GOLD) - rgb(SLATE) * 1.18) * line[..., None], .38)
u, v, dx, dy = within('gold_band')
put('gold_band', shaded(rgb('#EDB348'), 1.12 - .34 * v), .55)
# The candy box's stripes.
u, v, dx, dy = within('stripes')
k = u * 7; f = np.abs((k % 1) - .5); red = np.clip((f - .25) * 60 + .5, 0, 1)
col = rgb('#F8EACB') * red[..., None] + rgb(CRIMSON) * (1 - red)[..., None]
put('stripes', col * (1.03 - .2 * (v * v * (3 - 2 * v)))[..., None], .30)


# ---- drawn ones: big, then made smaller
def sheet(name, ground):
    _, _, w, h = CELLS[name]
    im = Image.new('RGB', (w * SS, h * SS), ground); return im, ImageDraw.Draw(im), w * SS, h * SS


def keep(name, im, shine):
    _, _, w, h = CELLS[name]
    put(name, np.asarray(im.resize((w, h), Image.LANCZOS), float) / 255, shine)


def heart(a, r, turn, cx, cy, n=40):
    """A clover leaf: a heart with its point at (cx, cy), pointing along TURN (degrees, 0 = up)."""
    pts = []
    for i in range(n):
        t = 2 * math.pi * i / n
        x = 16 * math.sin(t) ** 3 / 17; y = (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t) + 17) / 29
        x, y = x * a, y * r; k = math.radians(turn)
        pts.append((cx + x * math.cos(k) + y * math.sin(k), cy + x * math.sin(k) - y * math.cos(k)))
    return pts


def clover(d, cx, cy, r, leaf, vein=None):
    d.line([(cx, cy), (cx + r * .10, cy + r * .55), (cx + r * .34, cy + r * .98)], fill=leaf, width=int(r * .13), joint='curve')
    for turn in (0, 118, -118): d.polygon(heart(r * .52, r * .92, turn, cx, cy + r * .04), fill=leaf)
    if vein:
        for turn in (0, 118, -118):
            k = math.radians(turn); d.line([(cx + math.sin(k) * r * .16, cy + r * .04 - math.cos(k) * r * .16), (cx + math.sin(k) * r * .58, cy + r * .04 - math.cos(k) * r * .58)], fill=vein, width=max(1, int(r * .045)))


# A paper stamp with a clover. Everything is drawn right up to the cell's edge: the model shows it from PAD in.
im, d, w, h = sheet('stamp', IVORY)
p = PAD * SS
d.rectangle([p + w * .055, p + h * .055, w - p - w * .055, h - p - h * .055], outline=JADE, width=int(w * .028))
clover(d, w * .485, h * .47, w * .30, JADE, '#5DB795')
keep('stamp', im, .15)

# The skull label: warm paper between two gold lines, the castle's skull (round eyes, clover nose, square teeth).
im, d, w, h = sheet('skull', '#F6E2B4')
d.rectangle([0, 0, w, p + h * .075], fill=GOLD); d.rectangle([0, h - p - h * .075, w, h], fill=GOLD)
d.rectangle([0, p + h * .075, w, p + h * .10], fill=GOLD_DARK); d.rectangle([0, h - p - h * .10, w, h - p - h * .075], fill=GOLD_DARK)
cx, cy, r = w / 2, h * .46, h * .235
d.ellipse([cx - r * 1.12, cy - r, cx + r * 1.12, cy + r * .92], fill=INK)
d.rounded_rectangle([cx - r * .72, cy + r * .35, cx + r * .72, cy + r * 1.36], radius=int(r * .2), fill=INK)
for s in (-1, 1): d.ellipse([cx + s * r * .50 - r * .31, cy - r * .10 - r * .33, cx + s * r * .50 + r * .31, cy - r * .10 + r * .33], fill='#F6E2B4')
for turn in (0, 120, -120): d.polygon(heart(r * .13, r * .22, turn, cx, cy + r * .43), fill='#F6E2B4')
for x in (-.36, 0, .36): d.line([(cx + x * r, cy + r * .84), (cx + x * r, cy + r * 1.36)], fill='#F6E2B4', width=int(r * .085))
for s in (-1, 1): clover(d, cx + s * w * .355, h * .50, h * .13, JADE)
keep('skull', im, .18)

# The small gold label with a clover.
im, d, w, h = sheet('label', '#F0B94C')
g = np.asarray(im, float) / 255; v = np.linspace(0, 1, h)[:, None]
im = Image.fromarray((np.clip(shaded(rgb('#EDB447'), np.repeat(1.16 - .26 * v, w, 1)), 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
m = h * .085
d.rectangle([0, p + m, w, p + m + h * .03], fill=GOLD_DARK); d.rectangle([0, h - p - m - h * .03, w, h - p - m], fill=GOLD_DARK)
clover(d, w / 2, h * .48, h * .26, '#7A4A17')
for s in (-1, 1):
    for i, wide in enumerate((.105, .075, .105)):
        x = w / 2 + s * w * .335; y = h * (.38 + .12 * i); d.line([(x - w * wide, y), (x + w * wide, y)], fill='#9C6423', width=int(h * .028))
keep('label', im, .50)

# The candy box's sign: a wrapped candy on a cream plate with a gold rim.
im, d, w, h = sheet('candy', GOLD)
d.rectangle([p + w * .045, p + h * .045, w - p - w * .045, h - p - h * .045], fill=GOLD_DARK); d.rectangle([p + w * .062, p + h * .062, w - p - w * .062, h - p - h * .062], fill='#FBEFD2')
cx, cy, r = w / 2, h / 2, w * .165
def turned(pts, a=-28):
    k = math.radians(a); return [(cx + x * math.cos(k) - y * math.sin(k), cy + x * math.sin(k) + y * math.cos(k)) for x, y in pts]
for s in (-1, 1):
    d.polygon(turned([(s * r * .95, -r * .16), (s * r * 2.05, -r * .92), (s * r * 1.86, -r * .30), (s * r * 2.16, 0), (s * r * 1.86, r * .30), (s * r * 2.05, r * .92), (s * r * .95, r * .16)]), fill=CRIMSON)
    d.polygon(turned([(s * r * .95, -r * .05), (s * r * 1.90, -r * .16), (s * r * 1.90, r * .16), (s * r * .95, r * .05)]), fill='#7E1B2B')
ball = [(math.cos(t) * r * 1.2, math.sin(t) * r) for t in np.linspace(0, 2 * math.pi, 60)]
d.polygon(turned(ball), fill='#D23A4C')
d.polygon(turned([(math.cos(t) * r * .95 - r * .06, math.sin(t) * r * .75 - r * .1) for t in np.linspace(math.pi * 1.02, math.pi * 1.72, 20)] + [(math.cos(t) * r * .72 - r * .04, math.sin(t) * r * .55 - r * .06) for t in np.linspace(math.pi * 1.72, math.pi * 1.02, 20)]), fill='#FFF3DA')
keep('candy', im, .28)

# The gold seal where the ribbons cross.
im, d, w, h = sheet('seal', GOLD)
d.rectangle([p, p, w - p, h - p], outline=GOLD_DARK, width=int(w * .04)); clover(d, w * .485, h * .47, w * .29, '#7A4A17')
keep('seal', im, .5)

# What nothing uses: plain.
empty = out[..., :3].sum(-1) == 0
out[empty, :3] = rgb('#C99561')
Image.fromarray((np.clip(out, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(HERE, 'Textures', 'Castle_Boxes_Bottles.png'), optimize=True)
print('painted')

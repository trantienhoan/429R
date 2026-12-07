"""Prototype (scratch only): Glove_Boxing.png -> orange, anti-pumpkin symbol removed.
Writes previews into the scratch folder; never touches the project.
(Repo copy, 2026-12-07: SRC/OUT now point at the repo's Glove_Boxing.png and this folder. It made A_plain and
B_dark_trims, and also writes step1_no_symbol_red.png here. Superseded by ../make_glove_texture.py.)"""
import os
import colorsys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, '..', '..', '..', '..', '..', 'Assets', 'M_Textures', 'Gloves', 'Glove_Boxing.png')
OUT = HERE + os.sep

im = np.asarray(Image.open(SRC).convert('RGB')).astype(np.float32)
H, W, _ = im.shape

# ---------- 1) the symbol out: a Coons patch from the red around it ----------
# Symbol (dark outline included): x 403..599, y 735..978 (image px, origin top-left); centre (501, 856.5).
X0, Y0, X1, Y1 = 396, 728, 606, 985          # patch box, 7 px clear of the symbol on every side


def smooth(a, k=15):
    """1-D box smooth along axis 0 (edge-padded)."""
    pad = k // 2
    p = np.pad(a, ((pad, pad), (0, 0)), mode='edge')
    c = np.cumsum(p, axis=0)
    c = np.vstack([np.zeros((1, a.shape[1])), c])
    return (c[k:] - c[:-k]) / k


top = smooth(im[Y0 - 3:Y0 + 1, X0:X1 + 1].mean(0))      # (w, 3), 4 px thick
bot = smooth(im[Y1:Y1 + 4, X0:X1 + 1].mean(0))
left = smooth(im[Y0:Y1 + 1, X0 - 3:X0 + 1].mean(1))     # (h, 3)
right = smooth(im[Y0:Y1 + 1, X1:X1 + 4].mean(1))
w, h = X1 - X0 + 1, Y1 - Y0 + 1
u = np.linspace(0, 1, w)[None, :, None]
v = np.linspace(0, 1, h)[:, None, None]
T, B = top[None], bot[None]
L, R = left[:, None], right[:, None]
c00 = (top[0] + left[0]) / 2
c10 = (top[-1] + right[0]) / 2
c01 = (bot[0] + left[-1]) / 2
c11 = (bot[-1] + right[-1]) / 2
patch = ((1 - v) * T + v * B + (1 - u) * L + u * R
         - ((1 - u) * (1 - v) * c00 + u * (1 - v) * c10 + (1 - u) * v * c01 + u * v * c11))

# Where it goes: the symbol's ellipse + 4 px, feathered 2 px (drawn 4x and scaled down for a smooth edge).
S = 4
mask = Image.new('L', (W * S, H * S), 0)
cx, cy, rx, ry = 501.0, 856.5, 98.5 + 4, 121.5 + 4
ImageDraw.Draw(mask).ellipse([(cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S], fill=255)
mask = mask.resize((W, H), Image.LANCZOS).filter(ImageFilter.GaussianBlur(1.5))
m = (np.asarray(mask).astype(np.float32) / 255.0)[..., None]
filled = im.copy()
filled[Y0:Y1 + 1, X0:X1 + 1] = patch
clean = im * (1 - m) + filled * m
Image.fromarray(np.clip(clean, 0, 255).astype(np.uint8)).save(OUT + 'step1_no_symbol_red.png')


# ---------- 2) red -> orange (hue remap of the red family only) ----------
def to_hsv(a):
    a = a / 255.0
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1)
    d = mx - mn
    hh = np.zeros_like(mx)
    nz = d > 1e-6
    rm = nz & (mx == r)
    gm = nz & (mx == g) & ~rm
    bm = nz & ~rm & ~gm
    hh[rm] = ((g - b)[rm] / d[rm]) % 6
    hh[gm] = (b - r)[gm] / d[gm] + 2
    hh[bm] = (r - g)[bm] / d[bm] + 4
    hh = hh * 60.0
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return hh, s, mx


def to_rgb(hh, s, vv):
    hh = (hh % 360) / 60.0
    i = np.floor(hh).astype(int) % 6
    f = hh - np.floor(hh)
    p = vv * (1 - s)
    q = vv * (1 - s * f)
    t = vv * (1 - s * (1 - f))
    r = np.choose(i, [vv, q, p, p, t, vv])
    g = np.choose(i, [t, vv, vv, q, p, p])
    b = np.choose(i, [p, p, t, vv, vv, q])
    return np.stack([r, g, b], -1) * 255.0


def orange(a, darken_trims):
    hh, s, vv = to_hsv(a)
    rel = np.where(hh > 180, hh - 360, hh)           # red family: -60 .. +15 degrees
    # weight 1 in the red family, fading out between 15 and 19 degrees (the cream stitches at 22+ and the gold laces,
    # fist icon at 30-40 stay as they are) and for greyish pixels (saturation under 0.25)
    wh = np.clip((19 - rel) / 4.0, 0, 1) * (rel >= -60)
    ws = np.clip((s - 0.2) / 0.1, 0, 1)
    wgt = (wh * ws)[..., None]
    nh = 24.0 + 0.3 * (rel + 3.0)                     # body (~-3) -> 24, trims (~+9) -> 27.6, dark inside (-33) -> 15
    ns = np.clip(s * 1.3, 0, 0.95)
    nv = np.clip(vv * 1.1, 0, 1)
    if darken_trims:
        trim = np.clip((rel - 0.0) / 3.0, 0, 1) * (rel <= 15) * (s > 0.55)
        nv = nv * (1 - 0.45 * trim)
    out = to_rgb(nh, ns, nv)
    return a * (1 - wgt) + out * wgt


for name, dk in [('A_plain', False), ('B_dark_trims', True)]:
    o = np.clip(orange(clean, dk), 0, 255).astype(np.uint8)
    Image.fromarray(o).save(OUT + 'Glove_Pumpkin_Man_' + name + '.png')
print('done')

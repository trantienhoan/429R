"""The pumpkin man's boxing gloves' texture: the player's Glove_Boxing.png made orange, its anti-pumpkin symbol taken off.

    python -I make_glove_texture.py <Glove_Boxing.png> <out.png> [hue]

Never writes over the source. Steps (pixel boxes on the 1024 x 1024 texture, x right, y down from the top-left):
1. The symbol out: its own pixels (every non-red pixel joined to its middle, x 501 y 856: the orange ring, the slash,
   the pumpkin, the dark outline; x 403..599, y 735..978) grown 5 px and feathered 1.5 px, filled with a Coons patch
   of the glove's red around it (a 4 px ring just outside the box x 392..610, y 724..989, smoothed along each side),
   so the panel's own left-to-right shading carries on under it. (The gold fist on the palm side, x 202..289,
   y 771..844, stays.)
2. Red -> orange: only the red family (hue 300..360 and 0..15 degrees, saturation over 0.25) is changed, so the cream
   stitches (hue ~23, sat 0.5), the orange-gold laces (hue 30) and the gold fist (hue 40) stay as they are. New hue =
   HUE + 0.3 x (old hue + 3) (the body -> HUE, the dark inside a little redder), saturation x 1.3 (at most 0.95),
   value x 1.15; the orange-brown trims (old hue 0..15, sat over 0.55: the cuff's edges and rim) are darkened 45%
   to a leather brown so the cuff still reads.
"""
import sys
from collections import deque

import numpy as np
from PIL import Image, ImageFilter

SYMBOL_SEED = (856, 501)    # (row, column): the middle of the anti-pumpkin symbol
GROW, MARGIN = 5, 4


def smooth(a, k=15):
    pad = k // 2
    p = np.pad(a, ((pad, pad), (0, 0)), mode='edge')
    c = np.vstack([np.zeros((1, a.shape[1])), np.cumsum(p, axis=0)])
    return (c[k:] - c[:-k]) / k


def symbol_out(img):
    h, w, _ = img.shape
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    red = (r > 140) & (g < 95) & (b > 45) & (b < 100) & (r - g > 95)
    seen = np.zeros((h, w), bool)
    q = deque([SYMBOL_SEED])
    seen[SYMBOL_SEED] = True
    while q:
        y, x = q.popleft()
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ny, nx = y + dy, x + dx
            if 0 <= ny < h and 0 <= nx < w and not seen[ny, nx] and not red[ny, nx]:
                seen[ny, nx] = True
                q.append((ny, nx))
    ys, xs = np.nonzero(seen)
    if len(xs) > 60000:
        raise SystemExit('the symbol region leaked (%d px): texture changed? nothing written' % len(xs))
    mask = Image.fromarray((seen * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(2 * GROW + 1))
    mask = (np.asarray(mask.filter(ImageFilter.GaussianBlur(1.5))).astype(np.float32) / 255.0)[..., None]
    x0, y0 = xs.min() - GROW - MARGIN - 2, ys.min() - GROW - MARGIN - 2
    x1, y1 = xs.max() + GROW + MARGIN + 2, ys.max() + GROW + MARGIN + 2
    top = smooth(img[y0 - 3:y0 + 1, x0:x1 + 1].mean(0))
    bot = smooth(img[y1:y1 + 4, x0:x1 + 1].mean(0))
    left = smooth(img[y0:y1 + 1, x0 - 3:x0 + 1].mean(1))
    right = smooth(img[y0:y1 + 1, x1:x1 + 4].mean(1))
    u = np.linspace(0, 1, x1 - x0 + 1)[None, :, None]
    v = np.linspace(0, 1, y1 - y0 + 1)[:, None, None]
    c00, c10 = (top[0] + left[0]) / 2, (top[-1] + right[0]) / 2
    c01, c11 = (bot[0] + left[-1]) / 2, (bot[-1] + right[-1]) / 2
    patch = ((1 - v) * top[None] + v * bot[None] + (1 - u) * left[:, None] + u * right[:, None]
             - ((1 - u) * (1 - v) * c00 + u * (1 - v) * c10 + (1 - u) * v * c01 + u * v * c11))
    filled = img.copy()
    filled[y0:y1 + 1, x0:x1 + 1] = patch
    print('symbol: x %d..%d, y %d..%d (%d px); patch box x %d..%d, y %d..%d' % (
        xs.min(), xs.max(), ys.min(), ys.max(), len(xs), x0, x1, y0, y1))
    return img * (1 - mask) + filled * mask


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
    return hh * 60.0, np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0), mx


def to_rgb(hh, s, vv):
    hh = (hh % 360) / 60.0
    i = np.floor(hh).astype(int) % 6
    f = hh - np.floor(hh)
    p, q, t = vv * (1 - s), vv * (1 - s * f), vv * (1 - s * (1 - f))
    r = np.choose(i, [vv, q, p, p, t, vv])
    g = np.choose(i, [t, vv, vv, q, p, p])
    b = np.choose(i, [p, p, t, vv, vv, q])
    return np.stack([r, g, b], -1) * 255.0


def orange(a, hue=27.0):
    hh, s, vv = to_hsv(a)
    rel = np.where(hh > 180, hh - 360, hh)                      # the red family: -60 .. +15
    weight = (np.clip((19 - rel) / 4.0, 0, 1) * (rel >= -60) * np.clip((s - 0.2) / 0.1, 0, 1))[..., None]
    nh = hue + 0.3 * (rel + 3.0)
    ns = np.clip(s * 1.3, 0, 0.95)
    nv = np.clip(vv * 1.15, 0, 1)
    trim = np.clip(rel / 3.0, 0, 1) * (rel <= 15) * (s > 0.55)
    nv = nv * (1 - 0.45 * trim)
    return a * (1 - weight) + to_rgb(nh, ns, nv) * weight


if __name__ == '__main__':
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    src, out = sys.argv[1], sys.argv[2]
    hue = float(sys.argv[3]) if len(sys.argv) > 3 else 27.0
    if src.replace('\\', '/').lower() == out.replace('\\', '/').lower():
        raise SystemExit('never over the source texture')
    img = np.asarray(Image.open(src).convert('RGB')).astype(np.float32)
    if img.shape[:2] != (1024, 1024):
        raise SystemExit('expected a 1024 x 1024 texture, got %s' % (img.shape[:2],))
    done = np.clip(orange(symbol_out(img), hue), 0, 255).astype(np.uint8)
    Image.fromarray(done).save(out)
    print('wrote', out, '(hue %.0f; the body is now %s)' % (hue, done[800, 380].tolist()))

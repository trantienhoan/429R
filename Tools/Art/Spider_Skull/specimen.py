"""Puts the new mark on the top-down Unity pictures of the old spider that the everyday wall card is made from, with the light they were taken in.
python -I specimen.py <work folder with lay.npz> <folder with the OLD spider picture> <folder with the old Spider_Smol_Mat_*.png> <folder to write to>"""
import os, sys
import numpy as np
from PIL import Image
WORK, SRC, SHOTS, OUT = sys.argv[1:5]; HERE = os.path.dirname(os.path.abspath(__file__)); N = 512
new_png = os.path.join(HERE, '..', '..', '..', 'Assets', 'M_Textures', 'Spider_Smol', 'Spider_Enemy_Base_Color.png')
L = np.load(os.path.join(WORK, 'lay.npz')); P = slice(0, 1152), slice(0, 1400); m = L['mask'][P] & (L['nrm'][P][..., 2] > .3); p = L['pos'][P][m]
tex = lambda f: np.asarray(Image.open(f).convert('RGB'), float)[::-1][P][m]; lin = lambda c: np.where(c <= 10.31, c / 255 / 12.92, ((c / 255 + .055) / 1.055) ** 2.4); back = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - .055) * 255


def seen(c, s, cx, cy):
    """The texture as the camera sees it from above: s pixels a metre; the average of the texels that fall into a pixel."""
    x, y = np.round(cx - p[:, 0] * s).astype(int), np.round(cy + p[:, 1] * s).astype(int); ok = (x >= 0) & (x < N) & (y >= 0) & (y < N); i = y[ok] * N + x[ok]; n = np.bincount(i, minlength=N * N)
    return np.stack([np.bincount(i, c[ok, k], N * N) for k in range(3)], -1).reshape(N, N, 3) / np.maximum(n, 1).reshape(N, N, 1), n.reshape(N, N) > 0


a, b = tex(os.path.join(SRC, 'Spider_Enemy_Base_Color.png')), tex(new_png); shot = np.asarray(Image.open(os.path.join(SHOTS, 'Spider_Smol_Mat_black.png')).convert('RGB'), float); win = slice(230, 440), slice(180, 332)


def fit(s, cx, cy):
    q, k = seen(a, s, cx, cy); u, v = q.mean(-1)[win][k[win]], shot.mean(-1)[win][k[win]]; return np.corrcoef(u, v)[0, 1]


best = max(((fit(s, 256, cy), s, 256, cy) for s in range(590, 640, 10) for cy in range(126, 152, 4)), key=lambda t: t[0])
for step in ((4, 2), (2, 1), (1, .5)): best = max(((fit(best[1] + i * step[0], best[2] + j * step[1], best[3] + k * step[1]),) + (best[1] + i * step[0], best[2] + j * step[1], best[3] + k * step[1]) for i in (-2, -1, 0, 1, 2) for j in (-1, 0, 1) for k in (-2, -1, 0, 1, 2)), key=lambda t: t[0])
print('fit %.4f, %.0f px a metre, middle %.1f %.1f' % best); s, cx, cy = best[1:]
before, k1 = seen(lin(a), s, cx, cy); after, k2 = seen(lin(b), s, cx, cy); changed = k1 & (np.abs(back(before) - back(after)).max(-1) > 6)
for _ in range(3): changed = changed | np.roll(changed, 1, 0) | np.roll(changed, -1, 0) | np.roll(changed, 1, 1) | np.roll(changed, -1, 1)
changed &= k1 & k2; g0, g1 = lin(shot)[..., 1], before[..., 1]; rate = g1 * 0; ok = k1 & (g1 > .008) & (shot[..., 1] < 245); rate[ok] = g0[ok] / g1[ok]      # how bright the light made each spot (green: the bone's red is at its limit)
mid = np.median(rate[ok]); good = ok & (rate > mid * .72) & (rate < mid * 1.38); light = np.where(good, rate, 0)[..., None]; w = good.astype(float); r = 12                      # edges of the old mark that are half a pixel off don't count
box = lambda q: np.apply_along_axis(lambda z: np.convolve(z, np.ones(2 * r + 1), 'same'), 0, np.apply_along_axis(lambda z: np.convolve(z, np.ones(2 * r + 1), 'same'), 1, q))
soft = box(light[..., 0]) / np.maximum(box(w), 1e-6); print('light on the body %.2f to %.2f' % tuple(np.percentile(soft[changed], (5, 95)))); pic = np.clip(back(np.clip(after * soft[..., None], 0, 1)), 0, 255)
for bg in ('black', 'white'):
    f = f'Spider_Smol_Mat_{bg}.png'; im = Image.open(os.path.join(SHOTS, f)); q = np.asarray(im.convert('RGB'), float); edge = changed.astype(float); edge = (edge + sum(np.roll(edge, d, (0, 1)) for d in ((1, 0), (-1, 0), (0, 1), (0, -1)))) / 5 * changed
    Image.fromarray((q * (1 - edge[..., None]) + pic * edge[..., None] + .5).clip(0, 255).astype(np.uint8)).save(os.path.join(OUT, f)); print(f, 'changed', int(changed.sum()), 'pixels')

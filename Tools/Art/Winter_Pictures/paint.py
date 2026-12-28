"""Winter portrait, step 2: the painting. uv run --python 3.12 --with pillow --with numpy python paint.py
Puts the renders of portrait.py together (wall, the wrong shadow, the snowman), lights the jar, then works over it like the old
portrait: broad brush strokes, soft ink lines, canvas, a dark surround and a thin gold rim. Writes Winter_Portrait.png (1024) and
Winter_Portrait_512.png."""
import os
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); N = 1024; rng = np.random.default_rng(429)


def load(n, mode='RGBA'): return np.asarray(Image.open(os.path.join(HERE, 'render', f'portrait_{n}.png')).convert(mode).resize((N, N), Image.LANCZOS), np.float32) / 255
def blur(a, r):
    """Gaussian, on real numbers (Pillow only blurs 8 bits)."""
    if a.ndim == 3: return np.dstack([blur(a[..., i], r) for i in range(a.shape[2])])
    p = int(3 * r) + 2; q = np.pad(a.astype(np.float32), p, 'edge'); n = q.shape[0]; k = np.exp(-2 * (np.pi * r * np.fft.fftfreq(n)) ** 2); h = k[:n // 2 + 1]; return np.fft.irfft2(np.fft.rfft2(q) * k[:, None] * h[None], q.shape)[p:-p, p:-p].astype(np.float32)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def noise(cells, seed, cy=None):
    q = np.random.default_rng(seed).random((cy or cells, cells)).astype(np.float32); return np.asarray(Image.fromarray(q, 'F').resize((N, N), Image.BICUBIC))
def mix(a, b, m): m = m[..., None] if np.ndim(m) == 2 else m; return a * (1 - m) + np.asarray(b, np.float32) * m
def lum(a): return a @ np.array([.3, .59, .11], np.float32)
def warp(a, k, cells, seed):
    """Wobbles a picture a little, as a hand would."""
    yy, xx = np.mgrid[0:N, 0:N]; dx = (noise(cells, seed) - .5) * 2 * k; dy = (noise(cells, seed + 1) - .5) * 2 * k; y, x = np.clip(yy + dy, 0, N - 1.001), np.clip(xx + dx, 0, N - 1.001); i, j = y.astype(int), x.astype(int); v, u = y - i, x - j; v, u = (v[..., None], u[..., None]) if a.ndim == 3 else (v, u)
    return ((a[i, j] * (1 - u) + a[i, j + 1] * u) * (1 - v) + (a[i + 1, j] * (1 - u) + a[i + 1, j + 1] * u) * v).astype(np.float32)


def hairs(angle, seed):
    """Fine streaks at a slant: the marks a bristle brush leaves."""
    M = 1536; q = Image.fromarray(np.random.default_rng(seed).random((M // 5, M // 90)).astype(np.float32), 'F').resize((M, M), Image.BICUBIC).rotate(angle, Image.BICUBIC); c = (M - N) // 2; return np.clip(np.asarray(q)[c:c + N, c:c + N], 0, 1)


def strokes(img, r, sharp=10):
    """Kuwahara, 8 sectors: flat dabs of paint with clean edges."""
    yy, xx = np.mgrid[-r:r + 1, -r:r + 1]; d = np.hypot(xx, yy); a = np.arctan2(yy, xx); num = np.zeros_like(img); den = np.zeros((N, N, 1), np.float32); H = np.fft.rfft2
    pad = lambda k: np.roll(np.pad(k, ((0, N - 2 * r - 1), (0, N - 2 * r - 1))), (-r, -r), (0, 1)); F = [H(img[..., i]) for i in range(3)]; Q = [H(img[..., i] ** 2) for i in range(3)]
    for s in range(8):
        c = s * np.pi / 4; w = np.clip(1 - np.abs((a - c + np.pi) % (2 * np.pi) - np.pi) / (np.pi / 5), 0, 1) * (d <= r) * np.exp(-(d / (r * .75)) ** 2); w[r, r] = .15; w /= w.sum(); K = np.conj(H(pad(w)))
        m = np.dstack([np.fft.irfft2(f * K, (N, N)) for f in F]); v = sum(np.fft.irfft2(q * K, (N, N)) for q in Q) - (m ** 2).sum(2); g = 1 / (1 + (np.sqrt(np.clip(v, 0, None)) * 60) ** (sharp / 2)) + 1e-6; num += (m * g[..., None]).astype(np.float32); den += g[..., None].astype(np.float32)
    return num / den


yy, xx = np.mgrid[0:N, 0:N].astype(np.float32) / N
wall, fig, shade, parts = load('wall', 'RGB'), load('figure'), load('shadow')[..., 3], load('parts')
girl = load('fairy'); she = girl[..., 3] * (1 - step(.45, .6, girl[..., 2] - np.maximum(girl[..., 0], girl[..., 1])))
red = parts[..., 0] * parts[..., 3]; glass = step(.5, .9, red) * (parts[..., 2] < .25); lid = step(.5, .9, red) * (parts[..., 2] >= .25); gy, gx = [float((q * glass).sum() / glass.sum()) for q in (yy, xx)]; coal = (parts[..., 2] > .85) & (parts[..., 1] < .15) & (parts[..., 3] > .5)
fa = fig[..., 3]; fr = np.where(fa[..., None] > .004, fig[..., :3], 0); near = lambda k: np.exp(-(((xx - gx) ** 2 + (yy - gy) ** 2) / k ** 2))
# ---- the wall: indigo, a pool of cold light behind him, darkness all round
L = lum(wall); L = L / np.percentile(L, 90); L = .62 + .38 * L                                                                         # softer joints
pool = np.exp(-(((xx - .42) / .46) ** 2 + ((yy - .26) / .40) ** 2)); tone = mix(np.array([.040, .036, .105]), np.array([.335, .385, .690]), np.clip(pool * 1.02, 0, 1)); patchy = .86 + .28 * noise(7, 5)
back = tone[...] * (L * patchy)[..., None]; back = back + np.array([.02, .34, .10]) * (near(.30) * .55 * L)[..., None]
# ---- the shadow that isn't his
s = blur(warp(shade, 5, 26, 31), 3.2); s = s * (1 - .55 * step(.44, .80, yy)); back = back * (1 - s[..., None] * np.array([.90, .885, .80]))
# ---- him, with a soft dark edge towards the wall; darker towards the bottom, so that his face and the jar stay on top
edge = blur(fa, 14) * (1 - fa); back = back * (1 - .35 * edge[..., None]); low = step(.70, 1.02, yy) * (1 - np.clip(near(.24) * 1.3, 0, 1)); f = fr * (1 - .62 * low[..., None])
f = mix(f, f * np.array([.60, .64, .98]), .45 * low); behind = np.clip(glass * (1 - she), 0, 1); f = mix(f, lum(f)[..., None] * np.array([.20, 1.05, .34]) * .86, .8 * behind); mitt = blur(((parts[..., 1] > .9) & (parts[..., 0] < .1) & (parts[..., 3] > .5)).astype(np.float32), 1.5) * np.clip(near(.17) * 1.25, 0, 1); f = mix(f, lum(f)[..., None] * np.array([.30, 1.45, .50]), .82 * mitt); chest = step(.80, .86, yy) * (parts[..., 1] < .9) * (1 - step(.66, .72, xx)) * step(.34, .40, xx); f = f * (1 - .30 * chest)[..., None]; away = np.hypot((xx - .48) * 1.05, yy - .60) * (1 - .8 * np.clip(near(.20) * 1.4, 0, 1)); f = f * (1 - .34 * step(.17, .44, away))[..., None]; pic = back * (1 - fa[..., None]) + f * fa[..., None]
# ---- the jar's light: in the glass, on the lid, and in the air round it
inside = glass * fa; pic = pic + np.array([.04, .22, .06]) * (inside * np.exp(-(((xx - gx) / .075) ** 2 + ((yy - gy - .02) / .11) ** 2)))[..., None]
held = np.clip(glass + lid + ((parts[..., 1] > .9) & (parts[..., 0] < .1)), 0, 1).astype(np.float32); rim_ = np.clip(blur(held, 1.2) - blur(held, 7), 0, 1) * glass; pic = pic + np.array([.45, .95, .50]) * (np.clip(rim_ * 1.7, 0, .75))[..., None]
glow = blur(glass, 26) * .50 + blur(glass, 70) * .55; pic = 1 - (1 - np.clip(pic, 0, 1)) * (1 - np.array([.10, .72, .20]) * (np.clip(glow, 0, 1) * (1 - .75 * inside) * .62)[..., None])
# ---- paint
soft = strokes(np.clip(pic, 0, 1).astype(np.float32), 9); fine = strokes(np.clip(pic, 0, 1).astype(np.float32), 4); keep = np.clip(blur((glass > .5).astype(np.float32) + coal, 6) * 1.5, 0, 1); keep = np.maximum(keep, .35 * fa); paint = mix(soft, fine, keep)
paint = warp(paint, 1.6, 90, 77)
# ---- ink: where one part ends and another begins, thick and thin
q = np.round(np.where(parts[..., 3:] > .5, parts[..., :3], 0) * 24); e = np.zeros((N, N), np.float32)
for ax in (0, 1): e = np.maximum(e, (np.abs(q - np.roll(q, 1, ax)).sum(2) > 1).astype(np.float32))
line = np.clip(blur(e, 1.7) * 2.9 * (.65 + .7 * noise(18, 9)), 0, 1); line = warp(line, 2.0, 40, 11);  paint = mix(paint, np.array([.045, .035, .095]), .78 * line)
her = np.clip(blur(she, 2.6) * 1.9, 0, 1) * (1 - np.clip(blur(she, .8), 0, 1)) * glass; paint = mix(paint, np.array([.0, .22, .08]), .60 * her)
# ---- brush hairs along two slants, canvas, a little colour that wanders
way = step(.42, .58, noise(6, 71))[..., None]; hair = (hairs(38, 21)[..., None] * way + hairs(-24, 22)[..., None] * (1 - way)); paint = paint * (1 + (hair - .5) * .16); warm = noise(9, 41) - .5; paint = paint * (1 + warm[..., None] * np.array([.10, 0, -.08])); paint = paint * (1 + .05 * (blur(rng.random((N, N)), .8) - .5))[..., None]
# ---- the dark surround and the gold rim
d = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)); v = step(0, .16, d + (noise(12, 51) - .5) * .03); paint = paint * (.38 + .62 * v)[..., None]
m = .017; w = .0085; g = step(m, m + .0016, d) * (1 - step(m + w - .0016, m + w, d)); lit = .62 + .38 * np.clip(1 - (xx + yy) / 1.6, 0, 1) + (noise(60, 61) - .5) * .28; gold = np.array([.74, .53, .21]) * lit[..., None]; paint = mix(paint * (1 - .55 * step(0, 1, blur(g, 4) * 1.6) * (1 - g))[..., None], gold, g); paint = mix(paint, paint * .45, 1 - step(m - .002, m, d))
out = Image.fromarray((np.clip(paint, 0, 1) * 255 + .5).astype(np.uint8)); out.save(os.path.join(HERE, 'Winter_Portrait.png')); out.resize((512, 512), Image.LANCZOS).save(os.path.join(HERE, 'Winter_Portrait_512.png'))

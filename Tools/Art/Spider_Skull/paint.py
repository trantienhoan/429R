"""Paints the new skull mark on the bugs' own pictures, over the old one. Nothing else in them changes.
  1. bake.py (see there), once for each bug
  2. python -I paint.py <spider | roach | bee> <work folder with lay.npz> <pictures with the OLD mark> <folder to write to>
The old pictures: git show b0a272b7:Assets/M_Textures/<Bug>_Smol/<name>."""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import skull as K
BUG, WORK, SRC, OUT = sys.argv[1:5]; N = 2048; S = 2 ** -.5
# part: the corner of the picture the mark lies in (rows from the bottom, columns); up, to: the mark's up and where it faces, on the bug (its head is at -y, its back at +z)
# half: half the mark's width in metres; mid: the place of its middle; box: where the old mark can be: |x|, from y, to y, from z
C = {'spider': dict(part=(0, 1152, 0, 768), up=(0, -1, 0), to=(0, 0, 1), half=.123, mid=(0, .292, 0), box=(.15, .14, 9, .20), see=.2, pair=False, bump=5),
     'roach': dict(part=(256, 1664, 256, 1280), up=(0, -1, 0), to=(0, 0, 1), half=.092, mid=(0, .222, 0), box=(.10, .09, .37, .17), see=-.3, pair=True, bump=4),
     'bee': dict(part=(0, 512, 0, 1088), up=(0, -S, S), to=(0, S, S), half=.078, mid=(0, .278, .325), box=(.10, .12, .42, .15), see=.12, pair=False, bump=5)}[BUG]
PART = slice(*C['part'][:2]), slice(*C['part'][2:]); L = np.load(os.path.join(WORK, 'lay.npz')); back, pos, nrm, every = (L[k][PART] for k in ('mask', 'pos', 'nrm', 'any'))
if BUG == 'roach': under = back & (np.arange(PART[0].start, PART[0].stop)[:, None] >= 1536); every, back = every | under, back & ~under      # the lids' underside lies right above their inner edge in the picture: it stays as it is


def load(n): return np.asarray(Image.open(os.path.join(SRC, n)).convert('RGB'), np.float32)[::-1][PART] / 255


def save(n, a, before):
    im = Image.open(os.path.join(SRC, n)); whole = np.asarray(im)[::-1].copy(); new = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); part = whole[PART]; ch = np.abs(a - before).max(-1) > .002
    part[ch, :3] = new[ch]; whole[PART] = part; Image.fromarray(whole[::-1]).save(os.path.join(OUT, n)); print(n, 'changed', ch.sum(), 'texels, on other parts', (ch & every & ~back).sum())


def grow(m, n):
    for _ in range(n): m = m | np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
    return m


def fill(a, know):
    """Fills what isn't known with a smooth blend of what is round it."""
    if min(a.shape[:2]) < 4 or a.shape[0] % 2 or a.shape[1] % 2 or know.all(): return np.where(know[..., None], a, (a * know[..., None]).sum((0, 1)) / max(know.sum(), 1))
    h, w = know.shape; k = know.astype(np.float32); sm = lambda q: q.reshape(h // 2, 2, w // 2, 2, *q.shape[2:]).sum((1, 3)); c = sm(k); low = fill(sm(a * k[..., None]) / np.maximum(c, 1e-6)[..., None], c > 0)
    up = np.repeat(np.repeat(low, 2, 0), 2, 1); up = (up + np.roll(up, 1, 0) + np.roll(up, 1, 1) + np.roll(np.roll(up, 1, 0), 1, 1)) / 4; return np.where(know[..., None], a, up)


def bands(a, know):
    """The bee's stripes are straight slices through its body: every spot gets the colour its slice has where it can be seen."""
    t = pos[..., 1] + .1 * pos[..., 2]; lo, hi = t[back].min(), t[back].max(); n = 220; b = np.clip((t - lo) / (hi - lo) * n, 0, n - 1); i = b.astype(int); near = know & (np.abs(pos[..., 0]) < .115) & (nrm[..., 2] > -.2)
    c = np.bincount(i[near], minlength=n); prof = np.stack([np.interp(np.arange(n), np.flatnonzero(c > 5), (np.bincount(i[near], a[near][:, k], n) / np.maximum(c, 1))[c > 5]) for k in range(3)], -1)
    f = np.clip(b - .5, 0, n - 1.001); j = f.astype(int); q = (f - j)[..., None]; return prof[j] * (1 - q) + prof[np.minimum(j + 1, n - 1)] * q


def noise(freq, seed):
    """Soft noise over the back (from above, so it has no seams)."""
    g = np.random.default_rng(seed).random((64, 64)).astype(np.float32); x, y = pos[..., 0] * freq + 20.3, pos[..., 1] * freq + 7.7; i, j = np.floor(x).astype(int), np.floor(y).astype(int); s, t = x - i, y - j; s, t = s * s * (3 - 2 * s), t * t * (3 - 2 * t)
    q = lambda a, b: g[(j + b) % 64, (i + a) % 64]; return (q(0, 0) * (1 - s) + q(1, 0) * s) * (1 - t) + (q(0, 1) * (1 - s) + q(1, 1) * s) * t


def past(a, done, keep=True):
    """Carries the colours a little past the island's edge, for the far-away versions of the picture."""
    m = done & back
    for _ in range(8):
        c = np.zeros(m.shape, np.float32); s = np.zeros_like(a)
        for q in ((1, 0), (-1, 0), (0, 1), (0, -1)): r = np.roll(m, q, (0, 1)); c += r; s += np.where(r[..., None], np.roll(a, q, (0, 1)), 0)
        g = (c > 0) & ~m & ~(every & keep); a[g] = s[g] / c[g, None]; m |= g
    return a


# ---- the old mark: red, bone or coal in the bug's pictures
bx, y0, y1, z0 = C['box']; top = back & (pos[..., 2] > z0) & (np.abs(pos[..., 0]) < bx) & (pos[..., 1] > y0) & (pos[..., 1] < y1); is_bone = lambda q: (q[..., 0] > .62) & (q[..., 1] > .45) & (q[..., 2] > .25); is_coal = lambda q: q.max(-1) < .36
if BUG == 'spider': red = load('Spider_Enemy_Atlas.png'); old = (red[..., 0] - np.maximum(red[..., 1], red[..., 2]) > .22) | is_bone(load('Spider_Enemy_Base_Color.png')) | is_coal(load('Spider_Enemy_Base_Color_White.png'))
if BUG == 'roach': old = is_bone(load('Cockroach_Enemy_Atlas.png')) | is_coal(load('Cockroach_Enemy_Atlas_White.png'))
if BUG == 'bee': old = is_coal(load('Bee_Enemy_Base_Color_White.png'))
old &= top | (grow(top, 20) & ~every); old = ~grow(~grow(old, 30), 23) & (back | ~every)     # also where it spills past the islands' edges; 7 texels wider, with its eyes and the gaps between its teeth
right, up, to, mid = np.array((-1, 0, 0), float), *(np.array(C[k], float) for k in ('up', 'to', 'mid')); u, v = ((pos - mid) @ right) / C['half'], ((pos - mid) @ up) / C['half']; new = back & (nrm @ to > C['see']) & (np.abs(u) < 1.2) & (v < 1.2) & (v > -1.35)
grain = .6 * noise(38, 1) + .4 * noise(95, 2); mott = .55 * noise(16, 3) + .3 * noise(37, 4) + .15 * noise(110, 5); soft = .0045 * .123 / C['half']; print(BUG, 'old mark', old.sum(), 'texels, new mark reaches', new.sum()); know = back & ~old
step = np.zeros(old.shape, np.float32); m = old.copy()
for i in range(10): step += m / 10; m = m & np.roll(m, 1, 0) & np.roll(m, -1, 0) & np.roll(m, 1, 1) & np.roll(m, -1, 1)


def mark(name, look, body='smoky', drop=None):
    """One picture: the body where the old mark was, then the new mark. Returns the picture and its height map."""
    a = load(name); before = a.copy(); old_, know_ = (old, know) if drop is None else (old | drop, know & ~drop); fresh = smooth = fill(a, know_)
    if body == 'smoky':                                                                         # the body's own smoky spots, in its own colours
        near = a[top & ~old]; lum = near.mean(1); lo, hi = near[lum <= np.percentile(lum, 20)].mean(0), near[lum >= np.percentile(lum, 80)].mean(0); f = smooth * .45 + (lo + (hi - lo) * K.smooth(.30, .70, mott)[..., None]) * .55; fresh = smooth + (f - smooth) * step[..., None]
    if body == 'bands': fresh = bands(a, know); fresh = fresh + fill(a - fresh, know)              # the slices, shifted to meet the paint round them
    a = np.where(old_[..., None], fresh, a); look = K.LOOKS[look] if isinstance(look, str) else look(fresh); pic, height = K.paint(u, v, a, soft, look, grain, C['pair']); a = past(np.where(new[..., None], pic, a), old | new); save(name, a, before); return a, height


def glow(name, rule):
    """A glow picture follows from its colour picture."""
    a = load(name); before = a.copy(); done = (old | new) & back; a = past(np.where(done[..., None], rule, a), done); save(name, a, before)


def bumps(name, height, flat=False):
    n = load(name); before = n.copy(); n = np.where(old[..., None], np.array([128, 128, 255]) / 255 if flat else fill(n, know), n); h = np.where(new, height * C['bump'] + (grain - .5) * .5 * (height > .5), 0); h = past(h[..., None].astype(np.float32), new, False)[..., 0]; gy, gx = np.gradient(h);      # carried past the islands' edges, or every edge would look like a step
    b = np.stack([-gx, -gy, np.ones_like(gx)], -1); b /= np.linalg.norm(b, axis=-1, keepdims=True)
    if not flat: n = np.where((new & (height > .5))[..., None], np.array([128, 128, 255]) / 255, n)                                   # the bone itself is smooth
    n = np.where((new & (np.abs(b[..., :2]).max(-1) > .004))[..., None], b * .5 + .5, n); save(name, n, before)


if BUG == 'spider':
    mark('Spider_Enemy_Base_Color.png', 'brown'); mark('Spider_Enemy_Base_Color_White.png', 'white'); _, h = mark('Spider_Enemy_Atlas.png', 'red', ''); bumps('Spider_Enemy_Normal.png', h, True)
if BUG == 'roach':
    mark('Cockroach_Enemy_Atlas.png', 'brown'); _, h = mark('Cockroach_Enemy_Atlas_White.png', 'white'); bumps('Cockroach_Enemy_Normal.png', h)
if BUG == 'bee':
    a, h = mark('Bee_Enemy_Base_Color.png', lambda q: dict(K.LOOKS['brown'], line=.055), 'bands'); glow('Bee_Enemy_Emission.png', a * .34)
    w = load('Bee_Enemy_Base_Color_White.png'); cut = grow(top & (w[..., 0] - w[..., 2] > .16) & (K.draw(u, v)[0] < .45), 5) & back      # the ends of its orange lines that the old mark cut
    mark('Bee_Enemy_Base_Color_White.png', 'white', '', cut); g = load('Bee_Enemy_Glow_White.png'); before = g.copy(); g = np.where((back & (old | cut | (new & (K.draw(u, v)[0] < .10))))[..., None], 0, g); save('Bee_Enemy_Glow_White.png', g, before)
    lit = lambda q: q * .42 * K.smooth(.40, .52, q.max(-1))[..., None]; p, _ = mark('Bee_Paint_Base_Color.png', 'grey', 'bands'); glow('Bee_Paint_Emission.png', lit(p))
    def pastel(q):                                                                              # the rainbow bee's skull: the colour its body has there, made light
        t = q / np.maximum(q.max(-1, keepdims=True), .02); hue = fill(t, back & (q.max(-1) > .5)); return dict(K.LOOKS['grey'], light=(hue * .45 + .55) * 255, mid=(hue * .60 + .36) * 255, deep=(hue * .55 + .05) * 255)
    p, _ = mark('Bee_Rainbow_Base_Color.png', pastel, 'bands'); glow('Bee_Rainbow_Emission.png', lit(p)); bumps('Bee_Enemy_Normal.png', h)

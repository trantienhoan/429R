"""Rooftop stone for the "Clover Citadel" card (429-Kit-Guide.md, 2026-12-25), painted on the UVs the models already have.
  uv run --python 3.14 --with numpy --with scipy --with pillow python -I paint_rooftop.py <out_dir> wall|floor|plaza|live|snow
The wall texture is 6.4 m a tile and its V is the height above the ground on BOTH rooftops, so its rows are real heights:
the ledges (1.0 m on the kit, 1.2 m on Rooftop_Base_Z), the wall teeth (2.0 m), the pillars (2.4 m) and, at v 0.58-0.83,
the plain band Rooftop_Base_Z's top faces use. floor (8 m) and plaza (16 m, the ring in its middle) keep the joints of
2026-12-02 (same seeds as rooftop_redo_2026-12-01/paint_kit_textures.py). Flat colours and soft gradients, no grain.
"""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage

OUT, WHAT = sys.argv[1], sys.argv[2]
hx = lambda s: np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255.0


def night(c, grey, lift):
    """The rooftop's light is a blue night: the guide's colours went navy in it. A little greyer and lighter on the picture
    = the card's colours for the player (checked in the running game, 2026-12-25)."""
    return np.clip((c * (1 - grey) + (c @ np.array([.3, .59, .11])) * grey) * lift, 0, 1)


SLATE, PLUM, JOINT = night(hx("637599"), .34, 1.12), night(hx("414469"), .30, 1.48), night(hx("343951"), .25, 1.05)   # everyday (the guide's)
PERI = night(hx("8585C4"), .26, 1.04)                                  # Christmas
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mix = lambda a, b, t: a * (1 - t[..., None]) + b * t[..., None]


def tile_noise(n, scale_px, seed):
    r = np.random.default_rng(seed).standard_normal((n, n))
    f = np.fft.fftfreq(n)
    fx, fy = np.meshgrid(f, f)
    s = 1.0 / (scale_px * 2.0 * np.pi) * 2.5
    v = np.real(np.fft.ifft2(np.fft.fft2(r) * np.exp(-(fx ** 2 + fy ** 2) / (2 * s ** 2))))
    return v / (np.abs(v).max() + 1e-9)


def blur(a, s, wrap):
    return ndimage.gaussian_filter(a.astype(np.float32), s, mode="wrap" if wrap else "nearest")


def dist(mask, wrap, P=200):
    if wrap:
        return ndimage.distance_transform_edt(np.pad(mask, P, mode="wrap"))[P:-P, P:-P].astype(np.float32)
    return ndimage.distance_transform_edt(mask).astype(np.float32)


def stones(label, ppm, joint_m, round_m, wrap):
    """Signed distance (px, + inside a stone) of rounded stones; joint_m = the joint's width."""
    b = (label != np.roll(label, 1, 0)) | (label != np.roll(label, 1, 1))
    if not wrap:
        b[0, :] = b[:, 0] = False
    d = dist(~b, wrap)
    m = blur(d > joint_m * ppm / 2 + round_m * ppm * .22, round_m * ppm * .55, wrap) > .5     # rounds every corner
    return np.where(m, dist(m, wrap), -dist(~m, wrap))


def per_stone(label, seed, lo, hi):
    ids, inv = np.unique(label, return_inverse=True)
    return np.random.default_rng(seed).uniform(lo, hi, len(ids))[inv].reshape(label.shape)


def hairlines(shape, sd, count, length, seed, wrap, keep=None):
    r = np.random.default_rng(seed)
    h, w = shape
    m = np.zeros(shape, np.float32)
    made = 0
    for _ in range(count * 30):
        if made >= count:
            break
        x, y = r.uniform(0, w), r.uniform(0, h)
        if sd[int(y), int(x)] < 2 or sd[int(y), int(x)] > 14 or (keep is not None and not keep[int(y), int(x)]):
            continue                                                   # they start at a joint
        gy, gx = [sd[int(np.clip(y + a, 0, h - 1)), int(np.clip(x + b, 0, w - 1))] - sd[int(y), int(x)] for a, b in ((3, 0), (0, 3))]
        a = np.arctan2(gy, gx)
        L = int(r.uniform(*length))
        for s in range(L):
            if s % 16 == 0:
                a += r.uniform(-.55, .55)
            x += np.cos(a)
            y += np.sin(a)
            xi, yi = (int(x) % w, int(y) % h) if wrap else (int(x), int(y))
            if not (0 <= xi < w and 0 <= yi < h) or sd[yi, xi] < 0:
                break
            q = 1.5 * (1 - s / L) + .5
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    m[(yi + dy) % h, (xi + dx) % w] = max(m[(yi + dy) % h, (xi + dx) % w], np.clip(q + .5 - np.hypot(dx, dy), 0, 1))
        made += 1
    return m


def chips(shape, sd, ppm, count, seed, wrap):
    """Small knocks at the stones' edges: 0..1."""
    r = np.random.default_rng(seed)
    ys, xs = np.where((sd > 1) & (sd < .03 * ppm))
    m = np.zeros(shape, np.float32)
    for i in r.integers(0, len(ys), count):
        R = r.uniform(.018, .05) * ppm
        k = int(R + 2)
        yy, xx = np.mgrid[-k:k + 1, -k:k + 1]
        a = r.uniform(0, np.pi)
        u, v = xx * np.cos(a) + yy * np.sin(a), (-xx * np.sin(a) + yy * np.cos(a)) * r.uniform(1.3, 2.2)
        blob = np.clip(R + .5 - np.maximum(np.abs(u) + np.abs(v) * .5, np.abs(v)), 0, 1)
        np.maximum.at(m, ((ys[i] + yy) % shape[0], (xs[i] + xx) % shape[1]), blob)
    return m * (sd > 0)


def normal(h, strength, wrap):
    p = np.pad(h, 1, mode="wrap" if wrap else "edge")
    dx, dv = (p[1:-1, 2:] - p[1:-1, :-2]) * .5, (p[:-2, 1:-1] - p[2:, 1:-1]) * .5
    n = np.dstack([-dx * strength, -dv * strength, np.ones_like(h)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5


def save(a, name, size=None):
    im = Image.fromarray(np.clip(a * 255 + .5, 0, 255).astype(np.uint8))
    if size and im.width != size:
        im = im.resize((size, size), Image.LANCZOS)
    im.save(os.path.join(OUT, name + ".png"), optimize=True)
    print(name, im.size, os.path.getsize(os.path.join(OUT, name + ".png")) // 1024, "KB")


# ---------------------------------------------------------------- the wall
def wall():
    n, tile = 2048, 6.4
    ppm = n / tile
    r = np.random.default_rng(1225)
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    up = (n - .5 - yy) / ppm                                            # metres above the ground
    wob = tile_noise(n, 60, 1) * .012
    rows = [0, .5, 1.0, 1.2, 2.0, 2.4, 2.95, 3.7, 5.3, 5.85, 6.4]          # real heights, see the header
    widths = [(1.0, 1.35), (.85, 1.25), (1.5, 2.1), (1.5, 2.2), (.9, 1.3), (.9, 1.3), (1.0, 1.4), (2.0, 2.3), (1.0, 1.4), (1.0, 1.4)]
    row = np.clip(np.searchsorted(rows, (up + wob) % tile, side="right") - 1, 0, len(rows) - 2)
    label = np.zeros((n, n), np.int32)
    u = xx / ppm
    for k, (a, b) in enumerate(widths):
        c = max(2, round(tile / ((a + b) / 2)))
        cuts = np.cumsum(r.uniform(a, b, c))
        cuts = cuts / cuts[-1] * tile
        pos = (u + tile_noise(n, 60, 2 + k) * .012 - r.uniform(0, tile)) % tile
        label = np.where(row == k, k * 20 + np.searchsorted(cuts, pos, side="right") % c, label)
    plain = row == 7                                                    # the band for the top faces: no cross joints read there
    sd = stones(label, ppm, .020, .042, True)
    # light comes from above: upper edges catch it, lower edges fall away
    gy = np.gradient(blur(np.clip(sd, 0, .06 * ppm) / (.06 * ppm), .012 * ppm, True), axis=0) * ppm * .06
    lit = np.clip(gy, -1, 1) * (sd > 0)
    inrow = np.interp((up % tile), sorted(rows * 1), range(len(rows))) % 1       # 0 at a stone's foot, 1 at its head
    crack = hairlines((n, n), sd, 14, (50, 150), 7, True, keep=~plain)
    chip = chips((n, n), sd, ppm, 70, 8, True)
    mott = tile_noise(n, 150, 30) * .6 + tile_noise(n, 45, 31) * .4
    tone = per_stone(label, 9, -1, 1)
    hue = per_stone(label, 10, 0, 1)
    foot = 1 - ss(0, .42, up + tile_noise(n, 90, 33) * .12)              # dark, calm foot where the wall meets the floor
    foot *= up < 3

    def paint(side, cap, top, joint, warm, moss):
        light = np.select([row == 0, row == 1, row == 2, row == 3, row == 4, row == 5, row == 6, row == 7], [0, .12, 1, .62, .35, .3, .3, 1], .75)
        c = mix(side, cap, light.astype(np.float32))
        c = np.where(plain[..., None], top, c)
        c = c * (1 + tone * .055 + mott * .035)[..., None]
        c = mix(c, c * warm, hue * .55)                                    # some stones a little warmer
        c = c * (1 + (inrow - .5) * .13 * ~plain)[..., None]                # soft gradient inside each stone
        c = c * (1 + np.where(lit > 0, lit * .26, lit * .20))[..., None]
        c = mix(c, c * 1.22, chip * .8)
        c = mix(c, joint * 1.05, crack * .75)
        c = c * (1 - .20 * foot)[..., None]
        if moss is not None:
            g = np.clip(tile_noise(n, 28, 40) * 1.7 - .35, 0, 1) * (1 - ss(.05, .34, up)) * (up < 1)
            c = mix(c, moss, np.clip(g, 0, 1) * .55)
        j = 1 - ss(-1.0, 1.0, sd)
        c = mix(c, joint * (1 - .12 * foot)[..., None], j)
        return c
    day = paint(PLUM, mix(PLUM, SLATE, np.full((1, 1), .72))[0, 0], SLATE, JOINT * .92, np.array([1.10, .98, 1.0]), hx("4E6A55"))
    xmas = paint(PERI * .92, night(hx("A9ABDD"), .24, 1.02), night(hx("C3C8EC"), .2, 1.0), night(hx("5D5E9A"), .24, .98), np.array([1.07, .99, 1.0]), None)
    save(day, "Rooftop_Stone_Wall")
    save(xmas, "Rooftop_Stone_Wall_Xmas")
    h = ss(0, .05 * ppm, sd) - crack * .25 - chip * .2
    save(normal(blur(h, 1.2, True), 9, True), "Rooftop_Stone_Wall_Normal", 1024)


# ---------------------------------------------------------------- the floor
def old_noise(n, s, seed):                                               # the 2026-12-02 generator's noise, for the same joints
    return tile_noise(n, s, seed)


def shade_floor(label, sd, ppm, wrap, crack, seed, dark):
    n = label.shape[0]
    tone, hue = per_stone(label, seed, -1, 1), per_stone(label, seed + 1, 0, 1)
    mott = tile_noise(n, .55 * ppm, 30) * .6 + tile_noise(n, .16 * ppm, 31) * .4
    edge = 1 - ss(0, .16 * ppm, sd)
    rim = ss(.004 * ppm, .02 * ppm, sd) * (1 - ss(.02 * ppm, .055 * ppm, sd))
    c = np.broadcast_to(SLATE, label.shape + (3,)) * .93
    c = mix(c, np.broadcast_to(SLATE * .55 + PLUM * .55, c.shape), hue * .42)       # slate with some plum stones
    c = c * (1 + tone * .06 + mott * .04)[..., None]
    c = c * (1 - .10 * edge)[..., None]
    c = c * (1 + .13 * rim)[..., None]
    chip = chips(label.shape, sd, ppm, 60 if wrap else 200, seed + 5, True)
    c = mix(c, c * 1.16, chip * .7)
    c = c * (1 - dark)[..., None]
    c = mix(c, JOINT * .85, crack * .8)
    c = mix(c, np.broadcast_to(JOINT * .95, c.shape), 1 - ss(-1.5, 1.5, sd))
    h = ss(0, .05 * ppm, sd) - crack * .3 - chip * .2
    return c, h


LEAF = np.array([hx(c) for c in ("C4682C", "A8472A", "D9973A", "8E4B2C", "CB7A2E")])


def leaves(c, cx, cy, k, r, spread, ppm):
    n = c.shape[0]
    for _ in range(k):
        px, py, a = cx + r.normal(0, spread), cy + r.normal(0, spread), r.uniform(0, np.pi)
        lx, ly = r.uniform(.045, .065) * ppm, r.uniform(.018, .026) * ppm
        q = int(lx + 3)
        sy, sx = np.mgrid[int(py) - q:int(py) + q, int(px) - q:int(px) + q]
        u, v = (sx - px) * np.cos(a) + (sy - py) * np.sin(a), -(sx - px) * np.sin(a) + (sy - py) * np.cos(a)
        w = np.clip((1 - np.sqrt((u / lx) ** 2 + (v / (ly * (1 - .55 * np.abs(u / lx)) + .01)) ** 2)) * ly, 0, 1)
        col = LEAF[r.integers(len(LEAF))] * .92 * (1 - .22 * (np.abs(v) < .9))[..., None]
        yy, xx = sy % n, sx % n
        c[yy, xx] = c[yy, xx] * (1 - w[..., None]) + col * w[..., None]


def floor_labels(N):
    PPM = N / 8.0
    r = np.random.default_rng(429)
    yy, xx = np.mgrid[0:N, 0:N].astype(np.float32)
    wx = xx + tile_noise(N, 150, 11) * 22 + tile_noise(N, 14, 13) * 1.5
    wy = yy + tile_noise(N, 150, 12) * 20 + tile_noise(N, 14, 14) * 1.5
    row = np.floor(wy / (N / 5.0)).astype(int) % 5
    label = np.zeros((N, N), np.int32)
    for k in range(5):
        cuts, total = [], 0.0
        while total < 8.0 - 1.2:
            total += float(r.choice([1.4, 1.7, 2.0, 2.4]))
            cuts.append(total)
        edges = np.array([0.0] + [c for c in cuts if c < 8.0 - 1.1]) * PPM
        idx = np.searchsorted(edges, (wx - r.uniform(0, N)) % N, side="right") - 1
        label[row == k] = (k * 16 + idx)[row == k]
    return label


def floor():
    N = 2048
    ppm = N / 8.0
    label = floor_labels(N)
    sd = stones(label, ppm, .045, .13, True)
    crack = hairlines((N, N), sd, 7, (60, 170), 40, True)
    c, h = shade_floor(label, sd, ppm, True, crack, 7, np.zeros((N, N)))
    r = np.random.default_rng(77)
    for _ in range(6):
        leaves(c, r.uniform(0, N), r.uniform(0, N), int(r.integers(2, 5)), r, .09 * ppm, ppm)
    save(c, "Rooftop_Stone_Floor")
    save(normal(blur(h, 1.5, True), 9, True), "Rooftop_Stone_Floor_Normal", 1024)


COURSES = [2.25, 3.83, 5.42, 7.00, 8.60, 10.20, 11.90]


def plaza():
    N = 4096
    PPM = N / 16.0
    r = np.random.default_rng(4291)
    rows, cols = np.mgrid[0:N, 0:N].astype(np.float32)
    x, z = (cols + .5) / PPM - 8.0, 8.0 - (rows + .5) / PPM
    rad, th = np.hypot(x, z), np.mod(np.arctan2(z, x), 2 * np.pi)
    T1, T2 = tile_noise(N, 55, 201), tile_noise(N, 55, 202)

    def pn(T, k_r):
        return ndimage.map_coordinates(T, [((rad * k_r) % N).ravel(), (th / (2 * np.pi) * N).ravel()], order=1, mode="grid-wrap").reshape(th.shape)
    rw = rad + pn(T1, 40) * .07
    tw = np.mod(th + pn(T2, 40) * .08 / np.maximum(rad, .5), 2 * np.pi)
    course = np.searchsorted(COURSES, rw, side="right") - 1
    label = np.zeros((N, N), np.int32)
    for c in range(len(COURSES) - 1):
        mid = (COURSES[c] + COURSES[c + 1]) / 2
        n = max(8, int(round(mid * 2 * np.pi / 1.9)))
        step = 2 * np.pi / n
        cuts = np.sort((np.arange(n) * step + r.uniform(0, step) + r.uniform(-.22, .22, n) * step) % (2 * np.pi))
        m = course == c
        label[m] = (300 + c * 100 + np.searchsorted(cuts, tw, side="right") % n)[m]
    label[course < 0] = 299
    en = tile_noise(N, 40, 205)
    n1 = lambda v, row: ndimage.map_coordinates(en, [np.full(v.size, row, np.float32), ((v + 8) * 64).ravel() % N], order=1, mode="grid-wrap").reshape(v.shape)
    past = course >= 3
    for k, (along, across) in enumerate([(x, z), (z, x), (-x, z), (-z, x)]):
        mouth = past & (along > 0) & (np.abs(across + .035 * n1(along, 700 + k * 50)) < 3.0)
        label[mouth] = (190 + k * 3 + np.digitize(across + .03 * n1(along, 900 + k * 50), [-1.0, 1.0]))[mouth]
    sd = stones(label, PPM, .045, .13, False)
    crack = np.zeros((N, N), np.float32)                                   # a few cracks still burst from under the stage
    q = np.random.default_rng(4292)
    for i in range(9):
        a = (i + q.uniform(.2, .8)) * 2 * np.pi / 9
        px, pz, ang, L = np.cos(a) * 2.1, np.sin(a) * 2.1, a, q.uniform(1.4, 3.2)
        steps = int(L * PPM)
        for s in range(steps):
            if s % 26 == 0:
                ang += q.uniform(-.45, .45) + np.angle(np.exp(1j * (np.arctan2(pz, px) - ang))) * .5
            px += np.cos(ang) / PPM
            pz += np.sin(ang) / PPM
            w = 4.2 * (1 - .8 * s / steps) + .6
            k = int(w + 2)
            cy, cx = int((8 - pz) * PPM), int((px + 8) * PPM)
            yy, xx = np.mgrid[-k:k + 1, -k:k + 1]
            crack[cy - k:cy + k + 1, cx - k:cx + k + 1] = np.maximum(crack[cy - k:cy + k + 1, cx - k:cx + k + 1], np.clip(w + .5 - np.hypot(xx, yy), 0, 1))
    crack = np.maximum(crack, hairlines((N, N), sd, 22, (70, 200), 41, False, keep=rad > 2.6))
    dark = np.exp(-np.clip(rad - 2.25, 0, None) / .5) * .22 * (rad > 1.95)
    c, h = shade_floor(label, sd, PPM, False, crack, 7, dark)
    c *= np.where(label >= 299, 1 + .02 * ((course % 2) * 2 - 1), .97)[..., None]
    r = np.random.default_rng(99)
    for _ in range(11):
        t, rr = r.uniform(0, 2 * np.pi), r.uniform(2.4, 2.75)
        leaves(c, (np.cos(t) * rr + 8) * PPM, (8 - np.sin(t) * rr) * PPM, int(r.integers(2, 6)), r, .06 * PPM, PPM)
    for _ in range(9):
        leaves(c, r.uniform(0, N), r.uniform(0, N), int(r.integers(2, 4)), r, .09 * PPM, PPM)
    save(c, "Rooftop_Stone_Plaza", 2048)
    save(normal(blur(h, 3, False), 14, False), "Rooftop_Stone_Plaza_Normal", 2048)


# ---------------------------------------------------------------- Rooftop_Base_Z's own floor and pit (everyday)
ROCK = "K:/Repository/429R/Assets/M_Textures/Combos/Rock_Stylize_Set_1/"


def guided(a, r, eps):                                                   # smooths the grain, keeps joints and cracks sharp
    m = ndimage.uniform_filter(a, r, mode="wrap")
    v = ndimage.uniform_filter(a * a, r, mode="wrap") - m * m
    k = v / (v + eps)
    return ndimage.uniform_filter(k, r, mode="wrap") * a + ndimage.uniform_filter(m * (1 - k), r, mode="wrap")


def live():
    """The stones, cracks and leaves the user has now, in the new colours and without the grain (the layout is theirs)."""
    for src, name, hole in (("rooftop_cursed_albedo", "Rooftop_Stone_Cracked_Floor", None), ("rooftop_pit_cursed_albedo", "Rooftop_Stone_Pit_Floor", (0.5, 0.49, 0.185))):
        im = np.asarray(Image.open(ROCK + src + ".png").convert("RGB")).astype(np.float32) / 255
        n = im.shape[0]
        lum = im @ np.array([.3, .59, .11], np.float32)
        leaf = ss(.10, .2, ndimage.median_filter(im[..., 0] - im[..., 2], 3, mode="wrap"))      # orange and red leaves
        q = guided(guided(lum, 9 * n // 1024 | 1, .0018), 5 * n // 1024 | 1, .0018)
        mid = np.median(q)
        k = np.clip(q / mid, 0, 1.6)
        rb = ndimage.gaussian_filter(im[..., 0] - im[..., 2], n / 80, mode="wrap")
        plum = 1 - ss(np.percentile(rb, 15), np.percentile(rb, 75), rb)          # the stones that were cooler turn plum
        base = mix(np.broadcast_to(SLATE * .95, im.shape), np.broadcast_to(SLATE * .58 + PLUM * .52, im.shape), plum * .5)
        c = base * (np.where(k < 1, k ** 1.05, 1 + (k - 1) * .8))[..., None]
        c = mix(np.broadcast_to(JOINT * .55, im.shape) * np.clip(k * 1.6, .35, 1)[..., None], c, ss(.28, .62, k))
        if hole:                                                             # the soil in the pit stays soil
            yy, xx = np.mgrid[0:n, 0:n].astype(np.float32) / n
            soil = 1 - ss(hole[2] - .006, hole[2] + .006, np.hypot(xx - hole[0], yy - hole[1]))
            c = mix(c, im * np.array([.92, .88, 1.0]), soil)
            leaf = leaf * (1 - soil)
        c = mix(c, im * 1.05, leaf)
        save(c, name)
    m = np.asarray(Image.open(ROCK + "rooftop_cursed_normal.png").convert("RGB")).astype(np.float32) / 255 * 2 - 1
    xy = np.dstack([guided(m[..., i], 7, .004) for i in (0, 1)]) * .9                 # the joints stay, the grain goes
    save(np.dstack([xy, np.sqrt(np.clip(1 - (xy ** 2).sum(2), 0, 1))]) * .5 + .5, "Rooftop_Stone_Cracked_Floor_Normal")


def snow():
    """The kit's floors at Christmas: the clean snow the user chose for the rooftop (no crack lines), its pale blue
    patches fading out before the tile's edge, so arms and plaza meet anywhere."""
    old = np.asarray(Image.open("K:/Repository/429R/Assets/Themes/Christmas/Textures/Rooftop/rooftop_cursed_albedo_Xmas.png").convert("RGB")).astype(np.float32) / 255
    light, dim = np.percentile(old.reshape(-1, 3), 80, 0), np.percentile(old.reshape(-1, 3), 4, 0)
    n = 1024
    f = tile_noise(n, 34, 5) * .7 + tile_noise(n, 12, 6) * .3
    patch = ss(.20, .30, f)
    e = np.minimum(np.arange(n), np.arange(n)[::-1]) / n
    fade = ss(.02, .10, np.minimum(e[None, :], e[:, None]))
    c = mix(np.broadcast_to(light, (n, n, 3)), np.broadcast_to(dim, (n, n, 3)), patch * fade * .8)
    save(c * (1 + tile_noise(n, 60, 9) * .012)[..., None], "Rooftop_Kit_Snow_Floor_Xmas")
    print("snow", (light * 255).astype(int), (dim * 255).astype(int))


def iron():
    """The bars of the pumpkin gates: plain dark iron, a little lighter towards the points (V is the height, 6.4 m a tile)."""
    h, w = 256, 64
    v = (np.arange(h)[::-1, None] + .5) / h
    k = ss(0, .36, v) * (1 - ss(.42, .9, v))
    save(mix(np.broadcast_to(hx("45444F"), (h, w, 3)), np.broadcast_to(hx("777584"), (h, w, 3)), np.broadcast_to(k, (h, w))), "Rooftop_Stone_Gate_Iron")


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    globals()[WHAT]()

"""Wallpaper and timber for the "Storage & Bedroom" card (429-Kit-Guide.md, 2026-12-25), painted on the UVs the kit has.
  uv run --python 3.14 --with numpy --with scipy --with pillow python -I paint_bedroom.py <out_dir> storage|night|planks|timber|door
storage / night: 3 x 3 m of wall, 1024 px; the picture's bottom row is the floor, its top row the walls' top (3 m). The
  kit's walls lie at v 0.444-0.966, 6 m = u 1, so their materials tile (2, 1 / 0.522), offset (0, -0.444 / 0.522): the mesh
  UVs and the Room Kit's 6 m stay. The kit's own skirting was cut off its walls (2025-11-25), so it is painted: SKIRT m.
planks: 3 x 3 m of floor boards, 1024 px, boards along v (floor and ceiling). timber: 3 x 3 m of plain wood, 512 px, grain
  along v, no joints (posts, frames, rims); the corner posts lie sideways in v -0.047..0.047, so the grain turns there.
door: 512 px, boards along v without end joints, darker than the frames, so the iron and the leaf both stand out.
Flat colours and soft gradients, no grain noise.
"""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage

OUT, WHAT = sys.argv[1], sys.argv[2]
hx = lambda s: np.array([int(s[i:i + 2], 16) for i in (0, 2, 4)]) / 255.0
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mix = lambda a, b, t: a * (1 - t[..., None]) + b * t[..., None]

PARCH, PARCH_LIGHT, PARCH_DARK = hx("CFA56C"), hx("DCB67D"), hx("B28650")      # warmer than it should look: the rooms' shade is purple
NIGHT, NIGHT_LIGHT, NIGHT_DARK = hx("38445B"), hx("45536E"), hx("272F42")      # greyer than the card, for the same reason
GOLD, GOLD_LIGHT, GOLD_DARK = hx("E2AA36"), hx("F7CF60"), hx("B0781E")
WOOD, WOOD_LIGHT, WOOD_DARK, SEAM = hx("9A6238"), hx("B67B49"), hx("6F4123"), hx("3E2211")
SNOW, SNOW_SHADE, FLAKE = hx("E6ECF6"), hx("A9B9D6"), hx("9FB6DC")
SKIRT = 0.20


def noise(n, sx, sy, seed):
    """Soft tiling noise, -1..1; sx, sy = blob size in px."""
    r = np.random.default_rng(seed).standard_normal((n, n))
    v = ndimage.gaussian_filter(r, (sy, sx), mode="wrap")
    return v / (np.abs(v).max() + 1e-9)


def save(a, name, size):
    a = np.clip(a, 0, 1)
    k = a.shape[0] // size
    a = a.reshape(size, k, size, k, 3).mean((1, 3))
    Image.fromarray((a * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + ".png"), optimize=True)
    print(name, size, "mean", (a.mean((0, 1)) * 255).astype(int))


def grain(n, seed, across=.5):
    """Hand-painted wood grain along the rows' axis: long soft streaks."""
    return noise(n, 5 * n / 1024, 150 * n / 1024, seed) * .6 + noise(n, 14 * n / 1024, 260 * n / 1024, seed + 1) * across


def skirting(c, z, xm, n, seed):
    """The timber skirting at the wall's foot: a board with a light top edge and a soft shadow on the wall over it."""
    c = mix(c, c * .62, ss(SKIRT + .07, SKIRT, z) * (z > SKIRT))
    g = noise(n, 170 * n / 1024, 5 * n / 1024, seed)
    b = mix(np.broadcast_to(WOOD * .92, c.shape), WOOD_LIGHT, np.clip(g, 0, 1) * .5)
    b = mix(b, WOOD_DARK, np.clip(-g, 0, 1) * .5)
    b = mix(b, WOOD_LIGHT * 1.08, ss(SKIRT - .028, SKIRT - .020, z))
    b = mix(b, WOOD_DARK * .85, ss(SKIRT - .040, SKIRT - .030, z) * (1 - ss(SKIRT - .030, SKIRT - .024, z)))
    b = mix(b, WOOD_DARK, ss(.05, 0, z) * .7)
    return np.where((z <= SKIRT)[..., None], b, c)


def drift(c, z, xm):
    """Christmas: the snow of the floor lies a little up the wall."""
    w = 2 * np.pi / 3.0
    h = .052 + .020 * np.sin(w * 2 * xm + .6) + .013 * np.sin(w * 5 * xm + 2.1) + .008 * np.sin(w * 9 * xm)
    s = mix(np.broadcast_to(SNOW_SHADE, c.shape), SNOW, ss(-.03, .012, z - h + .035))
    c = mix(c, c * .72, ss(h + .022, h, z) * (z > h))
    return mix(c, s, ss(h + .004, h - .004, z))


def heart(x, y):
    """One clover leaf: a heart pointing down at (0, 0), about 1 high. < 0 inside."""
    ax = np.abs(x)
    lobe = np.hypot(ax - .27, y - .66) - .31
    d = np.hypot(ax, y)
    ang = np.arctan2(ax, np.maximum(y, 1e-6))
    cone = np.where((y > 0) & (y < .72), (ang - .66) * np.maximum(d, .05), 1.0)
    return np.minimum(lobe, cone)


def clover(x, y):
    """The card's clover, about 1 high, centred: (inside < 0, a light value 0..1)."""
    out, light = np.full(x.shape, 9.0), np.zeros(x.shape)
    cx, cy, k = 0.0, .06, .42
    for a in (0.0, 2.04, -2.04):
        px, py = (x - cx) / k, (y - cy) / k
        u, v = px * np.cos(a) - py * np.sin(a), px * np.sin(a) + py * np.cos(a)
        d = heart(u, v) * k
        light = np.where(d < out, ss(.95, .1, np.abs(v - .75) * 1.1 + np.abs(u) * .5), light)
        out = np.minimum(out, d)
    stem_x = cx + .10 * ss(cy, -.5, y) ** 2
    stem = np.where((y < cy) & (y > -.47), np.abs(x - stem_x) - (.030 + .022 * ss(-.1, -.47, y)), 9.0)
    light = np.where(stem < out, .35, light)
    return np.minimum(out, stem), light


def flake(x, y):
    """A plain six-armed snowflake, about 1 high. < 0 inside."""
    a = np.arctan2(y, x)
    a = np.abs((a + np.pi / 6) % (np.pi / 3) - np.pi / 6)
    r = np.hypot(x, y)
    u, v = r * np.cos(a), r * np.sin(a)
    arm = np.maximum(v - .038, u - .5)
    t = np.clip((u - .27) * .5 + v * .866, 0, .17)
    twig = np.hypot(u - .27 - t * .5, v - t * .866) - .034
    return np.minimum(arm, twig)


def axes(n):
    xm = (np.arange(n) + .5) / n * 3.0
    z = 3.0 - (np.arange(n) + .5) / n * 3.0
    return np.meshgrid(xm, z)


def storage():
    n = 2048
    xm, z = axes(n)
    big, mid = noise(n, 150, 95, 4), noise(n, 62, 40, 9)
    c = np.broadcast_to(PARCH, (n, n, 3))
    c = mix(c, PARCH_LIGHT, ss(.05, .30, big) * .45)                       # the card's faint brushed patches
    c = mix(c, PARCH_DARK, ss(.15, .45, -big) * .14)
    c = mix(c, PARCH_LIGHT, ss(.24, .30, mid) * .22)
    c = mix(c, PARCH_DARK, ss(2.2, 3.0, z) * .38 + ss(.75, .1, z) * .30)     # softer at the ceiling and the floor
    c = skirting(c, z, xm, n, 21)
    save(c, "Storage_Wall", 1024)
    save(drift(c, z, xm), "Storage_Wall_Xmas", 1024)


def night():
    n = 2048
    ppm = n / 3.0
    xm, z = axes(n)
    big = noise(n, 160, 120, 5)
    base = np.broadcast_to(NIGHT, (n, n, 3))
    base = mix(base, NIGHT_LIGHT, ss(-.2, .8, big) * .45)
    base = mix(base, NIGHT_DARK, ss(2.0, 3.0, z) * .60 + ss(.9, .15, z) * .45)
    k, half = 4, int(.12 * ppm)                                            # one stamp, drawn 4 x as fine
    s = (np.arange(2 * half * k) + .5) / k - half
    X, Y = np.meshgrid(s / ppm / .150, -s / ppm / .150)
    fine = lambda m: m.reshape(2 * half, k, 2 * half, k, -1).mean((1, 3))
    d, light = clover(X, Y)
    gold = mix(np.broadcast_to(GOLD_DARK, d.shape + (3,)), GOLD, ss(0, .45, light))
    gold = fine(mix(gold, GOLD_LIGHT, ss(.45, 1, light) * .8))
    leaf, rim = fine(ss(.012, -.012, d))[..., 0], fine(ss(.075, 0, d))[..., 0] * .75    # the rim: a soft dark edge round the gold
    star = fine(ss(.012, -.012, flake(X / .60, Y / .60) * .60))[..., 0] * .80
    for xmas in (False, True):
        c = np.array(base)
        for row in range(9):
            zc, shift = .38 + .30 * row, .125 + (row % 2) * .25
            y0 = int(round((3.0 - zc) * ppm)) - half
            for i in range(6):
                xs = np.arange(int(round((shift + .5 * i) * ppm)) - half, int(round((shift + .5 * i) * ppm)) + half) % n
                ys = np.arange(y0, y0 + 2 * half)
                q = np.ix_(ys, xs)
                if xmas and row % 2:
                    c[q] = mix(c[q], np.broadcast_to(FLAKE, c[q].shape), star)
                else:
                    c[q] = mix(mix(c[q], np.broadcast_to(NIGHT_DARK * .62, c[q].shape), rim), gold, leaf)
        c = skirting(c, z, xm, n, 22)
        save(drift(c, z, xm) if xmas else c, "Bedroom_Wall_Night" + ("_Xmas" if xmas else ""), 1024)


def planks():
    n, N = 2048, 10
    r = np.random.default_rng(12)
    x, y = np.meshgrid(np.arange(n), np.arange(n))
    w = n / N
    board = (x // w).astype(int) % N
    ends = np.zeros((N, 2))
    for i in range(N):                                                     # two joints a board, never beside a neighbour's
        for _ in range(400):
            a = r.uniform(.06, .94); b = (a + r.uniform(.42, .58)) % 1
            prev = np.concatenate([ends[i - 1], ends[0] if i == N - 1 else []]) if i else np.array([])
            if all(min(abs(e - p), 1 - abs(e - p)) > .09 for e in (a, b) for p in prev) and .05 < b < .95:
                break
        ends[i] = sorted((a, b))
    v = y / n
    e0, e1 = ends[board, 0], ends[board, 1]
    piece = np.where((v > e0) & (v <= e1), 1, 0) + board * 2
    tone = r.uniform(-1, 1, 2 * N)[piece]
    shift = r.integers(0, n, 2 * N)[piece]
    g = grain(n, 31)[(y + shift) % n, x]
    c = np.broadcast_to(WOOD, (n, n, 3))
    c = mix(c, WOOD_LIGHT, np.clip(tone, 0, 1) * .55 + np.clip(g, 0, 1) * .30)
    c = mix(c, WOOD_DARK, np.clip(-tone, 0, 1) * .38 + np.clip(-g, 0, 1) * .30)
    dx = np.minimum(x % w, w - x % w) + .5
    wrapd = lambda e: np.minimum(np.abs(v - e), 1 - np.abs(v - e)) * n
    dy = np.minimum(wrapd(e0), wrapd(e1))
    d = np.minimum(dx, dy)
    c = mix(c, WOOD_LIGHT * 1.06, ss(15, 8, d) * .45)                        # a worn light edge, then the joint
    c = mix(c, SEAM, ss(6.0, 2.5, d) * .72)
    save(c, "Bedroom_Planks", 1024)


def timber():
    n = 1024
    g = grain(n, 41, .7)
    t = noise(n, 260, 5, 43) * .6 + noise(n, 420, 13, 44) * .6
    v = (np.arange(n) + .5) / n
    near = np.minimum(v, 1 - v)[:, None]
    turn = ss(.066, .054, near) * np.ones((1, n))                          # the posts' strip: v -0.047..0.047
    f = g * (1 - turn) + t * turn
    c = np.broadcast_to(WOOD * .90, (n, n, 3))
    c = mix(c, WOOD_LIGHT, np.clip(f, 0, 1) * .60)
    c = mix(c, WOOD_DARK, np.clip(-f, 0, 1) * .60)
    edge = np.minimum(near, np.abs(near - .047)) * n                         # the posts' edges, a little worn
    c = mix(c, WOOD_LIGHT * 1.06, ss(5, 1.5, edge) * turn * .55)
    save(c, "Bedroom_Timber", 512)


def door():
    n, N = 1024, 10
    r = np.random.default_rng(7)
    x = np.broadcast_to(np.arange(n), (n, n))
    w = n / N
    tone = r.uniform(-1, 1, N)[(x // w).astype(int) % N]
    g = grain(n, 51, .7)
    c = np.broadcast_to(WOOD * .80, (n, n, 3))
    c = mix(c, WOOD, np.clip(tone, 0, 1) * .5 + np.clip(g, 0, 1) * .45)
    c = mix(c, WOOD_DARK * .85, np.clip(-tone, 0, 1) * .4 + np.clip(-g, 0, 1) * .45)
    d = np.minimum(x % w, w - x % w) + .5
    c = mix(c, WOOD * 1.05, ss(9, 5, d) * .4)
    save(mix(c, SEAM, ss(4, 1.5, d) * .8), "Bedroom_Door", 512)


{"storage": storage, "night": night, "planks": planks, "timber": timber, "door": door}[WHAT]()

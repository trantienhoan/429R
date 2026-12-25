"""Panels, brick, ceiling and floor for the "Royal Salon & Playroom" card (429-Kit-Guide.md, 2026-12-25), painted on the
UVs the living room kit has.
  uv run --python 3.14 --with numpy --with scipy --with pillow python -I paint_living.py <out_dir> wall|ceiling|floor|lamp
wall: 3 x 3 m of wall, 1024 px, u 1 = 3 m, v = height / 3 m. Four panels of 0.75 m, and everything that varies along the
  wall is quiet at the panels' joints, so pieces may meet at any joint. Three pictures, each also for Christmas:
  Livingroom_Wall; Livingroom_Wall_Door (no gold frames over u 0.25-0.75, where the door is: the small door's wall wears it
  as it is, the big door's wall wears only that middle, pulled twice as wide); Livingroom_Wall_Brick (the arms' ends that
  break: plaster torn off the bricks; the wall's middle is u 0.5, its broken sides lie in u 0.46-0.54, so they are brick too).
ceiling: 2 x 2 m, 512 px: one cream field with a gold line. floor: 3 x 3 m, 1024 px: a parquet of 0.75 m squares.
lamp: 64 px: brass, and warm white where the kit's lamp takes its pane (u 0.276, v 0.906).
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

PETROL, PETROL_LIGHT, PETROL_DARK = hx("206C62"), hx("318678"), hx("114A44")    # lighter and greener than the guide's 125357: the rooms are dark and their shade is blue
BRASS, BRASS_LIGHT, BRASS_DARK = hx("E2AC45"), hx("F8D67E"), hx("9A6A22")
PLASTER, PLASTER_LIGHT, PLASTER_DARK = hx("DCC49C"), hx("EBD9B6"), hx("A98B62")
BRICK, BRICK_LIGHT, BRICK_DARK, MORTAR = hx("AE4E38"), hx("C66A4B"), hx("86382B"), hx("C9A888")
CREAM, CREAM_LIGHT, CREAM_DARK = hx("C9B28A"), hx("D8C49E"), hx("A48C66")
OAK, OAK_LIGHT, OAK_DARK, SEAM = hx("8E583F"), hx("A86C4D"), hx("69402E"), hx("3C2016")
SNOW, SNOW_SHADE, FLAKE = hx("E6ECF6"), hx("A9B9D6"), hx("BFD9E8")
P = 0.75                                                                        # one panel (m)


def noise(n, sx, sy, seed):
    """Soft tiling noise, -1..1; sx, sy = blob size in px."""
    k = max(1, min(8, int(min(sx, sy) // 4)))                                      # big blobs are made small and drawn up: fast, and as soft
    r = np.random.default_rng(seed).standard_normal((n // k, n // k))
    v = ndimage.gaussian_filter(r, (sy / k, sx / k), mode="wrap", truncate=3)
    if k > 1:
        i = (np.arange(n) + .5) / k - .5
        a = np.floor(i).astype(int); f = i - a; m = n // k
        v = v[a % m] * (1 - f)[:, None] + v[(a + 1) % m] * f[:, None]
        v = v[:, a % m] * (1 - f) + v[:, (a + 1) % m] * f
    return v / (np.abs(v).max() + 1e-9)


def save(a, name, size):
    a = np.clip(a, 0, 1)
    k = a.shape[0] // size
    a = a.reshape(size, k, size, k, 3).mean((1, 3))
    Image.fromarray((a * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + ".png"), optimize=True)
    print(name, size, "mean", (a.mean((0, 1)) * 255).astype(int))


def axes(n):
    xm = (np.arange(n) + .5) / n * 3.0
    return np.meshgrid(xm, 3.0 - (np.arange(n) + .5) / n * 3.0)


def box(x, z, x0, x1, z0, z1):
    """Distance to a box, < 0 inside."""
    return np.maximum(np.maximum(x0 - x, x - x1), np.maximum(z0 - z, z - z1))


def frame(x, z, x0, x1, z0, z1, r):
    """The card's frame: a box whose corners are bitten out by a quarter circle. < 0 inside."""
    d = box(x, z, x0, x1, z0, z1)
    cx, cz = np.minimum(np.abs(x - x0), np.abs(x - x1)), np.minimum(np.abs(z - z0), np.abs(z - z1))
    return np.maximum(d, r - np.hypot(cx, cz))


def gold_line(c, d, w, soft=.004):
    """A raised brass line, w wide, where |d| is small; lit from above."""
    c = mix(c, c * .62, ss(w * .5 + .020, w * .5, np.abs(d)) * .75)
    g = mix(np.broadcast_to(BRASS_DARK, c.shape), BRASS, ss(w * .5, w * .22, np.abs(d)))
    g = mix(g, BRASS_LIGHT, ss(w * .20, 0, np.abs(d)) * .75)
    return mix(c, g, ss(w * .5 + soft, w * .5 - soft, np.abs(d)))


def gold_band(c, z, z0, z1):
    c = mix(c, c * .55, ss(z0 - .035, z0, z) * (z < z0) + 0 * z)
    t = (z - z0) / (z1 - z0)
    g = mix(np.broadcast_to(BRASS, c.shape), BRASS_LIGHT, ss(.35, .8, t) * .8)
    g = mix(g, BRASS_DARK, ss(.35, .0, t) + ss(.88, 1, t) * .5)
    return mix(c, g, ss(z0 - .003, z0 + .003, z) * ss(z1 + .003, z1 - .003, z))


def stroke(x, y, pts, r0, r1):
    """Distance to a bent stroke (quadratic curve through three points), its half width going r0 -> r1."""
    out = np.full(x.shape, 9.0)
    a, b, c = map(np.array, pts)
    for t in np.linspace(0, 1, 36):
        p = a * (1 - t) ** 2 + 2 * b * t * (1 - t) + c * t ** 2
        out = np.minimum(out, np.hypot(x - p[0], y - p[1]) - (r0 + (r1 - r0) * t))
    return out


def lily(x, y):
    """The card's fleur-de-lis, about 1 high, centred. < 0 inside."""
    ax = np.abs(x)
    petal = np.hypot(ax + .17, (y - .20) * .86) - .30                                  # the tall middle leaf
    petal = np.where(y > -.06, petal, 9.0)
    side = np.minimum(stroke(ax, y, [(.06, -.05), (.20, .30), (.36, .17)], .050, .070), stroke(ax, y, [(.36, .17), (.42, .06), (.31, .02)], .070, .020))
    bar = np.maximum(ax - .20, np.abs(y + .10) - .040)
    foot = np.hypot(ax * 1.9, y + .24) - .15
    foot = np.minimum(np.where(y < -.12, foot, 9.0), stroke(x * 0 + ax, y, [(.05, -.13), (.12, -.27), (.24, -.24)], .045, .020))
    tip = np.maximum(ax * 2.6 + (-.36 - y) - .12, y + .26)
    return np.minimum.reduce([petal, side, bar, foot, tip])


def flake(x, y):
    """A plain six-armed snowflake, about 1 high. < 0 inside."""
    a = np.abs((np.arctan2(y, x) + np.pi / 6) % (np.pi / 3) - np.pi / 6)
    r = np.hypot(x, y)
    u, v = r * np.cos(a), r * np.sin(a)
    t = np.clip((u - .27) * .5 + v * .866, 0, .17)
    return np.minimum(np.maximum(v - .038, u - .5), np.hypot(u - .27 - t * .5, v - t * .866) - .034)


def drift(c, z, xm):
    """Christmas: the snow of the floor lies a little up the wall; the same along every panel, as any two may meet."""
    w = 2 * np.pi / P
    h = .058 + .017 * np.sin(w * xm + .6) + .012 * np.sin(w * 2 * xm + 2.1) + .007 * np.sin(w * 5 * xm)
    s = mix(np.broadcast_to(SNOW_SHADE, c.shape), SNOW, ss(-.03, .012, z - h + .035))
    c = mix(c, c * .72, ss(h + .022, h, z) * (z > h))
    return mix(c, s, ss(h + .004, h - .004, z))


def panels(n, doors):
    """The wall without its crests: a skirting, sunk panels, a gold rail, tall gold frames with the crest, a gold band under the ceiling."""
    xm, z = axes(n)
    px = xm % P
    quiet = ss(0, .16, np.minimum(px, P - px))                                     # nothing uneven at the joints
    plain = (xm > P) & (xm < 3 - P) if doors else np.zeros(xm.shape, bool)
    c = np.broadcast_to(PETROL, (n, n, 3))
    big = noise(n, 150 * n / 2048, 110 * n / 2048, 6) * quiet
    c = mix(c, PETROL_LIGHT, np.clip(big, 0, 1) * .40)
    c = mix(c, PETROL_DARK, np.clip(-big, 0, 1) * .30 + ss(2.3, 3.0, z) * .30 + ss(1.5, .95, z) * (z > .9) * .22)
    # tall frames
    d = np.where(plain, 9.0, frame(px, z, .085, P - .085, 1.14, 2.62, .085))
    c = mix(c, c * .90, ss(.0, -.02, d))
    c = gold_line(c, d, .024)
    # the wood below: sunk panels
    low = mix(np.broadcast_to(PETROL * .93, c.shape), PETROL_DARK, ss(.35, .0, z) * .35)
    e = np.where(plain, 9.0, box(px, z, .085, P - .085, .26, .80))
    inside = mix(np.broadcast_to(PETROL * .84, c.shape), PETROL_DARK, ss(.50, .80, z) * .45)
    low = mix(low, inside, ss(.003, -.003, e))
    top, left = z - .80, .085 - px
    dark, light = np.maximum(ss(-.030, -.006, top), ss(-.026, -.006, left)), np.maximum(ss(-.026, -.008, .26 - z), ss(-.024, -.008, px - (P - .085)))
    low = mix(low, PETROL_DARK * .75, (e < 0) * dark * .85)
    low = mix(low, PETROL_LIGHT * 1.12, (e < 0) * light * (1 - dark) * .80)
    low = mix(low, PETROL_LIGHT, ss(.016, .004, e) * (e >= 0) * .35)
    c = np.where((z < .905)[..., None], low, c)
    # skirting
    b = mix(np.broadcast_to(PETROL * .80, c.shape), PETROL_LIGHT, ss(.142, .155, z))
    b = mix(b, PETROL_DARK * .8, ss(.05, 0, z) * .7)
    c = mix(c, c * .70, ss(.20, .165, z) * (z >= .165))
    c = np.where((z < .165)[..., None], b, c)
    c = gold_band(c, z, .905, .950)
    c = gold_band(c, z, 2.835, 2.872)
    c = mix(c, PETROL_LIGHT, ss(2.90, 2.915, z) * .45)
    return c, xm, z


def crests(c, n, doors, xmas):
    """The gold lilies, at Christmas with a small snowflake above and below: one stamp, four times as fine. All panels are
    alike: the ends of the playroom's walls (u 0-0.103) carry on in whichever panel the arm's wall starts with."""
    c = np.array(c)
    ppm, k = n / 3.0, 4
    half = int(.23 * ppm)
    s = (np.arange(2 * half * k) + .5) / k - half
    X, Y = np.meshgrid(s / ppm, -s / ppm)
    fine = lambda m: m.reshape(2 * half, k, 2 * half, k, -1).mean((1, 3))
    f = lily(X / .38, Y / .38) * .38
    gold = mix(np.broadcast_to(BRASS_DARK, f.shape + (3,)), BRASS, ss(.001, -.008, f))
    gold = fine(mix(gold, BRASS_LIGHT, ss(-.006, -.022, f) * .85))
    on, rim = fine(ss(.0025, -.0025, f))[..., 0], fine(ss(.020, 0, f))[..., 0] * .60
    star = fine(ss(.0025, -.0025, flake(X / .17, Y / .17) * .17))[..., 0] * .88
    for i in range(4):
        if doors and i in (1, 2):
            continue
        at, row = int(round((i + .5) * P * ppm)), int(round((3 - 1.88) * ppm))
        q = np.s_[row - half:row + half, at - half:at + half]
        c[q] = mix(mix(c[q], np.broadcast_to(PETROL_DARK * .8, c[q].shape), rim), gold, on)
        for z in (2.34, 1.42) if xmas else ():
            row = int(round((3 - z) * ppm))
            q = np.s_[row - half:row + half, at - half:at + half]
            c[q] = mix(c[q], np.broadcast_to(FLAKE, c[q].shape), star)
    return c


def broken(c, xm, z, n):
    """The arms' ends (the card's fourth opening): plaster and panels torn off the bricks."""
    wob = noise(n, 26 * n / 2048, 26 * n / 2048, 17) * .10 + noise(n, 75 * n / 2048, 75 * n / 2048, 18) * .11
    hole = np.maximum(np.abs(xm - 1.5) - (.50 - .10 * ss(1.4, 2.5, z) - .05 * ss(.7, .1, z)), z - 2.42) + wob
    for deep in (.020, .071):                                                     # one hole: no stray spots in the plaster or on the wall
        parts, count = ndimage.label(hole < deep)
        big = np.argmax(np.bincount(parts.ravel())[1:]) + 1
        hole = np.where((parts > 0) & (parts != big), deep + .03, hole)
        hole = np.where((hole >= deep) & ndimage.binary_fill_holes(hole < deep), deep - .002, hole)
    # bricks, 0.30 x 0.125 m, each its own tone
    bw, bh = .30, .125
    row = np.floor(z / bh).astype(int)
    bx = xm / bw + (row % 2) * .5
    col = np.floor(bx).astype(int)
    r = np.random.default_rng(5)
    tone = r.uniform(-1, 1, (64, 64))[row % 64, col % 64]
    fx, fz = (bx - col) * bw, z - row * bh
    e = np.minimum(np.minimum(fx, bw - fx), np.minimum(fz, bh - fz))
    round_ = np.hypot(np.maximum(.030 - np.minimum(fx, bw - fx), 0), np.maximum(.030 - np.minimum(fz, bh - fz), 0))
    e = np.where(round_ > 0, .030 - round_, np.minimum(e, .030 + e * 0 + .02))
    b = np.broadcast_to(BRICK, c.shape)
    b = mix(b, BRICK_LIGHT, np.clip(tone, 0, 1) * .60)
    b = mix(b, BRICK_DARK, np.clip(-tone, 0, 1) * .60)
    b = mix(b, BRICK_LIGHT * 1.10, ss(bh * .72, bh * .90, fz) * .55)
    b = mix(b, BRICK_DARK * .85, ss(bh * .30, bh * .10, fz) * .60)
    b = mix(np.broadcast_to(MORTAR * .62, c.shape), b, ss(.006, .013, e))
    b = mix(b, b * .45, ss(-.10, .0, hole) * .75)                                  # the shade under the torn edge
    # the plaster's edge
    p = mix(np.broadcast_to(PLASTER, c.shape), PLASTER_LIGHT, ss(.030, .055, hole + noise(n, 14 * n / 2048, 14 * n / 2048, 19) * .02) * .7)
    p = mix(p, PLASTER_DARK, ss(.014, .0, hole) * .75)
    c = mix(c, c * .60, ss(.105, .070, hole) * .7)
    c = mix(c, p, ss(.074, .068, hole))
    return mix(c, b, ss(.003, -.003, hole))


def wall():
    n = 2048
    for doors in (False, True):
        bare, xm, z = panels(n, doors)
        for xmas in (False, True):
            c = crests(bare, n, doors, xmas)
            out = [(c, "Livingroom_Wall_Door")] if doors else [(c, "Livingroom_Wall"), (broken(c, xm, z, n), "Livingroom_Wall_Brick")]
            for a, name in out:
                save(drift(a, z, xm) if xmas else a, name + ("_Xmas" if xmas else ""), 1024)


def ceiling():
    n = 1024
    u = (np.arange(n) + .5) / n * 2.0
    x, y = np.meshgrid(u, u)
    c = np.broadcast_to(CREAM, (n, n, 3))
    big = noise(n, 90, 90, 3)
    c = mix(c, CREAM_LIGHT, np.clip(big, 0, 1) * .4)
    c = mix(c, CREAM_DARK, np.clip(-big, 0, 1) * .22)
    d = frame(x, y, .20, 1.80, .20, 1.80, .16)
    c = mix(c, CREAM_LIGHT, ss(0, -.05, d) * .35)
    c = gold_line(c, d, .032)
    e = np.minimum(np.minimum(x, 2 - x), np.minimum(y, 2 - y))                    # the fields' joints
    c = mix(c, CREAM_LIGHT, ss(.034, .020, e) * .5)
    c = mix(c, CREAM_DARK * .72, ss(.014, .004, e) * .85)
    save(c, "Livingroom_Ceiling", 512)


def floor():
    n = 2048
    q, m = n // 4, 3                                                               # squares of 0.75 m, three boards each, turned in turn
    y, x = np.mgrid[0:n, 0:n]
    i, j = x // q, y // q
    turn = (i + j) % 2 == 1
    along, over = np.where(turn, x % q, y % q), np.where(turn, y % q, x % q)
    w = q / m
    k = np.minimum((over // w).astype(int), m - 1)
    r = np.random.default_rng(8)
    tone = r.uniform(-1, 1, (4, 4, m))[j, i, k]
    lines_v = noise(n, 6, 170, 61) * .6 + noise(n, 16, 260, 62) * .5
    lines_h = noise(n, 170, 6, 63) * .6 + noise(n, 260, 16, 64) * .5
    g = np.where(turn, lines_h, lines_v)
    c = np.broadcast_to(OAK, (n, n, 3))
    c = mix(c, OAK_LIGHT, np.clip(tone, 0, 1) * .55 + np.clip(g, 0, 1) * .30)
    c = mix(c, OAK_DARK, np.clip(-tone, 0, 1) * .45 + np.clip(-g, 0, 1) * .30)
    d = np.minimum(np.minimum(over - k * w, (k + 1) * w - over), np.minimum(along, q - along)) + .5
    c = mix(c, OAK_LIGHT * 1.08, ss(15, 8, d) * .45)
    c = mix(c, SEAM, ss(6, 2.5, d) * .72)
    save(c, "Livingroom_Parquet", 1024)


def lamp():
    n = 64
    v, u = 1 - (np.arange(n) + .5) / n, (np.arange(n) + .5) / n
    U, V = np.meshgrid(u, v)
    c = np.broadcast_to(BRASS * .72, (n, n, 3))
    c = np.where((V > .6)[..., None], hx("FFF1CF"), c)
    save(c, "Livingroom_Lamp", 64)


{"wall": wall, "ceiling": ceiling, "floor": floor, "lamp": lamp}[WHAT]()

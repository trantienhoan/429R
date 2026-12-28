"""The bugs' skull mark (2026-12-28), drawn from shapes: a broad dome with one chipped side, two big round eye holes, a clover
nose (the game's own three-leaf clover) and three short square teeth, the jaw wider than the teeth.
draw(u, v) takes the place on the mark: u to the right, v up (towards the spider's head), 1 = half the skull's width.
pair=True is the cockroach's: its two wing lids share one half of the picture, so both halves are alike and the chip sits in the middle, where the lids part.
Used by paint.py (the bugs' textures) and preview.py (the flat picture)."""
import numpy as np


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0); return t * t * (3 - 2 * t)


# ---- distances to simple shapes: below 0 = inside
def ellipse(u, v, cu, cv, ru, rv, turn=0.0):
    c, s = np.cos(turn), np.sin(turn); a, b = (u - cu) * c + (v - cv) * s, -(u - cu) * s + (v - cv) * c
    k = np.hypot(a / ru, b / rv); g = np.hypot(a / ru ** 2, b / rv ** 2); return np.where(g > 1e-6, k * (k - 1) / np.maximum(g, 1e-6), -min(ru, rv))


def box(u, v, cu, cv, hu, hv, r=0.0, turn=0.0):
    c, s = np.cos(turn), np.sin(turn); a, b = np.abs((u - cu) * c + (v - cv) * s) - hu + r, np.abs(-(u - cu) * s + (v - cv) * c) - hv + r
    return np.hypot(np.maximum(a, 0), np.maximum(b, 0)) + np.minimum(np.maximum(a, b), 0) - r


def polygon(u, v, pts):
    d = np.full(u.shape, 1e9); inside = np.zeros(u.shape, bool); n = len(pts)
    for i in range(n):
        (ax, ay), (bx, by) = pts[i], pts[(i + 1) % n]; ex, ey = bx - ax, by - ay; wx, wy = u - ax, v - ay
        t = np.clip((wx * ex + wy * ey) / (ex * ex + ey * ey), 0, 1); d = np.minimum(d, np.hypot(wx - ex * t, wy - ey * t))
        cross = ((ay > v) != (by > v)) & (u < (bx - ax) * (v - ay) / ((by - ay) if by != ay else 1e-9) + ax); inside ^= cross
    return np.where(inside, -d, d)


def line(u, v, pts, w0, w1):
    """A stroke that gets thinner from its first point to its last."""
    d = np.full(u.shape, 1e9); n = len(pts) - 1
    for i in range(n):
        (ax, ay), (bx, by) = pts[i], pts[i + 1]; ex, ey = bx - ax, by - ay; t = np.clip(((u - ax) * ex + (v - ay) * ey) / (ex * ex + ey * ey), 0, 1)
        d = np.minimum(d, np.hypot(u - ax - ex * t, v - ay - ey * t) - (w0 + (w1 - w0) * (i + t) / n))
    return d


def join(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)


def clover(u, v, cu, cv, s):
    """Three heart-shaped leaves and a short bent stem, as on the Knight's shield."""
    d = np.full(u.shape, 1e9)
    for a in (90, 210, 330):
        a = np.radians(a); du, dv = np.cos(a), np.sin(a)
        for side in (-1, 1): d = np.minimum(d, np.hypot(u - cu - (du * .60 - dv * .27 * side) * s, v - cv - (dv * .60 + du * .27 * side) * s) - .36 * s)
        d = np.minimum(d, polygon(u, v, [(cu, cv), (cu + (du * .55 - dv * .55) * s, cv + (dv * .55 + du * .55) * s), (cu + (du * .55 + dv * .55) * s, cv + (dv * .55 - du * .55) * s)]))
    return np.minimum(d, line(u, v, [(cu, cv), (cu + .05 * s, cv - .62 * s), (cu + .22 * s, cv - 1.12 * s)], .11 * s, .13 * s))


EYES = ((-.44, .03, .365), (.435, .065, .335))                                                # where, how big: his right one is a little larger
CHIP = [(.62, 1.4), (.50, .93), (.60, .80), (.55, .66), (.73, .60), (.78, .45), (1.05, .50), (1.5, .6), (1.4, 1.4)]
SPLIT = [(-.5, 1.4), (-.17, 1.02), (-.12, .84), (-.155, .75), (-.05, .60), (0, .47), (.2, .47), (.2, 1.4)]          # the pair's chip (its left half)
CRACK = [(.60, .69), (.42, .60), (.45, .49), (.29, .43)]
TEETH = ((-.27, -.90, .112, .125, .05), (.0, -.915, .115, .14, -.02), (.27, -.895, .112, .12, -.08))


def draw(u, v, pair=False):
    """Distances: skull, eyes, nose, marks (crack, tooth gaps, grin)."""
    if pair: u = -np.abs(u)
    dome = ellipse(u, v, 0, .16, 1.0, .80); jaw = box(u, v, 0, -.50, .72, .31, .20); cheeks = np.minimum(ellipse(u, v, -.60, -.34, .30, .24), ellipse(u, v, .60, -.34, .30, .24))
    head = join(join(dome, jaw, .16), cheeks, .10); teeth = np.full(np.shape(u), 1e9)
    for cu, cv, hu, hv, turn in TEETH: teeth = np.minimum(teeth, box(u, v, cu, cv, hu, hv, .025, turn))
    skull = np.maximum(np.minimum(head, teeth), -polygon(u, v, SPLIT if pair else CHIP))
    # The eyes: round, and his cheeks push up into them from below, one more than the other. That is the grin.
    left, right = (ellipse(u, v, x, y, r, r) for x, y, r in EYES)
    eyes = np.minimum(np.maximum(left, -ellipse(u, v, -.60, -.55, .40, .36, .35)), np.maximum(right, -ellipse(u, v, .60, -.45, .42, .36, -.35)))
    nose = clover(u, v, 0, -.335, .178)
    crack = line(u, v, CRACK, .030, .008) if not pair else line(u, v, [(-.13, .79), (-.25, .70), (-.23, .60), (-.36, .52)], .026, .008)
    grin = np.minimum(line(u, v, [(-.41, -.79), (-.52, -.755), (-.60, -.68), (-.635, -.58)], .026, .010), line(u, v, [(.41, -.79), (.53, -.755), (.635, -.665), (.69, -.53), (.70, -.38)], .030, .010))
    root = np.minimum(np.minimum(line(u, v, [(-.1325, -.84), (-.13, -.70)], .024, .008), line(u, v, [(.1325, -.84), (.13, -.70)], .024, .008)), 9)
    return skull, eyes, nose, np.minimum(np.minimum(crack, grin), root)


def paint(u, v, rgb, soft, look, grain, pair=False):
    """Lays the mark over rgb (0..1). soft = half an edge in units, look = colours, grain = 0..1 noise. A look's colours may also be a colour for every place. Returns the picture and a height map (0..1)."""
    skull, eyes, nose, marks = draw(u, v, pair); cover = lambda d, s=soft: 1 - smooth(-s, s, d); wide = look.get('line', .035); over = lambda a, b, t: a + (np.asarray(b) - a) * t[..., None]
    light, mid, deep, hole, hole2, edge = (np.asarray(look[k], float) / 255 for k in ('light', 'mid', 'deep', 'hole', 'hole2', 'edge'))
    out = over(rgb, edge, .85 * cover(skull - wide, .030))                                     # a dark line round it: it has to read on orange and on snow too
    r = np.clip(1 - np.hypot((u + .10) / 1.15, (v - .45) / 1.25), 0, 1); bone = mid + (light - mid) * smooth(.05, .75, r)[..., None]
    bone = over(bone, deep, .75 * smooth(-.20, 0, skull)); bone = over(bone, deep, .55 * (1 - smooth(0, .13, eyes))); gum = np.exp(-((v + .80) / .055) ** 2) * smooth(.46, .36, np.abs(u)); bone = over(bone, deep, .55 * gum); bone = over(bone, light, .55 * smooth(-.84, -.93, v)); bone = over(bone, deep, .35 * (1 - smooth(0, .08, nose)))
    bone = bone * (1 + (grain - .5) * look.get('grain', .16))[..., None]
    out = over(out, bone, cover(skull)); inside = cover(skull)
    dark = hole + (hole2 - hole) * smooth(.30, -.30, v - .02)[..., None]; out = over(out, dark, cover(eyes) * inside); out = over(out, hole, cover(nose) * inside); out = over(out, hole, .92 * cover(marks) * inside)
    height = (smooth(.0, -.045, skull)) * (1 - .9 * (1 - smooth(-.035, .01, eyes))) * (1 - .8 * (1 - smooth(-.02, .01, nose))) * (1 - .6 * (1 - smooth(-.012, .012, marks)))
    return np.clip(out, 0, 1), height


LOOKS = {'brown': dict(light=(250, 219, 163), mid=(236, 192, 128), deep=(178, 118, 62), hole=(28, 13, 7), hole2=(74, 36, 17), edge=(24, 11, 6)),
         'white': dict(light=(58, 57, 60), mid=(43, 42, 44), deep=(24, 23, 25), hole=(236, 230, 218), hole2=(196, 186, 172), edge=(150, 142, 132), grain=.22),
         'grey': dict(light=(250, 250, 250), mid=(226, 226, 226), deep=(150, 150, 150), hole=(12, 12, 12), hole2=(34, 34, 34), edge=(10, 10, 10), line=.060, grain=.06),
         'red': dict(light=(226, 34, 32), mid=(212, 30, 29), deep=(160, 20, 24), hole=(22, 12, 20), hole2=(48, 30, 42), edge=(16, 8, 14), grain=.06)}

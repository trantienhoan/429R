# Snowball bugs (Christmas, user pick 2026-12-08 "Snowball bug", paint only). Shared by snow_spider.py, snow_roach.py,
# snow_bee.py (exec'd after uvpaint.py). Two looks per bug, on the bugs' own UVs:
#   "snow"  (normal bugs)              -> packed-snow shell: blue-grey grooves, soft lumps, crystal specks, an icy lower
#                                         part with icicles hanging from a wavy rim
#   "green" (small, fat and boss bugs) -> holly-green shell (user rule: they stay green) with a snow cap and icicles
# Both: candy-cane legs, ice fangs, coal sockets round the glowing eyes (eye colours kept).
# Every pattern comes from the texel's 3D position and is mirror-symmetric (|x|), because the halves and the 3 model
# variants share texels.
import math
import numpy as np


def C(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)


def L(a, b, k): return a + (b - a) * np.asarray(k, np.float32)[..., None]
def S(e0, e1, x): k = np.clip((x - e0) / (e1 - e0), 0, 1); return k * k * (3 - 2 * k)
def mirror(P): return np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1)
def frac(x): return x - np.floor(x)
def hash1(k, seed): return frac(np.sin(k * 12.9898 + seed * 78.233) * 43758.5453)


SNOW_HI, SNOW_MID, SNOW_LO = C("#FBFDFF"), C("#E4EDF7"), C("#BCCDE2")
SNOW_GROOVE, SNOW_DEEP = C("#8FA6C4"), C("#7189AB")
PACKED = C("#B7CDE6")                       # the icy lower part of an all-snow shell
ICE_HI, ICE, ICE_TIP = C("#EEF9FF"), C("#B3D6F0"), C("#6FA6D6")
SPECK, SPARK = C("#A8C2E2"), C("#FFFFFF")
GREEN_LO, GREEN_MID, GREEN_HI, GREEN_GROOVE = C("#164723"), C("#226B36"), C("#3A8F4C"), C("#0D2E17")
RED, RED_DK, CANE_WHITE = C("#CC1F2B"), C("#8C1220"), C("#F7F3EC")
CLAW = C("#4A0C14")
COAL, COAL2 = C("#2A2A33"), C("#16161C")
HOLLY, HOLLY_HI, HOLLY_DK = C("#1E6A31"), C("#3E9C4E"), C("#0F3A1A")
BERRY, BERRY_HI, BERRY_DK = C("#D2202C"), C("#FF8080"), C("#7E0F18")
TWIG = C("#5B3B22")


def icicles(arc, below, spacing, wmax, lmin, lmax, seed=7, skip=0.2):
    """Icicles hanging from a rim: arc = distance along the rim (m, >= 0, mirror-symmetric), below = distance under the
    rim (m, > 0 below). Returns (inside mask, f = 0 at the rim .. 1 at the tip, s = -1..1 across)."""
    k = np.floor(arc / spacing)
    x = arc - (k + 0.5) * spacing
    h1, h2 = hash1(k, seed), hash1(k + 31.0, seed + 3)
    length = lmin + (lmax - lmin) * h1 ** 0.8
    x = x + (h2 - 0.5) * spacing * 0.35                       # not quite evenly spaced
    f = below / length
    half = wmax * 0.5 * np.clip(1 - f, 0, 1) ** 0.75
    inside = (h2 > skip) & (below >= 0) & (f < 1) & (np.abs(x) < half)
    s = np.clip(x / np.maximum(half, 1e-6), -1, 1)
    return inside, np.clip(f, 0, 1), s


def ice_colour(f, s):
    base = L(ICE_HI, ICE, S(0.0, 0.7, f))
    base = L(base, ICE_TIP, S(0.6, 1.0, f) * 0.8)
    base = L(base, SPARK, S(0.45, 0.15, np.abs(s + 0.45)) * 0.75)          # a highlight streak down one side
    base = L(base, ICE_TIP, S(0.7, 1.0, np.abs(s)) * 0.35)                # darker edges
    return base


def snow_surface(P, up, groove):
    """Packed snow: colour and height. up = 0 (underside) .. 1 (top); groove = 0..1 (the old pumpkin grooves)."""
    Pm = mirror(P)
    lump = 0.65 * vnoise(Pm, 26) + 0.35 * vnoise(Pm + 5.3, 64)
    grain = vnoise(Pm, 380) - 0.5
    base = L(SNOW_LO, SNOW_MID, S(0.0, 0.55, up))
    base = L(base, SNOW_HI, S(0.45, 0.95, up))
    base *= (1 + 0.08 * (lump - 0.5) + 0.025 * grain)[:, None]
    gw = groove * (0.62 - 0.32 * S(0.7, 1.0, up))                          # snow fills the grooves near the top
    base = L(base, SNOW_GROOVE, gw)
    base = L(base, SNOW_DEEP, groove ** 3 * 0.25)
    speck = S(0.86, 0.93, vnoise(Pm + 3.1, 520)) * (1 - 0.6 * S(0.8, 1.0, up))
    base = L(base, SPECK, speck * 0.5)
    spark = S(0.90, 0.96, vnoise(Pm + 7.7, 610))
    base = L(base, SPARK, spark * 0.9)
    hgt = -0.5 * gw + 0.55 * (lump - 0.5) + 0.05 * grain
    return np.clip(base, 0, 1), hgt


def green_surface(P, up, groove):
    Pm = mirror(P)
    grain = (vnoise(Pm, 180) - 0.5) * 1.2 + (vnoise(Pm, 520) - 0.5) * 0.8
    base = L(GREEN_LO, GREEN_MID, S(0.0, 0.6, up))
    base = L(base, GREEN_HI, S(0.55, 1.0, up) * 0.6)
    base = L(base, GREEN_GROOVE, groove * 0.75)
    base *= (1 + 0.035 * grain)[:, None]
    return np.clip(base, 0, 1), -groove * 0.9


def shell(P, up, groove, look, below, arc, ice=(0.030, 0.014, 0.022, 0.065)):
    """A whole shell: look 'snow' (snow over an icy lower part) or 'green' (green under a snow cap). below / arc: the
    rim (m). ice = (spacing, width, shortest, longest) of the icicles. Returns colour, height."""
    snow, sh = snow_surface(P, up, groove)
    above = S(0.002, -0.002, below)                                        # 1 above the rim
    if look == "snow":
        lower = L(snow, PACKED, 0.7) * (1 + 0.03 * (vnoise(mirror(P), 90) - 0.5))[:, None]
        base = L(lower, snow, above)
        hgt = sh * (0.4 + 0.6 * above)
    else:
        green, gh = green_surface(P, up, groove)
        base = L(green, snow, above)
        hgt = gh * (1 - above) + sh * above + 0.25 * above
    lip = S(-0.010, -0.002, below) * S(0.004, -0.001, below)              # a rounded snow lip on the rim
    base = L(base, SNOW_HI, lip * 0.6)
    hgt = hgt + lip * 0.35
    shade = S(0.0, 0.004, below) * S(0.016, 0.004, below)                  # its soft shadow right under it
    base = base * (1 - 0.22 * shade)[:, None]
    inside, f, s = icicles(arc, below, *ice)
    base = np.where(inside[:, None], ice_colour(f, s), base)
    hgt = np.where(inside, 0.55 * (1 - s ** 2) * (1 - 0.4 * f) + 0.2, hgt)
    return np.clip(base, 0, 1), hgt, int(inside.sum())


def candy_cane(P, A, B, names, pitch=0.030, first_tag="_Up_01", last_tags=("_Up_04",)):
    """Red and white spiral stripes along each limb bone (A, B = per-texel bone head/tail), a darker band at the joints,
    a dark red claw on the last segment. Returns colour, height, t, r."""
    AB = B - A
    ln = np.linalg.norm(AB, axis=1) + 1e-9
    a = AB / ln[:, None]
    t_raw = np.einsum('ij,ij->i', P - A, AB) / (ln ** 2)
    t = np.clip(t_raw, 0, 1)
    R = P - (A + t[:, None] * AB)
    r = np.linalg.norm(R, axis=1)
    ref = np.where((np.abs(a[:, 2]) > 0.95)[:, None], np.array([1, 0, 0], np.float32), np.array([0, 0, 1], np.float32))
    u = np.cross(ref, a); u /= np.linalg.norm(u, axis=1, keepdims=True) + 1e-9
    v = np.cross(a, u)
    ang = np.arctan2(np.einsum('ij,ij->i', R, v), np.einsum('ij,ij->i', R, u))
    s = t_raw * ln / pitch + ang / (2 * math.pi)        # unclipped: mesh past the bone's ends keeps the spiral
    stripe = 0.5 + 0.5 * np.cos(2 * math.pi * s)
    red = S(0.38, 0.62, stripe)
    base = L(CANE_WHITE, RED, red)
    base *= (1 - 0.10 * (S(0.12, 0.0, t) + S(0.9, 1.0, t)))[:, None]      # joints a touch darker
    last = np.zeros(len(P), bool)
    for tag in last_tags:
        last |= np.char.find(names, tag) >= 0
    base = L(base, RED_DK, last * S(0.62, 0.85, t))
    base = L(base, CLAW, last * S(0.88, 1.0, t))
    hgt = 0.12 * red
    return np.clip(base, 0, 1), hgt, t, r


def ice_fang(f):
    """f = 0 at the root .. 1 at the tip."""
    return L(L(SNOW_HI, ICE, S(0.2, 0.7, f)), ICE_TIP, S(0.7, 1.0, f))


def frost_cap(P, up, look, at=0.72):
    """Heads: snow (look snow) or green with a frosty snow top (look green)."""
    snow, sh = snow_surface(P, up, np.zeros(len(P), np.float32))
    if look == "snow":
        return snow, sh * 0.6
    green, gh = green_surface(P, up, np.zeros(len(P), np.float32))
    edge = at + 0.05 * (vnoise(mirror(P), 60) - 0.5)
    k = S(edge - 0.03, edge + 0.03, up)
    return L(green, snow, k), gh * (1 - k) + sh * 0.6 * k + 0.2 * k


def holly(Q, scale):
    """A holly sprig seen from above: Q = (n, 2) top-view coords (x right, y back) round the stem, scale = body radius.
    Two leaves to the front-left/right, one to the back, three red berries. Returns colour (n,3), alpha, height."""
    n = len(Q)
    col = np.zeros((n, 3), np.float32)
    alpha = np.zeros(n, np.float32)
    hgt = np.zeros(n, np.float32)
    ln, wd = 0.50 * scale, 0.19 * scale
    for ang in (math.radians(-50), math.radians(50), math.radians(180)):
        d = np.array([math.sin(ang), -math.cos(ang)], np.float32)         # 0 deg = to the front (-y)
        nrm = np.array([-d[1], d[0]], np.float32)
        al = (Q @ d) - 0.04 * scale
        ac = Q @ nrm
        tt = al / ln
        spikes = np.abs(np.sin(tt * math.pi * 3.0))
        w = wd * np.clip(np.sin(np.clip(tt, 0, 1) * math.pi), 0, 1) ** 0.7 * (1 - 0.30 * spikes)
        ins = (tt > 0) & (tt < 1) & (np.abs(ac) < w)
        e = np.abs(ac) / np.maximum(w, 1e-6)
        leaf = L(HOLLY_HI, HOLLY, S(0.0, 0.8, e))
        leaf = L(leaf, HOLLY_DK, S(0.75, 1.0, e) * 0.7)
        leaf = L(leaf, HOLLY_HI * 1.15, S(0.10, 0.0, np.abs(ac) / (0.08 * scale + 1e-6)) * 0.6)   # the midrib
        col = np.where(ins[:, None], leaf, col)
        alpha = np.maximum(alpha, ins.astype(np.float32))
        hgt = np.where(ins, 0.35 + 0.15 * (1 - e), hgt)
    br = 0.09 * scale
    for cx, cy in ((0.0, -0.06 * scale), (0.078 * scale, 0.042 * scale), (-0.078 * scale, 0.042 * scale)):
        q = (Q - np.array([cx, cy], np.float32)) / br
        dd = np.linalg.norm(q, axis=1)
        ins = dd < 1
        b = L(BERRY, BERRY_DK, S(0.4, 1.0, dd))
        hi = np.linalg.norm(q - np.array([-0.35, -0.35], np.float32), axis=1)
        b = L(b, BERRY_HI, S(0.35, 0.1, hi))
        col = np.where(ins[:, None], b, col)
        alpha = np.maximum(alpha, ins.astype(np.float32))
        hgt = np.where(ins, 0.6 * np.sqrt(np.clip(1 - dd ** 2, 0, 1)) + 0.4, hgt)
    return col, alpha, hgt


def finish_and_write(lay, W, H, looks, out_dir, prefix, log):
    """looks = {look: (col (H,W,4), height (H,W))}. Writes <prefix>_Color_Xmas.png / _Green_Color_Xmas.png and the
    matching normal maps (backups of anything overwritten)."""
    painted = lay.mask
    k = np.ones(5, np.float32) / 5
    os.makedirs(out_dir, exist_ok=True)
    for look, (col, height) in looks.items():
        col = col.copy()
        col[painted, 3] = 1.0
        col_out = dilate(col, painted, 8)
        hpad = dilate(np.concatenate([height[..., None]] * 3 + [np.ones((H, W, 1), np.float32)], 2), painted, 10)[..., 0]
        hs = np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), 0, hpad)
        hs = np.apply_along_axis(lambda v: np.convolve(v, k, 'same'), 1, hs)
        nrm = height_to_normal(hs, np.ones_like(painted), strength=18.0)
        nrm4 = np.concatenate([nrm, np.ones((H, W, 1), np.float32)], 2)
        tag = "" if look == "snow" else "_Green"
        for name, arr, noncolor in ((f"{prefix}{tag}_Color_Xmas", col_out, False), (f"{prefix}{tag}_Normal_Xmas", nrm4, True)):
            im = new_image(name, W, H, non_color=noncolor)
            path = os.path.join(out_dir, name + ".png")
            if os.path.exists(path) and not path.startswith(JOB.replace("\\", "/")) and not path.startswith(JOB):
                log("backup:", backup(path))
            write_image(im, np.clip(arr, 0, 1), path)
            log("wrote", path)

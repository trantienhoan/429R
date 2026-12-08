# Christmas copies of the house rooms' and the rooftop's textures (Christmas step 5). Never writes the Halloween files.
#   the bedroom wallpaper (Bedroom_Kit_Base)       -> deep red with a gold damask; the drips, moss and dirt gone
#   the living room wallpaper (Livingroom_Kit_Base) -> green and deep red stripes, gold pins and diamonds; drips gone
# The wallpapers are regular patterns: each one's horizontal repeat finds the stains (whatever breaks the repeat) and
# fills them from the clean repeats beside them. The wood (trim, wainscot) stays.
#   the rooftop floor (Rooftop_Cursed_Mat)  -> one clean snow layer: no grout lines, no cracks (user 2026-12-08); the
#                                              leaves gone, the craters snowed over; its own soft normal map too
#   the rooftop pit floor (Rooftop_Pit_...) -> the same snow; a dusting on the pit's dirt; its purple glow frost blue
#   the rooftop walls (Rooftop_Wall_Mat)    -> frosted, cooler plaster with rime; the moss gone (the walls' UVs
#                                              repeat up the walls: nothing can sit at the texture's bottom)
#   the rooftop lid (Rock_Floor_Lid_Mat)    -> the carved pumpkin is a snowball: red coal eyes (they glow red like the
#                                              rooftop giants'), a carrot nose, a coal grin; frosty roots glowing blue
#   the bedroom base's bunting (Bedroom_Bunting_Halloween) -> red, white and green flags (were orange, black, purple)
#   the house rooms' floors (BR_/LR_Kit_Floor_3m)  -> a new seamless snow texture and its normal map (user 2026-12-08:
#                                              "fill all the floor with snow, even inside room"); its own material,
#                                              only on the floor tiles (Wood_Floor_Mat 1 is on broken doors too)
#   uv run --python 3.12 --no-project --with pillow --with numpy --with scipy python -I xmas_rooms.py [--preview]
#       [--only bedroom,livingroom,floor,pit,wall,lid,bunting,roomfloor]
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage as nd

REPO = next(p for p in ("K:/Repository/429R/", "C:/Github_Repository/429R/") if os.path.isdir(p))   # K: PC, 2nd PC
SRC = REPO + "Assets/M_Textures/"
OUT = REPO + "Assets/Themes/Christmas/Textures/Rooms/"
PREVIEW = REPO + "Exports/Xmas/Pictures/rooms/"


# ------------------------------------------------------------------------------------------------ helpers
def load(path):
    return np.asarray(Image.open(path).convert("RGB")).astype(np.float64) / 255.0


def save(a, path):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(path)


def lum(a):
    return a @ np.array([0.299, 0.587, 0.114])


def hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1)
    d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rm = m & (mx == r)
    gm = m & (mx == g) & ~rm
    bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    return h * 60.0, np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0), mx


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def x_period(a, y0, y1, lo=24, hi=1024):
    """The horizontal repeat of a wallpaper band. The strong autocorrelation peaks are candidates; a stripe pair of
    170.67 px only lines up exactly every 3 pairs, so each candidate is tested by how many texels its shift misses,
    and the shortest one that lines up as well as the best wins (a short repeat gives more copies to fill from)."""
    L = lum(a[y0:y1])
    z = L - L.mean(1, keepdims=True)
    F = np.fft.rfft(z, axis=1)
    ac = np.fft.irfft(F * np.conj(F), n=z.shape[1], axis=1).mean(0)
    ac /= ac[0]
    peaks = [(dx, ac[dx]) for dx in range(lo, hi + 1) if ac[dx] > ac[dx - 1] and ac[dx] >= ac[dx + 1]]
    best = max(v for _, v in peaks)
    cands = sorted(dx for dx, v in peaks if v >= 0.9 * best)[:8]
    band = a[y0:y1]
    miss = {dx: float((np.abs(band - np.roll(band, -dx, axis=1)).max(-1) > 0.05).mean()) for dx in cands}
    m = min(miss.values())
    return min(dx for dx in cands if miss[dx] <= 1.3 * m + 0.002)


def blur3(a, sigma):
    """A colour blur; the wallpapers tile sideways, so it wraps across the left and right edges."""
    return np.stack([nd.gaussian_filter(a[..., c], sigma, mode=("reflect", "wrap")) for c in range(3)], -1)


def repeat_diff(x, p):
    """How far each texel is from the same texel in the repeats beside it (their median)."""
    S = np.stack([np.roll(x, -k * p, axis=1) for k in (1, -1, 2, -2)], 0)
    return np.abs(x - np.median(S, 0)).max(-1)


def specks_off(sel, min_area):
    """Drops the tiny specks (paper grain) from a mask; stains are bigger."""
    lab, n = nd.label(sel)
    if n == 0:
        return sel
    sizes = nd.sum(sel, lab, np.arange(1, n + 1))
    return np.isin(lab, np.nonzero(sizes >= min_area)[0] + 1)


def blur_fill(img, hole, sigma=4.0):
    """The colours around a hole, widened until every hole texel is reached."""
    known = (~hole).astype(float)
    out = img.copy()
    todo = hole.copy()
    s = sigma
    while todo.any() and s < 300:
        w = nd.gaussian_filter(known, s)
        v = np.stack([nd.gaussian_filter(img[..., c] * known, s) for c in range(3)], -1) / np.maximum(w, 1e-6)[..., None]
        reach = todo & (w > 0.02)
        out[reach] = v[reach]
        todo &= ~reach
        s *= 1.7
    return out


def unstain(a, y0, y1, p, bp, strong, extra=None, weak=None, grow=3, halo=6, min_area=40, shifts=(1, -1, 2, -2, 3, -3)):
    """Fills whatever breaks the wallpaper's repeat (stains, drips, moss) from the clean repeats beside it, then
    matches the fill to the local light (a soft correction from the texels a little way out). A stain is a shape the
    repeats don't have (Bp: the band-passed picture, so the paper's broad painted shading, which differs between
    repeats, is left alone), a colour far from theirs (Strong), or Extra (a mask the caller knows is dirt). A stain's
    soft edge (Halo texels around it) is blended in by how far it is from the repeats. Weak (a fraction): a stain also
    takes the fainter texels joined to it (a drip's faded tail), like a two-level edge finder. Rows y0..y1 only.
    Returns the cleaned image and the holes."""
    band = a[y0:y1]
    dfull = repeat_diff(band, p)
    dbp = repeat_diff(blur3(band, 1.0) - blur3(band, 30), p)
    sel = (dbp > bp) | (dfull > strong)
    if extra is not None:
        sel |= extra[y0:y1]
    sel = specks_off(sel, min_area)
    if weak:
        lab, _ = nd.label(sel | (dbp > bp * weak) | (dfull > strong * weak))
        ids = np.unique(lab[sel])
        sel = np.isin(lab, ids[ids > 0])
    hole = nd.binary_fill_holes(nd.binary_dilation(sel, iterations=grow))
    zone = nd.binary_dilation(hole, iterations=halo) & ~hole
    acc = np.zeros_like(band)
    cnt = np.zeros(band.shape[:2])
    for k in shifts:
        if (k * p) % band.shape[1] == 0:
            continue  # a whole turn: the texel itself
        ok = ~np.roll(hole, -k * p, axis=1)
        acc += np.roll(band, -k * p, axis=1) * ok[..., None]
        cnt += ok
    fill = acc / np.maximum(cnt, 1)[..., None]
    none = (hole | zone) & (cnt == 0)  # no clean copy anywhere: the colours around it
    if none.any():
        fill[none] = blur_fill(band, hole | zone)[none]
    # light correction: the fill takes the broad light difference of the texels just outside the soft edge
    known = (~(hole | zone)).astype(float)
    w = nd.gaussian_filter(known, 20)
    corr = np.stack([nd.gaussian_filter((band[..., c] - fill[..., c]) * known, 20) for c in range(3)], -1)
    corr = corr / np.maximum(w, 1e-4)[..., None]
    alpha = hole.astype(float)
    alpha[zone] = smooth(dfull[zone], 0.02, strong)  # the soft edge fades out with its difference
    alpha = alpha[..., None]
    out = a.copy()
    out[y0:y1] = band * (1 - alpha) + np.clip(fill + corr, 0, 1) * alpha
    full = np.zeros(a.shape[:2], bool)
    full[y0:y1] = hole
    return out, full


def motif_split(L, size=15):
    """Base light (the paper) and the motif strokes on it (thin lighter lines): a grey opening removes the strokes."""
    base = nd.grey_opening(L, size=(size, size))
    base = nd.gaussian_filter(base, 3)
    return base, L - base


# ------------------------------------------------------------------------------------------------ wallpapers
RED_PAPER = np.array((0.42, 0.05, 0.07))
GOLD_DAMASK = np.array((0.66, 0.47, 0.22))   # a soft gold: a damask, not a sign
DAMASK_MAX = 0.75
RED_STRIPE = np.array((0.40, 0.05, 0.07))
GOLD_LINE = np.array((0.70, 0.54, 0.27))
LINE_MAX = 0.8


def bedroom():
    a = load(SRC + "Combos/Wall_Stylize_Set_1/Bedroom_Wallpaper_Spooky.png")
    h, s, v = hsv(a)
    # the paper: purple rows above the wainscot's trim
    purple = ((h > 265) | (h < 6)) & (s > 0.10)
    rows = np.nonzero(purple.mean(1) > 0.5)[0]
    y0, y1 = 0, int(rows.max()) + 1
    p = x_period(a, 40, y1 - 20)
    # dirt: whatever in the paper rows isn't the paper's purple (the moss, the grime along the trim)
    dirt = ~(((h > 250) | (h < 15)) & (s > 0.07))
    dirt[y1:] = False
    clean, hole = unstain(a, 0, y1, p, 0.045, 0.09, extra=dirt)
    L = lum(clean)
    base, stroke = motif_split(L)
    k = (base / np.median(base[40:y1 - 20]))[..., None]
    w = (smooth(stroke, 0.012, 0.05) * DAMASK_MAX)[..., None]
    grain = (L - nd.gaussian_filter(L, 1.2))[..., None]
    paper = RED_PAPER * k * (1 - w) + GOLD_DAMASK * k * w + grain * 0.7
    # only the paper changes (the trim and the wood keep their colours), with a soft edge into the trim
    hc, sc, vc = hsv(clean)
    paperish = (((hc > 255) | (hc < 12)) & (sc > 0.06)).astype(float)
    paperish[y1:] = 0
    m = nd.gaussian_filter(paperish, 1.0)[..., None]
    out = clean * (1 - m) + paper * m
    out[y1:] = a[y1:]
    print(f"bedroom: paper rows 0..{y1}, repeat {p} px, dirt {dirt.mean() * 100:.1f}%, stains {hole.mean() * 100:.1f}% of the texture")
    return [(OUT, "Bedroom_Wallpaper_Spooky", a, np.clip(out, 0, 1))]


def livingroom():
    a = load(SRC + "Combos/Wall_Stylize_Set_1/Livingroom_Wallpaper_Spooky.png")
    h, s, v = hsv(a)
    green = (h > 90) & (h < 175) & (s > 0.10)
    rows = np.nonzero(green.mean(1) > 0.5)[0]
    y0, y1 = int(rows.min()), int(rows.max()) + 1
    p = x_period(a, y0 + 20, y1 - 20, lo=300)
    clean, hole = unstain(a, y0, y1, p, 0.04, 0.09, weak=0.5)
    hc, sc, vc = hsv(clean)
    L = lum(clean)
    # dark and light stripes: the column light over the paper rows
    col = np.median(L[y0 + 40:y1 - 40], 0)
    col = nd.gaussian_filter1d(col, 2, mode="wrap")
    lo_, hi_ = np.percentile(col, 15), np.percentile(col, 85)
    dark_col = smooth((lo_ + hi_) / 2 + 0.012 - col, 0.0, 0.024)  # 1 on the dark stripes
    dark = np.broadcast_to(dark_col[None, :], L.shape)
    greenish = ((hc > 85) & (hc < 180) & (sc > 0.08)).astype(float)
    greenish[:y0] = 0
    greenish[y1:] = 0
    base, stroke = motif_split(L, 11)
    k_dark = (L / np.median(L[y0 + 40:y1 - 40][dark[y0 + 40:y1 - 40] > 0.9]))[..., None]
    red = RED_STRIPE * k_dark
    # the light stripes' diamonds and dashes turn gold; the stripe stays green
    w = (smooth(stroke, 0.012, 0.045) * LINE_MAX * (1 - dark))[..., None]
    kb = (L / np.maximum(base, 1e-3))[..., None]
    gold = GOLD_LINE * np.clip(base / np.median(base[y0 + 40:y1 - 40]), 0.5, 1.6)[..., None] * np.clip(kb, 0.8, 1.3)
    light = clean * (1 - w) + gold * w
    paper = light * (1 - dark[..., None]) + red * dark[..., None]
    m = nd.gaussian_filter(greenish, 0.8)[..., None]
    out = clean * (1 - m) + paper * m
    print(f"living room: paper rows {y0}..{y1}, repeat {p} px, stains {hole.mean() * 100:.1f}%")
    return [(OUT, "Livingroom_Wallpaper_Spooky", a, np.clip(out, 0, 1))]


# ------------------------------------------------------------------------------------------------ rooftop
ROCK = SRC + "Combos/Rock_Stylize_Set_1/"
ROOF_OUT = REPO + "Assets/Themes/Christmas/Textures/Rooftop/"
SNOW = np.array((0.80, 0.84, 0.90))        # a cold white, not a glaring one (the rooftop is lit at night)
SNOW_SHADE = np.array((0.62, 0.70, 0.84))  # thin snow: pale blue
FROST_BLUE = np.array((0.30, 0.62, 1.00))  # the pit's and the lid roots' glow
COLD = np.array((0.90, 0.95, 1.04))        # bare stone in the cold


def wrap_blur(x, sigma):
    return nd.gaussian_filter(x, sigma, mode="wrap")


def fbm(shape, seed, scales=(48, 16, 5), weights=(0.65, 0.28, 0.07)):
    """Soft noise that tiles, about N(0, 1)."""
    rng = np.random.default_rng(seed)
    out = np.zeros(shape)
    for sc, w in zip(scales, weights):
        n = wrap_blur(rng.normal(size=shape), sc)
        out += w * n / max(n.std(), 1e-9)
    return out / np.sqrt(sum(w * w for w in weights))


def tilt_of(path, shape):
    """How far a tangent-space normal map leans sideways (0 = facing straight out), sized to the albedo."""
    nm = load(path)
    if nm.shape[:2] != shape[:2]:
        f = shape[0] / nm.shape[0]
        nm = np.stack([nd.zoom(nm[..., c], f, order=1, mode="grid-wrap") for c in range(3)], -1)
    return np.hypot(nm[..., 0] * 2 - 1, nm[..., 1] * 2 - 1)


def fill_from_around(a, mask, shift=(157, 311)):
    """Fills a mask with the colours around it, plus the texture's own fine grain borrowed from a spot further on
    (the textures tile), so the fill isn't smoother than the stone around it."""
    fill = blur_fill(a, mask)
    hp = a - np.stack([wrap_blur(a[..., c], 2.0) for c in range(3)], -1)
    lines = nd.binary_dilation(np.abs(lum(hp)) > 0.06, iterations=2)    # cracks and edges: not grain
    ok = ~np.roll(mask | lines, shift, axis=(0, 1))
    g = np.roll(hp, shift, axis=(0, 1)) * ok[..., None]
    out = a.copy()
    out[mask] = np.clip(fill + g, 0, 1)[mask]
    return out


def snow_on(base, groove, seed, cover=0.8, edge=(0.8, 5.0), grain=0.6, solid=None, thin=0.7, scale=1.0, joint=0.0):
    """Snow on stone. It lies on the stones' flat tops and thins out towards the grooves (Groove: True on the grout,
    a soft pillow on every stone), thinner in a few soft patches (Cover: the share of a stone under thick snow; Thin:
    how much snow the thin patches still have, blue). Solid (0..1) is snowed over whatever the grooves say. Joint:
    how much shaded snow sags into the grooves (0 = the grout stays dark). Returns the colour and the snow's cover.
    Scale: the patches' size (1 = for a 2048 texture)."""
    L = lum(base)
    dist = nd.distance_transform_edt(groove < 0.5)
    pillow = smooth(dist, *edge)
    f = fbm(L.shape, seed, scales=(48 * scale, 16 * scale, 5 * scale))
    patches = smooth(np.quantile(f, cover) - f, -0.8, 0.8)
    c = pillow * (thin + (1 - thin) * patches)
    fine = (L - wrap_blur(L, 2.0))[..., None]
    if solid is not None:
        c = np.maximum(c, solid)                    # deep, smooth snow: no patches, no grain
        fine = fine * (1 - solid)[..., None]
    thick = smooth(c, 0.35, 1.0)[..., None]
    snow = SNOW_SHADE * (1 - thick) + SNOW * thick + fine * grain
    stone = base * COLD
    cc = c[..., None]
    out = stone * (1 - cc) + snow * cc
    if joint:
        j = (joint * (1 - c))[..., None]           # soft blue-grey joints on white snow, not black lines
        out = out * (1 - j) + SNOW_SHADE * 0.7 * j
    return np.clip(out, 0, 1), c


def dust_on(base, tilt, seed, amount=0.6, flat=(0.10, 0.32), grain=0.5):
    """A dusting of snow on a carved relief: on the flat tops (the normal map's tilt is low), thinner on the slopes,
    varying softly (no bare patches with hard edges). Returns the colour and the snow's cover."""
    L = lum(base)
    f = np.tanh(fbm(L.shape, seed, scales=(24, 8, 2.5), weights=(0.5, 0.35, 0.15)))
    c = smooth(flat[1] - wrap_blur(tilt, 0.8), 0.0, flat[1] - flat[0]) * np.clip(amount + 0.3 * f, 0, 1)
    fine = (L - wrap_blur(L, 2.0))[..., None]
    snow = SNOW + fine * grain
    cc = c[..., None]
    return np.clip(base * COLD * (1 - cc) + snow * cc, 0, 1), c


def glow_recolour(e, colour, mask=None):
    """An emission map's glow in another colour, at the same brightness."""
    k = (lum(e) / lum(colour[None, None, :])[0, 0])[..., None]
    out = colour * k
    if mask is not None:
        out = e * (1 - mask[..., None]) + out * mask[..., None]
    return np.clip(out, 0, 1)


def rooftop_floor():
    """One clean layer of snow (user, 2026-12-08: "I don't want these lines crack on the snowy floor"): no grout
    lines and no cracks, in the colour or in the light. The leaves go, the craters are closed and lifted, then every
    line the Halloween normal map shows (grout, cracks) and every dark line in the colour is filled from the stone
    around it; the snow lies over all of it, thinner in a few soft patches where the cold stone shows through. Its
    own normal map: soft snow lumps and the snow's grain (the Halloween one drew the grout and cracks back in)."""
    a = load(ROCK + "rooftop_cursed_albedo.png")
    nm = load(ROCK + "rooftop_cursed_normal.png")
    tilt = tilt_of(ROCK + "rooftop_cursed_normal.png", a.shape)
    h, s, v = hsv(a)
    leaf = nd.binary_dilation(((h < 60) | (h > 330)) & (s > 0.25) & (v > 0.12), iterations=3)
    base = fill_from_around(a, leaf)
    L = lum(base)
    soot = np.median(L) - wrap_blur(L, 24)
    crater = smooth(wrap_blur(soot, 20), 0.01, 0.04)
    disk = np.hypot(*np.mgrid[-4:5, -4:5]) <= 4.2
    closed = np.stack([nd.grey_closing(base[..., c], footprint=disk, mode="wrap") for c in range(3)], -1)
    lift = (np.median(L) / np.maximum(wrap_blur(lum(closed), 24), 1e-3))[..., None]
    k = crater[..., None]
    base = base * (1 - k) + np.clip(closed * lift, 0, 1) * k
    # the lines: where the normal map leans (grout, cracks; its fine grain is specks) or the colour has a dark line
    L = lum(base)
    leans = specks_off(wrap_blur(tilt, 1.0) > 0.10, 80)
    dark = specks_off((nd.median_filter(L, size=15, mode="wrap") - L) > 0.022, 40)
    ridge = specks_off(wrap_blur(wrap_blur(L, 2.0) - L, 1.0) > 0.012, 50)   # thin cracks the grain would pick up
    hole = nd.binary_dilation(leans | dark | ridge, iterations=3)
    base = blur_fill(base, hole)                 # plain: borrowed grain brought other cracks along
    # the snow: thick everywhere, thinner in soft patches; the craters fully under it
    L = lum(base)
    f = fbm(L.shape, 21)
    patches = smooth(np.quantile(f, 0.82) - f, -0.8, 0.8)
    solid = wrap_blur(smooth(crater, 0.1, 0.5), 24.0)         # soft-edged: a hard edge showed the crater's shape
    c = np.maximum(0.85 + 0.15 * patches, solid)
    # the grain: the stone's own, and on the closed craters (smooth) a matching noise, so they don't show as blobs
    fine = L - wrap_blur(L, 2.0)
    rng = np.random.default_rng(26)
    noise = wrap_blur(rng.normal(size=L.shape), 0.7)
    noise *= 0.75 * fine[solid < 0.1].std() / max(noise.std(), 1e-9)
    w = np.maximum(solid, wrap_blur(nd.binary_dilation(hole | leaf, iterations=2).astype(float), 1.5))   # filled: no step edges
    fine = (fine * (1 - w) + noise * w)[..., None]
    thick = smooth(c, 0.35, 1.0)[..., None]
    snow = SNOW_SHADE * (1 - thick) + SNOW * thick + fine * 0.6
    cc = c[..., None]
    out = np.clip(base * COLD * (1 - cc) + snow * cc, 0, 1)
    # the normal map (its own size): soft lumps plus the snow's grain, gently (about 8 degrees at most)
    n = nm.shape[0]
    Ls = nd.zoom(lum(out), n / out.shape[0], order=1, mode="grid-wrap")
    grain = Ls - wrap_blur(Ls, 1.5)
    hgt = fbm((n, n), 25, scales=(40, 14, 5), weights=(0.6, 0.3, 0.1)) + grain / max(grain.std(), 1e-6) * 0.35
    dx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) / 2
    dr = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) / 2     # rows run down the picture = -v
    kk = 0.14 / max(np.quantile(np.hypot(dx, dr), 0.98), 1e-9)
    nv = np.stack([-dx * kk, dr * kk, np.ones_like(hgt)], -1)
    nv /= np.linalg.norm(nv, axis=-1, keepdims=True)
    nrm = nv * 0.5 + 0.5
    print(f"rooftop floor: leaves {leaf.mean() * 100:.1f}%, craters {(crater > 0.5).mean() * 100:.1f}%, "
          f"lines filled {hole.mean() * 100:.1f}%, snow {c.mean() * 100:.0f}%")
    return [(ROOF_OUT, "rooftop_cursed_albedo", a, out), (ROOF_OUT, "rooftop_cursed_normal", nm, nrm)]


def rooftop_floor_old():
    """The first Christmas floor (2026-12-07): snow on the stones with shaded grout joints (kept for reference)."""
    a = load(ROCK + "rooftop_cursed_albedo.png")
    tilt = tilt_of(ROCK + "rooftop_cursed_normal.png", a.shape)
    h, s, v = hsv(a)
    leaf = nd.binary_dilation(((h < 60) | (h > 330)) & (s > 0.25) & (v > 0.12), iterations=3)
    base = fill_from_around(a, leaf)
    # the curse: impact craters, black cracks in a broad soot stain. The cracks are closed (a grey closing), the soot
    # lifted, and the snow covers them; the grout between the stones stays
    L = lum(base)
    soot = np.median(L) - wrap_blur(L, 24)
    crater = smooth(wrap_blur(soot, 20), 0.01, 0.04)
    disk = np.hypot(*np.mgrid[-4:5, -4:5]) <= 4.2
    closed = np.stack([nd.grey_closing(base[..., c], footprint=disk, mode="wrap") for c in range(3)], -1)
    lift = (np.median(L) / np.maximum(wrap_blur(lum(closed), 24), 1e-3))[..., None]
    k = crater[..., None]
    base = base * (1 - k) + np.clip(closed * lift, 0, 1) * k
    # the grout: the long grooves the normal map shows. The snow covers the craters fully from halfway in, and
    # only long stretches of grout outside it stay (short pieces at a crater's edge showed as dark dashes); the
    # joints hold shaded snow (black lines on white snow looked drawn on)
    solid = smooth(crater, 0.1, 0.5)
    groove = specks_off((smooth(wrap_blur(tilt, 1.0), 0.10, 0.30) > 0.5) & (solid < 0.5), 1200)
    out, c = snow_on(base, groove, seed=21, cover=0.82, edge=(0.6, 4.0), solid=solid, thin=0.85, joint=0.6)
    print(f"rooftop floor: leaves {leaf.mean() * 100:.1f}%, craters {(crater > 0.5).mean() * 100:.1f}%, snow {c.mean() * 100:.0f}%")
    return [(ROOF_OUT, "rooftop_cursed_albedo", a, out)]


PIT_DISC = (510.9, 497.7, 189.0)   # all the pit's mesh shows of its texture: the dirt disc (x, y, r; from its UVs)


def rooftop_pit():
    a = load(ROCK + "rooftop_pit_cursed_albedo.png")
    e = load(ROCK + "rooftop_pit_cursed_emission.png")
    h, s, v = hsv(a)
    # the pit's mesh shows only the dirt disc in the middle (the stone ring and the flagstones around it are never
    # seen; they get snow anyway). A clean circle: a mask found from the dirt's colour had a ragged edge, which
    # showed as white teeth round the pit
    yy, xx = np.mgrid[:a.shape[0], :a.shape[1]]
    rr = np.hypot(xx - PIT_DISC[0], yy - PIT_DISC[1])
    pit_r = PIT_DISC[2] + 4                     # the side walls' UVs reach a little further
    pit = rr <= pit_r
    leaf_out = ((h < 60) | (h > 330)) & (s > 0.55) & (v > 0.3) & ~pit
    leaf_in = ((h < 14) | (h > 335)) & (s > 0.6) & (v > 0.25) & pit     # red leaves on the (brown) dirt
    leaf = nd.binary_dilation(leaf_out | leaf_in, iterations=3)
    base = fill_from_around(a, leaf)
    L = lum(base)
    # no normal map here: the grooves are the dark lines between the stones
    med = nd.median_filter(L, size=15, mode="wrap")
    groove = specks_off((med - L) > 0.06, 150) & ~nd.binary_dilation(pit, iterations=2)
    stones, c = snow_on(base, groove, seed=22, cover=0.82, edge=(0.6, 3.5), scale=0.5)
    # the dirt: cold, frosted, with fine snow specks, a few soft thin patches and a soft drift round the edge
    # (sharp patches of one size looked like camouflage)
    edge = pit_r - rr
    f1 = fbm(L.shape, 23, scales=(0.8, 1.6), weights=(0.6, 0.4))
    f2 = fbm(L.shape, 24, scales=(14, 5, 2), weights=(0.55, 0.3, 0.15))
    specks = smooth(f1 - np.quantile(f1, 0.8), 0, 0.6) * 0.7
    patches = smooth(f2 - np.quantile(f2, 0.7), 0, 0.9) * 0.5
    ring = smooth(16 - edge, 0, 16) * np.clip(0.75 + 0.25 * np.tanh(f2), 0, 1) * 0.9
    dust = 1 - (1 - specks) * (1 - patches) * (1 - ring)
    fine = (L - wrap_blur(L, 1.5))[..., None]
    dsnow = SNOW * 0.92 + fine * 0.5
    frost = base * COLD * 0.92 + 0.04
    dk = dust[..., None]
    dirt = frost * (1 - dk) + dsnow * dk
    pk = smooth(pit_r + 0.5 - rr, 0, 1.0)[..., None]
    out = stones * (1 - pk) + dirt * pk
    # its glow, frost blue
    e2 = glow_recolour(e, FROST_BLUE)
    print(f"rooftop pit: leaves in the pit {(nd.binary_dilation(leaf_in, iterations=3)).mean() * 100:.2f}%, outside "
          f"{leaf.mean() * 100:.1f}%, dirt dusted {dust[pit].mean() * 100:.0f}%, stone snow {c.mean() * 100:.0f}%")
    return [(ROOF_OUT, "rooftop_pit_cursed_albedo", a, np.clip(out, 0, 1)), (ROOF_OUT, "rooftop_pit_cursed_emission", e, e2)]


def crack_mask(L, tilt, strong=(0.16, 0.06), weak=(0.10, 0.035), min_area=60, grow=3):
    """The crack lines of a stone texture: where its normal map leans hard (Tilt) or its colour has a dark line (the
    median around minus the texel), as lines of at least Min_area texels (grain is specks). Hysteresis: a crack also
    takes the fainter lines joined to it (its thin tail). Dilated by Grow texels."""
    dark = nd.median_filter(L, size=15, mode="wrap") - L
    t = wrap_blur(tilt, 1.0)
    sel = specks_off((t > strong[0]) | (dark > strong[1]), min_area)
    lab, _ = nd.label(sel | (t > weak[0]) | (dark > weak[1]))
    ids = np.unique(lab[sel])
    sel = np.isin(lab, ids[ids > 0])
    return nd.binary_dilation(sel, iterations=grow)


def borrow_fill(img, hole, shifts=((157, 311), (-283, 97), (419, -233), (-61, -467)), keep_low=True, sigma=3.0):
    """Fills a mask from the texture itself further on (it tiles): the texels of a spot a shift away whose own spot is
    clear. Keep_low: only the fine detail is borrowed, the broad colour comes from around the hole (a colour map's
    broad patches differ from spot to spot); off for a normal map. A soft edge (1.5 texels)."""
    clear = ~nd.binary_dilation(hole, iterations=2)
    if keep_low:
        low = blur_fill(img, hole)
        hp = img - np.stack([wrap_blur(img[..., c], sigma) for c in range(img.shape[-1])], -1)
    fill = blur_fill(img, hole) if keep_low else img.copy()
    todo = hole.copy()
    for sh in shifts:
        ok = todo & np.roll(clear, sh, axis=(0, 1))
        src = (low + np.roll(hp, sh, axis=(0, 1))) if keep_low else np.roll(img, sh, axis=(0, 1))
        fill[ok] = src[ok]
        todo &= ~ok
    if todo.any():
        fill[todo] = blur_fill(img, hole)[todo]
    alpha = np.maximum(hole.astype(float), nd.gaussian_filter(hole.astype(float), 1.5, mode="wrap"))[..., None]
    return np.clip(img * (1 - alpha) + fill * alpha, 0, 1), int(todo.sum())


def rooftop_wall():
    """The walls, the battlements and the gates' stone. Their UVs repeat many times up the walls (V spans about 8
    repeats), so nothing can sit at the texture's bottom (a snow drift there would stack up as stripes): an even frost
    all over instead, and the moss gone. No crack lines (user, 2026-12-08: "remove the crack lines on the rooftop
    walls"): the cracks are filled from clean plaster further on, in the colour and in their own normal map (the
    Halloween one drew them back in as grooves)."""
    a = load(ROCK + "rooftop_wall_albedo.png")
    nm = load(ROCK + "rooftop_wall_normal.png")
    tilt = tilt_of(ROCK + "rooftop_wall_normal.png", a.shape)
    h, s, v = hsv(a)
    moss = nd.binary_dilation(specks_off((h > 55) & (h < 175) & (s > 0.12), 20), iterations=4)
    base = fill_from_around(a, moss)
    cracks = crack_mask(lum(base), tilt)
    base, left = borrow_fill(base, cracks)
    nrm, left_n = borrow_fill(nm, cracks, keep_low=False)
    # frost: the lavender patches go cool blue-grey, a little lighter, with a fine rime on the plaster's bumps
    L = lum(base)
    frosty = (base * 0.3 + L[..., None] * np.array((0.95, 1.0, 1.07)) * 0.7) * 1.07
    bumps = smooth(L - wrap_blur(L, 3.0), 0.0, 0.06)
    f = smooth(fbm(L.shape, 32, scales=(20, 6, 2), weights=(0.4, 0.4, 0.2)), -0.2, 1.2)
    rime = (bumps * f * 0.5)[..., None]
    out = frosty * (1 - rime) + SNOW * rime
    print(f"rooftop wall: moss {moss.mean() * 100:.1f}%, cracks {cracks.mean() * 100:.1f}% (no clear spot: {left} + "
          f"{left_n} texels), rime {rime.mean() * 100:.1f}%")
    return [(ROOF_OUT, "rooftop_wall_albedo", a, np.clip(out, 0, 1)), (ROOF_OUT, "rooftop_wall_normal", nm, nrm)]


CARROT = np.array((0.93, 0.47, 0.12))
COAL = np.array((0.05, 0.05, 0.06))
RED_EYE = np.array((0.42, 0.04, 0.04))
RED_GLOW = np.array((1.0, 0.12, 0.06))
LID_BALL = (512.0, 502.0)                 # the carved pumpkin's middle (x, y in the 1024 texture)


def lid_ball(L, c=LID_BALL, r0=60, r1=140, n=360):
    """The carved pumpkin's outline: on every ray from its middle, the darkest texel (the groove around it); the rays'
    radii are smoothed so the stem and the roots touching it don't bend the outline."""
    cx, cy = c
    ang = np.linspace(0, 2 * np.pi, n, endpoint=False)
    rr = np.arange(r0, r1)
    xs = cx + np.cos(ang)[:, None] * rr[None, :]
    ys = cy + np.sin(ang)[:, None] * rr[None, :]
    Ls = nd.map_coordinates(nd.gaussian_filter(L, 1.5), [ys, xs], order=1)
    r = rr[np.argmin(Ls, 1)].astype(float)
    r = nd.median_filter(r, size=25, mode="wrap")
    r = nd.gaussian_filter1d(r, 4, mode="wrap")
    H, W = L.shape
    yy, xx = np.mgrid[0:H, 0:W]
    a_ = np.mod(np.arctan2(yy - cy, xx - cx), 2 * np.pi)
    rad = np.interp(a_, ang, r, period=2 * np.pi)
    return smooth(rad - 2.0 - np.hypot(xx - cx, yy - cy), -1.0, 1.0), r


def rooftop_lid():
    a = load(SRC + "rooftop_lid_cursed_albedo.png")
    e = load(SRC + "rooftop_lid_cursed_emission.png")
    tilt = tilt_of(SRC + "rooftop_lid_cursed_normal.png", a.shape)
    h, s, v = hsv(a)
    L0 = lum(a)
    ball, r = lid_ball(L0)
    # the carved face: the orange inside the ball; eyes (upper), nose (middle, small), grin (lower)
    orange = (h > 15) & (h < 55) & (s > 0.45) & (v > 0.4)
    face = specks_off(orange & (ball > 0.5), 25)
    lab, n = nd.label(face)
    eyes = np.zeros_like(face); nose = np.zeros_like(face); grin = np.zeros_like(face)
    cy = LID_BALL[1]
    parts = []
    for i in range(1, n + 1):
        m = lab == i
        ys, xs = np.nonzero(m)
        parts.append((i, int(m.sum()), xs.mean(), ys.mean(), xs.max() - xs.min()))
    for i, area, mx, my, wd in parts:
        m = lab == i
        if wd > 120 or my > cy + 12:
            grin |= m
        elif my < cy - 12 and area > 150:
            eyes |= m
        else:
            nose |= m
    print("lid face parts (label, area, x, y, width):", [(i, ar, round(x), round(y), w) for i, ar, x, y, w in parts])
    leaf = nd.binary_dilation(((h < 60) | (h > 330)) & (s > 0.35) & (v > 0.15) & (ball < 0.05), iterations=3)
    base = fill_from_around(a, leaf)
    L = lum(base)
    # the stone: a dusting of snow on the flat tops, the grooves (carvings) bare
    stone, c = dust_on(base, tilt, seed=41, amount=0.62)
    # the ball: snow, keeping its carved shading (the ribs)
    inside = (ball > 0.5) & ~nd.binary_dilation(face, iterations=2)
    k = (L / max(np.median(L[inside]), 1e-3))[..., None]
    snowball = np.clip(SNOW * 1.08 * np.clip(k, 0.45, 1.35) ** 0.8, 0, 1)
    out = stone * (1 - ball[..., None]) + snowball * ball[..., None]
    # the face
    soft = lambda m: nd.gaussian_filter(nd.binary_dilation(m, iterations=1).astype(float), 0.7)[..., None]
    f = fbm(L.shape, 42, scales=(3, 1.0), weights=(0.6, 0.4))[..., None]
    yy = np.mgrid[0:L.shape[0], 0:L.shape[1]][0]
    if nose.any():
        ny = np.nonzero(nose)[0]
        t = np.clip((yy - ny.min()) / max(ny.max() - ny.min(), 1), 0, 1)[..., None]
        carrot = CARROT * (1.08 - 0.25 * t) + f * 0.02
    else:
        carrot = CARROT
    for m, col in ((eyes, RED_EYE + f * 0.02), (grin, COAL + f * 0.015), (nose, carrot)):
        w = soft(m)
        out = out * (1 - w) + col * w
    # the glow: red eyes, no grin or nose, the roots' purple frost blue
    # (the old glow's halo around the face goes with it: the eyes' halo turns red, the grin's and nose's go dark)
    halo = lambda m: nd.gaussian_filter(nd.binary_dilation(m, iterations=7).astype(float), 1.5)[..., None]
    e2 = glow_recolour(e, FROST_BLUE) * (1 - halo(face))
    e2 = e2 + RED_GLOW * (lum(e) / max(lum(e)[eyes].max() if eyes.any() else 1, 1e-3))[..., None] * halo(eyes)
    print(f"lid: ball r {r.min():.0f}..{r.max():.0f} px, eyes {eyes.sum()}, nose {nose.sum()}, grin {grin.sum()} texels, snow {c.mean() * 100:.0f}%")
    return [(ROOF_OUT, "rooftop_lid_cursed_albedo", a, np.clip(out, 0, 1)), (ROOF_OUT, "rooftop_lid_cursed_emission", e, np.clip(e2, 0, 1))]


# the bunting's black and purple flags: their colour swatches in the atlas (u, v from the bunting's own UVs, read in
# Unity from Bedroom_Base_Z's bunting submesh) and their Christmas colours
FLAG_WHITE = (0.90, 0.90, 0.86)
FLAG_GREEN = (0.10, 0.50, 0.22)
BUNTING_FLAGS = (((0.073, 0.979), FLAG_WHITE), ((0.336, 0.781), FLAG_WHITE),     # black -> snow white
                 ((0.110, 0.977), FLAG_GREEN), ((0.288, 0.650), FLAG_GREEN))     # purple -> holly green


def bunting():
    """The bunting under the bedroom base's ceiling (Bedroom_Base_Z) wears a small copy of the furniture atlas, and
    its flags sample small colour swatches in it: orange, black and purple. The orange goes Christmas red with the
    same light and shade (everywhere in the texture: the orange and white stripes become candy-cane stripes); the
    black flags' swatches go snow white and the purple ones holly green, so the flags are red, white and green.
    Only the bunting wears this texture."""
    a = load(SRC + "BedRoom_Set_1/NEW/Bedroom_Bunting_Halloween.png")
    h, s, v = hsv(a)
    orange = smooth(s, 0.30, 0.45) * (1 - smooth(np.abs(h - 30), 14, 22))
    red = np.stack([v * 0.92, v * 0.10, v * 0.14], -1)
    out = a * (1 - orange[..., None]) + red * orange[..., None]
    H, W = a.shape[:2]
    for (u, vv), col in BUNTING_FLAGS:
        x, y = int(u * W), int((1 - vv) * H)
        lab, _ = nd.label(np.abs(a - a[y, x]).max(-1) < 0.08)     # the swatch: the even patch round that spot
        patch = lab == lab[y, x]
        out[patch] = col
        print(f"bunting: flag swatch at ({u}, {vv}) {patch.sum()} texels -> {col}")
    print(f"bunting: orange {(orange > 0.5).mean() * 100:.0f}% of the texture")
    return [(OUT, "Bedroom_Bunting", a, np.clip(out, 0, 1))]


ROOM_SNOW = SNOW * 0.86                   # indoors a touch dimmer: the rooms' warm lamps are brighter than the night sky
ROOM_SNOW_SHADE = (SNOW_SHADE * 0.6 + SNOW * 0.4) * 0.86


def room_floor(size=1024):
    """The house rooms' floor: one even, clean layer of snow over the whole 3 m tile (the tile's top shows the texture
    once). It tiles both ways; only fine and soft detail, so a tile turned next to another shows no seam: soft lumps a
    hand wide, the snow's grain, a few faint glints. Its own normal map from the same lumps, gently."""
    shape = (size, size)
    hgt = fbm(shape, 51, scales=(24, 8, 3), weights=(0.5, 0.35, 0.15))
    # the colour nearly even (soft blue patches looked like camouflage and showed a seam on a turned tile): the
    # lumps show in the light, through the normal map; a slight shade in their dips
    t = (0.5 + 0.5 * np.tanh(hgt * 0.8))[..., None] * 0.35 + 0.65
    rng = np.random.default_rng(52)
    grain = wrap_blur(rng.normal(size=shape), 0.7)
    grain = (grain / max(grain.std(), 1e-9) * 0.018)[..., None]
    glint = wrap_blur((rng.random(shape) > 0.9985).astype(float), 0.6)
    glint = (glint / max(glint.max(), 1e-9) * 0.10)[..., None]
    out = np.clip(ROOM_SNOW_SHADE * (1 - t) + ROOM_SNOW * t + grain + glint * np.array((0.9, 0.95, 1.0)), 0, 1)
    fine = wrap_blur(rng.normal(size=shape), 0.8)
    h2 = hgt + fine / max(fine.std(), 1e-9) * 0.30
    dx = (np.roll(h2, -1, 1) - np.roll(h2, 1, 1)) / 2
    dr = (np.roll(h2, -1, 0) - np.roll(h2, 1, 0)) / 2
    kk = 0.14 / max(np.quantile(np.hypot(dx, dr), 0.98), 1e-9)
    nv = np.stack([-dx * kk, dr * kk, np.ones_like(h2)], -1)
    nv /= np.linalg.norm(nv, axis=-1, keepdims=True)
    nrm = nv * 0.5 + 0.5
    wood = load(SRC + "Combos/Wood_Floor_Stylize_Set_2/wood_floor3_albedo.png")
    wood_n = load(SRC + "Combos/Wood_Floor_Stylize_Set_2/wood_floor3_normal.png")
    print(f"room floor: {size} px, snow {lum(out).mean():.3f} mean light (the wood {lum(wood).mean():.3f})")
    wood = np.asarray(Image.fromarray((wood * 255).astype(np.uint8)).resize(shape)) / 255.0
    wood_n = np.asarray(Image.fromarray((wood_n * 255).astype(np.uint8)).resize(shape)) / 255.0
    return [(OUT, "Room_Snow_Floor", wood, out), (OUT, "Room_Snow_Floor_Normal", wood_n, nrm)]

JOBS = {
    "bedroom": bedroom,
    "livingroom": livingroom,
    "floor": rooftop_floor,
    "pit": rooftop_pit,
    "wall": rooftop_wall,
    "lid": rooftop_lid,
    "bunting": bunting,
    "roomfloor": room_floor,
}


def main():
    only = sys.argv[sys.argv.index("--only") + 1].split(",") if "--only" in sys.argv else list(JOBS)
    if "--preview" in sys.argv:
        os.makedirs(PREVIEW, exist_ok=True)
    for job in only:
        for folder, name, before, after in JOBS[job]():
            os.makedirs(folder, exist_ok=True)
            save(after, folder + name + "_Xmas.png")
            print("  wrote", folder + name + "_Xmas.png")
            if "--preview" in sys.argv:
                # the wallpapers: their left half (they repeat sideways); the rest: whole
                hw = before.shape[1] // 2 if "Wallpaper" in name else before.shape[1]
                sheet = np.concatenate([before[:, :hw], np.ones((before.shape[0], 12, 3)) * 0.08, after[:, :hw]], 1)
                im = Image.fromarray((np.clip(sheet, 0, 1) * 255).astype(np.uint8))
                im.thumbnail((1400, 1400))
                im.save(PREVIEW + name + ".png")


if __name__ == "__main__":
    main()

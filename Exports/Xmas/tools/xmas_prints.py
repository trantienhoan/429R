# Christmas prints in the shared bedroom furniture atlas (after compose_paintings.py, which puts the 3 paintings in):
#   the rug (Bedroom_Matt)                 -> red, a big snowflake, a holly ring
#   the bed sheet and pillow (Lair_Bed, Hammer_Pillow, the sheet's pieces): the same green cloth; ghosts -> snowman
#       heads, pumpkins -> baubles, bats -> holly, the spider -> a snowflake, candy corn -> candy canes; stars stay
#   the books (Bedroom_Book_1/2/3)         -> a red NOEL book with a tree, a green SNOW: FRIEND OR FOE? book with a
#       snowflake, a winter book with snowman heads
#   the sleeping hat (Pumpkin_2)           -> candy-cane stripes
# Only the texels of those props' UV islands change (print_masks.npz, drawn from the models' UVs in Unity); everything
# else stays as in the Halloween atlas. Reads the Halloween atlas, so it can run again any time.
#   uv run --python 3.12 --no-project --with pillow --with numpy --with scipy python -I xmas_prints.py [--preview]
# 2026-12-22: the three paintings (Picture_Hang_1, _2, _3) are now the user's own pictures, put in by xmas_pictures.py.
# This script starts again from the Halloween atlas, so it takes them out: run xmas_pictures.py --apply after it.
import math
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

REPO = "C:/Github_Repository/429R/"
ATLAS = REPO + "Assets/M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png"
ATLAS_XMAS = REPO + "Assets/Themes/Christmas/Textures/Furniture/Bedroom_Furniture_Set1_AlbedoTransparency_Xmas.png"
MASKS = REPO + "Exports/Xmas/tools/print_masks.npz"
PREVIEW = REPO + "Exports/Xmas/Pictures/prints/"
FONT = "C:/Windows/Fonts/georgiab.ttf"
SS = 4  # supersampling for the drawn motifs

RED = (0.62, 0.07, 0.08)
DEEP_RED = (0.36, 0.03, 0.05)
GREEN = (0.07, 0.30, 0.15)
DARK_GREEN = (0.03, 0.17, 0.08)
GOLD = (0.90, 0.70, 0.28)
CREAM = (0.97, 0.94, 0.86)
SNOW = (0.95, 0.97, 1.0)


# ------------------------------------------------------------------------------------------------ helpers
def load_masks():
    z = np.load(MASKS)
    out = {}
    for g in ("rug", "sheet", "pillow", "book1", "book2", "book3", "hat"):
        x0, y0, x1, y1 = z[g + "_box"]
        m = np.zeros((2048, 2048), bool)
        m[y0:y1, x0:x1] = np.unpackbits(z[g], axis=-1)[:, : x1 - x0].astype(bool)
        out[g] = m
    return out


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


def lum(a):
    return a @ np.array([0.299, 0.587, 0.114])


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def detail(a, sigma=3.0):
    """The fine texture (weave, grain) of an area: luminance minus its blur."""
    L = lum(a)
    return L - nd.gaussian_filter(L, sigma)


def fill_holes(img, hole, sigma=7.0, known=None):
    """Fills Hole from the Known colours around it (default: everything but the hole; a normalized blur, widened
    until every hole texel is reached)."""
    known = (~hole if known is None else known).astype(float)
    out = img.copy()
    todo = hole.copy()
    s = sigma
    while todo.any() and s < 200:
        w = nd.gaussian_filter(known, s)
        for c in range(3):
            v = nd.gaussian_filter(img[..., c] * known, s)
            out[..., c] = np.where(todo & (w > 1e-3), v / np.maximum(w, 1e-6), out[..., c])
        todo = todo & ~(w > 1e-3)
        s *= 1.8
    return out


def wipe(out, hole, known, clean, seed, box):
    """Paints Hole over with the colours around it (Known) plus fresh grain as fine as Clean's: no trace of what
    was there (grain taken from the old texture would bring back thin lines and letter edges)."""
    x0, y0, x1, y1 = box
    res = out.copy()
    h = hole[y0:y1, x0:x1]
    sub = fill_holes(out[y0:y1, x0:x1], h, known=known[y0:y1, x0:x1])
    res[y0:y1, x0:x1][h] = sub[h]
    Lo = lum(out)
    d = Lo - nd.gaussian_filter(Lo, 2.0)
    rel = float(d[clean].std() / max(Lo[clean].mean(), 1e-3)) if clean.any() else 0.04
    rng = np.random.default_rng(seed)
    g = np.zeros(out.shape[:2])
    n = nd.gaussian_filter(rng.normal(0.0, 1.0, (y1 - y0, x1 - x0)), 0.8)
    g[y0:y1, x0:x1] = n / max(n.std(), 1e-6) * rel
    res[hole] = np.clip(res[hole] * (1 + g[hole])[:, None], 0, 1)
    return res


def canvas(size):
    n = int(round(size * SS))
    return Image.new("RGBA", (n, n), (0, 0, 0, 0))


def rgb8(c, a=1.0):
    return tuple(int(round(v * 255)) for v in c) + (int(round(a * 255)),)


def put(img, patch, cx, cy, region=None):
    """Composites an RGBA PIL patch (drawn at SS x) centred at (cx, cy) into the float image (only inside Region)."""
    p = patch.resize((max(1, patch.size[0] // SS), max(1, patch.size[1] // SS)), Image.LANCZOS)
    a = np.asarray(p).astype(float) / 255.0
    h, w = a.shape[:2]
    x0, y0 = int(round(cx - w / 2)), int(round(cy - h / 2))
    X0, Y0, X1, Y1 = max(0, x0), max(0, y0), min(img.shape[1], x0 + w), min(img.shape[0], y0 + h)
    if X1 <= X0 or Y1 <= Y0:
        return
    sub = a[Y0 - y0:Y1 - y0, X0 - x0:X1 - x0]
    al = sub[..., 3:4]
    if region is not None:
        al = al * region[Y0:Y1, X0:X1, None]
    img[Y0:Y1, X0:X1] = img[Y0:Y1, X0:X1] * (1 - al) + sub[..., :3] * al


# ------------------------------------------------------------------------------------------------ motifs
def snowman_head(r):
    im = canvas(r * 2.6)
    d = ImageDraw.Draw(im)
    c = im.size[0] / 2
    R = r * SS
    d.ellipse([c - R - SS * 1.2, c - R - SS * 1.2, c + R + SS * 1.2, c + R + SS * 1.2], fill=rgb8((0.25, 0.30, 0.42), 0.9))
    d.ellipse([c - R, c - R, c + R, c + R], fill=rgb8(SNOW))
    sh = Image.new("L", im.size, 0)
    ds = ImageDraw.Draw(sh)
    ds.ellipse([c - R, c - R, c + R, c + R], fill=255)
    ds.ellipse([c - R * 1.12, c - R * 1.18, c + R * 0.86, c + R * 0.8], fill=0)
    shade = Image.new("RGBA", im.size, rgb8((0.70, 0.78, 0.92)))
    im.paste(shade, (0, 0), sh)
    for sx in (-1, 1):
        ex, ey, er = c + sx * 0.33 * R, c - 0.18 * R, 0.12 * R
        d.ellipse([ex - er, ey - er, ex + er, ey + er], fill=rgb8((0.06, 0.06, 0.08)))
    d.polygon([(c - 0.02 * R, c - 0.03 * R), (c + 0.55 * R, c + 0.08 * R), (c - 0.02 * R, c + 0.15 * R)],
              fill=rgb8((0.95, 0.45, 0.08)))
    for k in range(5):  # a coal smile, its ends higher
        mx, my, mr = c + (k - 2) * 0.16 * R, c + 0.4 * R - 0.035 * R * (k - 2) ** 2, 0.065 * R
        d.ellipse([mx - mr, my - mr, mx + mr, my + mr], fill=rgb8((0.06, 0.06, 0.08)))
    return im


def bauble(r):
    im = canvas(r * 2.7)
    d = ImageDraw.Draw(im)
    c = im.size[0] / 2
    R = r * SS
    cy = c + 0.12 * R
    d.ellipse([c - R - SS, cy - R - SS, c + R + SS, cy + R + SS], fill=rgb8((0.25, 0.02, 0.04), 0.9))
    d.ellipse([c - R, cy - R, c + R, cy + R], fill=rgb8((0.80, 0.08, 0.10)))
    sh = Image.new("L", im.size, 0)
    ds = ImageDraw.Draw(sh)
    ds.ellipse([c - R, cy - R, c + R, cy + R], fill=170)
    ds.ellipse([c - R * 1.15, cy - R * 1.2, c + R * 0.8, cy + R * 0.75], fill=0)
    im.paste(Image.new("RGBA", im.size, rgb8((0.45, 0.02, 0.05))), (0, 0), sh)
    hr = 0.22 * R
    d.ellipse([c - 0.45 * R - hr, cy - 0.42 * R - hr, c - 0.45 * R + hr, cy - 0.42 * R + hr], fill=rgb8((1.0, 0.65, 0.62)))
    d.rectangle([c - 0.28 * R, cy - R - 0.22 * R, c + 0.28 * R, cy - R + 0.08 * R], fill=rgb8(GOLD))
    d.ellipse([c - 0.13 * R, cy - R - 0.45 * R, c + 0.13 * R, cy - R - 0.2 * R], outline=rgb8(GOLD), width=int(SS * 1.5))
    return im


def holly(size, angle):
    im = canvas(size * 1.4)
    d = ImageDraw.Draw(im)
    c = im.size[0] / 2
    S = size * SS
    for side in (-1, 1):
        pts = []
        n = 7
        for k in range(n + 1):  # upper edge, out
            t = k / n
            x = side * (0.06 + 0.44 * t) * S
            y = -math.sin(math.pi * t) * 0.17 * S - (0.05 * S if k % 2 == 1 else 0.0) + 0.02 * S
            pts.append((c + x, c + y))
        for k in range(n, -1, -1):  # lower edge, back
            t = k / n
            x = side * (0.06 + 0.44 * t) * S
            y = math.sin(math.pi * t) * 0.17 * S + (0.05 * S if k % 2 == 1 else 0.0) + 0.02 * S
            pts.append((c + x, c + y))
        d.polygon(pts, fill=rgb8((0.06, 0.36, 0.14)), outline=rgb8((0.02, 0.14, 0.05)))
        d.line([(c + side * 0.08 * S, c + 0.02 * S), (c + side * 0.47 * S, c + 0.02 * S)], fill=rgb8((0.25, 0.55, 0.28)),
               width=max(1, int(SS * 1.2)))
    for k, (bx, by) in enumerate(((-0.07, -0.06), (0.07, -0.05), (0.0, 0.07))):
        br = 0.085 * S
        x, y = c + bx * S, c + by * S
        d.ellipse([x - br, y - br, x + br, y + br], fill=rgb8((0.85, 0.06, 0.08)), outline=rgb8((0.35, 0.0, 0.02)))
        d.ellipse([x - br * 0.45, y - br * 0.6, x - br * 0.05, y - br * 0.2], fill=rgb8((1.0, 0.6, 0.6)))
    return im.rotate(angle, resample=Image.BICUBIC)


def candy_cane(size, angle):
    im = canvas(size * 1.5)
    d = ImageDraw.Draw(im)
    c = im.size[0] / 2
    S = size * SS
    w = int(0.16 * S)
    path = [(c + 0.1 * S, c + 0.5 * S), (c + 0.1 * S, c - 0.2 * S)]
    for k in range(13):  # the hook
        a = math.pi * k / 12
        path.append((c - 0.08 * S + math.cos(a) * 0.18 * S, c - 0.2 * S - math.sin(a) * 0.18 * S))
    d.line(path, fill=rgb8((0.30, 0.04, 0.05)), width=w + int(SS * 2), joint="curve")
    d.line(path, fill=rgb8(SNOW), width=w, joint="curve")
    # red stripes: short strokes across the cane, every so often along its length
    L = [0.0]
    for i in range(1, len(path)):
        L.append(L[-1] + math.dist(path[i - 1], path[i]))
    step = 0.13 * S
    s = step / 2
    while s < L[-1]:
        i = max(1, next(k for k in range(1, len(L)) if L[k] >= s))
        t = (s - L[i - 1]) / max(1e-6, L[i] - L[i - 1])
        x = path[i - 1][0] + (path[i][0] - path[i - 1][0]) * t
        y = path[i - 1][1] + (path[i][1] - path[i - 1][1]) * t
        dx, dy = path[i][0] - path[i - 1][0], path[i][1] - path[i - 1][1]
        n = math.hypot(dx, dy) or 1
        dx, dy = dx / n, dy / n
        px, py = -dy, dx
        h = w * 0.5
        q = [(x + px * h + dx * h * 0.35, y + py * h + dy * h * 0.35), (x + px * h + dx * h * 0.95, y + py * h + dy * h * 0.95),
             (x - px * h + dx * h * 0.25, y - py * h + dy * h * 0.25), (x - px * h - dx * h * 0.35, y - py * h - dy * h * 0.35)]
        d.polygon(q, fill=rgb8((0.82, 0.06, 0.08)))
        s += step
    return im.rotate(angle, resample=Image.BICUBIC)


def snowflake(r, col=SNOW, edge=(0.30, 0.38, 0.55)):
    im = canvas(r * 2.4)
    d = ImageDraw.Draw(im)
    c = im.size[0] / 2
    R = r * SS
    for layer, (cc, extra) in enumerate(((edge, SS * 2.2), (col, 0))):
        w = int(0.12 * R + extra)
        for k in range(6):
            a = math.pi * k / 3
            ex, ey = c + math.cos(a) * R, c + math.sin(a) * R
            d.line([(c, c), (ex, ey)], fill=rgb8(cc), width=w)
            for t, bl in ((0.5, 0.32), (0.75, 0.22)):
                bx, by = c + math.cos(a) * R * t, c + math.sin(a) * R * t
                for s in (-1, 1):
                    b = a + s * math.pi / 4
                    d.line([(bx, by), (bx + math.cos(b) * R * bl, by + math.sin(b) * R * bl)], fill=rgb8(cc),
                           width=max(1, int(w * 0.8)))
        hr = 0.16 * R + extra / 2
        d.ellipse([c - hr, c - hr, c + hr, c + hr], fill=rgb8(cc))
    return im


def tree(h, up_angle):
    """A little Christmas tree (gold star, baubles) pointing along up_angle (deg, 0 = up)."""
    im = canvas(h * 1.3)
    d = ImageDraw.Draw(im)
    c = im.size[0] / 2
    H = h * SS
    top = c - 0.45 * H
    for k, (y0, y1, w) in enumerate(((0.0, 0.42, 0.26), (0.25, 0.68, 0.36), (0.5, 0.92, 0.46))):
        d.polygon([(c, top + y0 * H), (c - w * H, top + y1 * H), (c + w * H, top + y1 * H)], fill=rgb8((0.08, 0.38, 0.16)),
                  outline=rgb8((0.02, 0.14, 0.05)))
    d.rectangle([c - 0.06 * H, top + 0.92 * H, c + 0.06 * H, top + 1.02 * H], fill=rgb8((0.40, 0.24, 0.10)))
    rnd = random.Random(5)
    for k in range(9):
        yy = top + rnd.uniform(0.3, 0.88) * H
        half = (yy - top) / H * 0.42 * H
        xx = c + rnd.uniform(-0.75, 0.75) * half
        br = 0.035 * H
        col = (GOLD, (0.85, 0.08, 0.1), SNOW)[k % 3]
        d.ellipse([xx - br, yy - br, xx + br, yy + br], fill=rgb8(col))
    sr = 0.1 * H
    pts = []
    for k in range(10):
        a = -math.pi / 2 + math.pi * k / 5
        rr = sr if k % 2 == 0 else sr * 0.45
        pts.append((c + math.cos(a) * rr, top + math.sin(a) * rr))
    d.polygon(pts, fill=rgb8((1.0, 0.85, 0.3)))
    return im.rotate(-up_angle, resample=Image.BICUBIC)


def text(s, size_px, col, up_angle, font=FONT):
    f = ImageFont.truetype(font, int(size_px * SS))
    bb = f.getbbox(s)
    w, h = bb[2] - bb[0] + 4 * SS, bb[3] - bb[1] + 4 * SS
    n = int(max(w, h) * 1.1)
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.text(((n - w) / 2 - bb[0] + 2 * SS, (n - h) / 2 - bb[1] + 2 * SS), s, font=f, fill=rgb8(col))
    return im.rotate(-up_angle, resample=Image.BICUBIC)


# ------------------------------------------------------------------------------------------------ the prints
def paint_rug(img, orig, m):
    ys, xs = np.nonzero(m)
    cx, cy = (xs.min() + xs.max() + 1) / 2, (ys.min() + ys.max() + 1) / 2
    R = max(xs.max() + 1 - xs.min(), ys.max() + 1 - ys.min()) / 2
    yy, xx = np.mgrid[0:2048, 0:2048].astype(float)
    rr = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2) / R
    ang = np.arctan2(yy - cy, xx - cx)
    col = np.zeros((2048, 2048, 3)) + np.array(RED)
    bands = [(0.555, 0.585, GOLD), (0.585, 0.80, GREEN), (0.80, 0.83, GOLD), (0.83, 0.955, RED), (0.955, 2.0, DEEP_RED)]
    for a, b, c in bands:
        k = (rr >= a) & (rr < b)
        col[k] = c
    # knit dashes on the outer red band, and a darker middle glow
    dash = ((np.floor((ang + math.pi) / (2 * math.pi) * 72) % 2) == 0) & (rr > 0.875) & (rr < 0.905)
    col[dash] = CREAM
    col *= (1.0 - 0.18 * smooth(rr, 0.0, 0.55))[..., None] * (rr < 0.555)[..., None] + (rr >= 0.555)[..., None]
    out = img.copy()
    out[m] = col[m]
    # the fabric's own grain
    out += np.clip(detail(orig, 1.2), -0.045, 0.045)[..., None] * 0.9  # clipped: no trace of the old pumpkin's edges
    # a ring of little snowflakes and holly on the green band, the big snowflake in the middle
    for k in range(12):
        a = 2 * math.pi * k / 12
        x, y = cx + math.cos(a) * 0.69 * R, cy + math.sin(a) * 0.69 * R
        if k % 2 == 0:
            put(out, snowflake(0.075 * R, CREAM, (0.03, 0.12, 0.06)), x, y, m)
        else:
            put(out, holly(0.2 * R, -math.degrees(a) + 90), x, y, m)
    put(out, snowflake(0.43 * R, CREAM, DEEP_RED), cx, cy, m)
    img[m] = np.clip(out[m], 0, 1)


def classify_motifs(orig, m):
    """The cloth's pictures (anything not green cloth) as components: (kind, centre, size, mask)."""
    h, s, v = hsv(orig)
    cloth = (h > 70) & (h < 170) & (s > 0.12) & (v > 0.18) & (v < 0.75)
    motif = m & ~cloth
    motif = nd.binary_opening(motif, iterations=1)
    lab, n = nd.label(nd.binary_closing(nd.binary_dilation(motif, iterations=2), iterations=3) & m)
    found = []
    for i, sl in enumerate(nd.find_objects(lab), 1):
        comp = lab[sl] == i
        area = int(comp.sum())
        if area < 30:
            continue
        hh, ss, vv = h[sl][comp], s[sl][comp], v[sl][comp]
        white = float(((vv > 0.72) & (ss < 0.3)).mean())
        dark = float((vv < 0.3).mean())
        orange = float(((hh > 8) & (hh < 42) & (ss > 0.45) & (vv > 0.45)).mean())
        yellow = float(((hh >= 42) & (hh < 70) & (ss > 0.4) & (vv > 0.5)).mean())
        hgt, wid = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
        cyx = nd.center_of_mass(comp)
        cy, cx = sl[0].start + cyx[0], sl[1].start + cyx[1]
        if area < 160:
            kind = "dot"
        elif yellow > 0.45 and area < 900:
            kind = "star"
        elif white > 0.35 and orange < 0.25:
            kind = "ghost"
        elif orange > 0.3 and dark < 0.05 and area < 4000:
            kind = "candy"
        elif orange > 0.3:
            kind = "pumpkin"
        elif dark > 0.3:
            kind = "spider" if max(hgt, wid) / max(1, min(hgt, wid)) < 1.35 and area > 1500 else "bat"
        else:
            kind = "other"
        full = np.zeros(m.shape, bool)
        full[sl] = comp
        found.append(dict(kind=kind, x=cx, y=cy, w=wid, h=hgt, area=area, mask=full))
    return found


def paint_cloth(img, orig, m, seed):
    found = classify_motifs(orig, m)
    hole = np.zeros(m.shape, bool)
    for f in found:
        if f["kind"] in ("ghost", "pumpkin", "bat", "spider", "candy", "dot"):  # big stars and "other" stay
            hole |= f["mask"]
    hole = nd.binary_dilation(hole, iterations=2) & m
    ys, xs = np.nonzero(m)
    y0, y1, x0, x1 = max(0, ys.min() - 40), min(2048, ys.max() + 41), max(0, xs.min() - 40), min(2048, xs.max() + 41)
    sub = orig[y0:y1, x0:x1]
    sub_hole = hole[y0:y1, x0:x1]
    sub_m = m[y0:y1, x0:x1]
    filled = fill_holes(sub, sub_hole, known=sub_m & ~sub_hole)
    # grain like the cloth's over the filled spots (made up: a copy of the real grain would carry old edges along)
    grain = detail(sub, 1.5)
    std = float(grain[sub_m & ~sub_hole].std())
    noise = nd.gaussian_filter(np.random.default_rng(seed).normal(0, 1, grain.shape), 0.7)
    noise *= std / max(float(noise.std()), 1e-6)
    filled = filled + (noise * sub_hole)[..., None]
    out = img.copy()
    region = m[y0:y1, x0:x1]
    out[y0:y1, x0:x1][region] = filled[region]
    rnd = random.Random(seed)
    counts = {}
    for f in found:
        k = f["kind"]
        counts[k] = counts.get(k, 0) + 1
        size = max(f["w"], f["h"])
        if k == "ghost":
            put(out, snowman_head(size * 0.4), f["x"], f["y"], m)
        elif k == "pumpkin":
            put(out, bauble(size * 0.4), f["x"], f["y"], m)
        elif k == "bat":
            put(out, holly(size * 0.95, rnd.uniform(-25, 25)), f["x"], f["y"], m)
        elif k == "spider":
            put(out, snowflake(size * 0.42), f["x"], f["y"], m)
        elif k == "candy":
            put(out, candy_cane(size * 0.85, rnd.uniform(-30, 30)), f["x"], f["y"], m)
        elif k == "dot":
            r = max(1.5, math.sqrt(f["area"] / math.pi) * 0.8)
            dd = Image.new("RGBA", (int(r * 2 * SS + 4), int(r * 2 * SS + 4)), (0, 0, 0, 0))
            ImageDraw.Draw(dd).ellipse([2, 2, r * 2 * SS + 2, r * 2 * SS + 2], fill=rgb8(SNOW, 0.9))
            put(out, dd, f["x"], f["y"], m)
    img[m] = np.clip(out[m], 0, 1)
    return counts


def recolour_leather(orig, m, target, keep_dark=0.0):
    """New leather colour with the old one's light and grain."""
    L = lum(orig)
    mean = L[m].mean()
    k = (np.clip(L / max(mean, 1e-3), 0, 4) ** 0.75)[..., None]  # a little flatter than the old leather
    col = np.array(target)[None, None, :] * k
    return np.clip(col, 0, 1)


def cover_box(m):
    """The big island of a book cover mask: (x0, y0, x1, y1)."""
    lab, n = nd.label(m)
    sizes = nd.sum(m, lab, range(1, n + 1))
    i = int(np.argmax(sizes)) + 1
    sl = nd.find_objects(lab)[i - 1]
    return sl[1].start, sl[0].start, sl[1].stop, sl[0].stop, lab == i


def paint_book1(img, orig, m):
    """The witch book -> red leather, a Christmas tree picture, NOEL. Its cover lies sideways: up = +x."""
    x0, y0, x1, y1, cov = cover_box(m)
    out = img.copy()
    leather = recolour_leather(orig, cov, (0.42, 0.05, 0.06))
    out[cov] = leather[cov]
    H = y1 - y0
    front = (y0 + int(0.55 * H), y1)  # the front cover is the lower part (the back is above the dark spine band)
    fy0, fy1 = front
    L = lum(orig)
    yy, xx = np.mgrid[0:2048, 0:2048].astype(float)
    # the old title (WITCH, cream letters along the top edge, and the witch hat's tip) goes first: NOEL is shorter
    band = cov & (xx >= x1 - 40) & (yy >= fy0)
    med = np.median(L[band])
    letters = nd.binary_dilation(band & ((L > med * 1.4) | (L < med * 0.7)), iterations=2) & band  # + the hat tip
    back = cov & (yy > y0 + 6) & (yy < fy0 - 6)  # plain leather
    out = wipe(out, letters, cov & ~letters, back, 11, (x0, y0, x1, y1))
    # the picture's spot: wipe the witch to leather, then a gold frame and a tree
    pic = np.zeros_like(cov)
    pic[fy0 + 4:fy1 - 4, x0 + 3:x1 - 34] = True
    pic &= cov
    out = wipe(out, pic, cov & ~pic, back, 13, (x0, y0, x1, y1))
    px0, px1, py0, py1 = x0 + 8, x1 - 40, fy0 + 10, fy1 - 10
    frame = np.zeros_like(cov)
    frame[py0:py1, px0:px1] = True
    inner = np.zeros_like(cov)
    inner[py0 + 3:py1 - 3, px0 + 3:px1 - 3] = True
    out[frame & ~inner & cov] = GOLD
    sky = inner & cov
    t = np.clip((xx - px0) / max(1, px1 - px0), 0, 1)  # up = +x: night sky light at the top
    skycol = np.stack([0.05 + 0.10 * t, 0.10 + 0.16 * t, 0.22 + 0.22 * t], -1)
    out[sky] = skycol[sky]
    rnd = random.Random(9)
    for k in range(18):
        sx, sy = rnd.uniform(px0 + 4, px1 - 4), rnd.uniform(py0 + 4, py1 - 4)
        put(out, snowflake(rnd.uniform(1.6, 3.0), SNOW, SNOW), sx, sy, sky)
    # snowy ground on the picture's bottom (the -x side)
    ground = sky & (xx < px0 + 0.18 * (px1 - px0) + 3 * np.sin(yy / 9.0))
    out[ground] = (0.88, 0.92, 0.98)
    put(out, tree((px1 - px0) * 0.8, 90), px0 + 0.52 * (px1 - px0), (py0 + py1) / 2, sky)
    # the title along the right edge, like WITCH: NOEL
    put(out, text("NOEL", 25, CREAM, 90), x1 - 18, (fy0 + fy1) / 2, cov)
    img[cov] = np.clip(out[cov], 0, 1)


def paint_book2(img, orig, m):
    """The spider book -> green leather, a snowflake, SNOW: FRIEND OR FOE? (up = +x)."""
    x0, y0, x1, y1, cov = cover_box(m)
    out = img.copy()
    h, s, v = hsv(orig)
    leather = recolour_leather(orig, cov, (0.10, 0.32, 0.16))
    out[cov] = leather[cov]
    H = y1 - y0
    fy0 = y0 + int(0.55 * H)
    # wipe the spider and the old title on the front cover (dark print on purple); the thin legs are only a little
    # darker than the leather around them (its 15-texel median)
    front = cov.copy()
    front[:fy0] = False
    L = lum(orig)
    bg = np.zeros_like(L)
    bg[y0:y1, x0:x1] = nd.median_filter(L[y0:y1, x0:x1], size=15)
    ink = front & ((v < 0.32) | (L < bg - 0.035))
    ink = nd.binary_dilation(ink, iterations=2) & front
    out = wipe(out, ink, cov & ~ink, front & ~ink, 12, (x0, y0, x1, y1))
    W = x1 - x0
    put(out, snowflake(0.2 * W, SNOW, (0.02, 0.10, 0.05)), x0 + 0.42 * W, fy0 + 0.47 * (y1 - fy0), cov)
    put(out, text("SNOW:", 20, CREAM, 90), x0 + 0.86 * W, fy0 + 0.45 * (y1 - fy0), cov)
    put(out, text("FRIEND OR FOE?", 10, CREAM, 90), x0 + 0.72 * W, fy0 + 0.52 * (y1 - fy0), cov)
    img[cov] = np.clip(out[cov], 0, 1)


def paint_book3(img, orig, m):
    """The pumpkin book -> a winter cover: pale blue snow, snowflakes, a snowman head where each pumpkin was.
    Its pictures lie sideways the other way: up = -x."""
    x0, y0, x1, y1, cov = cover_box(m)
    out = img.copy()
    L = lum(orig)
    yy, xx = np.mgrid[0:2048, 0:2048].astype(float)
    t = np.clip((x1 - xx) / max(1, x1 - x0), 0, 1)  # 0 at the bottom of the pictures (+x), 1 at the top
    bg = np.stack([0.62 + 0.25 * t, 0.74 + 0.2 * t, 0.90 + 0.08 * t], -1)
    grain = (L - nd.gaussian_filter(L, 2.0))[..., None]
    out[cov] = np.clip(bg[cov] + grain[cov] * 0.6, 0, 1)
    # the spine band in the middle stays darker
    H = y1 - y0
    mid = cov & (yy > y0 + 0.47 * H) & (yy < y0 + 0.53 * H)
    out[mid] = np.clip(out[mid] * 0.55, 0, 1)
    rnd = random.Random(12)
    for k in range(26):
        sx, sy = rnd.uniform(x0 + 4, x1 - 4), rnd.uniform(y0 + 4, y1 - 4)
        put(out, snowflake(rnd.uniform(1.5, 3.2), SNOW, (0.5, 0.6, 0.8)), sx, sy, cov)
    W = x1 - x0
    for cyy in (y0 + 0.25 * H, y0 + 0.75 * H):
        # a snowy hill under it (the +x side is the bottom)
        hill = cov & ((xx - (x1 + 0.35 * W)) ** 2 / (0.62 * W) ** 2 + (yy - cyy) ** 2 / (0.6 * H) ** 2 < 1)
        hill &= np.abs(yy - cyy) < 0.24 * H
        out[hill] = np.clip(np.array((0.93, 0.96, 1.0)) + grain[hill] * 0.4, 0, 1)
        head = snowman_head(0.26 * W).rotate(90, resample=Image.BICUBIC)
        put(out, head, x0 + 0.55 * W, cyy, cov)
    img[cov] = np.clip(out[cov], 0, 1)


def paint_hat(img, orig, m):
    """Candy-corn stripes -> candy-cane: the orange stripes red, the yellow ones white."""
    h, s, v = hsv(orig)
    L = lum(orig)
    region = nd.binary_dilation(m, iterations=3)
    # stripes by hue: deeper orange (h < 32) vs yellow-orange
    red_w = smooth(-(h - 30), -4, 4) * (s > 0.3)
    shade = (v / max(v[m].mean(), 1e-3))[..., None]
    red = np.array((0.80, 0.07, 0.09))[None, None, :] * shade
    white = np.array((0.98, 0.96, 0.94))[None, None, :] * np.clip(shade * 0.95, 0, 1.05)
    col = red * red_w[..., None] + white * (1 - red_w[..., None])
    img[region] = np.clip(col[region], 0, 1)


def main():
    orig = np.asarray(Image.open(ATLAS).convert("RGB")).astype(float) / 255.0
    img = np.asarray(Image.open(ATLAS_XMAS).convert("RGB")).astype(float) / 255.0
    masks = load_masks()
    paint_rug(img, orig, masks["rug"])
    print("rug done")
    print("sheet", paint_cloth(img, orig, masks["sheet"], 1))
    print("pillow", paint_cloth(img, orig, masks["pillow"], 2))
    paint_book1(img, orig, masks["book1"])
    paint_book2(img, orig, masks["book2"])
    paint_book3(img, orig, masks["book3"])
    paint_hat(img, orig, masks["hat"])
    print("books, hat done")
    Image.fromarray((np.clip(img, 0, 1) * 255 + 0.5).astype(np.uint8), "RGB").save(ATLAS_XMAS)
    print("wrote", ATLAS_XMAS)
    if "--preview" in sys.argv:
        import os
        os.makedirs(PREVIEW, exist_ok=True)
        A = Image.open(ATLAS).convert("RGB")
        X = Image.open(ATLAS_XMAS).convert("RGB")
        for name, box in (("rug", (40, 1020, 465, 1440)), ("sheet", (600, 1480, 1060, 2048)),
                          ("cloth", (990, 880, 1750, 1500)), ("books", (600, 380, 800, 680)),
                          ("books23", (1040, 1480, 1345, 1720)), ("hat", (1590, 1340, 1720, 1420))):
            a, x = A.crop(box), X.crop(box)
            sc = max(1, int(560 / max(a.size)))
            a, x = a.resize((a.size[0] * sc, a.size[1] * sc), Image.LANCZOS), x.resize((x.size[0] * sc, x.size[1] * sc), Image.LANCZOS)
            sheet = Image.new("RGB", (a.size[0] * 2 + 12, a.size[1]), (20, 20, 20))
            sheet.paste(a, (0, 0))
            sheet.paste(x, (a.size[0] + 12, 0))
            sheet.save(PREVIEW + f"print_{name}.png")
        print("previews in", PREVIEW)


if __name__ == "__main__":
    main()

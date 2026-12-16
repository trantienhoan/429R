# The 2 holiday jigsaw pictures, step 2 (step 1 is holiday_jigsaw.py, the Blender renders): paints each picture around
# its render, in the Christmas prints' look (Exports/Xmas/tools/compose_paintings.py, whose helpers it uses).
#   1 "Surprise!": a warm fireside gold-to-red glow, a "ta-da" sunburst from the open present, Christmas lights out of
#     focus, a snowy floor, confetti and snow falling.
#   2 "Tangled": a snowy night (teal to deep blue), coloured lights out of focus, a snowy floor, every bulb glowing,
#     snow falling.
#   uv run --python 3.12 --no-project --with pillow --with numpy python -I holiday_compose.py
# Writes Exports/Puzzle_Pictures/Holiday/holiday_<n>.png (1, 2: 1024 x 1024; 3, 4: 2048 x 1154, see below).
#   An argument picks the pictures: holiday_compose.py 3,4
import json
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = "C:/Github_Repository/429R/"
HERE = REPO + "Exports/Puzzle_Pictures/Holiday/"
sys.path.insert(0, REPO + "Exports/Xmas/tools")
import compose_paintings as CP  # noqa: E402  (helpers only; its main() runs only as a script)

S = CP.S
ramp, smooth, blur, layer, over, value_noise = CP.ramp, CP.smooth, CP.blur, CP.layer, CP.over, CP.value_noise

LOOKS = {
    1: dict(bg=CP.BG, lights=CP.LIGHTS, outline=CP.OUTLINE, rim=(1.0, 0.75, 0.45),
            floor=[(0.0, (1.0, 0.93, 0.84)), (0.45, (0.92, 0.74, 0.70)), (1.0, (0.52, 0.30, 0.36))],
            shadow=(0.35, 0.62, 0.58)),
    2: dict(bg=[(0.0, (0.62, 0.86, 0.92)), (0.22, (0.30, 0.58, 0.74)), (0.5, (0.12, 0.26, 0.50)),
                (0.8, (0.05, 0.10, 0.28)), (1.0, (0.02, 0.04, 0.14))],
            lights=[(1.0, 0.35, 0.3), (0.35, 1.0, 0.5), (0.4, 0.6, 1.0), (1.0, 0.85, 0.35), (1.0, 0.95, 0.9)],
            outline=(0.03, 0.06, 0.16), rim=(0.75, 0.92, 1.0), snow_outline=(0.3, 0.4, 0.64),
            floor=[(0.0, (0.97, 0.99, 1.0)), (0.45, (0.76, 0.86, 0.96)), (1.0, (0.30, 0.40, 0.62))],
            shadow=(0.45, 0.55, 0.8)),
}


def compose(n):
    L = LOOKS[n]
    sub = Image.open(HERE + f"subject_{n}.png").convert("RGBA")
    marks = json.load(open(HERE + f"subject_{n}.json", encoding="utf-8"))
    rnd = random.Random(300 + n)
    a = np.asarray(sub).astype(np.float64) / 255.0
    rgb_s, al_s = a[..., :3], a[..., 3]
    bottom, left, right, front, top = [np.array(p) for p in marks["base"]]
    cx = bottom[0]
    cy = (bottom[1] + top[1]) / 2
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float64)

    # 1 the glow behind
    d = np.sqrt(((xx - cx) / S) ** 2 + ((yy - cy) / S * 1.1) ** 2)
    img = ramp(d / 0.8, L["bg"])
    img = img * (0.92 + 0.16 * value_noise((S, S), 64, n)[..., None])
    if n == 2:  # a moon and stars in the night sky (so the top corners differ)
        img = moon(img, 150.0, 138.0, 54.0)
        srnd = random.Random(77)
        for k in range(46):
            x, y, r = srnd.uniform(0, S), srnd.uniform(0, S * 0.55), srnd.uniform(1.2, 2.8)
            if math.hypot(x - 150, y - 138) < 90:
                continue
            img = over(img, (1.0, 1.0, 0.95), layer(lambda dr: dr.ellipse([x - r, y - r, x + r, y + r], fill=255), 0.6)
                       * srnd.uniform(0.5, 0.95))

    # 2 "ta-da": a soft sunburst from the open present (1 only)
    if "pop" in marks:
        px, py = marks["pop"][0]
        ang = np.arctan2(yy - py, xx - px)
        rays = (np.sin(ang * 14) > 0.15).astype(np.float64)
        rays = blur(rays, 2.0) * smooth(np.sqrt((xx - px) ** 2 + (yy - py) ** 2) / S, 0.08, 0.3)
        img = img + np.array([1.0, 0.85, 0.5])[None, None, :] * rays[..., None] * 0.16

    # 3 lights out of focus
    for k in range(38 if n == 1 else 26):
        r = rnd.uniform(10, 48)
        x, y = rnd.uniform(0, S), rnd.uniform(0, S * 0.72)
        if n == 2 and math.hypot(x - 150, y - 138) < 130:
            continue
        col = L["lights"][k % len(L["lights"])]
        m = layer(lambda dr: dr.ellipse([x - r, y - r, x + r, y + r], fill=255), blur_r=r * 0.18)
        img = img + np.array(col)[None, None, :] * m[..., None] * rnd.uniform(0.10, 0.30)
    img = np.clip(img, 0, 1)

    # 4 the snowy floor (2: far snowy hills with pines behind it)
    hy = bottom[1] - 0.04 * S
    if n == 2:
        img, far = hills(img, lambda x: hy + 0.10 * S * ((x - cx) / S) ** 2 * 4 - 40, 46, (140, 63), (0.40, 0.55, 0.78),
                         31, 2.5)
        img = pines(img, far, 20, 46, 110, (0.05, 0.11, 0.25), 33, snow=(0.80, 0.88, 0.97))
    curve = hy + 0.10 * S * ((xx - cx) / S) ** 2 * 4
    floor = smooth(yy - curve, -6, 6)
    fl_t = np.clip(np.sqrt(((xx - cx) / S) ** 2 * 1.4 + ((yy - bottom[1]) / S) ** 2 * 2.2) / 0.62, 0, 1)
    floor_col = ramp(fl_t, L["floor"]) * (0.94 + 0.10 * value_noise((S, S), 22, 7 + n)[..., None])
    img = over(img, floor_col, floor)
    hw = abs(right[0] - left[0]) * 0.5 * 1.0
    sh = layer(lambda dr: dr.ellipse([cx - hw, bottom[1] - hw * 0.12, cx + hw, bottom[1] + hw * 0.15], fill=255), 14)
    img = img * (1 - sh[..., None] * 0.55 * (1 - np.array(L["shadow"]))[None, None, :])
    for x, y, hw2 in marks.get("shadows", []):  # under the presents
        sh2 = layer(lambda dr: dr.ellipse([x - hw2, y - hw2 * 0.18, x + hw2, y + hw2 * 0.22], fill=255), 8)
        img = img * (1 - sh2[..., None] * 0.5 * (1 - np.array(L["shadow"]))[None, None, :])
    if n == 2:  # sparkles on the mound
        for k in range(26):
            x = rnd.uniform(20, S - 20)
            y = hy + 0.10 * S * ((x - cx) / S) ** 2 * 4 + rnd.uniform(25, 190)
            r = rnd.uniform(4, 8)
            img = over(img, (1, 1, 1), layer(lambda dr: [dr.line([(x - r, y), (x + r, y)], fill=255, width=2),
                                                        dr.line([(x, y - r), (x, y + r)], fill=255, width=2)], 0.6) * 0.75)

    # 5 the render: a painted outline (light round the snow lumps), whiter snow, a rim light from the glow behind
    sm = snow_parts(n, al_s.shape)
    if sm.any():  # the snow lumps sit on the mound: a soft shadow just under each
        drop = np.roll(blur(sm, 4), 7, axis=0) * (1 - al_s)
        img = img * (1 - drop[..., None] * 0.5 * (1 - np.array(L["shadow"]))[None, None, :])
    img, rgb_s = outline_and_snow(img, rgb_s, al_s, sm, L["outline"], L.get("snow_outline", (0.4, 0.5, 0.7)))
    mx, mn = rgb_s.max(-1), rgb_s.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-6)
    snowy = (smooth(0.22 - sat, 0.0, 0.10) * smooth(mx, 0.35, 0.55))[..., None]
    rgb_s = rgb_s * (1 - snowy) + (1 - (1 - rgb_s) ** 1.3) * snowy
    warm = np.clip(rgb_s * (np.array([1.16, 1.10, 1.02]) if n == 1 else np.array([1.04, 1.08, 1.14])) + 0.05, 0, 1)
    edge = np.clip(al_s - blur(al_s, 6) * 1.0, 0, 1) * 2.2
    warm = warm * (1 - edge[..., None] * 0.5) + np.array(L["rim"]) * edge[..., None] * 0.5
    img = over(img, warm, al_s)

    # 6 glowing bulbs (2)
    for g in marks.get("glows", []):
        gx, gy, gr = g[0], g[1], max(6.0, g[2])
        col = np.array(g[3:6])
        dd = np.sqrt((xx - gx) ** 2 + (yy - gy) ** 2) / (gr * 1.5)
        img = img + col[None, None, :] * np.exp(-dd ** 2 * 2.0)[..., None] * 0.55
        img = img + np.array([1.0, 1.0, 0.9])[None, None, :] * (np.exp(-dd ** 2 * 14) * 0.5)[..., None]
    img = np.clip(img, 0, 1)

    # 7 confetti falling (1)
    if n == 1:
        cols = [(0.95, 0.15, 0.12), (1.0, 0.82, 0.25), (0.15, 0.7, 0.3), (0.3, 0.5, 1.0), (1.0, 1.0, 1.0)]
        for k in range(70):
            x, y = rnd.uniform(0, S), rnd.uniform(0, S * 0.85)
            w, h, t = rnd.uniform(8, 16), rnd.uniform(4, 8), rnd.uniform(0, math.pi)
            pts = [(x + math.cos(t) * dx - math.sin(t) * dy, y + math.sin(t) * dx + math.cos(t) * dy)
                   for dx, dy in ((-w, -h), (w, -h), (w, h), (-w, h))]
            m = layer(lambda dr: dr.polygon(pts, fill=255), 0.8)
            img = over(img, cols[k % len(cols)], m * rnd.uniform(0.7, 0.95))

    # 8 falling snow and a few star flakes
    snow = Image.new("L", (S, S), 0)
    dsn = ImageDraw.Draw(snow)
    for k in range(80 if n == 1 else 130):
        x, y, r = rnd.uniform(0, S), rnd.uniform(0, S * 0.92), rnd.uniform(2.0, 6.5)
        dsn.ellipse([x - r, y - r, x + r, y + r], fill=int(rnd.uniform(140, 255)))
    for k in range(10):
        x, y, r = rnd.uniform(40, S - 40), rnd.uniform(30, S * 0.6), rnd.uniform(9, 16)
        for j in range(3):
            ang = math.pi * j / 3 + 0.3
            dsn.line([(x - math.cos(ang) * r, y - math.sin(ang) * r), (x + math.cos(ang) * r, y + math.sin(ang) * r)],
                     fill=235, width=3)
    img = over(img, (1.0, 0.99, 0.97), np.asarray(snow.filter(ImageFilter.GaussianBlur(1.3))) / 255.0 * 0.9)

    # 9 vignette and a little canvas grain
    dv = np.sqrt(((xx - S / 2) / S) ** 2 + ((yy - S / 2) / S) ** 2)
    img = img * (1 - 0.4 * smooth(dv, 0.42, 0.75))[..., None]
    grain = blur(np.random.default_rng(n).random((S, S)), 1.2) - 0.5
    img = np.clip(img + grain[..., None] * 0.05, 0, 1)
    out = Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGB")
    out.save(HERE + f"holiday_{n}.png")
    print("picture", n, HERE + f"holiday_{n}.png")
    return out


# ------------------------------------------------------------------------------------------------ the big jigsaw (wide)
# 3 "Snowball Fight": a lilac dusk, a moon, snowy hills and pines, a string of Christmas lights across the top, streaks
#   behind the snowballs. 4 "Sled Ride": a sunny winter day, mountains and pines, the snowy slope with sled tracks,
#   speed lines. Both 2048 x 1154 (the big jigsaw's 2.75 x 1.55 m).
W, H = 2048, 1154
BULB_COLS = [(1.0, 0.3, 0.25), (0.3, 1.0, 0.45), (0.35, 0.6, 1.0), (1.0, 0.82, 0.3), (1.0, 0.5, 0.85)]


def wlayer(draw_fn, blur_r=0.0, size=None):
    w, h = size or (W, H)
    im = Image.new("L", (w, h), 0)
    draw_fn(ImageDraw.Draw(im))
    if blur_r:
        im = im.filter(ImageFilter.GaussianBlur(blur_r))
    return np.asarray(im).astype(np.float64) / 255.0


def floor_y(marks, x):
    (x0, y0), (x1, y1) = marks["floor"]
    return y0 + (y1 - y0) * (x - x0) / (x1 - x0)


def taper(dr, x0, y0, x1, y1, w0, w1, fill=255):
    """A tapered stroke from (x0, y0) (width w0) to (x1, y1) (width w1)."""
    d = math.hypot(x1 - x0, y1 - y0) or 1.0
    nx, ny = -(y1 - y0) / d, (x1 - x0) / d
    dr.polygon([(x0 + nx * w0 / 2, y0 + ny * w0 / 2), (x1 + nx * w1 / 2, y1 + ny * w1 / 2),
                (x1 - nx * w1 / 2, y1 - ny * w1 / 2), (x0 - nx * w0 / 2, y0 - ny * w0 / 2)], fill=fill)


def hills(img, base, amp, waves, col, seed, blur_r=2.0, alpha=1.0):
    h_, w_ = img.shape[:2]
    rnd = random.Random(seed)
    ph = [rnd.uniform(0, 6.3) for _ in waves]
    pts = [(0, h_)]
    for x in range(0, w_ + 16, 16):
        y = base(x) - amp * (0.6 + 0.4 * sum(math.sin(x / w + p) * (1 / (k + 1)) for k, (w, p) in enumerate(zip(waves, ph))))
        pts.append((x, y))
    pts.append((w_, h_))
    return over(img, col, wlayer(lambda dr: dr.polygon(pts, fill=255), blur_r, (w_, h_)) * alpha), pts


def pines(img, line_pts, n, hmin, hmax, col, seed, snow=None):
    h_, w_ = img.shape[:2]
    rnd = random.Random(seed)
    xs, ys = zip(*line_pts[1:-1])
    m = np.zeros((h_, w_))
    ms = np.zeros((h_, w_))
    for k in range(n):
        x = rnd.uniform(0, w_)
        y = float(np.interp(x, xs, ys)) + rnd.uniform(4, 14)
        h = rnd.uniform(hmin, hmax)
        w = h * rnd.uniform(0.36, 0.46)
        def tree(dr, x=x, y=y, h=h, w=w):
            for t in range(3):
                top = y - h * (0.42 + 0.29 * t)
                dr.polygon([(x - w * (1 - 0.24 * t) / 2, y - h * 0.3 * t), (x, top - h * 0.18),
                            (x + w * (1 - 0.24 * t) / 2, y - h * 0.3 * t)], fill=255)
            dr.rectangle([x - w * 0.06, y - h * 0.05, x + w * 0.06, y + h * 0.06], fill=255)
        m = np.maximum(m, wlayer(tree, 1.0, (w_, h_)))
        if snow is not None:
            ms = np.maximum(ms, wlayer(lambda dr, x=x, y=y, h=h, w=w: dr.polygon(
                [(x - w * 0.14, y - h * 0.95 + h * 0.13), (x, y - h * 1.04), (x + w * 0.14, y - h * 0.95 + h * 0.13)],
                fill=255), 1.0, (w_, h_)))
    img = over(img, col, m)
    if snow is not None:
        img = over(img, snow, ms * 0.9)
    return img


def moon(img, mx, my, r):
    """A full moon with a soft glow and a few grey patches."""
    h_, w_ = img.shape[:2]
    yy, xx = np.mgrid[0:h_, 0:w_].astype(np.float64)
    dd = np.sqrt((xx - mx) ** 2 + (yy - my) ** 2)
    img = img + np.array([1.0, 0.93, 0.78])[None, None, :] * np.exp(-(dd / (r * 4.2)) ** 2)[..., None] * 0.35
    img = over(img, (1.0, 0.97, 0.88), wlayer(lambda dr: dr.ellipse([mx - r, my - r, mx + r, my + r], fill=255), 1.5,
                                              (w_, h_)))
    spots = ((-0.42, -0.25, 0.3), (0.2, 0.18, 0.24), (-0.25, 0.42, 0.18))
    img = over(img, (0.88, 0.84, 0.74), wlayer(lambda dr: [dr.ellipse([mx + (ox - rr) * r, my + (oy - rr) * r, mx + (ox + rr) * r,
                                                                       my + (oy + rr) * r], fill=255) for ox, oy, rr in spots],
                                               2.5, (w_, h_)) * 0.55)
    return img


def snow_parts(n, shape):
    """Where the render shows its snow lumps (subject_<n>_snow.png from holiday_jigsaw.py: red = snow), 0..1."""
    path = HERE + f"subject_{n}_snow.png"
    if not os.path.exists(path):
        return np.zeros(shape)
    m = np.asarray(Image.open(path).convert("RGBA")).astype(np.float64) / 255.0
    return m[..., 0] * m[..., 3]


def outline_and_snow(img, rgb_s, al_s, snow_m, outline, snow_outline):
    """The painted outline under the render: dark round the characters, light and soft round the snow lumps (a dark
    one made them look like rocks); the snow lumps themselves made white."""
    hard = (al_s > 0.5).astype(np.uint8) * 255
    grown = np.asarray(Image.fromarray(hard, "L").filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(1.6))) / 255.0
    w = np.clip(blur(snow_m, 5) / np.maximum(blur(al_s, 5), 1e-3), 0, 1)
    col = np.array(outline)[None, None, :] * (1 - w[..., None]) + np.array(snow_outline)[None, None, :] * w[..., None]
    img = over(img, col, grown * (0.9 - 0.66 * w))
    # snow: blue underneath to white on top, by the render's own light, its facets blurred away
    t = np.clip((rgb_s.mean(-1) - 0.28) / 0.56, 0, 1)
    sc = ramp(t, [(0.0, (0.42, 0.52, 0.76)), (0.5, (0.76, 0.84, 0.96)), (1.0, (0.99, 0.99, 1.0))])
    k = np.maximum(blur(snow_m, 2.2), 1e-3)
    sc = np.stack([blur(sc[..., c] * snow_m, 2.2) for c in range(3)], -1) / k[..., None]
    rgb_s = rgb_s * (1 - snow_m[..., None]) + np.clip(sc, 0, 1) * snow_m[..., None]
    return img, rgb_s


def cabin(img, cx, cy):
    """A little log cabin far off on the hill: snow on the roof, warm windows, smoke from the chimney."""
    img = over(img, (0.40, 0.23, 0.13), wlayer(lambda dr: dr.rectangle([cx - 55, cy - 52, cx + 55, cy], fill=255), 0.8))
    img = over(img, (0.27, 0.14, 0.07), wlayer(lambda dr: [dr.line([(cx - 55, cy - 52 + k * 10), (cx + 55, cy - 52 + k * 10)],
                                                                   fill=255, width=2) for k in range(1, 6)], 0.5) * 0.55)
    wins = [(cx - 36, cy - 38, cx - 16, cy - 20), (cx + 16, cy - 38, cx + 36, cy - 20)]
    glow = wlayer(lambda dr: [dr.rectangle(w_, fill=255) for w_ in wins], 14)
    img = np.clip(img + np.array([1.0, 0.72, 0.32])[None, None, :] * glow[..., None] * 0.9, 0, 1)
    img = over(img, (1.0, 0.86, 0.48), wlayer(lambda dr: [dr.rectangle(w_, fill=255) for w_ in wins], 0.6))
    img = over(img, (0.24, 0.12, 0.06), wlayer(lambda dr: dr.rectangle([cx - 7, cy - 32, cx + 7, cy], fill=255), 0.6))
    img = over(img, (0.46, 0.34, 0.3), wlayer(lambda dr: dr.rectangle([cx + 22, cy - 100, cx + 38, cy - 64], fill=255), 0.6))
    roof = [(cx - 74, cy - 46), (cx, cy - 98), (cx + 74, cy - 46)]
    img = over(img, (0.55, 0.63, 0.8), wlayer(lambda dr: dr.polygon([(x, y + 7) for x, y in roof], fill=255), 1.0))
    img = over(img, (0.97, 0.98, 1.0), wlayer(lambda dr: dr.polygon(roof, fill=255), 1.0))
    for k in range(6):
        sx, sy, r = cx + 30 - k * 15, cy - 112 - k * 26, 9 + k * 5
        img = over(img, (0.95, 0.96, 1.0), wlayer(lambda dr: dr.ellipse([sx - r, sy - r, sx + r, sy + r], fill=255), 3 + k)
                   * (0.72 - k * 0.1))
    return img


def groove(img, pts, w, a):
    """A sled track in the snow: a blue groove with a white lip above it."""
    img = over(img, (0.58, 0.69, 0.9), wlayer(lambda dr: dr.line(pts, fill=255, width=w), 1.4) * a)
    hi = [(x, y - w * 0.6) for x, y in pts]
    return over(img, (1.0, 1.0, 1.0), wlayer(lambda dr: dr.line(hi, fill=255, width=max(2, w // 3)), 1.0) * a * 0.9)


def christmas_lights(img, seed, y0=34, sag=70, scallops=3):
    rnd = random.Random(seed)
    span = W / scallops
    wire = []
    for x in range(-10, W + 11, 6):
        u = ((x % span) / span) * 2 - 1
        wire.append((x, y0 + sag * (1 - u * u)))
    img = over(img, (0.05, 0.12, 0.08), wlayer(lambda dr: dr.line(wire, fill=255, width=5), 0.8))
    glow = Image.new("RGB", (W, H), (0, 0, 0))
    bulbs = Image.new("RGB", (W, H), (0, 0, 0))
    mask = Image.new("L", (W, H), 0)
    dg, db, dm = ImageDraw.Draw(glow), ImageDraw.Draw(bulbs), ImageDraw.Draw(mask)
    k = 0
    for i in range(0, len(wire), 13):
        x, y = wire[i]
        a = rnd.uniform(-0.35, 0.35)
        c = BULB_COLS[k % len(BULB_COLS)]
        k += 1
        cx, cy = x + math.sin(a) * 18, y + math.cos(a) * 18
        rgb = tuple(int(v * 255) for v in c)
        dg.ellipse([cx - 26, cy - 26, cx + 26, cy + 26], fill=rgb)
        pts = [(cx + math.cos(t) * 9 * math.cos(a) - math.sin(t) * 14 * math.sin(a),
                cy + math.cos(t) * 9 * math.sin(a) + math.sin(t) * 14 * math.cos(a)) for t in np.linspace(0, 6.28, 20)]
        db.polygon(pts, fill=tuple(int(min(255, v * 255 * 0.6 + 100)) for v in c))
        dm.polygon(pts, fill=255)
        db.rectangle([x - 5, y - 2, x + 5, y + 8], fill=(30, 60, 40))
        dm.rectangle([x - 5, y - 2, x + 5, y + 8], fill=255)
    g = np.asarray(glow.filter(ImageFilter.GaussianBlur(16))).astype(np.float64) / 255.0
    img = np.clip(img + g * 0.85, 0, 1)
    img = over(img, np.asarray(bulbs).astype(np.float64) / 255.0, np.asarray(mask.filter(ImageFilter.GaussianBlur(0.8))) / 255.0)
    return img


def compose_wide(n):
    sub = Image.open(HERE + f"subject_{n}.png").convert("RGBA")
    marks = json.load(open(HERE + f"subject_{n}.json", encoding="utf-8"))
    rnd = random.Random(500 + n)
    a = np.asarray(sub).astype(np.float64) / 255.0
    rgb_s, al_s = a[..., :3], a[..., 3]
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float64)
    fy = floor_y(marks, xx)
    (fx0, fy0), (fx1, fy1) = marks["floor"]
    ang = math.atan2(fy1 - fy0, fx1 - fx0)

    if n == 3:
        img = ramp(yy / H, [(0.0, (0.09, 0.09, 0.28)), (0.32, (0.30, 0.24, 0.52)), (0.6, (0.74, 0.48, 0.64)),
                            (0.78, (1.0, 0.76, 0.62)), (1.0, (1.0, 0.8, 0.66))])
        img = img * (0.94 + 0.10 * value_noise((H, W), 80, n)[..., None])
        # the moon and its glow
        mx, my = 1430.0, 150.0
        dd = np.sqrt((xx - mx) ** 2 + (yy - my) ** 2)
        img = img + np.array([1.0, 0.9, 0.75])[None, None, :] * np.exp(-(dd / 260) ** 2)[..., None] * 0.35
        img = over(img, (1.0, 0.97, 0.88), wlayer(lambda dr: dr.ellipse([mx - 62, my - 62, mx + 62, my + 62], fill=255), 1.5))
        img = over(img, (0.9, 0.86, 0.78), wlayer(lambda dr: [dr.ellipse([mx - 30 + dx, my - 18 + dy, mx - 8 + dx, my + 4 + dy], fill=255)
                                                         for dx, dy in ((0, 0), (40, 30), (10, 44))], 3) * 0.5)
        for k in range(60):  # stars
            x, y = rnd.uniform(0, W), rnd.uniform(0, H * 0.4)
            r = rnd.uniform(1.2, 2.6)
            img = over(img, (1, 1, 0.95), wlayer(lambda dr: dr.ellipse([x - r, y - r, x + r, y + r], fill=255), 0.6) * rnd.uniform(0.5, 0.9))
        img, far = hills(img, lambda x: floor_y(marks, x) - 170, 70, (230, 110, 61), (0.80, 0.70, 0.86), 3, 3.0)
        img = pines(img, far, 26, 40, 80, (0.42, 0.36, 0.58), 5, snow=(0.88, 0.82, 0.92))
        img, near = hills(img, lambda x: floor_y(marks, x) - 70, 40, (300, 140), (0.90, 0.84, 0.94), 7, 2.0)
        img = pines(img, near, 14, 90, 170, (0.22, 0.20, 0.42), 9, snow=(0.95, 0.93, 1.0))
        for k in range(30):  # bokeh lights in the dusk
            r = rnd.uniform(10, 34)
            x, y = rnd.uniform(0, W), rnd.uniform(H * 0.1, H * 0.65)
            m = wlayer(lambda dr: dr.ellipse([x - r, y - r, x + r, y + r], fill=255), r * 0.2)
            img = img + np.array(BULB_COLS[k % 5])[None, None, :] * m[..., None] * rnd.uniform(0.08, 0.2)
        floor_cols = [(0.0, (1.0, 0.96, 0.96)), (0.5, (0.90, 0.84, 0.95)), (1.0, (0.66, 0.58, 0.84))]
        outline, rim, tint, shadow_col = (0.10, 0.06, 0.22), (1.0, 0.82, 0.72), (1.06, 1.04, 1.08), (0.6, 0.55, 0.8)
    else:
        img = ramp(yy / H, [(0.0, (0.24, 0.50, 0.86)), (0.4, (0.55, 0.76, 0.96)), (0.62, (0.86, 0.92, 0.98)),
                            (1.0, (0.98, 0.95, 0.9))])
        img = img * (0.95 + 0.08 * value_noise((H, W), 90, n)[..., None])
        sx, sy = 1830.0, 120.0  # the sun's glow
        dd = np.sqrt((xx - sx) ** 2 + (yy - sy) ** 2)
        img = img + np.array([1.0, 0.92, 0.7])[None, None, :] * (np.exp(-(dd / 420) ** 2) * 0.45 + np.exp(-(dd / 90) ** 2) * 0.6)[..., None]
        for k in range(5):  # soft clouds
            cx, cy, cw = rnd.uniform(200, 1700), rnd.uniform(90, 300), rnd.uniform(160, 300)
            m = wlayer(lambda dr: [dr.ellipse([cx - cw + i * cw * 0.5, cy - cw * 0.22 - (i % 2) * 22, cx - cw * 0.3 + i * cw * 0.5,
                                               cy + cw * 0.12], fill=255) for i in range(3)], 14)
            img = over(img, (1.0, 1.0, 1.0), m * 0.55)
        horizon = lambda x: 640 - 0.03 * x
        rnd2 = random.Random(7)
        peaks = [(x, horizon(x) - rnd2.uniform(120, 300)) for x in np.linspace(-100, W + 100, 9)]
        pts = [(0, H)]
        for (x0, y0), (x1, y1) in zip(peaks, peaks[1:]):
            mid = ((x0 + x1) / 2, max(y0, y1) + rnd2.uniform(40, 110))
            pts += [(x0, y0), mid]
        pts += [peaks[-1], (W, H)]
        img = over(img, (0.66, 0.77, 0.92), wlayer(lambda dr: dr.polygon(pts, fill=255), 2.5))
        caps = wlayer(lambda dr: [dr.polygon([(x - 46, y + 52), (x, y), (x + 46, y + 52)], fill=255) for x, y in peaks], 2.0)
        img = over(img, (0.95, 0.97, 1.0), caps * 0.9)
        img, line = hills(img, horizon, 18, (210, 90), (0.88, 0.93, 0.99), 3, 2.0)
        img = pines(img, line, 34, 50, 120, (0.10, 0.30, 0.24), 11, snow=(0.94, 0.97, 1.0))
        img = cabin(img, 1720.0, horizon(1720.0) + 8)
        floor_cols = [(0.0, (1.0, 1.0, 1.0)), (0.5, (0.9, 0.94, 1.0)), (1.0, (0.72, 0.81, 0.95))]
        outline, rim, tint, shadow_col = (0.05, 0.10, 0.22), (1.0, 0.97, 0.88), (1.05, 1.06, 1.08), (0.55, 0.66, 0.88)
    img = np.clip(img, 0, 1)

    # the snowy ground under the floor line, a soft curve
    curve = fy + 0.04 * H * ((xx - W / 2) / W) ** 2 * 4
    ground = smooth(yy - curve, -5, 5)
    t = np.clip((yy - curve) / (H * 0.32), 0, 1)
    if n == 4:  # crisp snow: fine grain and broad soft light, no blotches
        gcol = ramp(t, floor_cols) * (1.0 + 0.035 * (value_noise((H, W), 7, 61) - 0.5)[..., None]
                                      + 0.07 * (value_noise((H, W), 160, 62) - 0.5)[..., None])
    else:
        gcol = ramp(t, floor_cols) * (0.95 + 0.08 * value_noise((H, W), 26, 20 + n)[..., None])
    img = over(img, gcol, ground)
    if n == 4:
        # soft drifts: a bright top and a blue shadow under it, turned with the slope
        for dx0, dy0, dw, dh in ((150, 760, 300, 40), (560, 1110, 420, 52), (1180, 1090, 380, 46), (1760, 1120, 470, 58),
                                 (880, 905, 260, 34), (1520, 1010, 300, 40), (300, 1020, 260, 36)):
            if dy0 < floor_y(marks, dx0) + 50:
                continue
            def ell(ox, oy, dx0=dx0, dy0=dy0, dw=dw, dh=dh):
                return [(dx0 + ox + math.cos(ang) * math.cos(q) * dw / 2 - math.sin(ang) * math.sin(q) * dh / 2,
                         dy0 + oy + math.sin(ang) * math.cos(q) * dw / 2 + math.cos(ang) * math.sin(q) * dh / 2)
                        for q in np.linspace(0, 6.28, 36)]
            top_m = wlayer(lambda dr: dr.polygon(ell(0, 0), fill=255), 9)
            low_m = wlayer(lambda dr: dr.polygon(ell(0, 13), fill=255), 11)
            img = over(img, (0.64, 0.74, 0.92), np.clip(low_m - top_m, 0, 1) * 0.55)
            img = over(img, (1.0, 1.0, 1.0), top_m * 0.6)
        # the sled's own tracks, each runner's line carried back up the hill; two older pairs lower down
        for x0, y0, x1, y1 in marks.get("runners", []):
            d = math.hypot(x1 - x0, y1 - y0)
            ux, uy = (x0 - x1) / d, (y0 - y1) / d
            reach = (x0 + 20) / max(0.2, -ux)
            img = groove(img, [(x0 + ux * reach * q, y0 + uy * reach * q + 4) for q in np.linspace(0, 1, 30)], 7, 0.6)
        for y00, amp, ph, a in ((700, 16, 0.0, 0.4), (965, 12, 1.0, 0.45)):
            for off in (-12, 12):
                img = groove(img, [(x, y00 + off + 0.237 * x + amp * math.sin(x / 190 + ph)) for x in np.linspace(-30, W + 30, 90)],
                             6, a)
        for k in range(70):  # sparkles on the snow
            x = rnd.uniform(0, W)
            y = floor_y(marks, x) + rnd.uniform(20, 560)
            r = rnd.uniform(4, 9)
            img = over(img, (1, 1, 1), wlayer(lambda dr: [dr.line([(x - r, y), (x + r, y)], fill=255, width=2),
                                                         dr.line([(x, y - r), (x, y + r)], fill=255, width=2)], 0.6) * 0.8)
    # contact shadows, turned with the ground (the sled's darker), and under each runner
    for k_, (x, y, hw) in enumerate(marks.get("shadows", [])):
        pts = [(x + math.cos(ang) * math.cos(t_) * hw - math.sin(ang) * math.sin(t_) * hw * 0.11,
                y + 10 + math.sin(ang) * math.cos(t_) * hw + math.cos(ang) * math.sin(t_) * hw * 0.11)
               for t_ in np.linspace(0, 6.28, 40)]
        sh = wlayer(lambda dr: dr.polygon(pts, fill=255), 16)
        img = img * (1 - sh[..., None] * (0.7 if n == 4 and k_ == 0 else 0.5) * (1 - np.array(shadow_col))[None, None, :])
    for x0, y0, x1, y1 in marks.get("runners", []):
        rs = wlayer(lambda dr: dr.line([(x0, y0 + 14), (x1, y1 + 14)], fill=255, width=22), 9)
        img = img * (1 - rs[..., None] * 0.6 * (1 - np.array(shadow_col))[None, None, :])

    # streaks behind the snowballs, speed lines behind the sled
    for x, y, r, dx, dy in marks.get("streaks", []):
        def st(dr, x=x, y=y, r=r, dx=dx, dy=dy):
            for off, L, w in ((-0.45, 200, 9), (0.0, 290, 12), (0.45, 220, 9)):
                px, py = -dy * r * off, dx * r * off
                taper(dr, x - dx * r * 1.1 + px, y - dy * r * 1.1 + py, x - dx * (r + L) + px, y - dy * (r + L) + py, w, 1)
        img = over(img, (1.0, 1.0, 1.0), wlayer(st, 1.2) * 0.75)
    for x, y, dx, dy in marks.get("speed", []):
        def sp(dr, x=x, y=y, dx=dx, dy=dy):
            for off, L, w in ((-22, 240, 7), (0, 330, 9), (24, 200, 6)):
                px, py = -dy * off, dx * off
                taper(dr, x + px, y + py, x - dx * L + px, y - dy * L + py, w, 1)
        img = over(img, (1.0, 1.0, 1.0), wlayer(sp, 1.2) * 0.7)

    # the render: outline (light round the snow lumps), whiter snow, a rim light
    img, rgb_s = outline_and_snow(img, rgb_s, al_s, snow_parts(n, al_s.shape), outline,
                                  (0.52, 0.63, 0.84) if n == 4 else (0.5, 0.45, 0.62))
    mx_, mn_ = rgb_s.max(-1), rgb_s.min(-1)
    sat = (mx_ - mn_) / np.maximum(mx_, 1e-6)
    snowy = (smooth(0.22 - sat, 0.0, 0.10) * smooth(mx_, 0.35, 0.55))[..., None]
    rgb_s = rgb_s * (1 - snowy) + (1 - (1 - rgb_s) ** 1.3) * snowy
    lit = np.clip(rgb_s * np.array(tint) + 0.05, 0, 1)
    edge = np.clip(al_s - blur(al_s, 6) * 1.0, 0, 1) * 2.2
    lit = lit * (1 - edge[..., None] * 0.45) + np.array(rim) * edge[..., None] * 0.45
    img = over(img, lit, al_s)

    if n == 3:
        img = christmas_lights(img, 77)
    if n == 4 and marks.get("front"):  # snow spraying up off the front of the sled
        fx, fy = marks["front"][0]
        spray = Image.new("L", (W, H), 0)
        ds = ImageDraw.Draw(spray)
        srnd = random.Random(9)
        for k in range(16):
            a_ = math.radians(srnd.uniform(-80, -8))
            ls = srnd.uniform(60, 200)
            taper(ds, fx + 12, fy - 4, fx + 12 + math.cos(a_) * ls, fy - 4 + math.sin(a_) * ls, srnd.uniform(8, 16), 2,
                  fill=int(srnd.uniform(140, 255)))
        ds.ellipse([fx - 20, fy - 40, fx + 120, fy + 18], fill=150)
        img = over(img, (1.0, 1.0, 1.0), np.asarray(spray.filter(ImageFilter.GaussianBlur(4))) / 255.0 * 0.65)

    # falling snow and a few star flakes
    snow = Image.new("L", (W, H), 0)
    dsn = ImageDraw.Draw(snow)
    for k in range(220 if n == 3 else 130):
        x, y, r = rnd.uniform(0, W), rnd.uniform(0, H * 0.95), rnd.uniform(2.0, 6.0)
        dsn.ellipse([x - r, y - r, x + r, y + r], fill=int(rnd.uniform(130, 255)))
    for k in range(16 if n == 3 else 8):
        x, y, r = rnd.uniform(40, W - 40), rnd.uniform(110, H * 0.6), rnd.uniform(9, 16)
        for j in range(3):
            an = math.pi * j / 3 + 0.3
            dsn.line([(x - math.cos(an) * r, y - math.sin(an) * r), (x + math.cos(an) * r, y + math.sin(an) * r)], fill=235, width=3)
    img = over(img, (1.0, 0.99, 0.97), np.asarray(snow.filter(ImageFilter.GaussianBlur(1.3))) / 255.0 * 0.9)

    dv = np.sqrt(((xx - W / 2) / W) ** 2 + ((yy - H / 2) / H) ** 2)
    img = img * (1 - 0.32 * smooth(dv, 0.45, 0.78))[..., None]
    grain = blur(np.random.default_rng(n).random((H, W)), 1.2) - 0.5
    img = np.clip(img + grain[..., None] * 0.05, 0, 1)
    out = Image.fromarray((img * 255 + 0.5).astype(np.uint8), "RGB")
    out.save(HERE + f"holiday_{n}.png")
    print("picture", n, HERE + f"holiday_{n}.png")
    return out


if __name__ == "__main__":
    for n in [int(a) for a in (sys.argv[1].split(",") if len(sys.argv) > 1 else "1,2,3,4".split(","))]:
        (compose if n <= 2 else compose_wide)(n)

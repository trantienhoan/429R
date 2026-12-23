# The 3 Christmas paintings, step 2 (step 1 is xmas_paintings.py, the Blender renders): paints each picture around
# its render - a warm fireside glow, soft Christmas lights, a snowy floor, an impact star, falling snow - and puts it
# on its canvas in the Christmas copy of the shared bedroom furniture atlas. Only the 3 canvases change; every other
# texel stays as in the Halloween atlas (many models only borrow colours from it).
#   uv run --python 3.12 --no-project --with pillow --with numpy python -I compose_paintings.py [--atlas]
# Writes Exports/Xmas/Pictures/paintings/painting_<n>.png (1024 px, to look at) and, with --atlas,
# Assets/Themes/Christmas/Textures/Furniture/Bedroom_Furniture_Set1_AlbedoTransparency_Xmas.png.
# 2026-12-22: the three paintings (Picture_Hang_1, _2, _3) are now the user's own pictures, put in by xmas_pictures.py.
# This script starts again from the Halloween atlas, so it takes them out: run xmas_pictures.py --apply after it.
import json
import math
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

REPO = "C:/Github_Repository/429R/"
PICS = REPO + "Exports/Xmas/Pictures/paintings/"
ATLAS = REPO + "Assets/M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png"
ATLAS_XMAS = REPO + "Assets/Themes/Christmas/Textures/Furniture/Bedroom_Furniture_Set1_AlbedoTransparency_Xmas.png"
S = 1024
PAD = 6  # atlas texels painted past each canvas edge (the mip-map bleed)

# shot -> the canvas it goes on (atlas pixels, top-left origin: x0, y0, x1, y1; from the models' UVs)
CANVAS = {
    1: ("Picture_Hang_3 (the jigsaw painting)", (1005.2, 265.2, 1204.9, 465.4)),
    2: ("Picture_Hang_2", (1291.1, 267.7, 1485.3, 462.3)),
    3: ("Picture_Hang_1", (991.6, 492.8, 1266.5, 770.4)),
}

BG = [(0.0, (1.00, 0.80, 0.46)), (0.22, (0.98, 0.56, 0.22)), (0.48, (0.74, 0.17, 0.10)), (0.78, (0.42, 0.05, 0.07)),
      (1.0, (0.20, 0.02, 0.05))]
LIGHTS = [(1.0, 0.85, 0.45), (1.0, 0.95, 0.85), (0.40, 0.85, 0.48), (1.0, 0.38, 0.32), (1.0, 0.85, 0.45)]
OUTLINE = (0.20, 0.035, 0.05)


def ramp(t, stops):
    t = np.clip(t, 0, 1)
    out = np.zeros(t.shape + (3,))
    for k in range(len(stops) - 1):
        a, ca = stops[k]
        b, cb = stops[k + 1]
        m = (t >= a) & (t <= b)
        f = ((t - a) / (b - a))[m][:, None]
        out[m] = np.array(ca) * (1 - f) + np.array(cb) * f
    return out


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, r):
    """Gaussian blur of a float array (H, W) or (H, W, C) in 0..1."""
    if a.ndim == 2:
        im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), "L")
        return np.asarray(im.filter(ImageFilter.GaussianBlur(r))).astype(np.float64) / 255.0
    return np.stack([blur(a[..., c], r) for c in range(a.shape[-1])], -1)


def layer(draw_fn, blur_r=0.0):
    """A white-on-black mask drawn with PIL (draw_fn(ImageDraw)), as float 0..1."""
    im = Image.new("L", (S, S), 0)
    draw_fn(ImageDraw.Draw(im))
    if blur_r:
        im = im.filter(ImageFilter.GaussianBlur(blur_r))
    return np.asarray(im).astype(np.float64) / 255.0


def over(dst, col, alpha):
    a = np.clip(alpha, 0, 1)[..., None]
    return dst * (1 - a) + np.array(col)[None, None, :] * a if np.ndim(col) == 1 else dst * (1 - a) + col * a


def value_noise(shape, cell, seed):
    rnd = np.random.default_rng(seed)
    h, w = shape
    g = rnd.random((h // cell + 2, w // cell + 2))
    im = Image.fromarray((g * 255).astype(np.uint8), "L").resize((w + 2 * cell, h + 2 * cell), Image.BICUBIC)
    return np.asarray(im).astype(np.float64)[cell:cell + h, cell:cell + w] / 255.0


def compose(n):
    sub = Image.open(PICS + f"subject_{n}.png").convert("RGBA")
    marks = json.load(open(PICS + f"subject_{n}.json", encoding="utf-8"))
    rnd = random.Random(100 + n)
    a = np.asarray(sub).astype(np.float64) / 255.0
    rgb_s, al_s = a[..., :3], a[..., 3]
    bottom, left, right, front, top = [np.array(p) for p in marks["base"]]
    cx = bottom[0]
    cy = (bottom[1] + top[1]) / 2
    yy, xx = np.mgrid[0:S, 0:S].astype(np.float64)

    # 1 the warm glow behind (a fireside gold in the middle, deep red at the edges)
    d = np.sqrt(((xx - cx) / S) ** 2 + ((yy - cy) / S * 1.1) ** 2)
    img = ramp(d / 0.78, BG)
    img = img * (0.92 + 0.16 * value_noise((S, S), 64, n)[..., None])

    # 2 Christmas lights out of focus
    for k in range(34):
        r = rnd.uniform(10, 46)
        x, y = rnd.uniform(0, S), rnd.uniform(0, S * 0.7)
        col = LIGHTS[k % len(LIGHTS)]
        m = layer(lambda dr: dr.ellipse([x - r, y - r, x + r, y + r], fill=255), blur_r=r * 0.18)
        img = img + np.array(col)[None, None, :] * m[..., None] * rnd.uniform(0.10, 0.30)
    img = np.clip(img, 0, 1)

    # 3 the snowy floor: a soft mound under the head, lit warm in the middle
    hy = bottom[1] - 0.05 * S
    curve = hy + 0.10 * S * ((xx - cx) / S) ** 2 * 4
    floor = smooth(yy - curve, -6, 6)
    fl_t = np.clip(np.sqrt(((xx - cx) / S) ** 2 * 1.4 + ((yy - bottom[1]) / S) ** 2 * 2.2) / 0.62, 0, 1)
    floor_col = ramp(fl_t, [(0.0, (1.0, 0.93, 0.84)), (0.45, (0.92, 0.74, 0.70)), (1.0, (0.52, 0.30, 0.36))])
    floor_col = floor_col * (0.94 + 0.10 * value_noise((S, S), 22, 7 + n)[..., None])
    img = over(img, floor_col, floor)
    # contact shadow
    hw = abs(right[0] - left[0]) * 0.5 * 0.92
    sh = layer(lambda dr: dr.ellipse([cx - hw, bottom[1] - hw * 0.13, cx + hw, bottom[1] + hw * 0.16], fill=255), 14)
    img = img * (1 - sh[..., None] * 0.55 * (1 - np.array([0.35, 0.62, 0.58]))[None, None, :])

    # 4 the impact star and burst lines behind the head
    ix, iy = marks["impact"][0]
    pts = []
    spikes = 13
    for k in range(spikes * 2):
        ang = 2 * math.pi * k / (spikes * 2) + rnd.uniform(-0.08, 0.08)
        r = (0.15 if k % 2 == 0 else 0.07) * S * rnd.uniform(0.8, 1.15)
        pts.append((ix + math.cos(ang) * r, iy + math.sin(ang) * r))
    star = layer(lambda dr: dr.polygon(pts, fill=255), 2.5)
    img = over(img, (1.0, 0.95, 0.70), star * 0.9)
    lines = Image.new("L", (S, S), 0)
    dl = ImageDraw.Draw(lines)
    for k in range(22):
        ang = 2 * math.pi * k / 22 + rnd.uniform(-0.1, 0.1)
        r0, r1 = 0.17 * S, rnd.uniform(0.27, 0.42) * S
        w = rnd.uniform(0.012, 0.03)
        dl.polygon([(ix + math.cos(ang - w) * r0, iy + math.sin(ang - w) * r0),
                    (ix + math.cos(ang) * r1, iy + math.sin(ang) * r1),
                    (ix + math.cos(ang + w) * r0, iy + math.sin(ang + w) * r0)], fill=255)
    img = over(img, (1.0, 0.92, 0.72), np.asarray(lines.filter(ImageFilter.GaussianBlur(1.5))) / 255.0 * 0.45)

    # 5 the snowball: a dark painted outline, then the render (a little brighter and warmer)
    hard = (al_s > 0.5).astype(np.uint8) * 255
    grown = Image.fromarray(hard, "L").filter(ImageFilter.MaxFilter(11)).filter(ImageFilter.GaussianBlur(1.6))
    img = over(img, OUTLINE, np.asarray(grown) / 255.0 * 0.9)
    # whiter snow: the light, colourless parts (snow, chunks, the hammer's head) lifted towards white
    mx, mn = rgb_s.max(-1), rgb_s.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-6)
    snowy = (smooth(0.22 - sat, 0.0, 0.10) * smooth(mx, 0.35, 0.55))[..., None]
    rgb_s = rgb_s * (1 - snowy) + (1 - (1 - rgb_s) ** 1.3) * snowy
    lum = rgb_s @ np.array([0.3, 0.59, 0.11])
    warm = np.clip(rgb_s * np.array([1.16, 1.10, 1.02]) + 0.05, 0, 1)
    # a warm rim from the glow behind: edges of the shape pick up the background colour
    edge = np.clip(al_s - blur(al_s, 6) * 1.0, 0, 1) * 2.2
    warm = warm * (1 - edge[..., None] * 0.5) + np.array([1.0, 0.75, 0.45]) * edge[..., None] * 0.5
    img = over(img, warm, al_s)

    # 6 glowing eyes and mouth (the angry one)
    for gx, gy, gr in marks.get("glows", []):
        dd = np.sqrt((xx - gx) ** 2 + (yy - gy) ** 2) / (gr * 1.3)
        g = np.exp(-dd ** 2 * 2.2)
        img = img + np.array([1.0, 0.62, 0.18])[None, None, :] * g[..., None] * 0.75
        core = np.exp(-dd ** 2 * 9) * al_s
        img = img + np.array([1.0, 0.95, 0.6])[None, None, :] * core[..., None] * 0.6
    img = np.clip(img, 0, 1)

    # 7 swoosh lines above whatever came down
    for sx, sy in marks.get("swoosh", []):
        sw = Image.new("L", (S, S), 0)
        ds = ImageDraw.Draw(sw)
        for k in range(3):
            r = 70 + 26 * k
            ds.arc([sx - r, sy - r * 0.8, sx + r, sy + r * 0.8], 200 + 6 * k, 262 - 4 * k, fill=255, width=7 - k)
        img = over(img, (1.0, 0.98, 0.92), np.asarray(sw.filter(ImageFilter.GaussianBlur(1.2))) / 255.0 * 0.85)

    # 8 falling snow and a few star flakes
    snow = Image.new("L", (S, S), 0)
    dsn = ImageDraw.Draw(snow)
    for k in range(90):
        x, y, r = rnd.uniform(0, S), rnd.uniform(0, S * 0.92), rnd.uniform(2.0, 6.5)
        dsn.ellipse([x - r, y - r, x + r, y + r], fill=int(rnd.uniform(140, 255)))
    for k in range(9):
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
    out.save(PICS + f"painting_{n}.png")
    print("painting", n, PICS + f"painting_{n}.png")
    return out


def to_atlas(paintings):
    atlas = Image.open(ATLAS).convert("RGB")
    for n, im in paintings.items():
        name, (x0, y0, x1, y1) = CANVAS[n]
        X0, Y0 = math.floor(x0) - PAD, math.floor(y0) - PAD
        X1, Y1 = math.ceil(x1) + PAD, math.ceil(y1) + PAD
        w, h = X1 - X0, Y1 - Y0
        # the 1024 picture spans the canvas; the padding comes from just outside it
        sx, sy = S / (x1 - x0), S / (y1 - y0)
        box = ((X0 - x0) * sx, (Y0 - y0) * sy, (X1 - x0) * sx, (Y1 - y0) * sy)
        big = im.resize((S + 2 * 64, S + 2 * 64), Image.LANCZOS)  # room for the padding: edge pixels stretched
        big.paste(im, (64, 64))
        b = (box[0] + 64, box[1] + 64, box[2] + 64, box[3] + 64)
        piece = big.resize((w, h), Image.LANCZOS, box=b).filter(ImageFilter.UnsharpMask(1.0, 50, 2))
        atlas.paste(piece, (X0, Y0))
        print("canvas", n, name, (X0, Y0, X1, Y1))
    os.makedirs(os.path.dirname(ATLAS_XMAS), exist_ok=True)
    atlas.save(ATLAS_XMAS)
    print("wrote", ATLAS_XMAS)


def main():
    shots = [1, 2, 3]
    paintings = {n: compose(n) for n in shots}
    if "--atlas" in sys.argv:
        to_atlas(paintings)


if __name__ == "__main__":
    main()

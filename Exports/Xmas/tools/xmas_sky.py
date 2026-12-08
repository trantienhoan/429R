# Christmas copies of the night sky and of the tree's falling leaves (Christmas step 9). Never writes the Halloween files.
#   the night sky (Midnight_Sky.png in Halloween_Skybox_Mat) -> a snowy night: soft snow clouds lit by the moon, a
#       clearing round the moon with a faint winter halo, the blue a little icier. Painted over the picture itself
#       (the 11-18 generator is never re-run). The clouds come from noise on the sphere, so they don't pinch at the top.
#   the tree's falling leaves (pumpkin_leaves_green.png, a 2x2 sheet) -> 4 snowflake crystals with a soft blue glow
#   uv run --python 3.12 --no-project --with pillow --with numpy --with scipy python -I xmas_sky.py [--preview]
#       [--only sky,flakes]
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd

REPO = "C:/Github_Repository/429R/"
SKY_IN = REPO + "Assets/BallValley/Sky/Midnight_Sky.png"
SKY_OUT = REPO + "Assets/Themes/Christmas/Textures/Sky/"
LEAVES_IN = REPO + "Assets/Images/pumpkin_leaves_green.png"
FX_OUT = REPO + "Assets/Themes/Christmas/Textures/Effects/"
PREVIEW = REPO + "Exports/Xmas/Pictures/sky/"


def load(path, mode="RGB"):
    return np.asarray(Image.open(path).convert(mode)).astype(np.float64) / 255.0


def save(a, path):
    mode = "RGBA" if a.shape[-1] == 4 else "RGB"
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(path)


def lum(a):
    return a[..., :3] @ np.array([0.299, 0.587, 0.114])


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# ------------------------------------------------------------------------------------------------ sky
CLOUD_DARK = np.array((0.075, 0.100, 0.165))   # a snow cloud at night, away from the moon (a little lighter than the sky)
CLOUD_LIT = np.array((0.30, 0.34, 0.42))       # what the moon adds near it (strongest on the clouds' edges)
ICE = np.array((0.82, 0.93, 1.12))             # the colder grade (on the picture's own light)
COLD_SHARE = 0.25
HALO = np.array((0.85, 0.92, 1.0))             # the 22 degree ring round a winter moon
COVER = 0.55                                    # how much of the sky the clouds cover
THICK = 0.85                                    # the thickest cloud's cover (the brightest stars show a little)


def sphere_dirs(h, w):
    """Unit directions of an equirect picture's texels (u = longitude from +Z, v = latitude)."""
    lon = (np.arange(w) + 0.5) / w * 2 * np.pi
    lat = np.pi / 2 - (np.arange(h) + 0.5) / h * np.pi
    lon, lat = np.meshgrid(lon, lat)
    return np.stack([np.cos(lat) * np.sin(lon), np.sin(lat), np.cos(lat) * np.cos(lon)], -1), np.degrees(lat)


def noise3(p, seed, n=64):
    """Smooth value noise in 3D that tiles every n units (cubic spline through random lattice values)."""
    g = nd.spline_filter(np.random.default_rng(seed).random((n, n, n)), order=3, mode="grid-wrap")
    q = p + n / 2.0
    return nd.map_coordinates(g, [q[..., 0].ravel(), q[..., 1].ravel(), q[..., 2].ravel()], order=3,
                              mode="grid-wrap", prefilter=False).reshape(p.shape[:-1])


def fbm3(d, seed, freqs=(2.5, 5, 10, 20, 40), weights=(0.5, 0.25, 0.13, 0.07, 0.05)):
    out = np.zeros(d.shape[:-1])
    for i, (f, w) in enumerate(zip(freqs, weights)):
        out += w * noise3(d * f + 7.3 * i, seed + i)
    return (out - out.mean()) / out.std()


def find_moon(a, lat):
    """The moon's direction: the middle of the brightest blob above the horizon."""
    L = lum(a)
    m = (L > np.quantile(L[lat > 5], 0.9995)) & (lat > 5)
    lab, n = nd.label(m)
    big = np.argmax(nd.sum(np.ones_like(lab), lab, np.arange(1, n + 1))) + 1
    ys, xs = np.nonzero(lab == big)
    return ys.mean(), xs.mean()


def sky():
    a = load(SKY_IN)
    h, w = a.shape[:2]
    d, lat = sphere_dirs(h, w)
    my, mx = find_moon(a, lat)
    moon = d[int(round(my)), int(round(mx))]
    theta = np.degrees(np.arccos(np.clip(d @ moon, -1, 1)))         # angle to the moon
    # the clouds: flat layers (the noise squashed upright) with wispy edges and some shading inside; none on the
    # horizon (the shader's haze is there) and a clearing round the moon
    f = fbm3(d * np.array((1.0, 2.2, 1.0)), seed=41)
    fh = fbm3(d * np.array((1.0, 1.6, 1.0)), seed=61, freqs=(16, 32, 64), weights=(0.5, 0.3, 0.2))
    g = f + 0.35 * fh
    t = np.quantile(g[lat > 4], 1 - COVER)
    k = smooth(g, t - 0.35, t + 1.1) * smooth(lat, 4, 14) * smooth(theta, 9, 24)
    c = k * THICK
    edge = 4 * k * (1 - k)                                           # the edges catch the moonlight
    shade = (0.75 + 0.5 * smooth(fh, -1.5, 1.5))[..., None]
    light = np.exp(-theta / 22.0)[..., None]
    cloud = (CLOUD_DARK + CLOUD_LIT * light * (0.3 + 0.7 * edge[..., None])) * shade
    out = a * (1 - c[..., None]) + cloud * c[..., None]
    # a faint ring round the moon (ice in the air), behind the clouds
    ring = np.exp(-((theta - 22.0) / 1.6) ** 2) * (1 - 0.85 * c) * (lat > 0)
    out = out + HALO * 0.035 * ring[..., None]
    # colder: a share of the light goes ice blue
    out = out * (1 - COLD_SHARE) + lum(out)[..., None] * ICE * COLD_SHARE
    print(f"sky: moon at x {mx:.0f}, y {my:.0f} (lat {lat[int(my), 0]:.1f}), clouds over "
          f"{(k[lat > 4] > 0.5).mean() * 100:.0f}% of the sky above 4 degrees")
    return [(SKY_OUT, "Midnight_Sky", a, np.clip(out, 0, 1))]


# ------------------------------------------------------------------------------------------------ flakes
FLAKE_GLOW = np.array((0.62, 0.80, 1.00))


def crystal(size, r, seed):
    """One six-armed snowflake (white lines, drawn 4x bigger and shrunk), its glow in alpha. Returns RGBA."""
    rng = np.random.default_rng(seed)
    S = size * 4
    im = Image.new("L", (S, S), 0)
    dr = ImageDraw.Draw(im)
    cx = cy = S / 2
    R = r * 4
    lw = max(int(R * 0.055), 2)
    branches = sorted(rng.uniform(0.28, 0.85, rng.integers(2, 4)))
    blen = [rng.uniform(0.18, 0.34) * (1.1 - b * 0.6) for b in branches]
    bang = np.radians(rng.choice([45, 55, 60]))
    hexr = R * rng.uniform(0.12, 0.22)
    for k in range(6):
        a = np.radians(90 + 60 * k)
        ux, uy = np.cos(a), -np.sin(a)
        dr.line([(cx, cy), (cx + ux * R, cy + uy * R)], fill=255, width=lw)
        for b, L in zip(branches, blen):
            bx, by = cx + ux * R * b, cy + uy * R * b
            for sgn in (-1, 1):
                ba = a + sgn * bang
                dr.line([(bx, by), (bx + np.cos(ba) * R * L, by - np.sin(ba) * R * L)], fill=255, width=max(lw * 3 // 4, 2))
        # a little diamond at the tip
        tx, ty = cx + ux * R, cy + uy * R
        q = R * 0.06
        dr.polygon([(tx + ux * q, ty + uy * q), (tx - uy * q * 0.6, ty + ux * q * 0.6), (tx - ux * q, ty - uy * q),
                    (tx + uy * q * 0.6, ty - ux * q * 0.6)], fill=255)
    hexpts = [(cx + hexr * np.cos(np.radians(60 * k)), cy + hexr * np.sin(np.radians(60 * k))) for k in range(6)]
    dr.polygon(hexpts, outline=255, width=lw)
    line = np.asarray(im.resize((size, size), Image.LANCZOS)).astype(np.float64) / 255
    glow = np.asarray(im.resize((size, size), Image.LANCZOS).filter(ImageFilter.GaussianBlur(size * 0.025))).astype(np.float64) / 255
    glow = np.clip(glow * 2.2, 0, 1)
    alpha = np.clip(np.maximum(line, glow * 0.55), 0, 1)
    rgb = np.ones((size, size, 3)) * line[..., None] + FLAKE_GLOW * (1 - line[..., None])
    return np.concatenate([rgb, alpha[..., None]], -1)


def flakes():
    before = load(LEAVES_IN, "RGBA")
    n = before.shape[0]
    cell = n // 2
    out = np.zeros((n, n, 4))
    for i in range(4):
        y, x = divmod(i, 2)
        out[y * cell:(y + 1) * cell, x * cell:(x + 1) * cell] = crystal(cell, int(cell * 0.21), seed=50 + i)
    print(f"flakes: 4 crystals in a {n} sheet, each about {0.42 * 100:.0f}% of its cell wide")
    return [(FX_OUT, "Pine_Snowflakes", before, out)]


JOBS = {"sky": sky, "flakes": flakes}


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
                # on a dark blue background; the sky 3x brighter so it can be seen on a screen
                def view(x):
                    if x.shape[-1] == 4:
                        x = x[..., :3] * x[..., 3:] + np.array((0.08, 0.1, 0.16)) * (1 - x[..., 3:])
                    return np.clip(x * (3.0 if job == "sky" else 1.0), 0, 1)
                sheet = np.concatenate([view(before), np.ones((before.shape[0], 12, 3)) * 0.08, view(after)], 1)
                im = Image.fromarray((sheet * 255).astype(np.uint8))
                im.thumbnail((1800, 1800))
                im.save(PREVIEW + name + ".png")


if __name__ == "__main__":
    main()

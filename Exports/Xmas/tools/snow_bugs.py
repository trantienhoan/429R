# 2026-12-08: SUPERSEDED for the normal and green looks by snow_bugs_blender/ (the snowball bugs). --write now writes only
# the ghost look; --write --all would overwrite the snowball bugs with this older, simpler look.
# Snow bugs (Christmas step 4): Christmas copies of the 9 pumpkin-bug colour textures, painted from each bug's orange
# <Bug>_Enemy_Pumpkin_Color.png so all three looks share the same shapes. The UVs, normal maps and glow maps stay.
#   normal look (Normal, Smarter, Tree bugs)  -> snow-white shell, twig-brown legs (the bee: candy-cane red stripes),
#                                                pale-ice jaws and wings
#   green look (Small, Fat, Boss bugs)        -> holly-green shell with frosty tops (small bugs stay green), same legs
#   ghost look (white bugs, not used now)     -> ice-blue shell
# The eyes (whatever glows in <Bug>_Enemy_Pumpkin_Glow.png) keep their colour. Never writes the Halloween textures.
#   uv run --python 3.12 --no-project --with pillow --with numpy python -I snow_bugs.py [--write] [--preview <dir>]
import os
import sys

import numpy as np
from PIL import Image

REPO = "C:/Github_Repository/429R/"
SRC = REPO + "Assets/M_Textures/"
OUT = REPO + "Assets/Themes/Christmas/Textures/Bugs/"
BUGS = {"Spider": "Spider_Smol/Spider_Enemy_Pumpkin", "Cockroach": "Cockroach_Smol/Cockroach_Enemy_Pumpkin",
        "Bee": "Bee_Smol/Bee_Enemy_Pumpkin"}


def hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx = a.max(-1)
    mn = a.min(-1)
    d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rm = m & (mx == r)
    gm = m & (mx == g) & ~rm
    bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    h = h * 60.0
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return h, s, mx


def band(x, lo, hi, soft):
    """1 inside [lo, hi], fading to 0 over soft outside."""
    return np.clip(1 - np.maximum(np.maximum(lo - x, x - hi), 0) / soft, 0, 1)


def ramp(t, stops):
    """Colour ramp: stops = [(t, (r, g, b)), ...] ascending."""
    t = np.clip(t, 0, 1)
    out = np.zeros(t.shape + (3,))
    ts = [s[0] for s in stops]
    cs = [np.array(s[1], dtype=np.float64) for s in stops]
    for k in range(len(stops) - 1):
        a, b = ts[k], ts[k + 1]
        m = (t >= a) & (t <= b) if k == 0 else (t > a) & (t <= b)
        f = ((t - a) / max(b - a, 1e-6))[m][:, None]
        out[m] = cs[k] * (1 - f) + cs[k + 1] * f
    out[t < ts[0]] = cs[0]
    return out


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


# sRGB colours (0..1), dark to light
SNOW = [(0.0, (0.20, 0.25, 0.36)), (0.35, (0.50, 0.58, 0.72)), (0.7, (0.82, 0.87, 0.95)), (1.0, (0.98, 0.99, 1.0))]
HOLLY = [(0.0, (0.02, 0.09, 0.05)), (0.45, (0.05, 0.24, 0.12)), (0.8, (0.12, 0.42, 0.22)), (1.0, (0.30, 0.62, 0.38))]
ICE = [(0.0, (0.10, 0.22, 0.38)), (0.4, (0.30, 0.55, 0.78)), (0.8, (0.66, 0.86, 0.98)), (1.0, (0.92, 0.98, 1.0))]
TWIG = [(0.0, (0.07, 0.045, 0.03)), (0.5, (0.27, 0.18, 0.11)), (1.0, (0.55, 0.42, 0.30))]
FROST = [(0.0, (0.40, 0.48, 0.60)), (0.6, (0.76, 0.84, 0.93)), (1.0, (0.95, 0.98, 1.0))]
CANDY = [(0.0, (0.22, 0.02, 0.03)), (0.5, (0.60, 0.05, 0.07)), (1.0, (0.93, 0.30, 0.30))]  # the bee: candy-cane stripes
RINDS = {"": SNOW, "_Green": HOLLY, "_Ghost": ICE}


def classes(rgb, glow):
    h, s, v = hsv(rgb)
    eyes = np.clip((glow - 0.04) / 0.08, 0, 1)
    keep = 1 - eyes
    rind = band(h, 9, 41, 6) * np.clip((s - 0.33) / 0.12, 0, 1) * keep
    vine = band(h, 52, 105, 10) * np.clip((s - 0.22) / 0.1, 0, 1) * np.clip((v - 0.08) / 0.08, 0, 1) * keep * (1 - rind)
    cream = band(h, 25, 62, 12) * np.clip((0.42 - s) / 0.12, 0, 1) * np.clip((v - 0.5) / 0.12, 0, 1) * keep
    cream = cream * (1 - rind) * (1 - vine)
    return h, s, v, rind, vine, cream, eyes


def paint(src_png, glow_png, variant, legs=TWIG):
    img = Image.open(src_png).convert("RGBA")
    a = np.asarray(img).astype(np.float64) / 255.0
    rgb = a[..., :3]
    glow = np.asarray(Image.open(glow_png).convert("RGB").resize(img.size)).astype(np.float64).max(-1) / 255.0
    h, s, v, rind, vine, cream, eyes = classes(rgb, glow)
    lum = rgb @ np.array([0.299, 0.587, 0.114])
    # The rind keeps its painted light and grooves through its value (orange v about 0.25..1).
    t_rind = smooth(v, 0.18, 1.0) ** 0.85
    rind_col = ramp(t_rind, RINDS[variant])
    if variant == "_Green":
        # frost on the brightest tops of the green shell
        frost = smooth(v, 0.95, 1.0)[..., None] * 0.2
        rind_col = rind_col * (1 - frost) + np.array([0.93, 0.97, 1.0]) * frost
    vine_col = ramp(smooth(v, 0.1, 0.85), legs)
    # a little frost on the lit edges of the twigs
    vf = smooth(v, 0.62, 0.9)[..., None] * (0.45 if legs is TWIG else 0.12)
    vine_col = vine_col * (1 - vf) + np.array([0.85, 0.9, 0.97]) * vf
    cream_col = ramp(smooth(lum, 0.45, 1.0), FROST)
    # everything else (dark grooves, the background): colder, same value
    cold = np.stack([lum * 0.85, lum * 0.92, lum * 1.12], -1)
    rest = rgb * 0.55 + cold * 0.45
    w_r, w_v, w_c = rind[..., None], vine[..., None], cream[..., None]
    w_rest = np.clip(1 - w_r - w_v - w_c, 0, 1)
    out = rind_col * w_r + vine_col * w_v + cream_col * w_c + rest * w_rest
    # the eyes: exactly as before
    out = out * (1 - eyes[..., None]) + rgb * eyes[..., None]
    a[..., :3] = np.clip(out, 0, 1)
    shares = dict(rind=float((rind > 0.5).mean()), vine=float((vine > 0.5).mean()), cream=float((cream > 0.5).mean()),
                  eyes=float((eyes > 0.5).mean()))
    return Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA"), shares


def main():
    write = "--write" in sys.argv
    prev = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    if write:
        os.makedirs(OUT, exist_ok=True)
    for bug, stem in BUGS.items():
        src = SRC + stem + "_Color.png"
        glow = SRC + stem + "_Glow.png"
        for variant in ("", "_Green", "_Ghost"):
            out, shares = paint(src, glow, variant, CANDY if bug == "Bee" else TWIG)
            name = os.path.basename(stem) + variant + "_Color_Xmas.png"
            print(name, " ".join(f"{k} {v:.3f}" for k, v in shares.items()))
            if prev:
                out.convert("RGB").resize((out.size[0] // 4, out.size[1] // 4), Image.LANCZOS).save(os.path.join(prev, name))
            if write and (variant == "_Ghost" or "--all" in sys.argv):   # 2026-12-08: snow_bugs_blender/ owns the normal + green looks
                out.save(OUT + name)
                print("  wrote", OUT + name)


if __name__ == "__main__":
    main()

"""
Red Christmas look for the mini bosses (user 2026-12-09: "Bugs and mini bosses", then "smoothen the white snow part").

Plain Python (PIL + numpy + scipy), no Blender. From each bug's green snow look
(Assets/Themes/Christmas/Textures/Bugs/<Bug>_Enemy_Pumpkin_Green_Color_Xmas.png + _Green_Normal_Xmas.png) it writes
<Bug>_Enemy_Pumpkin_Red_Color_Xmas.png and <Bug>_Enemy_Pumpkin_Red_Normal_Xmas.png on the same UVs:
  1. the green shell turns Christmas red (brighter: the green's median value -> 0.70); red stripes painted on the green
     shell turn to snow; the spider's holly (a circle round it) stays green;
  2. the big snow caps are smoothed: the painted blue groove lines (they read as panel seams on the model) and the
     lumps in the normal map are blurred out inside the snow only. Candy-cane legs, icicle tips, eyes, holly and the
     bee's ice wings (snow islands that touch no red shell) keep their detail.
Menu Tools > 429 Game > Theme > Christmas Setup > 16 Mini Boss Look puts them on the mini bosses.
Spider_Smol_3 has its own UV layout (one shared texture put its snow edge on a straight mesh edge, user 2026-12-09:
"round it"), so it gets its own red texture, Spider_Enemy_Pumpkin_Red_V3_*, made from a green look painted for that
model version alone (Spider_Enemy_Pumpkin_V3_Green_*, by snow_spider.py with SNOW_ONLY=Spider_Smol_3
SNOW_PREFIX=Spider_Enemy_Pumpkin_V3 SNOW_OUT=<the Bugs folder>; see README).
Its holly is found by itself (green patches ringed by snow).

Run (PowerShell, from the repo):
    python -I Exports\\Xmas\\tools\\snow_bugs_blender\\red_minibosses.py            # test: writes into OUT_TEST
    python -I Exports\\Xmas\\tools\\snow_bugs_blender\\red_minibosses.py --apply    # writes into the Bugs folder
"""
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "..", ".."))
BUGS = os.path.join(REPO, "Assets", "Themes", "Christmas", "Textures", "Bugs")
OUT_TEST = "K:/WORK_2026/08_04/_claude/minibosses_xmas_2026-12-09/test"

RED_HUE = 357 / 360        # the shell's new hue
RED_MEDIAN_V = 0.70        # the shell's median brightness
SNOW = np.array([0.93, 0.95, 0.98], np.float32)
HOLLY = {"Spider": (287, 1557, 235)}   # x, y (PIL rows from the top), radius: kept green; other jobs find it (holly_auto)
# (job, bug, name start of the green look in the Bugs folder, tag in the red names)
JOBS = [("Spider", "Spider", "Spider_Enemy_Pumpkin", ""), ("Cockroach", "Cockroach", "Cockroach_Enemy_Pumpkin", ""),
        ("Bee", "Bee", "Bee_Enemy_Pumpkin", ""), ("Spider_V3", "Spider", "Spider_Enemy_Pumpkin_V3", "_V3")]
SMOOTH_COLOUR = 60.0       # blur (texels at 2048) for the snow colour
SMOOTH_NORMAL = 10.0       # blur for the snow normals
NORMAL_FLATTEN = 0.35      # how much of the remaining snow bump goes flat
MIN_CAP = 4000             # texels: smaller snow islands keep their detail
FEATHER = 3.0              # soft edge of the smoothed area


def rgb2hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx = a.max(2); mn = a.min(2); d = mx - mn
    h = np.zeros_like(mx); m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    return h / 6.0, np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0), mx


def hsv2rgb(h, s, v):
    i = np.floor(h * 6).astype(int) % 6; f = h * 6 - np.floor(h * 6)
    p = v * (1 - s); q = v * (1 - f * s); t = v * (1 - (1 - f) * s)
    out = np.zeros(h.shape + (3,), np.float32)
    for k, (R, G, B) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        m = i == k
        out[..., 0][m] = R[m]; out[..., 1][m] = G[m]; out[..., 2][m] = B[m]
    return out


def masked_blur(img, mask, sigma):
    """Blur that only mixes texels inside the mask (normalised convolution)."""
    w = mask.astype(np.float32)
    den = ndimage.gaussian_filter(w, sigma)
    out = img.copy()
    for c in range(img.shape[2]):
        num = ndimage.gaussian_filter(img[..., c] * w, sigma)
        out[..., c] = np.where(den > 1e-4, num / np.maximum(den, 1e-4), img[..., c])
    return out


def holly_auto(h, s, v, green, red):
    """The holly: green patches (300+ texels) whose 4-texel ring is mostly snow or berry; a 40-texel blob round them."""
    hd = h * 360
    snowish = ((s < 0.25) & (v > 0.5)) | ((hd > 170) & (hd < 250) & (s < 0.5) & (v > 0.42)) | red
    lab, n = ndimage.label(green, structure=np.ones((3, 3)))
    leaves = np.zeros_like(green)
    for i, sl in enumerate(ndimage.find_objects(lab)):
        if sl is None: continue
        sl = tuple(slice(max(0, a.start - 6), a.stop + 6) for a in sl)
        comp = lab[sl] == i + 1
        if comp.sum() < 300: continue
        ring = ndimage.binary_dilation(comp, iterations=4) & ~comp
        if ring.sum() and snowish[sl][ring].mean() > 0.75:
            leaves[sl] |= comp
    return ndimage.binary_dilation(leaves, iterations=40) if leaves.any() else leaves


def recolour(job, rgb):
    h, s, v = rgb2hsv(rgb); hd = h * 360
    green = (hd > 75) & (hd < 185) & (s > 0.12)
    red = ((hd < 20) | (hd > 335)) & (s > 0.35) & (v > 0.25)
    H, W = h.shape
    keep = np.zeros_like(green)
    if job in HOLLY:
        x, y, r = HOLLY[job]
        yy, xx = np.mgrid[0:H, 0:W]
        keep = ((xx - x) ** 2 + (yy - y) ** 2) < r * r
    elif job.startswith("Spider"):
        keep = holly_auto(h, s, v, green, red)
    # red stripes painted on the green shell (red that touches it) become snow
    stripe = red & ndimage.binary_dilation(green & ~keep, iterations=2) & ~keep
    stripe = ndimage.binary_propagation(stripe, mask=red & ~keep)
    shell = green & ~keep
    gain = RED_MEDIAN_V / float(np.median(v[shell & (s > 0.4)]))
    oh, os_, ov = h.copy(), s.copy(), v.copy()
    oh[shell] = RED_HUE
    os_[shell] = np.clip(s[shell] * 1.08, 0, 1)
    ov[shell] = np.clip(v[shell] * gain, 0, 1)
    new = hsv2rgb(oh, os_, ov)
    new[stripe] = SNOW * np.clip(0.72 + 0.35 * v[stripe], 0, 1)[:, None]
    same = ~(shell | stripe)
    new[same] = rgb[same]
    return new, shell, stripe, keep


def snow_caps(rgb, shell, keep):
    """The big snow islands that sit on the red shell (with their blue grooves)."""
    h, s, v = rgb2hsv(rgb); hd = h * 360
    snow = ((s < 0.22) & (v > 0.55)) | ((hd > 170) & (hd < 250) & (s < 0.5) & (v > 0.42))
    # inside the holly circle only the leaves and berries (and a 2-texel edge) keep their paint; its snow is smoothed too
    holly = keep & ((((hd > 60) & (hd < 185)) & (s > 0.08)) | (((hd < 25) | (hd > 330)) & (s > 0.2)) | (v < 0.45))
    snow &= ~ndimage.binary_dilation(holly, iterations=2)
    # drop thin bits (candy-cane stripes, icicle tips): open with a 5-texel disc
    st = ndimage.generate_binary_structure(2, 1)
    big = ndimage.binary_opening(snow, structure=st, iterations=5)
    lab, n = ndimage.label(big)
    if n == 0:
        return np.zeros_like(snow), []
    sizes = ndimage.sum_labels(np.ones_like(lab), lab, index=np.arange(1, n + 1))
    near_red = ndimage.binary_dilation(shell, iterations=6)
    touch = ndimage.maximum(near_red, lab, index=np.arange(1, n + 1))
    good = [i + 1 for i in range(n) if sizes[i] >= MIN_CAP and touch[i]]
    caps = np.isin(lab, good)
    # give back the groove texels and the rim the opening shaved off (still only snow texels)
    caps = ndimage.binary_dilation(caps, structure=st, iterations=5) & snow
    info = sorted(((int(sizes[i]), bool(touch[i])) for i in range(n) if sizes[i] >= MIN_CAP), reverse=True)
    return caps, info


def smooth(bug, colour, normal, caps):
    wgt = ndimage.gaussian_filter(caps.astype(np.float32), FEATHER) * caps
    wgt = np.clip(wgt * 1.6, 0, 1)[..., None]
    soft = masked_blur(colour, caps, SMOOTH_COLOUR)
    colour = colour * (1 - wgt) + soft * wgt
    n = normal * 2 - 1
    nb = masked_blur(n, caps, SMOOTH_NORMAL)
    nb[..., 0:2] *= (1 - NORMAL_FLATTEN)
    nb /= np.maximum(np.linalg.norm(nb, axis=2, keepdims=True), 1e-6)
    n = n * (1 - wgt) + nb * wgt
    n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-6)
    return colour, n * 0.5 + 0.5


def save(arr, alpha, mode, path):
    a = np.clip(arr, 0, 1)
    if alpha is not None:
        a = np.concatenate([a, alpha], 2)
    img = Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA" if alpha is not None else "RGB")
    if mode == "RGB" and alpha is not None:
        img = img.convert("RGB")
    img.save(path)


def main():
    apply = "--apply" in sys.argv
    out = BUGS if apply else OUT_TEST
    os.makedirs(out, exist_ok=True)
    for job, bug, src, tag in JOBS:
        if not os.path.exists(os.path.join(BUGS, f"{src}_Green_Color_Xmas.png")):
            print(job, ": no", f"{src}_Green_Color_Xmas.png"); continue
        ci = Image.open(os.path.join(BUGS, f"{src}_Green_Color_Xmas.png"))
        ni = Image.open(os.path.join(BUGS, f"{src}_Green_Normal_Xmas.png"))
        c = np.asarray(ci.convert("RGBA")).astype(np.float32) / 255
        n = np.asarray(ni.convert("RGBA")).astype(np.float32) / 255
        red, shell, stripe, keep = recolour(job, c[..., :3].copy())
        caps, info = snow_caps(red, shell, keep)
        red2, n2 = smooth(bug, red, n[..., :3], caps)
        save(red2, c[..., 3:4], ci.mode, os.path.join(out, f"{bug}_Enemy_Pumpkin_Red{tag}_Color_Xmas.png"))
        save(n2, n[..., 3:4], ni.mode, os.path.join(out, f"{bug}_Enemy_Pumpkin_Red{tag}_Normal_Xmas.png"))
        if not apply:
            Image.fromarray((caps * 255).astype(np.uint8)).save(os.path.join(out, f"{job}_caps_mask.png"))
            Image.fromarray((keep * 255).astype(np.uint8)).save(os.path.join(out, f"{job}_holly_mask.png"))
        print(f"{job}: holly guard {int(keep.sum())}, shell {int(shell.sum())} red, {int(stripe.sum())} stripes -> snow, smoothed snow {int(caps.sum())} texels; "
              f"big snow islands (size, on red): {info[:8]}")
    print("wrote into", out)


if __name__ == "__main__":
    main()

# The hanging pictures' Christmas art, 2026-12-22 (docs/429-Xmas-Picture-Replacement.md): puts the five pictures of
# Exports/Xmas/Picture_Pack into the Christmas textures that are there already. Same files, same .meta and GUID, same
# materials; the Halloween textures aren't touched.
#   Picture_Hang_1        Small/429_Xmas_CocoaBath         the furniture atlas, CANVAS 3 of compose_paintings.py
#   Picture_Hang_2        Small/429_Xmas_StarThief         the furniture atlas, CANVAS 2
#   Picture_Hang_3        Small/429_Xmas_BoxingDay         the furniture atlas, CANVAS 1
#   Picture_Hang_4_Broken Small/429_Xmas_StarThief         Holiday_Jigsaw_Tangled.png (the whole file)
#   Picture_Hang_8_Broken Big/429_Xmas_SnowFortShowdown    Holiday_Jigsaw_Sled_Ride.png (the whole file, stored sideways)
#
#   python -I xmas_pictures.py                  dry run: makes and checks everything in Exports/Xmas/Picture_Pack/_staged
#   python -I xmas_pictures.py --apply          the same, then puts the three files in place
#   python -I xmas_pictures.py --apply --toy    the big jigsaw shows the Toy Workshop instead of the Snow Fort
#   python -I xmas_pictures.py --restore        the three files as they were before the first --apply (from _originals)
#   (needs pillow and numpy)
#
# Run it again (--apply) after anything that makes these textures new: compose_paintings.py --atlas followed by
# xmas_prints.py (they start from the Halloween atlas), or holiday_compose.py's pictures copied over the jigsaws'.
import hashlib
import math
import os
import shutil
import sys

import numpy as np
from PIL import Image

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")).replace("\\", "/") + "/"
PACK = REPO + "Exports/Xmas/Picture_Pack/"
STAGED, ORIGINALS = PACK + "_staged/", PACK + "_originals/"
TEXTURES = REPO + "Assets/Themes/Christmas/Textures/"
ATLAS = "Furniture/Bedroom_Furniture_Set1_AlbedoTransparency_Xmas.png"
SMALL, BIG = "Holiday_Jigsaw_Tangled.png", "Holiday_Jigsaw_Sled_Ride.png"

PAD = 6  # atlas pixels painted past each canvas edge (for the smaller mip maps); the same as the prints before
# The canvases on the atlas: pixels from the top left (x0, y0, x1, y1), from the models' UVs (compose_paintings.py)
WALLS = [
    ("Picture_Hang_1", "Small/429_Xmas_CocoaBath.png", (991.6, 492.8, 1266.5, 770.4)),
    ("Picture_Hang_2", "Small/429_Xmas_StarThief.png", (1291.1, 267.7, 1485.3, 462.3)),
    ("Picture_Hang_3", "Small/429_Xmas_BoxingDay.png", (1005.2, 265.2, 1204.9, 465.4)),
]
# width / height of the paintings in the game (measured on their meshes)
SMALL_SHAPE, BIG_SHAPE = 0.981, 1.778


def middle(im, shape):
    """The middle of the picture with this width / height, as a box (nothing is stretched)."""
    w, h = im.size
    if w / h > shape:
        cw = h * shape
        return ((w - cw) / 2, 0.0, (w + cw) / 2, float(h))
    ch = w / shape
    return (0.0, (h - ch) / 2, float(w), (h + ch) / 2)


def patch_atlas(atlas):
    """The three wall pictures over their canvases. Returns the atlas and the boxes that may change."""
    boxes = []
    for name, source, (x0, y0, x1, y1) in WALLS:
        im = Image.open(PACK + source).convert("RGB")
        a, b, c, d = middle(im, (x1 - x0) / (y1 - y0))
        X0, Y0, X1, Y1 = math.floor(x0) - PAD, math.floor(y0) - PAD, math.ceil(x1) + PAD, math.ceil(y1) + PAD
        # one resampling, straight from the full picture to the atlas's pixels; past the canvas its edge pixels go on
        sx, sy = (c - a) / (x1 - x0), (d - b) / (y1 - y0)
        crop = im.crop((round(a), round(b), round(c), round(d)))
        edge = math.ceil(max(sx, sy) * (PAD + 2))
        big = Image.fromarray(np.pad(np.asarray(crop), ((edge, edge), (edge, edge), (0, 0)), mode="edge"))
        box = tuple(v + edge for v in ((X0 - x0) * sx, (Y0 - y0) * sy, (X1 - x0) * sx, (Y1 - y0) * sy))
        atlas.paste(big.resize((X1 - X0, Y1 - Y0), Image.LANCZOS, box=box), (X0, Y0))
        boxes.append((name, (X0, Y0, X1, Y1)))
    return atlas, boxes


def whole(source, size, shape, sideways=False):
    """A whole texture: the picture's middle; sideways = drawn wide, then turned clockwise, as the frame's UVs want it."""
    im = Image.open(PACK + source).convert("RGB")
    out = im.resize(size, Image.LANCZOS, box=middle(im, shape))
    return out.transpose(Image.ROTATE_270) if sideways else out


def digest(path):
    with Image.open(path) as im:
        return hashlib.sha1(np.asarray(im).tobytes()).hexdigest()[:12]


def fail(why):
    print("STOPPED, nothing was put in place:", why)
    sys.exit(1)


def main():
    files = [ATLAS, SMALL, BIG]
    if "--restore" in sys.argv:
        for f in files:
            if not os.path.exists(ORIGINALS + f):
                fail("no original of " + f)
        for f in files:
            shutil.copyfile(ORIGINALS + f, TEXTURES + f)
            print("restored", f, digest(TEXTURES + f))
        return

    # the originals, once: before the first change, and never over an older one
    for f in files:
        os.makedirs(os.path.dirname(ORIGINALS + f), exist_ok=True)
        os.makedirs(os.path.dirname(STAGED + f), exist_ok=True)
        for part in ("", ".meta"):
            if not os.path.exists(ORIGINALS + f + part):
                shutil.copy2(TEXTURES + f + part, ORIGINALS + f + part)

    # 1 the atlas, from the one in the game now
    with Image.open(TEXTURES + ATLAS) as im:
        before = im.copy()
    if before.mode != "RGB" or before.size != (2048, 2048):
        fail(f"the atlas is {before.mode} {before.size}, not RGB 2048 x 2048")
    old = np.asarray(before).copy()
    atlas, boxes = patch_atlas(before.copy())
    new = np.asarray(atlas)
    allowed = np.zeros(old.shape[:2], bool)
    for name, (X0, Y0, X1, Y1) in boxes:
        if allowed[Y0:Y1, X0:X1].any():
            fail(name + " overlaps another picture")
        allowed[Y0:Y1, X0:X1] = True
    changed = (old != new).any(-1)
    if (changed & ~allowed).any():
        fail(f"{(changed & ~allowed).sum()} pixels outside the pictures changed")
    for name, (X0, Y0, X1, Y1) in boxes:
        print(f"{name}: box {(X0, Y0, X1, Y1)}, {changed[Y0:Y1, X0:X1].mean() * 100:.1f} % of its pixels change")
    print(f"atlas: {changed.sum()} of {changed.size} pixels change, 0 outside the three boxes")
    atlas.save(STAGED + ATLAS)

    # 2 the two jigsaws' own files
    big = "Big/429_Xmas_ToyWorkshop.png" if "--toy" in sys.argv else "Big/429_Xmas_SnowFortShowdown.png"
    whole("Small/429_Xmas_StarThief.png", (1024, 1024), SMALL_SHAPE).save(STAGED + SMALL)
    whole(big, (2048, 1024), BIG_SHAPE, sideways=True).save(STAGED + BIG)
    for f, source in ((SMALL, "Small/429_Xmas_StarThief.png"), (BIG, big)):
        # (closed again before it's replaced: Windows doesn't replace an open file)
        with Image.open(TEXTURES + f) as a, Image.open(STAGED + f) as b:
            if (a.size, a.mode) != (b.size, b.mode):
                fail(f"{f} is {a.mode} {a.size}, the new one {b.mode} {b.size}")
            print(f"{f}: {source}, {b.mode} {b.size[0]} x {b.size[1]}")

    for f in files:
        print(f"  {f}: now {digest(TEXTURES + f)}, staged {digest(STAGED + f)}")
    if "--apply" not in sys.argv:
        print("dry run: nothing put in place (--apply does)")
        return
    for f in files:
        if digest(TEXTURES + f) == digest(STAGED + f):
            print("already in place:", f)
            continue
        shutil.copyfile(STAGED + f, TEXTURES + f + ".part")
        os.replace(TEXTURES + f + ".part", TEXTURES + f)
        print("put in place:", f)


if __name__ == "__main__":
    main()

# The Face Workshop's stickers and small board pictures.
# The eyes, brows, mouths and cheeks are cut from the game's own snowball face sheet (Snow_Faces.png, the user's own
# drawings of 2026-12-17), each with only its own strokes; the carrot nose and the moustache are drawn here in the same
# thick-line look. Pairs are one eye (or brow, or cheek): the workshop mirrors the second one.
#   python -I cut_stickers.py
# Writes Assets/FaceWorkshop/Stickers/*.png and Assets/FaceWorkshop/Textures/*.png.
import math
import os

import numpy as np
from PIL import Image, ImageDraw

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")).replace("\\", "/") + "/"
SHEET = REPO + "Assets/Themes/Christmas/Textures/Faces/Snow_Faces.png"
STICKERS = REPO + "Assets/FaceWorkshop/Stickers/"
TEXTURES = REPO + "Assets/FaceWorkshop/Textures/"
INK = (18, 17, 22, 255)

# name: box on the sheet (at half its size, 1024 x 1024): all strokes whose middle is inside it
CUTS = {
    "Star_Eyes": (576, 78, 640, 146),
    "Googly_Eyes": (570, 328, 652, 410),
    "Sleepy_Eyes": (60, 118, 128, 162),
    "Swirl_Eyes": (318, 854, 388, 920),
    "Squeezed_Eyes": (72, 343, 120, 388),
    "Happy_Eyes": (318, 88, 382, 126),
    "Angry_Brows": (62, 580, 128, 626),
    "Worried_Brows": (74, 826, 122, 858),
    "Big_Grin": (578, 134, 702, 204),
    "Laugh": (78, 384, 175, 460),
    "Teeth": (82, 920, 176, 969),
    "Tongue_Out": (346, 125, 422, 206),
    "Cat_Mouth": (864, 912, 928, 950),
    "Rosy_Cheeks": (556, 124, 588, 150),
}


def parts(alpha):
    """Every connected stroke of the sheet: its number per pixel (4 neighbours, union-find over runs)."""
    h, w = alpha.shape
    label = np.zeros((h, w), np.int32)
    parent = [0]

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    before = []
    for y in range(h):
        row = np.flatnonzero(np.diff(np.concatenate(([0], (alpha[y] > 24).astype(np.int8), [0]))))
        now = []
        for a, b in zip(row[::2], row[1::2]):
            mine = 0
            for (c, d, l) in before:
                if c < b and d > a:
                    root = find(l)
                    if mine == 0:
                        mine = root
                    elif root != mine:
                        parent[root] = mine
            if mine == 0:
                parent.append(len(parent))
                mine = len(parent) - 1
            label[y, a:b] = mine
            now.append((a, b, mine))
        before = now
    roots = np.array([find(i) for i in range(len(parent))])
    return roots[label]


def save(im, name, folder=STICKERS, pad=6, most=256):
    im = im.crop(im.getbbox())
    k = min(1.0, (most - 2 * pad) / max(im.size))
    if k < 1:
        im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    out = Image.new("RGBA", (im.width + 2 * pad, im.height + 2 * pad), (255, 255, 255, 0))
    out.paste(im, (pad, pad))
    out.save(folder + name + ".png")
    print(name, out.size)


def drawn(size, draw):
    big = Image.new("RGBA", (size[0] * 4, size[1] * 4), (0, 0, 0, 0))
    draw(ImageDraw.Draw(big))
    return big.resize(size, Image.LANCZOS)


def carrot(d):
    s = 4
    body = [(20, 34), (44, 18), (110, 26), (190, 50), (232, 66), (190, 78), (110, 92), (46, 96), (22, 80)]
    d.polygon([(x * s, y * s) for x, y in body], fill=(255, 122, 24, 255))
    d.line([(x * s, y * s) for x, y in body + body[:2]], fill=INK, width=9 * s, joint="curve")
    for x, y0, y1 in ((62, 30, 50), (100, 66, 88), (134, 40, 58)):
        d.line([(x * s, y0 * s), ((x + 4) * s, y1 * s)], fill=(200, 78, 10, 255), width=6 * s)


def moustache(d):
    # Two drops whose tails curl up: a round brush along a curve, thick by the nose and thin at the tip.
    s = 4
    steps = 60
    for ink in (True, False):
        for flip in (1, -1):
            for i in range(steps + 1):
                t = i / steps
                x = 146 + 92 * t - 6 * t * t
                y = 58 + 26 * math.sin(math.pi * 0.95 * t) - 44 * t ** 3
                r = 24 * (1 - t) ** 0.7 + 3 + (7 if ink else 0)
                x = 128 + (x - 128) * flip
                d.ellipse(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), fill=INK if ink else (104, 58, 28, 255))


def main():
    os.makedirs(STICKERS, exist_ok=True)
    os.makedirs(TEXTURES, exist_ok=True)
    sheet = np.asarray(Image.open(SHEET).convert("RGBA")).copy()
    label = parts(sheet[..., 3])
    ys, xs = np.nonzero(label)
    n = label.max() + 1
    count = np.bincount(label[ys, xs], minlength=n)
    cx = np.bincount(label[ys, xs], xs, n) / np.maximum(count, 1)
    cy = np.bincount(label[ys, xs], ys, n) / np.maximum(count, 1)
    for name, (x0, y0, x1, y1) in CUTS.items():
        inside = (count > 12) & (cx > x0 * 2) & (cx < x1 * 2) & (cy > y0 * 2) & (cy < y1 * 2)
        keep = inside[label] & (label > 0)
        if not keep.any():
            raise SystemExit(name + ": nothing there")
        out = sheet.copy()
        out[~keep] = (255, 255, 255, 0)
        save(Image.fromarray(out), name)
    save(drawn((256, 120), carrot), "Carrot_Nose")
    save(drawn((256, 120), moustache), "Moustache")

    # The board: the safe middle (dotted), the mirror's line, a soft dot for the pens and the cursor ring.
    guide = Image.new("RGBA", (1024, 1024), (90, 150, 200, 0))
    d = ImageDraw.Draw(guide)
    for i in range(72):
        a = i * 2 * math.pi / 72
        x, y = 512 + 358 * math.cos(a), 512 + 358 * math.sin(a)
        d.ellipse((x - 5, y - 5, x + 5, y + 5), fill=(90, 150, 200, 150))
    guide.resize((512, 512), Image.LANCZOS).save(TEXTURES + "Board_Guide.png")
    line = Image.new("RGBA", (32, 1024), (90, 150, 200, 0))
    d = ImageDraw.Draw(line)
    for y in range(8, 1024, 32):
        d.rounded_rectangle((10, y, 22, y + 16), 5, fill=(235, 90, 120, 200))
    line.resize((16, 512), Image.LANCZOS).save(TEXTURES + "Board_Mirror.png")
    dot = drawn((128, 128), lambda d: d.ellipse((8, 8, 504, 504), fill=(255, 255, 255, 255)))
    dot.save(TEXTURES + "Board_Dot.png")
    ring = drawn((128, 128), lambda d: d.ellipse((12, 12, 500, 500), outline=(255, 255, 255, 255), width=44))
    ring.save(TEXTURES + "Board_Ring.png")


if __name__ == "__main__":
    main()

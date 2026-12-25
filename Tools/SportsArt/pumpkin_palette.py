"""The winter sports' colours for Halloween: the Christmas palette, its snow turned to pumpkin, its red to purple, its carrots to stems.
uv run --with pillow --python 3.12 python Tools/SportsArt/pumpkin_palette.py <Xmas_Palette.png> <out.png>"""
import sys
from PIL import Image
im = Image.open(sys.argv[1]).convert("RGB"); W = im.width // 32
TO = {0: (236, 120, 28), 1: (214, 98, 20), 11: (244, 136, 40), 12: (200, 88, 18), 29: (246, 146, 52), 3: (74, 104, 34), 8: (98, 39, 127), 25: (120, 52, 156)}
px = im.load()
for c, (r, g, b) in TO.items():
    top = max(sum(px[x, y]) for x in range(c * W, c * W + W) for y in range(im.height)) or 1
    for x in range(c * W, c * W + W):
        for y in range(im.height):
            k = 0.35 + 0.65 * sum(px[x, y]) / top
            px[x, y] = (int(r * k), int(g * k), int(b * k))
im.save(sys.argv[2])

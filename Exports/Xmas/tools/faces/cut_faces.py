"""Cuts the user's GPT face sheet (4 x 4, white background) into Snow_Faces.png (2048 x 2048, 4 x 4 cells of 512,
alpha cut-out). Same cell order as the old atlas (faces.py): 0-7 snowballs, 8-13 the boxing snowman, 14-15 new.
- The white outside the faces becomes transparent (flood fill from each cell's edge); whites inside the outlines
  (eyes, teeth) stay white. The soft edge gets alpha from how far its colour is from white toward the nearest solid
  colour, so the cut-out edge sits on the drawn line.
- One scale for all 16 (the faces keep their sizes relative to each other): the median core width becomes
  WIDTH of the cell (the old faces were 0.53 wide). Core = the face without its yellow sparkles and blue drops; the
  core's box is centred at (0.5, MID_Y). A face whose whole drawing would pass MARGIN of the cell edge is shrunk.
Run: uv run --python 3.14 --with pillow --with numpy --with scipy python -I cut_faces.py <sheet> <out.png> <preview.png>
"""
import sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as ndi

CELL = 512
GRID = 4
WIDTH = 0.53
MID_Y = 0.51
MARGIN = 0.05
BG_MIN = 200          # a pixel whose darkest channel is at least this counts as background, if it reaches the edge
OFFSETS = {}           # cell -> (dx, dy) in cell units, by eye after a preview


def bands(mask_sum, n):
    """The n ink bands along one axis (runs of non-zero sums), merged down to n by closing the smallest gaps."""
    runs, start = [], None
    for i, v in enumerate(mask_sum):
        if v and start is None:
            start = i
        if not v and start is not None:
            runs.append([start, i - 1]); start = None
    if start is not None:
        runs.append([start, len(mask_sum) - 1])
    while len(runs) > n:
        gaps = [runs[i + 1][0] - runs[i][1] for i in range(len(runs) - 1)]
        i = int(np.argmin(gaps))
        runs[i] = [runs[i][0], runs[i + 1][1]]
        del runs[i + 1]
    return runs


def cut_cell(rgb):
    """RGBA float (0-1) of one source cell: background out, soft edge alpha, solid colours kept."""
    h, w, _ = rgb.shape
    lo = rgb.min(axis=2)
    light = lo >= BG_MIN
    lab, _ = ndi.label(light)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    outside = np.isin(lab, list(edge))
    inside = ~outside
    # Solid colour: inside pixels at least 2.5 px from the outside (thin lines: any inside pixel).
    depth = ndi.distance_transform_edt(inside)
    solid = depth >= 2.5
    _, (iy, ix) = ndi.distance_transform_edt(~solid, return_indices=True)
    _, (jy, jx) = ndi.distance_transform_edt(~inside, return_indices=True)
    far = np.hypot(iy - np.arange(h)[:, None], ix - np.arange(w)[None, :]) > 6
    fy = np.where(far, jy, iy)
    fx = np.where(far, jx, ix)
    fg = rgb[fy, fx].astype(float)
    p = rgb.astype(float)
    white = np.array([255.0, 255.0, 255.0])
    a_num = ((white - p) * (white - fg)).sum(axis=2)
    a_den = ((white - fg) ** 2).sum(axis=2)
    alpha = np.where(a_den > 1, a_num / np.maximum(a_den, 1), 0.0)
    alpha = np.clip(alpha, 0, 1)
    # Far from any drawing: nothing (webp noise in the white).
    alpha[outside & (depth == 0) & (ndi.distance_transform_edt(outside) > 4)] = 0
    alpha[inside] = 1.0
    colour = np.where(outside[..., None], fg, p)
    return np.dstack([colour / 255.0, alpha])


def core_box(rgba):
    """The face's box without its yellow sparkles / blue drops (parts mostly that colour)."""
    a = rgba[..., 3] > 0.5
    lab, n = ndi.label(a)
    c = rgba[..., :3] * 255
    yellow = (c[..., 0] > 200) & (c[..., 1] > 170) & (c[..., 2] < 140)
    blue = (c[..., 2] > 200) & (c[..., 0] < 200) & (c[..., 1] > 170)
    keep = np.zeros_like(a)
    for k in range(1, n + 1):
        part = lab == k
        size = part.sum()
        if size < 30:
            continue
        if (yellow & part).sum() + (blue & part).sum() > 0.3 * size:
            continue
        keep |= part
    ys, xs = np.nonzero(keep if keep.any() else a)
    return xs.min(), xs.max(), ys.min(), ys.max()


def main():
    src, out, preview = sys.argv[1:4]
    im = np.asarray(Image.open(src).convert('RGB')).astype(np.uint8)
    ink = im.min(axis=2) < 225
    cols = bands(ink.sum(axis=0) > 0, GRID)
    rows = bands(ink.sum(axis=1) > 0, GRID)
    print('columns', cols, 'rows', rows)
    pad = 12
    cells = []
    for r in range(GRID):
        for c in range(GRID):
            x0, x1 = cols[c][0] - pad, cols[c][1] + pad
            y0, y1 = rows[r][0] - pad, rows[r][1] + pad
            rgba = cut_cell(im[max(0, y0):y1 + 1, max(0, x0):x1 + 1])
            cells.append(rgba)
    cores = [core_box(c) for c in cells]
    widths = [b[1] - b[0] + 1 for b in cores]
    scale = WIDTH * CELL / float(np.median(widths))
    print('core widths', widths, 'scale %.3f' % scale)
    atlas = Image.new('RGBA', (CELL * GRID, CELL * GRID), (255, 255, 255, 0))
    report = []
    for i, rgba in enumerate(cells):
        h, w, _ = rgba.shape
        x0, x1, y0, y1 = cores[i]
        cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
        ys, xs = np.nonzero(rgba[..., 3] > 0.02)
        s = scale
        dx, dy = OFFSETS.get(i, (0.0, 0.0))
        tx, ty = (0.5 + dx) * CELL, (MID_Y + dy) * CELL
        # Shrink if any of the drawing would pass the margin.
        lim = (1 - MARGIN) * CELL
        for _ in range(20):
            L, R = tx + (xs.min() - cx) * s, tx + (xs.max() - cx) * s
            T, B = ty + (ys.min() - cy) * s, ty + (ys.max() - cy) * s
            if L >= MARGIN * CELL and R <= lim and T >= MARGIN * CELL and B <= lim:
                break
            s *= 0.97
        # Premultiplied resize (no dark or white fringe), then place.
        u8 = (np.clip(rgba, 0, 1) * 255 + 0.5).astype(np.uint8)
        pim = Image.fromarray(u8, 'RGBA').convert('RGBa')
        nw, nh = max(1, int(round(w * s))), max(1, int(round(h * s)))
        pim = pim.resize((nw, nh), Image.LANCZOS).convert('RGBA')
        ox = int(round(tx - cx * s))
        oy = int(round(ty - cy * s))
        canvas = Image.new('RGBA', (CELL + 2 * nw, CELL + 2 * nh), (255, 255, 255, 0))
        canvas.alpha_composite(pim, (ox + nw, oy + nh))
        tile = canvas.crop((nw, nh, nw + CELL, nh + CELL))
        atlas.alpha_composite(tile, ((i % GRID) * CELL, (i // GRID) * CELL))
        a = np.asarray(tile)[..., 3]
        yy, xx = np.nonzero(a > 127)
        report.append('%2d scale %.3f  x %.3f-%.3f  y %.3f-%.3f' % (i, s, xx.min() / CELL, xx.max() / CELL, yy.min() / CELL, yy.max() / CELL))
    # Transparent pixels: white colour (the snow behind), so mip maps fade toward snow.
    arr = np.asarray(atlas).copy()
    arr[arr[..., 3] == 0, :3] = 255
    Image.fromarray(arr, 'RGBA').save(out)
    print('\n'.join(report))

    # Preview: each cell on a snow disc, cut at 0.5 like the material; full size and the headset's 256 a face.
    def disc(size):
        img = Image.new('RGBA', (size, size), (40, 46, 66, 255))
        d = ImageDraw.Draw(img)
        for k in range(50):
            t = k / 49
            r = size * 0.49 * (1 - t)
            v = int(196 + 54 * t)
            d.ellipse([size / 2 - r - size * 0.03 * t, size / 2 - r - size * 0.04 * t,
                       size / 2 + r - size * 0.03 * t, size / 2 + r - size * 0.04 * t], fill=(v - 8, v - 3, min(255, v + 5), 255))
        return img

    full = Image.fromarray(arr, 'RGBA')
    for name, size in (('', 512), ('_quest', 256)):
        sheet = Image.new('RGBA', (size * GRID, size * GRID), (30, 30, 40, 255))
        small = full.resize((size * GRID, size * GRID), Image.LANCZOS) if size != 512 else full
        sa = np.asarray(small).copy()
        sa[..., 3] = np.where(sa[..., 3] >= 128, 255, 0)
        cut = Image.fromarray(sa, 'RGBA')
        for i in range(GRID * GRID):
            x, y = (i % GRID) * size, (i // GRID) * size
            d = disc(size)
            d.alpha_composite(cut.crop((x, y, x + size, y + size)))
            ImageDraw.Draw(d).text((6, 4), str(i), fill=(255, 220, 90, 255))
            sheet.alpha_composite(d, (x, y))
        p = preview.replace('.png', name + '.png')
        sheet.convert('RGB').save(p)
        print(p)


if __name__ == '__main__':
    main()

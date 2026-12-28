"""Winter specimen card, step 2: the card. uv run --python 3.12 --with pillow --with numpy python card.py
The old card's own paper, border, pins, tags, numerals and arrows (Exports/Lair/paint_specimen_card.py, same numbers, twice the size),
with the four winter spiders of spiders.py. Writes Winter_Specimen_Card.png (1024) and Winter_Specimen_Card_512.png."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); K = 2; SIZE = 512 * K


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0.0, 1.0); return t * t * (3 - 2 * t)


def noise(cells, seed):
    small = np.random.default_rng(seed).random((cells, cells)).astype(np.float32)
    return np.asarray(Image.fromarray((small * 255).astype(np.uint8)).resize((SIZE, SIZE), Image.BICUBIC), float) / 255.0


def paper():
    yy, xx = np.mgrid[0:SIZE, 0:SIZE] / SIZE; rgb = np.zeros((SIZE, SIZE, 3)) + np.array([214, 196, 150], float)
    rgb *= (0.92 + 0.12 * noise(6, 3))[..., None]; edge = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)); rgb *= (0.72 + 0.28 * smoothstep(0.0, 0.16, edge))[..., None]
    stains = smoothstep(0.62, 0.8, noise(9, 17)); rgb = rgb * (1 - 0.18 * stains[..., None]) + np.array([150, 112, 62]) * 0.18 * stains[..., None]
    border = (edge > 0.035) & (edge < 0.043); rgb[border] = rgb[border] * 0.45; return rgb


def blur(a, r): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), float) / 255.0


def place(card, picture, centre, size, glow=0.0, ink=0.0):
    """A spider with its soft shadow, a thin ink line round it (white snow on pale paper needs it) and, for IV, the green glow."""
    im = picture.resize((size, size), Image.LANCZOS); pad = size // 4; full = Image.new('RGBA', (size + 2 * pad,) * 2); full.paste(im, (pad, pad)); q = np.asarray(full, float); alpha = q[..., 3] / 255.0; col = q[..., :3]
    n = size + 2 * pad; x0, y0 = centre[0] - n // 2, centre[1] - n // 2; ax, ay = max(0, -x0), max(0, -y0); bx, by = min(n, SIZE - x0), min(n, SIZE - y0)
    halo = np.clip(blur(alpha, size * .055) * 1.9, 0, 1); wide = np.clip(blur(alpha, size * .11) * 1.3, 0, 1); shadow = blur(alpha, size * .025); d = size // 40; sh = np.zeros_like(shadow); sh[d:, d:] = shadow[:-d, :-d]
    line = np.clip(blur(alpha, 2.2) * 2.6, 0, 1); win = (slice(ay, by), slice(ax, bx)); sub = card[y0 + ay:y0 + by, x0 + ax:x0 + bx]; g = lambda a: a[win][..., None]
    if glow: sub[:] = sub * (1 - g(wide) * .42 * glow) + np.array([96, 214, 84]) * g(wide) * .42 * glow; sub[:] = sub * (1 - g(halo) * .55 * glow) + np.array([124, 255, 104]) * g(halo) * .55 * glow
    sub *= 1 - .35 * g(sh) * (1 - .5 * glow); sub[:] = sub * (1 - g(line) * ink) + np.array([42, 40, 74]) * g(line) * ink
    sub[:] = sub * (1 - g(alpha)) + col[win] * g(alpha)


def numeral(draw, text, cx, cy, h, colour):
    """Roman numerals from strokes (I and V only), centred at cx, cy."""
    w_i, w_v, gap = h * 0.12, h * 0.55, h * 0.18; widths = [w_i if c == 'I' else w_v for c in text]; x = cx - (sum(widths) + gap * (len(text) - 1)) / 2; top, bot = cy - h / 2, cy + h / 2; lw = max(2, int(h * 0.13))
    for c, wd in zip(text, widths):
        if c == 'I': draw.line([(x + wd / 2, top), (x + wd / 2, bot)], fill=colour, width=lw)
        else: draw.line([(x, top), (x + wd / 2, bot), (x + wd, top)], fill=colour, width=lw, joint='curve')
        x += wd + gap


card = paper(); centres = [(134, 130), (378, 130), (134, 356), (378, 356)]
for i, (x, y) in enumerate(centres): place(card, Image.open(os.path.join(HERE, 'render', f'Spider_{i + 1}.png')).convert('RGBA'), (x * K, y * K), 200 * K, glow=1.0 if i == 3 else 0.0, ink=(0, .55, .75, .75)[i])
SS = 2; img = Image.fromarray(np.clip(card, 0, 255).astype(np.uint8)).resize((SIZE * SS,) * 2, Image.BICUBIC); d = ImageDraw.Draw(img); ink = (52, 36, 26); k = K * SS      # the drawing at twice the size, for smooth lines
for i, (x, y) in enumerate(centres):
    px, py = x * k, (y - 34) * k; r = lambda a, b, c, e: [px + a * k, py + b * k, px + c * k, py + e * k]
    d.ellipse(r(-7, -7, 7, 7), fill=(40, 30, 30)); d.ellipse(r(-3, -4, 1, 0), fill=(200, 190, 180))
    tx, ty = x * k, (y + 98) * k; d.rectangle([tx - 26 * k, ty - 11 * k, tx + 26 * k, ty + 11 * k], fill=(232, 220, 186), outline=ink, width=2 * k); numeral(d, ['I', 'II', 'III', 'IV'][i], tx, ty, 14 * k, ink)
for q in ((222, 130, 290, 130), (318, 214, 196, 270), (222, 356, 290, 356)):
    a, b = np.array(q[:2], float) * k, np.array(q[2:], float) * k; v = (b - a) / np.linalg.norm(b - a); n = np.array([-v[1], v[0]]); d.line([tuple(a), tuple(b - v * 6 * k)], fill=ink, width=3 * k); d.polygon([tuple(b), tuple(b - v * 12 * k + n * 6 * k), tuple(b - v * 12 * k - n * 6 * k)], fill=ink)
img = img.resize((SIZE, SIZE), Image.LANCZOS); img.save(os.path.join(HERE, 'Winter_Specimen_Card.png')); img.resize((512, 512), Image.LANCZOS).save(os.path.join(HERE, 'Winter_Specimen_Card_512.png'))

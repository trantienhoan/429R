"""The riddle gates' picture sheet: digits, signs, the four things to count, check, cross, flame, pointer, card.
uv run --python 3.12 --with pillow python -I Tools/Art/Riddle_Gate/sheet.py ; writes Assets/M_Textures/Riddle_Gate/Riddle_Signs.png
8 x 4 cells of 128 (order: GateSign in RunnerPuzzle.cs). White parts are tinted in the game; the dark rim is baked in.
Digits and most signs: the Knight's font (Socake); what it hasn't got is drawn here."""
import math, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'M_Textures', 'Riddle_Gate', 'Riddle_Signs.png'); os.makedirs(os.path.dirname(OUT), exist_ok=True)
C, K = 128, 4; S = C * K                                   # a cell, and how much larger it is drawn
DARK, WHITE = (3, 26, 18), (255, 255, 255)
font = lambda size: ImageFont.truetype(os.path.join(ROOT, 'Assets', 'Fonts', 'socake', 'Socake.ttf'), size)

def grow(mask, r): return mask.filter(ImageFilter.GaussianBlur(r * K * .55)).point(lambda v: 255 if v > 26 else 0) if r else mask
def cell(fill, rim=6.5, ring=None):
    """fill: an RGBA picture (S x S). rim: the dark edge round it, in cell pixels; ring: a colour between them."""
    a = fill.getchannel('A').point(lambda v: 255 if v > 127 else 0); out = Image.new('RGBA', (S, S), DARK + (0,))
    if ring: out.paste(DARK + (255,), mask=grow(a, rim + 4.5)); out.paste(ring + (255,), mask=grow(a, 4.5))
    else: out.paste(DARK + (255,), mask=grow(a, rim))
    out.paste(fill, mask=fill.getchannel('A')); return out
def blank(): im = Image.new('RGBA', (S, S), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
P = lambda *v: tuple(x * K for x in v)

widths = []
def glyph(ch, high, bold=2.2, wide=100):
    """A letter, as high as asked (cell pixels), in the middle; a little bolder than the font."""
    size = 900; f = font(size); box = f.getbbox(ch, stroke_width=0); w, h = box[2] - box[0], box[3] - box[1]
    im = Image.new('L', (w + 200, h + 200), 0); ImageDraw.Draw(im).text((100 - box[0], 100 - box[1]), ch, font=f, fill=255); im = im.crop(im.getbbox())
    k = min(high * K / im.height, wide * K / im.width); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    m = Image.new('L', (S, S), 0); m.paste(im, ((S - im.width) // 2, (S - im.height) // 2)); m = grow(m.point(lambda v: 255 if v > 127 else 0), bold)
    b = m.getbbox(); widths.append(round((b[2] - b[0]) / S, 3)); im2 = Image.new('RGBA', (S, S), WHITE + (0,)); im2.paste(WHITE + (255,), mask=m); return cell(im2)
def four():
    """An open 4 in the font's brush: the font's own one closes up from afar and reads as a 9, and a sum must not be misread."""
    m = Image.new('L', (S, S), 0); d = ImageDraw.Draw(m); at = lambda x, y: (K * (x + (64 - y) * .2), K * y); w = 8.6
    for line in (((45, 21), (31, 73), (97, 73)), ((79, 42), (79, 107))):
        q = [at(*p) for p in line]; d.line(q, fill=255, width=round(2 * w * K), joint='curve')
        for x, y in q: d.ellipse((x - w * K, y - w * K, x + w * K, y + w * K), fill=255)
    b = m.getbbox(); widths.append(round((b[2] - b[0]) / S, 3)); im = Image.new('RGBA', (S, S), WHITE + (0,)); im.paste(WHITE + (255,), mask=m)
    return cell(ImageChops.offset(im, (S - b[0] - b[2]) // 2, (S - b[1] - b[3]) // 2))
def shape(draw, rim=6.5, ring=None):
    im, d = blank(); draw(im, d); b = im.getbbox(); widths.append(round((b[2] - b[0]) / S, 3)); return cell(im, rim, ring)

def star(cx, cy, r, k=.47, n=5, turn=-90): return [(K * (cx + (r if i % 2 == 0 else r * k) * math.cos(math.radians(turn + 180 * i / n))), K * (cy + (r if i % 2 == 0 else r * k) * math.sin(math.radians(turn + 180 * i / n)))) for i in range(2 * n)]
def soft(im, pts, colour, r):
    m = Image.new('L', (S, S), 0); ImageDraw.Draw(m).polygon(pts, fill=255); m = m.filter(ImageFilter.GaussianBlur(r * K)).point(lambda v: 255 if v > 127 else 0); im.paste(colour + (255,), mask=m)
def curve(points, n=24):
    out = []                                               # Catmull-Rom, closed
    for i in range(len(points)):
        a, b, c, d = (points[(i + j - 1) % len(points)] for j in range(4))
        for s in range(n):
            t = s / n; out.append(tuple(K * .5 * (2 * b[q] + (c[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * c[q] - d[q]) * t * t + (3 * b[q] - a[q] - 3 * c[q] + d[q]) * t ** 3) for q in (0, 1)))
    return out

def candy(im, d):
    pink, deep, pale = (255, 92, 132), (222, 44, 96), (255, 226, 236)
    for side in (-1, 1): soft(im, [(K * (64 + side * x), K * y) for x, y in ((20, 64), (54, 36), (46, 64), (54, 92))], deep, 2)
    d.ellipse(P(30, 32, 98, 96), fill=pink + (255,))
    m = Image.new('L', (S, S), 0); md = ImageDraw.Draw(m)
    for a in range(0, 360, 90): md.pieslice(P(30, 32, 98, 96), a, a + 40, fill=255)
    im.paste(pale + (255,), mask=m); d.ellipse(P(55, 55, 73, 73), fill=pink + (255,))
def clover(im, d):
    green, light = (62, 190, 62), (128, 232, 96)
    d.line([P(64, 64), P(70, 92), P(80, 108)], fill=green + (255,), width=8 * K)
    for a in (45, 135, 225, 315):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); at = lambda u, v: (K * (64 + u * c - v * s), K * (60 + u * s + v * c))
        soft(im, [at(2, 0), at(18, -17), at(33, -19), at(41, -9), at(36, 0), at(41, 9), at(33, 19), at(18, 17)], green, 2.6)
        d.line([at(10, 0), at(27, 0)], fill=light + (255,), width=5 * K)
def pumpkin(im, d):
    orange, deep, stem = (255, 138, 28), (226, 92, 10), (86, 160, 50)
    soft(im, [(K * x, K * y) for x, y in ((58, 40), (56, 18), (74, 14), (72, 24), (70, 40))], stem, 1.5)
    for x, w, c in ((36, 25, deep), (92, 25, deep), (49, 26, orange), (79, 26, orange)): d.ellipse(P(x - w, 34, x + w, 108), fill=c + (255,))
    d.ellipse(P(45, 31, 83, 110), fill=(255, 164, 58, 255))
def starry(im, d): soft(im, star(64, 68, 56), (255, 206, 48), 2.4); soft(im, star(64, 67, 30), (255, 236, 140), 1.6)
def check(im, d): soft(im, [(K * x, K * y) for x, y in ((14, 66), (30, 52), (50, 74), (96, 20), (114, 34), (52, 106))], WHITE, 2.5)
def cross(im, d): soft(im, [(K * (64 + x), K * (64 + y)) for x, y in ((-46, -30), (-30, -46), (0, -16), (30, -46), (46, -30), (16, 0), (46, 30), (30, 46), (0, 16), (-30, 46), (-46, 30), (-16, 0))], WHITE, 2.5)
def flame(im, d):
    for k, c in ((1, (255, 104, 22)), (.68, (255, 176, 36)), (.38, (255, 240, 150))):
        d.polygon(curve([(64 + (x - 64) * k, 112 + (y - 112) * k) for x, y in ((64, 114), (28, 100), (22, 70), (40, 44), (48, 54), (60, 10), (84, 40), (106, 72), (98, 102))]), fill=c + (255,))
def pointer(im, d): soft(im, [(K * x, K * y) for x, y in ((64, 104), (18, 52), (42, 52), (42, 22), (86, 22), (86, 52), (110, 52))], WHITE, 3)
def card(im, d): d.rounded_rectangle(P(8, 8, 120, 120), 18 * K, fill=WHITE + (255,))
def plate(im, d): d.rectangle((0, 0, S, S), fill=WHITE + (255,))

IVORY = (255, 243, 212)
cells = [four() if c == '4' else glyph(c, 100) for c in '0123456789'] + [glyph('+', 74), glyph('-', 26, 3.2, 74), glyph('×', 70, 2.6), glyph('÷', 80), glyph('=', 52, 3), glyph('?', 104)]
cells += [shape(f, 4, IVORY) for f in (candy, clover, pumpkin, starry)] + [shape(check, 6), shape(cross, 6), shape(flame, 4, IVORY), shape(pointer, 6), shape(card, 0), shape(plate, 0)]
sheet = Image.new('RGBA', (8 * C, 4 * C), DARK + (0,))
for i, im in enumerate(cells):
    small = im.resize((C, C), Image.LANCZOS)               # (the empty places keep the rim's colour: no light fringe when it's far)
    bare = Image.new('RGB', im.size, DARK); bare.paste(im.convert('RGB'), mask=im.getchannel('A').point(lambda v: 255 if v else 0)); bare = bare.resize((C, C), Image.LANCZOS); bare.putalpha(small.getchannel('A'))
    sheet.paste(bare, ((i % 8) * C, (i // 8) * C))
sheet.save(OUT); print('widths', widths)
back = Image.new('RGB', sheet.size, (11, 74, 51)); back.paste(sheet, mask=sheet.getchannel('A')); os.makedirs(r'C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-26/riddle_gates/art', exist_ok=True)
view = Image.new('RGB', (1024, 620), (11, 74, 51)); view.paste(back, (0, 0)); far = sheet.resize((256, 128), Image.LANCZOS); view.paste(far, (10, 490), far); far = sheet.resize((176, 88), Image.LANCZOS); view.paste(far, (300, 500), far)
view.save(r'C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-26/riddle_gates/art/sheet_view.png')

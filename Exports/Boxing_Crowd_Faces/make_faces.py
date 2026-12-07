"""Boxing Gate crowd faces: 16 funny carved-pumpkin faces in a 4x4 atlas (12 everyday faces + 4 reactions).
Writes Crowd_Faces.png (RGBA: carved holes glow, cut edges dark, drawn marks dark, the rest see-through) and
Crowd_Faces_Glow.png (the emission: only the carved holes and a little of the tongues), plus a preview on orange.
Usage: python make_faces.py <out folder>"""
import math, os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 1024          # one face, drawn big then shrunk (smooth edges)
CELL = 256        # one face in the atlas
GRID = 4
RIM = 22          # the cut edge round every hole, px at S

EDGE = (224, 84, 14)
CORE = (255, 232, 128)
RIM_COL = (58, 24, 5)
INK = (34, 17, 10)
TONGUE_DARK = (184, 48, 79)
TONGUE_LIGHT = (255, 122, 149)
TONGUE_LINE = (122, 26, 51)


def P(x, y):
    return (x * S, y * S)


def ell(d, cx, cy, rx, ry):
    d.ellipse([P(cx - rx, cy - ry), P(cx + rx, cy + ry)], fill=255)


def poly(d, pts):
    d.polygon([P(x, y) for x, y in pts], fill=255)


def stroke(d, pts, w):
    q = [P(x, y) for x, y in pts]
    d.line(q, fill=255, width=int(w * S), joint="curve")
    r = w * S / 2
    for x, y in (q[0], q[-1]):
        d.ellipse([x - r, y - r, x + r, y + r], fill=255)


def arc(cx, cy, rx, ry, a0, a1, n=32):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def heart(cx, cy, s):
    pts = []
    for i in range(64):
        t = 2 * math.pi * i / 64
        x = 16 * math.sin(t) ** 3
        y = 13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)
        pts.append((cx + x * s / 32, cy - y * s / 32))
    return pts


def star(cx, cy, ro, ri, n=5, turn=-90):
    pts = []
    for i in range(n * 2):
        r = ro if i % 2 == 0 else ri
        a = math.radians(turn + 180 * i / n)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def grin(cx, cy, w, top, deep, flat=0.0):
    """A crescent smile: the top edge sags 'top', the bottom 'deep' (fractions of the cell)."""
    upper = [(cx - w + 2 * w * i / 32, cy + top * math.sin(math.pi * i / 32) - flat) for i in range(33)]
    lower = [(cx + w - 2 * w * i / 32, cy + deep * math.sin(math.pi * i / 32)) for i in range(33)]
    return upper + lower


def dmouth(cx, cy, w, h, lift=0.02):
    """An open D mouth: a slightly curved top, a half-oval bottom."""
    top = [(cx - w + 2 * w * i / 24, cy + lift * math.sin(math.pi * i / 24)) for i in range(25)]
    bottom = arc(cx, cy, w, h, 0, 180)
    return top + bottom


# ---------------------------------------------------------------- the faces
# Each draws on 4 masks: g (carved, glowing), s (uncut islands inside a hole: teeth, pupils), k (drawn ink), t (tongue)
# and may add coloured bits to extra [(mask, colour)].

def goofy(g, s, k, t, extra):
    ell(g, .31, .35, .12, .13); ell(g, .69, .33, .12, .13)
    ell(s, .35, .40, .045, .045); ell(s, .64, .28, .045, .045)
    poly(g, dmouth(.5, .58, .27, .2))
    poly(s, [(.46, .57), (.54, .57), (.54, .66), (.46, .66)])


def bleh(g, s, k, t, extra):
    stroke(g, [(.22, .26), (.36, .34), (.22, .42)], .06)
    stroke(g, [(.78, .26), (.64, .34), (.78, .42)], .06)
    poly(g, arc(.5, .6, .2, .1, 0, 360))
    tongue = arc(.52, .74, .1, .15, -10, 190) + [(.42, .62), (.62, .62)]
    poly(t, tongue)
    stroke(extra_mask(extra, TONGUE_LINE), [(.52, .68), (.52, .8)], .018)


def wink(g, s, k, t, extra):
    stroke(g, arc(.31, .36, .1, .06, 200, 340), .055)
    ell(g, .69, .34, .11, .13); ell(s, .69, .36, .045, .05)
    poly(g, grin(.53, .58, .25, .03, .2))
    poly(t, arc(.62, .68, .065, .05, 0, 360))


def buck(g, s, k, t, extra):
    ell(g, .32, .33, .08, .13); ell(g, .68, .33, .08, .13)
    poly(g, grin(.5, .56, .3, .05, .2))
    poly(s, [(.4, .565), (.49, .565), (.49, .7), (.4, .7)])
    poly(s, [(.51, .565), (.6, .565), (.6, .7), (.51, .7)])


def shades(g, s, k, t, extra):
    lens = lambda x0, x1: [(x0, .25), (x1, .25), (x1 - .02, .38), (x0 + .05, .42), (x0 + .01, .36)]
    poly(k, lens(.15, .46)); poly(k, [(x2, y) for x2, y in [(1 - x, y) for x, y in lens(.15, .46)]])
    stroke(k, [(.44, .28), (.56, .28)], .035)
    stroke(k, [(.15, .27), (.06, .23)], .025); stroke(k, [(.85, .27), (.94, .23)], .025)
    glint = extra_mask(extra, (170, 180, 192))
    stroke(glint, [(.21, .3), (.27, .28)], .02); stroke(glint, [(.62, .3), (.68, .28)], .02)
    poly(g, grin(.56, .6, .22, .02, .13))


def hearts(g, s, k, t, extra):
    poly(g, heart(.31, .34, .27)); poly(g, heart(.69, .34, .27))
    poly(g, dmouth(.5, .6, .24, .19))
    poly(t, arc(.5, .73, .1, .06, 0, 360))


def mustache(g, s, k, t, extra):
    poly(g, [(.22, .42), (.31, .24), (.4, .42)]); poly(g, [(.6, .42), (.69, .24), (.78, .42)])
    poly(g, grin(.5, .7, .14, .02, .08))
    for side in (-1, 1):
        pts = [(.5, .58)] + [(.5 + side * (.04 + .22 * i / 20), .58 + .05 * math.sin(math.pi * i / 20) - .07 * (i / 20) ** 3) for i in range(21)]
        pts += [(.5 + side * (.26 - .22 * i / 20), .52 + .08 * (1 - i / 20) * 0 + .045 * math.sin(math.pi * (1 - i / 20))) for i in range(21)]
        poly(k, pts)
        ell(k, .5 + side * .27, .5, .035, .035)


def nervous(g, s, k, t, extra):
    ell(g, .32, .37, .1, .11); ell(g, .68, .37, .1, .11)
    ell(s, .32, .39, .04, .04); ell(s, .68, .39, .04, .04)
    stroke(k, [(.2, .2), (.4, .15)], .04); stroke(k, [(.6, .15), (.8, .2)], .04)
    zig = [(.22 + .56 * i / 8, .66 + (.05 if i % 2 else -.03)) for i in range(9)]
    stroke(g, zig, .06)
    drop = extra_mask(extra, (127, 208, 255))
    poly(drop, arc(.86, .3, .045, .055, -10, 190) + [(.86, .19)])


def kissy(g, s, k, t, extra):
    stroke(g, arc(.31, .38, .1, .08, 200, 340), .05); stroke(g, arc(.69, .38, .1, .08, 200, 340), .05)
    poly(t, arc(.5, .64, .07, .085, 0, 360))
    ell(s, .5, .64, .025, .035)
    poly(g, heart(.78, .62, .14))


def silly(g, s, k, t, extra):
    ell(g, .3, .33, .13, .14); ell(s, .27, .37, .05, .05)
    ell(g, .7, .36, .07, .075)
    wave = [(.22 + .56 * i / 24, .6 + .05 * math.sin(i / 24 * 2.5 * math.pi)) for i in range(25)]
    poly(g, wave + [(x, y + .1 + .04 * math.sin(math.pi * (x - .22) / .56)) for x, y in reversed(wave)])
    poly(t, [(.56, .65), (.7, .64), (.72, .78), (.66, .84), (.6, .8)])


def toothy(g, s, k, t, extra):
    poly(g, [(.2, .3), (.42, .33), (.36, .44), (.24, .43)]); poly(g, [(.8, .3), (.58, .33), (.64, .44), (.76, .43)])
    stroke(k, [(.18, .2), (.42, .27)], .045); stroke(k, [(.82, .2), (.58, .27)], .045)
    poly(g, grin(.5, .55, .32, .06, .24))
    for i in range(5):
        x = .27 + i * .115
        poly(s, [(x, .585 + .02 * math.sin(math.pi * (x - .18) / .64)), (x + .07, .585 + .02 * math.sin(math.pi * (x - .11) / .64)), (x + .035, .66)])


def classic(g, s, k, t, extra):
    poly(g, [(.2, .43), (.31, .23), (.42, .43)]); poly(g, [(.58, .43), (.69, .23), (.8, .43)])
    poly(g, [(.45, .53), (.5, .45), (.55, .53)])
    poly(g, grin(.5, .58, .3, .05, .2))
    poly(s, [(.37, .62), (.44, .62), (.44, .7), (.37, .7)])
    poly(s, [(.56, .62), (.63, .62), (.63, .7), (.56, .7)])


# Reactions (12-15): laugh, party, scared, gasp.
def laugh(g, s, k, t, extra):
    stroke(g, [(.2, .24), (.37, .32), (.2, .4)], .065)
    stroke(g, [(.8, .24), (.63, .32), (.8, .4)], .065)
    poly(g, dmouth(.5, .5, .3, .34, .0))
    poly(t, arc(.5, .77, .15, .08, 0, 360))


def party(g, s, k, t, extra):
    poly(g, star(.3, .33, .14, .06)); poly(g, star(.7, .33, .14, .06))
    poly(g, dmouth(.5, .55, .3, .26))
    poly(s, [(.38, .55), (.62, .55), (.6, .6), (.4, .6)])
    poly(t, arc(.5, .74, .12, .06, 0, 360))


def scared(g, s, k, t, extra):
    ell(g, .31, .34, .13, .15); ell(g, .69, .34, .13, .15)
    ell(s, .31, .35, .035, .035); ell(s, .69, .35, .035, .035)
    stroke(k, [(.18, .15), (.4, .19)], .04); stroke(k, [(.6, .19), (.82, .15)], .04)
    ring = [(.5 + .14 * math.cos(a) + .012 * math.sin(9 * a), .68 + .15 * math.sin(a) + .012 * math.cos(9 * a)) for a in [2 * math.pi * i / 64 for i in range(64)]]
    poly(g, ring)
    drop = extra_mask(extra, (127, 208, 255))
    poly(drop, arc(.13, .44, .045, .055, -10, 190) + [(.13, .33)])
    poly(drop, arc(.88, .5, .035, .045, -10, 190) + [(.88, .41)])


def gasp(g, s, k, t, extra):
    ell(g, .32, .36, .11, .12); ell(g, .68, .36, .11, .12)
    ell(s, .32, .38, .035, .035); ell(s, .68, .38, .035, .035)
    stroke(k, arc(.32, .2, .11, .05, 200, 340), .04); stroke(k, arc(.68, .2, .11, .05, 200, 340), .04)
    poly(g, arc(.5, .67, .09, .11, 0, 360))


FACES = [goofy, bleh, wink, buck, shades, hearts, mustache, nervous, kissy, silly, toothy, classic,
         laugh, party, scared, gasp]
NAMES = ["goofy", "bleh", "wink", "buck teeth", "shades", "hearts", "mustache", "nervous", "kissy", "silly",
         "toothy", "classic", "LAUGH", "PARTY", "SCARED", "GASP"]


def extra_mask(extra, colour):
    m = Image.new("L", (S, S), 0)
    extra.append((m, colour))
    return ImageDraw.Draw(m)


def lerp(a, b, f):
    return tuple(int(a[i] + (b[i] - a[i]) * f) for i in range(3))


def gradient(mask, dark, light, blur):
    """A fill that's 'dark' at the mask's edge and 'light' deep inside."""
    soft = mask.filter(ImageFilter.GaussianBlur(blur))
    lut = [max(0.0, min(1.0, (v - 110) / 120.0)) for v in range(256)]
    out = Image.new("RGB", (S, S))
    r = soft.point([int(dark[0] + (light[0] - dark[0]) * lut[v]) for v in range(256)])
    g = soft.point([int(dark[1] + (light[1] - dark[1]) * lut[v]) for v in range(256)])
    b = soft.point([int(dark[2] + (light[2] - dark[2]) * lut[v]) for v in range(256)])
    return Image.merge("RGB", (r, g, b))


def dilate(mask, px):
    return mask.filter(ImageFilter.MaxFilter(px * 2 + 1 if px * 2 + 1 <= 101 else 101))


def grow(mask, px):
    # MaxFilter is slow and capped: grow by a blur then a hard threshold instead.
    return mask.filter(ImageFilter.GaussianBlur(px / 2.2)).point(lambda v: 255 if v > 8 else 0)


def render(face):
    g = Image.new("L", (S, S), 0); s = Image.new("L", (S, S), 0); k = Image.new("L", (S, S), 0); t = Image.new("L", (S, S), 0)
    extra = []
    face(ImageDraw.Draw(g), ImageDraw.Draw(s), ImageDraw.Draw(k), ImageDraw.Draw(t), extra)
    g = ImageChops.subtract(g, s)
    hole = ImageChops.lighter(g, t)
    rim = ImageChops.subtract(grow(hole, RIM), hole)
    tongue_line = ImageChops.multiply(ImageChops.subtract(grow(t, 10), t), g)

    rgb = Image.new("RGB", (S, S), RIM_COL)
    rgb.paste(gradient(g, EDGE, CORE, 34), (0, 0), g)
    rgb.paste(gradient(t, TONGUE_DARK, TONGUE_LIGHT, 26), (0, 0), t)
    rgb.paste(TONGUE_LINE, (0, 0), tongue_line)
    rgb.paste(INK, (0, 0), k)
    alpha = ImageChops.lighter(ImageChops.lighter(rim, hole), k)
    glow = Image.new("RGB", (S, S), (0, 0, 0))
    glow.paste(gradient(g, EDGE, CORE, 34), (0, 0), g)
    glow.paste(gradient(t, TONGUE_DARK, TONGUE_LIGHT, 26).point(lambda v: int(v * 0.3)), (0, 0), t)
    glow.paste((0, 0, 0), (0, 0), k)
    for m, colour in extra:
        edge = ImageChops.subtract(grow(m, 12), m)
        rgb.paste(RIM_COL if colour != TONGUE_LINE else TONGUE_LINE, (0, 0), edge if colour != TONGUE_LINE else Image.new("L", (S, S), 0))
        rgb.paste(colour, (0, 0), m)
        if colour != TONGUE_LINE:
            alpha = ImageChops.lighter(alpha, grow(m, 12))
        glow.paste((0, 0, 0), (0, 0), m if colour != TONGUE_LINE else Image.new("L", (S, S), 0))
    face_rgba = rgb.copy(); face_rgba.putalpha(alpha)
    return face_rgba.resize((CELL, CELL), Image.LANCZOS), glow.resize((CELL, CELL), Image.LANCZOS)


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out, exist_ok=True)
    atlas = Image.new("RGBA", (CELL * GRID, CELL * GRID), (0, 0, 0, 0))
    glow = Image.new("RGB", (CELL * GRID, CELL * GRID), (0, 0, 0))
    for i, face in enumerate(FACES):
        a, e = render(face)
        x, y = (i % GRID) * CELL, (i // GRID) * CELL
        atlas.paste(a, (x, y)); glow.paste(e, (x, y))
        print("face", i, NAMES[i])
    # See-through pixels take the colour of the cut edge (no dark or white fringes when the texture is shrunk).
    bg = Image.new("RGBA", atlas.size, RIM_COL + (0,))
    bg.paste(atlas, (0, 0), atlas)
    out_atlas = Image.merge("RGBA", bg.split()[:3] + (atlas.split()[3],))
    out_atlas.save(os.path.join(out, "Crowd_Faces.png"))
    glow.save(os.path.join(out, "Crowd_Faces_Glow.png"))
    preview = Image.new("RGBA", atlas.size, (233, 132, 42, 255))
    preview.alpha_composite(atlas)
    d = ImageDraw.Draw(preview)
    for i, n in enumerate(NAMES):
        d.text(((i % GRID) * CELL + 6, (i // GRID) * CELL + 4), f"{i} {n}", fill=(255, 255, 255, 255))
    preview.convert("RGB").save(os.path.join(out, "preview.png"))


if __name__ == "__main__":
    main()

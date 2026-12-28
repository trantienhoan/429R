"""Castle doors: paints the one atlas (2048): colour, relief and glow. Sizes and places come from layout.py.
uv run --python 3.12 --with numpy --with pillow python paint.py
The W/C letters are the game's own font; the coin's two faces are the Revive Coin's art."""
import os, numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import layout as L
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'Textures'); REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
S = 2                                               # every picture is painted twice as big, then shrunk
def hx(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
HONEY, CARAMEL, CHESTNUT, WALNUT, CHERRY = hx('#E9A353'), hx('#C97A33'), hx('#A55830'), hx('#60351F'), hx('#801E25')
SLATE, IRON, BRASS, EMERALD, VIOLET, IVORY, AMBER = hx('#29384F'), hx('#171D2B'), hx('#F4BF52'), hx('#126349'), hx('#8639D6'), hx('#FFF0C9'), hx('#FFB649')
WHITE = np.ones(3)
rng = np.random.default_rng(429)
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t):
    t = np.asarray(t); return a + (b - a) * (t[..., None] if t.ndim == 2 else t)
def noise(h, w, ny, nx):
    g = rng.random((ny + 2, nx + 2)); v = np.linspace(0, ny, h, endpoint=False); u = np.linspace(0, nx, w, endpoint=False)
    vi, ui = v.astype(int), u.astype(int); vf = (v - vi)[:, None]; uf = (u - ui)[None]; vf = vf * vf * (3 - 2 * vf); uf = uf * uf * (3 - 2 * uf)
    return (g[vi][:, ui] * (1 - uf) + g[vi][:, ui + 1] * uf) * (1 - vf) + (g[vi + 1][:, ui] * (1 - uf) + g[vi + 1][:, ui + 1] * uf) * vf - .5
ATLAS = np.zeros((L.N, L.N, 3)); GLOW = np.zeros((L.N, L.N, 3)); RELIEF = np.zeros((L.N, L.N)); HAVE = np.zeros((L.N, L.N), bool)

class Pic:
    """One picture: X, Z in metres from its lower left corner (or from O), c colour, h height in mm, g glow."""
    def __init__(p, name, origin=(0, 0)):
        p.name = name; p.w, p.hh, p.ppm = L.PATCHES[name]; _, _, w, h = L.RECT[name]; W, H = w * S, h * S
        yy, xx = np.mgrid[0:H, 0:W].astype(float)
        p.X = (xx + .5) / S / p.ppm * (w and p.w * p.ppm / w) + origin[0]; p.Z = p.hh - (yy + .5) / S / p.ppm * (p.hh * p.ppm / h) + origin[1]
        p.shape = (H, W); p.c = np.zeros((H, W, 3)); p.h = np.zeros((H, W)); p.g = np.zeros((H, W, 3)); p.px = 1 / p.ppm
    def fill(p, col): p.c[:] = col; return p
    def save(p):
        x, y, w, h = L.RECT[p.name]; q = L.PAD
        down = lambda a: a.reshape(h, S, w, S, -1).mean((1, 3))
        for dst, src in ((ATLAS, np.clip(p.c, 0, 1)), (GLOW, np.clip(p.g, 0, 1))):
            dst[y - q:y + h + q, x - q:x + w + q] = np.pad(down(src), ((q, q), (q, q), (0, 0)), 'edge')
        RELIEF[y - q:y + h + q, x - q:x + w + q] = np.pad(down(p.h)[..., 0] * p.ppm / 1000, q, 'edge')     # mm -> pixels
        HAVE[y - q:y + h + q, x - q:x + w + q] = True

def shade(p, d, dark, soft, on=None):
    """A soft shadow: d = distance outside a shape (metres)."""
    k = 1 - dark * np.exp(-np.clip(d, 0, None) / soft)
    p.c *= k[..., None] if on is None else np.where(on, k, 1)[..., None]

def rect_d(X, Z, cx, cz, w, h, a=0):
    c, s = np.cos(a), np.sin(a); x = (X - cx) * c + (Z - cz) * s; z = -(X - cx) * s + (Z - cz) * c
    qx, qz = np.abs(x) - w / 2, np.abs(z) - h / 2
    return np.hypot(np.clip(qx, 0, None), np.clip(qz, 0, None)) + np.minimum(np.maximum(qx, qz), 0)
def seg_d(X, Z, a, b, r=0):
    a, b = np.array(a, float), np.array(b, float); d = b - a; t = np.clip(((X - a[0]) * d[0] + (Z - a[1]) * d[1]) / (d @ d), 0, 1)
    return np.hypot(X - a[0] - t * d[0], Z - a[1] - t * d[1]) - r

def stud(p, cx, cz, r):
    dx, dz = p.X - cx, p.Z - cz; d = np.hypot(dx, dz)
    shade(p, np.hypot(dx, dz + r * .18) - r, .55, r * .22, d > r * .97)
    inside = 1 - ss(r - p.px * .8, r + p.px * .5, d); lit = np.clip(1 - np.hypot(dx + r * .28, dz - r * .34) / (r * 1.25), 0, 1)
    b = mix(np.broadcast_to(BRASS * np.array([.70, .60, .50]), p.c.shape), BRASS * 1.03, ss(0, .5, lit)); b = mix(b, hx('#FFEBAC'), .85 * ss(.62, .95, lit))
    p.c = mix(p.c, np.clip(b, 0, 1), inside); p.h = np.maximum(p.h, np.sqrt(np.clip(1 - (d / r) ** 2, 0, 1)) * r * 1000 * .55 * inside)

def diamond(p, cx, cz, rx, rz, col=BRASS):
    dx, dz = p.X - cx, p.Z - cz; m = np.abs(dx) / rx + np.abs(dz) / rz
    shade(p, (np.abs(dx) / rx + np.abs(dz + rz * .08) / rz - 1) * rz * .7, .55, rz * .13, m > .97)
    e = p.px / rz * 1.3; inside = 1 - ss(1 - e, 1 + e, m); left, up = dx < 0, dz > 0
    tone = np.select([left & up, ~left & up, left & ~up], [1.10, .97, .82], .66); b = np.clip(col[None, None] * tone[..., None], 0, 1)
    b = mix(b, np.clip(col * 1.15 + .08, 0, 1), .5 * np.exp(-(np.minimum(np.abs(dx), np.abs(dz)) / (rz * .045)) ** 2) * (m < .9))
    b = mix(b, np.clip(col * 1.15 + .12, 0, 1), ss(.84, .95, m) * (up & left) * .6); b = mix(b, col * .5, ss(.86, .98, m) * ~up * .5)
    p.c = mix(p.c, b, inside); p.h = np.maximum(p.h, (1 - m).clip(0) * rz * 1000 * .42)

# ---------------------------------------------------------------- the boards
WOODS = {'lucky': (hx('#DB8A3C'), HONEY, hx('#A9642C')), 'forgotten': (hx('#98492A'), hx('#B5653A'), hx('#65291B')), 'wc': (hx('#DE9240'), hx('#EFAE5E'), hx('#A9682D')),
         'abyss': (hx('#86202A'), hx('#A32F38'), hx('#4F1119')), 'royal': (hx('#743C24'), hx('#8F5232'), hx('#43210F')), 'plain': (hx('#C97A33'), hx('#E0974A'), hx('#8E5224'))}
def boards(kind, bare=False):
    base, top, foot = WOODS[kind]; x0 = L.WOOD_BOX[kind][0]; p = Pic(('bare_' if bare else 'wood_') + kind, (x0, L.Z0)); X, Z = p.X, p.Z; J = L.JOINTS[kind]; H, W = p.shape
    k = np.clip(np.searchsorted(J, X.ravel()).reshape(X.shape) - 1, 0, len(J) - 2); tone = np.array([1.0, .93, 1.06, .96, 1.03, .95, 1.0])[k]
    c = np.broadcast_to(base, p.c.shape) * tone[..., None]; f = (Z - L.Z0) / (L.Z1 - L.Z0)
    c = mix(c, top * tone[..., None], .55 * ss(.35, 1, f)); c = mix(c, foot, .50 * (1 - ss(0, .42, f)))
    grain = noise(H, W, 5, 150) * .6 + noise(H, W, 8, 60) * .6 + noise(H, W, 4, 18) * .5; soft = noise(H, W, 7, 5)
    c = c * (1 + .050 * grain + .06 * soft)[..., None]
    side = np.min([np.abs(X - j) for j in J], 0)
    c = c * (1 - .20 * np.exp(-((side - .017) / .010) ** 2))[..., None]
    p.c = c; p.h = grain * .22
    if bare: return p
    # the frame's shade: under the lintel and along both posts
    shade(p, L.Z1 - Z, .42, .045); shade(p, Z - L.Z0, .30, .05)
    if kind == 'royal': shade(p, L.RW - X, .34, .028); shade(p, X, .30, .020)
    else: shade(p, L.HW - np.abs(X), .34, .028)
    return p
def under(p, d, dark=.42, soft=.022): shade(p, d, dark, soft)
def chain_shadow(p, kind):
    a, b, sag = L.CHAIN[kind]; last = None
    for i in range(17):
        t = i / 16; q = (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - sag * 4 * t * (1 - t) - .030)
        if last: under(p, seg_d(p.X, p.Z, last, q, .012), .17, .022)
        last = q
    x, _ = L.LOCK[kind]; t = (x - a[0]) / (b[0] - a[0]); z = a[1] + (b[1] - a[1]) * t - sag * 4 * t * (1 - t)
    under(p, rect_d(p.X, p.Z, x, z - .205, .19, .17), .45, .025)
def seams(p, xs, col=AMBER, power=1.):
    """Warm light at a gap between two boards: a breath of it on the wood, all of it in the glow picture."""
    for x, k in xs:
        d = np.abs(p.X - x); g = np.exp(-np.clip(d - .008, 0, None) / .016) * k * power
        p.c = mix(p.c, np.clip(p.c * 1.35 + col * .10, 0, 1), g * .9); p.g = np.maximum(p.g, (col * np.array([1, .62, .35]))[None, None] * (g * .30)[..., None])

p = boards('lucky')
for z in L.STRAP_Z: under(p, rect_d(p.X, p.Z, 0, z - .010, 1.2, L.STRAP_H))
def shoe(X, Z):                                    # how far from the middle line of the horseshoe
    mid = sum(L.SHOE_R) / 2; side = np.hypot(np.abs(X) - np.interp(Z, [.02, .15, .215], [mid, mid * .915, mid * 1.04]), np.clip(Z - .19, 0, None)); return np.where(Z > .02, side, np.abs(np.hypot(X, Z) - mid))
under(p, shoe(p.X - L.SHOE[0], p.Z - L.SHOE[1] + .012) - .045, .42, .022)
d = np.hypot(p.X - L.COIN[0], p.Z - L.COIN[1]); r = L.COIN_R + .008                                    # the dark pocket the coin turns in
p.c = mix(p.c, WOODS['lucky'][2] * .34, 1 - ss(r - .003, r + .002, d)); p.c = mix(p.c, HONEY, .55 * np.exp(-((d - r - .004) / .0035) ** 2) * ss(-.02, .06, L.COIN[1] - p.Z))
under(p, np.abs(np.hypot(p.X - L.RING[0], p.Z - L.RING[1] + .102) - .082) - .014, .38, .016); under(p, rect_d(p.X, p.Z, L.RING[0], L.RING[1] + .02, .10, .11), .4, .018)
p.save()

p = boards('forgotten')
for z in L.HINGE_Z: under(p, rect_d(p.X, p.Z, -.32, z - .010, .54, L.PATCHES['hinge'][1] * .78), .38, .018)
for (cx, cz), a, size in L.CARVE:                    # a soft shade under each of the sprig's three leaves
    ca, sa = np.cos(np.radians(a)), np.sin(np.radians(a)); q = lambda x, z: (cx + (x * ca - z * sa) * size, cz + (x * sa + z * ca) * size - .010)
    d = np.min([seg_d(p.X, p.Z, q(*u), q(*v), r * size) for u, v, r in (((0, .05), (0, .42), .10), ((-.09, -.08), (-.27, .10), .08), ((.09, -.08), (.27, .10), .08), ((0, -.45), (0, 0), .01))], 0); under(p, d, .30, .014)
chain_shadow(p, 'forgotten'); seams(p, ((-.106, 1.), (.106, 1.), (.318, .45))); p.save()

p = boards('wc'); cx, cz, a = L.SIGN; under(p, rect_d(p.X, p.Z, cx, cz - .012, .46, .16, np.radians(a)), .42, .024)
under(p, rect_d(p.X, p.Z, L.ROLL[0], L.ROLL[1] - .06, .12, .20), .36, .024); chain_shadow(p, 'wc'); p.save()

p = boards('abyss'); xa, za, xb, zb = L.XARM
for s in (-1, 1): under(p, seg_d(p.X, p.Z, (-xa * s, za - .01), (xb * s, zb - .01), .062), .45, .024)
chain_shadow(p, 'abyss'); p.save()

p = boards('royal')
for a, b in L.DIAG: under(p, seg_d(p.X, p.Z, (a[0], a[1] - .01), (b[0], b[1] - .01), .062), .45, .024)
rx, rz, rr = L.RRING; under(p, np.abs(np.hypot(p.X - rx, p.Z - rz + rr + .012) - rr) - .022, .42, .022); under(p, rect_d(p.X, p.Z, rx, rz + .02, .13, .13), .4, .022)
under(p, rect_d(p.X, p.Z, L.SHIELD[0], L.SHIELD[1] - .02, .36, .38), .45, .035); seams(p, ((0, 1.),))
g = np.exp(-(p.Z - L.Z0) / .05); p.g = np.maximum(p.g, (AMBER * np.array([1, .62, .35]))[None, None] * (g * .32)[..., None]); p.c = mix(p.c, AMBER * .8, g * .35); p.save()
boards('plain').save()
for k in ('lucky', 'forgotten', 'wc', 'abyss', 'royal'): boards(k, True).save()

# ---------------------------------------------------------------- the iron and the brass
def strap(name, base, lines=None, studs=(), gems=(), r=.026, gem=(.044, .036)):
    p = Pic(name); f = p.Z / p.hh; H, W = p.shape; soft = noise(H, W, 2, 12)
    p.c = np.broadcast_to(base * 1.10, p.c.shape) * (1 + .06 * soft)[..., None]
    p.c = mix(p.c, np.clip(base * 1.55 + .02, 0, 1), .55 * ss(.80, .97, f)); p.c = mix(p.c, base * .60, .65 * (1 - ss(.03, .42, f)))
    if lines:                                       # gold borders
        b = lines; e = np.minimum(p.Z, p.hh - p.Z); on = e < b; q = np.where(p.Z > p.hh / 2, (p.hh - p.Z) / b, 1 - p.Z / b)
        gold = mix(np.broadcast_to(BRASS * 1.03, p.c.shape), hx('#FFE9A0'), .8 * np.exp(-((q - .22) / .16) ** 2)); gold = mix(gold, BRASS * np.array([.66, .54, .40]), ss(.55, 1, q))
        shade(p, e - b, .5, .006, ~on); p.c = np.where(on[..., None], gold, p.c); p.h = np.where(on, 3.5, 0)
    for x in studs: stud(p, x, p.hh / 2, r)
    for x in gems: diamond(p, x, p.hh / 2, *gem)
    return p
W = L.PATCHES['strap_green'][0]; strap('strap_green', EMERALD, .017, (.155, W - .155), (W / 2,), .029, (.050, .044)).save()
W = L.PATCHES['strap_slate'][0]; strap('strap_slate', SLATE, None, (), (W * .15, W * .5, W * .85), gem=(.036, .036)).save()
W = L.PATCHES['strap_iron'][0]; strap('strap_iron', hx('#20232C'), None, (.21, .72, W - .72, W - .21), (), .027).save()
strap('hinge', hx('#2F5080'), None, (.150, .315), (), .023).save()
W = L.PATCHES['lintel'][0]; strap('lintel', SLATE, None, (.235, W - .235), (W / 2,), .031, (.056, .056)).save()
def post(name, base, studs):                        # lies on its side: u runs up the post
    p = Pic(name); H, W = p.shape; f = p.X / p.w; e = np.minimum(p.Z, p.hh - p.Z)
    p.c = np.broadcast_to(base * 1.10, p.c.shape) * (1 + .07 * noise(H, W, 3, 10))[..., None]
    p.c = mix(p.c, base * .62, .55 * (1 - ss(0, .30, f))); p.c = mix(p.c, np.clip(base * 1.30, 0, 1), .35 * ss(.4, .95, f)); shade(p, p.w - p.X, .45, .04)
    p.c = mix(p.c, np.clip(base * 1.45 + .02, 0, 1), .45 * np.exp(-((p.Z - p.hh + .010) / .008) ** 2)); p.c = mix(p.c, base * .62, .40 * np.exp(-(p.Z / .020) ** 2))
    if name == 'skull_post':
        for q in (.030, p.hh - .030): p.c = mix(p.c, base * .55, .75 * np.exp(-((p.Z - q) / .0030) ** 2)); p.c = mix(p.c, np.clip(base * 1.45, 0, 1), .5 * np.exp(-((p.Z - q - .006) / .0035) ** 2))
    for x in studs: stud(p, x, p.hh / 2, .029 if name == 'post' else .026)
    return p
post('post', SLATE, (1.02,)).save(); post('skull_post', CHESTNUT, (.27, 1.55)).save()
p = strap('foot', SLATE * 1.12, None, (.10,), (), .026); p.save()

# horseshoe
p = Pic('horseshoe', (-.23, -.225)); X, Z = p.X, p.Z; r = np.hypot(X, Z); mid = sum(L.SHOE_R) / 2
arm = shoe(X, np.minimum(Z, .19)); e = np.clip((L.SHOE_R[0] - L.SHOE_R[1]) / 2 - arm, 0, None)
p.c = mix(np.broadcast_to(BRASS * 1.0, p.c.shape), BRASS * np.array([.80, .68, .52]), ss(.10, -.20, Z)); p.c = mix(p.c, hx('#FFE9A0'), .8 * np.exp(-((e - .008) / .005) ** 2) * ss(-.25, .1, Z)); p.c = mix(p.c, BRASS * np.array([.62, .5, .36]), .6 * (1 - ss(0, .006, e)))
groove = np.exp(-(arm / .012) ** 2) * (Z < .19); p.c = mix(p.c, BRASS * np.array([.74, .60, .42]), .55 * groove); p.h = -groove * 1.2
for a in (200, 235, 270, 305, 340): stud(p, mid * np.cos(np.radians(a)), mid * np.sin(np.radians(a)), .0135)
for sx in (-1, 1): stud(p, sx * mid * .94, .105, .0135)
p.save()

# the coin's faces: the Revive Coin's own pictures
for n in ('coin_clover', 'coin_skull'):
    p = Pic(n); i = Image.open(os.path.join(REPO, 'Assets/Prefabs/Items/Revive_Coin', n + '.png')).convert('RGBA').crop((6, 6, 506, 506)).resize(p.shape[::-1], Image.LANCZOS)
    a = np.asarray(i, float) / 255; c = a[..., :3]; p.c = np.where(a[..., 3:] > .5, np.clip(c * 1.06, 0, 1), hx('#B07A22')); lum = c.mean(2); p.h = np.asarray(Image.fromarray((lum * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(4)), float) / 255 * 1.6; p.save()

def lock(name, old):
    p = Pic(name, (-.11, -.10)); X, Z = p.X, p.Z; base = BRASS if not old else hx('#CF9034'); H, W = p.shape
    p.c = mix(np.broadcast_to(base * 1.02, p.c.shape), base * np.array([.72, .60, .44]), .8 * (1 - ss(-.09, .02, Z))); p.c = mix(p.c, hx('#FFE48E') if not old else hx('#EDB65A'), .5 * ss(.02, .095, Z))
    e = np.minimum(.105 - np.abs(X), .095 - np.abs(Z)); p.c = mix(p.c, hx('#FFEFB4') if not old else hx('#F0C272'), .7 * np.exp(-((e - .010) / .005) ** 2) * ss(-.05, .08, Z)); p.c = mix(p.c, base * np.array([.62, .48, .34]), .55 * np.exp(-((e - .016) / .004) ** 2))
    if old:
        q = noise(H, W, 5, 6); p.c = p.c * (1 + .10 * q)[..., None]
        for x, z in ((-.082, .072), (.082, .072), (-.082, -.072), (.082, -.072)): stud(p, x, z, .0085)
    k = np.minimum(np.hypot(X, Z - .018) - .027, np.maximum(np.abs(X) - (.011 + (.018 - Z).clip(0) * .11), np.maximum(Z - .018, -.062 - Z)))
    p.c = mix(p.c, hx('#FFE9A0'), .75 * np.exp(-((k - .004) / .003) ** 2) * ss(.02, -.05, Z)); p.c = mix(p.c, base * .55, .7 * np.exp(-((k - .003) / .003) ** 2) * ss(-.05, .03, Z)); p.c = mix(p.c, hx('#24140C'), 1 - ss(-p.px, p.px * .6, k)); p.h = -3. * (1 - ss(-.004, .001, k)); p.save()
lock('lock', False); lock('lock_old', True)

# the royal shield
p = Pic('shield', (-.21, -.235)); X, Z = p.X, p.Z; H, W = p.shape
def shield_half(z): return np.where(z > -.02, .195, .195 * np.sqrt(np.clip(1 - (np.clip(-.02 - z, 0, None) / .212) ** 1.75, 0, 1)))
e = np.minimum((shield_half(Z) - np.abs(X)) * (1 - .30 * ss(0, -.16, Z)), .222 - Z)
p.c = mix(np.broadcast_to(BRASS * .93, p.c.shape), BRASS * np.array([.72, .58, .42]), .8 * ss(.05, -.22, Z)); p.c = mix(p.c, hx('#FFD975'), .5 * ss(0, .22, Z))
rim = 1 - ss(.026, .030, e); p.c = mix(p.c, np.clip(BRASS * 1.06, 0, 1), rim); p.c = mix(p.c, hx('#FFEFB4'), .8 * np.exp(-((e - .013) / .006) ** 2)); p.c = mix(p.c, BRASS * np.array([.56, .43, .30]), .8 * np.exp(-((e - .034) / .005) ** 2)); p.h = rim * 4
def leaflet(p, bx, bz, a, ln, wd):
    a = np.radians(a); x = (p.X - bx) * np.cos(a) - (p.Z - bz) * np.sin(a); z = (p.X - bx) * np.sin(a) + (p.Z - bz) * np.cos(a); t = np.clip(z / ln, 0, 1)
    d = np.abs(x) - wd * np.sin(np.pi * t ** .8) ** .9; d = np.where((z < 0) | (z > ln), np.hypot(x, np.where(z < 0, z, z - ln)), d); return d, x
for bx, bz, a, ln, wd in ((0, -.02, 0, .150, .034), (-.006, -.055, -52, .118, .028), (.006, -.055, 52, .118, .028), (-.004, -.100, -62, .085, .021), (.004, -.100, 62, .085, .021)):
    d, x = leaflet(p, bx, bz, a, ln, wd); on = 1 - ss(-p.px, p.px, d); shade(p, d, .45, .007, d > 0)
    p.c = mix(p.c, np.where((x < 0)[..., None], hx('#FFDF86'), hx('#DDA23C')), on); p.h = np.maximum(p.h, on * (4.5 - np.abs(x) * 60))
d = seg_d(X, Z, (0, -.165), (0, .02), .006); on = 1 - ss(-p.px, p.px, d); p.c = mix(p.c, hx('#E9B650'), on); p.h = np.maximum(p.h, on * 4); p.save()

# the W/C sign
p = Pic('sign'); H, W = p.shape; f = p.Z / p.hh; g = noise(H, W, 14, 4)
p.c = mix(np.broadcast_to(hx('#F6E2B4'), p.c.shape), hx('#D9B87C'), .8 * (1 - ss(0, .55, f))) * (1 + .06 * g)[..., None]; e = np.minimum(np.minimum(p.X, p.w - p.X), np.minimum(p.Z, p.hh - p.Z))
p.c = mix(p.c, IVORY, .8 * np.exp(-((e - .007) / .004) ** 2) * (f > .3)); p.c = mix(p.c, hx('#9C7440'), .5 * (1 - ss(0, .004, e)))
font = ImageFont.truetype(os.path.join(REPO, 'Assets/Fonts/lemon_milk/LEMONMILK-Bold.otf'), int(H * .74)); im = Image.new('L', (W, H), 0); dr = ImageDraw.Draw(im); b = dr.textbbox((0, 0), 'W/C', font=font)
dr.text(((W - b[2] - b[0]) / 2, (H - b[3] - b[1]) / 2), 'W/C', font=font, fill=255); m = np.asarray(im, float) / 255; sh = np.roll(np.asarray(im.filter(ImageFilter.GaussianBlur(5)), float) / 255, 5, 0)
p.c = p.c * (1 - .30 * sh * (1 - m))[..., None]; p.c = mix(p.c, mix(np.broadcast_to(hx('#123F2C'), p.c.shape), hx('#1D6145'), ss(.3, .8, f)), m); p.h = -m * 1.2
for x in (.036, p.w - .036): stud(p, x, p.hh / 2, .017)
for x, z0, l in ((0, .125, .050), (p.w, .045, .042)): d = seg_d(p.X, p.Z, (x, z0), (x + (l if x == 0 else -l), z0 + .006), .0012); p.c = mix(p.c, hx('#7A5426'), 1 - ss(0, .0016, d))
p.save()
p = Pic('paper'); f = p.Z / p.hh; p.c = mix(np.broadcast_to(hx('#FBF1DC'), p.c.shape), hx('#D8C4A0'), .7 * np.exp(-((f - 1) / .16) ** 2) + .25 * (1 - ss(0, .5, f)))
for q in (.36, .70): p.c = mix(p.c, hx('#CDB68E'), .55 * np.exp(-((f - q) / .008) ** 2))
p.save()
p = Pic('stud', (-.03, -.03)).fill(BRASS * .7); lit = np.clip(1 - np.hypot(p.X + .008, p.Z - .010) / .038, 0, 1); p.c = mix(p.c, BRASS * 1.03, ss(0, .5, lit)); p.c = mix(p.c, hx('#FFEBAC'), .85 * ss(.6, .95, lit)); p.save()
p = Pic('gem', (-.045, -.045)).fill(SLATE); diamond(p, 0, 0, .045, .045); p.save()

# ---------------------------------------------------------------- the small strips: v 0 (bottom) to 1 (top)
def strip(name, stops, glow=None):
    p = Pic(name); f = p.Z / p.hh; ks = [k for k, _ in stops]; p.c = np.dstack([np.interp(f, ks, [c[i] for _, c in stops]) for i in range(3)])
    if glow is not None: p.g[:] = glow
    p.save()
def up(c, k): return np.clip(np.asarray(c) * k, 0, 1)
for n, base, edge, side, gap in (('honey', WOODS['lucky'][0], hx('#F3B667'), hx('#B06C30'), hx('#4A2611')), ('chestnut', WOODS['forgotten'][0], hx('#CC7C4B'), hx('#6C3220'), hx('#2C110B')),
                                 ('walnut', WOODS['royal'][0], hx('#A2623D'), hx('#4C2616'), hx('#1E0D07')), ('cherry', CHERRY, hx('#BE4148'), hx('#561219'), hx('#1F0508')), ('plain', CARAMEL, hx('#EDAE60'), hx('#96592A'), hx('#3E200E'))):
    strip(n + '_edge', ((0, up(edge, .82)), (.6, edge), (1, up(edge, 1.10)))); strip(n + '_side', ((0, up(side, .75)), (1, side))); strip(n + '_gap', ((0, gap), (1, gap)))
strip('pale', ((0, hx('#E0A95E')), (.45, hx('#F6D08A')), (1, hx('#FFE9B4')))); strip('crack', ((0, hx('#1C0C07')), (1, hx('#1C0C07'))))
def metal(n, c): strip(n + '_edge', ((0, up(c, .75)), (.5, up(c, 1.25)), (1, up(c, 1.9)))); strip(n + '_side', ((0, up(c, .55)), (1, up(c, 1.0))))
metal('slate', SLATE); metal('iron', hx('#20232C')); metal('blue', hx('#2F5080'))
strip('gold_edge', ((0, BRASS * .78), (.5, BRASS), (1, hx('#FFE9A0')))); strip('gold_side', ((0, BRASS * np.array([.55, .42, .30])), (1, BRASS * np.array([.86, .74, .60])))); strip('gold_face', ((0, BRASS * np.array([.80, .68, .52])), (1, hx('#FFD873'))))
tube = lambda n, dark, mid, lit: strip(n, ((0, dark), (.25, up(mid, .8)), (.5, mid), (.72, lit), (.86, up(lit, 1.12)), (1, lit)))
tube('tube_steel', hx('#33353C'), hx('#70747E'), hx('#B4B8C2')); tube('tube_rust', hx('#38190F'), hx('#7C4326'), hx('#B87043')); tube('tube_gold', BRASS * np.array([.55, .42, .28]), BRASS, hx('#FFE9A0')); tube('tube_old', hx('#6B4418'), hx('#C48A33'), hx('#EDC06A')); tube('tube_slate', hx('#141A27'), hx('#364763'), hx('#6C82A6'))
strip('knuckle', ((0, hx('#1C3354')), (.30, hx('#345A8C')), (.46, hx('#1C3354')), (.54, hx('#1C3354')), (.70, hx('#4C78B0')), (1, hx('#2B4C78'))))
strip('leaf_a', ((0, hx('#D95F16')), (1, hx('#F58A34')))); strip('leaf_b', ((0, hx('#B9480E')), (1, hx('#DD6A1C')))); strip('leaf_edge', ((0, hx('#7F2F0A')), (1, hx('#FFAF5E'))))
strip('moon', ((0, hx('#3A1D0B')), (1, hx('#5A300F')))); strip('moon_lip', ((0, hx('#8A5120')), (1, hx('#F6C074'))))
strip('ivory', ((0, hx('#F2DBA4')), (1, IVORY)), AMBER * np.array([1, .80, .50]) * .16); strip('ivory_side', ((0, hx('#8D7748')), (1, hx('#D9C08A')))); strip('carved', ((0, hx('#5A2E0F')), (1, hx('#43200B'))), AMBER * np.array([1, .62, .35]) * .10)
strip('paper_roll', ((0, hx('#BFA882')), (.4, hx('#F3E6CB')), (.75, hx('#FFF8E8')), (1, hx('#E6D5B4')))); strip('paper_side', ((0, hx('#D8C4A0')), (1, hx('#F3E6CB'))))
strip('plum', ((0, hx('#6E4A8E')), (1, hx('#B98BD6')))); strip('coin_rim', ((0, hx('#9A6A1C')), (.5, hx('#E9AE3E')), (1, hx('#FFE39A')))); strip('dust', ((0, hx('#6B5A4A')), (1, hx('#8A7763'))))
strip('amber', ((0, hx('#FF9A2C')), (.5, hx('#FFC35A')), (1, hx('#FF9A2C'))), hx('#FF9A22')); strip('violet', ((0, hx('#A64BF2')), (.5, hx('#D79BFF')), (1, hx('#A64BF2'))), hx('#8E30F0')); strip('violet_edge', ((0, hx('#2A0616')), (1, hx('#4A0D28'))), hx('#8639D6') * .10)

# ---------------------------------------------------------------- write them
os.makedirs(OUT, exist_ok=True)
free = ~HAVE; ATLAS[free] = hx('#6A3B20')
Image.fromarray((ATLAS * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, 'Castle_Door.png'))
Image.fromarray((GLOW * 255 + .5).astype(np.uint8)).resize((1024, 1024), Image.BOX).save(os.path.join(OUT, 'Castle_Door_Glow.png'))
gy, gx = np.gradient(RELIEF); n = np.dstack([-gx, gy, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
Image.fromarray(((n * .5 + .5) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, 'Castle_Door_Normal.png'))
print('painted', len(L.RECT), 'pictures')

"""Castle barrels: paints the one 1024 atlas (oak + cursed), its normal map and the cursed glow.
uv run --python 3.12 --with numpy --with pillow python paint.py
Atlas (pixels from the top, 1024 x 1024). u = angle, 180 degrees wide, the front (the diamond) in the middle:
  0-512    staves, top of the barrel to its foot (4 staves; the back repeats them)
  512-640  hoop with the diamond (upper hoop, front half)      640-768  hoop with two rivets (all other halves)
  768-1024 lids: 0-256 honey (top), 256-512 cocoa (foot)       512-1024 strips: lips, stave edges and insides, lid edges
  256-290 x 768-802 (a free corner): the dark inside of an open barrel, its mouth above, its depth below"""
import os, numpy as np
from PIL import Image
N = 1024; HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'Textures')
S = 2; M = N * S                                    # painted twice as big, then halved
def hx(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
HONEY, CARAMEL, COCOA = hx('#E9A353'), hx('#B96328'), hx('#60351F')
SLATE, BRASS, CHERRY, ORANGE, CORE = hx('#29384F'), hx('#F4BF52'), hx('#801E25'), hx('#FF741A'), hx('#FFD35B')
rng = np.random.default_rng(429)
yy, xx = np.mgrid[0:M, 0:M].astype(float); yy = (yy + .5) / S; xx = (xx + .5) / S     # in atlas pixels
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): return a + (b - a) * t[..., None]
def smooth_noise(ny, nx, wrap=True):
    g = rng.random((ny, nx)); g = np.concatenate([g, g[:, :1] if wrap else g[:, -1:]], 1); g = np.concatenate([g, g[-1:]], 0)
    v = np.linspace(0, ny, M, endpoint=False); u = np.linspace(0, nx, M, endpoint=False)
    vi, ui = v.astype(int), u.astype(int); vf = (v - vi)[:, None]; uf = (u - ui)[None, :]; vf = vf * vf * (3 - 2 * vf); uf = uf * uf * (3 - 2 * uf)
    return (g[vi][:, ui] * (1 - uf) + g[vi][:, ui + 1] * uf) * (1 - vf) + (g[vi + 1][:, ui] * (1 - uf) + g[vi + 1][:, ui + 1] * uf) * vf
grain = (smooth_noise(6, 256) - .5) * .6 + (smooth_noise(10, 96) - .5) * .6 + (smooth_noise(5, 24) - .5) * .5     # long soft streaks up the staves
soft = (smooth_noise(7, 9) - .5)
TOP, H, HOOPS = .732, .732, ((.557, .660), (.073, .175))
def zy(z): return 4 + (TOP - z) / H * 504           # height to atlas y

def staves(base, seam, foot, top):
    """One look of the staves: base wood, the light bevels at the seams, darker towards the foot."""
    y = yy; k = np.floor((xx / 256 + .5)) % 4; lx = (xx + 128) % 256         # inside its stave, 0-256
    tone = np.choose(k.astype(int), [1.00, .94, 1.05, .97])
    c = np.broadcast_to(base, (M, M, 3)) * tone[..., None]
    f = np.clip((y - 4) / 504, 0, 1)
    c = mix(c, top, .20 * (1 - ss(0, .55, f)))
    c = mix(c, foot, .42 * ss(.55, 1, f))
    c = c * (1 + .10 * grain + .05 * soft)[..., None]
    side = np.minimum(lx, 256 - lx)                                           # distance to the seam
    c = c * (1 - .16 * np.exp(-((side - 15) / 4.0) ** 2))[..., None]           # the bevel's soft inner shade
    lit = mix(np.broadcast_to(seam, (M, M, 3)), foot, .55 * ss(.6, 1.05, f))
    c = mix(c, lit, (1 - ss(9.5, 12, side)) * .92)
    c = mix(c, c * .66, 1 - ss(.6, 2.2, side))                                 # the thin dark joint
    for a, b in HOOPS:                                                        # shade beside a hoop, duller wood under it
        ya, yb = zy(b), zy(a); d = np.where(y < ya, ya - y, np.where(y > yb, y - yb, 0))
        below = y > yb
        c = c * (1 - np.where(below, .46, .28) * np.exp(-d / np.where(below, 13, 8)))[..., None]
    rim = ss(4, 9, y); c = mix(np.broadcast_to(mix(np.broadcast_to(seam, (M, M, 3)), np.ones(3), np.full((M, M), .06)), (M, M, 3)), c, rim)
    return c

def rivet(c, h, cx, cy, r):
    dx = (xx - cx + N / 2) % N - N / 2; dy = yy - cy; d = np.hypot(dx, dy)
    c = c * (1 - .5 * np.exp(-np.clip(np.hypot(dx, dy - 2.5) - r, 0, None) / 4) * (d > r - 1))[..., None]
    inside = 1 - ss(r - .9, r + .6, d)
    lx = np.clip(1 - np.hypot(dx + r * .28, dy + r * .34) / (r * 1.25), 0, 1)
    b = mix(np.broadcast_to(BRASS * .62, (M, M, 3)), BRASS * 1.04, ss(0, .55, lx)); b = mix(b, hx('#FFE9A8'), .8 * ss(.62, .95, lx))
    dome = np.sqrt(np.clip(1 - (d / r) ** 2, 0, 1))
    return mix(c, np.clip(b, 0, 1), inside), np.maximum(h, dome * r * .55 * inside)

def diamond(c, h, cx, cy, rx, ry):
    dx, dy = xx - cx, yy - cy; m = np.abs(dx) / rx + np.abs(dy) / ry
    c = c * (1 - .5 * np.exp(-np.clip((np.abs(dx) / rx + np.abs(dy - 3) / ry - 1) * ry * .7, 0, None) / 4.5) * (m > .97))[..., None]
    inside = 1 - ss(.97, 1.03, m)
    left, up = dx < 0, dy < 0
    tone = np.select([left & up, ~left & up, left & ~up], [1.10, .97, .84], .68)
    b = np.clip(BRASS[None, None] * tone[..., None], 0, 1)
    edge = np.exp(-(np.minimum(np.abs(dx), np.abs(dy)) / 1.6) ** 2) * (m < .9); b = mix(b, hx('#FFE39A'), .45 * edge)
    b = mix(b, BRASS * .55, ss(.86, .97, m) * (~up) * .55); b = mix(b, hx('#FFEFB8'), ss(.86, .95, m) * (up & left) * .5)
    return mix(c, b, inside), np.maximum(h, (1 - m).clip(0) * ry * .42)

def hoop(c, h, y0, gem):
    """Rows of one hoop strip: 0-12 its top, 12-20 the upper bevel, 20-108 the face, 108-124 its underside."""
    y = yy - y0; on = (y >= 0) & (y < 128)
    s = np.broadcast_to(SLATE * 1.16, (M, M, 3)) * (1 + .05 * soft + .03 * (grain * .5))[..., None]
    s = mix(s, SLATE * 1.75, (1 - ss(11, 24, y)) * .62)                        # light along the upper edge
    s = mix(s, SLATE * .74, ss(74, 108, y) * .75)
    s = mix(s, SLATE * .55, ss(107, 112, y) * .8)
    hh = np.zeros((M, M)); mid = y0 + 64.
    if gem: s, hh = diamond(s, hh, 512, mid, 45, 37)
    for a in (-34, 34): s, hh = rivet(s, hh, 512 + a / 180 * N, mid, 23)
    return np.where(on[..., None], s, c), np.where(on, hh, h)

def lid(c, h, x0, wood, dark):
    dx, dy = xx - x0 - 128, yy - 896; r = np.hypot(dx, dy); on = (xx >= x0) & (xx < x0 + 256) & (yy >= 768)
    b = np.floor((dy + 128) / 64); tone = np.select([b == 0, b == 1, b == 2], [.96, 1.03, .98], 1.0)
    s = np.broadcast_to(wood, (M, M, 3)) * (tone * (1 + .09 * grain.T * 1.2))[..., None]
    g = np.abs((dy + 160) % 64 - 32); line = np.exp(-(g / 2.0) ** 2)
    s = mix(s, dark, line * .85); s = mix(s, np.minimum(wood * 1.18, 1), np.exp(-(((dy + 160) % 64 - 32 - 4.5) / 1.8) ** 2) * .5)
    s = s * (1 - .34 * ss(92, 124, r) - .06 * ss(20, 100, r))[..., None]
    return np.where(on[..., None], np.clip(s, 0, 1), c), np.where(on, -line * 2.2, h)

def strips(c, base, lip_foot):
    """512-1024 x 768-1024: 0 honey lip, 1 foot lip, 2 stave edge, 3 stave inside, 4 lid edges/undersides, 5 hoop inside."""
    y = yy - 768; on = (xx >= 512) & (y >= 0); row = np.floor(y / 42).clip(0, 5); ly = y - row * 42
    lx = (xx - 512) % 256; side = np.minimum(np.abs(lx - 128), 999)             # a joint in the middle of every 256
    def lip(w): 
        s = np.broadcast_to(w, (M, M, 3)) * (1 + .07 * grain)[..., None]
        s = mix(s, np.minimum(w * 1.16, 1), np.exp(-((ly - 5) / 4) ** 2) * .7); s = s * (1 - .30 * ss(26, 42, ly))[..., None]
        return mix(s, w * .5, np.exp(-(side / 1.7) ** 2) * .8)
    looks = [lip(HONEY), lip(lip_foot), np.broadcast_to(mix(np.broadcast_to(base, (M, M, 3)), HONEY, np.full((M, M), .45)), (M, M, 3)) * (1 + .1 * grain)[..., None],
             np.broadcast_to(base * .62, (M, M, 3)) * (1 + .14 * grain)[..., None], np.broadcast_to(HONEY * .82, (M, M, 3)) * (1 + .08 * grain)[..., None],
             np.broadcast_to(SLATE * .7, (M, M, 3))]
    for i, l in enumerate(looks): c = np.where((on & (row == i))[..., None], l, c)
    return c

def well(c, mouth, deep):
    on = (xx >= 256) & (xx < 290) & (yy >= 768) & (yy < 802); t = ss(771, 795, yy)
    return np.where(on[..., None], mix(np.broadcast_to(mouth, (M, M, 3)), deep, t), c)

def fissures():
    """Where the curse shows: the distance to the cracks (in pixels), thinner towards their ends."""
    w = lambda *p: np.array(p, float)
    lines = [([w(338, 384), w(352, 336), w(420, 268), w(440, 208), w(428, 158), w(434, 128)], 1.0, .5), ([w(440, 208), w(505, 180), w(528, 126)], .85, .4),
             ([w(352, 336), w(322, 318)], .45, .2), ([w(420, 268), w(470, 258)], .5, .15),
             ([w(668, 384), w(690, 330), w(762, 262), w(752, 196)], 1.0, .35), ([w(762, 262), w(820, 254)], .6, .2), ([w(690, 330), w(716, 342)], .45, .15),
             ([w(944, 384), w(928, 340), w(960, 296)], .7, .2), ([w(130, 128), w(142, 172), w(116, 214)], .7, .2)]
    best = np.full((M, M), 99.)
    for pts, a, b in lines:
        n = len(pts) - 1
        for i in range(n):
            p, q = pts[i], pts[i + 1]; d = q - p; L = d @ d
            t = np.clip(((xx - p[0]) * d[0] + (yy - p[1]) * d[1]) / L, 0, 1)
            dist = np.hypot(xx - p[0] - t * d[0], yy - p[1] - t * d[1]); width = a + (b - a) * (i + t) / n
            best = np.minimum(best, dist / np.maximum(width, .1))
    return best

def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).resize((N, N), Image.LANCZOS).save(os.path.join(OUT, name)); print('##', name)

def look(base, seam, foot, top, lip_foot):
    h = np.zeros((M, M)); c = staves(base, seam, foot, top); c = np.where((yy < 512)[..., None], c, SLATE)
    c, h = hoop(c, h, 512, True); c, h = hoop(c, h, 640, False)
    c, h = lid(c, h, 0, HONEY, CARAMEL * .72); c, h = lid(c, h, 256, COCOA * 1.12, COCOA * .5)
    return strips(c, base, lip_foot), h
oak, height = look(CARAMEL, HONEY, COCOA * 1.05, HONEY, CARAMEL * .82); oak = well(oak, COCOA * .55, COCOA * .07); save(oak, 'Castle_Barrel_Oak.png')
cursed, _ = look(CHERRY, hx('#B23A3C'), hx('#3E1013'), hx('#A32B30'), CHERRY * .75); cursed = well(cursed, CHERRY * .5, hx('#140305'))
d = fissures(); rows = (yy < 512)
cursed = np.where(rows[..., None], cursed * (1 - .62 * np.exp(-(np.clip(d - 5, 0, None) / 6) ** 2))[..., None], cursed)
glow = mix(np.zeros((M, M, 3)), hx('#F2520A'), 1 - ss(7.4, 9.8, d)); glow = mix(glow, hx('#FFB02E'), 1 - ss(.6, 3.0, d))
halo = np.exp(-np.clip(d - 8.4, 0, None) / 8) * .30 * (d > 8.4); glow = np.where((d <= 8.6)[..., None], glow, hx('#D8280A') * halo[..., None])
glow *= rows[..., None]; glow = well(glow, hx('#000000'), hx('#4A1004'))      # an ember down in the dark
save(np.where((rows & (d < 9.8))[..., None], mix(cursed, np.clip(glow * 1.05, 0, 1), 1 - ss(8.0, 9.6, d)), cursed), 'Castle_Barrel_Cursed.png')
# (a breath of the wood itself, for the dark rooms: about .15 of it at the material's 1.6)
lin = lambda c: np.clip(c, 0, 1) ** 2.2
save((lin(glow) + .09 * lin(cursed)).clip(0, 1) ** (1 / 2.2), 'Castle_Barrel_Cursed_Glow.png')
# the normal map: brass, lid joints and a breath of grain (the bevels are real geometry)
h = height + np.where(yy < 512, grain * .55, 0) + np.where((yy >= 768) & (xx < 512), grain.T * .4, 0)
gy, gx = np.gradient(h, 1 / S); n = np.dstack([-gx, gy, np.ones((M, M))]); n /= np.linalg.norm(n, axis=2, keepdims=True)
save(n * .5 + .5, 'Castle_Barrel_Normal.png')

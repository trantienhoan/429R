"""The rooftop's new gate after the GPT card (user 2026-12-25: "use the new Gate, when minions show up, just break the metal part"):
New_Gate = the stone gate (two towers, the arch, a clover shield, a lantern on each tower), New_Gate_Metal = the metal part alone.
Blender axes: origin on the floor in the middle of the towers, front (to the rooftop's middle) = +y, up = +z, metres.
The towers swallow the rooftop's own bits beside each opening (the little pillar, the low block, the wall's end): keep them at least
x 1.21-2.66, y -.77-.75. The stone wears the rooftop wall's picture (every stone sits on painted blocks), the rest one small picture."""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector
REPO = 'K:/Repository/429R'; ART = REPO + '/Tools/Art/Reskin'; PNG = ART + '/Textures/New_Gate_Trim.png'; GLOW = ART + '/Textures/New_Gate_Trim_Glow.png'
WALL = REPO + '/Assets/M_Textures/Rooftop_Stone/Rooftop_Stone_Wall.png'; IRON = REPO + '/Assets/M_Textures/Rooftop_Stone/Rooftop_Stone_Gate_Iron.png'
ROWS = {'gold': ('A85A0C', 'F0AA20', 'FFE480'), 'green': ('03402A', '0A6B45', '1FA06A'), 'bronze': ('2E1A12', '6A4224', 'B98042'), 'amber': ('FF8A12', 'FFB02E', 'FFD978')}
KEYS = list(ROWS); W, H = 64, 32
PX = 1932.      # the wall picture's blocks, measured on a 1932 px view of it: rows (top, bottom)
R3, R4, R7, R9 = (337, 810), (820, 1036), (1335, 1565), (1637, 1780); SHAFT = (820, 1565); SPAN = (1047, 1565)
B4 = ((174, 546), (557, 937), (947, 1275), (1286, 1674))      # single stones of row 4: one for every stone of the arch
def pictures():
    out = []
    for name, path, glow in (('New_Gate_Trim', PNG, False), ('New_Gate_Trim_Glow', GLOW, True)):
        a = np.ones((H, W, 4), np.float32)
        for i, k in enumerate(KEYS):
            c = np.array([[int(h[j:j + 2], 16) / 255 for j in (0, 2, 4)] for h in (ROWS[k] if not glow or k != 'amber' else ('FF6A0C', 'FF8E1E', 'FFB040'))]); t = np.linspace(0, 1, W)      # (the glass shines a deeper orange: it reads as amber once it glows)
            g = 1. if not glow else (1. if k == 'amber' else .13)
            a[i * 8:i * 8 + 8, :, :3] = np.stack([np.interp(t, (.05, .5, .95), c[:, j]) for j in range(3)], 1)[None] * g
        im = bpy.data.images.get(name) or bpy.data.images.new(name, W, H); im.pixels.foreach_set(a.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save(); out.append(im)
    return out
class Mesh:
    def __init__(s): s.v = []; s.f = []; s.uv = []; s.m = []
    def pts(s, P): n = len(s.v); s.v += [tuple(map(float, p)) for p in P]; return list(range(n, n + len(P)))
    def face(s, ix, uv, m): s.f.append(tuple(ix)); s.uv.append(uv); s.m.append(m)
    def stone(s, ix, px): s.face(ix, [(x / PX, 1 - y / PX) for x, y in px], 0)                                  # px: places in the wall picture
    def paint(s, ix, k, t): t = t if isinstance(t, (list, tuple)) else [t] * len(ix); s.face(ix, [(min(.97, max(.03, a)), (KEYS.index(k) * 8 + 4) / H) for a in t], 1)
    def iron(s, ix, uv): s.face(ix, uv, 0)
    def done(s, name):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); uv = me.uv_layers.new(name='UVMap')
        for p, q, m in zip(me.polygons, s.uv, s.m):
            p.material_index = m
            for l, c in zip(p.loop_indices, q): uv.data[l].uv = c
        b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4]); b.to_mesh(me); b.free(); return me
def out(s, i0):      # turns the faces made since i0 to look away from their middle (each part is closed or convex)
    for i in range(i0, len(s.f)): s.f[i] = s.f[i][::-1]; s.uv[i] = s.uv[i][::-1]
def rect(cx, cy, hx, hy, c): return [(cx + x, cy + y) for x, y in ((-hx, -hy + c), (-hx + c, -hy), (hx - c, -hy), (hx, -hy + c), (hx, hy - c), (hx - c, hy), (-hx + c, hy), (-hx, hy - c))]      # going round counter-clockwise from above
def block(m, cx, cy, rings, row, u0, scale, top=True, z0=None, z1=None):
    """A stone block: rings = (z, half x, half y, cut corner); its blocks go round the sides, row = the picture's (top, bottom) for z1..z0."""
    P = [m.pts([(x, y, z) for x, y in rect(cx, cy, hx, hy, c)]) for z, hx, hy, c in rings]; z0 = rings[0][0] if z0 is None else z0; z1 = rings[-1][0] if z1 is None else z1
    Q = rect(cx, cy, *rings[0][1:]); L = [0.]
    for i in range(8): L.append(L[-1] + math.dist(Q[i], Q[(i + 1) % 8]))
    V = [min(row[1], row[1] - (r[0] - z0) / (z1 - z0) * (row[1] - row[0])) for r in rings]; U = [u0 + l * scale for l in L]
    for a in range(len(rings) - 1):
        for i in range(8): j = (i + 1) % 8; m.stone((P[a][i], P[a][j], P[a + 1][j], P[a + 1][i]), ((U[i], V[a]), (U[i + 1], V[a]), (U[i + 1], V[a + 1]), (U[i], V[a + 1])))
    if top:
        z, hx, hy, c = rings[-1]; q = rect(0, 0, hx, hy, c); m.stone(P[-1], [(1528 + x * 250, 575 - y * 190) for x, y in q])      # a plain bit of the biggest stone
def tower(m, s):
    cx, cy = s * 1.945, -.01; u = 271 if s > 0 else 910; c = .05
    block(m, cx, cy, ((-.06, .775, .80, c), (.52, .775, .80, c), (.60, .715, .74, c)), R4, 330 if s > 0 else 700, 380, top=False, z0=0)
    block(m, cx, cy, ((.55, .695, .76, c), (2.20, .695, .76, c)), SHAFT, u, 470, top=False, z0=.6)
    block(m, cx, cy, ((2.14, .70, .765, c), (2.22, .80, .865, .06), (2.54, .80, .865, .06), (2.62, .73, .795, .05)), R7, 372 if s > 0 else 1078, 480)
    block(m, cx, cy, ((2.58, .67, .72, c), (2.94, .67, .72, c)), R9, 381, 480, top=False)
    block(m, cx, cy, ((2.90, .69, .74, c), (2.97, .755, .81, .06), (3.55, .755, .81, .06), (3.65, .66, .715, .06)), R4, 760 if s > 0 else 390, 380)
def arch(m):
    R, RO, ZC, YF, YB = 1.215, 1.535, 1.135, .42, -.28; N = 9; X = 1.30; TOP = 2.86; lip = .06
    P = lambda r, a, y: (r * math.cos(a), y, ZC + r * math.sin(a)); A = [math.pi * i / N for i in range(N + 1)]
    for i in range(N):      # the arch's stones: each on one painted stone
        a, b = A[i], A[i + 1]; g = .012; b0, b1 = B4[i % 4]; v0, v1 = R4; y = YF + lip + (.05 if i == N // 2 else 0)
        f = m.pts([P(R, a + g, y), P(RO, a + g, y), P(RO, b - g, y), P(R, b - g, y)]); m.stone(f, ((b0, v1), (b0, v0), (b1, v0), (b1, v1)))
        w = m.pts([P(R, a, YF - .03), P(RO, a, YF - .03), P(RO, b, YF - .03), P(R, b, YF - .03)])
        for p, q in ((0, 1), (1, 2), (2, 3)): m.stone((f[q], f[p], w[p], w[q]), ((b0 + 8, v0 + 8), (b1 - 8, v0 + 8), (b1 - 8, v0 + 30), (b0 + 8, v0 + 30)))
        s = m.pts([P(R, a, YB), P(R, b, YB)]); m.stone((f[0], f[3], s[1], s[0]), ((b0, v1), (b1, v1), (b1, v0), (b0, v0)))      # its underside, all the way back
    for s in (1, -1):       # two stones and a foot under each end
        for k, (z0, z1) in enumerate(((.34, .74), (.74, ZC))):
            q = B4[(k + (s > 0)) % 4]; xi, xo = s * R, s * (R + .3); y = YF + lip
            f = m.pts([(xi, y, z0 + .008), (xo, y, z0 + .008), (xo, y, z1 - .008), (xi, y, z1 - .008)]); m.stone(f if s < 0 else f[::-1], ((q[0], R4[1]), (q[1], R4[1]), (q[1], R4[0]), (q[0], R4[0])) if s < 0 else ((q[0], R4[0]), (q[1], R4[0]), (q[1], R4[1]), (q[0], R4[1])))
            b = m.pts([(xi, YB, z0), (xi, YB, z1)]); ix = (f[0], f[3], b[1], b[0]); m.stone(ix if s < 0 else ix[::-1], ((q[0], R4[1]), (q[0], R4[0]), (q[1], R4[0]), (q[1], R4[1])) if s < 0 else ((q[1], R4[1]), (q[1], R4[0]), (q[0], R4[0]), (q[0], R4[1])))
        block(m, s * (R + .10), (YF + YB) / 2 + .03, ((-.06, .125, .46, .03), (.29, .125, .46, .03), (.36, .10, .43, .03)), R7, 372, 480, z0=0)
    # the wall over the arch, front and back; it starts behind the stones
    xs = sorted({round(1.42 * math.cos(math.pi * i / 10), 4) for i in range(11)} & {x for x in [round(1.42 * math.cos(math.pi * i / 10), 4) for i in range(11)] if abs(x) < X} | {-X, X}); r = 1.42
    def hole(x, rr): return ZC + math.sqrt(max(0, rr * rr - x * x)) if abs(x) < rr else ZC
    uv = lambda x, z: (700 + x * 440, 1565 - (z - 1.1) * 294)
    for y, rr, turn in ((YF, r, 1), (YB, R, 0)):
        X2 = xs if turn else [-X] + [round(-R * math.cos(math.pi * i / N), 4) for i in range(N + 1)] + [X]
        for p, q in zip(X2, X2[1:]):
            z = [hole(p, rr), hole(q, rr)] if turn else [ZC + math.sqrt(max(0, R * R - x * x)) if abs(x) <= R else 0 for x in (p, q)]
            if not turn and (abs(p) > R or abs(q) > R): z = [0, 0]
            f = m.pts([(p, y, z[0]), (q, y, z[1]), (q, y, TOP), (p, y, TOP)]); u = [uv(p, z[0]), uv(q, z[1]), uv(q, TOP), uv(p, TOP)]
            m.stone(f[::-1] if turn else f, u[::-1] if turn else u)
    ym, yh = (YF + YB) / 2, (YF - YB) / 2
    def bar(x0, x1, rings, row, u0, scale):      # a course across the top
        ps = [m.pts([(x0, ym - h, z), (x1, ym - h, z), (x1, ym + h, z), (x0, ym + h, z)]) for z, h in rings]; z0, z1 = rings[0][0], rings[-1][0]; v = [row[1] - (z - z0) / (z1 - z0) * (row[1] - row[0]) for z, _ in rings]; w = (x1 - x0) * scale
        for a in range(len(rings) - 1):
            for i, j in ((0, 1), (2, 3)): m.stone((ps[a][i], ps[a][j], ps[a + 1][j], ps[a + 1][i]), ((u0, v[a]), (u0 + w, v[a]), (u0 + w, v[a + 1]), (u0, v[a + 1])))
        m.stone(ps[-1], [(1528 + x * 200, 575 - y * 300) for x, y in ((x0, -yh), (x1, -yh), (x1, yh), (x0, yh))]); m.stone(ps[0][::-1], [(1528 + x * 200, 575 - y * 60) for x, y in ((x0, -yh), (x1, -yh), (x1, yh), (x0, yh))])
    bar(-X, X, ((2.80, yh + .02), (2.85, yh + .09), (3.08, yh + .09), (3.14, yh + .04)), R9, 14, 480)
    for s in (1, -1): block(m, s * .60, ym, ((3.10, .29, yh + .02, .04), (3.40, .29, yh + .02, .04), (3.47, .24, yh - .03, .04)), R4, B4[1][0] - 40, 560)
def tube(m, rings, k, t, caps=(True, True)):      # rings of points -> a closed painted part
    P = [m.pts(r) for r in rings]; n = len(rings[0])
    for a in range(len(P) - 1):
        for i in range(n): j = (i + 1) % n; q = t[a] if isinstance(t[a], (list, tuple)) else [t[a]] * n; m.paint((P[a][i], P[a][j], P[a + 1][j], P[a + 1][i]), k, q[i])
    if caps[0]: m.paint(P[0][::-1], k, .25)
    if caps[1]: m.paint(P[-1], k, .8)
def lantern(m, cx, yw, z, big=1.15):      # yw = the tower's face; front +y
    M0 = len(m.v); y = yw + .22; sq = lambda h, zz: [(cx - h, y - h, z + zz), (cx + h, y - h, z + zz), (cx + h, y + h, z + zz), (cx - h, y + h, z + zz)]      # sides: back, right, front, left
    sh = lambda a: [a - .15, a - .12, a, a + .12]
    tube(m, [sq(.115, -.27), sq(.165, .13)], 'amber', [[.4, .45, .62, .55]], (False, False))
    for i, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):      # the four posts
        b0, b1 = .115, .165; w = .024; o = lambda h, zz: [(cx + sx * h + dx, y + sy * h + dy, z + zz) for dx, dy in ((-w, -w), (w, -w), (w, w), (-w, w))]
        tube(m, [o(b0, -.27), o(b1, .13)], 'bronze', [sh(.55)], (False, False))
    tube(m, [sq(.05, -.38), sq(.15, -.31), sq(.15, -.26)], 'bronze', [sh(.30), sh(.55)])
    tube(m, [sq(.20, .115), sq(.215, .165), sq(.09, .30), sq(.05, .34)], 'bronze', [sh(.45), sh(.72), sh(.60)], (True, True))
    c = [[(cx + r * math.cos(math.pi * i / 3), y + r * math.sin(math.pi * i / 3), z + zz) for i in range(6)] for r, zz in ((.045, .33), (.075, .385), (.045, .44))]; tube(m, c, 'gold', [.45, .75], (False, True))
    arm = lambda yy, h, zz: [(cx - h, yy, z + zz - h), (cx + h, yy, z + zz - h), (cx + h, yy, z + zz + h), (cx - h, yy, z + zz + h)]
    for zz in (.235, -.285): tube(m, [arm(y - .04, .035, zz)[::-1], arm(yw - .02, .035, zz)[::-1]], 'bronze', [[.6, .4, .3, .4]], (False, False))
    tube(m, [[(p[0], yw + .03, p[2]) for p in ((cx - .07, 0, z - .36), (cx + .07, 0, z - .36), (cx + .07, 0, z + .31), (cx - .07, 0, z + .31))][::-1], [(p[0], yw - .02, p[2]) for p in ((cx - .07, 0, z - .36), (cx + .07, 0, z - .36), (cx + .07, 0, z + .31), (cx - .07, 0, z + .31))][::-1]], 'bronze', [.4], (True, False))
    for i in range(M0, len(m.v)): a = m.v[i]; m.v[i] = (cx + (a[0] - cx) * big, yw + (a[1] - yw) * big, z + (a[2] - z) * big)
def shield(m, yw, z, big=1.22):
    """yw = the stone it hangs on. The outline goes round clockwise from the front (seen from +y, x to the left)."""
    half = [(0, .455), (.17, .425), (.30, .455), (.385, .385), (.385, .10), (.345, -.10), (.22, -.31), (0, -.47)]; ring = [(x, zz) for x, zz in half] + [(-x, zz) for x, zz in half[-2:0:-1]]
    P = lambda k, y, d=0: m.pts([(x * k * big, yw + y, z + zz * k * big + d) for x, zz in ring]); n = len(ring)
    lit = [max(.12, min(.95, .5 + .42 * (ring[i][1] + ring[(i + 1) % n][1]) * 1.0)) for i in range(n)]
    S = [(P(1.0, -.04), P(1.0, .06), 'gold', [.30] * n), None]; A = P(1.0, .06); B = P(.93, .095); C = P(.82, .095); D = P(.78, .06)
    def band(a, b, k, t):
        for i in range(n): j = (i + 1) % n; m.paint((a[i], a[j], b[j], b[i]), k, t[i])
    band(S[0][0], S[0][1], 'gold', [.22] * n); band(A, B, 'gold', [.35 + .5 * q for q in lit]); band(B, C, 'gold', [.80] * n); band(C, D, 'gold', [.20] * n)
    g = P(.78, .06); mid = m.pts([(0, yw + .085, z + .02)])[0]
    for i in range(n): j = (i + 1) % n; q = lambda w: .52 + .55 * ring[w][1]; m.paint((g[i], g[j], mid), 'green', [q(i), q(j), .55])
    # the clover: three heart leaves and a stem, raised and faceted
    y0, y1 = yw + .07, yw + .125; cb = big * 1.28; leaf = [(0, .015), (.075, .075), (.098, .135), (.075, .185), (.035, .188), (0, .155), (-.035, .188), (-.075, .185), (-.098, .135), (-.075, .075)]
    for a in (0, 2.02, -2.02):
        c, s = math.cos(a), math.sin(a); T = lambda q, y: [((x * c - v * s) * cb, y, z + (.035 + x * s + v * c) * cb) for x, v in q]
        lo, hi = m.pts(T(leaf, y0)), m.pts(T([(x * .80, .02 + (v - .02) * .86 + .012) for x, v in leaf], y1)); h = m.pts(T([(0, .115)], y1 + .012))[0]; k = len(leaf)
        for i in range(k): j = (i + 1) % k; m.paint((lo[j], lo[i], hi[i], hi[j]), 'gold', .40 + .25 * math.cos(a + i)); m.paint((hi[j], hi[i], h), 'gold', [.80, .80, .62])
    st = [(-.012, .02), (.016, .02), (.030, -.10), (.062, -.185), (.026, -.205), (-.006, -.11)]; lo, hi = m.pts([(x * cb, y0, z + (.035 + v) * cb) for x, v in st]), m.pts([((x * .9 + .003) * cb, y1 - .012, z + (.035 + v) * cb) for x, v in st])
    for i in range(6): j = (i + 1) % 6; m.paint((lo[i], lo[j], hi[j], hi[i]), 'gold', .4)
    m.paint(hi, 'gold', .7)
def gate():
    m = Mesh(); tower(m, 1); tower(m, -1); arch(m)
    for s in (1, -1): lantern(m, s * 1.945, .75, 1.60)
    shield(m, .53, 2.88); return m.done('New_Gate')
def metal():
    m = Mesh(); T = .055; Z = lambda z, a=.0: (min(.95, max(.05, .5 + a)), min(.95, max(.05, .25 + z / 4.8)))
    def bar(P0, P1, w, t, y=0., a=0.):      # a flat bar from P0 to P1 (x, z), w = half its width, t = half its thickness
        d = Vector((P1[0] - P0[0], P1[1] - P0[1])).normalized(); n = Vector((-d.y, d.x)); r = []
        for p in (P0, P1): r.append(m.pts([(p[0] + n.x * sx * w, y + sy * t, p[1] + n.y * sx * w) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]))
        for i in range(4): j = (i + 1) % 4; q = (-.12, .10, .22, -.10)[i] + a; m.iron((r[0][i], r[0][j], r[1][j], r[1][i]), [Z(P0[1], q), Z(P0[1], q), Z(P1[1], q), Z(P1[1], q)])
        m.iron(r[0][::-1], [Z(P0[1], a)] * 4); m.iron(r[1], [Z(P1[1], a)] * 4); return r
    R, r, ZC, N = 1.19, 1.05, 1.135, 10; pr = [(R, -.0), *[(R * math.cos(math.pi * i / N), ZC + R * math.sin(math.pi * i / N)) for i in range(N + 1)], (-R, -.0)]; pi = [(r, -.0), *[(r * math.cos(math.pi * i / N), ZC + r * math.sin(math.pi * i / N)) for i in range(N + 1)], (-r, -.0)]; K = len(pr)
    V = [m.pts([(o[0], -.07, o[1]), (o[0], .07, o[1]), (q[0], .07, q[1]), (q[0], -.07, q[1])]) for o, q in zip(pr, pi)]
    for a in range(K - 1):
        for i in range(4): j = (i + 1) % 4; q = (.12, .24, -.18, -.1)[i]; m.iron((V[a][j], V[a][i], V[a + 1][i], V[a + 1][j]), [Z(pr[a][1], q), Z(pr[a][1], q), Z(pr[a + 1][1], q), Z(pr[a + 1][1], q)])
    m.iron(V[0], [Z(0)] * 4); m.iron(V[-1][::-1], [Z(0)] * 4)
    X = (-.72, -.36, 0, .36, .72); ZH = (.50, 1.06, 1.62)
    for x in X:
        top = ZC + math.sqrt(1.12 ** 2 - x * x); e = bar((x, .24), (x, top), .058, .032, 0); tip = m.pts([(x, 0, .03)])[0]; w = m.pts([(x - .085, -.036, .25), (x + .085, -.036, .25), (x + .085, .036, .25), (x - .085, .036, .25)])
        for i in range(4): m.iron((w[(i + 1) % 4], w[i], tip), [Z(.3, .2 - .12 * i), Z(.3, .2 - .12 * i), Z(0, -.1)])
        m.iron(w, [Z(.3, .2)] * 4)
    for z in ZH: w = 1.12 if z < ZC else math.sqrt(1.12 ** 2 - (z - ZC) ** 2); bar((-w, z), (w, z), .058, .045, .012, .04)
    def stud(x, y, z, q=.045):
        c = m.pts([(x + q * math.cos(math.pi / 3 * i), y, z + q * math.sin(math.pi / 3 * i)) for i in range(6)]); h = m.pts([(x + q * .5 * math.cos(math.pi / 3 * i), y + .035, z + q * .5 * math.sin(math.pi / 3 * i)) for i in range(6)])
        for i in range(6): j = (i + 1) % 6; m.paint((c[j], c[i], h[i], h[j]), 'gold', .30 + .45 * max(0, math.sin(math.pi / 3 * (i + .5))))
        m.paint(h[::-1], 'gold', .85)
    for z in ZH:
        for x in X: stud(x, .055, z)
    for z in (.50, 1.06): stud(1.12, .068, z); stud(-1.12, .068, z)
    for i in range(1, 6): a = math.pi * i / 6; stud(1.12 * math.cos(a), .068, ZC + 1.12 * math.sin(a), .05)
    return m.done('New_Gate_Metal')
def snow():
    """Christmas only: soft caps on the towers, between them and on the lanterns, like the caps on the rooftop's walls (their palette:
    the snow swatch, darker at the rim)."""
    m = Mesh(); rng = np.random.default_rng(3); sw = lambda t: (.5 / 32, .06 + .88 * t)
    def cap(cx, cy, z, hx, hy, thick, c=.10, over=.03, wob=.012):
        R = []
        for q, (d, h) in enumerate(((over, -.045), (over + .012, .015), (-.02, thick * .72), (-.14 * min(1, hx * 2), thick))):
            P = rect(cx, cy, hx + d, hy + d, max(.03, c + d * .6)); R.append(m.pts([(x, y, z + h + (rng.uniform(-1, 1) * wob * (2.2 if q == 0 else 1))) for x, y in P]))
        for a, (t0, t1) in enumerate(((.12, .34), (.34, .80), (.80, 1.))):
            for i in range(8): j = (i + 1) % 8; m.iron((R[a][i], R[a][j], R[a + 1][j], R[a + 1][i]), [sw(t0), sw(t0), sw(t1), sw(t1)])
        m.iron(R[-1], [sw(1.)] * 8); m.iron(R[0][::-1], [sw(.12)] * 8)
    for s in (1, -1):
        cap(s * 1.945, -.01, 3.65, .69, .745, .13); cap(s * .60, .07, 3.47, .26, .34, .085, .08); cap(s * 1.05, .07, 3.14, .17, .39, .05, .05); cap(s * 1.945, .75 + .22 * 1.15, 1.60 + .20 * 1.15, .175, .175, .075, .05, .02, .006)
    return m.done('New_Gate_Snow')
def mat(name, base, glow=None):
    ma = bpy.data.materials.get(name) or bpy.data.materials.new(name); ma.use_nodes = True; t = ma.node_tree; p = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
    for n in [n for n in t.nodes if n.type == 'TEX_IMAGE']: t.nodes.remove(n)
    i = t.nodes.new('ShaderNodeTexImage'); i.image = base; i.location = (-400, 200); t.links.new(i.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .75
    if glow: j = t.nodes.new('ShaderNodeTexImage'); j.image = glow; j.location = (-400, -200); t.links.new(j.outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = 1.4
    return ma
def snowy():
    ma = bpy.data.materials.get('New Gate Snow') or bpy.data.materials.new('New Gate Snow'); ma.use_nodes = True; p = next(n for n in ma.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); p.inputs['Base Color'].default_value = (.82, .87, .95, 1); p.inputs['Roughness'].default_value = .8; return ma
def materials():
    a, g = pictures(); return mat('New Gate Stone', bpy.data.images.load(WALL, check_existing=True)), mat('New Gate Trim', a, g), mat('New Gate Iron', bpy.data.images.load(IRON, check_existing=True))
def soft(me):      # big faces stay flat, the cut edges between them are soft
    o = bpy.data.objects.new('_soft', me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4)
    for e in b.edges: e.smooth = not (len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(62)) and len(e.link_faces) == 2 and e.link_faces[0].material_index == e.link_faces[1].material_index
    b.to_mesh(me); b.free(); q = o.modifiers.new('w', 'WEIGHTED_NORMAL'); q.keep_sharp = True; q.weight = 80; dg = bpy.context.evaluated_depsgraph_get(); new = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); new.name = me.name + '_'; bpy.data.objects.remove(o); return new
def build():
    st, tr, ir = materials(); res = {}
    for n, f, ms in (('New_Gate', gate, (st, tr)), ('New_Gate_Metal', metal, (ir, tr)), ('New_Gate_Snow', snow, (snowy(),))):
        old = bpy.data.meshes.get(n)
        if old: old.name = '_old ' + n
        raw = f(); k = [p.material_index for p in raw.polygons]
        for q in ms: raw.materials.append(q)
        raw.polygons.foreach_set('material_index', k)
        me = soft(raw); bpy.data.meshes.remove(raw); me.name = n; res[n] = me
        if old: old.user_remap(me); bpy.data.meshes.remove(old)
    return res

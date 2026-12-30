"""The Knight's cup and three candles, new low-poly models after GPT's picture (plan/game/Cup-and-Candles, 2026-12-30).
Metres, up = +z, the front looks to -y (in Unity: up = +y, the front = +z). The old props' feet stay where they were: cup, short and tall candle stand on z 0;
the hanging one hangs on the wall behind it (y 0), its lantern's middle REACH in front of it.
One picture for all four (New_Cup_And_Candles.png, 512 px: a row of soft colour per material below, the cup's front stave with the clover
above). build_all() returns the meshes. Uses Mesh and ring() of weapons_new/model.py."""
import os
HERE = 'K:/Repository/429R/Tools/Art/Reskin/Scripts/cup_candles'
exec(open(HERE + '/../weapons_new/model.py', encoding='utf-8').read())
SET_PNG = ART + '/Textures/New_Cup_And_Candles.png'; COIN = 'K:/Repository/429R/Assets/Prefabs/Items/Revive_Coin/coin_clover.png'
# dark, middle, light of every material (GPT's colours in the middle and at the ends)
SET = {'wood': ('8C4924', 'C47A32', 'E2A04E'), 'inner': ('3A1C10', '6A3519', '8C4924'), 'green': ('062A22', '126044', '2A8A62'), 'brass': ('A5640F', 'E9A535', 'FFD474'),
       'iron': ('17182A', '242539', '4A4A66'), 'wax': ('E09C58', 'F7D397', 'FFF0CC'), 'wick': ('120C0A', '2A1B14', '5A3A22'), 'flame': ('F0641A', 'FF9A30', 'FFF19A')}
NAMES = list(SET); PX = 512; ROW = 32      # 8 rows of 32 px = the lower half; the stave: 256 px square, upper left
def rgb(h): return np.array([int(h[j:j + 2], 16) / 255 for j in (0, 2, 4)])
def set_picture(path=None):
    a = np.ones((PX, PX, 4), np.float32); t = np.linspace(0, 1, PX)
    for i, k in enumerate(NAMES):
        c = np.array([rgb(h) for h in SET[k]]); a[i * ROW:(i + 1) * ROW, :, :3] = np.stack([np.interp(t, (.03, .5, .97), c[:, j]) for j in range(3)], 1)[None]
    a[PX // 2:, :, :3] = rgb('C47A32')
    # the front stave: light in the middle, darker to the foot; the coin's own clover on it, in the Knight's green
    n = PX // 2; v = np.linspace(0, 1, n)[:, None]; u = np.abs(np.linspace(-1, 1, n))[None, :]
    tone = .62 + .16 * v - .10 * u ** 2; c = np.array([rgb(h) for h in SET['wood']]); S = np.stack([np.interp(tone, (.03, .5, .97), c[:, j]) for j in range(3)], 2)
    im = bpy.data.images.load(COIN); w, h = im.size; p = np.array(im.pixels[:], np.float32).reshape(h, w, 4); bpy.data.images.remove(im)
    leaf = (p[..., 1] > p[..., 0] * 1.18) & (p[..., 1] > p[..., 2] * 1.1) & (p[..., 3] > .5); ys, xs = np.nonzero(leaf); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1; box = max(y1 - y0, x1 - x0); cy, cx = (y0 + y1) / 2, (x0 + x1) / 2
    size, high = int(n * CLOVER_WIDE), int(n * CLOVER_WIDE * STAVE); g = 4      # g x g samples a pixel: soft edges. (The stave is taller than wide: the clover lies squeezed on it here.)
    q, qy = (np.arange(size * g) + .5) / (size * g) - .5, (np.arange(high * g) + .5) / (high * g) - .5; Y = np.clip((cy + qy * box).astype(int), 0, h - 1); X = np.clip((cx + q * box).astype(int), 0, w - 1); L = leaf[np.ix_(Y, X)]; lum = p[np.ix_(Y, X)][..., :3] @ np.array([.3, .59, .11])
    gc = np.array([rgb(h_) for h_ in ('093C31', '126044', '1D7A57')]); C = np.stack([np.interp(lum, (.25, .58, .80), gc[:, j]) for j in range(3)], 2)
    down = lambda m: m.reshape(high, g, size, g, -1).mean((1, 3)); A = down(L.astype(np.float32)[..., None]); C = down(C * L[..., None]) / np.maximum(A, 1e-4); o, up = (n - size) // 2, int(n * .47) - high // 2
    S[up:up + high, o:o + size] = S[up:up + high, o:o + size] * (1 - A) + C * A
    a[n:, :n, :3] = S
    im = bpy.data.images.get('New_Cup_And_Candles') or bpy.data.images.new('New_Cup_And_Candles', PX, PX); im.pixels.foreach_set(a.ravel()); im.filepath_raw = path or SET_PNG; im.file_format = 'PNG'; im.save(); return im
CLOVER_WIDE, STAVE = .94, .0853 / .2262      # its width on the stave; the stave's width to its height
class Prop(Mesh):
    """Faces marked '-' only close a part while its sides are found and are taken out at the end; 'stave' = the cup's front, with the clover on it."""
    def done(s, name, light=(.35, -.55, .75), lit=.17, noise=.03):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); b = bmesh.new(); b.from_mesh(me); tag = b.faces.layers.int.new('row'); b.faces.ensure_lookup_table()
        for i, f in enumerate(b.faces): f[tag] = i
        bmesh.ops.recalc_face_normals(b, faces=b.faces); uv = b.loops.layers.uv.new('UVMap'); rng = np.random.default_rng(7); L = Vector(light).normalized(); J = rng.uniform(-1, 1, len(s.f)) * noise
        s.open = sum(1 for e in b.edges if not e.is_manifold)
        for f in b.faces:
            i = f[tag]; f.smooth = False; k = s.k[i]
            if k == '-': continue
            if k == 'stave':
                for l in f.loops: x, y = s.st[i][s.f[i].index(l.vert.index)]; l[uv].uv = (x * .5, .5 + y * .5)
                continue
            tone = dict(zip(s.f[i], s.t[i])); e = f.normal.dot(L) * lit + J[i]
            for l in f.loops: l[uv].uv = (min(.97, max(.03, tone[l.vert.index] + e)), (NAMES.index(k) * ROW + ROW / 2) / PX)
        bmesh.ops.delete(b, geom=[f for f in b.faces if s.k[f[tag]] == '-'], context='FACES'); b.faces.layers.int.remove(tag)
        bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4]); b.to_mesh(me); b.free(); return me
    def around(s, n, r, z, mid=(0, 0), off=.5, turn=-.25):
        """A ring of n points round (mid) at height z, a face of it looking to the front (-y)."""
        return s.pts([(mid[0] + a, mid[1] + b, z) for a, b in ring(n, r, off + turn * n)])
    def lathe(s, n, rows, mid=(0, 0), first='cap', last='cap'):
        """rows: (radius, z, material of the band up to here, its shade below, above)."""
        prev = None
        for i, (r, z, k, a, b) in enumerate(rows):
            c = s.around(n, r, z, mid)
            if prev is None:
                if first: s.cap(c, k if first == 'cap' else '-', a)
            else: s.band(prev, c, k, a, b)
            prev = c
        if last: s.cap(prev, rows[-1][2] if last == 'cap' else '-', rows[-1][4])
        return prev
    def tube(s, P, sides, k, tone, ends=('cap', 'cap')):
        """A four-cornered bar along points: each (centre, half width along sideways, half thickness across)."""
        side = Vector(sides); prev = None
        for i, (c, w, h) in enumerate(P):
            c = Vector(c); d = (Vector(P[min(i + 1, len(P) - 1)][0]) - Vector(P[max(i - 1, 0)][0])).normalized(); up = d.cross(side).normalized()
            q = s.pts([c + side * w + up * h, c - side * w + up * h, c - side * w - up * h, c + side * w - up * h])
            if prev is None: s.cap(q, k if ends[0] == 'cap' else '-', .4)
            else: s.band(prev, q, k, tone)
            prev = q
        s.cap(prev, k if ends[1] == 'cap' else '-', .55)
def candle(m, z0, z1, r, mid=(0, 0), drips=((25, .62, 1.15), (165, .40, 1.0)), tall=.030):
    """Wax from z0 (hidden in the dish) to z1, its drips (angle from the front, how far down, how wide) and the wick. Returns where the flame sits."""
    n = 8; H = z1 - z0; A, B, C = m.around(n, r * 1.04, z0, mid), m.around(n, r, z1 - .012, mid), m.around(n, r * .80, z1, mid)
    m.cap(A, '-'); m.band(A, B, 'wax', .34, .60); m.band(B, C, 'wax', .74, .86); D = m.around(n, r * .45, z1 - .006, mid); m.band(C, D, 'wax', .70, .48); m.cap(D, 'wax', .42)
    for ang, long, wide in drips:
        a = math.radians(ang - 90); o = Vector((math.cos(a), math.sin(a))); t = Vector((-o.y, o.x)); w = r * .30 * wide
        at = lambda out, side, z: (mid[0] + (o * out + t * side).x, mid[1] + (o * out + t * side).y, z)
        zt, zb = z1 - .003, z1 - .012 - (H - .012) * long; q = r * .92
        T = m.pts([at(q * .82, -w, zt), at(q + .010, -w * .8, zt - .010), at(q + .010, w * .8, zt - .010), at(q * .82, w, zt)])
        M = m.pts([at(q * .9, -w, zb + .018), at(q + .015, -w * .95, zb + .016), at(q + .015, w * .95, zb + .016), at(q * .9, w, zb + .018)]); E = m.pts([at(q * .95, 0, zb), at(q + .008, 0, zb)])
        m.face(T, 'wax', .84)
        for i in range(3): m.face((T[i], T[i + 1], M[i + 1], M[i]), 'wax', [.86, .86, .72, .72] if i == 1 else [.66, .66, .52, .52])
        m.face((T[3], T[0], M[0], M[3]), '-'); m.face((M[0], M[1], E[1], E[0]), 'wax', .46); m.face((M[1], M[2], E[1]), 'wax', [.70, .70, .44]); m.face((M[2], M[3], E[0], E[1]), 'wax', .46); m.face((M[3], M[0], E[0]), '-')
    a, b = m.around(4, .0052, z1 - .008, mid), m.around(4, .0040, z1 + tall, mid); m.cap(a, '-'); m.band(a, b, 'wick', .3, .5); m.cap(b, 'wick', .8)
    return (mid[0], mid[1], z1 + tall)
# ---- the cup: ten staves, green foot, gold lip
CUP_R, CUP_H = .1380, .2855; CLOVER_WAY = (-.588, .809)
def cup():
    m = Prop(); n = 10; R, H = CUP_R, CUP_H; tones = [.0, -.13, .06, -.10, .04, -.12, .05, -.10, .06, -.13]       # stave by stave
    F0, F1 = m.around(n, R * .80, 0), m.around(n, R * .868, H * .110)
    m.cap(F0, 'green', .20); m.band(F0, F1, 'green', .36, .62)
    B = [F1, m.around(n, R * .985, H * .34), m.around(n, R, H * .56), m.around(n, R * .885, H * .90)]; zs = (.110, .34, .56, .90); st = {}; V = lambda z: (z - .110) / (.90 - .110)
    # (The clover's stave looks where the player comes from: the tutorial's table turns its cup by -35 degrees, and they come from the table's right.)
    front = max(range(n), key=lambda i: sum((m.v[F1[i]][k] + m.v[F1[(i + 1) % n]][k]) * CLOVER_WAY[k] for k in (0, 1)))
    for j in range(3):
        for i in range(n):
            q = (B[j][i], B[j][(i + 1) % n], B[j + 1][(i + 1) % n], B[j + 1][i]); s_ = tones[(i - front) % n]
            if i == front:
                rr = lambda z: {.110: .868, .34: .985, .56: 1., .90: .885}[z]; st[len(m.f)] = [(.5 - .5 * rr(zs[j]), V(zs[j])), (.5 + .5 * rr(zs[j]), V(zs[j])), (.5 + .5 * rr(zs[j + 1]), V(zs[j + 1])), (.5 - .5 * rr(zs[j + 1]), V(zs[j + 1]))]
                if m.v[q[0]][0] > m.v[q[1]][0]: st[len(m.f)] = [(1 - x, y) for x, y in st[len(m.f)]]
                m.face(q, 'stave')
            else: m.face(q, 'wood', [(.40, .55, .64, .66)[j] + s_] * 2 + [(.40, .55, .64, .66)[j + 1] + s_] * 2)
    L = [m.around(n, r, z) for r, z in ((R * .930, H * .895), (R * .930, H * .985), (R * .905, H), (R * .770, H), (R * .745, H * .955))]
    m.band(B[3], L[0], 'brass', .16); m.band(L[0], L[1], 'brass', .46, .62); m.band(L[1], L[2], 'brass', .92); m.band(L[2], L[3], 'brass', .74); m.band(L[3], L[4], 'brass', .42, .28)
    I = m.around(n, R * .70, H * .16); m.band(L[4], I, 'inner', .74, .22); m.cap(I, 'inner', .30); m.st = st; return m
def foot(m, n, R, h, top, stripe=.30):
    """The stepped navy base with one gold line round it: from the table to its flat top (radius, height)."""
    a, b = R * .985, R; rows = [(a, 0, 'iron', .30, .30), (b, h * .24, 'iron', .46, .56), (b - .004, h * .40, 'brass', .56, .74), (b - (b - top) * .34, h * .40 + (h * .60) * .22, 'iron', .50, .60), (top, h, 'iron', .60, .66)]
    P = [m.around(n, r, z) for r, z, *_ in rows]; m.cap(P[0], 'iron', .2)
    for i in range(1, len(P)): m.band(P[i - 1], P[i], rows[i][2], rows[i][3], rows[i][4])
    return P[-1]
# ---- the short candle: base and saucer half its height, a fat pillar
def land():
    m = Prop(); n = 8; P = foot(m, n, .0985, .050, .056)
    S = [m.around(n, r, z) for r, z in ((.036, .0505), (.036, .064), (.083, .096), (.0905, .100), (.0905, .108), (.0790, .1085), (.045, .088))]
    m.band(P, S[0], 'iron', .74, .60); m.band(S[0], S[1], 'iron', .30, .24); m.band(S[1], S[2], 'green', .30, .56); m.band(S[2], S[3], 'brass', .36); m.band(S[3], S[4], 'brass', .56, .66); m.band(S[4], S[5], 'brass', .92); m.band(S[5], S[6], 'green', .66, .34); m.cap(S[6], '-')
    m.flame = candle(m, .082, .206, .0470, drips=((-38, .60, 1.1), (52, .42, 1.2)), tall=.024); return m
# ---- the tall one: a green stem between two gold collars, a scalloped dish
TALL = .352
def land2():
    m = Prop(); n = 8; P = foot(m, n, .1120, .056, .050)
    C = [m.around(n, r, z) for r, z in ((.047, .056), (.050, .064), (.040, .0745), (.0310, .0750), (.0385, .0980), (.0235, .1720), (.0300, .1950), (.0400, .1955), (.0430, .2060), (.0330, .2150))]
    m.band(P, C[0], 'iron', .66); K = [('brass', .44, .62), ('brass', .84, .70), ('brass', .30, .30), ('green', .44, .62), ('green', .58, .46), ('green', .46, .60), ('brass', .20, .24), ('brass', .54, .66), ('brass', .78, .60)]
    for i, (k, a, b) in enumerate(K): m.band(C[i], C[i + 1], k, a, b)
    wave = lambda r1, z1, r2, z2: m.pts([((r1 if i % 2 else r2) * a, (r1 if i % 2 else r2) * b, z1 if i % 2 else z2) for i, (a, b) in enumerate(ring(n, 1, .5 - .25 * n))])
    D, E, I = wave(.0930, .2560, .0800, .2475), wave(.0850, .2575, .0725, .2490), m.around(n, .0355, .2290)
    m.band(C[-1], D, 'brass', .28, .60, tri=False); m.band(D, E, 'brass', .92); m.band(E, I, 'brass', .66, .34); m.cap(I, '-')
    m.flame = candle(m, .222, TALL - .024, .0375, drips=((42, .46, 1.3),), tall=.024); return m
# ---- the hanging one: a wall plate with a hook, a gold ring, a green cap, two straps and a bowl
REACH, LOW, HIGH = .205, -.0720, .4216
def mount():
    m = Prop(); y = lambda d: -d           # d = how far from the wall, to the front
    # the plate on the wall and its hook, which goes through the ring
    Q = [m.pts([(a * w, y(d), .335 + b * w * 1.35) for a, b in ring(8, 1, .5)]) for w, d in ((.052, 0), (.044, .016))]
    m.cap(Q[0], 'iron', .3); m.band(Q[0], Q[1], 'iron', .46, .66); m.cap(Q[1], 'iron', .58)
    top = HIGH - .047
    m.tube([((0, y(.012), .325), .0095, .0095), ((0, y(.080), .358), .0095, .0095), ((0, y(REACH - .020), top + .0215), .0090, .0085), ((0, y(REACH + .016), top + .0225), .0085, .0080), ((0, y(REACH + .030), top + .040), .0070, .0065)], (1, 0, 0), 'iron', [.66, .44, .34, .44], ('-', 'cap'))
    return m
def hang():
    """Without its hook (mount): that stays on the wall when the lantern falls."""
    m = Prop(); y = lambda d: -d; top = HIGH - .047
    mid = (0, y(REACH))
    # the ring: eight pieces, four-sided
    N, r, t = 8, .0385, .0085; G = [m.pts([(math.cos(a) * (r + p), mid[1] + q, top + math.sin(a) * (r + p)) for p, q in ((t, 0), (0, t), (-t, 0), (0, -t))]) for a in [2 * math.pi * (i + .5) / N for i in range(N)]]
    for i in range(N): m.band(G[i], G[(i + 1) % N], 'brass', [.62, .40, .30, .80])
    low = top - r - t
    m.lathe(6, [(.0115, low - .010, 'brass', .4, .4), (.0125, low + .010, 'brass', .50, .66)], mid, '-', 'cap')
    # the cap
    m.lathe(8, [(.050, low - .046, 'green', .24, .24), (.057, low - .034, 'green', .40, .52), (.046, low - .016, 'green', .60, .70), (.021, low - .004, 'green', .74, .84)], mid)
    # the straps, one on each side: the front and the back stay open
    rim = LOW + .104; hi = low - .040
    for q in (1, -1): m.tube([((q * .028, mid[1], hi + .004), .0155, .0095), ((q * .062, mid[1], hi - .026), .0155, .0095), ((q * .1170, mid[1], hi - .098), .0160, .0095), ((q * .1245, mid[1], hi - .150), .0160, .0095), ((q * .1130, mid[1], rim - .010), .0165, .0100)], (0, 1, 0), 'iron', [.70, .46, .32, .46], ('-', '-'))
    # the bowl
    O = [m.around(8, r_, z, mid) for r_, z in ((.050, LOW), (.090, LOW + .034), (.1130, rim - .022), (.1150, rim), (.0990, rim + .001), (.0430, rim - .026))]
    m.cap(O[0], 'iron', .2); m.band(O[0], O[1], 'iron', .24, .40); m.band(O[1], O[2], 'iron', .44, .58); m.band(O[2], O[3], 'brass', .46, .64); m.band(O[3], O[4], 'brass', .90); m.band(O[4], O[5], 'iron', .36, .20); m.cap(O[5], '-')
    m.flame = candle(m, rim - .032, rim + .098, .0460, mid, drips=((48, .50, 1.2),), tall=.022); return m
def set_material(path=None):
    im = set_picture(path); ma = bpy.data.materials.get('New Cup And Candles') or bpy.data.materials.new('New Cup And Candles'); ma.use_nodes = True; t = ma.node_tree
    p = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = next((n for n in t.nodes if n.type == 'TEX_IMAGE'), None) or t.nodes.new('ShaderNodeTexImage'); i.image = im; i.location = (-400, 200)
    t.links.new(i.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .88; p.inputs['Metallic'].default_value = 0; ma.use_backface_culling = True; return ma
PARTS = (('Wood_Cup', cup), ('Candle_Land', land), ('Candle_Land_2', land2), ('Candle_Hang', hang), ('Candle_Hang_Mount', mount))
def build_all(path=None):
    ma = set_material(path); out = {}
    for n, f in PARTS:
        p = f(); me = p.done('New_' + n); me.materials.append(ma); me.update(); out[n] = me
        lo = [round(min(v.co[k] for v in me.vertices), 4) for k in range(3)]; hi = [round(max(v.co[k] for v in me.vertices), 4) for k in range(3)]
        print('##', n, 'tris', sum(len(q.vertices) - 2 for q in me.polygons), 'verts', len(me.vertices), 'open edges', p.open, 'lo', lo, 'hi', hi, 'wick top', getattr(p, 'flame', None))
    return out

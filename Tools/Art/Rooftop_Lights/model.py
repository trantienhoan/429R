"""blender --background --factory-startup --python model.py [-- <folder for the FBX>]
The bomb of Whack-a-Snowman, the fat candle and the rooftop's lantern post (GPT's sheet plan/art/429-Whack-and-Rooftop.png,
2026-12-29). Everything here is written in Unity's axes (x right, y up, z forward, metres) and turned into Blender's as it is made.
Every colour is a vertex colour with its shade baked in, written as it looks (Greenheart_Mat reads it so; alpha = how much it
shines by itself). The Everyday lantern keeps the old pumpkin, taken from Rooftop_Pole_Light.fbx (its own material)."""
import bpy, math, os, sys
from mathutils import Vector, Quaternion
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..', '..')
OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.join(ROOT, 'Assets', 'Models', 'Rooftop', 'Lights')

NAVY, GOLD, GOLD2, IVORY, WAX2 = 0x34344F, 0xFFC850, 0xDE983A, 0xF8E6C0, 0xDDC394
JADE, GREEN, LEAF, GLOW = 0x0B4A35, 0x1C7A4A, 0x14683F, 0xF6FF78
ROPE, ROPE2, FIRE, SUN, RED, WICK = 0xD8AA7A, 0xA87B52, 0xFF8A1E, 0xFFE860, 0xEE2E2A, 0x3A2A2A


def V(*a): return Vector(a)
def to_blender(p): return (-p[0], -p[2], p[1])


class Part:
    def __init__(self, name): self.name, self.v, self.f, self.c, self.m, self.uv = name, [], [], [], [], {}

    def face(self, pts, colour, out, shade=1., glow=0., slot=0):
        """One flat face with its own corners, looking OUT; its shade comes from the way it looks. Colour, shade: one, or one a corner."""
        pts = [Vector(p) for p in pts]; n = Vector()
        for a, b in zip(pts, pts[1:] + pts[:1]): n += a.cross(b)
        if n.length < 1e-12: return
        n.normalize(); cs = colour if isinstance(colour, list) else [colour] * len(pts); ss = shade if isinstance(shade, list) else [shade] * len(pts)
        gs = glow if isinstance(glow, list) else [glow] * len(pts)
        if n.dot(Vector(out)) < 0: n = -n
        q = [Vector(to_blender(p)) for p in pts]; bn = Vector(to_blender(n)); w = Vector()
        for a, b in zip(q, q[1:] + q[:1]): w += a.cross(b)
        if w.dot(bn) < 0: q.reverse(); cs = cs[::-1]; ss = ss[::-1]; gs = gs[::-1]
        base = (1. if n.y > 0 else .55) * n.y ** 2 + .80 * n.x ** 2 + .90 * n.z ** 2 + .05 * (n.x * .6 + n.z * -.4)
        i = len(self.v); self.v += q; self.f.append(list(range(i, i + len(q)))); self.m.append(slot)
        for c, s, g in zip(cs, ss, gs):
            k = s * (base + (1 - base) * g); self.c.append([min(1., ((c >> h) & 255) / 255 * k) for h in (16, 8, 0)] + [g])

    def lathe(self, rings, n=8, at=(0, 0, 0), turn=.5, cap=(False, False)):
        """Rings (radius, height), and between each two (colour, shade, glow) of the band; straight up at AT. turn .5 = a flat side in front."""
        at = Vector(at); pts, bands = [r for r in rings if len(r) == 2 and not isinstance(r[0], tuple)], [r[0] for r in rings if isinstance(r[0], tuple)]
        def ring(r, y): return [at + V(r * math.sin((j + turn) / n * math.tau), y, r * math.cos((j + turn) / n * math.tau)) for j in range(n)]
        for (a, b, c) in zip(pts, pts[1:], bands):
            A, B = ring(*a), ring(*b); up = V(0, (a[0] - b[0]), 0); rise = b[1] - a[1]
            for j in range(n):
                k = (j + 1) % n; q = [A[j], A[k], B[k], B[j]]
                if a[0] < 1e-5: q = [A[j], B[k], B[j]]
                if b[0] < 1e-5: q = [A[j], A[k], B[j]]
                side = (A[j] + A[k] + B[j] + B[k]) / 4 - at; side.y = 0; side.normalize()
                self.face(q, c[0], side * rise + up, c[1] if len(c) > 1 else 1., c[2] if len(c) > 2 else 0.)
        if cap[0]: self.face(ring(*pts[0]), bands[0][0], (0, -1, 0))
        if cap[1]: self.face(ring(*pts[-1]), bands[-1][0], (0, 1, 0))

    def tube(self, path, radius, colours, n=6, ends=True, twist=0., glow=0.):
        path = [Vector(p) for p in path]; rad = radius if isinstance(radius, list) else [radius] * len(path); rings = []
        t0 = (path[1] - path[0]).normalized(); side = t0.orthogonal().normalized()
        for i, p in enumerate(path):
            t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
            side = (t0.rotation_difference(t) @ side).normalized(); t0 = t; up = t.cross(side)
            rings.append([p + (side * math.cos(j / n * math.tau + twist * i) + up * math.sin(j / n * math.tau + twist * i)) * rad[i] for j in range(n)])
        cs = colours if isinstance(colours, list) else [colours]
        for i, (A, B) in enumerate(zip(rings, rings[1:])):
            for j in range(n):
                k = (j + 1) % n; q = [A[j], A[k], B[k], B[j]]; self.face(q, cs[(i + (j if len(cs) > 1 else 0)) % len(cs)], sum(q, Vector()) / 4 - (path[i] + path[i + 1]) / 2, 1., glow)
        if ends: self.face(rings[0], cs[0], path[0] - path[1]); self.face(rings[-1], cs[0], path[-1] - path[-2])

    def box(self, a, b, colour, shade=1.):
        a, b = Vector(a), Vector(b)
        for k in range(3):
            for s in (0, 1):
                u, w = (k + 1) % 3, (k + 2) % 3; q = []
                for x, y in ((0, 0), (1, 0), (1, 1), (0, 1)):
                    p = V(0, 0, 0); p[k] = (a, b)[s][k]; p[u] = (a, b)[x][u]; p[w] = (a, b)[y][w]; q.append(p)
                o = V(0, 0, 0); o[k] = 1 if s else -1; self.face(q, colour, o, shade)

    def make(self, mats):
        me = bpy.data.meshes.new(self.name); me.from_pydata([tuple(p) for p in self.v], [], self.f)
        at = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        for l in me.loops: at.data[l.index].color_srgb = self.c[l.vertex_index]
        for m in mats: me.materials.append(m)
        for p, s in zip(me.polygons, self.m): p.material_index = s
        if self.uv:
            uv = me.uv_layers.new(name='UVMap')
            for l in me.loops: uv.data[l.index].uv = self.uv.get(l.vertex_index, (0, 0))
        o = bpy.data.objects.new(self.name, me); bpy.context.scene.collection.objects.link(o); return o


def mat(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    a = t.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial')
    t.links.new(a.outputs['Color'], e.inputs['Color']); t.links.new(e.outputs[0], o.inputs['Surface']); return m


def leaf(size):
    """One heart of a clover, its point at the middle, pointing up: (x, y) round it, and its own middle first."""
    q = [(0, .10), (.20, .30), (.42, .52), (.44, .76), (.30, .94), (.12, .93), (0, .80), (-.12, .93), (-.30, .94), (-.44, .76), (-.42, .52), (-.20, .30)]
    return (0, .55 * size), [(x * size, y * size) for x, y in q]

def clover(part, place, size, colour, out, glow=0., shade=1.2, tilt=0.):
    """Four hearts; PLACE puts a flat (x, y) where it belongs."""
    mid, q = leaf(size)
    for k in range(4):
        a = k * math.pi / 2 + tilt; c, s = math.cos(a), math.sin(a); turn = lambda p: place(p[0] * c - p[1] * s, p[0] * s + p[1] * c)
        for i in range(len(q)): part.face([turn(mid), turn(q[i]), turn(q[(i + 1) % len(q)])], colour, out, shade, glow)


# ---------------------------------------------------------------- the bomb (a head's own space: y 0 = the table's top, +z = the player)
def bomb():
    p = Part('Xmas_Bomb'); r, y0, n = .079, .026, 10
    # -- the iron ball: slot 0, the material its pieces are made of (two thirds of it over the table)
    rows = [-90, -58, -34, -11, 11, 34, 60, 78]
    ring = [(r * math.cos(math.radians(a)), y0 + r * math.sin(math.radians(a))) for a in rows]
    k = len(p.f); ring[0] = (0, ring[0][1]); seq = [ring[0]]
    for q in ring[1:]: seq += [((0x2B2940, 1.15),), q]
    p.lathe([s if not (len(s) == 1) else s for s in seq], n)
    p.m = [0] * (len(p.f) - k)
    a = len(p.f)
    # -- the brass band, the neck
    p.lathe([(r * .97, .012), ((GOLD2, .9),), (r + .0055, .013), ((GOLD, 1.12),), (r + .0055, .039), ((GOLD, 1.15),), (r * .97, .040)], n)
    p.lathe([(.027, .099), ((GOLD2, 1.),), (.030, .102), ((GOLD, 1.12),), (.030, .121), ((GOLD, 1.15),), (.020, .124), ((0x6B4A20, 1.),), (.010, .121)], 8)
    # -- the rope, thick and curved, two browns wound round it
    path = [(0, .112, 0), (0, .130, 0), (-.007, .147, .002), (-.022, .158, .005), (-.040, .158, .008), (-.055, .148, .011), (-.064, .136, .013)]   # (the player's right)
    p.tube(path, .0118, [ROPE, ROPE, ROPE2], 6, twist=.35)
    # -- the spark: a star with a hot heart, and three bits off it
    c = V(-.072, .134, .016)
    def star(R, rr, deep, colour, inner, spikes=5):
        for z in (1, -1):
            top = c + V(0, 0, deep * z)
            for j in range(spikes * 2):
                w = [(R if (j + d) % 2 == 0 else rr) for d in (0, 1)]; ang = [((j + d) / spikes / 2 + .02) * math.tau for d in (0, 1)]
                p.face([top] + [c + V(math.sin(ang[d]) * w[d], math.cos(ang[d]) * w[d], 0) for d in (0, 1)], [inner, colour, colour], (0, 0, z), 1.05, 1.)
    star(.041, .017, .010, FIRE, FIRE); star(.029, .014, .0135, SUN, 0xFFFBD0)
    for x, y, t in ((.022, .046, -.5), (-.044, .026, .9), (-.030, -.040, -.7)):
        m = c + V(x, y, 0); u, w = V(math.sin(t), math.cos(t), 0), V(math.cos(t), -math.sin(t), 0)
        for z in (1, -1): p.face([m + u * .011, m + w * .0045, m - u * .011, m - w * .0045], 0xFFB030, (0, 0, z), 1.1, 1.)
    # -- the red rim round the hole
    p.lathe([(.104, -.004), ((RED, .9, .5),), (.107, .013), ((RED, 1.1, .6),), (.130, .013), ((RED, .95, .5),), (.135, -.004)], 14, turn=0)
    p.m += [1] * (len(p.f) - a)
    return p.make([mat('Bomb_Iron'), mat('Rooftop_Lights')])


# ---------------------------------------------------------------- wax: a stub of candle with drips
def wax(p, at, r, y0, y1, n, drips, lip, wick, dent):
    """DRIPS: how far each corner's skirt hangs down."""
    at = Vector(at)
    def P(j, rad, y): a = (j + .5) / n * math.tau; return at + V(rad * math.sin(a), y, rad * math.cos(a))
    p.lathe([(r * 1.02, y0), ((IVORY, [.80, .80, .98, .98]),), (r * .97, y1 - lip)], n, at)
    R = r * 1.14
    for j in range(n):
        k = (j + 1) % n; dj, dk = drips[j % len(drips)], drips[k % len(drips)]; o = P(j + .5, 1, 0) - at
        a, b, c, d = P(j, R, y1 - lip * .35), P(k, R, y1 - lip * .35), P(k, R * .985, y1 - dk), P(j, R * .985, y1 - dj)
        p.face([a, b, c, d], IVORY, o, [1.10, 1.10, .98, .98], .12)
        p.face([d, c, P(k, r * .97, y1 - dk - lip * .10), P(j, r * .97, y1 - dj - lip * .10)], WAX2, V(0, -1, 0) + o * .2, 1.1)
        e, f = P(j, R * .90, y1), P(k, R * .90, y1)
        p.face([a, b, f, e], IVORY, o + V(0, 1, 0), 1.12, .25)
        g, h = P(j, R * .62, y1 - dent * .7), P(k, R * .62, y1 - dent * .7)
        p.face([e, f, h, g], IVORY, V(0, 1, 0), [1.05, 1.05, .98, .98], .35)
        p.face([g, h, at + V(0, y1 - dent, 0)], 0xFFE3A0, V(0, 1, 0), 1., .45)
    p.lathe([(wick * .16, y1 - dent), ((WICK, 1.),), (wick * .11, y1 - dent + wick), ((0x7A4020, 1.2, .4),), (0, y1 - dent + wick * 1.05)], 5, at)


def candle():
    p = Part('Candle_Ivory'); r = .170
    # -- the navy dish, its gold rim, dark jade inside
    p.lathe([(.098, -.010), ((NAVY, 1.),), (.145, .030), ((NAVY, 1.12),), (r - .012, .072), ((GOLD2, 1.),), (r, .076), ((GOLD, 1.08),), (r, .092), ((GOLD, 1.12),), (r - .022, .092),
             ((GOLD2, .85),), (r - .026, .074), ((JADE, 1.05),), (.10, .030)], 10, cap=(True, False))
    wax(p, (0, 0, 0), .112, .028, .318, 18, [.058, .092, .150, .168, .150, .088, .056, .062, .082, .118, .118, .076, .056, .096, .140, .140, .092, .060], .070, .058, .018)
    # -- a gold and green clover on each of its four sides (the four stand all round the player)
    for k in range(4):
        q = Quaternion((0, 1, 0), k * math.pi / 2); o = q @ V(0, .06, 1).normalized(); side = q @ V(1, 0, 0); up = o.cross(side) * -1
        if up.y < 0: up = -up
        m = q @ V(0, .046, .163); at = lambda x, y, d=0.: m + side * x + up * y + o * d
        def petals(R, d): return [at(math.sin(j / 16 * math.tau) * R * (1.0 if j % 4 != 2 else .84), math.cos(j / 16 * math.tau) * R * (1.0 if j % 4 != 2 else .84), d) for j in range(16)]
        F, B = petals(.042, .012), petals(.036, -.016); p.face(F, GOLD, o, 1.05)
        for j in range(16): p.face([F[j], F[(j + 1) % 16], B[(j + 1) % 16], B[j]], GOLD2, F[j] + F[(j + 1) % 16] - 2 * at(0, 0, .012), .95)
        clover(p, lambda x, y: at(x, y, .0135), .037, LEAF, o, 0., 1.25)
    return p.make([mat('Rooftop_Lights')])


# ---------------------------------------------------------------- the post (its foot at 0, its arm along +x, as tall as the old one)
def post_bands():
    return [(.143, 0), ((GOLD2, 1.),), (.143, .055), ((GOLD, 1.1),), (.112, .070), ((NAVY, 1.05),), (.082, .185), ((GOLD, 1.),), (.090, .190), ((GOLD, 1.06),), (.090, .222), ((GOLD, 1.1),), (.066, .230),
            ((NAVY, 1.08),), (.057, 1.549), ((NAVY, 1.08),), (.054, 2.080), ((GOLD, 1.),), (.069, 2.086), ((GOLD, 1.06),), (.069, 2.116), ((GOLD, 1.1),), (.054, 2.122), ((NAVY, 1.08),), (.054, 2.232),
            ((GOLD, 1.),), (.072, 2.238), ((GOLD, 1.06),), (.072, 2.262), ((NAVY, 1.1),), (.062, 2.268), ((NAVY, 1.08),), (.062, 2.372), ((GOLD, 1.),), (.074, 2.376), ((GOLD, 1.1),), (.074, 2.392), ((NAVY, 1.15),),
            (.030, 2.412), ((GOLD, 1.),), (.026, 2.414), ((GOLD, 1.1),), (.024, 2.426), ((GOLD, 1.15),), (0, 2.437)]

def post(p, lo, hi, at=(0, 0, 0)):
    b = post_bands(); rings = [r for r in b if len(r) == 2]; cols = [c for c in b if len(c) == 1]; seq = []
    for i, r in enumerate(rings):
        if lo - 1e-4 <= r[1] <= hi + 1e-4:
            if seq: seq.append(cols[i - 1])
            seq.append(r)
    p.lathe(seq, 8, V(0, 0, 0) - Vector(at), cap=(True, hi < 2.4))

def arm(p, at=(0, 0, 0)):
    o = Vector(at); a = lambda x, y, z=0.: V(x, y, z) - o
    p.box(a(.050, 2.302, -.026), a(.572, 2.358, .026), NAVY, 1.12)
    p.box(a(.572, 2.294, -.034), a(.597, 2.366, .034), GOLD, 1.05); p.box(a(.052, 2.294, -.034), a(.078, 2.366, .034), GOLD, 1.05)
    # -- the scroll that holds it up
    path = [(.056, 2.105), (.105, 2.108), (.165, 2.135), (.215, 2.190), (.262, 2.250), (.325, 2.290), (.390, 2.296)]
    p.tube([a(x, y) for x, y in path], [.013, .0145, .015, .015, .0145, .013, .011], NAVY, 6)
    p.tube([a(.165 + .034 * math.cos(t) * s, 2.196 + .034 * math.sin(t) * s) for t, s in ((-.9, 1), (0, 1), (1.1, .95), (2.2, .85), (3.4, .7), (4.6, .5))], .0085, NAVY, 5)


# ---------------------------------------------------------------- what hangs from the arm (its own space: the arm's hook at 0)
CAP, FOOT = -.268, -.600                                    # where the lantern's cap ends and its collar begins

def hanging(p):
    def link(y, along):                                    # a link of chain
        w, h = .020, .032; q = [(0, h), (w * .8, h * .7), (w, 0), (w * .8, -h * .7), (0, -h), (-w * .8, -h * .7), (-w, 0), (-w * .8, h * .7), (0, h)]
        p.tube([(a, y + b, 0) if along else (0, y + b, a) for a, b in q], .0062, GOLD2 if not along else NAVY, 5, ends=False)
    p.lathe([(.020, -.052), ((GOLD2, 1.),), (.028, -.046), ((GOLD, 1.),), (.028, -.027)], 6, cap=(True, True))
    for k, y in enumerate((-.076, -.122, -.168)): link(y, k % 2 == 0)
    # -- the collar under it, its bowl and tip
    p.lathe([(0, -.705), ((GOLD, 1.),), (.017, -.690), ((GOLD, 1.),), (.012, -.672), ((NAVY, 1.05),), (.060, -.640), ((NAVY, 1.15),), (.068, -.622), ((GOLD2, 1.),), (.088, -.618), ((GOLD, 1.06),), (.088, FOOT + .004), ((GOLD, 1.1),), (.050, FOOT + .010)], 8)
    # -- two scrolls out, a dish and a small ivory candle on each (their flames stay where they burn)
    for s, x, z in ((-1, .004, .419), (1, .011, .415)):
        path = [(0, -.632, .055), (0, -.622, .105), (x * .3, -.600, .150), (x * .4, -.598, .195), (x * .5, -.622, .240), (x * .6, -.654, .285), (x * .8, -.656, .340), (x, -.625, .388), (x, -.575, z - .004), (x, -.515, z), (x, -.462, z)]
        p.tube([(a, b, c * s) for a, b, c in path], [.014, .015, .015, .015, .015, .015, .015, .015, .014, .013, .013], NAVY, 6)
        p.tube([(x * .8, -.588 + .026 * math.sin(t) * k, s * (.322 + .026 * math.cos(t) * k)) for t, k in ((-1.4, 1.2), (-.4, 1.05), (.7, 1), (1.8, .9), (3, .75), (4.3, .5))], .0075, NAVY, 5)
        at = (x, 0, z * s)
        p.lathe([(.016, -.470), ((NAVY, 1.05),), (.040, -.446), ((GOLD2, 1.),), (.064, -.440), ((GOLD, 1.06),), (.064, -.430), ((GOLD, 1.12),), (0, -.430)], 8, at)
        wax(p, at, .035, -.431, -.312, 7, [.022, .056, .024, .046, .024, .062, .026], .028, .030, .006)

def lantern_cap(p, r):
    p.lathe([(r * .55, CAP - .012), ((GOLD2, .9),), (r + .010, CAP - .006), ((GOLD, 1.05),), (r + .010, CAP + .018), ((NAVY, 1.12),), (r * .78, CAP + .030), ((NAVY, 1.18),), (.026, CAP + .070), ((GOLD, 1.06),), (.030, CAP + .082), ((GOLD, 1.1),), (0, CAP + .100)], 8)

def clover_lantern():
    p = Part('Clover_Lantern'); lantern_cap(p, .086)
    mid, r, n = (CAP + FOOT) / 2, .163, 10; h = (CAP - FOOT) / 2 + .004
    rows = [-1, -.86, -.45, 0, .45, .86, 1]; seq = []
    for k in rows:
        if seq: seq.append(((GREEN, 1.12, .22),))
        a = math.asin(max(-1, min(1, k * .88))); seq.append((r * math.cos(a), mid + h * k))
    p.lathe(seq, n)
    # -- a shining clover on both faces (across the arm, where the old pumpkin looked)
    def skin(x, y, d):                                     # onto the globe, a little off its flat sides
        k = max(-1, min(1, y / h)); rr = r * math.cos(math.asin(k * .88)); a = x / r; return V(math.cos(a) * (rr + .004) * d, mid + y, math.sin(a) * (rr + .004) * d)
    for d in (1, -1): clover(p, lambda x, y: skin(x, y, d), .112, GLOW, (d, 0, 0), 1., 1., math.pi / 4)
    return p.make([mat('Rooftop_Lights')])

def pumpkin_lantern():
    p = Part('Pumpkin_Lantern'); before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Models', 'Bedroom_Stuffs', 'Rooftop_Pole_Light.fbx'))
    new = [o for o in bpy.data.objects if o not in before]; bpy.context.view_layer.update(); o = next(o for o in new if o.name.startswith('Rooftop_Pole_Light_Part')); me = o.data; hook = Vector((-.54057, .00085, 2.30493))
    uv = me.uv_layers.active.data; lo, hi = 9, -9; faces = []
    for f in me.polygons:
        q = [o.matrix_world @ me.vertices[v].co - hook for v in f.vertices]
        if f.material_index != 2 or any(abs(v.y) > .28 for v in q): continue
        faces.append((q, [tuple(uv[l].uv) for l in f.loop_indices])); lo = min(lo, min(v.z for v in q)); hi = max(hi, max(v.z for v in q))
    k = (CAP - FOOT + .02) / (hi - lo); print('## the old pumpkin', len(faces), 'faces from', round(lo, 3), 'to', round(hi, 3), 'times', round(k, 3)); k = min(k, 1.15)
    mid = FOOT + .004 + (hi - lo) / 2 * k; top = mid + (hi - lo) / 2 * k; a = len(p.v); lantern_cap(p, .080)
    for v in p.v[a:]: v.z += top - CAP - .012              # (lower than the globe's: down onto the pumpkin, on a longer rod)
    p.tube([(0, top + .07, 0), (0, CAP + .085, 0)], .011, GOLD2, 6)
    for q, t in faces:
        i = len(p.v); p.v += [Vector((v.x * k, v.y * k, (v.z - (lo + hi) / 2) * k + mid)) for v in q]; p.f.append(list(range(i, i + len(q)))); p.m.append(1); p.c += [[1, 1, 1, 0]] * len(q)
        for j, a in enumerate(t): p.uv[i + j] = a
    for x in new: bpy.data.objects.remove(x, do_unlink=True)
    return p.make([mat('Rooftop_Lights'), mat('Bedroom_Set_1')])


def simple(name, build):
    p = Part(name); build(p); return p.make([mat('Rooftop_Lights')])

bpy.ops.wm.read_factory_settings(use_empty=True)
made = [bomb(), candle(), clover_lantern(), pumpkin_lantern(),
        simple('Lantern_Post', lambda p: (post(p, 0, 2.437), arm(p))), simple('Lantern_Hanging', hanging),
        # what it breaks into: the same three pieces as before, each round its own old middle
        simple('Lantern_Post_Low', lambda p: post(p, 0, 1.549, (0, .051, 0))), simple('Lantern_Arm', lambda p: arm(p, (.182, 2.325, 0))),
        simple('Lantern_Post_High', lambda p: post(p, 1.549, 2.437, (0, 2.004, 0)))]
for o in made:
    o.data.calc_loop_triangles(); v = [(-q.co.x, q.co.z, -q.co.y) for q in o.data.vertices]
    print('##', o.name, len(o.data.loop_triangles), 'triangles', [tuple(round(f(q[k] for q in v), 3) for k in range(3)) for f in (min, max)])
    o.select_set(True)
os.makedirs(OUT, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Rooftop_Lights.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', colors_type='SRGB', use_mesh_modifiers=False, use_triangles=True, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Rooftop_Lights.blend'), compress=True)

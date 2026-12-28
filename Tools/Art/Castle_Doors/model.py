"""Castle doors: the five door looks (leaf, moving parts, cracks), the frames, the skull door and the 13 broken pieces of
every look. One material, one atlas (paint.py; sizes in layout.py).
blender -b --factory-startup -P model.py ; writes Castle_Doors.blend and the game's FBX.
Front = Blender -Y = Unity +Z. A leaf's origin is the middle of its foot at its planks' front. Metres."""
import bpy, bmesh, math, os, sys, random
from mathutils import Vector, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import layout as L
REPO = os.path.abspath(os.path.join(HERE, '..', '..', '..')); OUT = os.path.join(REPO, 'Assets', 'Models', 'Castle_Doors'); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
rad, sin, cos = math.radians, math.sin, math.cos

def U(name, u, v):
    """The atlas place of a point u, v metres (or parts, for a colour strip) from a picture's lower left corner."""
    x, y, w, h = L.RECT[name]; W, H, ppm = L.PATCHES[name]; i = 1.0
    if ppm == 1: px, py = 4 + (w - 8) * u, 2 + (h - 4) * v
    else: px, py = u / W * w, v / H * h
    px, py = min(max(px, .5), w - .5), min(max(py, .5), h - .5)
    return ((x + px) / L.N, 1 - (y + h - py) / L.N)

class Place:
    """Where a flat part lies on the leaf: middle, turn (degrees, anticlockwise), scale."""
    def __init__(s, x=0, z=0, a=0, k=1): s.x, s.z, s.c, s.s, s.k = x, z, cos(rad(a)), sin(rad(a)), k
    def __call__(s, p): x, z = p[0] * s.k, p[1] * s.k; return (s.x + x * s.c - z * s.s, s.z + x * s.s + z * s.c)
HERE0 = Place()

def strips(n):       # a convex outline as rows of quads
    return [(i, i + 1, n - 2 - i, n - 1 - i) for i in range((n - 1) // 2)] if n % 2 == 0 else [(i, i + 1, n - 2 - i, n - 1 - i) for i in range(n // 2 - 1)] + [(n // 2 - 1, n // 2, n // 2 + 1)]
def inset(o, c):
    out = []; n = len(o)
    for i in range(n):
        a, b, d = Vector(o[i - 1]), Vector(o[i]), Vector(o[(i + 1) % n]); e, f = (b - a).normalized(), (d - b).normalized()
        n1, n2 = Vector((-e.y, e.x)), Vector((-f.y, f.x)); m = n1 + n2; k = m.dot(n1); out.append(tuple(b + m * (c / k)) if abs(k) > 1e-6 else tuple(b + n1 * c))
    return out

class M:
    def __init__(s): s.v = []; s.f = []; s.idx = {}
    def part(s): s.idx = {}; return s
    def vert(s, p):
        k = tuple(round(c, 6) for c in p)
        if k not in s.idx: s.idx[k] = len(s.v); s.v.append(Vector((p[0], -p[2], p[1])))      # leaf (x, z, d) -> Blender
        return s.idx[k]
    def face(s, pts, uvs):
        q = [s.vert(p) for p in pts]; keep = [i for i in range(len(q)) if q[i] != q[i - 1]]
        if len(set(q)) >= 3: s.f.append(([q[i] for i in keep], [uvs[i] for i in keep]))
    def slab(s, o, d0, d1, ch, front, edge, side, back=None, at=HERE0, quads=None, cap=True):
        """A flat plate: outline o (anticlockwise seen from the front), from d0 out to d1, its front edge cut by ch."""
        s.part(); n = len(o); inn = inset(o, ch) if ch else o; ring = lambda pts, d: [(*at(p), d) for p in pts]
        F, C, B = ring(inn, d1), ring(o, d1 - ch), ring(o, d0); name, fn = front
        for q in quads or strips(n): s.face([F[i] for i in q], [U(name, *fn(*inn[i])) for i in q])
        for i in range(n):
            j = (i + 1) % n; a, b = C[i], C[j]; dx, dz = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dz) or 1; up = -dx / l; v = .5 + .40 * up
            if ch: s.face([C[i], C[j], F[j], F[i]], [U(edge, .1, v - .08), U(edge, .9, v - .08), U(edge, .9, v + .08), U(edge, .1, v + .08)])
            s.face([B[i], B[j], C[j], C[i]], [U(side, .1, v - .10), U(side, .9, v - .10), U(side, .9, v + .10), U(side, .1, v + .10)])
        if cap:
            for q in quads or strips(n):
                q = list(reversed(q))
                if back: s.face([B[i] for i in q], [U(back[0], *back[1](*o[i])) for i in q])
                else: s.face([B[i] for i in q], [U(side, .2 + .6 * (k % 2), .15 + .2 * (k // 2)) for k, i in enumerate(q)])
        return s
    def box(s, x0, x1, z0, z1, d0, d1, sw, ch=0, edge=None):
        return s.slab([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], d0, d1, ch, (sw, lambda x, z: (.2 + .6 * (x > (x0 + x1) / 2), .35 + .5 * (z > (z0 + z1) / 2))), edge or sw, sw)
    def tube(s, path, r, sides, sw, closed=False, caps=False, m=None):
        """A round bar along path; the light on it is painted by which way each side looks."""
        s.part(); P = [Vector((p[0], -p[2], p[1])) for p in path]; n = len(P); rings = []; prev = None
        for i in range(n):
            a = P[i - 1] if i or closed else P[i]; b = P[(i + 1) % n] if i < n - 1 or closed else P[i]; t = (b - a).normalized()
            if prev is None: u = t.orthogonal().normalized()
            else: u = (prev - t * prev.dot(t)).normalized()
            prev = u; w = t.cross(u); rings.append([(P[i] + (u * cos(2 * math.pi * k / sides) + w * sin(2 * math.pi * k / sides)) * r, u * cos(2 * math.pi * k / sides) + w * sin(2 * math.pi * k / sides)) for k in range(sides)])
        back = lambda q: (q.x, q.z, -q.y); shift = 0
        if closed:                                   # the last ring meets the first one turned a little: join the nearest
            shift = min(range(sides), key=lambda k: sum((rings[-1][j][1] - rings[0][(j + k) % sides][1]).length for j in range(sides)))
        for i in range(n if closed else n - 1):
            A, B = rings[i], rings[(i + 1) % n]; sh = shift if closed and i == n - 1 else 0
            for k in range(sides):
                q = [A[k], A[(k + 1) % sides], B[(k + 1 + sh) % sides], B[(k + sh) % sides]]
                s.face([back(p) for p, _ in q], [U(sw, .1 + .8 * (j in (2, 3)), .5 + .44 * nn.z) for j, (_, nn) in enumerate(q)])
        if caps:
            for R, flip in ((rings[0], True), (rings[-1], False)):
                pts = [back(p) for p, _ in R]; pts = pts[::-1] if flip else pts
                for q in strips(sides): s.face([pts[i] for i in q], [U(sw, .3 + .1 * i, .55) for i in q])
        return s
    def dome(s, x, z, d, r, h, n=8):
        s.part(); R = [(x + r * cos(2 * math.pi * k / n), z + r * sin(2 * math.pi * k / n)) for k in range(n)]; T = [(x + r * .62 * cos(2 * math.pi * k / n), z + r * .62 * sin(2 * math.pi * k / n)) for k in range(n)]
        f = lambda q: U('stud', .03 + (q[0] - x) * .026 / r, .03 + (q[1] - z) * .026 / r)
        for k in range(n):
            j = (k + 1) % n; s.face([(*R[k], d + h * .35), (*R[j], d + h * .35), (*T[j], d + h), (*T[k], d + h)], [f(R[k]), f(R[j]), f(T[j]), f(T[k])]); s.face([(*R[k], d - .002), (*R[j], d - .002), (*R[j], d + h * .35), (*R[k], d + h * .35)], [U('gold_side', .1, .3), U('gold_side', .9, .3), U('gold_side', .9, .6), U('gold_side', .1, .6)])
        for q in strips(n): s.face([(*T[i], d + h) for i in q], [f(T[i]) for i in q])
        return s
    def gem(s, x, z, d, rx, rz, h, sw=None):
        s.part(); o = [(-1, 0), (0, -1), (1, 0), (0, 1)]; c = (x, z, d + h)
        for i in range(4):
            a, b = o[i], o[(i + 1) % 4]; v = {0: .30, 1: .12, 2: .60, 3: .92}[i]
            uv = [U('gem', .045 + a[0] * .042, .045 + a[1] * .042), U('gem', .045 + b[0] * .042, .045 + b[1] * .042), U('gem', .045, .045)] if sw is None else [U(sw, .2, v)] * 3
            s.face([(x + a[0] * rx, z + a[1] * rz, d), (x + b[0] * rx, z + b[1] * rz, d), c], uv)
        return s
    def make(s, name, pivot=(0, 0, 0), turned=False, smooth=40):
        piv = Vector((pivot[0], -pivot[2], pivot[1])); co = [v - piv for v in s.v]
        if turned: co = [Vector((-v.x, -v.y, v.z)) for v in co]                                 # the broken pieces look the other way (see DROPS)
        me = bpy.data.meshes.new(name); me.from_pydata(co, [], [f for f, _ in s.f]); me.update(); l = me.uv_layers.new(name='UVMap')
        for p, (_, us) in zip(me.polygons, s.f):
            for i, li in enumerate(p.loop_indices): l.data[li].uv = us[i]
            p.use_smooth = True
        me.materials.append(MAT); me.set_sharp_from_angle(angle=rad(smooth)); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        o.location = piv; MADE.append(o); return o
MADE = []
MAT = bpy.data.materials.new('Castle_Door_Mat'); MAT.use_nodes = True
def dress():
    nt = MAT.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); img = lambda f: bpy.data.images.load(os.path.join(HERE, 'Textures', f))
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = img('Castle_Door.png'); nt.links.new(t.outputs[0], b.inputs['Base Color'])
    n = nt.nodes.new('ShaderNodeTexImage'); n.image = img('Castle_Door_Normal.png'); n.image.colorspace_settings.name = 'Non-Color'; m = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0], m.inputs['Color']); nt.links.new(m.outputs[0], b.inputs['Normal'])
    g = nt.nodes.new('ShaderNodeTexImage'); g.image = img('Castle_Door_Glow.png'); nt.links.new(g.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.2; b.inputs['Roughness'].default_value = .75
dress()

# ================================================================ the leaves
TONE = {'lucky': 'honey', 'forgotten': 'chestnut', 'wc': 'honey', 'abyss': 'cherry', 'royal': 'walnut', 'plain': 'plain'}
GAP, CH, BACK = .003, .008, -.044
def wood(kind, mirror=False, bare=False): x0 = L.WOOD_BOX[kind][0]; return (('bare_' if bare else 'wood_') + kind, (lambda x, z: (abs(x) - x0, z - L.Z0)) if mirror else (lambda x, z: (x - x0, z - L.Z0)))
def glowline(m, x, z0, z1, w, sw, d):
    m.part().face([(x - w, z0, d), (x + w, z0, d), (x + w, z1, d), (x - w, z1, d)], [U(sw, .1, .1), U(sw, .1, .9), U(sw, .9, .9), U(sw, .9, .1)])
def boards(m, kind, glow=(), side=1):
    t = TONE[kind]; J = [side * j for j in L.JOINTS[kind]]; J.sort(); f = wood(kind, side < 0)
    for a, b in zip(J, J[1:]):
        m.slab([(a + GAP * (a > J[0]), L.Z0), (b - GAP * (b < J[-1]), L.Z0), (b - GAP * (b < J[-1]), L.Z1), (a + GAP * (a > J[0]), L.Z1)], -.026, 0, CH, f, t + '_edge', t + '_side', cap=False)
    m.box(J[0], J[-1], L.Z0, L.Z1, BACK, -.024, t + '_gap')
    for x in J[1:-1]:
        lit = any(abs(abs(x) - g) < .001 for g in glow); glowline(m, x, L.Z0 + .002, L.Z1 - .002, .0045, 'amber' if lit else t + '_gap', -.010)
def along(m, a, b, w, d0, d1, name, sw, u=(0, 1), ch=.006, cut=(0, 0)):
    """A strap from a to b. cut: how far each end's lower corner is drawn in."""
    dx, dz = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dz); W, H, _ = L.PATCHES[name]
    m.slab([(-l / 2, -w / 2), (l / 2, -w / 2), (l / 2, w / 2), (-l / 2, w / 2)], d0, d1, ch, (name, lambda x, z: ((u[0] + (u[1] - u[0]) * (x / l + .5)) * W, (z / w + .5) * H)), sw + '_edge', sw + '_side', cap=False, at=Place((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, math.degrees(math.atan2(dz, dx))))
def curve(a, b, sag): return lambda t: Vector((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t - sag * 4 * t * (1 - t)))
def link(m, c, ang, face, d, sw, k=1, seg=3, sides=5):
    """One link: middle c, along ang, turned about its own length by face (0 = flat on the door)."""
    a, b, r = .067 * k, .038 * k, .0172 * k; s = a - b; pts = []
    for sx in (1, -1): pts += [(sx * s + b * cos(h) * sx, b * sin(h) * sx) for h in [rad(-90 + 180 * i / seg) for i in range(seg + 1)]]
    ca, sa, cf, sf = cos(ang), sin(ang), cos(face), sin(face)
    m.tube([(c[0] + x * ca - y * cf * sa, c[1] + x * sa + y * cf * ca, d + y * sf) for x, y in pts], r, sides, sw, closed=True)
def chain(m, f, n, d, sw, first=0, t0=0, t1=1, **kw):
    """n links along the curve f, each a pitch from the next (by its real length)."""
    S = [f(t0 + (t1 - t0) * i / 200) for i in range(201)]; run = [0]
    for p, q in zip(S, S[1:]): run.append(run[-1] + (q - p).length)
    def at(l): i = min(max(next((k for k, r in enumerate(run) if r >= l), 200), 1), 200); return S[i - 1].lerp(S[i], (l - run[i - 1]) / max(run[i] - run[i - 1], 1e-9)), S[i] - S[i - 1]
    for i in range(n):
        c, t = at(run[-1] * (i + .5) / n); link(m, c, math.atan2(t.y, t.x), rad(8 if (i + first) % 2 == 0 else 72), d, sw, **kw)
def padlock(m, name, sw, metal, x=0, z=0, d=0, a=0, k=1, seg=6):
    """Its hook's top is at x, z; it hangs under it."""
    P = Place(x, z, a, k); arc = [(.052 * cos(rad(180 - 180 * i / seg)), -.052 + .052 * sin(rad(180 - 180 * i / seg))) for i in range(seg + 1)]
    m.tube([(*P(p), d) for p in [(-.052, -.115)] + arc + [(.052, -.115)]], .0145 * k, 6, sw)
    w, h, c = .102, .092, .022; o = [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]
    m.slab([(q[0], q[1] - .192) for q in o], d - .032 * k, d + .036 * k, .009, (name, lambda u, v: (u + .11, v + .192 + .10)), metal + '_edge', metal + '_side', at=P, quads=[(0, 1, 2, 7), (7, 2, 3, 6), (6, 3, 4, 5)])
def horseshoe(m, at, d0, d1, stations=None, ch=.007):
    R, r = L.SHOE_R; mid = (R + r) / 2; h = (R - r) / 2; S = []                                   # outer and inner points, left foot round to the right
    arm = [(-.234, .204, -.118, .222), (-mid * .915 - h, .150, -mid * .915 + h, .156), (-R, .03, -r, .03)]
    S += arm + [(R * cos(rad(q)), R * sin(rad(q)), r * cos(rad(q)), r * sin(rad(q))) for q in (201, 227, 253, 279, 305, 331)] + [(-a, b, -c, e) for a, b, c, e in reversed(arm)]
    S = [S[i] for i in stations] if stations else S; m.part(); n = len(S); f = lambda q: U('horseshoe', q[0] + .23, q[1] + .225)
    P = [(Vector(q[:2]), Vector(q[2:])) for q in S]; I = [((a + (b - a).normalized() * ch), (b + (a - b).normalized() * ch)) for a, b in P]; W = lambda q, d: (*at(q), d)
    for i in range(n - 1):
        (a, b), (c, e), (A, B), (C, E) = P[i], P[i + 1], I[i], I[i + 1]
        m.face([W(A, d1), W(C, d1), W(E, d1), W(B, d1)], [f(A), f(C), f(E), f(B)])
        out = (c - a).normalized(); v = .5 - .4 * out.x                                              # light on the edges that look up
        g = lambda k, s_: [U('gold_' + s_, .1, k - .08), U('gold_' + s_, .9, k - .08), U('gold_' + s_, .9, k + .08), U('gold_' + s_, .1, k + .08)]
        m.face([W(a, d1 - ch), W(c, d1 - ch), W(C, d1), W(A, d1)], g(v, 'edge')); m.face([W(e, d1 - ch), W(b, d1 - ch), W(B, d1), W(E, d1)], g(1 - v, 'edge'))
        m.face([W(a, d0), W(c, d0), W(c, d1 - ch), W(a, d1 - ch)], g(v, 'side')); m.face([W(e, d0), W(b, d0), W(b, d1 - ch), W(e, d1 - ch)], g(1 - v, 'side')); m.face([W(a, d0), W(b, d0), W(e, d0), W(c, d0)], g(.2, 'side'))
    for (a, b), (A, B), rev in ((P[0], I[0], False), (P[-1], I[-1], True)):
        for q in ([W(a, d0), W(a, d1 - ch), W(b, d1 - ch), W(b, d0)], [W(a, d1 - ch), W(A, d1), W(B, d1), W(b, d1 - ch)]): m.face(q[::-1] if rev else q, [U('gold_edge', .2, .85)] * 4)
def leaflet(m, at, ln, wd, d, h):
    m.part(); T = (0, .22, .5, .78, 1); W = [0, .82, 1, .62, 0]
    for i in range(4):
        z0, z1, a, b = T[i] * ln, T[i + 1] * ln, W[i] * wd, W[i + 1] * wd; H = lambda i: d + h * (.45 if i in (0, 4) else 1); q = lambda x, z, dd: (*at((x, z)), dd)
        m.face([q(-a, z0, d), q(0, z0, H(i)), q(0, z1, H(i + 1)), q(-b, z1, d)], [U('leaf_a', .1, .2 + .7 * T[i]), U('leaf_a', .5, .3 + .7 * T[i]), U('leaf_a', .5, .3 + .7 * T[i + 1]), U('leaf_a', .1, .2 + .7 * T[i + 1])])
        m.face([q(0, z0, H(i)), q(a, z0, d), q(b, z1, d), q(0, z1, H(i + 1))], [U('leaf_b', .5, .3 + .7 * T[i]), U('leaf_b', .9, .2 + .7 * T[i]), U('leaf_b', .9, .2 + .7 * T[i + 1]), U('leaf_b', .5, .3 + .7 * T[i + 1])])
def carving(m, c, a, size, d=0):
    """A sprig: a stem, a leaf at its end and one on either side."""
    def sub(x, z, turn, k=1):
        p, q = Place(c[0], c[1], a), Place(x * size, z * size, turn); return lambda v: p(q(v))
    leaflet(m, sub(0, -.02, 0), .52 * size, .150 * size, d + .0005, .016 * size / .3); leaflet(m, sub(-.02, -.16, 46), .44 * size, .125 * size, d + .0005, .014 * size / .3); leaflet(m, sub(.02, -.16, -46), .44 * size, .125 * size, d + .0005, .014 * size / .3)
    q = sub(0, 0, 0); m.part(); w = .020 * size
    m.face([(*q((-w, -.50 * size)), d + .001), (*q((0, -.50 * size)), d + .009), (*q((0, .02 * size)), d + .009), (*q((-w, .02 * size)), d + .001)], [U('leaf_a', .2, .3)] * 4); m.face([(*q((0, -.50 * size)), d + .009), (*q((w, -.50 * size)), d + .001), (*q((w, .02 * size)), d + .001), (*q((0, .02 * size)), d + .009)], [U('leaf_b', .2, .3)] * 4)
def chevron(m, x, z, w, t, d0, d1, sw, ch=.004):
    h = w * .62; o = [(-w, h + t), (-w, h), (0, 0), (w, h), (w, h + t), (0, t)]
    m.slab(o, d0, d1, ch, (sw, lambda u, v: (.5 + .4 * u / w, .2 + .6 * v / (h + t))), sw + '_side' if sw == 'ivory' else 'moon_lip', sw + '_side' if sw == 'ivory' else 'moon', at=Place(x, z), quads=[(0, 1, 2, 5), (2, 3, 4, 5)], cap=False)
def warning(m, x, z, w, d, sw, t=None):
    t = t or w * .56
    for i in (0, 1): chevron(m, x, z + (.0 if i else w * .98) - w * .80, w, t, d - .001, d + .007, sw)
def ring(m, x, z, r, wire, d, sw, a=0, n=14, sides=6):
    """Hangs from x, z."""
    m.tube([(x + r * sin(rad(a + 360 * i / n)), z - r + r * cos(rad(a + 360 * i / n)), d + .012 * (1 - cos(rad(360 * i / n))) / 2) for i in range(n)][::-1], wire, sides, sw, closed=True)

def crack(m, pts, w, d=0, glow=None, lip=.008, edge='pale'):
    """A split in the boards: a dark opening between two torn, pale edges that stand up a little. w: width at each point."""
    m.part(); P = [Vector(p) for p in pts]; n = len(P); N = []
    for i in range(n):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized(); N.append(Vector((-t.y, t.x)))
    rnd = random.Random(int(abs(pts[0][0]) * 1000) + int(pts[0][1] * 1000)); wl = [q * (.35 + .5 * rnd.random()) for q in w]; wr = [a - b for a, b in zip(w, wl)]
    pick = lambda a, b, k: tuple(a + b * k)
    Lp = [(pick(P[i], N[i], wl[i]), pick(P[i], N[i], wl[i] + lip * (.6 + .8 * rnd.random()) * (w[i] > 0))) for i in range(n)]; Rp = [(pick(P[i], N[i], -wr[i]), pick(P[i], N[i], -wr[i] - lip * (.6 + .8 * rnd.random()) * (w[i] > 0))) for i in range(n)]
    hi, lo, fl = d + .0065, d + .0006, d + .0014
    up = P[0].y < P[-1].y                                                                        # N points left of the way it runs
    def put(q, uv): m.face(q if True else q[::-1], uv)
    for i in range(n - 1):
        a, b = i, i + 1; k = lambda sw, v0, v1: [U(sw, .1, v0), U(sw, .1, v1), U(sw, .9, v1), U(sw, .9, v0)]
        put([(*Rp[a][0], fl), (*Rp[b][0], fl), (*Lp[b][0], fl), (*Lp[a][0], fl)], k(glow or 'crack', .15, .85) if not glow else [U('crack', .5, .5)] * 4)
        put([(*Rp[a][1], lo), (*Rp[b][1], lo), (*Rp[b][0], hi), (*Rp[a][0], hi)], [U(edge, .1, .9), U(edge, .9, .9), U(edge, .9, .55), U(edge, .1, .55)])
        put([(*Rp[a][0], hi), (*Rp[b][0], hi), (*Rp[b][0], fl), (*Rp[a][0], fl)], [U(edge, .1, .15), U(edge, .9, .15), U(edge, .9, .02), U(edge, .1, .02)])
        put([(*Lp[a][0], hi), (*Lp[b][0], hi), (*Lp[b][1], lo), (*Lp[a][1], lo)], [U(edge, .1, .60), U(edge, .9, .60), U(edge, .9, .95), U(edge, .1, .95)])
        put([(*Lp[a][0], fl), (*Lp[b][0], fl), (*Lp[b][0], hi), (*Lp[a][0], hi)], [U(edge, .1, .02), U(edge, .9, .02), U(edge, .9, .15), U(edge, .1, .15)])
        if glow:
            c = lambda i, s_: tuple(P[i] + N[i] * (s_ * w[i] * .20 + (wl[i] - wr[i]) / 2)); put([(*c(a, -1), fl + .0008), (*c(b, -1), fl + .0008), (*c(b, 1), fl + .0008), (*c(a, 1), fl + .0008)], [U(glow, .1, .3), U(glow, .9, .3), U(glow, .9, .7), U(glow, .1, .7)])
def widths(n, w): return [0 if i in (0, n - 1) else w * (.75 + .5 * ((i * 7) % 3) / 2) for i in range(n)]
CRACKS = {                                          # the first, second and third split; the third also widens the others
    'lucky': ([(.515, .730), (.420, .690), (.385, .610), (.290, .575), (.250, .500), (.165, .470)], [(.225, 1.560), (.165, 1.470), (.215, 1.370), (.155, 1.270), (.190, 1.160), (.150, 1.060)],
              [(-.455, .360), (-.375, .470), (-.420, .570), (-.330, .690), (-.385, .800), (-.330, .930)]),
    'forgotten': ([(.515, .735), (.430, .690), (.390, .600), (.300, .575), (.265, .505), (.175, .480)], [(.150, 1.860), (.085, 1.740), (.165, 1.600), (.080, 1.470), (.150, 1.330), (.095, 1.200)],
                  [(.200, .400), (.285, .330), (.255, .240), (.350, .160), (.330, .060)]),
    'wc': ([(.505, .545), (.420, .500), (.385, .410), (.290, .385), (.255, .310), (.165, .290)], [(-.250, 1.840), (-.190, 1.730), (-.265, 1.610), (-.195, 1.490), (-.250, 1.370), (-.205, 1.250)],
           [(-.480, .660), (-.385, .600), (-.420, .490), (-.310, .410), (-.340, .290), (-.245, .190)]),
    'abyss': ([(.520, 1.060), (.435, 1.010), (.415, .920), (.330, .870), (.310, .790)], [(-.520, .990), (-.420, .930), (-.440, .830), (-.340, .770), (-.360, .670), (-.285, .600)],
              [(.250, 1.860), (.190, 1.780), (.235, 1.690), (.165, 1.610), (.190, 1.520)]),
    'royal': ([(1.040, 1.050), (.910, .990), (.880, .890), (.760, .850), (.720, .760), (.600, .720)], [(-.540, 1.880), (-.470, 1.790), (-.520, 1.700), (-.430, 1.620), (-.450, 1.560)],
              [(-.150, .440), (-.215, .340), (-.140, .240), (-.205, .140), (-.160, .040)])}
GLOWING = {'forgotten': 'amber', 'royal': 'amber', 'abyss': 'violet'}
def cracks(kind, name):
    for stage in (1, 2, 3):
        m = M(); one, two, three = CRACKS[kind]; d = .0032 if kind == 'wc' else 0; crack(m, one, widths(len(one), .012 if stage < 3 else .019), d)
        if stage > 1: crack(m, two, widths(len(two), .020 if stage < 3 else .038), d, glow=GLOWING.get(kind) if stage == 3 else None)
        if stage > 2: crack(m, three, widths(len(three), .020), d)
        m.make(f'{name}_Cracks_{stage}')

# ---- 01 and 04, Lucky
def green(m, x, z, a=0, w=1.056, d1=.028):
    W, H, _ = L.PATCHES['strap_green']; m.slab([(-w / 2, -.084), (w / 2, -.084), (w / 2, .084), (-w / 2, .084)], -.001 if d1 < .03 else -.018, d1 if d1 < .03 else .018, .005, ('strap_green', lambda u, v: (u + W / 2, (v / .168 + .5) * H)), 'gold_edge', 'gold_side', at=Place(x, z, a))
m = M(); boards(m, 'lucky'); green(m, 0, L.STRAP_Z[1]); horseshoe(m, Place(*L.SHOE), -.001, .036)
for z in (L.COIN[1] - L.COIN_R - .004, L.COIN[1] + L.COIN_R + .004): m.box(L.COIN[0] - .010, L.COIN[0] + .010, z - .011, z + .011, -.001, .040, 'gold_side', .004, 'gold_edge')
def bracket(m, x, z, w=.082, h=.105, clip=.040):
    m.slab([(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)], -.001, .016, .006, ('slate_edge', lambda u, v: (.3 + .4 * (u > 0), .30 + .25 * (v > 0))), 'slate_edge', 'slate_side', at=Place(x, z + .012), cap=False)
    m.box(x - clip / 2, x + clip / 2, z - clip * .62, z + clip * .55, .010, .048, 'gold_face', .008, 'gold_edge')
bracket(m, *L.RING); m.make('Lucky_Leaf')
m = M(); green(m, 0, L.STRAP_Z[0]); m.make('Lucky_Strap', (-.46, L.STRAP_Z[0], 0))
m = M(); n = 16; o = [(L.COIN_R * cos(rad(360 * k / n + 11.25)), L.COIN_R * sin(rad(360 * k / n + 11.25))) for k in range(n)]; o = o[-3:] + o[:-3]; cx, cz = L.COIN; k = .096 / L.COIN_R
m.slab(o, -.011, .011, .004, ('coin_clover', lambda x, z: (.1 + x * k, .1 + z * k)), 'coin_rim', 'coin_rim', ('coin_skull', lambda x, z: (.1 - x * k, .1 + z * k)), at=Place(cx, cz)); m.make('Lucky_Coin', (cx, cz, 0)).location.y = -.026
m = M(); x, z = L.RING; ring(m, x, z + .004, .084, .0135, .030, 'tube_slate'); m.make('Lucky_Ring', (x, z, .030)); cracks('lucky', 'Lucky')

# ---- 02, Forgotten
def hinge(m, z, x0=-.5335, l=.50, k=1):
    W, H, _ = L.PATCHES['hinge']; h = .059 * k; a, b = x0 + .030, x0 + l
    m.slab([(a, z - h), (b - .10 * k, z - h), (b - .10 * k + .001, z - h * 1.28), (b, z), (b - .10 * k + .001, z + h * 1.28), (b - .10 * k, z + h), (a, z + h)], -.001, .017, .005, ('hinge', lambda x, v: ((x - a) / (b - a) * W, (v - z) / (h * 1.28) * H / 2 * .98 + H / 2)), 'blue_edge', 'blue_side', cap=False, quads=[(0, 1, 5, 6), (1, 2, 3, 4), (1, 4, 5)])
    m.tube([(x0 + .030, z + q, .012) for q in (-.105 * k, -.036 * k, -.034 * k, .034 * k, .036 * k, .105 * k)], .026, 8, 'knuckle', caps=True)
def bolts(m, kind, r=.030):
    for q in L.CHAIN[kind][:2]: m.dome(*q, 0, r, .026)
def lockup(kind, name, n, d, tube, face, metal, hook):
    a, b, sag = L.CHAIN[kind]; f = curve(a, b, sag); mid = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2); m = M(); chain(m, f, n, d, tube, t0=.012, t1=.988); m.make(name + '_Chain', (*mid, 0))
    x, tilt = L.LOCK[kind]; z = f((x - a[0]) / (b[0] - a[0])).y; m = M(); padlock(m, face, hook, metal, x, z + .034, d + .014); m.make(name + '_Lock', (x, z + .034, d + .014)); print('## lock', name, round(x, 3), round(z + .034, 3), 'tilt', tilt)
m = M(); boards(m, 'forgotten', glow=(.106,)); [hinge(m, z) for z in L.HINGE_Z]; [carving(m, *c) for c in L.CARVE]; bolts(m, 'forgotten'); m.make('Forgotten_Leaf')
lockup('forgotten', 'Forgotten', 11, .054, 'tube_steel', 'lock', 'gold', 'tube_gold'); cracks('forgotten', 'Forgotten')

# ---- 03, the W.C.
def moon(m, c, r, d):
    n = 8; O = [rad(62 + 236 * i / n) for i in range(n + 1)]; m.part(); q = Vector((r * .42, r * .10)); R2 = r * .80
    P = [(Vector((r * cos(t), r * sin(t))), None) for t in O]; inner = []
    a0, a1 = P[0][0] - q, P[-1][0] - q; s0, s1 = math.atan2(a0.y, a0.x), math.atan2(a1.y, a1.x) + 2 * math.pi
    inner = [q + Vector((cos(s0 + (s1 - s0) * i / n), sin(s0 + (s1 - s0) * i / n))) * (a0.length + (a1.length - a0.length) * i / n) for i in range(n + 1)]
    for i in range(n):
        A, B, C, D = P[i][0], P[i + 1][0], inner[i + 1], inner[i]; w = lambda v, dd: (c[0] + v.x, c[1] + v.y, dd)
        m.face([w(A, d), w(B, d), w(C, d), w(D, d)], [U('moon', .1, .9 - .8 * i / n), U('moon', .1, .8 - .8 * i / n), U('moon', .9, .8 - .8 * i / n), U('moon', .9, .9 - .8 * i / n)])
        k = 1.085; m.face([w(A * k, d), w(B * k, d), w(B, d), w(A, d)], [U('moon_lip', .1, .15 + .75 * (O[i] > rad(170)))] * 4)
def signboard(m, x, z, a, d0, d1, k=1):
    W, H, _ = L.PATCHES['sign']; w, h = .230 * k, .085 * k; o = [(-w, -h + .010), (-w + .012, -h), (w - .03, -h), (w, -h + .014), (w - .010, .012), (w, h - .008), (w - .014, h), (-w + .02, h), (-w, h - .012), (-w + .011, .0)]
    m.slab(o, d0, d1, .006, ('sign', lambda u, v: (u / k + W / 2, v / k + H / 2)), 'pale', 'ivory_side', at=Place(x, z, a), quads=[(0, 1, 2, 3), (0, 3, 4, 9), (9, 4, 5, 8), (8, 5, 6, 7)])
WCB = [((-.5300, -.3480, .034, .018), (-.5050, -.3050, 1.808, 1.846), .000), ((-.3440, -.1180, .009, .020), (-.3000, -.0890, 1.866, 1.880), .003), ((-.1140, .1010, .014, .008), (-.0850, .1210, 1.888, 1.876), -.002),
       ((.1050, .3330, .010, .022), (.1250, .3150, 1.858, 1.872), .003), ((.3370, .5290, .030, .012), (.3190, .5290, 1.852, 1.826), .000)]
def crooked(m):
    f = wood('wc')
    for (a, b, za, zb), (c, e, zc, ze), d in WCB: m.slab([(a, za), (b, zb), (e, ze), (c, zc)], -.026, d, CH, f, 'honey_edge', 'honey_side', cap=False)
    m.box(-L.HW, L.HW, L.Z0, L.Z1, BACK, -.012, 'honey_gap')
def rollholder(m, x, z, d0=0):
    m.box(x - .072, x + .072, z + .046, z + .084, d0 - .001, d0 + .014, 'gold_face', .005, 'gold_edge')
    for s in (-1, 1): m.box(x + s * .070 - .008, x + s * .070 + .008, z - .014, z + .076, d0 + .004, d0 + .064, 'gold_side', .004, 'gold_edge')
def roll(m, x, z, d, k=1):
    r, w, n = .044 * k, .050 * k, 10; R = [(z + r * sin(2 * math.pi * i / n), d + r * cos(2 * math.pi * i / n)) for i in range(n)]; m.part()
    for i in range(n):
        j = (i + 1) % n; v = lambda t: .5 + .46 * (t[0] - z) / r; m.face([(x - w, *R[i]), (x + w, *R[i]), (x + w, *R[j]), (x - w, *R[j])], [U('paper_roll', .1, v(R[i])), U('paper_roll', .9, v(R[i])), U('paper_roll', .9, v(R[j])), U('paper_roll', .1, v(R[j]))])
    for sx in (-1, 1):
        for q in strips(n): m.face([(x + sx * w, *R[i]) for i in (q if sx > 0 else q[::-1])], [U('paper_side', .3, .5)] * len(q))
    h = .135 * k; b = w * .94; o = [(-b, -h), (-b * .5, -h + .016), (0, -h - .002), (b * .5, -h + .014), (b, -h), (b, 0), (0, 0), (-b, 0)]
    m.slab(o, d + r - .003, d + r + .003, 0, ('paper', lambda u, v: (u + .06, .20 + v * 1.1)), 'paper_side', 'paper_side', at=Place(x, z), quads=[(0, 1, 6, 7), (1, 2, 6), (2, 3, 6), (3, 4, 5, 6)])
m = M(); crooked(m); moon(m, L.MOON[:2], L.MOON[2], .0065); signboard(m, *L.SIGN, -.001, .024); rollholder(m, *L.ROLL); bolts(m, 'wc', .027)
for x, z in ((-.445, 1.735), (.445, 1.745), (-.450, .150), (.440, .125)): m.dome(x, z, .002, .022, .015)
m.make('WC_Leaf'); m = M(); x, z = L.ROLL; roll(m, x, z, .050, 1.18); m.make('WC_Roll', (x, z, .050)); m = M(); warning(m, *L.WARN['wc'], .092, .004, 'carved'); m.make('WC_Chevrons', (*L.WARN['wc'], 0))
lockup('wc', 'WC', 11, .056, 'tube_rust', 'lock_old', 'gold', 'tube_old'); cracks('wc', 'WC')

# ---- 05, Royal (one leaf mesh, two halves)
def shieldlock(m, x, z, d, k=1, a=0):
    """x, z: its hook's top."""
    P = Place(x, z, a, k); top = -.058; o = [(-.195, .222), (-.195, -.02), (-.180, -.098), (-.142, -.158), (-.080, -.205), (0, -.234), (.080, -.205), (.142, -.158), (.180, -.098), (.195, -.02), (.195, .222)]; off = top - .222
    m.tube([(*P(p), d) for p in [(-.058, top - .02)] + [(.058 * cos(rad(180 - 30 * i)), -.058 + .058 * sin(rad(180 - 30 * i))) for i in range(7)] + [(.058, top - .02)]], .0150 * k, 6, 'tube_steel')
    m.slab([(u, v + off) for u, v in o], d - .026 * k, d + .030 * k, .012 * k, ('shield', lambda u, v: (u + .21, v - off + .235)), 'gold_edge', 'gold_side', at=P, quads=[(i, i + 1, 9 - i, 10 - i) for i in range(4)] + [(4, 5, 6)])
m = M(); rx, rz, rr = L.RRING
for s in (1, -1):
    boards(m, 'royal', side=s)
    for i, (a, b) in enumerate(L.DIAG):
        a, b = (s * a[0], a[1]), (s * b[0], b[1])
        if s > 0: a, b = b, a
        u = (0, 1) if i == 0 else ((.34, 1) if s > 0 else (0, .66)); along(m, a, b, .124, -.001, .024, 'strap_slate', 'slate', u)
    bracket(m, s * rx, rz, .125, .125, .058); ring(m, s * rx, rz + .004, rr, .0200, .040, 'tube_slate', n=16); m.box(s * .394 - .030, s * .394 + .030, rz - 2 * rr - .028, rz - 2 * rr + .044, .012, .078, 'gold_face', .009, 'gold_edge')
glowline(m, 0, L.Z0, L.Z1, .0042, 'amber', -.012)
m.box(-.006, .006, L.Z0, L.Z1, BACK, -.018, 'walnut_gap')
m.part().face([(-1.055, .0062, .0010), (1.055, .0062, .0010), (1.055, .0150, .0010), (-1.055, .0150, .0010)], [U('amber', .1, .1), U('amber', .9, .1), U('amber', .9, .9), U('amber', .1, .9)])
m.make('Royal_Leaf')
TOP = rz - 2 * rr - .002; m = M()
for s in (-1, 1): chain(m, curve((s * .372, TOP), (s * .040, TOP - .024), .030), 4, .056, 'tube_steel', first=0 if s < 0 else 0)
m.make('Royal_Chain', (0, TOP, 0)); m = M(); shieldlock(m, 0, TOP + .012, .058); m.make('Royal_Lock', (0, TOP + .012, .058)); print('## royal chain top', TOP); cracks('royal', 'Royal')

# ---- 06, Abyss
m = M(); boards(m, 'abyss'); xa, za, xb, zb = L.XARM; along(m, (-xa, za), (xb, zb), .124, -.001, .019, 'strap_iron', 'iron'); along(m, (-xb, zb), (xa, za), .124, -.001, .027, 'strap_iron', 'iron')
for pts in ([(.085, 1.890), (.030, 1.790), (.095, 1.660), (.030, 1.540), (.075, 1.420), (-.010, 1.300), (.015, 1.200)], [(-.085, .780), (-.040, .680), (-.130, .560), (-.095, .450), (-.185, .330), (-.165, .230)]): crack(m, pts, widths(len(pts), .030), glow='violet', lip=.007, edge='violet_edge')
bolts(m, 'abyss'); m.make('Abyss_Leaf'); m = M(); warning(m, *L.WARN['abyss'], .092, 0, 'ivory'); m.make('Abyss_Chevrons', (*L.WARN['abyss'], 0))
lockup('abyss', 'Abyss', 11, .078, 'tube_steel', 'lock_old', 'gold', 'tube_old'); cracks('abyss', 'Abyss')

# ================================================================ the frames: their front is d 0, the leaf stands behind it
def posts(m, x0, x1, top, d0, d1, name, sw, z0=0, both=False):
    W, H, _ = L.PATCHES[name]
    for s in (-1, 1):
        a, b = sorted((s * x0, s * x1)); f = (name, lambda x, z, a=a, b=b: ((z - z0) / (top - z0) * W, H - (x - a) / (b - a) * H)); m.slab([(a, z0), (b, z0), (b, top), (a, top)], d0, d1, .009, f, sw + '_edge', sw + '_side', f if both else None)
def lintel(m, half, z0, z1, d0, d1, both=False, name='lintel'):
    W, H, _ = L.PATCHES[name]; ks = [(-half, 0), (half, W)] if half < .8 else [(-half, 0), (-1.15, .085), (-.85, .385), (-.25, W / 2 - .25), (.25, W / 2 + .25), (.85, W - .385), (1.15, W - .085), (half, W)]
    def u(x):
        for (a, p), (b, q) in zip(ks, ks[1:]):
            if a - 1e-6 <= x <= b + 1e-6: return p + (q - p) * (x - a) / (b - a)
        return 0 if x < 0 else W
    xs = [k for k, _ in ks]; o = [(x, z0) for x in xs] + [(x, z1) for x in reversed(xs)]; n = len(o); f = (name, lambda x, z: (u(x), (z - z0) / (z1 - z0) * H))
    m.slab(o, d0, d1, .010, f, 'slate_edge', 'slate_side', f if both else None, quads=[(i, i + 1, n - 2 - i, n - 1 - i) for i in range(len(xs) - 1)])
for name, half in (('Frame', .5325), ('Frame_Danger', .5325), ('Frame_Big', 1.0630)):
    m = M(); posts(m, half, half + .1755, 1.915, -.150, 0, 'post', 'slate'); lintel(m, half + .205, 1.9130, 2.0930, -.150, .014); m.gem(0, 2.003, .0138, .060, .060, .020)
    if name == 'Frame_Danger':
        for s in (-1, 1): warning(m, s * (half + .088), L.JAMB, .054, 0, 'ivory')
    m.make(name)

# ---- the skull doors (Door_1-4_Set): the frame stands free, its door swings on the old bone
m = M(); posts(m, .532, .694, 1.875, -.070, .070, 'skull_post', 'chestnut', .195, True); W, H, _ = L.PATCHES['foot']
for s in (-1, 1):
    a, b = sorted((s * .528, s * .706)); f = ('foot', lambda x, z, a=a, b=b: ((x - a) / (b - a) * W, z)); m.slab([(a, 0), (b, 0), (b, .2), (a, .2)], -.084, .084, .010, f, 'slate_edge', 'slate_side', f)
lintel(m, .722, 1.873, 2.062, -.088, .088, True); m.gem(0, 1.9675, .0878, .060, .060, .020); m.gem(-.613, .82, .0695, .034, .044, .012, 'plum'); m.make('Skull_Frame')
m = M(); f = wood('plain'); J = [j * .985 for j in L.JOINTS['plain']]
for a, b in zip(J, J[1:]): m.slab([(a + GAP, .008), (b - GAP, .008), (b - GAP, 1.868), (a + GAP, 1.868)], -.030, .030, CH, f, 'plain_edge', 'plain_side', f)
m.box(J[0] + .01, J[-1] - .01, .014, 1.862, -.014, .014, 'plain_gap')
for z in (1.60, .30):
    W, H, _ = L.PATCHES['strap_slate']; g = ('strap_slate', lambda x, v, z=z: ((x / 1.040 + .5) * W, (v - z) / .13 * H + H / 2)); m.slab([(-.520, z - .065), (.520, z - .065), (.520, z + .065), (-.520, z + .065)], -.046, .046, .005, g, 'slate_edge', 'slate_side', g)
for q in (1,): n0 = len(m.v); bracket(m, .36, 1.00); ring(m, .36, 1.004, .084, .0135, .030, 'tube_slate'); [setattr(v, 'y', v.y - .030) for v in m.v[n0:]]
m.make('Skull_Leaf')
m = M(); o = [(.15 * cos(rad(45 * k + 22.5)), .15 * sin(rad(45 * k + 22.5))) for k in range(8)]; m.slab(o, 0, .022, .008, ('gold_face', lambda x, z: (.5 + x * 2, .5 + z * 2)), 'gold_edge', 'gold_side', cap=False, quads=[(7, 0, 1, 2), (6, 7, 2, 3), (5, 6, 3, 4)])
[setattr(m, 'v', [Vector((v.x, v.z, -v.y)) for v in m.v])]; m.make('Skull_Stand')

# ================================================================ the 13 broken pieces of every look, each round the old piece's own pivot
# (x right, z up) of each pivot on the door; the pieces' boxes (their colliders) stay the old ones: BOX = middle x, z, size x, z, depth, middle depth.
AT = {1: (-.4057, 1.0617), 2: (-.1097, .8734), 3: (.0512, .6958), 4: (.2040, .9514), 5: (.4063, .8793), 6: (-.5147, 1.6317), 7: (-.5147, .2203), 8: (-.0006, .3521), 9: (-.0006, 1.4999), 10: (-.5280, .9260), 11: (-.2253, 1.2399), 12: (.2107, 1.3954), 13: (-.0006, .5790)}
BOX = {1: (.011, .004, .369, .362, .146), 2: (.040, -.011, .428, .196, .129), 3: (-.010, .019, .261, .213, .084), 4: (-.001, .012, .295, .234, .127), 5: (0, .007, .194, .278, .084), 6: (.034, 0, .161, .178, .065), 7: (.034, 0, .161, .178, .065),
       8: (0, 0, 1.043, .330, .036), 9: (0, 0, 1.043, .330, .036), 10: (.962, .230, .317, .301, .144), 11: (-.039, .004, .527, 1.241, .123), 12: (.053, -.005, .527, .948, .123), 13: (0, -.138, 1.055, .948, .123)}
def jag(rnd, n, deep): return [deep * (.15 + .85 * rnd.random()) if i % 2 else deep * .25 * rnd.random() for i in range(n + 1)]
def torn(m, xs, lo, hi, d0, d1, f, t, at=HERE0, pale=(True, True)):
    """A board with torn ends: columns xs, lo and hi are its ends' heights at each."""
    m.part(); n = len(xs); P = lambda i, z, d: (*at((xs[i], z)), d)
    for i in range(n - 1):
        j = i + 1; q = [(i, lo[i]), (j, lo[j]), (j, hi[j]), (i, hi[i])]
        m.face([P(a, z, d1) for a, z in q], [U(f[0], *f[1](xs[a], z)) for a, z in q]); m.face([P(a, z, d0) for a, z in q[::-1]], [U(f[0], *f[1](xs[a], z)) for a, z in q[::-1]])
        for z, flip, p in ((lo, False, pale[0]), (hi, True, pale[1])):
            e = [P(i, z[i], d0), P(j, z[j], d0), P(j, z[j], d1), P(i, z[i], d1)]; sw = 'pale' if p else t + '_edge'; uv = [U(sw, .1, .35), U(sw, .9, .35), U(sw, .9, .95), U(sw, .1, .95)]
            m.face(e[::-1] if flip else e, uv[::-1] if flip else uv)
    for i, flip in ((0, True), (n - 1, False)):
        e = [P(i, lo[i], d0), P(i, hi[i], d0), P(i, hi[i], d1), P(i, lo[i], d1)]; uv = [U(t + '_side', .1, .4), U(t + '_side', .9, .4), U(t + '_side', .9, .9), U(t + '_side', .1, .9)]; m.face(e if not flip else e[::-1], uv if not flip else uv[::-1])
def panel(kind, no, seed):
    """One of the three big planks: the boards of that corner of the door, one end torn."""
    x, z = AT[no]; bx, bz, w, h, dd = BOX[no]; x0, x1, z0, z1 = x + bx - w / 2, x + bx + w / 2, z + bz - h / 2, z + bz + h / 2; m = M(); rnd = random.Random(seed); src = 'royal' if kind == 'royal' else kind; off = .5335 if kind == 'royal' else 0
    J = [x0] + [j - off for j in L.JOINTS[src] if x0 + .06 < j - off < x1 - .06] + [x1]; f0 = wood(src, bare=True); f = (f0[0], lambda a, b: f0[1](a + off, max(b, L.Z0 + .004))); t = TONE[kind]
    for a, b in zip(J, J[1:]):
        a, b = a + (GAP if a > x0 else 0), b - (GAP if b < x1 else 0); xs = [a + (b - a) * i / 4 for i in range(5)]; q = jag(rnd, 4, .16)
        lo, hi = ([z0 + v for v in q], [z1 - .02 - .02 * rnd.random()] * 5) if no != 13 else ([z0 + .035] * 5, [z1 - v for v in q])
        torn(m, xs, lo, hi, -dd / 2, dd / 2 - .040, f, t, pale=(no != 13, no == 13))
    m.box(x0 + .02, x1 - .02, *((z0 + .22, z1 - .05) if no != 13 else (z0 + .06, z1 - .22)), -dd / 2 + .012, dd / 2 - .056, t + '_gap'); return m, x, z, dd / 2 - .040
def shard(kind, no, seed, long=True):
    """A board lying across (the battens' places), or a small splinter."""
    x, z = AT[no]; bx, bz, w, h, dd = BOX[no]; m = M(); rnd = random.Random(seed); f0 = wood(kind, bare=True); t = TONE[kind]; n = 3; hh = .098 if long else min(h, w) / 2 * .72; ln = max(w, h) * .97; a = 90 if long else 0
    f = (f0[0], lambda u, v: f0[1]((.212 if kind != 'royal' else .533) + u * .98, .95 + v)); xs = [-hh + 2 * hh * i / n for i in range(n + 1)]
    torn(m, xs, [-ln / 2 + v for v in jag(rnd, n, .13 if long else .07)], [ln / 2 - v for v in jag(rnd, n, .13 if long else .07)], -dd / 2, dd / 2 - (.012 if long else .02), f, t, at=Place(x + bx, z + bz, a)); return m, x, z, dd / 2 - .012
def plate(no, sw, dot):
    x, z = AT[no]; bx, bz, w, h, dd = BOX[no]; m = M(); c = .018; w, h = w / 2 * .94, h / 2 * .94; o = [(-w + c, -h), (w - c, -h), (w, -h + c), (w, h - c), (w - c, h), (-w + c, h), (-w, h - c), (-w, -h + c)]; P = Place(x + bx, z + bz)
    m.slab(o, -dd / 2, dd / 2 - .014, .006, (sw + '_edge', lambda u, v: (.5 + u * 3, .42 + v)), sw + '_edge', sw + '_side', at=P, quads=[(0, 1, 2, 7), (7, 2, 3, 6), (6, 3, 4, 5)])
    if dot == 'gem': m.gem(x + bx, z + bz, dd / 2 - .0142, .048, .048, .014)
    else: m.dome(x + bx, z + bz, dd / 2 - .014, .030, .014)
    return m
def links(no, sw, pts, k=1.0):
    x, z = AT[no]; bx, bz, w, h, dd = BOX[no]; m = M(); c = (x + bx, z + bz); n = len(pts)
    for i, (u, v, a) in enumerate(pts): link(m, (c[0] + u, c[1] + v), rad(a), rad(8 if i % 2 == 0 else 72), 0, sw, k, 2, 5)
    return m
LINKS = {2: [(-.150, .034, -34), (-.080, -.022, -40), (0, -.042, 0), (.080, -.022, 40), (.150, .034, 34)], 3: [(-.068, -.042, 32), (0, 0, 32), (.068, .042, 32)], 4: [(-.080, .050, -32), (-.004, .003, -32), (.072, -.044, -32)], 10: [(-.100, .092, -43), (-.036, .032, -43), (.030, -.030, -43), (.096, -.090, -43)]}
def drops(kind, name):
    TUBE = {'forgotten': 'tube_steel', 'wc': 'tube_rust', 'royal': 'tube_steel', 'abyss': 'tube_steel', 'lucky': 'tube_steel'}[kind]
    def put(no, m): x, z = AT[no]; o = m.make(f'Drop_{name}_{no:02d}', (x, z, 0), turned=True); o.location = (0, 0, 0)
    for no in (11, 12, 13):
        m, x, z, d = panel(kind, no, 40 + no)
        if kind == 'forgotten' and no != 11: carving(m, (.330, 1.545) if no == 12 else (-.255, .56), 24 if no == 12 else -20, .27, d)
        if kind == 'wc' and no == 12: signboard(m, .268, 1.40, 3, d - .001, d + .022)
        if kind == 'wc' and no == 13: warning(m, 0, .30, .092, d, 'carved')
        if kind == 'abyss' and no == 13: warning(m, 0, .30, .092, d, 'ivory')
        if kind == 'abyss' and no == 11: crack(m, [(-.10, 1.82), (-.15, 1.70), (-.09, 1.57), (-.16, 1.42), (-.12, 1.28), (-.18, 1.12)], widths(6, .030), d, 'violet', .007, 'violet_edge')
        put(no, m)
    for no in (8, 9):
        x, z = AT[no]
        if kind == 'lucky': m = M(); green(m, x, z, w=1.036, d1=.04)
        elif kind in ('royal', 'abyss'):
            m = M(); nm, sw = ('strap_slate', 'slate') if kind == 'royal' else ('strap_iron', 'iron'); W, H, _ = L.PATCHES[nm]; m.slab([(-.515, -.064), (.515, -.052), (.500, .064), (-.505, .056)], -.018, .018, .005, (nm, lambda u, v: ((u / 1.04 + .5) * (W if kind == 'royal' else W * .5), (v / .13 + .5) * H)), sw + '_edge', sw + '_side', at=Place(x, z, 3 if no == 8 else -3))
        else:
            m, x, z, d = shard(kind, no, 60 + no)
            if kind == 'forgotten': carving(m, (x + (.20 if no == 9 else -.16), z), 90 if no == 9 else -90, .20, .0060)
        put(no, m)
    for no in (6, 7):
        x, z = AT[no]; bx, bz, w, h, dd = BOX[no]
        if kind == 'lucky': m = M(); horseshoe(m, Place(x + bx + (.160 if no == 6 else -.160), z + bz - .115, 0, .92), -.026, .026, (0, 1, 2) if no == 6 else (9, 10, 11))
        elif kind == 'forgotten': m = M(); hinge(m, z + bz, x + bx - .080, .160, .80); m.v = [Vector((v.x, v.y + .008, v.z)) for v in m.v]
        elif kind == 'wc' and no == 6: m = M(); roll(m, x + bx, z + bz + .036, -.010, .72)
        elif kind == 'wc': m = plate(no, 'gold', 'dot')
        else: m = plate(no, 'slate' if kind == 'royal' else 'iron', 'gem' if kind == 'royal' else 'dot')
        put(no, m)
    x, z = AT[5]; bx, bz, w, h, dd = BOX[5]
    if kind in ('lucky', 'royal'): m = M(); bracket(m, x, z + .095, .082, .085); ring(m, x, z + .099, .084, .0135, .030, 'tube_slate', n=12); m.v = [Vector((v.x, v.y + .025, v.z)) for v in m.v]
    else: m, *_ = shard(kind, 5, 77, False)
    put(5, m); x, z = AT[1]; bx, bz, w, h, dd = BOX[1]; m = M()
    if kind == 'royal': shieldlock(m, x + bx, z + bz + .178, 0, .66)
    else: padlock(m, 'lock' if kind in ('forgotten', 'lucky') else 'lock_old', 'tube_gold' if kind in ('forgotten', 'lucky') else 'tube_old', 'gold', x + bx - .096, z + bz + .114, 0, 40)
    put(1, m)
    for no, pts in LINKS.items(): put(no, links(no, TUBE, pts, .86 if no == 3 else .92))
for k, n in (('lucky', 'Lucky'), ('forgotten', 'Forgotten'), ('wc', 'WC'), ('royal', 'Royal'), ('abyss', 'Abyss')): drops(k, n)

# ================================================================ count, check, write
tot = {}
for o in MADE:
    bm = bmesh.new(); bm.from_mesh(o.data); t = sum(len(f.verts) - 2 for f in bm.faces); big = max(len(f.verts) for f in bm.faces); lo = [min(v.co[i] for v in bm.verts) for i in range(3)]; hi = [max(v.co[i] for v in bm.verts) for i in range(3)]
    note = ''
    if o.name.startswith('Drop_'):                  # against the old piece's box (Unity: x = -x, y = z, z = -y; the box's middle x is mirrored with it)
        no = int(o.name[-2:]); bx, bz, w, h, dd = BOX[no]; c = [(lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2]; s = [hi[0] - lo[0], hi[2] - lo[2], hi[1] - lo[1]]
        if any(a > b + .012 for a, b in zip(s, (w, h, dd))): note = f' OVER ITS BOX: {[round(q, 3) for q in s]} box {(w, h, dd)}'
        note += '' if abs(-c[0] - bx) < .03 and abs(c[1] - bz) < .04 else f' OFF ITS BOX {[round(-c[0] - bx, 3), round(c[1] - bz, 3)]}'
    print(f'## {o.name:20s} tris {t:5d} verts {len(o.data.vertices):5d} x {lo[0] + o.location.x:.3f} {hi[0] + o.location.x:.3f}  z {lo[2] + o.location.z:.3f} {hi[2] + o.location.z:.3f}  d {-hi[1] - o.location.y:.3f} {-lo[1] - o.location.y:.3f}{note}'); k = '_'.join(o.name.split('_')[:2]); tot[k] = tot.get(k, 0) + t
    o['tris'] = t; bm.free()
print('## totals', tot)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Castle_Doors.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)
# in the .blend every look stands on its own spot, its pieces in front
for o in MADE:
    a, *r = o.name.split('_'); order = {'Lucky': 0, 'Forgotten': 1, 'WC': 2, 'Royal': 3.5, 'Abyss': 5, 'Frame': 0, 'Skull': 7}
    if a == 'Drop': no = int(r[1]); x, z = AT[no]; o.rotation_euler.z = math.pi; o.location = Vector((order[r[0]] * 2.2 + x, 0, z - 2.6))
    elif a == 'Frame':
        for look in {'': ('Lucky', 'Forgotten'), 'Danger': ('WC', 'Abyss'), 'Big': ('Royal',)}[r[0] if r else '']:
            c = bpy.data.objects.new(f'{o.name} {look}', o.data); bpy.context.scene.collection.objects.link(c); c.location = Vector((order[look] * 2.2, -.043, 0))
        o.location.x = -2.2 - (1.7 if r == ['Danger'] else 4.2 if r == ['Big'] else 0)
    else:
        o.location.x += order[a] * 2.2
        if 'Cracks' in o.name: o.location.z += 2.4 * int(r[-1])
        if r == ['Lock'] and a.lower() in L.LOCK: o.rotation_euler.y = -rad(L.LOCK[a.lower()][1])
        if o.name == 'Skull_Stand': o.location.y -= .8
for i in bpy.data.images:
    if i.filepath: i.filepath = '//Textures/' + os.path.basename(i.filepath)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Castle_Doors.blend'), compress=True, relative_remap=False)

"""The frying pan, the magic bow and the light arrow, new low-poly models after the GPT cards (user 2026-12-25, "improve these").
Same size, grip and axes as the old ones: pan = handle up +z from the pivot, open side +x; bow = along z, grip on the pivot, archer on
the +y side, string points at (y .15, z +-.55); arrow = tail on the pivot, flies to -y, .8 long. One small picture for all three
(New_Weapons.png: a row of soft colour per material, faces only pick their shade). build() returns the three meshes."""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector
ART = 'K:/Repository/429R/Tools/Art/Reskin'; PNG = ART + '/Textures/New_Weapons.png'
ROWS = {'gold': ('AE620C', 'F2AC1E', 'FFE06A'), 'green': ('034F2F', '07944F', '30D486'), 'gem': ('07703F', '14C56C', '86F5B2'), 'pan': ('19181D', '35343B', '5C5B66'),
        'floor': ('302F37', '4B4A54', '6E6D7A'), 'shaft': ('98A0BC', 'DCE0EC', 'FFFFFF'), 'cyan': ('0AA2D6', '18DBF7', '9DF8FF'), 'spare': ('808080', 'A0A0A0', 'C0C0C0')}
KEYS = list(ROWS); W, H = 64, 64
def picture():
    a = np.ones((H, W, 4), np.float32)
    for i, k in enumerate(KEYS):
        c = np.array([[int(h[j:j + 2], 16) / 255 for j in (0, 2, 4)] for h in ROWS[k]]); t = np.linspace(0, 1, W)
        a[i * 8:i * 8 + 8, :, :3] = np.stack([np.interp(t, (.05, .5, .95), c[:, j]) for j in range(3)], 1)[None]
    im = bpy.data.images.get('New_Weapons') or bpy.data.images.new('New_Weapons', W, H); im.pixels.foreach_set(a.ravel()); im.filepath_raw = PNG; im.file_format = 'PNG'; im.save(); return im
class Mesh:
    def __init__(s): s.v = []; s.f = []; s.k = []; s.t = []
    def pts(s, P): n = len(s.v); s.v += [tuple(p) for p in P]; return list(range(n, n + len(P)))
    def face(s, ix, k, t=.5): s.f.append(tuple(ix)); s.k.append(k); s.t.append(t if isinstance(t, (list, tuple)) else [t] * len(ix))
    def band(s, A, B, k, ta=.5, tb=None, flip=0, tri=False, fac=None):
        """Quads (or split ones, for facets) between two rings."""
        n = len(A); tb = ta if tb is None else tb; ta = ta if isinstance(ta, (list, tuple)) else [ta] * n; tb = tb if isinstance(tb, (list, tuple)) else [tb] * n
        for i in range(n):
            j = (i + 1) % n; q = [(A[i], ta[i]), (A[j], ta[j]), (B[j], tb[j]), (B[i], tb[i])]
            for h, f in enumerate([q] if not tri else ([q[:3], [q[0], q[2], q[3]]] if (i + flip) % 2 else [[q[0], q[1], q[3]], q[1:]])):
                e = 0 if fac is None else fac[i] + (.09 if (h + i + flip) % 2 else -.09) * tri; s.face([a for a, _ in f], k, [b + e for _, b in f])     # fac: every face its own shade, so the facets show
    def cap(s, A, k, t=.5): s.face(A, k, t)
    def done(s, name, light=(.35, -.35, .87), lit=.16, noise=.05):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); b = bmesh.new(); b.from_mesh(me); tag = b.faces.layers.int.new('row'); b.faces.ensure_lookup_table()
        for i, f in enumerate(b.faces): f[tag] = i
        bmesh.ops.recalc_face_normals(b, faces=b.faces); uv = b.loops.layers.uv.new('UVMap'); rng = np.random.default_rng(4); L = Vector(light).normalized(); J = rng.uniform(-1, 1, len(s.f)) * noise
        for f in b.faces:
            i = f[tag]; tone = dict(zip(s.f[i], s.t[i])); f.smooth = False; e = f.normal.dot(L) * lit + J[i]
            for l in f.loops: l[uv].uv = (min(.97, max(.03, tone[l.vert.index] + e)), (KEYS.index(s.k[i]) * 8 + 4) / H)
        b.faces.layers.int.remove(tag); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4]); b.to_mesh(me); b.free(); return me
def ring(n, r, off=0.): return [(r * math.cos(2 * math.pi * (i + off) / n), r * math.sin(2 * math.pi * (i + off) / n)) for i in range(n)]
def pan():
    m = Mesh(); N = 12; ZC = .46
    R = lambda r, x: m.pts([(x, a, ZC + b) for a, b in ring(N, r, .5)])
    ob, ow, r1, r2, r3, r4, iw, fl = R(.126, -.046), R(.153, .010), R(.165, .010), R(.166, .030), R(.143, .033), R(.139, .020), R(.114, -.032), R(.050, -.034)
    m.cap(ob, 'pan', .40); m.band(ob, ow, 'pan', .30, .55); m.band(ow, r1, 'gold', .20); m.band(r1, r2, 'gold', .38, .60); m.band(r2, r3, 'gold', .72); m.band(r3, r4, 'gold', .45, .22)
    m.band(r4, iw, 'pan', .52, .16); m.band(iw, fl, 'floor', .34, .62); m.cap(fl, 'floor', .62)
    def bar(z, w, t, x):      # a flat bar with cut corners
        c = .30 * t; return m.pts([(x + sx * a, y, z) for sx, a, y in ((1, t, -w + c), (1, t, w - c), (1, t - c, w), (-1, t - c, w), (-1, t, w - c), (-1, t, -w + c), (-1, t - c, -w), (1, t - c, -w))])
    S = [bar(.066, .0215, .014, 0), bar(.100, .0255, .0165, 0), bar(.190, .0225, .016, -.002), bar(.280, .0265, .017, -.008), bar(.345, .040, .017, -.012)]
    for i in range(4): m.band(S[i], S[i + 1], 'pan', (.80, .66, .62, .52)[i], (.66, .62, .52, .34)[i])
    m.cap(S[0], 'pan'); m.cap(S[-1], 'pan')
    C = .046; Q = [m.pts([(x, a, C + b) for a, b in ring(8, r, .5)]) for r, x in ((.048, .010), (.040, .0205), (.024, .0205), (.0195, .012), (.0195, -.012), (.024, -.0205), (.040, -.0205), (.048, -.010))]
    for i in range(8): m.band(Q[i], Q[(i + 1) % 8], 'gold', (.55, .70, .40, .20, .20, .40, .70, .50)[i])
    return m.done('New_Frying_Pan')
def bow():
    m = Mesh()
    def cut(y, z, ang, w, a, mid=0., f=.45, b=.55):
        """A cut through the limb: w = half its depth (front to back), a = half its thickness at the ridge. ang = where 'back' looks (0 = +y)."""
        c, s_ = math.cos(ang), math.sin(ang); return [(x, y + d * c, z + d * s_) for x, d in ((-a * f, -w), (a * f, -w), (a, mid * w), (a * b, w), (-a * b, w), (-a, mid * w))]
    for up in (1, -1):
        U = lambda P: m.pts([(x, y, z * up) for x, y, z in P])
        # the green limb: deep and many-sided
        L = [(-.006, .140, .10, .048, .022, .0), (-.036, .212, -.02, .060, .030, -.40), (-.038, .296, -.32, .059, .030, .32), (.000, .378, -.64, .049, .026, -.32), (.062, .462, -.80, .034, .019, .15)]
        S = [U(cut(*q, .38, .42)) for q in L]; T = [.24, .36, .40, .46, .34]; F = (.10, .16, -.20, -.10, -.20, .16)      # front, front side, back side, back, and the other side
        for i in range(4): m.band(S[i], S[i + 1], 'green', T[i], T[i + 1], i, True, F)
        m.cap(S[0], 'green'); m.cap(S[-1], 'green')
        # the gold end, curling back over to the front; the string sits on its back at (y .15, z .55)
        G = [(.046, .436, -.80, .036, .021, 0), (.060, .452, -.78, .041, .0245, 0), (.102, .500, -.66, .036, .0235, .1), (.122, .552, -.10, .036, .023, -.1), (.110, .602, .55, .035, .022, .1), (.072, .630, 1.30, .029, .0195, -.1), (.034, .615, 2.10, .020, .015, 0), (.018, .586, 2.50, .009, .008, 0)]
        S = [U(cut(*q)) for q in G]; T = [.26, .40, .46, .50, .56, .62, .64, .60]
        for i in range(7): m.band(S[i], S[i + 1], 'gold', T[i], T[i + 1], i, i > 1, (.06, .14, -.16, -.12, -.16, .14))
        m.cap(S[0], 'gold', .3); m.cap(S[-1], 'gold', .7)
        # the collar, wide where the limb comes out
        K = [(0, .070, 0, .022, .014, 0), (0, .100, 0, .026, .018, 0), (-.002, .128, .02, .055, .029, 0), (-.005, .160, .03, .060, .032, 0), (-.005, .162, .03, .048, .024, 0)]
        S = [U(cut(*q)) for q in K]; T = [.35, .36, .48, .66, .30]
        for i in range(4): m.band(S[i], S[i + 1], 'gold', T[i], T[i + 1], i, False, (.0, .14, -.14, -.05, -.14, .14))
        m.cap(S[0], 'gold'); m.cap(S[-1], 'gold', .3)
    # the diamond with its stone, on both sides
    D = lambda x, y, z: m.pts([(x, 0, z), (x, y, 0), (x, 0, -z), (x, -y, 0)])
    A = {q: D(.012 * q, .072, .092) for q in (1, -1)}; m.band(A[1], A[-1], 'gold', .42)
    for q in (1, -1):
        B, C, E = D(.0245 * q, .062, .079), D(.0235 * q, .047, .061), D(.017 * q, .045, .058); m.band(A[q], B, 'gold', .42, .50, 0, False, (.10, -.12, -.06, .16)); m.band(B, C, 'gold', .76); m.band(C, E, 'gold', .20)
        g = D(.0175 * q, .045, .058); tip = m.pts([(.0330 * q, 0, 0)])[0]
        for i in range(4): m.face((g[i], g[(i + 1) % 4], tip), 'gem', [(.42, .16, .10, .66)[i] - .06] * 2 + [(.42, .16, .10, .66)[i] + .16])
    return m.done('New_Magic_Bow', light=(.5, -.5, .7), lit=.10)
def arrow():
    m = Mesh(); R = lambda n, r, y, off=0.: m.pts([(a, y, b) for a, b in ring(n, r, off)])
    tip, back = m.pts([(0, -.80, 0), (0, -.560, 0)]); A = R(4, .068, -.640, .5)
    for i in range(4): t = (.70, .46, .60, .34)[i]; m.face((A[i], A[(i + 1) % 4], tip), 'cyan', [t - .10, t - .10, t + .22]); m.face((A[i], A[(i + 1) % 4], back), 'cyan', [t - .06, t - .06, t - .30])
    S = [R(6, r, y) for r, y in ((.021, -.606), (.029, -.594), (.029, -.560), (.020, -.546))]
    for i in range(3): m.band(S[i], S[i + 1], 'gold', (.75, .60, .40)[i], (.65, .55, .25)[i])
    m.cap(S[0], 'gold'); m.cap(S[-1], 'gold')
    S = [R(6, r, y) for r, y in ((.0145, -.57), (.0145, -.19), (.0145, -.012), (.0095, 0))]
    for i in range(3): m.band(S[i], S[i + 1], 'shaft' if i < 2 else 'cyan', (.45, .62, .60)[i], (.62, .52, .75)[i])
    m.cap(S[0], 'shaft'); m.cap(S[-1], 'cyan', .75)
    for q in range(4):      # four feathers in a cross, swept back, each with a darker stripe
        an = math.pi / 4 + q * math.pi / 2; d = Vector((math.cos(an), 0, math.sin(an))); n = Vector((-d.z, 0, d.x)); cuts = (0, .42, .56, 1)
        P = lambda r, y, s: d * r + n * s + Vector((0, y, 0)); root = lambda k: -.190 + .165 * k; out = lambda k: -.118 + .150 * k
        a = m.pts([P(.010, root(k), .0032) for k in cuts]); b = m.pts([P(.010, root(k), -.0032) for k in cuts]); o = m.pts([P(.084, out(k), 0) for k in cuts])
        for r in (a, b):
            for i in range(3): t = (.56, .16, .44)[i]; m.face((r[i], r[i + 1], o[i + 1], o[i]), 'cyan', [t, t, t + .14, t + .14])
        m.face((a[0], b[0], o[0]), 'cyan', .85); m.face((a[3], b[3], o[3]), 'cyan', .30)
    return m.done('New_Light_Arrow', lit=.06)
def material():
    im = picture(); ma = bpy.data.materials.get('New Weapons') or bpy.data.materials.new('New Weapons'); ma.use_nodes = True; t = ma.node_tree
    p = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = next((n for n in t.nodes if n.type == 'TEX_IMAGE'), None) or t.nodes.new('ShaderNodeTexImage'); i.image = im; i.location = (-400, 200)
    t.links.new(i.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .6; p.inputs['Metallic'].default_value = 0; return ma
def build():
    ma = material(); out = {}
    for n, f in (('Frying_Pan', pan), ('Magic_Bow', bow), ('Light_Arrow', arrow)):
        old = bpy.data.meshes.get('New_' + n)
        if old: old.name = '_old ' + n
        me = f(); me.name = 'New_' + n; me.materials.append(ma); out[n] = me
        if old: old.user_remap(me); bpy.data.meshes.remove(old)
    return out

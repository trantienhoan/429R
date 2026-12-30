"""blender --background --factory-startup --python model.py [-- <folder for the FBX>]
Whack-a-Snowman's workbench (Concept A, 2026-12-28): the table (Whack_Cabinet) and the board with its posts (Whack_Scoreboard).
Blender's x, y, z = the machine's right, away from the player, up (the machine as built: Shape() in WhackMachine.cs then makes the
table 1.3 times wider and squeezes its height to 0.61, so heights here are drawn K times too tall). Every colour is a vertex colour,
its shade baked in, written as it looks (the stool's material, Greenheart_Mat, reads it so; alpha 0 = no shine of its own)."""
import bpy, math, os, sys
from mathutils import Vector
from mathutils.geometry import delaunay_2d_cdt
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.join(HERE, '..', '..', '..', 'Assets', 'Models', 'Bonus', 'Whack')

SLATE, JADE, OAK, OAK2, DARK, GOLD, GOLD2 = 0x233345, 0x087358, 0xD58A43, 0xEBA455, 0x653920, 0xFFD060, 0xDE983A
FACE, WELL, WELL_DEEP = 0x07402F, 0x0B6149, 0x06402D      # the board's dark jade; the wells, top and bottom
K = 1.3 / (0.4 / 0.8 / 0.82)                               # what the table's height is squeezed by, against its width

# ---------------------------------------------------------------- the table's measures (the old table's own)
RI, RO, A45 = 0.30, 1.12, math.radians(45)                 # the fan's inner and outer arc, its half angle
RIM = 0.01832                                              # how far the rim stands out past the panels (Shape() moves the board by RO + RIM: keep it)
RIM_IN = -0.045                                            # how far the rim comes in over the top
TOP, LIP = 0.82, 0.838                                     # the table top (a head's own height) and the rim's top
HOLES = [(-.2287, .4220), (0, .48), (.2287, .4220), (-.3820, .5985), (-.1337, .6973), (.1337, .6973), (.3820, .5985),
         (-.5342, .7735), (-.3335, .8789), (-.1134, .9331), (.1134, .9331), (.3335, .8789), (.5342, .7735)]
HOLE, RING, SIDES, WELL_Z = 0.085, 0.0995, 14, 0.35        # the hole, its gold ring's outside, corners, the well's floor
STEP = math.radians(7.5)                                   # the outer arc's facets


class Part:
    def __init__(self): self.v, self.f, self.c = [], [], []

    def face(self, pts, colour, shade=None, up=None):
        """One flat face, its own corners. The shade comes from the way it looks, as on the stool; a list = one a corner."""
        pts = [Vector(p) for p in pts]
        n = Vector()
        for a, b in zip(pts, pts[1:] + pts[:1]): n += a.cross(b)
        n.normalize()
        if up is not None and n.dot(Vector(up)) < 0: pts.reverse(); n = -n; colour = list(reversed(colour)) if isinstance(colour, list) else colour; shade = list(reversed(shade)) if isinstance(shade, list) else shade
        base = (1. if n.z > 0 else .55) * n.z ** 2 + .78 * n.x ** 2 + (.92 if n.y < 0 else .85) * n.y ** 2
        i = len(self.v); self.v += pts; self.f.append(list(range(i, i + len(pts))))
        for j in range(len(pts)):
            c = colour[j] if isinstance(colour, list) else colour; s = shade[j] if isinstance(shade, list) else 1. if shade is None else shade
            self.c.append([min(1., ((c >> k) & 255) / 255 * s * base) for k in (16, 8, 0)] + [0.])

    def make(self, name):
        me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in self.v], [], self.f)
        at = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        for l in me.loops: at.data[l.index].color_srgb = self.c[l.vertex_index]
        me.validate(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); me.materials.append(paint()); return o


def paint():
    m = bpy.data.materials.get('Whack_Workbench')
    if m: return m
    m = bpy.data.materials.new('Whack_Workbench'); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    a = t.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; e = t.nodes.new('ShaderNodeEmission'); o = t.nodes.new('ShaderNodeOutputMaterial')
    t.links.new(a.outputs['Color'], e.inputs['Color']); t.links.new(e.outputs[0], o.inputs['Surface']); return m


# ---------------------------------------------------------------- walking along the table's four sides
def corner(R, d): return math.sqrt(R * R - d * d)          # where the side's line, d outside, meets an arc of radius R
def on_side(s, t, d):                                      # s = -1 left, 1 right; t along it from the player outwards
    t = corner(RI - d, d) if t == 'in' else corner(RO + d, d) if t == 'out' else t
    q = math.sqrt(.5); return (s * q * (t + d), q * (t - d))
def on_arc(R, way, a, d):                                  # way = 1 the outer arc, -1 the inner; a = angle from straight ahead
    R = R + way * d; end = A45 + math.asin(d / R)
    if a in ('l', 'r'): a = -end if a == 'l' else end; return (R * math.sin(a), R * math.cos(a))
    k = math.floor(a / STEP + 1e-6); a0, a1 = k * STEP, (k + 1) * STEP; f = (a - a0) / STEP       # on the flat facet
    p, q = [(R * math.sin(x), R * math.cos(x)) for x in (a0, a1)]; return (p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f)
EDGES = {}                                                 # name: (place(t, d), the facets' ends between, outward at t)
for s, n in ((-1, 'left'), (1, 'right')): EDGES[n] = (lambda t, d, s=s: on_side(s, t, d), [], lambda p, s=s: (s, -1, 0))
EDGES['back'] = (lambda a, d: on_arc(RO, 1, a, d), [k * STEP for k in range(-5, 6)], lambda p: (p[0], p[1], 0))
EDGES['front'] = (lambda a, d: on_arc(RI, -1, a, d), [k * STEP * 2 for k in range(-2, 3)], lambda p: (-p[0], -p[1], 0))
ENDS = {'left': ('in', 'out'), 'right': ('in', 'out'), 'back': ('l', 'r'), 'front': ('l', 'r')}
def val(t): return {'in': -9, 'l': -9, 'out': 9, 'r': 9}.get(t, t)

def strip(part, edge, a, b, d0, z0, d1, z1, colour, shade=None):
    """A band along one side of the table, from (d0 outside, height z0) to (d1, z1)."""
    at, stops, out = EDGES[edge]; ts = [a] + [t for t in stops if val(a) + 1e-4 < t < val(b) - 1e-4] + [b]
    for t, u in zip(ts, ts[1:]):
        p, q, r, s = at(t, d0), at(u, d0), at(u, d1), at(t, d1); o = out(((p[0] + q[0]) / 2, (p[1] + q[1]) / 2))
        part.face([(*p, z0), (*q, z0), (*r, z1), (*s, z1)], colour, shade if not isinstance(shade, tuple) else [shade[0], shade[0], shade[1], shade[1]], up=(o[0], o[1], .001) if z0 != z1 else (0, 0, 1))

def outline(d, n_back=None):
    pts = []
    for edge, turn in (('front', 1), ('right', 1), ('back', -1), ('left', -1)):
        at, stops, _ = EDGES[edge]; ts = [ENDS[edge][0]] + stops + [ENDS[edge][1]]
        if turn < 0: ts.reverse()
        pts += [at(t, d) for t in ts][:-1]
    return pts                                             # anticlockwise from above


def table():
    p = Part()
    # -- the top: oak planks across, gold rings flush with them, all cut out of one flat sheet
    top = outline(RIM_IN); verts, edges = [], []
    def loop(pts):
        i = len(verts); verts.extend(Vector(q) for q in pts); n = len(pts); edges.extend((i + j, i + (j + 1) % n) for j in range(n))
    def circle(c, r): return [(c[0] + r * math.sin((j + .5) * 2 * math.pi / SIDES), c[1] + r * math.cos((j + .5) * 2 * math.pi / SIDES)) for j in range(SIDES)]
    loop(top); rings = [circle(h, RING) for h in HOLES]; wells = [circle(h, HOLE) for h in HOLES]
    for r in rings + wells: loop(r)
    lo, hi = min(q[1] for q in top), max(q[1] for q in top); PLANKS, GAP = 7, .0028; wide = (hi - lo) / PLANKS
    seams = [lo + wide * i for i in range(1, PLANKS)]
    def crossings(pts, y): return [a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) for a, b in zip(pts, pts[1:] + pts[:1]) if (a[1] - y) * (b[1] - y) < 0]
    for y in [s + g for s in seams for g in (-GAP, GAP)]:
        xs = sorted(x for q in [top] + rings for x in crossings(q, y))
        for a, b in zip(xs[::2], xs[1::2]):
            i = len(verts); verts.extend((Vector((a, y)), Vector((b, y)))); edges.append((i, i + 1))
    def inside(pts, x, y):
        return sum(1 for a, b in zip(pts, pts[1:] + pts[:1]) if (a[1] > y) != (b[1] > y) and x < a[0] + (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1])) % 2 == 1
    vs, _, fs, *_ = delaunay_2d_cdt(verts, edges, [], 0, 1e-6)
    for f in fs:
        q = [vs[i] for i in f]; c = sum(q, Vector((0, 0))) / len(q)
        if abs((q[1] - q[0]).cross(q[2] - q[0])) < 2e-7: continue                              # a sliver of nothing
        if not inside(top, *c) or any(inside(w, *c) for w in wells): continue
        if any(inside(r, *c) for r in rings): colour = GOLD
        elif any(abs(c.y - s) < GAP for s in seams): colour = DARK
        else: colour = OAK if int((c.y - lo) / wide) % 2 == 0 else OAK2
        p.face([(v.x, v.y, TOP) for v in q], colour, up=(0, 0, 1))
    # -- the wells: a gold lip, deep green going darker, a floor under where the heads hide
    for h, w in zip(HOLES, wells):
        for a, b in zip(w, w[1:] + w[:1]):
            to = (h[0] - (a[0] + b[0]) / 2, h[1] - (a[1] + b[1]) / 2, 0)
            p.face([(*a, TOP), (*b, TOP), (*b, TOP - .034), (*a, TOP - .034)], GOLD2, .95, up=to)
            p.face([(*a, TOP - .034), (*b, TOP - .034), (*b, WELL_Z), (*a, WELL_Z)], [WELL, WELL, WELL_DEEP, WELL_DEEP], 1.05, up=to)
        p.face([(*a, WELL_Z) for a in w], WELL_DEEP, .85, up=(0, 0, 1))
    # -- the sides
    RIM_LOW, FOOT, SLOPE = LIP - .068 * K, .048 * K, .014 * K
    for e, (a, b) in ENDS.items():
        strip(p, e, a, b, RIM_IN, TOP - .01, RIM_IN, LIP, SLATE, .9)                          # the rim's step down to the top
        strip(p, e, a, b, RIM_IN, LIP, RIM, LIP, SLATE, 1.32)                                 # the rim from above
        strip(p, e, a, b, RIM, RIM_LOW, RIM, LIP, SLATE, 1.12)
        strip(p, e, a, b, 0, RIM_LOW - SLOPE, RIM, RIM_LOW, SLATE, .8)
        strip(p, e, a, b, RIM, FOOT, 0, FOOT + SLOPE, SLATE, 1.25)                            # the foot
        strip(p, e, a, b, RIM, 0, RIM, FOOT, SLATE, (.8, 1.05))
    Z0, Z1, POST, OUT_ = FOOT + SLOPE, RIM_LOW - SLOPE, .052, .011                              # the wall between them
    def stile(e, a, b):                                                                      # a slate upright, standing out a little
        at, _, _ = EDGES[e]; strip(p, e, a, b, OUT_, Z0 - SLOPE * .6, OUT_, Z1 + SLOPE * .6, SLATE)
        for t, u in ((a, b), (b, a)):
            if isinstance(t, str): continue
            i, o = at(t, 0), at(t, OUT_); w = at(u, 0); p.face([(*i, Z0), (*o, Z0), (*o, Z1), (*i, Z1)], SLATE, .85, up=(i[0] - w[0], i[1] - w[1], 0))
    def panel(e, a, b, per):                                                                 # jade in a thin gold frame; per = a metre along, in t
        g, gz, y0, y1 = .013 * per, .013 * K, Z0, Z1
        strip(p, e, a, b, 0, y0, 0, y0 + gz, GOLD2, 1.05); strip(p, e, a, b, 0, y1 - gz, 0, y1, GOLD2, 1.05)
        strip(p, e, a, a + g, 0, y0 + gz, 0, y1 - gz, GOLD2, 1.05); strip(p, e, b - g, b, 0, y0 + gz, 0, y1 - gz, GOLD2, 1.05)
        strip(p, e, a + g, b - g, 0, y0 + gz, 0, y1 - gz, JADE, (1.08, .92))
    ZS = LIP - .036 * K
    def stud(e, t):
        """A gold nail on the rim: six sides, a flat top."""
        at, _, out = EDGES[e]; c = Vector((*at(t, RIM), ZS)); eps = .004; a, b = at(t - eps if not isinstance(t, str) else t, RIM), at(t + eps, RIM)
        u = Vector((b[0] - a[0], b[1] - a[1], 0)).normalized(); n = u.cross(Vector((0, 0, 1)))
        if n.dot(Vector(out(c))) < 0: n = -n
        def ring(r, h): return [c + n * h + u * (r * math.cos(j * math.pi / 3)) + Vector((0, 0, K * r * math.sin(j * math.pi / 3))) for j in range(6)]
        lo_, hi_ = ring(.0185, -.001), ring(.0115, .010)
        for j in range(6): p.face([lo_[j], lo_[j - 1], hi_[j - 1], hi_[j]], GOLD2, [1.12, 1.0, .72, .62, .78, 1.0][j], up=n * 1 + (lo_[j] + lo_[j - 1]) / 2 - c)
        p.face(hi_, GOLD, 1.08, up=n)
    for e in ('left', 'right'):
        mid = (RI + RO) / 2; cut = [RI + POST, mid - .024, mid + .024, RO - POST]
        stile(e, 'in', cut[0]); stile(e, cut[1], cut[2]); stile(e, cut[3], 'out'); panel(e, cut[0], cut[1], 1.); panel(e, cut[2], cut[3], 1.)
        for t in (RI + POST * .45, mid, RO - POST * .45): stud(e, t)
    w = POST / RO; h = .024 / RO; mids = [-A45 / 2, 0, A45 / 2]; ends = [-A45 + w] + [m + s * h for m in mids for s in (-1, 1)] + [A45 - w]
    stile('back', 'l', ends[0]); stile('back', ends[-1], 'r')
    for m in mids: stile('back', m - h, m + h)
    for a in (-A45 + w * .45, mids[0], mids[2], A45 - w * .45): stud('back', a)              # (none in the middle: it would be the table's furthest point)
    for a, b in zip(ends[::2], ends[1::2]): panel('back', a, b, 1 / RO)
    w = POST * .8 / RI; stile('front', 'l', -A45 + w); stile('front', A45 - w, 'r'); panel('front', -A45 + w, A45 - w, 1 / RI)
    for a in (-A45 + w * .45, A45 - w * .45): stud('front', a)
    return p.make('Whack_Cabinet')


# ---------------------------------------------------------------- the board (its size stays as it is: only moved back)
X, Z_LOW, Z_TOP, CUT = 0.68, 1.055, 2.025, 0.05             # half its width, its bottom and top, the cut corners
FRONT, BACK, TEXT = 1.372, 1.45, 1.394                      # its front; the jade face lies just behind the texts (1.386, 1.388)

def board():
    p = Part()
    def loop(off, y):
        x, a, b, c = X - off, Z_LOW + off, Z_TOP - off, max(.012, CUT - off * .586)
        return [Vector(q) for q in ((-x + c, y, a), (x - c, y, a), (x, y, a + c), (x, y, b - c), (x - c, y, b), (-x + c, y, b), (-x, y, b - c), (-x, y, a + c))]
    def band(A, B, colour, shade=None, up=(0, -1, 0)):
        mid = Vector((0, 0, (Z_LOW + Z_TOP) / 2))
        for j in range(8):
            q = [A[j], A[(j + 1) % 8], B[(j + 1) % 8], B[j]]; o = up or tuple(Vector((1, 0, 1)) * (sum(q, Vector()) / 4 - mid)); p.face(q, colour, shade, up=o)
    a, b, c, d, e, f = loop(0, BACK), loop(0, FRONT + .012), loop(.012, FRONT), loop(.028, FRONT), loop(.106, FRONT), loop(.121, TEXT)
    band(a, b, SLATE, 1.15, None); band(b, c, SLATE, 1.5); band(c, d, SLATE, 1.15); band(d, e, OAK, 1.05); band(e, f, GOLD, 1.02); p.face(f, FACE, up=(0, -1, 0))
    g = loop(.07, BACK); band(a, g, SLATE, 1.1, (0, 1, 0)); p.face(g, DARK, 1.15, up=(0, 1, 0))
    # -- two slate posts: they stand in the table's back rim, lean back to the board and go up behind it
    SHIFT = .3 * (RO + RIM)                                                                   # how far Shape() moves the board back
    def rim_back(x, inn): R = (RO + RIM - inn) * 1.3; return math.sqrt(R * R - x * x) - SHIFT
    x0, x1, y0, y1, foot, bend, top = .485, .615, 1.402, 1.478, .548, .955, 1.90
    for s in (-1, 1):
        f0, f1 = rim_back(x0, .03), rim_back(x1, .03)                                          # the foot follows the table's curve
        def V(x, y, z): return (s * x, y, z)
        def quad(q, shade, up): p.face([V(*k) for k in q], SLATE, shade, up=(up[0] * s, up[1], up[2]))
        quad([(x0, f0, 0), (x1, f1, 0), (x1, f1, foot), (x0, f0, foot)], 1.1, (0, -1, 0))
        quad([(x0, f0, foot), (x1, f1, foot), (x1, y0, bend), (x0, y0, bend)], 1.45, (0, -1, 1))
        quad([(x0, y0, bend), (x1, y0, bend), (x1, y0, top), (x0, y0, top)], 1.25, (0, -1, 0))
        quad([(x0, y1, 0), (x1, y1, 0), (x1, y1, top), (x0, y1, top)], 1.25, (0, 1, 0))
        quad([(x0, y0, top), (x1, y0, top), (x1, y1, top), (x0, y1, top)], 1.3, (0, 0, 1))
        for x, fy, o in ((x0, f0, -1), (x1, f1, 1)): quad([(x, fy, 0), (x, y1, 0), (x, y1, top), (x, y0, top), (x, y0, bend), (x, fy, foot)], 1.15, (o, 0, 0))
        # a gold band where it straightens
        for z0, z1 in ((bend + .012, bend + .030),):
            G = [(x0 - .003, y0 - .003), (x1 + .003, y0 - .003), (x1 + .003, y1 + .003), (x0 - .003, y1 + .003)]
            for j in range(4):
                q, r = G[j], G[(j + 1) % 4]; p.face([V(*q, z0), V(*r, z0), V(*r, z1), V(*q, z1)], GOLD2, 1.05, up=(s * ((q[0] + r[0]) / 2 - (x0 + x1) / 2), (q[1] + r[1]) / 2 - (y0 + y1) / 2, 0))
    return p.make('Whack_Scoreboard')


bpy.ops.wm.read_factory_settings(use_empty=True)
made = [table(), board()]
for o in made:
    o.data.calc_loop_triangles(); v = [q.co for q in o.data.vertices]
    print('##', o.name, len(o.data.polygons), 'faces', len(o.data.loop_triangles), 'triangles', [tuple(round(f(q[k] for q in v), 4) for k in range(3)) for f in (min, max)])
    o.select_set(True)
os.makedirs(OUT, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Whack_Workbench.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', colors_type='SRGB', use_mesh_modifiers=False, use_triangles=True, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Whack_Workbench.blend'), compress=True)

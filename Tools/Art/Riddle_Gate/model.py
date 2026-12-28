"""The riddle gate of the Back Road: a slate wall with three doors, one leaf (and its two halves for the BONK, and the planks
it bursts into), the gold frame of the door the player is in, its pointer, and the wall's snow at Christmas.
blender -b --factory-startup -P model.py ; writes Riddle_Gate.blend and Assets/Models/Riddle_Gate/Riddle_Gate.fbx.
Wood, slate, straps and studs are painted on the Castle Doors' picture (../Castle_Doors/layout.py says where): after a change of
that layout, run this again. Vertex colours: a tint, and in alpha how much a part shines by itself (Riddle Gate.shader).
Space: x right, z up, d towards the runner; the doors' plane is d 0. Front = Blender -Y = Unity +Z. Metres."""
import bpy, math, os, sys
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); sys.dont_write_bytecode = True; sys.path.insert(0, os.path.join(HERE, '..', 'Castle_Doors'))
import layout as L
OUT = os.path.abspath(os.path.join(HERE, '..', '..', '..', 'Assets', 'Models', 'Riddle_Gate')); os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
cos, sin = math.cos, math.sin

# ---- the same small kit as the castle doors' model.py
def U(name, u, v):
    x, y, w, h = L.RECT[name]; W, H, ppm = L.PATCHES[name]
    if ppm == 1: px, py = 4 + (w - 8) * u, 2 + (h - 4) * v
    else: px, py = u / W * w, v / H * h
    px, py = min(max(px, .5), w - .5), min(max(py, .5), h - .5); return ((x + px) / L.N, 1 - (y + h - py) / L.N)
def inset(o, c):
    out = []; n = len(o)
    for i in range(n):
        a, b, d = Vector(o[i - 1]), Vector(o[i]), Vector(o[(i + 1) % n]); e, f = (b - a).normalized(), (d - b).normalized()
        n1, n2 = Vector((-e.y, e.x)), Vector((-f.y, f.x)); m = n1 + n2; k = m.dot(n1); out.append(tuple(b + m * (c / k)) if abs(k) > 1e-6 else tuple(b + n1 * c))
    return out
def strips(n): return [(i, i + 1, n - 2 - i, n - 1 - i) for i in range((n - 1) // 2)] if n % 2 == 0 else [(i, i + 1, n - 2 - i, n - 1 - i) for i in range(n // 2 - 1)] + [(n // 2 - 1, n // 2, n // 2 + 1)]
WHITE = (1, 1, 1, 0)
class M:
    def __init__(s): s.v = []; s.f = []; s.idx = {}; s.col = WHITE
    def tint(s, r, g, b, own=0): s.col = (r / 255, g / 255, b / 255, own); return s
    def plain(s, own=0): s.col = (1, 1, 1, own); return s
    def vert(s, p):
        k = tuple(round(c, 5) for c in p)
        if k not in s.idx: s.idx[k] = len(s.v); s.v.append(Vector((p[0], -p[2], p[1])))
        return s.idx[k]
    def face(s, pts, uvs):
        q = [s.vert(p) for p in pts]
        if len(set(q)) >= 3: s.f.append((q, uvs, s.col))
    def slab(s, o, d0, d1, ch, front, edge, side, back=False):
        """A flat plate: outline o (anticlockwise from the front), d0 out to d1, its front edge cut by ch; no back (nobody sees it) unless asked."""
        s.idx = {}; n = len(o); inn = inset(o, ch) if ch else o; ring = lambda pts, d: [(p[0], p[1], d) for p in pts]
        F, C, B = ring(inn, d1), ring(o, d1 - ch), ring(o, d0); name, fn = front
        for q in strips(n): s.face([F[i] for i in q], [U(name, *fn(*inn[i])) for i in q])
        for i in range(n):
            j = (i + 1) % n; a, b = C[i], C[j]; l = math.hypot(b[0] - a[0], b[1] - a[1]) or 1; up = -(b[0] - a[0]) / l; v = .5 + .40 * up
            if ch: s.face([C[i], C[j], F[j], F[i]], [U(edge, .1, v - .08), U(edge, .9, v - .08), U(edge, .9, v + .08), U(edge, .1, v + .08)])
            s.face([B[i], B[j], C[j], C[i]], [U(side, .1, v - .1), U(side, .9, v - .1), U(side, .9, v + .1), U(side, .1, v + .1)])
        if back:
            for q in strips(n): s.face([B[i] for i in reversed(q)], [U(side, .2 + .6 * (k % 2), .15 + .2 * (k // 2)) for k in range(len(q))])
        return s
    def box(s, x0, x1, z0, z1, d0, d1, sw, ch=0, edge=None, back=False):
        return s.slab([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], d0, d1, ch, (sw, lambda x, z: (.2 + .6 * (x > (x0 + x1) / 2), .35 + .5 * (z > (z0 + z1) / 2))), edge or sw, sw, back)
    def dome(s, x, z, d, r, h, n=6):
        s.idx = {}; at = lambda k, a: (x + r * k * cos(a), z + r * k * sin(a)); A = [2 * math.pi * (i + .5) / n for i in range(n)]; uv = lambda p: U('stud', .03 + (p[0] - x) / r * .029, .03 + (p[1] - z) / r * .029)
        lo = [(*at(1, a), d) for a in A]; mid = [(*at(.72, a), d + h * .72) for a in A]; top = (x, z, d + h)
        for i in range(n):
            j = (i + 1) % n; s.face([lo[i], lo[j], mid[j], mid[i]], [uv(p) for p in (lo[i], lo[j], mid[j], mid[i])]); s.face([mid[i], mid[j], top], [uv(p) for p in (mid[i], mid[j], top)])
    def gem(s, x, z, d, r, h):
        s.idx = {}; o = [(x, z - r), (x + r, z), (x, z + r), (x - r, z)]; uv = lambda p: U('gem', .045 + (p[0] - x) / r * .043, .045 + (p[1] - z) / r * .043)
        for i in range(4): a, b = (*o[i], d), (*o[(i + 1) % 4], d); s.face([a, b, (x, z, d + h)], [uv(a), uv(b), uv((x, z))])
    def make(s, name, pivot=(0, 0), smooth=35):
        me = bpy.data.meshes.new(name); me.from_pydata([v - Vector((pivot[0], 0, pivot[1])) for v in s.v], [], [f[0] for f in s.f]); uv = me.uv_layers.new(name='UVMap'); col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
        for p, (q, uvs, c) in zip(me.polygons, s.f):
            for k, l in enumerate(p.loop_indices): uv.data[l].uv = uvs[k]; col.data[l].color_srgb = c
        me.materials.append(MAT); me.validate(); ob = bpy.data.objects.new(name, me); ob.location = (pivot[0], 0, pivot[1]); bpy.context.collection.objects.link(ob)
        bpy.context.view_layer.objects.active = ob; ob.select_set(True); bpy.ops.object.shade_smooth_by_angle(angle=math.radians(smooth)); ob.select_set(False); return ob
MAT = bpy.data.materials.new('Riddle_Gate_Mat')

# ---- sizes
LANE = 1.6; HALF = .64; TOP = 2.20                          # a lane, half a leaf, its top
WALLX = 2.56; PZ = (2.46, 4.02)                             # half the wall, the panel's foot and top
SHIELD = [(0, .66), (.27, .84), (.42, 1.10), (.46, 1.68), (.24, 1.68), (0, 1.75), (-.24, 1.68), (-.46, 1.68), (-.42, 1.10), (-.27, .84)]
GOLD, ENAMEL, EMERALD, SNOW = (255, 205, 72), (16, 84, 58), (18, 118, 80), (236, 243, 252)
long = lambda name, x0, x1, z0, z1: (name, lambda x, z: ((z - z0) / (z1 - z0) * L.PATCHES[name][0], (x - x0) / (x1 - x0) * L.PATCHES[name][1]))     # a strip standing up
flat = lambda name, x0, x1, z0, z1: (name, lambda x, z: ((x - x0) / (x1 - x0) * L.PATCHES[name][0], (z - z0) / (z1 - z0) * L.PATCHES[name][1]))
wood = flat('bare_lucky', -HALF, HALF, 0, TOP)
rect = lambda x0, x1, z0, z1: [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]

def posts(m, xs):
    for x in xs:
        w = .155; m.slab(rect(x - w, x + w, 0, TOP), -.14, .10, .018, long('post', x - w, x + w, 0, TOP), 'slate_edge', 'slate_side')
        m.slab(rect(x - w - .035, x + w + .035, 0, .20), -.16, .14, .02, flat('foot', x - w - .035, x + w + .035, 0, .20), 'slate_edge', 'slate_side')
        m.plain(.25); m.dome(x, 1.16, .10, .055, .035); m.plain()
def wall():
    m = M(); posts(m, (-.5 * LANE, .5 * LANE)); m.make('Posts')     # (the two between the doors go down when a door gives way: nobody runs into one)
    m = M(); posts(m, (-1.5 * LANE, 1.5 * LANE))
    W, H, _ = L.PATCHES['lintel']                          # (its studs are painted; one length a door, so each has its gem in the middle)
    for i, (x0, x1) in enumerate(((-LANE * 1.5, -LANE / 2), (-LANE / 2, LANE / 2), (LANE / 2, LANE * 1.5))):
        c = (i - 1) * LANE; z0, z1 = TOP - .01, TOP + .25
        m.slab(rect(x0, x1, z0, z1), -.16, .15, .018, ('lintel', lambda x, z, c=c: (((x - c) / LANE + .5) * W, (z - z0) / (z1 - z0) * H)), 'slate_edge', 'slate_side')
        m.plain(.25); m.gem(c, (z0 + z1) / 2, .15, .088, .04); m.plain()
    for s in (-1, 1): m.box(*sorted((s * LANE * 1.5, s * WALLX)), TOP - .03, TOP + .27, -.18, .17, 'slate_edge', .018, 'slate_edge')
    m.tint(*GOLD, .55); m.box(-WALLX + .05, WALLX - .05, *PZ, -.10, .04, 'ivory', .03)
    m.tint(*ENAMEL, .75); m.box(-WALLX + .15, WALLX - .15, PZ[0] + .10, PZ[1] - .10, .04, .05, 'ivory'); m.plain()
    for x in (-2.23, -1.115, 0, 1.115, 2.23): m.box(x - .30, x + .30, PZ[1], PZ[1] + .30, -.12, .06, 'slate_edge', .02, 'slate_edge')
    return m.make('Wall')
def snow():
    m = M(); m.tint(*SNOW, .35)
    for x in (-2.23, -1.115, 0, 1.115, 2.23): m.box(x - .33, x + .33, PZ[1] + .28, PZ[1] + .37, -.14, .10, 'ivory', .03)
    for x in (-1.673, -.557, .557, 1.673): m.box(x - .27, x + .27, PZ[1] - .01, PZ[1] + .06, -.12, .08, 'ivory', .025)
    return m.make('Snow')
def strap(m, x0, x1, z, d=.03): m.slab(rect(x0, x1, z - .09, z + .09), d, d + .028, .008, ('strap_green', lambda x, y: ((x + HALF) / (2 * HALF) * 1.056, (y - z + .09) / .18 * .172)), 'gold_edge', 'gold_side')
def studs(m, xs, z, d=.058):
    m.plain(.25)
    for x in xs: m.gem(x, z, d, .062, .03) if x == 0 else m.dome(x, z, d, .042, .028)
    m.plain()
STRAPS = (1.985, .30)
def shield(m, back=False):
    m.tint(*GOLD, .5); m.slab(SHIELD, .03, .085, .022, ('ivory', lambda x, z: (.5, .5)), 'ivory', 'ivory', back)
    m.tint(*EMERALD, .7); m.slab(inset(SHIELD, .055), .085, .095, 0, ('ivory', lambda x, z: (.5, .5)), 'ivory', 'ivory'); m.plain()
def leaf(name, z0, z1, straps, pivot):
    m = M(); m.slab(rect(-HALF, HALF, z0, z1), -.03, .03, .012, wood, 'honey_edge', 'honey_side', True)
    for z in straps: strap(m, -HALF, HALF, z); studs(m, (-.45, 0, .45), z)
    if z1 > 1.7: shield(m)
    return m.make(name, pivot)
def planks():
    J = [-HALF, -.38, -.127, .127, .38, HALF]; n = 0
    def plank(o, z, bits):
        nonlocal n; m = M(); m.slab(o, -.03, .03, .012, wood, 'honey_edge', 'pale', True); xs = [p[0] for p in o]; zs = [p[1] for p in o]
        for s in bits: strap(m, min(xs), max(xs), s); studs(m, [x for x in (-.45, 0, .45) if min(xs) < x < max(xs)], s)
        m.make(f'Plank_{n}', ((min(xs) + max(xs)) / 2, (min(zs) + max(zs)) / 2)); n += 1
    for i, cut in enumerate((1.20, .82, 1.42, .95, 1.10)):        # five boards, each broken in two at its own height
        a, b = J[i], J[i + 1]; c = (a + b) / 2; t = .10 if i % 2 else -.10
        if i in (1, 3): plank([(a, .02), (b, .02), (b, TOP), (a, TOP)], 0, STRAPS); continue
        plank([(a, .02), (b, .02), (b, cut + t), (c, cut - t), (a, cut + t * .4)], 0, (STRAPS[1],)); plank([(a, cut + t * .4), (c, cut - t), (b, cut + t), (b, TOP), (a, TOP)], 0, (STRAPS[0],))
    m = M(); shield(m, True); m.make(f'Plank_{n}', (0, 1.2))
def frame():
    m = M(); m.tint(*GOLD, 1); a, b = HALF + .0, HALF + .13
    m.box(-b, -a, 0, TOP + .02, .15, .19, 'ivory', .015); m.box(a, b, 0, TOP + .02, .15, .19, 'ivory', .015); m.box(-b, b, TOP + .02, TOP + .15, .15, .19, 'ivory', .015); m.make('Frame')
    m = M(); m.tint(*GOLD, 1); m.slab([(0, 0), (.24, .25), (.105, .25), (.105, .44), (-.105, .44), (-.105, .25), (-.24, .25)], -.03, .03, .012, ('ivory', lambda x, z: (.5, .5)), 'ivory', 'ivory', True); m.make('Pointer')

wall(); snow(); leaf('Leaf', .02, TOP, STRAPS, (0, 0)); leaf('Low', .02, .60, (STRAPS[1],), (0, .02)); leaf('Top', .60, TOP, (STRAPS[0],), (0, .60)); planks(); frame()
sys.path.pop(0); all_ = 0
for o in bpy.data.objects:
    t = sum(len(p.vertices) - 2 for p in o.data.polygons); all_ += t; print(f'{o.name}: {t} triangles')
print('all', all_)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Riddle_Gate.blend'), compress=True)
for o in bpy.data.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Riddle_Gate.fbx'), use_selection=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, mesh_smooth_type='OFF', use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False, colors_type='SRGB', prioritize_active_color=False)

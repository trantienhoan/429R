"""The small models of the two trials of 28 December 2026 (plan/game/429-Gate2-Pressure-and-Gate3-Smash.md): the Expert
boxer's steel bucket, and what flies apart in Ball Valley's crash lane. The same low-poly pieces and the same palette
(Xmas_Palette.png) as build_winter_sports.py, whose Model class it uses. Nothing of the user's is opened or saved.

  blender.exe -b --factory-startup --python Tools/SportsArt/build_smash.py -- <out folder> <Xmas_Palette.png> [<folder for pictures>]

Writes <out>/Smash_Kit.fbx. In Unity: metres, Y up, fronts along Z.
- Steel_Bucket_0, _1, _2: whole, one dent, two dents. Upside down, its rim at 0. Materials: metal, stripe (white: tinted like
  his gloves), rim.
- Smash_Fence: 1.8 m of low wooden fence, its foot at 0. Smash_Plank, Smash_Bit_0 to _2, Smash_Snow: what flies about when a wooden
  thing, a box or a snowman breaks.
"""
import bpy, math, os, sys
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT, PALETTE, SHOTS = (sys.argv[sys.argv.index("--") + 1:] + [None])[:3]
source = open(os.path.join(HERE, "build_winter_sports.py"), encoding="utf-8").read()
exec(compile(source[:source.index("# The pin:")], "build_winter_sports.py", "exec"))
WOOD, WOOD_DARK, METAL, STEEL_DARK = 23, 6, 22, 22

def slot(name):
    m = MAT.copy(); m.name = name
    return m
STRIPE, RIM = slot("Smash_Stripe"), slot("Smash_Rim")

class Pail(Model):
    """A round wall with dents pushed into it, closed by an inner wall."""
    N = 18
    def wall(s, rings, dents, thick):
        out, inn = [], []
        for r, z in rings:
            a, b = [], []
            for i in range(s.N):
                t = 2 * math.pi * (i + 0.5) / s.N
                p = Vector((math.cos(t) * r, math.sin(t) * r, z)); push = 0
                for at, high, wide, deep in dents:
                    c = Vector((math.cos(at) * r, math.sin(at) * r, high)); d = (p - c).length / wide
                    if d < 1: push = max(push, deep * (1 - d * d))
                d = Vector((math.cos(t), math.sin(t), 0))
                a.append(p - d * push); b.append(p - d * (push + thick))
            out.append(a); inn.append(b)
        return out, inn

def bucket(name, dents):
    R1, R0, H, T = 0.205, 0.158, 0.27, 0.012
    s = Pail(name); n = s.N
    zs = [0.0, 0.045, 0.085, 0.125, 0.165, 0.21, 0.25, H]
    rings = [(R1 + (R0 - R1) * z / H, z) for z in zs]
    out, inn = s.wall(rings, dents, T)
    V = lambda rows: [[s.bm.verts.new(p) for p in row] for row in rows]
    o, i_ = V(out), V(inn)
    slots = []
    def put(pts, col, light, mat=0):
        f = s.face(pts, col, light); f.material_index = mat
    for k in range(len(zs) - 1):
        stripe = k in (2,)
        for i in range(n):
            j = (i + 1) % n
            # (Lit from above and the front left, as if it were beaten by hand: flat faces, not a mirror.)
            t = 2 * math.pi * (i + 1) / n
            light = 0.52 + 0.24 * math.cos(t - math.radians(235)) + 0.10 * ((i * 7 + k * 3) % 3 - 1)
            flat = sum(((out[k][q] - out[k + 1][q]).length - (Vector((rings[k][0], 0, zs[k])) - Vector((rings[k + 1][0], 0, zs[k + 1]))).length) ** 2 for q in (i, j)) > 1e-7
            if flat: light -= 0.30
            put([o[k][i], o[k][j], o[k + 1][j], o[k + 1][i]], WHITE if stripe else METAL, (0.75 if not flat else 0.3) if stripe else light, 1 if stripe else 0)
            put([i_[k][j], i_[k][i], i_[k + 1][i], i_[k + 1][j]], METAL, 0.05)
    # Its bottom, up now: a little lower than its edge.
    for i in range(n):
        j = (i + 1) % n; put([o[-1][i], o[-1][j], i_[-1][j], i_[-1][i]], METAL, 0.95)
        put([o[0][j], o[0][i], i_[0][i], i_[0][j]], METAL, 0.3)
    top = [s.bm.verts.new(v.co + Vector((0, 0, -0.018))) for v in i_[-1]]; low = [s.bm.verts.new(v.co + Vector((0, 0, -0.03))) for v in i_[-1]]
    for i in range(n):
        j = (i + 1) % n
    put(top, METAL, 0.72); put(low[::-1], METAL, 0.05)
    for i in range(n):
        j = (i + 1) % n; put([top[j], top[i], low[i], low[j]], METAL, 0.3)
    # The rim folded over, broad.
    before = len(s.bm.faces)
    s.band(R1 - 0.006, 0.036, 0.022, n, METAL, 0.68, (0, 0, 0.004))
    s.bm.faces.ensure_lookup_table()
    for f in s.bm.faces[before:]: f.material_index = 2
    # Two rivets with their ears, and the handle hanging down behind.
    for side in (-1, 1):
        x = side * (R1 + 0.004)
        s.lathe([(0.030, -0.012), (0.030, 0.006), (0.018, 0.016)], 8, METAL, (0.55, 0.9))
        s.bm.verts.ensure_lookup_table()
        turn = Matrix.Translation(Vector((x * 0.945, 0, 0.066))) @ Matrix.Rotation(side * math.radians(90), 4, "Y")
        for v in s.bm.verts[-24:]: v.co = turn @ v.co
    pts = [Vector(((R1 + 0.012) * math.cos(a), 0.235 * math.sin(a), 0.062 - 0.10 * math.sin(a))) for a in (math.radians(180 * q / 9) for q in range(10))]
    rows = []
    for q, p in enumerate(pts):
        way = (pts[min(q + 1, 9)] - pts[max(q - 1, 0)]).normalized(); side = way.cross(Vector((0, 0, 1))).normalized(); up = side.cross(way)
        rows.append([s.bm.verts.new(p + (side * math.cos(w) + up * math.sin(w)) * 0.007) for w in (math.radians(90 * e + 45) for e in range(4))])
    for a, b in zip(rows, rows[1:]):
        for e in range(4): put([a[e], a[(e + 1) % 4], b[(e + 1) % 4], b[e]], METAL, (0.35, 0.8, 0.5, 0.2)[e])
    put(rows[0][::-1], METAL, 0.4); put(rows[-1], METAL, 0.4)
    # A tiny clover pressed into its front, over the stripe.
    r = R1 + (R0 - R1) * 0.19 / H
    slope = math.atan((R1 - R0) / H)
    before = len(s.bm.verts)
    for e in range(4):
        a = math.radians(45 + 90 * e); c = (0.0165 * math.cos(a), 0.0165 * math.sin(a))
        s.slab([(c[0] + 0.0145 * math.cos(2 * math.pi * q / 7), c[1] + 0.0145 * math.sin(2 * math.pi * q / 7)) for q in range(7)], -0.008, 0.012, METAL, 1.0, 0.35)
    s.bm.verts.ensure_lookup_table()
    move = Matrix.Translation(Vector((0, -r - 0.0015, 0.19))) @ Matrix.Rotation(-slope, 4, "X")
    for v in s.bm.verts[before:]: v.co = move @ v.co
    ob = s.done()
    ob.data.materials.append(STRIPE); ob.data.materials.append(RIM)
    return ob

front = math.radians(270)
D1 = (front - math.radians(46), 0.150, 0.115, 0.068)
D2 = (front + math.radians(58), 0.21, 0.125, 0.075)
D3 = (front + math.radians(150), 0.12, 0.09, 0.045)
buckets = [bucket("Steel_Bucket_0", []), bucket("Steel_Bucket_1", [D1]), bucket("Steel_Bucket_2", [D1, D2, D3])]

# ---- the crash lane
def beam(s, x0, x1, z0, z1, y0, y1, light, tip=0.0):
    top = [(x1, z1), ((x0 + x1) / 2, z1 + tip), (x0, z1)] if tip else [(x1, z1), (x0, z1)]
    s.slab([(x0, z0), (x1, z0)] + top, y0, y1, WOOD, light, light + 0.1)

def fence():
    s = Model("Smash_Fence")
    for z, l in ((0.26, 0.42), (0.62, 0.5)): beam(s, -0.9, 0.9, z, z + 0.11, -0.012, 0.03, l)
    for i, x in enumerate((-0.76, -0.38, 0.0, 0.38, 0.76)):
        lean = (0.0, 0.02, -0.015, 0.0, 0.02)[i]
        beam(s, x - 0.075 + lean, x + 0.075 + lean, 0.0, 0.80 + (0.0, 0.05, 0.02, 0.06, 0.0)[i], -0.05, -0.014, (0.66, 0.74, 0.62, 0.78, 0.68)[i], 0.085)
    return s.done()

def plank():
    s = Model("Smash_Plank")
    s.slab([(-0.19, -0.035), (0.15, -0.04), (0.20, 0.0), (0.14, 0.035), (-0.16, 0.04), (-0.21, 0.015)], -0.014, 0.014, WOOD, 0.7, 0.45)
    return s.done()

def bit(q):
    s = Model("Smash_Bit_%d" % q)
    s.slab([[(-0.10, -0.09), (0.11, -0.07), (0.07, 0.10), (-0.05, 0.08)], [(-0.09, -0.06), (0.10, -0.09), (0.02, 0.11)], [(-0.12, -0.03), (0.12, -0.05), (0.11, 0.05), (-0.10, 0.04)]][q],
           -0.008, 0.008, (25, 10, 9)[q], 0.75, 0.5)
    return s.done()

def snow():
    s = Model("Smash_Snow")
    s.ball(0.12, (0, 0, 0), WHITE, n=6, m=4, flat=0.9, light=(0.55, 1.0))
    return s.done()

lane = [fence(), plank(), bit(0), snow(), bit(1), bit(2)]

for o in bpy.context.scene.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Smash_Kit.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         bake_space_transform=True, axis_forward="-Z", axis_up="Y", path_mode="STRIP", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
if not SHOTS: sys.exit()

# ---- pictures
os.makedirs(SHOTS, exist_ok=True)
for q, o in enumerate(lane): o.location = ((-0.1, 0.62, 0.95, 1.3, 1.0, 1.3)[q], 0, -0.95 if q == 0 else -0.6 if q < 4 else -0.9); o.rotation_euler = (0, 0, math.radians(14))
for q, o in enumerate(buckets): o.location = (q * 0.6, 0, 0); o.rotation_euler = (math.radians(-14), 0, math.radians(18))
red = bpy.data.materials["Smash_Stripe"]
mix = red.node_tree.nodes; b2 = next(n for n in mix if n.type == "BSDF_PRINCIPLED")
for l in list(b2.inputs["Base Color"].links): red.node_tree.links.remove(l)
b2.inputs["Base Color"].default_value = (0.69, 0.033, 0.02, 1)
sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.view_settings.view_transform = "Standard"; sc.render.image_settings.file_format = "PNG"
world = bpy.data.worlds.new("w"); sc.world = world; world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (0.12, 0.2, 0.32, 1); bg.inputs[1].default_value = 1.0
def lamp(at, power, size):
    d = bpy.data.lights.new("l", "AREA"); d.energy = power; d.size = size; o = bpy.data.objects.new("l", d); sc.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector((0.6, 0, 0.1)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
lamp((-0.6, -1.6, 1.7), 45, 0.8); lamp((2.2, -1.0, 0.8), 12, 1)
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.5
at = Vector((0.6, 0, -0.35)); cam.location = at + Vector((-0.2, -3, 0.5)); cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.resolution_x, sc.render.resolution_y = 1300, 800; sc.render.filepath = os.path.join(SHOTS, "smash_kit.png"); bpy.ops.render.render(write_still=True)

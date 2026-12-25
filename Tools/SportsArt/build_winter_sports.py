"""The small models of the winter sports and the boxing club: snowman bowling pins (hat, nose and grin are their own pieces, so
they can fly off), the Champion's crown and belt, the snow stand the bowling balls lie on, and the snow faces of Ball Valley's caves. Each is made of closed, low-poly
pieces and uses the game's own Christmas palette (Xmas_Palette.png: 32 columns, light at the top). Nothing of the user's is
opened or saved.

  blender.exe -b --factory-startup --python Tools/SportsArt/build_winter_sports.py -- <out folder> <Xmas_Palette.png> [<folder for pictures>]

Writes <out>/Winter_Sports.fbx. In Unity: metres, Y up, fronts along Z; the pin's pivot is its foot.
"""
import bpy, bmesh, math, os, sys
from mathutils import Matrix, Vector

OUT, PALETTE, SHOTS = (sys.argv[sys.argv.index("--") + 1:] + [None])[:3]
os.makedirs(OUT, exist_ok=True)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
SNOW, CARROT, GREEN, COAL, GOLD, WHITE, RED = 0, 3, 10, 2, 9, 11, 25

class Model:
    """Faces with a palette column and a light (0 dark, 1 light). Blender's axes: x right, -y front, z up."""
    def __init__(s, name): s.name, s.bm = name, bmesh.new(); s.uv = s.bm.loops.layers.uv.new("UVMap")
    def face(s, pts, col, light):
        f = s.bm.faces.new(pts)
        for l in f.loops: l[s.uv].uv = ((col + 0.5) / 32, 0.03 + 0.94 * max(0, min(1, light)))
        return f
    def lathe(s, rings, n, col, lights, at=(0, 0, 0), turn=0.0, tip=False, squash=1.0):
        """Rings (radius, height) from the bottom up; closed at both ends (Tip: the top ring is one point)."""
        at = Vector(at)
        made = []
        for k, (r, z) in enumerate(rings):
            if tip and k == len(rings) - 1: made.append([s.bm.verts.new(at + Vector((r, 0, z)))])
            else: made.append([s.bm.verts.new(at + Vector((r * math.cos(turn + 2 * math.pi * i / n), squash * r * math.sin(turn + 2 * math.pi * i / n), z))) for i in range(n)])
        for k, (a, b) in enumerate(zip(made, made[1:])):
            for i in range(n):
                j = (i + 1) % n
                s.face([a[i], a[j], b[0]] if len(b) == 1 else [a[i], a[j], b[j], b[i]], col, lights[k])
        s.face(made[0][::-1], col, lights[0])
        if len(made[-1]) > 1: s.face(made[-1], col, lights[-1])
    def ball(s, r, at, col, n=10, m=6, flat=0.86, light=(0.35, 1.0), bottom=0.0):
        """A snowball, a little flat. Its lowest cap can be cut (Bottom, a share of the radius) so it stands."""
        rings, lights = [], []
        lo = -math.pi / 2 + (math.acos(1 - bottom) if bottom else math.pi / m * 0.62)
        for k in range(m):
            a = lo + (math.pi / 2 - math.pi / m * 0.62 - lo) * k / (m - 1)
            rings.append((r * math.cos(a), r * flat * math.sin(a))); lights.append(light[0] + (light[1] - light[0]) * (k + 0.5) / (m - 1))
        s.lathe(rings, n, col, lights, at)
    def gem(s, r, at, col, light=0.5):
        c = Vector(at); p = [s.bm.verts.new(c + Vector(d) * r) for d in ((1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
        for i in range(4):
            s.face([p[i], p[(i + 1) % 4], p[4]], col, light + 0.2); s.face([p[(i + 1) % 4], p[i], p[5]], col, light - 0.1)
    def band(s, r, h, thick, n, col, light, at=(0, 0, 0), squash=1.0):
        """A closed ring (a belt, a scarf)."""
        at = Vector(at); q = []
        for i in range(n):
            a = 2 * math.pi * i / n; d = Vector((math.cos(a), math.sin(a) * squash, 0))
            q.append([s.bm.verts.new(at + d * rr + Vector((0, 0, zz))) for rr, zz in ((r, -h / 2), (r + thick, -h / 2), (r + thick, h / 2), (r, h / 2))])
        for i in range(n):
            a, b = q[i], q[(i + 1) % n]
            for k, l in zip(range(4), (light - 0.25, light, light + 0.2, light - 0.15)): s.face([a[k], b[k], b[(k + 1) % 4], a[(k + 1) % 4]], col, l)
    def slab(s, outline, y0, y1, col, light, edge):
        """A flat piece facing the front (outline in x, z; anticlockwise from the front)."""
        a = [s.bm.verts.new((x, y0, z)) for x, z in outline]; b = [s.bm.verts.new((x, y1, z)) for x, z in outline]
        s.face(a, col, light); s.face(b[::-1], col, light - 0.3)
        for i in range(len(a)): s.face([a[i], b[i], b[(i + 1) % len(a)], a[(i + 1) % len(a)]], col, edge)
    def done(s):
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        open_edges = sum(len(e.link_faces) != 2 for e in s.bm.edges)
        mesh = bpy.data.meshes.new(s.name); s.bm.to_mesh(mesh); s.bm.free()
        ob = bpy.data.objects.new(s.name, mesh); bpy.context.scene.collection.objects.link(ob); mesh.materials.append(MAT)
        print("MODEL", s.name, "verts", len(mesh.vertices), "tris", sum(len(p.vertices) - 2 for p in mesh.polygons), "open edges", open_edges, "size", [round(v, 3) for v in ob.dimensions])
        assert open_edges == 0
        return ob

MAT = bpy.data.materials.new("Xmas_Palette"); MAT.use_nodes = True
bsdf = next(n for n in MAT.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
tex = MAT.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = bpy.data.images.load(PALETTE)
MAT.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"]); bsdf.inputs["Roughness"].default_value = 0.6

# The pin: 0.62 m high without its hat, 0.36 m wide; it stands on a flat foot.
p = Model("Snow_Pin")
p.ball(0.18, (0, 0, 0.150), SNOW, bottom=0.18)
p.ball(0.125, (0, 0, 0.375), SNOW, n=9, m=5)
p.ball(0.095, (0, 0, 0.545), SNOW, n=9, m=5)
p.band(0.075, 0.045, 0.028, 10, RED, 0.7, (0, 0, 0.462))
p.slab([(0.02, 0.33), (0.062, 0.325), (0.07, 0.45), (0.03, 0.46)], -0.142, -0.108, RED, 0.85, 0.5)
for x in (-0.034, 0.034): p.gem(0.0155, (x, -0.086, 0.565), COAL, 0.45)
for z in (0.36, 0.41): p.gem(0.015, (-0.012, -0.122, z), COAL, 0.45)
pin = p.done()

# Its hat, 0.16 m high, the pivot in its brim's middle.
h = Model("Snow_Pin_Hat")
h.band(0.062, 0.036, 0.03, 10, WHITE, 0.8)
h.lathe([(0.078, 0.0), (0.066, 0.05), (0.035, 0.1), (0.028, 0.125)], 10, RED, (0.75, 0.9, 0.6), (0, 0, 0))
h.ball(0.026, (0, 0, 0.14), WHITE, n=6, m=4, light=(0.6, 1))
h.done()

n_ = Model("Snow_Pin_Nose")
n_.lathe([(0.017, 0), (0.0, 0.085)], 6, CARROT, (0.85,), tip=True)
nose = n_.done(); nose.data.transform(Matrix.Rotation(math.radians(90), 4, "X"))

# The grin: coal in a curve and one tooth.
g = Model("Snow_Pin_Grin")
for i in range(6):
    a = math.radians(-62 + 124 * i / 5); g.gem(0.0125, (0.046 * math.sin(a), 0, -0.034 * math.cos(a) + 0.012), COAL, 0.45)
g.slab([(-0.011, -0.018), (0.011, -0.018), (0.011, 0.0), (-0.011, 0.0)], -0.006, 0.006, WHITE, 1, 0.7)
g.done()

# The Champion's crown: five points with red stones on a gold band.
c = Model("Champion_Crown")
N = 10; R, T = 0.15, 0.022
low_o, low_i, top_o, top_i = [], [], [], []
for i in range(N):
    a = 2 * math.pi * (i + 0.5) / N - math.pi / 2 - math.pi / N; d = Vector((math.cos(a), math.sin(a), 0)); up = 0.185 if i % 2 == 0 else 0.095; out = 1.16 if i % 2 == 0 else 1.05
    low_o.append(c.bm.verts.new(d * R)); low_i.append(c.bm.verts.new(d * (R - T)))
    top_o.append(c.bm.verts.new(d * R * out + Vector((0, 0, up)))); top_i.append(c.bm.verts.new(d * (R * out - T) + Vector((0, 0, up))))
for i in range(N):
    j = (i + 1) % N; l = 0.9 if i % 2 else 0.68
    c.face([low_o[i], low_o[j], top_o[j], top_o[i]], GOLD, l); c.face([low_i[j], low_i[i], top_i[i], top_i[j]], GOLD, 0.25)
    c.face([low_i[i], low_i[j], low_o[j], low_o[i]], GOLD, 0.3); c.face([top_o[i], top_o[j], top_i[j], top_i[i]], GOLD, 1)
c.band(R - 0.004, 0.04, 0.02, N, GOLD, 0.62, (0, 0, 0.022))
for i in range(0, N, 2):
    a = 2 * math.pi * (i + 0.5) / N - math.pi / 2 - math.pi / N; d = Vector((math.cos(a), math.sin(a), 0))
    c.gem(0.026, d * R * 1.16 + Vector((0, 0, 0.2)), RED if i % 4 == 0 else GREEN, 0.7)
c.done()

# His belt: a green strap, a round gold plate with a clover on it, two small plates beside it.
b = Model("Champion_Belt")
b.band(0.30, 0.10, 0.02, 20, GREEN, 0.55, squash=0.92)
def disc(r, n, x=0, z=0): return [(x + r * math.cos(2 * math.pi * i / n), z + r * math.sin(2 * math.pi * i / n)) for i in range(n)]
F = -0.92 * 0.30
b.slab(disc(0.115, 10), F - 0.055, F - 0.005, GOLD, 0.62, 0.4)
b.slab(disc(0.088, 10), F - 0.066, F - 0.05, GOLD, 0.98, 0.75)
for t in range(4):
    a = math.radians(45 + 90 * t); b.slab(disc(0.031, 7, 0.036 * math.cos(a), 0.036 * math.sin(a)), F - 0.08, F - 0.06, GREEN, 0.95, 0.5)
for side in (-1, 1): b.slab([(side * 0.18 + x, z) for x, z in ((-0.032, -0.045), (0.032, -0.045), (0.032, 0.045), (-0.032, 0.045))], F + 0.0, F + 0.05, GOLD, 0.85, 0.5)
b.done()

# The stand: packed snow with a dish on top, 0.72 m high.
s = Model("Snow_Stand")
s.lathe([(0.29, 0.0), (0.25, 0.10), (0.185, 0.34), (0.19, 0.58), (0.25, 0.69), (0.235, 0.735), (0.12, 0.70)], 12, SNOW, (0.35, 0.5, 0.7, 0.62, 1.0, 0.75, 0.6))
s.done()

# Ball Valley's living caves: a snowman's face behind each hole (the hole is his mouth). The cheeks and the upper lip are
# pieces of their own: the game bounces and lifts them. Pivots: the mound's foot, a cheek's middle, the lip's middle.
m = Model("Cave_Mound")
m.lathe([(1.75, 0.0), (1.68, 0.45), (1.38, 0.95), (0.85, 1.32), (0.0, 1.46)], 14, SNOW, (0.45, 0.65, 0.85, 1.0), squash=0.42, tip=True)
for x in (-0.5, 0.5): m.gem(0.15, (x, -0.52, 0.98), COAL, 0.5)
m.done()
n2 = Model("Cave_Nose")
n2.lathe([(0.13, 0), (0.0, 0.6)], 7, CARROT, (0.9,), tip=True)
n2.done().data.transform(Matrix.Rotation(math.radians(82), 4, "X"))
k = Model("Cave_Cheek")
k.ball(0.42, (0, 0, 0), SNOW, n=10, m=6)
k.done()
l = Model("Cave_Lip")
rings = []
for i in range(11):
    a = math.radians(180 * i / 10); c0 = Vector((-1.15 * math.cos(a), 0, 0.42 * math.sin(a))); d = Vector((-math.cos(a), 0, math.sin(a))).normalized(); r = 0.15 + 0.05 * math.sin(a)
    rings.append([l.bm.verts.new(c0 + d * (r * math.cos(2 * math.pi * q / 6)) + Vector((0, r * math.sin(2 * math.pi * q / 6), 0))) for q in range(6)])
for a, c1 in zip(rings, rings[1:]):
    for q in range(6): l.face([a[q], c1[q], c1[(q + 1) % 6], a[(q + 1) % 6]], RED, (0.8, 0.95, 0.7, 0.45, 0.4, 0.6)[q])
l.face(rings[0], RED, 0.5); l.face(rings[-1][::-1], RED, 0.5)
l.done()

for o in bpy.context.scene.objects: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Winter_Sports.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         bake_space_transform=True, axis_forward="-Z", axis_up="Y", path_mode="STRIP", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
if not SHOTS: sys.exit()

# ---- pictures (the pin dressed, the crown, the belt, the stand)
os.makedirs(SHOTS, exist_ok=True)
D = bpy.data.objects
D["Snow_Pin_Hat"].location = (0, 0.01, 0.605); D["Snow_Pin_Hat"].rotation_euler = (math.radians(-8), math.radians(6), 0)
D["Snow_Pin_Nose"].location = (0, -0.09, 0.545); D["Snow_Pin_Grin"].location = (0, -0.095, 0.515)
D["Cave_Lip"].location = (0, -0.62, 0.35); D["Cave_Nose"].location = (0, -0.55, 0.78); D["Cave_Cheek"].location = (-1.05, -0.4, 0.55)
for name in ("Cave_Mound", "Cave_Lip", "Cave_Nose", "Cave_Cheek"): D[name].scale = (0.42,) * 3; D[name].location = D[name].location * 0.42 + Vector((2.35, 0, 0))
for name, x in (("Champion_Crown", 0.55), ("Champion_Belt", 1.2), ("Snow_Stand", -0.65)): D[name].location.x = x
D["Champion_Crown"].location.z = 0.2; D["Champion_Belt"].location.z = 0.3
sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 48; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.view_settings.view_transform = "Standard"; sc.render.image_settings.file_format = "PNG"
world = bpy.data.worlds.new("w"); sc.world = world; world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (0.12, 0.2, 0.32, 1); bg.inputs[1].default_value = 1.0
def lamp(at, power, size):
    d = bpy.data.lights.new("l", "AREA"); d.energy = power; d.size = size; o = D.new("l", d); sc.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector((0.3, 0, 0.3)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
lamp((-1.2, -2.2, 2.4), 90, 1.2); lamp((2.4, -1.6, 1.0), 25, 1.5)
cam = D.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = "ORTHO"; cam.data.ortho_scale = 4.4
at = Vector((1.1, 0, 0.4)); cam.location = at + Vector((-0.5, -3, 0.7)); cam.rotation_euler = (at - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.resolution_x, sc.render.resolution_y = 1500, 620; sc.render.filepath = os.path.join(SHOTS, "winter_sports.png"); bpy.ops.render.render(write_still=True)

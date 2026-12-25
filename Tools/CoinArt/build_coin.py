"""The Clover Coin of 429R: an eight-sided gold coin with a cut-emerald four-leaf clover on both faces (the revive coin is
round, with a skull). Builds the model, its palette and the icon. Nothing of the user's is opened or saved.

  blender.exe -b --factory-startup --python Tools/CoinArt/build_coin.py -- <out folder> [<folder for pictures>]

Writes  <out>/Clover_Coin.fbx, <out>/Clover_Coin_Palette.png, <out>/Clover_Coin.png (the icon, 256 px)
In Unity: the face looks along Z, Y up, 0.12 m high, the pivot in the middle.
"""
import bpy, bmesh, math, os, struct, sys, zlib
from mathutils import Vector

OUT, SHOTS = (sys.argv[sys.argv.index("--") + 1:] + [None])[:2]
os.makedirs(OUT, exist_ok=True)
SIZE = 0.06     # metres: half the coin's height

# Two columns, gold and emerald, each from dark (v 0) to light (v 1).
GOLD = [(0.42, 0.20, 0.03), (0.80, 0.45, 0.05), (1.00, 0.72, 0.13), (1.00, 0.89, 0.45)]
GREEN = [(0.00, 0.17, 0.09), (0.01, 0.38, 0.19), (0.05, 0.62, 0.31), (0.50, 0.94, 0.62)]
ROWS = 64

def ramp(stops, t):
    t = max(0, min(1, t)) * (len(stops) - 1); i = min(int(t), len(stops) - 2); f = t - i
    return tuple(a + (b - a) * f for a, b in zip(stops[i], stops[i + 1]))

def palette(path):
    rows = []
    for y in range(ROWS):
        t = 1 - y / (ROWS - 1)
        rows.append(b"\0" + b"".join(bytes(round(v * 255) for v in ramp(s, t)) * 16 for s in (GOLD, GREEN)))
    def chunk(k, d): return struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d))
    open(path, "wb").write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 32, ROWS, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
bm = bmesh.new(); uv = bm.loops.layers.uv.new("UVMap")

def face(points, column, shade):
    f = bm.faces.new(points)
    for l in f.loops: l[uv].uv = ((column + 0.5) / 2, 0.02 + 0.96 * max(0, min(1, shade)))
    return f

# The coin: x right, z up, y away from the viewer (front = -y). One closed skin: rings from the back's face to the front's.
def ring(r, y): return [bm.verts.new((r * math.sin(math.radians(22.5 + 45 * i)), y, r * math.cos(math.radians(22.5 + 45 * i)))) for i in range(8)]
T, LOW = 0.17, 0.085
rings = [ring(0.74, LOW), ring(0.82, T), ring(1.08, T), ring(1.08, -T), ring(0.82, -T), ring(0.74, -LOW)]
shades = [0.40, 0.86, 0.60, 0.86, 0.40]
for a, b, s in zip(rings, rings[1:], shades):
    for i in range(8):
        j = (i + 1) % 8
        # (Neighbouring flats of the edge differ a little: it reads as cut, also in flat light.)
        face([a[i], a[j], b[j], b[i]], 0, s + (0.07 if i % 2 else -0.05))
face(rings[0], 0, 0.52); face(rings[-1][::-1], 0, 0.52)

# One leaf, pointing up: a heart with a ridge, like a cut stone. Closed (its bottom lies inside the gold).
HEART = [(0.0, 0.045), (0.175, 0.235), (0.285, 0.42), (0.275, 0.575), (0.165, 0.665), (0.0, 0.575)]
HEART += [(-x, z) for x, z in HEART[-2:0:-1]]
FOOT, EDGE, TOP = 0.06, 0.155, 0.235
for side in (-1, 1):
    for turn in range(4):
        c, s = math.cos(math.radians(45 + 90 * turn)), math.sin(math.radians(45 + 90 * turn))
        def at(x, z, y): return bm.verts.new((x * c + z * s, side * y, -x * s + z * c))
        low = [at(x, z, FOOT) for x, z in HEART]; high = [at(x * 0.97, 0.36 + (z - 0.36) * 0.97, EDGE) for x, z in HEART]
        tip = at(0, 0.37, TOP); n = len(HEART)
        for i in range(n):
            j = (i + 1) % n
            face([low[i], low[j], high[j], high[i]], 1, 0.22)
            mid = (high[i].co + high[j].co) / 2 - tip.co
            light = 0.62 + 0.30 * Vector((-0.5, 0, 0.85)).normalized().dot(mid.normalized())
            face([high[i], high[j], tip], 1, light)
        face(low[::-1], 1, 0.1)
for v in bm.verts: v.co *= SIZE / 1.0
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
open_edges = sum(len(e.link_faces) != 2 for e in bm.edges)
mesh = bpy.data.meshes.new("Clover_Coin"); bm.to_mesh(mesh); bm.free()
coin = bpy.data.objects.new("Clover_Coin", mesh); bpy.context.scene.collection.objects.link(coin)
print("COIN verts", len(mesh.vertices), "tris", sum(len(p.vertices) - 2 for p in mesh.polygons), "open edges", open_edges, "size", [round(v, 4) for v in coin.dimensions])

png = os.path.join(OUT, "Clover_Coin_Palette.png"); palette(png)
mat = bpy.data.materials.new("Clover_Coin"); mat.use_nodes = True
bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
tex = mat.node_tree.nodes.new("ShaderNodeTexImage"); tex.image = bpy.data.images.load(png); tex.interpolation = "Closest"
mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.35; bsdf.inputs["Metallic"].default_value = 0.0
mesh.materials.append(mat)

for o in bpy.context.scene.objects: o.select_set(o is coin)
bpy.context.view_layer.objects.active = coin
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Clover_Coin.fbx"), use_selection=True, object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                         bake_space_transform=True, axis_forward="-Z", axis_up="Y", path_mode="STRIP", mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)

# ---- pictures
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.samples = 64; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.render.film_transparent = True; sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
world = bpy.data.worlds.new("w"); sc.world = world; world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (1, 0.97, 0.9, 1); bg.inputs[1].default_value = 0.75
def lamp(at, power, size, colour):
    d = bpy.data.lights.new("l", "AREA"); d.energy = power; d.size = size; d.color = colour
    o = bpy.data.objects.new("l", d); sc.collection.objects.link(o); o.location = at; o.rotation_euler = (Vector((0, 0, 0)) - Vector(at)).to_track_quat("-Z", "Y").to_euler()
lamp((-0.25, -0.35, 0.35), 2.6, 0.2, (1, 0.95, 0.85)); lamp((0.35, -0.25, -0.1), 0.7, 0.3, (0.8, 1, 0.85))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"
def shot(path, px, turn, tilt, wide):
    coin.rotation_euler = (math.radians(tilt), 0, math.radians(turn)); cam.data.ortho_scale = wide
    cam.location = (0, -0.6, 0); cam.rotation_euler = (math.radians(90), 0, 0)
    sc.render.resolution_x = sc.render.resolution_y = px; sc.render.filepath = path; bpy.ops.render.render(write_still=True)
shot(os.path.join(OUT, "Clover_Coin.png"), 256, 20, -8, 0.139)
if SHOTS:
    os.makedirs(SHOTS, exist_ok=True)
    for i, (turn, tilt) in enumerate([(0, 0), (35, -12), (75, -8), (155, -14)]): shot(os.path.join(SHOTS, f"coin_{i}.png"), 420, turn, tilt, 0.15)

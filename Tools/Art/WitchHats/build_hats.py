"""The three room-choice hats of 429R (docs/clover-choices/429-Witch-Hats.md): blue, green and black, their palette and FBXs.

Run (nothing of the user's is opened or saved):
  blender.exe -b --factory-startup --python Tools/Art/WitchHats/build_hats.py -- [--render <folder>] [--no-export] [--force]

THE .BLEND IS THE MASTER NOW (user, 2026-12-24: "get me the blend file so I can edit it"). This script made its first version;
while Room_Choice_Hats.blend is there it writes nothing (only --no-export pictures). The hats go to Unity with export_hats.py.

Writes  Tools/Art/WitchHats/Room_Choice_Hats.blend         the editable source (three hats standing up, and their collider shapes)
        Assets/Models/RoomChoiceHats/Room_Hat_<colour>.fbx  only when that hat's shape changed (or --force)
        Assets/Models/RoomChoiceHats/Room_Hat_Palette.png
        Tools/Art/WitchHats/build_log.json                  sizes, triangle counts, shape hashes

A hat is built in its own view space, in brim diameters: r to the viewer's right, u up, f towards the viewer; the middle of the
flat ring it rests on is 0,0,0. The master in the .blend stands up like that (right +X, front -Y, up +Z), 0.48 m across.
The export turns it into the space of the prefab's root: the hats' roots are tilted 69 degrees and scaled 0.7 (the first hat
models lay so in their file), and the tables put each hat at its spot with the spot's own turn, so the turn is taken out here
and nothing on the prefabs has to change. The buckle looks at the table's +X side, where the player stands in both rooms.
"""
import bpy, hashlib, json, math, os, struct, sys, zlib
from mathutils import Matrix, Quaternion, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
OUT = os.path.join(REPO, "Assets", "Models", "RoomChoiceHats")
PALETTE = "Room_Hat_Palette.png"

D = 0.48                 # metres across the brim, on the table (the first hats: 0.47 x 0.50; the closest spots are 0.50 apart)
REST = -0.068            # where the resting ring lies under the prefab's pivot (as before: the hat drops 7 mm onto the table)
ROOT_SCALE = 0.7
SIDES = 14               # of the brim, the band and the crown: their corners stand in line, a flat side in front
# The turn a hat has on every hat table (Hat_1_Pos for green, Hat_2_Pos / Hat_3_Pos for black and blue), Unity x, y, z, w.
SPOT_1 = (0.398984939, 0.583610237, -0.398525119, 0.5842841)
SPOT_23 = (0.402011484, 0.5856704, -0.395491481, 0.5822058)

# ---------------------------------------------------------------------------------------------- palette
# A column is one colour from dark (bottom) over its own colour to light (top).
COLUMN, ROWS = 8, 128
COLOURS = [               # dark, the colour, light
    ("blue", "#1B2F7A", "#305BC5", "#6E93F2"), ("blue under", "#0E1840", "#1B2C6B", "#2E4796"),
    ("green", "#175227", "#369446", "#74CC74"), ("green under", "#0B2A16", "#174A26", "#2C6E3C"),
    ("black", "#1C1B28", "#363449", "#7369A8"), ("black under", "#121119", "#252333", "#413D5C"),
    ("gold", "#9A5F10", "#EDB021", "#FFE27A"), ("buckle middle", "#2E1A0C", "#54341A", "#7A5230"),
]
INDEX = {c[0]: i for i, c in enumerate(COLOURS)}
GOLD, MIDDLE = INDEX["gold"], INDEX["buckle middle"]


def rgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def write_palette(path):
    rows = []
    for y in range(ROWS):                                   # PNG rows run from the top
        s = 1 - y / (ROWS - 1)
        row = b"\0"
        for _, dark, mid, light in COLOURS:
            a, b, k = (rgb(dark), rgb(mid), s * 2) if s < 0.5 else (rgb(mid), rgb(light), s * 2 - 1)
            row += bytes(round((p + (q - p) * k) * 255) for p, q in zip(a, b)) * COLUMN
        rows.append(row)
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    png = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", len(COLOURS) * COLUMN, ROWS, 8, 2, 0, 0, 0))
           + chunk(b"sRGB", b"\0") + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))
    if not os.path.exists(path) or open(path, "rb").read() != png:
        open(path, "wb").write(png)


def uv_of(column, shade):
    """Shade 0 = the dark end, 0.5 = the colour itself, 1 = the light end."""
    s = max(0.0, min(1.0, shade))
    return ((column + 0.5) / len(COLOURS), (0.5 + s * (ROWS - 1)) / ROWS)


# ---------------------------------------------------------------------------------------------- shape
def jitter(*key):
    """-1..1, always the same for the same key."""
    return int.from_bytes(hashlib.md5(repr(key).encode()).digest()[:4], "big") / 0xFFFFFFFF * 2 - 1


LIGHT = Vector((-0.35, 0.80, 0.50)).normalized()


class Shape:
    """Flat triangles in view space (r, u, f) with a palette column and a shade per corner."""
    def __init__(self, side):
        self.tris, self.side = [], side

    def tri(self, a, b, c, out, column, base=0.5, spread=0.22, tone=0.05, key=(), edge=0.0):
        a, b, c = Vector(a), Vector(b), Vector(c)
        n = (b - a).cross(c - a)
        if n.length < 1e-9:
            return
        if n.dot(Vector(out)) < 0:
            b, c, n = c, b, -n
        n.normalize()
        l = Vector((-LIGHT.x * self.side, LIGHT.y, LIGHT.z))  # the mirrored hat is lit from its own other side
        t = base + spread * (n.dot(l) - 0.45) + tone * jitter(*key)
        mid = (a.y + b.y + c.y) / 3
        self.tris.append(((a, b, c), column, [t + edge * (p.y - mid) for p in (a, b, c)]))

    def quad(self, a, b, c, d, out, column, flip=False, **k):
        """a b on one ring, c d (over a and b) on the next. Two facets, each with its own tone."""
        key = k.pop("key", ())
        one, two = ((a, b, d), (a, d, c)) if not flip else ((a, b, c), (b, d, c))
        self.tri(*one, out, column, key=(*key, 0), **k)
        self.tri(*two, out, column, key=(*key, 1), **k)


def turn(i):
    return 2 * math.pi * (i % SIDES) / SIDES


def brim(s, main, under, seed):
    def wave(a):
        return 0.011 * math.sin(2 * a + 0.6 + seed) + 0.006 * math.sin(3 * a + 1.9 * seed)
    def ring(radius, height, waves, rough=0.0):
        pts = []
        for i in range(SIDES):
            a = turn(i)
            q = radius * (1 + rough * jitter("brim", seed, i))
            pts.append(Vector((q * math.cos(a), height + waves * wave(a), q * math.sin(a))))
        return pts
    inner, mid = ring(0.262, 0.112, 0.0), ring(0.385, 0.071, 0.35, 0.012)
    edge = ring(0.473, 0.047, 1.0)
    top, low = ring(0.4985, 0.044, 1.0), ring(0.4985, 0.021, 1.0)
    back = ring(0.470, 0.019, 1.0)
    rest, open_, hole = ring(0.365, 0.0, 0.0), ring(0.245, 0.0, 0.0), ring(0.225, 0.075, 0.0)
    up, down = Vector((0, 1, 0)), Vector((0, -1, 0))
    for i in range(SIDES):
        j = (i + 1) % SIDES
        out = Vector((edge[i] + edge[j]).to_tuple()); out.y = 0; out.normalize()
        k = dict(key=("top", seed, i))
        s.quad(inner[i], inner[j], mid[i], mid[j], up, main, flip=i % 2 == 0, base=0.45, spread=0.30, **k)
        s.quad(mid[i], mid[j], edge[i], edge[j], up, main, flip=i % 2 == 1, base=0.49, spread=0.30, key=("lip", seed, i))
        # The gold piping: its top, its outer face and a little of its under side.
        s.quad(edge[i], edge[j], top[i], top[j], up, GOLD, base=0.72, spread=0.12, tone=0.02, key=("p", i))
        s.quad(top[i], top[j], low[i], low[j], out, GOLD, base=0.52, spread=0.22, tone=0.03, key=("q", i))
        s.quad(low[i], low[j], back[i], back[j], down, GOLD, base=0.42, spread=0.10, tone=0.02, key=("r", i))
        # Under it: up to the flat ring it rests on, and the hat's opening.
        s.quad(back[i], back[j], rest[i], rest[j], down, under, base=0.62, spread=0.10, tone=0.03, key=("u", i))
        s.quad(rest[i], rest[j], open_[i], open_[j], down, under, base=0.56, spread=0.10, tone=0.03, key=("v", i))
        s.quad(open_[i], open_[j], hole[i], hole[j], -out, under, base=0.30, spread=0.14, tone=0.02, key=("w", i))
    for i in range(1, SIDES - 1):
        s.tri(hole[0], hole[i], hole[i + 1], down, under, base=0.16, spread=0.0, tone=0.0)
    return [*top, *low, *rest]


BAND = ((0.292, 0.092), (0.266, 0.196))                      # radius and height: its foot, its top


def band(s):
    def ring(radius, height):
        return [Vector((radius * math.cos(turn(i)), height, radius * math.sin(turn(i)))) for i in range(SIDES)]
    foot, belly, top, lip = ring(*BAND[0]), ring(0.2830, 0.180), ring(*BAND[1]), ring(0.240, 0.193)
    belly = [f.lerp(t, 0.86) for f, t in zip(foot, ring(BAND[1][0] + 0.007, BAND[1][1]))]
    for i in range(SIDES):
        j = (i + 1) % SIDES
        out = foot[i] + foot[j]; out.y = 0
        s.quad(foot[i], foot[j], belly[i], belly[j], out, GOLD, flip=i % 2 == 0, base=0.42, spread=0.20, tone=0.035, key=("band", i))
        s.quad(belly[i], belly[j], top[i], top[j], out + Vector((0, 0.3, 0)), GOLD, base=0.70, spread=0.14, tone=0.02, key=("bevel", i))
        s.quad(top[i], top[j], lip[i], lip[j], Vector((0, 1, 0)), GOLD, base=0.62, spread=0.10, tone=0.02, key=("bandtop", i))


def buckle(s):
    # In front, over the band, leaning back with the hat; its walls run on into the crown.
    c = math.cos(math.pi / SIDES)
    lo, hi = Vector((0, BAND[0][1], BAND[0][0] * c)), Vector((0, 0.262, 0.2465 * c))
    v = (hi - lo).normalized(); u = Vector((1, 0, 0)); w = u.cross(v)
    at = lo.lerp(hi, 0.5)
    def sq(half, depth):
        return [at + u * (x * half) + v * (y * half) + w * depth for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    # (outer wall, outer bevel, flat face, inner bevel, wall of the recess, the dark middle)
    rings = [sq(0.098, -0.034), sq(0.098, 0.030), sq(0.087, 0.043), sq(0.060, 0.043), sq(0.053, 0.036), sq(0.050, 0.012)]
    side = (0.12, 0.44, 0.92, 0.50)                          # shade of the lower, right, upper and left side
    for step in range(5):
        a, b = rings[step], rings[step + 1]
        for i in range(4):
            j = (i + 1) % 4
            m = (a[i] + a[j]) / 2 - at
            out = w if step in (1, 2) else (m if step == 0 else -m) + w * 0.01
            if step == 2: base = 0.62 + (0.06 if i == 2 else -0.05 if i == 0 else 0.0)
            elif step in (0, 1): base = side[i] if step == 1 else side[i] * 0.8 + 0.02
            else: base = side[(i + 2) % 4] * (0.8 if step == 3 else 0.45)
            s.quad(a[i], a[j], b[i], b[j], out, GOLD, base=base, spread=0.0, tone=0.0)
    m = rings[5]
    s.tri(m[0], m[1], m[2], w, MIDDLE, base=0.42, spread=0.0, tone=0.0, edge=1.6)
    s.tri(m[0], m[2], m[3], w, MIDDLE, base=0.42, spread=0.0, tone=0.0, edge=1.6)
    return [p for r in rings[1:3] for p in r]


# The crown's rings up its curved middle line: across (towards the bend), up, lean (degrees), radius, how far the bend side is
# pulled in (< 1: a fold), and the depth front to back.
LONG = dict(rings=[(0.000, 0.190, 0, 0.245, 1.00, 1.00), (-0.006, 0.315, -2, 0.219, 1.00, 1.00), (-0.004, 0.425, 2, 0.190, 1.04, 0.98),
                   (0.016, 0.525, 17, 0.159, 1.16, 0.95), (0.068, 0.566, 43, 0.132, 0.66, 0.92), (0.176, 0.520, 103, 0.099, 1.12, 0.98),
                   (0.300, 0.440, 128, 0.066, 1.00, 1.00)], tip=(0.408, 0.292))
HOOK = dict(rings=[(0.000, 0.190, 0, 0.245, 1.00, 1.00), (-0.006, 0.305, -2, 0.216, 1.00, 1.00), (-0.004, 0.405, 3, 0.186, 1.04, 0.98),
                   (0.020, 0.495, 22, 0.152, 1.14, 0.95), (0.078, 0.530, 52, 0.123, 0.70, 0.92), (0.182, 0.482, 112, 0.092, 1.10, 0.98),
                   (0.266, 0.382, 160, 0.063, 1.00, 1.00)], tip=(0.246, 0.250))


def crown(s, main, under, plan, seed):
    side, rings = s.side, []
    for k, (x, u, lean, radius, pull, deep) in enumerate(plan["rings"]):
        t = math.radians(lean)
        e = Vector((-math.cos(t), math.sin(t), 0))           # away from the bend (up, once it hangs over)
        pts = []
        for i in range(SIDES):
            a = turn(i)
            c = math.cos(a)                                  # 1 = away from the bend, -1 = the bend's inner side
            q = radius * (1 + (pull - 1) * max(0.0, -c) ** 0.8) * (1 + (0.022 * jitter("crown", seed, k, i) if 0 < k < 6 else 0))
            p = Vector((x, u, 0)) + e * (q * c) + Vector((0, 0, 1)) * (radius * deep * math.sin(a))
            if 0 < k < 6:
                p += Vector((-e.y, -e.x, 0)) * (0.012 * jitter("rise", seed, k, i))
            pts.append(Vector((p.x * side, p.y, p.z)))
        rings.append((Vector((x * side, u, 0)), pts))
    tip = Vector((plan["tip"][0] * side, plan["tip"][1], 0.004))
    for k in range(len(rings) - 1):
        (m0, a), (m1, b) = rings[k], rings[k + 1]
        for i in range(SIDES):
            j = (i + 1) % SIDES
            out = (a[i] + a[j] + b[i] + b[j]) / 4 - (m0 + m1) / 2
            low = 0.12 if k == 3 and 5 <= i <= 8 else 0.0     # the fold itself lies in its own shade
            s.quad(a[i], a[j], b[i], b[j], out, main, flip=(i + k) % 2 == 0, base=0.44 - low, spread=0.40, tone=0.055, key=("c", seed, k, i), edge=0.35)
    m, last = rings[-1]
    for i in range(SIDES):
        j = (i + 1) % SIDES
        s.tri(last[i], last[j], tip, (last[i] + last[j]) / 2 - m, main, base=0.44, spread=0.40, tone=0.05, key=("tip", seed, i))
    return [p for _, pts in rings[1:] for p in pts] + [tip]


HATS = {                 # side the tip bends to (viewer's left = -1), its plan, its colours, the turn of its spot
    "Blue": (-1, LONG, "blue", SPOT_23), "Green": (1, LONG, "green", SPOT_1), "Black": (-1, HOOK, "black", SPOT_23),
}


# ---------------------------------------------------------------------------------------------- Blender
def mesh_of(name, points, faces, uvs=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata([(p.x, -p.z, p.y) for p in points], [], faces)      # right +X, front -Y, up +Z
    for poly in me.polygons:
        poly.use_smooth = False
    if uvs:
        layer = me.uv_layers.new(name="UVMap")
        for poly, uv in zip(me.polygons, uvs):
            for li, x in zip(poly.loop_indices, uv):
                layer.data[li].uv = x
    me.validate()
    me.update()
    return me


def build(name):
    side, plan, colour, spot = HATS[name]
    s = Shape(side)
    hull = brim(s, INDEX[colour], INDEX[colour + " under"], {"Blue": 0, "Green": 1, "Black": 2}[name])
    band(s)
    hull += buckle(s)
    hull += crown(s, INDEX[colour], INDEX[colour + " under"], plan, name)
    points, index, faces, uvs = [], {}, [], []
    for pts, column, shades in s.tris:
        ids = []
        for p in pts:
            key = tuple(round(x, 5) for x in p)
            if key not in index:
                index[key] = len(points)
                points.append(p * D)
            ids.append(index[key])
        if len(set(ids)) == 3:
            faces.append(ids)
            uvs.append([uv_of(column, x) for x in shades])
    ob = bpy.data.objects.new("Room_Hat_" + name, mesh_of("Room_Hat_" + name, points, faces, uvs))

    # Its collider: the hull of it, with few corners (an unseen shape of its own; Unity makes it convex anyway).
    import bmesh
    corners = []
    for p in hull:
        q = Vector((p.x * D, -p.z * D, p.y * D))
        if all((q - o).length > 0.012 for o in corners):
            corners.append(q)
    bm = bmesh.new()
    for q in corners:
        bm.verts.new(q)
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    shape = bpy.data.meshes.new("Room_Hat_" + name + "_Collider")
    bm.to_mesh(shape); bm.free()
    col = bpy.data.objects.new(shape.name, shape)
    col.display_type = "WIRE"
    col.hide_render = True

    digest = hashlib.sha256()
    for me in (ob.data, shape):
        for v in me.vertices:
            digest.update(struct.pack("<3f", *(round(x, 6) for x in v.co)))
        for p in me.polygons:
            digest.update(struct.pack("<3i", *p.vertices))
    for l in ob.data.uv_layers[0].data:
        digest.update(struct.pack("<2f", *(round(x, 5) for x in l.uv)))
    digest.update(struct.pack("<6f", *spot, REST, ROOT_SCALE))
    size = [max(v.co[i] for v in ob.data.vertices) - min(v.co[i] for v in ob.data.vertices) for i in (0, 2, 1)]
    open_edges = sum(1 for n in edge_use(ob.data).values() if n != 2)
    log = {"triangles": len(faces), "size_m": [round(x, 4) for x in size], "height_in_brims": round(size[1] / D, 3), "collider_corners": len(shape.vertices),
           "collider_triangles": len(shape.polygons), "tip_from_middle_m": round(max(abs(p.x) for p in hull[-1:]) * D, 4), "open_edges": open_edges, "shape": digest.hexdigest()[:16]}
    return ob, col, log, spot


def edge_use(me):
    use = {}
    for p in me.polygons:
        for e in p.edge_keys:
            use[e] = use.get(e, 0) + 1
    return use


def material():
    mat = bpy.data.materials.new("Room_Hat_Mat")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(OUT, PALETTE))
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.7
    return mat


def into_root(spot):
    """The master's space (Blender, standing up) -> the prefab root's space, as Blender coordinates for the FBX."""
    # Master (x, y, z) = right, away from the viewer, up. On the table (Unity): front = +X, up = +Y, right = +Z.
    table = Matrix(((0, -1, 0, 0), (0, 0, 1, REST), (1, 0, 0, 0), (0, 0, 0, 1)))
    x, y, z, w = spot
    out = Quaternion((w, x, y, z)).to_matrix().to_4x4().inverted()     # (the sums are the same in Unity's left-handed space)
    local = Matrix.Scale(1 / ROOT_SCALE, 4) @ out @ table
    # Unity (x, y, z) comes in from Blender (-x, -z, y) with the exporter's axes below.
    return Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))) @ local


def export(ob, col, spot):
    bpy.ops.object.select_all(action="DESELECT")
    turned, m = [], into_root(spot)
    names = [o.name for o in (ob, col)]
    for o in (ob, col):
        c = bpy.data.objects.new("x", o.data.copy())
        c.data.transform(m)
        o.name, c.name = o.name + "_master", o.name
        c.data.name = c.name
        bpy.context.scene.collection.objects.link(c)
        c.select_set(True)
        turned.append(c)
    turned[1].data.materials.clear()
    bpy.context.view_layer.objects.active = turned[0]
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, names[0] + ".fbx"), use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_mesh_modifiers=False,
                             add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    for c in turned:
        me = c.data
        bpy.data.objects.remove(c)
        bpy.data.meshes.remove(me)
    for o, n in zip((ob, col), names):
        o.name = n
        o.data.name = n


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    render = args[args.index("--render") + 1] if "--render" in args else None
    write = "--no-export" not in args
    if write and os.path.exists(os.path.join(HERE, "Room_Choice_Hats.blend")):
        print("HAT nothing written: Room_Choice_Hats.blend is the user's to edit. Export it with export_hats.py.")
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    if write or not os.path.exists(os.path.join(OUT, PALETTE)):
        write_palette(os.path.join(OUT, PALETTE))
    mat = material()
    path = os.path.join(HERE, "build_log.json")
    log = json.load(open(path)) if os.path.exists(path) else {}
    objects = []
    for i, name in enumerate(("Green", "Black", "Blue")):
        ob, col, info, spot = build(name)
        ob.data.materials.append(mat)
        for o in (ob, col):
            bpy.context.scene.collection.objects.link(o)
        same = os.path.exists(os.path.join(OUT, ob.name + ".fbx")) and log.get(ob.name, {}).get("shape") == info["shape"]
        if write and (not same or "--force" in args):
            export(ob, col, spot)
            print("HAT exported", ob.name)
        for o in (ob, col):
            o.location = ((i - 1) * 0.56, 0, 0)
        objects.append(ob)
        log[ob.name] = info
        print("HAT", ob.name, info)
    if write:
        json.dump(log, open(path, "w", newline="\n"), indent=1)
        bpy.context.preferences.filepaths.save_version = 0
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Room_Choice_Hats.blend"), relative_remap=True)
    if render:
        import importlib.util
        sys.dont_write_bytecode = True
        spec = importlib.util.spec_from_file_location("preview", os.path.join(HERE, "preview.py"))
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
        mod.shots(objects, render)


if __name__ == "__main__":
    main()

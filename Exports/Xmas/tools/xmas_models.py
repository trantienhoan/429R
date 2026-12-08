"""Christmas models for 429R (user, 2026-12-07: "change Pumpkin to snow ball", the user's clean low-poly style).

Builds the theme's models into Exports/Xmas/Xmas_Models.blend (one collection per part), writes the palette textures,
exports every object that has an "export_file" to Assets/Themes/Christmas/Models/<export_file>.fbx under its
"export_name" (the name of the Halloween mesh it replaces: FSMs and code find things by name), and renders previews
into Exports/Xmas/Pictures/blender/.

  blender -b --python Exports/Xmas/tools/xmas_models.py -- --parts palette,snowballs,chunks,extras,boss,pine,cone,
      plainchunks,decor,hats [--no-export] [--export Xmas_Decor,...] [--reset-faces]   (--export: only those FBX files;
      --reset-faces: throw away the hand-placed face pieces (FACE_COLL) and make the script's face again)

Running a part REPLACES that part's collection. After editing the .blend by hand, save it and run with --parts none:
nothing is rebuilt, every part is exported as it is in the .blend.

Unity mesh space = Blender (-x, z, -y) for these exports (the user's pumpkins import with rot X 90, scale 0.01, and the
bedroom-kit export recipe below lands the same way). Unity's front (+Z) is Blender's -Y.

Style rules (memory: clean-mesh-style): closed parts, quads (cut faces of broken chunks are n-gons), no bevels, few faces.
Colour = one palette texture (32 swatches, each a dark-to-light strip); every face sits on its swatch, placed by height.
"""
import bpy, bmesh, json, math, os, sys, random
import numpy as np
from mathutils import Vector, Matrix

REPO = "C:/Github_Repository/429R"
for cand in ("C:/Github_Repository/429R", "K:/Repository/429R"):
    if os.path.isdir(cand):
        REPO = cand
        break
BLEND = REPO + "/Exports/Xmas/Xmas_Models.blend"
MODELS_OUT = REPO + "/Assets/Themes/Christmas/Models"
TEX_OUT = REPO + "/Assets/Themes/Christmas/Textures"
PICS = REPO + "/Exports/Xmas/Pictures/blender"
SRC = REPO + "/Assets/Models"

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def arg(name, default=None):
    return ARGS[ARGS.index(name) + 1] if name in ARGS and ARGS.index(name) + 1 < len(ARGS) else default


PARTS = [p for p in (arg("--parts", "palette,snowballs,chunks") or "").split(",") if p]
EXPORT = "--no-export" not in ARGS
RENDER = "--no-render" not in ARGS

# ------------------------------------------------------------------------------------------------ palette
# index: (dark sRGB, light sRGB, emission share)
SW = {
    "SNOW": (0, (0.60, 0.67, 0.80), (0.97, 0.98, 1.00), 0.06),
    "SNOW_IN": (1, (0.62, 0.70, 0.84), (0.86, 0.91, 0.98), 0.05),
    "COAL": (2, (0.030, 0.030, 0.040), (0.15, 0.15, 0.17), 0.0),
    "CARROT": (3, (0.72, 0.24, 0.03), (1.00, 0.55, 0.14), 0.05),
    "PINE_DARK": (4, (0.02, 0.10, 0.06), (0.07, 0.27, 0.13), 0.0),
    "PINE": (5, (0.05, 0.20, 0.10), (0.20, 0.47, 0.22), 0.0),
    "CONE": (6, (0.20, 0.10, 0.05), (0.55, 0.34, 0.17), 0.0),
    "BARK": (7, (0.14, 0.08, 0.05), (0.36, 0.23, 0.13), 0.0),
    "RED": (8, (0.38, 0.02, 0.03), (0.86, 0.10, 0.10), 0.0),
    "GOLD": (9, (0.52, 0.34, 0.06), (1.00, 0.83, 0.34), 0.10),
    "GREEN": (10, (0.02, 0.28, 0.10), (0.10, 0.62, 0.26), 0.0),
    "WHITE": (11, (0.78, 0.78, 0.80), (1.00, 1.00, 1.00), 0.0),
    "ICE": (12, (0.36, 0.56, 0.80), (0.76, 0.91, 1.00), 0.15),
    "WARM_LIGHT": (13, (1.00, 0.70, 0.28), (1.00, 0.95, 0.72), 1.0),
    "MOUTH": (14, (0.10, 0.01, 0.02), (0.32, 0.04, 0.06), 0.0),
    "WOOD": (15, (0.28, 0.17, 0.08), (0.56, 0.37, 0.20), 0.0),
    "BULB_RED": (16, (0.90, 0.10, 0.08), (1.00, 0.45, 0.35), 1.0),
    "BULB_GREEN": (17, (0.10, 0.80, 0.25), (0.50, 1.00, 0.60), 1.0),
    "BULB_BLUE": (18, (0.15, 0.35, 1.00), (0.50, 0.70, 1.00), 1.0),
    "BULB_GOLD": (19, (1.00, 0.70, 0.10), (1.00, 0.92, 0.50), 1.0),
    "PURPLE": (20, (0.22, 0.06, 0.30), (0.55, 0.25, 0.70), 0.0),
    "BLUE": (21, (0.05, 0.12, 0.38), (0.20, 0.40, 0.85), 0.0),
    "SILVER": (22, (0.45, 0.48, 0.52), (0.90, 0.92, 0.95), 0.05),
    "GINGER": (23, (0.40, 0.20, 0.07), (0.72, 0.45, 0.20), 0.0),
    "HOLLY": (24, (0.02, 0.16, 0.06), (0.06, 0.36, 0.14), 0.0),
    "BERRY": (25, (0.50, 0.02, 0.04), (0.95, 0.15, 0.15), 0.15),
    "CANDLE": (26, (0.85, 0.80, 0.70), (1.00, 0.98, 0.92), 0.0),
    "FLAME": (27, (1.00, 0.45, 0.05), (1.00, 0.95, 0.55), 1.0),
    "STAR": (28, (1.00, 0.78, 0.15), (1.00, 0.98, 0.65), 1.0),
    "FROST": (29, (0.70, 0.82, 0.95), (0.95, 0.98, 1.00), 0.20),
    "BLACK": (30, (0.010, 0.010, 0.010), (0.040, 0.040, 0.040), 0.0),
    "CREAM": (31, (0.80, 0.70, 0.55), (0.98, 0.92, 0.80), 0.0),
}
NSW = 32
PAL_W, PAL_H = 512, 64
PALETTE_PNG = TEX_OUT + "/Xmas_Palette.png"
PALETTE_EM_PNG = TEX_OUT + "/Xmas_Palette_Emission.png"


def swi(name):
    return SW[name][0]


def make_palette():
    cw = PAL_W // NSW
    col = np.zeros((PAL_H, PAL_W, 4), np.float32)
    em = np.zeros((PAL_H, PAL_W, 4), np.float32)
    col[..., 3] = 1
    em[..., 3] = 1
    t = np.linspace(0, 1, PAL_H)[:, None]
    for name, (i, dark, light, e) in SW.items():
        dark = np.array(dark, np.float32)
        light = np.array(light, np.float32)
        strip = dark[None, :] * (1 - t) + light[None, :] * t  # (H, 3), row 0 = bottom = dark
        col[:, i * cw:(i + 1) * cw, :3] = strip[:, None, :]
        em[:, i * cw:(i + 1) * cw, :3] = strip[:, None, :] * e
    os.makedirs(TEX_OUT, exist_ok=True)
    for arr, path in ((col, PALETTE_PNG), (em, PALETTE_EM_PNG)):
        name = os.path.basename(path)[:-4]
        img = bpy.data.images.get(name)
        if img is not None:
            bpy.data.images.remove(img)
        img = bpy.data.images.new(name, PAL_W, PAL_H, alpha=False)
        img.pixels.foreach_set(arr.ravel())
        img.filepath_raw = path
        img.file_format = "PNG"
        img.save()
        bpy.data.images.remove(img)
    print("PALETTE", PALETTE_PNG)


def palette_material():
    mat = bpy.data.materials.get("Xmas_Palette")
    if mat is None:
        mat = bpy.data.materials.new("Xmas_Palette")
    mat.use_nodes = True
    nt = mat.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    img = bpy.data.images.load(PALETTE_PNG, check_existing=True)
    img.reload()
    tex.image = img
    tex.interpolation = "Closest"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    try:
        bsdf.inputs["Roughness"].default_value = 0.85
    except Exception:
        pass
    nt.nodes.active = tex
    return mat


# ------------------------------------------------------------------------------------------------ helpers
def U2B(x, y, z):
    """Unity mesh-space point -> Blender."""
    return Vector((-x, -z, y))


def clamp(v, a=0.0, b=1.0):
    return a if v < a else b if v > b else v


class Lumps:
    """A smooth random field on directions (packed-snow lumps)."""

    def __init__(self, seed, waves=6):
        rnd = random.Random(seed)
        self.w = []
        for k in range(waves):
            a = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))).normalized()
            self.w.append((a, rnd.uniform(2.0, 5.0), rnd.uniform(0, 6.283), 1.0 / (1 + k * 0.6)))

    def __call__(self, d):
        s = sum(math.sin(d.dot(a) * f + p) * amp for a, f, p, amp in self.w)
        return s / sum(amp for _, _, _, amp in self.w)


class Body:
    """An ellipsoid in Blender space: centre, radii, the lumps and a soft flat bottom."""

    def __init__(self, c, r, lump=0.012, seed=1, flat=None, flat_top=None):
        self.c = Vector(c)
        self.r = Vector(r)
        self.lump = lump
        self.noise = Lumps(seed)
        self.flat = flat  # share of rz below the centre where the bottom flattens (0.82), None = round
        self.flat_top = flat_top

    def shape(self, d):
        """Surface point for unit direction d (from the centre)."""
        t = 1.0 / math.sqrt((d.x / self.r.x) ** 2 + (d.y / self.r.y) ** 2 + (d.z / self.r.z) ** 2)
        p = d * t * (1 + self.lump * self.noise(d))
        if self.flat is not None:
            zf = -self.r.z * self.flat
            if p.z < zf:
                p.z = zf - (zf - p.z) * 0.25
        if self.flat_top is not None:
            zt = self.r.z * self.flat_top
            if p.z > zt:
                p.z = zt + (p.z - zt) * 0.35
        return self.c + p

    def normal(self, d):
        e = 1e-3
        a = Vector((d.y, -d.x, 0)) if abs(d.z) < 0.9 else Vector((0, d.z, -d.y))
        a.normalize()
        b = d.cross(a).normalized()
        p0 = self.shape(d)
        pa = self.shape((d + a * e).normalized())
        pb = self.shape((d + b * e).normalized())
        n = (pa - p0).cross(pb - p0).normalized()
        return n if n.dot(d) > 0 else -n

    @property
    def zmin(self):
        lo = -self.r.z * (1 + self.lump)
        if self.flat is not None:
            zf = -self.r.z * self.flat
            lo = zf - (zf - lo) * 0.25
        return self.c.z + lo

    @property
    def zmax(self):
        hi = self.r.z * (1 + self.lump)
        if self.flat_top is not None:
            zt = self.r.z * self.flat_top
            hi = zt + (hi - zt) * 0.35
        return self.c.z + hi


def new_bm():
    bm = bmesh.new()
    bm.faces.layers.int.new("sw")
    return bm


def layer(bm):
    return bm.faces.layers.int.get("sw") or bm.faces.layers.int.new("sw")


def add_body(bm, body, cuts=4, sw="SNOW"):
    """A quad sphere (spherified cube) shaped by Body: 6*(cuts+1)^2 quads."""
    tmp = bmesh.new()
    bmesh.ops.create_cube(tmp, size=2.0)
    bmesh.ops.subdivide_edges(tmp, edges=tmp.edges[:], cuts=cuts, use_grid_fill=True)
    for v in tmp.verts:
        x, y, z = v.co
        x2, y2, z2 = x * x, y * y, z * z
        d = Vector((x * math.sqrt(max(0.0, 1 - y2 / 2 - z2 / 2 + y2 * z2 / 3)),
                    y * math.sqrt(max(0.0, 1 - z2 / 2 - x2 / 2 + z2 * x2 / 3)),
                    z * math.sqrt(max(0.0, 1 - x2 / 2 - y2 / 2 + x2 * y2 / 3)))).normalized()
        v.co = body.shape(d)
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=True)
    tmp.free()


def merge_into(bm, other, sw=None, smooth=None):
    """Appends other's geometry to bm (the swatch layer kept, or set to sw)."""
    L = layer(bm)
    Lo = other.faces.layers.int.get("sw")
    vmap = {}
    for v in other.verts:
        vmap[v] = bm.verts.new(v.co)
    for f in other.faces:
        nf = bm.faces.new([vmap[v] for v in f.verts])
        nf[L] = swi(sw) if sw is not None else (f[Lo] if Lo is not None else 0)
        nf.smooth = f.smooth if smooth is None else smooth
    bm.verts.index_update()


def frame_at(pos, n, twist_deg=0.0):
    """Rotation matrix with Z = n and X = the horizontal tangent (viewer's right on a front face), turned by twist."""
    n = n.normalized()
    up = Vector((0, 0, 1))
    t = up.cross(n)
    if t.length < 1e-4:
        t = Vector((1, 0, 0))
    t.normalize()
    b = n.cross(t).normalized()
    a = math.radians(twist_deg)
    t2 = t * math.cos(a) + b * math.sin(a)
    b2 = n.cross(t2).normalized()
    return Matrix(((t2.x, b2.x, n.x), (t2.y, b2.y, n.y), (t2.z, b2.z, n.z)))


def add_box(bm, center, rot, size, sw, rnd=None, jitter=0.0, smooth=False):
    """A closed box of 6 quads (a coal lump when jittered)."""
    tmp = new_bm()
    M = Matrix.Translation(center) @ rot.to_4x4() @ Matrix.Diagonal((size[0], size[1], size[2], 1.0))
    bmesh.ops.create_cube(tmp, size=1.0, matrix=M)
    if rnd is not None and jitter > 0:
        for v in tmp.verts:
            v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1))) * jitter * min(size)
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=smooth)
    tmp.free()


def add_pebble(bm, center, rot, size, sw, rnd=None, jitter=0.0):
    """A round stone (user 2026-12-08: "make them stones rounder, don't just use cube"): a smooth quad ball of 24 quads,
    size = its full width, height and depth (like add_box), lumpy when jittered."""
    tmp = new_bm()
    bmesh.ops.create_cube(tmp, size=2.0)
    bmesh.ops.subdivide_edges(tmp, edges=tmp.edges[:], cuts=1, use_grid_fill=True)
    M = Matrix.Translation(center) @ rot.to_4x4() @ Matrix.Diagonal((size[0] * 0.55, size[1] * 0.55, size[2] * 0.55, 1.0))
    for v in tmp.verts:
        d = v.co.normalized()
        if rnd is not None and jitter > 0:
            d = d * (1 + rnd.uniform(-1, 1) * jitter)
        v.co = M @ d
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=True)
    tmp.free()


def add_tube(bm, points, radii, sw, sides=6, smooth=True, cap_start=True, cap_end=True, twist0=0.0):
    """A closed tube through points (quads; each end cap is a hexagon split into 2 quads)."""
    tmp = new_bm()
    rings = []
    for i, p in enumerate(points):
        if i == 0:
            d = points[1] - points[0]
        elif i == len(points) - 1:
            d = points[-1] - points[-2]
        else:
            d = points[i + 1] - points[i - 1]
        d.normalize()
        a = Vector((0, 0, 1)).cross(d)
        if a.length < 1e-4:
            a = Vector((1, 0, 0)).cross(d)
        a.normalize()
        b = d.cross(a).normalized()
        ring = []
        for k in range(sides):
            ang = 2 * math.pi * k / sides + twist0
            ring.append(tmp.verts.new(p + (a * math.cos(ang) + b * math.sin(ang)) * radii[i]))
        rings.append(ring)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(sides):
            tmp.faces.new((r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k]))

    def cap(ring):
        if sides == 6:
            tmp.faces.new((ring[0], ring[1], ring[2], ring[3]))
            tmp.faces.new((ring[3], ring[4], ring[5], ring[0]))
        elif sides == 4:
            tmp.faces.new(ring)
        else:
            tmp.faces.new(ring)

    if cap_start:
        cap(rings[0][::-1])
    if cap_end:
        cap(rings[-1])
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=smooth)
    tmp.free()


def surface_dir(yaw, pitch, base_yaw=0.0, base_pitch=0.0):
    """Direction from the centre: yaw (deg, + = viewer's right = Blender +X on the front) and pitch (deg, up) around
    a front that looks along Blender -Y, turned by base_yaw (deg, around Z) and base_pitch."""
    y, p = math.radians(yaw), math.radians(pitch + base_pitch)
    d = Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p)))
    return (Matrix.Rotation(math.radians(base_yaw), 3, "Z") @ d).normalized()


def coal(bm, body, yaw, pitch, size, twist=0.0, sink=0.6, rnd=None, base=(0.0, 0.0)):
    d = surface_dir(yaw, pitch, *base)
    p = body.shape(d)
    n = body.normal(d)
    rot = frame_at(p, n, twist)
    center = p + n * (size[2] * (0.5 - sink))
    add_pebble(bm, center, rot, size, "COAL", rnd=rnd or random.Random(int(yaw * 7 + pitch * 13)), jitter=0.10)
    return center


def carrot(bm, body, yaw, pitch, length, r0, droop=0.012, sink=0.022, base=(0.0, 0.0), sw="CARROT"):
    d = surface_dir(yaw, pitch, *base)
    p = body.shape(d)
    n = body.normal(d)
    fwd = (n * 0.75 + d * 0.25).normalized()
    down = Vector((0, 0, -1))
    pts, rads = [], []
    for i in range(5):
        s = i / 4
        pts.append(p - fwd * sink + fwd * (length + sink) * s + down * droop * s * s)
        rads.append(r0 * (1 - s) + r0 * 0.14 * s)
    add_tube(bm, pts, rads, sw, sides=6)
    return p


# Faces. Sizes are for a head of radius about 0.27 m; s scales them. base = (yaw, pitch) of the face's middle.
def face_evil(bm, body, s=1.0, base=(0.0, 0.0), seed=7, mouth_bm=None):
    rnd = random.Random(seed)
    for side in (-1, 1):
        coal(bm, body, side * 17, 17, (0.064 * s, 0.044 * s, 0.040 * s), twist=side * 20, rnd=rnd, base=base)
        coal(bm, body, side * 19, 31, (0.084 * s, 0.022 * s, 0.030 * s), twist=side * 30, rnd=rnd, base=base)
    carrot(bm, body, 0, 4, 0.15 * s, 0.030 * s, droop=0.016 * s, base=base)
    tgt = mouth_bm if mouth_bm is not None else bm
    for k in range(7):
        t = (k - 3) / 3
        size = 0.032 * s * (1.15 - 0.25 * abs(t))
        coal(tgt, body, t * 31, -15 + 11 * t * t, (size, size * 0.85, size * 0.85),
             twist=rnd.uniform(-25, 25), rnd=rnd, base=base)


def face_friendly(bm, body, s=1.0, base=(0.0, 0.0), seed=11):
    rnd = random.Random(seed)
    for side in (-1, 1):
        coal(bm, body, side * 16, 17, (0.050 * s, 0.052 * s, 0.040 * s), twist=rnd.uniform(-20, 20), rnd=rnd, base=base)
    carrot(bm, body, 0, 4, 0.12 * s, 0.027 * s, droop=0.010 * s, base=base)
    for k in range(5):
        t = (k - 2) / 2
        size = 0.030 * s
        coal(bm, body, t * 24, -16 + 8 * t * t, (size, size * 0.9, size * 0.85), twist=rnd.uniform(-25, 25), rnd=rnd,
             base=base)


def face_hungry(bm, body, s=1.0, base=(0.0, 0.0), seed=13):
    """The fat one: angry eyes and brows and the carrot (the split is its mouth)."""
    rnd = random.Random(seed)
    for side in (-1, 1):
        coal(bm, body, side * 19, 22, (0.068 * s, 0.046 * s, 0.040 * s), twist=side * 16, rnd=rnd, base=base)
        coal(bm, body, side * 21, 37, (0.090 * s, 0.024 * s, 0.030 * s), twist=side * 26, rnd=rnd, base=base)
    carrot(bm, body, 0, 10, 0.14 * s, 0.030 * s, droop=0.018 * s, base=base)


def surface_patch(bm, body, yaws, pitch_fn, sw, lift, nv=3, base=(0.0, 0.0)):
    """A thin sheet lying on the body (lift m above it): columns at yaws (deg), each from pitch_fn(yaw) = (top, bottom)
    in nv rows. Faces look outward."""
    L = layer(bm)
    grid = []
    for yaw in yaws:
        top, bot = pitch_fn(yaw)
        col = []
        for j in range(nv + 1):
            d = surface_dir(yaw, top + (bot - top) * j / nv, *base)
            col.append(bm.verts.new(body.shape(d) + body.normal(d) * lift))
        grid.append(col)
    for i in range(len(grid) - 1):
        for j in range(nv):
            f = bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
            f.normal_update()
            if f.normal.dot(f.calc_center_median() - body.c) < 0:
                f.normal_flip()
            f[L] = swi(sw)
            f.smooth = True


def face_laugh(bm, body, s=1.0, base=(0.0, 0.0), seed=31):
    """A laughing snowman (user 2026-12-08: "laughing snowball head ... black stones for their eyes and mouth, a carrot
    for a nose"): eyes squeezed shut in two coal arcs (^ ^), the carrot, and a wide-open mouth (dark, a red tongue)
    ringed by coal stones."""
    rnd = random.Random(seed)
    for side in (-1, 1):  # ^ ^: four round stones in an arch each
        for dy in (-9.0, -3.0, 3.0, 9.0):
            coal(bm, body, side * 19 + dy, 20 + 2.0 - 6.5 * (dy / 9.0) ** 2, (0.034 * s, 0.031 * s, 0.032 * s),
                 twist=rnd.uniform(-30, 30), rnd=rnd, base=base)
    carrot(bm, body, 0, 5, 0.15 * s, 0.030 * s, droop=0.012 * s, base=base)
    W, top_p, depth = 33.0, -8.5, 25.0

    def mouth(yaw):
        u = yaw / W
        top = top_p + 3.0 * u * u                              # the top lip smiles a little
        bot = top - 2.0 - depth * max(0.0, 1 - u * u) ** 0.65  # the big open bottom
        return top, bot
    surface_patch(bm, body, [W * (2 * i / 12 - 1) * 0.97 for i in range(13)], mouth, "MOUTH", 0.0035 * s, nv=4, base=base)
    tw_ = 14.0  # the tongue, low in the middle

    def tongue(yaw):
        top, bot = mouth(yaw)
        u = yaw / tw_
        return bot + (top - bot) * (0.45 - 0.15 * u * u), bot + 1.5
    surface_patch(bm, body, [tw_ * (2 * i / 6 - 1) for i in range(7)], tongue, "RED", 0.0055 * s, nv=2, base=base)
    # round coal stones round the mouth: small ones along the top lip, bigger ones round the deep bottom
    for k in range(5):
        yaw = W * 0.9 * (2 * k / 4 - 1)
        size = 0.027 * s
        coal(bm, body, yaw, mouth(yaw)[0] + 1.5, (size, size * 0.9, size * 0.9), twist=rnd.uniform(-25, 25), rnd=rnd,
             base=base)
    for k in range(9):
        yaw = W * (2 * k / 8 - 1)
        size = 0.035 * s * (1.1 - 0.2 * abs(yaw / W))
        coal(bm, body, yaw, mouth(yaw)[1] - 1.5, (size, size * 0.9, size * 0.9), twist=rnd.uniform(-25, 25), rnd=rnd,
             base=base)


def cut_keep(bm, co, no, cap_sw="SNOW_IN"):
    """Cuts bm with a plane and keeps the side opposite no; fills the cut (n-gon) with cap_sw. Returns the cap faces."""
    geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
    res = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=co, plane_no=no, clear_outer=True, clear_inner=False)
    edges = [e for e in res["geom_cut"] if isinstance(e, bmesh.types.BMEdge)]
    edges = [e for e in edges if e.is_valid and e.is_boundary]
    caps = []
    if edges:
        out = bmesh.ops.holes_fill(bm, edges=edges, sides=0)
        L = layer(bm)
        for f in out["faces"]:
            f[L] = swi(cap_sw)
            f.smooth = False
            caps.append(f)
    return caps


def to_object(bm, name, coll, export_file=None, export_name=None, location=(0, 0, 0), zrange=None):
    """Makes the object: UVs on the palette (u = the face's swatch, v = height between zrange, in world z),
    one material, the export properties."""
    me = bpy.data.meshes.new(name)
    L = layer(bm)
    uv = bm.loops.layers.uv.verify()
    loc = Vector(location)
    if zrange is None:
        zs = [v.co.z for v in bm.verts]
        zrange = (min(zs) + loc.z, max(zs) + loc.z)
    z0, z1 = zrange
    for f in bm.faces:
        u = (f[L] + 0.5) / NSW
        for l in f.loops:
            t = clamp((l.vert.co.z + loc.z - z0) / max(1e-6, z1 - z0))
            l[uv].uv = (u, 0.06 + 0.88 * t)
    bm.to_mesh(me)
    me.materials.append(palette_material())
    for p in me.polygons:
        p.material_index = 0
    ob = bpy.data.objects.new(name, me)
    ob.location = loc
    coll.objects.link(ob)
    if export_file:
        ob["export_file"] = export_file
        ob["export_name"] = export_name or name
    return ob


def collection(name):
    coll = bpy.data.collections.get(name)
    if coll is None:
        coll = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(coll)
    else:
        for o in list(coll.objects):
            me = o.data if o.type == "MESH" else None
            bpy.data.objects.remove(o)
            if me is not None and me.users == 0:
                bpy.data.meshes.remove(me)
    return coll


# ------------------------------------------------------------------------------------------------ source pumpkins
def import_source(rel):
    """Imports a Halloween FBX into a throwaway collection and returns its mesh objects (world = Blender space)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=SRC + "/" + rel)
    new = [o for o in bpy.data.objects if o not in before]
    return new


def remove_objects(objs):
    for o in objs:
        data = o.data if o.type == "MESH" else None
        bpy.data.objects.remove(o)
        if data is not None and data.users == 0:
            bpy.data.meshes.remove(data)


def measure(rel, name=None):
    """World-space measures of a Halloween model: bounds, and the body top/bottom without the stem."""
    objs = import_source(rel)
    pts = []
    for o in objs:
        if o.type != "MESH" or (name and o.name != name):
            continue
        pts += [o.matrix_world @ v.co for v in o.data.vertices]
    remove_objects(objs)
    a = np.array([tuple(p) for p in pts])
    lo, hi = a.min(0), a.max(0)
    c = (lo + hi) / 2
    rad = np.hypot(a[:, 0] - c[0], a[:, 1] - c[1])
    body = a[rad > 0.45 * (hi[0] - lo[0]) / 2]
    m = dict(lo=lo, hi=hi, c=c, size=hi - lo, body_top=float(body[:, 2].max()), body_bottom=float(body[:, 2].min()),
             pts=a)
    print("MEASURE", rel, "lo", np.round(lo, 4), "hi", np.round(hi, 4), "body top", round(m["body_top"], 4))
    return m


def face_direction(m):
    """The carved face's direction: the mean direction of the recessed vertices (closer in than the shell)."""
    a = m["pts"]
    c = m["c"]
    d = a - c
    dist = np.linalg.norm(d, axis=1)
    R = np.median(dist)
    rec = d[dist < 0.9 * R]
    v = Vector(rec.mean(0)).normalized()
    print("FACE DIR", tuple(round(x, 3) for x in v), "recessed", len(rec))
    return v


# ------------------------------------------------------------------------------------------------ snowballs
SNOWBALLS = {}  # name -> Body (for the chunks)

# Faces the user sets up by hand (user 2026-12-08: "I want to set up them stone of their faces myself"): every stone,
# the carrot and the mouth are their own objects in this collection, children of the head. Move, turn, scale, copy
# (Shift+D) or delete them in Blender and save; a rebuild keeps them where they are (only --reset-faces makes the
# script's face again), the export joins them into the head's mesh, and the broken pieces take them too.
FACE_COLL = {"XS_Snowball_Evil": "Xmas_Face_Laugh"}


def face_pieces_saved(head_name):
    """The hand-placed face pieces of a head, with where they are, before the head is rebuilt."""
    coll = bpy.data.collections.get(FACE_COLL[head_name])
    if coll is None or "--reset-faces" in ARGS:
        return []
    return [(o, o.matrix_world.copy()) for o in coll.objects if o.type == "MESH"]


def attach_face(head, body, face_fn, saved):
    """Puts the face pieces on the (new) head: the saved ones where they were, else the script's face, one object per
    piece (named by what it is), each pivoting round its own middle."""
    if saved:
        for o, mw in saved:
            o.parent = head
            o.matrix_parent_inverse = head.matrix_world.inverted()
            o.matrix_world = mw
        print("FACE kept", head.name, len(saved), "pieces")
        return
    coll = collection(FACE_COLL[head.name])
    feats = new_bm()
    face_fn(feats, body)
    L = layer(feats)
    zr = (body.zmin, body.zmax)
    islands, seen = [], set()
    for v in feats.verts:
        if v in seen:
            continue
        stack, isl = [v], []
        seen.add(v)
        while stack:
            x = stack.pop()
            isl.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen:
                    seen.add(y)
                    stack.append(y)
        islands.append(isl)
    carrot_z = max((sum((x.co.z for x in isl), 0.0) / len(isl) for isl in islands
                    if any(f[L] == swi("CARROT") for x in isl for f in x.link_faces)), default=body.c.z)
    count = {}
    for isl in sorted(islands, key=lambda i: (-sum(x.co.z for x in i) / len(i), sum(x.co.x for x in i) / len(i))):
        mid = sum((x.co for x in isl), Vector()) / len(isl)
        faces = {f for x in isl for f in x.link_faces}
        sw = next(iter(faces))[L]
        kind = {swi("CARROT"): "Carrot", swi("MOUTH"): "Mouth", swi("RED"): "Tongue"}.get(sw)
        if kind is None:
            kind = "Stone_Eye" if mid.z > carrot_z else "Stone_Mouth"
        count[kind] = count.get(kind, 0) + 1
        bm = new_bm()
        Lb = layer(bm)
        vmap = {x: bm.verts.new(x.co - mid) for x in isl}
        for f in faces:
            nf = bm.faces.new([vmap[x] for x in f.verts])
            nf[Lb] = f[L]
            nf.smooth = f.smooth
        name = f"{kind}_{count[kind]:02d}" if kind.startswith("Stone") else kind
        o = to_object(bm, name, coll, location=mid, zrange=zr)
        bm.free()
        o.parent = head
        o.matrix_parent_inverse = head.matrix_world.inverted()
        o.matrix_world = Matrix.Translation(mid)
    feats.free()
    print("FACE made", head.name, len(islands), "pieces")


def mesh_parts(o):
    """(mesh, matrix into o's space) for o and its mesh children (the face pieces)."""
    inv = o.matrix_world.inverted()
    return [(o.data, Matrix.Identity(4))] + [(c.data, inv @ c.matrix_world) for c in o.children if c.type == "MESH"]


def joined_mesh(o, name):
    """o's mesh with its children's joined in (o's space; UVs, smoothing and the palette kept; a mirrored piece's faces
    turned back out)."""
    verts, faces, uvs, smooth = [], [], [], []
    for me, M in mesh_parts(o):
        uvl = me.uv_layers.active.data
        flip = M.determinant() < 0
        base = len(verts)
        verts += [M @ v.co for v in me.vertices]
        for p in me.polygons:
            vs = [base + vi for vi in p.vertices]
            us = [tuple(uvl[li].uv) for li in p.loop_indices]
            if flip:
                vs, us = vs[::-1], us[::-1]
            faces.append(vs)
            uvs.append(us)
            smooth.append(p.use_smooth)
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    uv = me.uv_layers.new(name="UVMap")
    for p, us, s in zip(me.polygons, uvs, smooth):
        for li, u in zip(p.loop_indices, us):
            uv.data[li].uv = u
        p.use_smooth = s
    me.materials.append(o.data.materials[0] if o.data.materials else palette_material())
    me.update()
    return me


def pieces_into(head_name):
    """A face function for the chunks: the hand-placed pieces (head space), each face on its palette swatch."""
    def fn(bm, body):
        head = bpy.data.objects[head_name]
        for me, M in mesh_parts(head)[1:]:
            tmp = new_bm()
            tmp.from_mesh(me)
            bmesh.ops.transform(tmp, matrix=M, verts=tmp.verts[:])
            if M.determinant() < 0:
                bmesh.ops.reverse_faces(tmp, faces=tmp.faces[:])
            uv = tmp.loops.layers.uv.active
            Lt = layer(tmp)
            for f in tmp.faces:
                f[Lt] = min(NSW - 1, int(f.loops[0][uv].uv.x * NSW))
            merge_into(bm, tmp)
            tmp.free()
    return fn


def head_body(m, seed, shrink=0.97, flat=0.82, top_add=0.0):
    """A snowball that fills a pumpkin's body: about its width, the same bottom, the top raised by top_add (a
    rounder ball; the hats still sit over it)."""
    zb = float(m["lo"][2]) + 0.004
    zt = m["body_top"] + top_add
    if flat is not None:
        rz = (zt - zb) / (1 + flat + (1 - flat) * 0.25)
        cz = zb + rz * (flat + (1 - flat) * 0.25)
    else:
        rz = (zt - zb) / 2
        cz = zb + rz
    c = Vector((float(m["c"][0]), float(m["c"][1]), cz))
    r = Vector((float(m["size"][0]) / 2 * shrink, float(m["size"][1]) / 2 * shrink, rz))
    return Body(c, r, lump=0.012, seed=seed, flat=flat)


def build_snowballs():
    saved = face_pieces_saved("XS_Snowball_Evil")
    coll = collection("Xmas_Snowballs")

    # Runner heads (Pumpkin_0-10, chaos, bad pumpkins, skull pumpkin): pumpkin_evil -> a laughing snowman head
    # (2026-12-08, was face_evil); its face is hand-placed pieces (FACE_COLL).
    m = measure("Bedroom_Stuffs/pumpkin_evil.fbx")
    body = head_body(m, seed=3, shrink=0.90, flat=0.88, top_add=0.03)
    SNOWBALLS["evil"] = body
    bm = new_bm()
    add_body(bm, body, cuts=4)
    head = to_object(bm, "XS_Snowball_Evil", coll, "Snowball_Evil", "pumpkin_evil")
    bm.free()
    attach_face(head, body, face_laugh, saved)

    # Faced pumpkins (tutorial start, Pumpkin_00, nesting, bug pumpkin, whack machine): pumpkin_0 -> a friendly one.
    m0 = measure("Bedroom_Stuffs/pumpkin_0.fbx")
    body0 = head_body(m0, seed=5, shrink=0.90, flat=0.88, top_add=0.03)
    SNOWBALLS["face"] = body0
    bm = new_bm()
    add_body(bm, body0, cuts=4)
    face_friendly(bm, body0, s=1.0)
    to_object(bm, "XS_Snowball_Face", coll, "Snowball_Face", "pumpkin_0", location=(0.8, 0, 0))
    bm.free()

    # Plain (the Pumpkin Man's 5 balls, the candy basket, the secret giant): pumpkin_1 -> a plain snowball.
    m1 = measure("Bedroom_Stuffs/pumpkin_1.fbx")
    zb, zt = float(m1["lo"][2]), m1["body_top"] + 0.07  # taller than the squat pumpkin: a rounder ball
    fb, ft = 0.88, 0.9
    rz = (zt - zb) / ((fb + (1 - fb) * 0.25) + (ft + (1 - ft) * 0.35))
    c1 = Vector((float(m1["c"][0]), float(m1["c"][1]), zb + rz * (fb + (1 - fb) * 0.25)))
    body1 = Body(c1, Vector((float(m1["size"][0]) / 2 * 0.94, float(m1["size"][1]) / 2 * 0.94, rz)),
                 lump=0.012, seed=9, flat=fb, flat_top=ft)
    SNOWBALLS["plain"] = body1
    bm = new_bm()
    add_body(bm, body1, cuts=4)
    to_object(bm, "XS_Snowball_Plain", coll, "Snowball_Plain", "pumpkin_1", location=(-0.8, 0, 0))
    bm.free()

    # Fat (Fat_Pumpkin_Enemy, Runner_Giant): two halves hinged at the back of the seam (the mesh origin); the split
    # is its mouth. Unity mesh space: centre (0, 0.06, 0.293), radii (0.335, 0.235, 0.33).
    bodyf = Body(U2B(0, 0.06, 0.293), Vector((0.335, 0.33, 0.235)), lump=0.012, seed=17, flat=0.8)
    for half in ("upper", "below"):
        bm = new_bm()
        add_body(bm, bodyf, cuts=5)
        if half == "upper":
            cut_keep(bm, Vector((0, 0, 0)), Vector((0, 0, -1)), cap_sw="MOUTH")
            face_hungry(bm, bodyf, s=1.15, base=(0.0, 4.0))
        else:
            cut_keep(bm, Vector((0, 0, 0)), Vector((0, 0, 1)), cap_sw="MOUTH")
            # a coal tooth row on the lower lip
            rnd = random.Random(21)
            for k in range(5):
                t = (k - 2) / 2
                d = surface_dir(t * 26, 0.0)
                p = bodyf.shape(d)
                n = bodyf.normal(d)
                p.z = -0.012
                add_pebble(bm, p + n * -0.01, frame_at(p, n, rnd.uniform(-10, 10)), (0.034, 0.026, 0.03), "COAL",
                           rnd=rnd, jitter=0.08)
        zr = (bodyf.zmin, bodyf.zmax)
        to_object(bm, "XS_Snowball_Fat_" + half.title(), coll, "Snowball_Fat", "pumpkin_fat_" + half,
                  location=(0, 0.2981 + 1.6, 0), zrange=(zr[0], zr[1]))
        bm.free()

    # Rolling (Bowling_Pumpkin_Enemy): a round snowball, its face where the old face was.
    mb = measure("Bedroom_Stuffs/pumpkin_bowling_enemy.fbx")
    fd = face_direction(mb)
    base_yaw = math.degrees(math.atan2(fd.x, -fd.y))
    base_pitch = math.degrees(math.asin(clamp(fd.z, -1, 1)))
    print("BOWLING face yaw", round(base_yaw, 1), "pitch", round(base_pitch, 1))
    rb = float(np.mean(mb["size"])) / 2
    bodyb = Body(Vector(tuple(float(x) for x in mb["c"])), Vector((rb, rb, rb)) * 0.99, lump=0.010, seed=23)
    bm = new_bm()
    add_body(bm, bodyb, cuts=4)
    face_evil(bm, bodyb, s=rb / 0.27, base=(base_yaw, base_pitch))
    to_object(bm, "XS_Snowball_Bowling", coll, "Snowball_Bowling", "pumpkin_bowling_enemy", location=(0, -1.6, 0))
    bm.free()

    # Whack-barrel mob head (Pumpkin_Mob 6/7): Unity merges it onto the head bone (the mouth onto the jaw).
    # Head bounds in the mob's bind space (Unity): centre (-0.0075, 0.8007, 0.0142), size (0.54, 0.474, 0.525).
    bodym = Body(U2B(-0.0075, 0.8007, 0.0142), Vector((0.27 * 0.97, 0.2625 * 0.97, 0.237)), lump=0.012, seed=29,
                 flat=0.85)
    bm = new_bm()
    mouth = new_bm()
    add_body(bm, bodym, cuts=4)
    face_evil(bm, bodym, s=1.0, mouth_bm=mouth)
    zr = (bodym.zmin, bodym.zmax)
    to_object(bm, "XS_Snowball_Mob_Head", coll, "Snowball_Mob_Head", "Snowball_Mob_Head", location=(1.6, 0, 0),
              zrange=zr)
    to_object(mouth, "XS_Snowball_Mob_Mouth", coll, "Snowball_Mob_Head", "Snowball_Mob_Mouth", location=(1.6, 0, 0),
              zrange=zr)
    bm.free()
    mouth.free()
    return coll


# ------------------------------------------------------------------------------------------------ chunks
# Each Halloween drop piece keeps its name, place and BoxCollider; its new mesh is the snowball cut by the Voronoi
# cells of the old pieces' middles (Unity prefab space: piece position + mesh-bounds centre), relative to the piece's
# own pivot. Coal and the carrot go whole into the piece their middle falls in.
EVIL_CELLS = [  # name, piece position (Unity), mesh bounds centre (Unity)
    ("pumpkin_evil_0_drop_cell", (-0.037, 0.340, -0.013), (-0.026, -0.051, 0.035)),
    ("pumpkin_evil_0_drop_cell.001", (0.169, 0.265, 0.123), (-0.007, -0.027, -0.005)),
    ("pumpkin_evil_0_drop_cell.002", (0.133, 0.133, -0.130), (0.000, 0.045, -0.012)),
    ("pumpkin_evil_0_drop_cell.003", (0.196, 0.232, -0.052), (-0.020, -0.042, 0.012)),
    ("pumpkin_evil_0_drop_cell.004", (0.032, 0.080, 0.119), (-0.022, 0.039, -0.006)),
    ("pumpkin_evil_0_drop_cell.005", (-0.084, 0.160, -0.148), (-0.004, 0.018, 0.008)),
    ("pumpkin_evil_0_drop_cell.006", (-0.107, 0.238, 0.160), (0.003, -0.037, -0.042)),
]
FACE_CELLS = [
    ("pumpkin_0_cell.001", (0.082, 0.213, 0.190), (0.024, -0.024, -0.050)),
    ("pumpkin_0_cell.002", (-0.062, 0.367, 0.009), (-0.004, 0.004, -0.022)),
    ("pumpkin_0_cell.003", (0.154, 0.113, -0.051), (0.001, 0.038, 0.006)),
    ("pumpkin_0_cell.004", (-0.105, 0.095, 0.173), (-0.009, -0.002, -0.062)),
    ("pumpkin_0_cell.005", (-0.164, 0.259, 0.119), (0.001, 0.002, -0.044)),
    ("pumpkin_0_cell.006", (0.058, 0.355, -0.070), (-0.017, 0.011, -0.013)),
    ("pumpkin_0_cell.007", (-0.073, 0.104, -0.104), (-0.020, 0.042, 0.040)),
]


def build_chunks(kind, cells, body, face_fn, export_file, coll, offset, body_sw="SNOW", cut_sw="SNOW_IN"):
    seeds = [U2B(*lp) + Vector((-c[0], -c[2], c[1])) for _, lp, c in cells]
    pivots = [U2B(*lp) for _, lp, _ in cells]
    # The face features, each as its own little mesh, to hand to the nearest cell whole.
    feats = new_bm()
    face_fn(feats, body)
    parts = []
    seen = set()
    for v in feats.verts:
        if v in seen:
            continue
        stack, island = [v], []
        seen.add(v)
        while stack:
            x = stack.pop()
            island.append(x)
            for e in x.link_edges:
                o = e.other_vert(x)
                if o not in seen:
                    seen.add(o)
                    stack.append(o)
        parts.append(island)
    owner = []
    for island in parts:
        mid = sum((x.co for x in island), Vector()) / len(island)
        owner.append(min(range(len(seeds)), key=lambda i: (seeds[i] - mid).length))
    zr = (body.zmin, body.zmax)
    made = []
    for i, (name, lp, c) in enumerate(cells):
        bm = new_bm()
        add_body(bm, body, cuts=4, sw=body_sw)
        for j in range(len(seeds)):
            if j == i:
                continue
            no = (seeds[j] - seeds[i]).normalized()
            co = (seeds[i] + seeds[j]) / 2
            cut_keep(bm, co, no, cap_sw=cut_sw)
        # this cell's features
        L = layer(bm)
        Lf = layer(feats)
        for k, island in enumerate(parts):
            if owner[k] != i:
                continue
            iset = set(island)
            faces = {f for x in island for f in x.link_faces}
            vmap = {x: bm.verts.new(x.co) for x in iset}
            for f in faces:
                nf = bm.faces.new([vmap[x] for x in f.verts])
                nf[L] = f[Lf]
                nf.smooth = f.smooth
        if not bm.verts:
            print("EMPTY CELL", name)
        for v in bm.verts:
            v.co -= pivots[i]
        ob = to_object(bm, f"XC_{kind}_{i}", coll, export_file, name, location=pivots[i] + offset, zrange=zr)
        made.append(ob)
        bm.free()
    feats.free()
    print("CHUNKS", kind, len(made))
    return made


# ------------------------------------------------------------------------------------------------ extras
# The other pumpkins in the house (numbers are the Halloween meshes' Unity mesh-space measures, y up).
PUMPKIN_Z = [  # name, centre x, centre z, body bottom y, body top y, max radius, mini snowman?
    ("pumpkin_Z.000", 0.0003, 0.0045, -0.1893, 0.1875, 0.2911, False),
    ("pumpkin_Z.001", -0.0006, 0.0033, -0.1631, 0.2197, 0.3104, True),
    ("pumpkin_Z.002", -0.0001, 0.0041, -0.1631, 0.1993, 0.3080, False),
    ("pumpkin_Z.003", -0.0014, 0.0026, -0.1631, 0.3145, 0.3459, False),
    ("pumpkin_Z.004", -0.0007, 0.0036, -0.1821, 0.2742, 0.3512, True),
    ("pumpkin_Z.005", -0.0005, 0.0032, -0.1920, 0.2818, 0.3235, True),
    ("pumpkin_Z.006", -0.0010, 0.0030, -0.1907, 0.2552, 0.3452, False),
    ("pumpkin_Z.007", 0.0032, 0.0090, -0.1768, 0.2508, 0.3261, False),
    ("pumpkin_Z.008", 0.0020, 0.0072, -0.1872, 0.2401, 0.3310, True),
]
MUSIC_CELLS = [  # name, piece position, mesh bounds centre (Unity, the drop prefab = the player's mesh space)
    ("pumpkin_music_player_cell", (0.0277, 0.3573, 0.0379), (0.0042, -0.0481, 0.0308)),
    ("pumpkin_music_player_cell.001", (0.0044, 0.3315, -0.1089), (-0.0059, -0.0653, 0.0046)),
    ("pumpkin_music_player_cell.002", (-0.0415, 0.2353, -0.2163), (0.0139, -0.0221, 0.0504)),
    ("pumpkin_music_player_cell.003", (-0.1991, 0.2271, -0.0467), (0.0246, -0.0321, -0.0123)),
    ("pumpkin_music_player_cell.004", (0.2083, 0.1626, -0.0116), (-0.0384, 0.0031, -0.0024)),
    ("pumpkin_music_player_cell.005", (-0.0282, 0.1729, 0.2024), (0.0075, 0.0034, -0.0408)),
    ("pumpkin_music_player_cell.006", (0.1542, 0.3063, -0.1200), (-0.0083, -0.0314, 0.0127)),
    ("pumpkin_music_player_cell.007", (0.0222, 0.5985, 0.0180), (0.0261, 0.0869, 0.0140)),
    ("pumpkin_music_player_cell.008", (-0.0211, 0.0370, -0.0489), (-0.0063, 0.0698, -0.0101)),
    ("pumpkin_music_player_cell.009", (0.1272, 0.0822, -0.1360), (-0.0174, 0.0432, 0.0182)),
    ("pumpkin_music_player_cell.010", (-0.0056, 0.0865, 0.3266), (-0.0019, 0.0066, 0.0085)),
]
SACK_CELLS = [
    ("pumpkin_bag_cell", (-0.0961, -0.7592, -0.2714), (0.0161, -0.0546, -0.0172)),
    ("pumpkin_bag_cell.001", (0.0048, -0.7576, 0.0646), (0.0039, 0.0062, -0.0063)),
    ("pumpkin_bag_cell.002", (-0.2548, -0.5702, -0.1500), (0.0152, 0.0070, 0.0237)),
    ("pumpkin_bag_cell.003", (0.1562, -0.5377, -0.2224), (-0.0124, -0.0250, 0.0539)),
    ("pumpkin_bag_cell.004", (-0.0030, -0.2640, 0.0575), (0.0052, -0.0685, 0.0126)),
]
ATLAS_PNG = REPO + "/Assets/M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png"


def body_between(cx, cz, bottom, top, rx, ry=None, flat=0.88, seed=1, lump=0.012, flat_top=None):
    """A Body (Blender space) from Unity measures: centre x/z, bottom and top y, radii; the soft flat bottom sits on
    Bottom and the top reaches Top."""
    ry = rx if ry is None else ry
    below = (flat + (1 - flat) * 0.25) if flat is not None else 1.0
    above = (flat_top + (1 - flat_top) * 0.35) if flat_top is not None else 1.0
    rz = (top - bottom) / (below + above)
    return Body(U2B(cx, bottom + rz * below, cz), Vector((rx, ry, rz)), lump=lump, seed=seed, flat=flat, flat_top=flat_top)


def add_torus(bm, center, R, r, sw, segs=12, sides=6, axis=Vector((0, 0, 1)), smooth=True):
    """A closed ring (quads) around axis."""
    tmp = new_bm()
    axis = axis.normalized()
    a = Vector((1, 0, 0)) if abs(axis.x) < 0.9 else Vector((0, 1, 0))
    u = axis.cross(a).normalized()
    w = axis.cross(u).normalized()
    rings = []
    for i in range(segs):
        t = 2 * math.pi * i / segs
        radial = u * math.cos(t) + w * math.sin(t)
        c = center + radial * R
        rings.append([tmp.verts.new(c + (radial * math.cos(2 * math.pi * k / sides) + axis * math.sin(2 * math.pi * k / sides)) * r)
                      for k in range(sides)])
    for i in range(segs):
        r0, r1 = rings[i], rings[(i + 1) % segs]
        for k in range(sides):
            tmp.faces.new((r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k]))
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=smooth)
    tmp.free()


def edge_loops(edges):
    """Groups edges into connected loops (lists of edges)."""
    parent = {}

    def root(v):
        while parent[v] is not v:
            parent[v] = parent[parent[v]]
            v = parent[v]
        return v
    for e in edges:
        for v in e.verts:
            parent.setdefault(v, v)
    for e in edges:
        a, b = root(e.verts[0]), root(e.verts[1])
        if a is not b:
            parent[a] = b
    groups = {}
    for e in edges:
        groups.setdefault(root(e.verts[0]), []).append(e)
    return list(groups.values())


def add_shell(bm, body, plane_co, plane_no, k=0.85, sw_out="SNOW", sw_in="SNOW_IN", sw_rim="SNOW", cuts=4,
              more_planes=()):
    """A hollow snowball opened by planes (the side each plane_no points to is cut away): the outside, an inside (the
    outside scaled by k toward the centre, facing in) and a rim joining them at each opening."""
    outer = new_bm()
    add_body(outer, body, cuts=cuts, sw=sw_out)
    for co, no in [(plane_co, plane_no)] + list(more_planes):
        geom = outer.verts[:] + outer.edges[:] + outer.faces[:]
        bmesh.ops.bisect_plane(outer, geom=geom, dist=1e-6, plane_co=co, plane_no=no, clear_outer=True)
    inner = outer.copy()
    Li = layer(inner)
    for v in inner.verts:
        v.co = body.c + (v.co - body.c) * k
    bmesh.ops.reverse_faces(inner, faces=inner.faces[:])
    for f in inner.faces:
        f[Li] = swi(sw_in)
    both = new_bm()
    merge_into(both, outer)
    merge_into(both, inner)
    bmesh.ops.remove_doubles(both, verts=both.verts[:], dist=1e-7)
    loops = edge_loops([e for e in both.edges if e.is_boundary])

    def centre(loop):
        vs = {v for e in loop for v in e.verts}
        return sum((v.co for v in vs), Vector()) / len(vs)
    # Each inner rim is its outer rim scaled by k toward the centre: pair them so every opening gets its own rim.
    pairs, used = [], set()
    for i, a in enumerate(loops):
        want = body.c + (centre(a) - body.c) * k
        for j, b in enumerate(loops):
            if j != i and j not in used and i not in used and (centre(b) - want).length < 1e-4:
                pairs.append((a, b))
                used.update((i, j))
    if len(used) != len(loops):
        print("SHELL WARN: rims not paired", len(loops), "loops,", len(pairs), "pairs; bridging all at once")
        pairs = [(sum(loops, []), [])]
    L = layer(both)
    for a, b in pairs:
        res = bmesh.ops.bridge_loops(both, edges=a + b)
        for f in res.get("faces", []):
            f[L] = swi(sw_rim)
            f.smooth = True
    print("SHELL openings", len(pairs))
    merge_into(bm, both)
    outer.free(); inner.free(); both.free()


def build_pumpkin_z(coll):
    """pumpkin_Z (9 random looks): plain snowballs; the gourd-shaped ones become little two-ball snowmen."""
    made = []
    for i, (name, cx, cz, bot, top, rmax, mini) in enumerate(PUMPKIN_Z):
        bm = new_bm()
        if not mini:
            body = body_between(cx, cz, bot, top + 0.05, rmax * 0.95, seed=40 + i)
            add_body(bm, body, cuts=4)
        else:
            r0 = rmax * 0.93
            low = body_between(cx, cz, bot, bot + r0 * 1.55, r0, seed=40 + i)
            add_body(bm, low, cuts=4)
            r1 = r0 * 0.62
            up_bottom = low.zmax - r1 * 0.55
            up = Body(U2B(cx, up_bottom + r1 * 0.97, cz), Vector((r1, r1, r1 * 0.97)), lump=0.012, seed=60 + i)
            add_body(bm, up, cuts=4)
            face_friendly(bm, up, s=r1 / 0.27 * 0.95)
            rnd = random.Random(70 + i)
            for k in range(3):  # coal buttons down the front
                coal(bm, low, 0, 38 - k * 26, (0.035, 0.035, 0.03), twist=rnd.uniform(-30, 30), rnd=rnd)
        made.append(to_object(bm, "XS_" + name.replace(".", "_"), coll, "Snowball_Z", name, location=((i - 4) * 0.8, 3.2, 0)))
        bm.free()
    return made


def build_candle_bowl(coll):
    """pumpkin_2 (Pumpkin_Candle's bowl and its candle, one mesh): a hollow snow lantern, rim at the old rim height,
    glowing warm inside, with the candle where the old one stood (Unity: r 0.036 round the y axis, top at 0.027; the
    CandleFlame sits on it). The rim is lower than the pumpkin's (0.030) so the candle shows over it, as it did between
    the pumpkin's notches."""
    bottom, rim = -0.1337, -0.02
    rz = (rim - bottom) / (0.9 + 0.1 * 0.25)
    body = Body(U2B(0.0, rim, 0.003), Vector((0.205, 0.205, rz)), lump=0.015, seed=81, flat=0.9)
    bm = new_bm()
    add_shell(bm, body, U2B(0, rim, 0), Vector((0, 0, 1)), k=0.8, sw_in="WARM_LIGHT")
    add_tube(bm, [U2B(0, y, 0) for y in (-0.122, -0.05, 0.027)], [0.036, 0.036, 0.035], "CANDLE", sides=10)
    add_tube(bm, [U2B(0, y, 0) for y in (0.020, 0.044)], [0.0045, 0.004], "BLACK", sides=4)  # wick
    return to_object(bm, "XS_Snow_Candle_Bowl", coll, "Snow_Candle_Bowl", "pumpkin_2", location=(-2.4, 1.6, 0))


def build_snow_butt(coll):
    """pumpkin_4 (the bee and spider bosses' pumpkin butt): a hollow snowball with the old one's two openings, measured
    by rays from (0.007, 0.05, -0.001) in Unity mesh space (pumpkin_4.fbx is turned 146 deg in its file): the front one
    where the skull looks out (axis (0.505, -0.198, -0.84), ~40 deg) and the bottom one the body goes in (~39 deg)."""
    body = body_between(0.0067, -0.0015, -0.1797, 0.215, 0.31, flat=None, seed=83, lump=0.015)
    hole = U2B(0.505, -0.198, -0.84).normalized()
    front = U2B(0.007, 0.05, -0.001) + hole * 0.222
    down = U2B(0, -1, 0)
    bm = new_bm()
    add_shell(bm, body, front, hole, k=0.86, more_planes=[(U2B(0.0067, -0.15, -0.0015), down)])
    return to_object(bm, "XS_Snow_Butt", coll, "Snow_Butt", "pumpkin_4", location=(-3.2, 1.6, 0))


def build_santa_hat(coll):
    """pumpkin_crown (the bosses' crown): a Santa hat of the same size (fur rim, red cone flopping back, pompom)."""
    bm = new_bm()
    base = -0.133
    add_torus(bm, U2B(0, base + 0.035, 0.003), 0.188, 0.036, "WHITE", segs=14, sides=6)
    pts, rads = [], []
    for i in range(7):
        s = i / 6
        y = base + 0.05 + 0.27 * math.sin(s * math.pi * 0.5)  # rises, then flops backward (Unity -Z)
        z = 0.003 - 0.20 * s * s
        pts.append(U2B(0.02 * s, y - 0.07 * s * s * s, z))
        rads.append(0.185 * (1 - s) ** 1.1 + 0.018)
    add_tube(bm, pts, rads, "RED", sides=8, cap_start=True, cap_end=True)
    tip = pts[-1]
    pom = Body(tip + Vector((0, 0.01, -0.01)), Vector((0.05, 0.05, 0.05)), lump=0.08, seed=85)
    add_body(bm, pom, cuts=2, sw="WHITE")
    return to_object(bm, "XS_Santa_Hat", coll, "Santa_Hat", "pumpkin_crown", location=(-4.0, 1.6, 0))


# Runner hats (user 2026-12-08: "Santa's hat or elf's hat for some of them"). They stand in for the runners' witch hats,
# which sit on the head at the head's own origin (Witch_Hat: Pumpkin_3/5, Bad_Pumpkin_3/5 and the tower's prize hat;
# Witch_Hat_2: Pumpkin_7, Bad_Pumpkin_7), so each is built on the runner snowball (pumpkin_evil's space).
def hat_ring(body, tilt=12.0, side=0.0, alpha=58.0, segs=16):
    """Where a hat meets the head: a ring of (point, normal) on the body round an axis leaning back by tilt (deg) and to
    the viewer's right by side, alpha deg out from the axis. Returns (ring, axis, e1, e2)."""
    A = Matrix.Rotation(math.radians(side), 3, "Y") @ Matrix.Rotation(math.radians(-tilt), 3, "X") @ Vector((0, 0, 1))
    X = Vector((1, 0, 0))
    e1 = (X - A * X.dot(A)).normalized()
    e2 = A.cross(e1).normalized()
    a = math.radians(alpha)
    ring = []
    for k in range(segs):
        ph = 2 * math.pi * k / segs
        d = (A * math.cos(a) + (e1 * math.cos(ph) + e2 * math.sin(ph)) * math.sin(a)).normalized()
        ring.append((body.shape(d), body.normal(d)))
    return ring, A, e1, e2


def add_loop_tube(bm, pts, r, sw, sides=6, fluff=0.0, rnd=None, smooth=True):
    """A closed tube round a closed loop of points (a hat's fur band); fluff jitters it (share of r)."""
    tmp = new_bm()
    n = len(pts)
    c = sum(pts, Vector()) / n
    rings = []
    for i, p in enumerate(pts):
        t = (pts[(i + 1) % n] - pts[i - 1]).normalized()
        out = p - c
        out = (out - t * out.dot(t)).normalized()
        b = t.cross(out).normalized()
        ring = []
        for k in range(sides):
            ang = 2 * math.pi * k / sides
            rr = r * (1 + (rnd.uniform(-1, 1) * fluff if rnd else 0.0))
            ring.append(tmp.verts.new(p + (out * math.cos(ang) + b * math.sin(ang)) * rr))
        rings.append(ring)
    for i in range(n):
        r0, r1 = rings[i], rings[(i + 1) % n]
        for k in range(sides):
            tmp.faces.new((r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k]))
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=smooth)
    tmp.free()


def cone_hat(bm, body, cone_sw, band_sw, tilt, side, height, flop, flop_dir, droop, band_r, fluff=0.0, segs=16,
             steps=8, tip_r=0.016, alpha=58.0, seed=1):
    """A soft cone hat on the body: it starts at the head (a fur band over the seam), rises along the leaning axis and
    flops toward flop_dir (Blender space), its tip drooping by droop. Returns the tip's centre and direction."""
    rnd = random.Random(seed)
    ring, A, e1, e2 = hat_ring(body, tilt, side, alpha, segs)
    pts = [p for p, _ in ring]
    C0 = sum(pts, Vector()) / segs
    R0 = sum(((p - C0) - A * (p - C0).dot(A)).length for p in pts) / segs
    F = Vector(flop_dir)
    F = (F - A * F.dot(A)).normalized()
    centres, radii = [C0], [R0]
    for i in range(1, steps + 1):
        s = i / steps
        centres.append(C0 + A * (height * math.sin(s * math.pi * 0.5) - droop * s ** 3) + F * (flop * s * s))
        radii.append(R0 * (1 - s) ** 1.15 + tip_r)
    tmp = new_bm()
    rings = [[tmp.verts.new(p + A * 0.004) for p in pts]]   # the first ring hugs the head under the band
    for i in range(1, steps + 1):
        t = (centres[min(i + 1, steps)] - centres[i - 1]).normalized()
        a1 = (e1 - t * e1.dot(t)).normalized()
        a2 = t.cross(a1).normalized()
        rings.append([tmp.verts.new(centres[i] + (a1 * math.cos(2 * math.pi * k / segs) + a2 * math.sin(2 * math.pi * k / segs)) * radii[i])
                      for k in range(segs)])
    for i in range(steps):
        for k in range(segs):
            tmp.faces.new((rings[i][k], rings[i][(k + 1) % segs], rings[i + 1][(k + 1) % segs], rings[i + 1][k]))
    tmp.faces.new(rings[0][::-1])   # closed: flat inside the head (a hat on its own shows a bottom)
    tmp.faces.new(rings[-1])
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, cone_sw, smooth=True)
    tmp.free()
    add_loop_tube(bm, [p + nn * band_r * 0.45 for p, nn in ring], band_r, band_sw, sides=6, fluff=fluff, rnd=rnd)
    return centres[-1], (centres[-1] - centres[-2]).normalized()


def runner_head_body():
    if "evil" not in SNOWBALLS:
        m = measure("Bedroom_Stuffs/pumpkin_evil.fbx")
        SNOWBALLS["evil"] = head_body(m, seed=3, shrink=0.90, flat=0.88, top_add=0.03)
    return SNOWBALLS["evil"]


def build_runner_hats():
    """The Santa hat (Witch_Hat) and the elf hat (Witch_Hat_2), each also shown on a laughing head (not exported)."""
    coll = collection("Xmas_Runner_Hats")
    body = runner_head_body()
    made = {}
    # Santa: red, a fluffy white band, flopping back to the viewer's right, a pompom on the drooping tip.
    bm = new_bm()
    tip, d = cone_hat(bm, body, "RED", "WHITE", tilt=12, side=-6, height=0.27, flop=0.17, flop_dir=(0.75, 0.65, 0),
                      droop=0.10, band_r=0.034, fluff=0.18, seed=91)
    pom = Body(tip + d * 0.03, Vector((0.047, 0.047, 0.045)), lump=0.10, seed=93)
    add_body(bm, pom, cuts=2, sw="WHITE")
    made["santa"] = to_object(bm, "XS_Runner_Santa_Hat", coll, "Runner_Santa_Hat", "Witch_Hat", location=(2.4, 0, 0),
                              zrange=(body.zmin, body.zmax + 0.3))
    bm.free()
    # Elf: green and tall, a red band, the tip curling over to the viewer's left with a gold bell.
    bm = new_bm()
    tip, d = cone_hat(bm, body, "GREEN", "RED", tilt=8, side=5, height=0.40, flop=0.24, flop_dir=(-1.0, 0.25, 0),
                      droop=0.16, band_r=0.026, fluff=0.04, seed=95, tip_r=0.012)
    bell = Body(tip + d * 0.028, Vector((0.033, 0.033, 0.036)), lump=0.0, seed=97)
    add_body(bm, bell, cuts=2, sw="GOLD")
    made["elf"] = to_object(bm, "XS_Runner_Elf_Hat", coll, "Runner_Elf_Hat", "Witch_Hat_2", location=(3.2, 0, 0),
                            zrange=(body.zmin, body.zmax + 0.4))
    bm.free()
    # The laughing head (with its hand-placed face) under each hat, for the pictures only.
    head = bpy.data.objects.get("XS_Snowball_Evil")
    for key, x in (("head_santa", 2.4), ("head_elf", 3.2)):
        if head is not None:
            ob = bpy.data.objects.new("XP_" + key, joined_mesh(head, "XP_" + key))
            coll.objects.link(ob)
        else:
            bm = new_bm()
            add_body(bm, body, cuts=4)
            face_laugh(bm, body, s=1.0)
            ob = to_object(bm, "XP_" + key, coll)
            bm.free()
        ob.location = (x, 0, 0)
        made[key] = ob
    return made


def sack_parts(bm):
    """The Santa sack's top: gathered neck, gold rope, frill and a present peeking out (each a separate piece)."""
    neck = [U2B(0, y, 0.006) for y in (-0.30, -0.22, -0.15, -0.10)]
    add_tube(bm, neck, [0.17, 0.12, 0.10, 0.11], "RED", sides=8)
    add_torus(bm, U2B(0, -0.165, 0.006), 0.112, 0.024, "GOLD", segs=12, sides=6)
    frill = [U2B(0, y, 0.006) for y in (-0.11, -0.05, 0.0)]
    add_tube(bm, frill, [0.10, 0.16, 0.19], "RED", sides=10, cap_start=False, cap_end=True)
    rot = Matrix.Rotation(math.radians(14), 3, "Y") @ Matrix.Rotation(math.radians(-10), 3, "X")
    gift_c = U2B(0.03, 0.06, 0.02)
    add_box(bm, gift_c, rot, (0.15, 0.15, 0.13), "GREEN")
    add_box(bm, gift_c, rot, (0.155, 0.035, 0.135), "GOLD")
    add_box(bm, gift_c, rot, (0.035, 0.155, 0.135), "GOLD")


def sack_body():
    return body_between(0.0, 0.006, -0.95, -0.21, 0.40, ry=0.39, flat=0.85, seed=87, lump=0.035)


def build_santa_sack(coll):
    """pumpkin_bag: Santa's sack, the same height."""
    body = sack_body()
    bm = new_bm()
    add_body(bm, body, cuts=5, sw="RED")
    sack_parts(bm)
    return to_object(bm, "XS_Santa_Sack", coll, "Santa_Sack", "pumpkin_bag", location=(-4.8, 1.6, 0))


_ATLAS = {}


def atlas_pixels():
    """The furniture atlas as an array (row 0 = bottom, the stored sRGB numbers), loaded once."""
    if "px" not in _ATLAS:
        img = bpy.data.images.load(ATLAS_PNG, check_existing=True)
        w, h = img.size
        arr = np.empty(w * h * 4, np.float32)
        img.pixels.foreach_get(arr)
        _ATLAS["px"] = (arr.reshape(h, w, 4), w, h)
        bpy.data.images.remove(img)
    return _ATLAS["px"]


def nearest_swatch(rgb, names):
    """The palette swatch (by its light colour, linear-ish distance) nearest an atlas colour."""
    best, bd = names[0], 1e9
    for n in names:
        _, dark, light, _ = SW[n]
        for c in (dark, light, tuple((a + b) / 2 for a, b in zip(dark, light))):
            d = sum((x - y) ** 2 for x, y in zip(rgb, c))
            if d < bd:
                best, bd = n, d
    return best


def music_horn(bm):
    """The Halloween player's gramophone horn and neck (faces above the pumpkin), recoloured from the atlas onto
    the palette."""
    objs = import_source("Bedroom_Stuffs/pumpkin_music_player.fbx")
    src = [o for o in objs if o.type == "MESH"][0]
    sbm = bmesh.new()
    sbm.from_mesh(src.data)
    sbm.transform(src.matrix_world)
    uvl = sbm.loops.layers.uv.active
    px, w, h = atlas_pixels()
    tmp = new_bm()
    L = layer(tmp)
    vmap = {}
    for f in sbm.faces:
        if f.calc_center_median().z < 0.36:
            continue
        uv = sum((l[uvl].uv for l in f.loops), Vector((0, 0))) / len(f.loops) if uvl else Vector((0, 0))
        x = int(clamp(uv.x % 1.0, 0, 0.9999) * w)
        y = int(clamp(uv.y % 1.0, 0, 0.9999) * h)
        rgb = tuple(float(c) for c in px[y, x, :3])
        sw = nearest_swatch(rgb, ["GOLD", "BLACK", "COAL", "WOOD", "BARK", "CREAM", "SILVER"])
        vs = []
        for v in f.verts:
            if v not in vmap:
                vmap[v] = tmp.verts.new(v.co)
            vs.append(vmap[v])
        try:
            nf = tmp.faces.new(vs)
            nf[L] = swi(sw)
            nf.smooth = f.smooth
        except ValueError:
            pass
    sbm.free()
    remove_objects(objs)
    merge_into(bm, tmp)
    tmp.free()


def music_body():
    return body_between(0.0105, 0.0078, 0.024, 0.42, 0.27, seed=89)


def build_music_player(coll):
    """pumpkin_music_player (the room radios): a snowman head with the old gramophone horn on top."""
    body = music_body()
    bm = new_bm()
    add_body(bm, body, cuts=4)
    face_friendly(bm, body, s=1.0)
    music_horn(bm)
    return to_object(bm, "XS_Snow_Music_Player", coll, "Snow_Music_Player", "pumpkin_music_player", location=(-5.8, 1.6, 0))


def build_extras():
    coll = collection("Xmas_Extras")
    made = {"z": build_pumpkin_z(coll)}
    made["bowl"] = build_candle_bowl(coll)
    made["butt"] = build_snow_butt(coll)
    made["hat"] = build_santa_hat(coll)
    made["sack"] = build_santa_sack(coll)
    made["music"] = build_music_player(coll)
    ccoll = collection("Xmas_Extra_Chunks")
    made["music_chunks"] = build_chunks("Music", MUSIC_CELLS, music_body(),
                                        lambda b, body: (face_friendly(b, body, s=1.0), music_horn(b)),
                                        "Snow_Music_Player_Chunks", ccoll, Vector((-5.8, 3.2, 0)))
    made["sack_chunks"] = build_chunks("Sack", SACK_CELLS, sack_body(), lambda b, body: sack_parts(b),
                                       "Santa_Sack_Chunks", ccoll, Vector((-4.8, 3.2, 0)), body_sw="RED", cut_sw="RED")
    return made


# ------------------------------------------------------------------------------------------------ snowman boss
# Pumpkin_Boss_Z's pumpkins as snowballs, in its bind pose (Unity mesh space; its face looks along +Z). The parts go to
# Snowman_Boss_Parts.fbx, one mesh per part; Tools > 429 Game > Theme > Christmas Setup > 1 Snowballs merges them onto
# the boss's own bones (Snowman_Boss_Z.asset): every pumpkin and every vine goes (user: no vines). To change the snowman:
# move or reshape the parts in Exports/Xmas/Xmas_Models.blend (collection Xmas_Snowman_Boss; keep their names), save,
# run this script with --parts none (exports without rebuilding), then the Unity menu (on Halloween).
# How each part follows the bones (ChristmasThemeSetup.BossRules): Base = Hips, Head = Head; Hat, Brows, Nose and
# Mouth = HeadTop (the face turns over the ball, round its middle); Eyes = eye.L / eye.R (the nearer one); Scarf = the
# chest; every other ball = the weights of the old pumpkin nearest to it. Keep the head ball round its pivot.
BOSS_JSON = os.path.dirname(os.path.abspath(__file__)) + "/boss_bind.json"
BOSS_SHOW = Vector((7.0, 0.0, 0.0))  # where the parts sit in the .blend (the export puts them back at the origin)


def boss_islands():
    with open(BOSS_JSON, encoding="utf-8") as f:
        data = json.load(f)
    return {isl["bone"]: isl for isl in data["islands"]}, data["bones"]


def ball_from(isl, scale=1.0, seed=1, flat=None, top=None, lump=0.012):
    lo, hi = isl["lo"], isl["hi"]
    cx, cz = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2
    rx = (hi[0] - lo[0]) / 2 * scale
    ry = (hi[2] - lo[2]) / 2 * scale
    bottom = lo[1] + (hi[1] - lo[1]) * (1 - scale) / 2
    t = (top if top is not None else hi[1]) - (hi[1] - lo[1]) * (1 - scale) / 2
    return body_between(cx, cz, bottom, t, rx, ry, flat=flat, seed=seed, lump=lump)


def add_ring(bm, center, R, thick, half_h, sw_of_seg, segs=20, sides=6, puff=0.0, seed=0):
    """A closed horizontal ring (quads) round center: radii R = (x, y), an oval section thick (out) x half_h (up),
    puffed per segment (smooth bumps: a fluffy brim, packed snow). sw_of_seg(i) = the swatch of segment i."""
    tmp = new_bm()
    L = layer(tmp)
    rnd = random.Random(seed)
    ph = [rnd.uniform(0, 6.283) for _ in range(3)]
    rings = []
    for i in range(segs):
        a = 2 * math.pi * i / segs
        f = 1 + puff * (0.55 * math.sin(3 * a + ph[0]) + 0.3 * math.sin(7 * a + ph[1]) + 0.25 * math.sin(11 * a + ph[2]))
        radial = Vector((math.cos(a) * R[0], math.sin(a) * R[1], 0))
        out = Vector((math.cos(a), math.sin(a), 0))
        ring = []
        for k in range(sides):
            b = 2 * math.pi * k / sides
            ring.append(tmp.verts.new(center + radial + out * math.cos(b) * thick * f + Vector((0, 0, math.sin(b) * half_h * f))))
        rings.append(ring)
    for i in range(segs):
        r0, r1 = rings[i], rings[(i + 1) % segs]
        for k in range(sides):
            fc = tmp.faces.new((r0[k], r1[k], r1[(k + 1) % sides], r0[(k + 1) % sides]))
            fc[L] = swi(sw_of_seg(i))
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, None, smooth=True)
    tmp.free()


def add_band(bm, points, widths, thick, side_hint, sw_of_seg, cap_start=True, cap_end=True):
    """A flat closed strip through points (a scarf's tail): an oval section widths[i] wide (along side_hint, kept
    square to the path) and thick deep; segment i (points i..i+1) on swatch sw_of_seg(i)."""
    tmp = new_bm()
    L = layer(tmp)
    sides = 6
    rings = []
    for i, p in enumerate(points):
        d = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        s = (side_hint - d * side_hint.dot(d)).normalized()
        n = d.cross(s).normalized()
        ring = []
        for k in range(sides):
            b = 2 * math.pi * k / sides
            ring.append(tmp.verts.new(p + s * math.cos(b) * widths[i] * 0.5 + n * math.sin(b) * thick * 0.5))
        rings.append(ring)
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(sides):
            fc = tmp.faces.new((r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k]))
            fc[L] = swi(sw_of_seg(i))
    for ring, i, on in ((rings[0][::-1], 0, cap_start), (rings[-1], len(rings) - 2, cap_end)):
        if not on:
            continue
        for quad in ((ring[0], ring[1], ring[2], ring[3]), (ring[3], ring[4], ring[5], ring[0])):
            fc = tmp.faces.new(quad)
            fc[L] = swi(sw_of_seg(i))
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, None, smooth=True)
    tmp.free()


def add_loop(bm, points, r, sw, sides=4):
    """A closed tube round a closed path (a light string's wire)."""
    tmp = new_bm()
    n_ = len(points)
    rings = []
    for i, p in enumerate(points):
        d = (points[(i + 1) % n_] - points[i - 1]).normalized()
        a = Vector((0, 0, 1)).cross(d)
        if a.length < 1e-4:
            a = Vector((1, 0, 0)).cross(d)
        a.normalize()
        b = d.cross(a).normalized()
        rings.append([tmp.verts.new(p + (a * math.cos(2 * math.pi * k / sides) + b * math.sin(2 * math.pi * k / sides)) * r)
                      for k in range(sides)])
    for i in range(n_):
        r0, r1 = rings[i], rings[(i + 1) % n_]
        for k in range(sides):
            tmp.faces.new((r0[k], r0[(k + 1) % sides], r1[(k + 1) % sides], r1[k]))
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=True)
    tmp.free()


def add_holly_leaf(bm, base, along, flat_n, length, width, sw="HOLLY"):
    """A low-poly holly leaf: a thin spindle from base along `along`, its blade square to flat_n, with spiky edges."""
    tmp = new_bm()
    along = along.normalized()
    s = flat_n.cross(along).normalized()
    n = along.cross(s).normalized()
    st = 7
    rings = []
    for i in range(st):
        t = i / (st - 1)
        w = width * 0.5 * (math.sin(math.pi * t) ** 0.7) * (1.25 if i % 2 else 0.8) + 0.002
        if i in (0, st - 1):
            w = 0.002
        th = max(0.003, w * 0.18)
        bend = n * (0.12 * length * math.sin(math.pi * t))  # a gentle curl
        c = base + along * (length * t) + bend
        rings.append([tmp.verts.new(c + s * w), tmp.verts.new(c + n * th), tmp.verts.new(c - s * w), tmp.verts.new(c - n * th)])
    for i in range(st - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(4):
            tmp.faces.new((r0[k], r0[(k + 1) % 4], r1[(k + 1) % 4], r1[k]))
    tmp.faces.new(rings[0][::-1])
    tmp.faces.new(rings[-1])
    # the midrib's crease: the top side's middle line sits a little lower
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp, sw, smooth=False)
    tmp.free()


def carrot_ringed(bm, body, yaw, pitch, length, r0, droop=0.012, sink=0.022, rings=4, sw="CARROT"):
    """carrot() with growth rings: a tube of 2 * rings + 1 stations, every other one pinched in."""
    d = surface_dir(yaw, pitch)
    p = body.shape(d)
    n = body.normal(d)
    fwd = (n * 0.75 + d * 0.25).normalized()
    down = Vector((0, 0, -1))
    st = 2 * rings + 1
    pts, rads = [], []
    for i in range(st):
        s = i / (st - 1)
        pts.append(p - fwd * sink + fwd * (length + sink) * s + down * droop * s * s)
        r = r0 * (1 - s) + r0 * 0.12 * s
        rads.append(r * (0.86 if (i % 2 and 0 < i < st - 1) else 1.0))
    add_tube(bm, pts, rads, sw, sides=6)


def junction(lower, upper):
    """Where upper sits on lower: (centre, radii x/y) of the ring where their sides meet (the closest match of their
    widths between upper's bottom and lower's top)."""
    lo_z, hi_z = upper.zmin, lower.zmax
    if hi_z <= lo_z:
        z = (lo_z + hi_z) / 2
        return Vector((upper.c.x, upper.c.y, z)), (upper.r.x * 0.3, upper.r.y * 0.3)

    def width(b, z):
        k = 1 - ((z - b.c.z) / b.r.z) ** 2
        return math.sqrt(max(0.0, k))

    best = None
    for i in range(1, 60):
        z = lo_z + (hi_z - lo_z) * i / 60
        wl, wu = width(lower, z), width(upper, z)
        rl, ru = (lower.r.x + lower.r.y) / 2 * wl, (upper.r.x + upper.r.y) / 2 * wu
        if best is None or abs(rl - ru) < best[0]:
            best = (abs(rl - ru), z, wl, wu)
    _, z, wl, wu = best
    w = min(wl, wu)
    t = 0.5
    cx = lower.c.x + (upper.c.x - lower.c.x) * t
    cy = lower.c.y + (upper.c.y - lower.c.y) * t
    return Vector((cx, cy, z)), (min(lower.r.x * wl, upper.r.x * wu), min(lower.r.y * wl, upper.r.y * wu))


def build_snowman_boss():
    coll = collection("Xmas_Snowman_Boss")
    isl, bones = boss_islands()
    made = {}

    def part(name, bm):
        made[name] = to_object(bm, "XB_" + name, coll, "Snowman_Boss_Parts", name, location=tuple(BOSS_SHOW))
        bm.free()

    # The big bottom ball (the slide butt: same place and size, the crack overlay and collider fit it). Nothing else
    # rides it: it hides when the butt breaks.
    base = ball_from(isl["Hips"], seed=101, flat=0.86, lump=0.010)
    bm = new_bm()
    add_body(bm, base, cuts=10)
    part("Snowman_Base", bm)
    # Waist and chest balls; shoulders, elbows and fists.
    waist = ball_from(isl["Waist"], seed=102)
    chest = ball_from(isl["Chest"], seed=103)
    for name, body, cuts in (("Snowman_Waist", waist, 7), ("Snowman_Chest", chest, 6)):
        bm = new_bm()
        add_body(bm, body, cuts=cuts)
        part(name, bm)
    for side in ("L", "R"):
        for bone, name, cuts in (("UpperArm", "Snowman_Shoulder", 5), ("LowerArm", "Snowman_Elbow", 5), ("Hand", "Snowman_Fist", 6)):
            bm = new_bm()
            add_body(bm, ball_from(isl[bone + "." + side], scale=0.98, seed=110 + len(made)), cuts=cuts)
            part(f"{name}.{side}", bm)

    # Packed snow where the balls were pressed together (a snowman someone built): lumpy collars, a shade darker.
    bm = new_bm()
    for k, (lower, upper, thick) in enumerate(((base, waist, 0.055), (waist, chest, 0.045))):
        c, (rx, ry) = junction(lower, upper)
        add_ring(bm, c, (rx - thick * 0.35, ry - thick * 0.35), thick, thick * 0.9, lambda i: "SNOW_IN",
                 segs=22, sides=6, puff=0.28, seed=130 + k)
    part("Snowman_Collars", bm)

    # Coal buttons down the front: three on the waist, two on the chest.
    bm = new_bm()
    rnd = random.Random(104)
    for body, pitches in ((waist, (30, 8, -14)), (chest, (-4, -30))):
        for p in pitches:
            coal(bm, body, rnd.uniform(-3, 3), p, (0.068, 0.068, 0.052), twist=rnd.uniform(-30, 30), rnd=rnd)
    part("Snowman_Buttons", bm)

    # A string of Christmas lights slung round the waist's lower half: it hangs from 6 points and sags between them;
    # 12 glowing bulbs (red, gold, green, blue) on little dark sockets.
    hang, sag, n_hang = -26.0, 13.0, 6
    def light_at(yaw):
        t = (yaw % (360 / n_hang)) / (360 / n_hang)
        pitch = hang - sag * math.sin(math.pi * t) ** 1.5
        d = surface_dir(yaw, pitch)
        return waist.shape(d), waist.normal(d)
    pts = []
    for i in range(72):
        p, n = light_at(i * 5.0)
        pts.append(p + n * 0.016)
    bm = new_bm()
    add_loop(bm, pts, 0.011, "PINE_DARK", sides=4)
    part("Snowman_Light_Wire", bm)
    bm = new_bm()
    cols = ["BULB_RED", "BULB_GOLD", "BULB_GREEN", "BULB_BLUE"]
    rnd = random.Random(140)
    for k in range(12):
        yaw = k * 30.0 + 15.0
        p, n = light_at(yaw)
        out = (n * 0.75 + Vector((0, 0, -0.65))).normalized()  # bulbs hang outward and down
        rot = frame_at(p, out, rnd.uniform(-20, 20))
        add_pebble(bm, p + n * 0.016 + out * 0.012, rot, (0.026, 0.026, 0.026), "PINE_DARK")
        add_pebble(bm, p + n * 0.016 + out * 0.045, rot, (0.040, 0.040, 0.062), cols[k % 4], rnd=rnd, jitter=0.04)
    part("Snowman_Light_Bulbs", bm)

    # The head: a ball round the face's pivot (HeadTop, Face and Jaw turn about it), down to the old head's bottom, so
    # the coal face and the hat slide over it and stay on it whatever the head does. The coal eyes sit on the eye bones
    # (they grow when the old eyes did); an angry coal face, the ringed carrot, a coal grin.
    h = isl["Stem.01"]  # the head island (its biggest share of verts rides the stem's first bone)
    pivot = Vector(bones["HeadTop"])
    R = pivot.y - h["lo"][1]
    cx, cz = pivot.x, pivot.z
    head = Body(U2B(*pivot), Vector((R, R, R)), lump=0.006, seed=120)
    bm = new_bm()
    add_body(bm, head, cuts=8)
    part("Snowman_Head", bm)

    def angles(at):
        """(yaw, pitch) of a Unity point seen from the head's middle, as coal() and carrot() take them."""
        d = Vector(at) - pivot
        return math.degrees(math.atan2(-d.x, d.z)), math.degrees(math.asin(d.y / d.length))

    rnd = random.Random(121)
    s = 1.3
    eye_yaw, eye_pitch = angles(bones["eye.L"])
    bm = new_bm()
    for side in (-1, 1):
        coal(bm, head, side * eye_yaw, eye_pitch, (0.066 * s, 0.046 * s, 0.042 * s), twist=side * 22, rnd=rnd)
    part("Snowman_Eyes", bm)
    bm = new_bm()
    for side in (-1, 1):
        coal(bm, head, side * (eye_yaw - 2), eye_pitch + 14, (0.090 * s, 0.024 * s, 0.032 * s), twist=side * 32, rnd=rnd)
    part("Snowman_Brows", bm)
    bm = new_bm()
    carrot_ringed(bm, head, 0, 4, 0.23, 0.042, droop=0.02, rings=4)
    part("Snowman_Nose", bm)
    bm = new_bm()
    for k in range(9):
        t = (k - 4) / 4
        size = 0.040 * (1.15 - 0.25 * abs(t))
        coal(bm, head, t * 34, -18 + 13 * t * t, (size, size * 0.85, size * 0.85), twist=rnd.uniform(-25, 25), rnd=rnd)
    part("Snowman_Mouth", bm)

    # Santa hat on the head top (a fluffy brim on the ball), flopping back and to the left (where the old stem curled),
    # a fluffy pompom, a holly sprig (2 leaves, 3 berries) on the brim's front left.
    bm = new_bm()
    top_y = pivot.y + 0.18
    ring_r = math.sqrt(R * R - 0.18 * 0.18)
    brim_c = U2B(cx, top_y, cz - 0.01)
    add_ring(bm, brim_c, (ring_r, ring_r), 0.050, 0.056, lambda i: "WHITE", segs=22, sides=6, puff=0.20, seed=122)
    pts, rads = [], []
    for i in range(10):
        q = i / 9
        y = top_y + 0.03 + 0.36 * math.sin(q * math.pi * 0.5) - 0.10 * q ** 3
        pts.append(U2B(cx - 0.16 * q * q, y, cz - 0.03 - 0.16 * q * q))
        rads.append(0.21 * (1 - q) ** 1.1 + 0.022)
    add_tube(bm, pts, rads, "RED", sides=10)
    add_body(bm, Body(pts[-1] + Vector((0.0, 0.0, -0.02)), Vector((0.072, 0.072, 0.068)), lump=0.16, seed=123), cuts=3, sw="WHITE")
    hy = -38.0  # the holly's place round the brim (viewer's left of the front)
    out = Vector((math.sin(math.radians(hy)), -math.cos(math.radians(hy)), 0.0))
    hb = brim_c + out * (ring_r + 0.045) + Vector((0, 0, 0.025))
    for ang, ln in ((-55.0, 0.115), (-150.0, 0.105)):  # up-left and down-left in the brim's outer face
        side = Vector((0, 0, 1)).cross(out).normalized()
        along = (side * math.cos(math.radians(ang)) + Vector((0, 0, 1)) * math.sin(math.radians(-ang))).normalized()
        along = (along + out * 0.35).normalized()
        add_holly_leaf(bm, hb, along, out, ln, 0.050)
    rnd = random.Random(124)
    for k in range(3):
        a = math.radians(90 + k * 120)
        side = Vector((0, 0, 1)).cross(out).normalized()
        c = hb + out * 0.018 + (side * math.cos(a) + Vector((0, 0, 1)) * math.sin(a)) * 0.020
        add_pebble(bm, c, frame_at(c, out), (0.030, 0.030, 0.030), "BERRY", rnd=rnd, jitter=0.05)
    part("Snowman_Hat", bm)

    # A knitted scarf where the head meets the chest: red with green and white stripes, a knot on the front left, a
    # long tail down the front and a short one over the shoulder, both with fringes.
    stripes = ["RED", "RED", "WHITE", "GREEN", "WHITE"]
    def stripe(i):
        return stripes[i % len(stripes)]
    bm = new_bm()
    neck_y = 1.752
    add_ring(bm, U2B(0.0, neck_y, 0.0), (0.168, 0.168), 0.050, 0.064, stripe, segs=25, sides=6, puff=0.10, seed=125)
    knot = U2B(0.075, neck_y - 0.035, 0.175)
    add_body(bm, Body(knot, Vector((0.062, 0.050, 0.060)), lump=0.10, seed=126), cuts=2, sw="RED")
    long_tail = [U2B(0.085, neck_y - 0.06, 0.20), U2B(0.11, neck_y - 0.16, 0.235), U2B(0.13, neck_y - 0.28, 0.255),
                 U2B(0.14, neck_y - 0.40, 0.262), U2B(0.145, neck_y - 0.50, 0.262)]
    short_tail = [U2B(0.035, neck_y - 0.05, 0.19), U2B(-0.02, neck_y - 0.13, 0.225), U2B(-0.045, neck_y - 0.24, 0.24),
                  U2B(-0.055, neck_y - 0.32, 0.245)]
    for tail, w in ((long_tail, 0.092), (short_tail, 0.082)):
        side = (tail[0] - tail[-1]).cross(Vector((0, -1, 0))).normalized()  # across the tail, in the front plane
        add_band(bm, tail, [w] * len(tail), 0.026, side, lambda i: stripe(i * 2 + 1))
        end, before = tail[-1], tail[-2]
        down = (end - before).normalized()
        for f in range(5):
            o = side * (w * 0.42) * ((f - 2) / 2)
            add_tube(bm, [end + o - down * 0.005, end + o + down * 0.045, end + o + down * 0.075 + side * 0.006 * (f - 2)],
                     [0.009, 0.008, 0.006], "RED", sides=4)
    part("Snowman_Scarf", bm)
    print("SNOWMAN parts", len(made))
    return made


# ------------------------------------------------------------------------------------------------ export + render
# ------------------------------------------------------------------------------------------------ pine tree + cones
# Pumpkin_Tree (the rooftop's tree of light) becomes a pine (user 2026-12-07: "Pumpkin Tree -> pine tree that drops pine
# cones"). Built in Unity world metres with the tree's root at the origin, as the tree stands at the end of its grow
# clip; Unity skins it onto the old tree's bones (ChristmasThemeSetup.BuildPineMesh), so the grow clip, the jiggle and
# the seed-pieces leaf rule play as before. The branches are the "leaves" (SeedTreeLeaves adds or takes away whole
# branches, each with its snow and its light). The 16 pumpkin slots hang 2.9-4.6 m up, 2.4-3.6 m out round (-0.1, 0.5):
# the lower tiers' tips reach them.
PINE_AXIS = (-0.10, 0.45)  # the crown's middle (Unity x, z) once the trunk has leaned over
PINE_LEAN_AT = 3.2
PINE_TOP = 7.55
PINE_TIERS = [  # attach height on the trunk, tip radius, tip height, branches
    (3.35, 3.70, 2.65, 16), (3.95, 3.30, 3.30, 15), (4.50, 2.85, 3.90, 14), (5.05, 2.35, 4.50, 12),
    (5.60, 1.85, 5.10, 11), (6.10, 1.40, 5.70, 9), (6.55, 0.95, 6.25, 8), (6.95, 0.55, 6.75, 6)]
TRUNK_R = [(-0.2, 0.44), (0.4, 0.34), (2.6, 0.29), (5.0, 0.19), (7.0, 0.09), (PINE_TOP - 0.3, 0.05)]
FROND_S = (0.0, 0.22, 0.45, 0.68, 0.86)  # stations along a branch (share of its length)
FROND_W = (0.35, 0.85, 1.0, 0.85, 0.55)  # half-width there (share of the branch's widest)
BULB_SW = ["BULB_RED", "BULB_GOLD", "BULB_BLUE", "BULB_GREEN"]
BAUBLE_SW = ["RED", "GOLD", "SILVER", "BLUE", "RED", "PURPLE"]
# The old tree's pumpkin slots (Pumpkin_Spawn's children; Unity, the prefab's space at the end of its grow): each takes
# the branch tip nearest to it, where its pine cone hangs instead of a light. pine_slots.json keeps the tips; the
# Christmas setup's 2 Pine Tree moves the slots there.
PINE_SLOTS = {
    "Pumpkin_Slot_1": (2.36, 4.58, 0.38), "Pumpkin_Slot_2": (1.72, 4.32, -1.08), "Pumpkin_Slot_3": (0.78, 3.75, -2.81),
    "Pumpkin_Slot_4": (0.12, 3.61, -2.64), "Pumpkin_Slot_5": (-0.96, 3.49, -2.27), "Pumpkin_Slot_6": (-1.59, 3.78, -1.66),
    "Pumpkin_Slot_7": (-2.53, 3.89, -0.73), "Pumpkin_Slot_8": (-2.38, 3.84, 0.47), "Pumpkin_Slot_9": (-2.60, 3.78, 1.00),
    "Pumpkin_Slot_10": (-2.24, 4.17, 2.47), "Pumpkin_Slot_11": (-1.67, 4.13, 2.89), "Pumpkin_Slot_12": (-0.73, 4.29, 3.39),
    "Pumpkin_Slot_13": (0.53, 2.86, 3.35), "Pumpkin_Slot_14": (1.79, 3.29, 3.31), "Pumpkin_Slot_15": (2.19, 3.84, 2.64),
    "Pumpkin_Slot_16": (2.64, 4.27, 1.24)}
PINE_SLOTS_JSON = os.path.dirname(os.path.abspath(__file__)) + "/pine_slots.json"


def table(tab, y):
    if y <= tab[0][0]:
        return tab[0][1]
    for (y0, r0), (y1, r1) in zip(tab, tab[1:]):
        if y <= y1:
            return r0 + (r1 - r0) * (y - y0) / (y1 - y0)
    return tab[-1][1]


def pine_axis(y):
    """The trunk's middle at height y (Unity x, z): leaning from the root over to PINE_AXIS by PINE_LEAN_AT."""
    t = clamp(y / PINE_LEAN_AT)
    k = 1 - (1 - t) ** 2
    return PINE_AXIS[0] * k, PINE_AXIS[1] * k


def add_frond(bm, ya, R, yt, ang, width, snow_to):
    """One branch (Unity numbers): a drooping blade from inside the trunk out to radius R at height yt, ridged on top,
    its needle edges serrated, snow along the ridge to snow_to of its length. Closed. Returns its tip vertex."""
    L = layer(bm)
    ax, az = pine_axis(ya)
    d = Vector((math.cos(ang), 0, math.sin(ang)))
    side = Vector((-math.sin(ang), 0, math.cos(ang)))
    r0 = table(TRUNK_R, ya) * 0.7
    rings = []
    for i, (s, wf) in enumerate(zip(FROND_S, FROND_W)):
        c = Vector((ax, ya + (yt - ya) * s ** 1.4, az)) + d * (r0 + (R - r0) * s)
        w = width * wf
        we = w if i % 2 == 0 else w * 0.78  # needles: the edge goes in and out
        sn = 0.52 if i % 2 == 0 else 0.6  # the snow's wavy edge
        pts = {"L2": c - side * we + Vector((0, -0.22 * w, 0)),
               "L1": c - side * (w * sn) + Vector((0, 0.08 * w + 0.015, 0)),
               "C": c + Vector((0, 0.16 * w + 0.02, 0)),
               "R1": c + side * (w * sn) + Vector((0, 0.08 * w + 0.015, 0)),
               "R2": c + side * we + Vector((0, -0.22 * w, 0)),
               "B": c + Vector((0, -0.06 * w - 0.02, 0))}
        rings.append({k: bm.verts.new(U2B(*v)) for k, v in pts.items()})
    tip = bm.verts.new(U2B(*(Vector((ax, yt, az)) + d * R)))
    faces = []

    def face(vs, sw):
        f = bm.faces.new(vs)
        f[L] = swi(sw)
        f.smooth = True
        faces.append(f)

    for i in range(len(rings) - 1):
        a, b = rings[i], rings[i + 1]
        smid = (FROND_S[i] + FROND_S[i + 1]) / 2
        top = "SNOW" if 0.08 < smid < snow_to else "PINE"
        face([a["L2"], b["L2"], b["L1"], a["L1"]], "PINE")
        face([a["L1"], b["L1"], b["C"], a["C"]], top)
        face([a["C"], b["C"], b["R1"], a["R1"]], top)
        face([a["R1"], b["R1"], b["R2"], a["R2"]], "PINE")
        face([a["R2"], b["R2"], b["B"], a["B"]], "PINE_DARK")
        face([a["B"], b["B"], b["L2"], a["L2"]], "PINE_DARK")
    a = rings[-1]
    for k1, k2, sw in (("L2", "L1", "PINE"), ("L1", "C", "PINE"), ("C", "R1", "PINE"), ("R1", "R2", "PINE"),
                       ("R2", "B", "PINE_DARK"), ("B", "L2", "PINE_DARK")):
        face([a[k1], tip, a[k2]], sw)
    a = rings[0]
    face([a["L2"], a["L1"], a["C"], a["R1"], a["R2"], a["B"]], "PINE_DARK")
    bm.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(bm, faces=faces)
    return tip


def add_hanging_ball(bm, top_co, r, sw, stretch=1.0, cap_sw="GOLD", segs=6, rings_n=4):
    """A ball hanging from top_co (Blender), its top corner exactly there (so it welds to the branch tip it hangs
    from: one leaf with it). The top fan is the cap (gold), the rest sw. Stretch > 1 = a longer bulb."""
    L = layer(bm)
    top = bm.verts.new(top_co.copy())
    cz = top_co.z - r * stretch
    rings = []
    for i in range(1, rings_n + 1):
        phi = math.pi * i / (rings_n + 1)
        rr = r * math.sin(phi)
        z = cz + r * stretch * math.cos(phi)
        rings.append([bm.verts.new(Vector((top_co.x + rr * math.cos(2 * math.pi * j / segs),
                                           top_co.y + rr * math.sin(2 * math.pi * j / segs), z)))
                      for j in range(segs)])
    bottom = bm.verts.new(Vector((top_co.x, top_co.y, cz - r * stretch)))
    faces = []

    def face(vs, s):
        f = bm.faces.new(vs)
        f[L] = swi(s)
        f.smooth = True
        faces.append(f)

    for j in range(segs):
        face([top, rings[0][j], rings[0][(j + 1) % segs]], cap_sw)
    for i in range(rings_n - 1):
        for j in range(segs):
            face([rings[i][j], rings[i + 1][j], rings[i + 1][(j + 1) % segs], rings[i][(j + 1) % segs]], sw)
    for j in range(segs):
        face([rings[-1][j], bottom, rings[-1][(j + 1) % segs]], sw)
    bm.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(bm, faces=faces)


def add_star(bm, center_u, R, r, thick, yaw_deg, sw="STAR"):
    """A puffy five-point star standing up (Unity numbers), its faces towards yaw (0 = Unity +Z)."""
    L = layer(bm)
    yaw = math.radians(yaw_deg)
    n = Vector((math.sin(yaw), 0, math.cos(yaw)))
    right = Vector((math.cos(yaw), 0, -math.sin(yaw)))
    up = Vector((0, 1, 0))
    c = Vector(center_u)
    outline = []
    for k in range(10):
        a = math.pi / 2 + k * math.pi / 5
        rad = R if k % 2 == 0 else r
        outline.append(bm.verts.new(U2B(*(c + (right * math.cos(a) + up * math.sin(a)) * rad))))
    front = bm.verts.new(U2B(*(c + n * thick / 2)))
    back = bm.verts.new(U2B(*(c - n * thick / 2)))
    faces = []
    for k in range(10):
        for v0, (a, b) in ((front, (k, k + 1)), (back, (k + 1, k))):
            f = bm.faces.new([v0, outline[a % 10], outline[b % 10]])
            f[L] = swi(sw)
            f.smooth = False
            faces.append(f)
    bm.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(bm, faces=faces)


def build_pine_tree():
    coll = collection("Xmas_Pine_Tree")
    rnd = random.Random(42)
    made = {}

    # Trunk, roots and the top's little tip.
    bm = new_bm()
    ys = [-0.2, 0.4, 1.2, 2.0, 2.8, 3.6, 4.4, 5.2, 6.0, 6.6, 7.0, PINE_TOP - 0.3]
    add_tube(bm, [U2B(pine_axis(y)[0], y, pine_axis(y)[1]) for y in ys], [table(TRUNK_R, y) for y in ys], "BARK",
             sides=8)
    for k in range(5):
        a = 2 * math.pi * k / 5 + 0.4
        d = Vector((math.cos(a), 0, math.sin(a)))
        pts = [Vector((0, 0.5, 0)) + d * 0.18, Vector((0, 0.16, 0)) + d * 0.55, Vector((0, -0.08, 0)) + d * 0.95]
        add_tube(bm, [U2B(*p) for p in pts], [0.15, 0.10, 0.05], "BARK", sides=5)
    tx, tz = pine_axis(PINE_TOP)
    tip_pts = [Vector((tx, 6.85, tz)), Vector((tx, 7.2, tz)), Vector((tx, PINE_TOP, tz))]
    add_tube(bm, [U2B(*p) for p in tip_pts], [0.30, 0.17, 0.02], "PINE", sides=8)
    # A dark inner cone between the tiers fills the gaps between the branches (here, so it is never a "leaf").
    tips = [(yt, R) for _, R, yt, _ in PINE_TIERS]
    cys = [3.05, 3.3, 3.8, 4.4, 5.0, 5.6, 6.1, 6.6, 6.95, 7.2]
    add_tube(bm, [U2B(pine_axis(y)[0], y, pine_axis(y)[1]) for y in cys],
             [0.5] + [max(0.1, 0.42 * table(tips, y)) for y in cys[1:]], "PINE_DARK", sides=10, smooth=False)
    made["trunk"] = to_object(bm, "XP_Pine_Trunk", coll, "Pine_Tree", "Pine_Tree_Trunk", zrange=(-0.3, PINE_TOP))
    bm.free()

    # The snow mound round the foot.
    bm = new_bm()
    add_body(bm, Body(U2B(0, -0.25, 0), Vector((1.9, 1.9, 0.45)), lump=0.05, seed=77, flat=0.2), cuts=5, sw="SNOW")
    made["snow"] = to_object(bm, "XP_Pine_Snow", coll, "Pine_Tree", "Pine_Tree_Snow", zrange=(-0.55, 0.22))
    bm.free()

    # The star on top: two crossed, so it shows from every side.
    bm = new_bm()
    sc = (tx, PINE_TOP + 0.33, tz)
    add_star(bm, sc, 0.38, 0.16, 0.12, 0)
    add_star(bm, sc, 0.38, 0.16, 0.12, 90)
    made["star"] = to_object(bm, "XP_Pine_Star", coll, "Pine_Tree", "Pine_Tree_Star", zrange=(sc[1] - 0.5, sc[1] + 0.3))
    bm.free()

    # The branches: where each goes, then the tips that hold the slots' cones (the nearest free tip to each slot).
    fronds = []
    for k, (ya, R, yt, count) in enumerate(PINE_TIERS):
        off = k * 0.37 + rnd.uniform(-0.05, 0.05)
        width = 0.50 * 2 * math.pi * R / count
        for j in range(count):
            ang = off + 2 * math.pi * j / count + rnd.uniform(-0.07, 0.07)
            fronds.append((k, j, ya + rnd.uniform(-0.05, 0.05), R * rnd.uniform(0.93, 1.04), yt + rnd.uniform(-0.06, 0.06),
                           ang, width, rnd.uniform(0.62, 0.84)))

    def tip_of(fr):
        _, _, ya_, R_, yt_, ang_, _, _ = fr
        ax_, az_ = pine_axis(ya_)
        return Vector((ax_ + math.cos(ang_) * R_, yt_, az_ + math.sin(ang_) * R_))

    pairs = sorted(((tip_of(fr) - Vector(at)).length, name, i) for name, at in PINE_SLOTS.items()
                   for i, fr in enumerate(fronds))
    cone_tip, slot_tip = {}, {}
    for dist, name, i in pairs:
        if name in slot_tip or i in cone_tip:
            continue
        slot_tip[name] = (i, dist)
        cone_tip[i] = name

    # Each branch with a light or a bauble hanging from its tip, or (a slot's tip) nothing: its pine cone hangs there.
    bm = new_bm()
    n = 0
    tips = {}
    for i, (k, j, ya_, R_, yt_, ang, width, snow_to) in enumerate(fronds):
        tip = add_frond(bm, ya_, R_, yt_, ang, width, snow_to)
        tips[i] = Vector((-tip.co.x, tip.co.z, -tip.co.y))  # Blender -> Unity
        if i in cone_tip:
            pass
        elif (j + k) % 3 == 0:
            add_hanging_ball(bm, tip.co, 0.10 + 0.07 * (1 - k / 7), BAUBLE_SW[n % len(BAUBLE_SW)])
        else:
            add_hanging_ball(bm, tip.co, 0.06, BULB_SW[n % len(BULB_SW)], stretch=1.35, cap_sw="SILVER", segs=5,
                             rings_n=3)
        n += 1
    with open(PINE_SLOTS_JSON, "w", encoding="utf-8", newline="") as fh:  # LF only
        json.dump({"slots": [{"name": name, "x": round(tips[i].x, 4), "y": round(tips[i].y, 4), "z": round(tips[i].z, 4),
                              "moved": round(dist, 3)} for name, (i, dist) in sorted(slot_tip.items(), key=lambda kv: int(kv[0].split("_")[-1]))]},
                  fh, indent=1)
    print("PINE SLOTS", len(slot_tip), "tips, moved at most %.2f m" % max(d for _, d in slot_tip.values()),
          "(mean %.2f)" % (sum(d for _, d in slot_tip.values()) / len(slot_tip)))
    made["fronds"] = to_object(bm, "XP_Pine_Fronds", coll, "Pine_Tree", "Pine_Tree_Fronds", zrange=(2.2, 7.3))
    bm.free()
    print("PINE", n, "branches")
    return made


def build_pine_cone():
    """Pumpkin_On_Tree (the throwable pumpkin: grown on the tree, dropped by broken furniture) -> a pine cone lying on
    its side, in pumpkin_1's Unity mesh space (centre (0, 0.062, 0.004), size 0.618 x 0.506 x 0.605, bottom -0.19; the
    prefab's low centre of mass keeps it lying this way up, so the snow stays on top). A dark core under 8 rings of
    scales turning into spirals, open towards the tip (+x), snow on the tips of the top ones, the stem at -x, and a twig with a
    holly sprig on top, up to where the pumpkin's stem met the branch (0.316). The growing pumpkin (pumpkin_growing)
    gets the same cone hung 0.321 lower (its Pumpkin_On_Tree_Pos), so the swap doesn't jump. The collider is a convex
    egg round the cone, flat underneath (pumpkin_1_collider)."""
    coll = collection("Xmas_Pine_Cone")
    rnd = random.Random(21)
    Lh, R = 0.30, 0.19  # half length (Unity x), widest radius
    cy, cz = -0.19 + R, 0.004

    def shape(t):
        t = clamp(t)
        return math.sin(math.pi * t) ** (0.45 + 0.4 * t) * (1 - 0.25 * t)

    peak = max(shape(i / 200) for i in range(201))

    def env(t):  # the outer radius at t (0 = stem end, 1 = tip): blunt at the stem, pointed at the tip
        return R * shape(t) / peak

    def on_axis(t):
        return Vector(((t * 2 - 1) * Lh, cy, cz))

    bm = new_bm()
    L = layer(bm)

    def face(vs, sw, smooth=False):
        f = bm.faces.new(vs)
        f[L] = swi(sw)
        f.smooth = smooth
        return f

    # The core and the stem.
    ts = [0.0, 0.05, 0.14, 0.28, 0.44, 0.6, 0.75, 0.87, 0.95, 1.0]
    add_tube(bm, [U2B(*on_axis(t)) for t in ts], [max(0.006, env(t) * 0.55) for t in ts], "BARK", sides=8,
             smooth=False)
    stem = [on_axis(0.02), on_axis(-0.06) + Vector((0, -0.01, 0)), on_axis(-0.12) + Vector((0, -0.025, 0))]
    add_tube(bm, [U2B(*p) for p in stem], [0.032, 0.026, 0.02], "BARK", sides=5, smooth=False)

    # The scales: rings of closed shields (raised along the middle, the blunt end towards the tip), every ring turned
    # a little more, so they run in spirals.
    rows = 8
    N = 0
    for k in range(rows):
        t0 = 0.05 + 0.8 * k / (rows - 1)
        t1 = min(1.0, t0 + 0.14)
        rw = env((t0 + t1) / 2) * 0.85
        count = max(5, round(2 * math.pi * rw / 0.125))
        w = 2 * math.pi * rw / count * 1.12
        thick = 0.16 * w
        for j in range(count):
            th = 2 * math.pi * (j + 0.5 * (k % 2)) / count + 0.35 * k + rnd.uniform(-0.04, 0.04)
            radial = Vector((0, math.cos(th), math.sin(th)))
            tang = Vector((0, -math.sin(th), math.cos(th)))
            root = on_axis(t0) + radial * (env(t0) * 0.6)
            tip = on_axis(t1) + radial * (env(t1) * rnd.uniform(0.97, 1.03))
            d = tip - root
            ln = d.length
            d.normalize()
            n = tang.cross(d).normalized()

            def at(s_, v_):
                return root + d * (s_ * ln) + tang * (v_ * w)

            out = [at(0, -0.22), at(0.6, -0.5), at(1.0, -0.22), at(1.0, 0.22), at(0.6, 0.5), at(0, 0.22)]
            vo = [bm.verts.new(U2B(*p)) for p in out]
            vt = bm.verts.new(U2B(*(at(0.7, 0) + n * thick * 0.7)))
            vk = bm.verts.new(U2B(*(at(0.5, 0) - n * thick * 0.5)))
            faces = []
            for e in range(6):
                a_, b_ = vo[e], vo[(e + 1) % 6]
                sw = "CONE"
                if (e == 2 and radial.y > 0.3) or (e in (1, 3) and radial.y > 0.7):
                    sw = "SNOW"
                faces.append(face([a_, b_, vt], sw))
                faces.append(face([b_, a_, vk], "CONE"))
            bm.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
            bmesh.ops.recalc_face_normals(bm, faces=faces)
            N += 1

    # A twig on top with a holly sprig (two leaves, three berries).
    foot = Vector((0.0, cy + R * 0.97, cz))
    twig = [foot - Vector((0, 0.03, 0)), Vector((0.012, 0.27, cz)), Vector((0.0, 0.316, cz))]
    add_tube(bm, [U2B(*p) for p in twig], [0.014, 0.011, 0.008], "BARK", sides=5, smooth=False)
    edge = [(0.0, 0.0), (0.22, 0.3), (0.36, 0.2), (0.55, 0.36), (0.72, 0.2), (0.86, 0.26), (1.0, 0.0)]
    for yaw, length, lift in ((0.35, 0.15, 0.12), (math.pi + 0.5, 0.14, 0.1)):
        dl = Vector((math.cos(yaw), lift, math.sin(yaw))).normalized()
        side = Vector((-math.sin(yaw), 0, math.cos(yaw)))
        nl = side.cross(dl).normalized()
        if nl.y < 0:
            nl = -nl
        base = foot + Vector((0, 0.012, 0))
        outline = [base + dl * (s_ * length) - side * (v_ * length * 0.42) for s_, v_ in edge[:-1]]
        outline += [base + dl * length]
        outline += [base + dl * (s_ * length) + side * (v_ * length * 0.42) for s_, v_ in reversed(edge[1:-1])]
        vo = [bm.verts.new(U2B(*p)) for p in outline]
        vt = bm.verts.new(U2B(*(base + dl * (0.5 * length) + nl * 0.012)))
        vb = bm.verts.new(U2B(*(base + dl * (0.5 * length) - nl * 0.004)))
        faces = []
        for k in range(len(vo)):
            a, b = vo[k], vo[(k + 1) % len(vo)]
            faces.append(face([a, b, vt], "HOLLY"))
            faces.append(face([b, a, vb], "HOLLY"))
        bm.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
        bmesh.ops.recalc_face_normals(bm, faces=faces)
    for k, off in enumerate((Vector((0.018, 0.022, 0.012)), Vector((-0.016, 0.02, 0.02)), Vector((0.0, 0.03, -0.018)))):
        add_body(bm, Body(U2B(*(foot + off)), Vector((0.021, 0.021, 0.021)), lump=0.0, seed=k + 1), cuts=0, sw="BERRY")

    zs = [v.co.z for v in bm.verts]
    zr = (min(zs), max(zs))
    grow = bm.copy()
    made = {"cone": to_object(bm, "XP_Pine_Cone", coll, "Pine_Cone", "pumpkin_1", zrange=zr)}
    bm.free()
    bmesh.ops.translate(grow, vec=Vector((0, 0, -0.321)), verts=grow.verts[:])
    made["growing"] = to_object(grow, "XP_Pine_Cone_Growing", coll, "Pine_Cone", "pumpkin_growing",
                                location=(0.9, 0, 0), zrange=(zr[0] - 0.321, zr[1] - 0.321))
    grow.free()
    tris = sum(len(p.vertices) - 2 for p in made["cone"].data.polygons)
    bm = new_bm()
    # Flat underneath at the old pumpkin's bottom (-0.19): the prefab's centre of mass is automatic, so a round
    # collider would roll the snow side down; on the flat it rests snow side up.
    add_body(bm, Body(U2B(*on_axis(0.48)), Vector((Lh * 1.03, 0.22, 0.22)), lump=0.0, seed=1, flat=0.9), cuts=2)
    made["collider"] = to_object(bm, "XP_Pine_Cone_Collider", coll, "Pine_Cone", "pumpkin_1_collider",
                                 location=(0, 1.0, 0))
    made["collider"].hide_render = True
    bm.free()
    print("CONE", N, "scales,", tris, "triangles")
    return made


# pumpkin_2_Drop (the plain pumpkin's pieces: the tree pumpkins, the boss, bug pumpkins, kit rooms): name, piece
# position, mesh bounds centre (Unity).
PLAIN_CELLS = [
    ("pumpkin_1_Drop_cell", (0.0588, -0.1166, -0.2030), (0.0034, 0.0510, 0.0084)),
    ("pumpkin_1_Drop_cell.001", (0.0282, -0.1359, 0.0823), (0.0314, 0.0662, 0.0129)),
    ("pumpkin_1_Drop_cell.002", (0.1923, 0.0735, 0.0509), (-0.0107, -0.0366, 0.0028)),
    ("pumpkin_1_Drop_cell.003", (-0.0349, 0.1650, 0.0150), (-0.0269, 0.0009, -0.0008)),
    ("pumpkin_1_Drop_cell.004", (-0.2034, -0.0446, 0.0000), (-0.0104, 0.0181, 0.0149)),
    ("pumpkin_1_Drop_cell.005", (0.1304, 0.0041, -0.1963), (-0.0360, 0.0003, 0.0241)),
    ("pumpkin_1_Drop_cell.006", (-0.0851, -0.0945, -0.1792), (0.0093, 0.0501, 0.0152)),
]

# ------------------------------------------------------------------------------------------------ snow boulder
# The pine's crown lump: Pumpkin_Tree's green Stone_Pumpkin rides up in the crown and bursts 11 s after the tree
# grows. Its pieces are Stone_Pumpkin_Gate.000_Drop (the rooftop's old stone gate pumpkins break into them too).
BOULDER_CELLS = [  # name, piece position (Unity, the drop prefab's space before its 2.492 root scale), mesh centre
    ("Stone_Pumpkin_2_cell", (0.1684, -0.1306, 0.4020), (-0.0519, 0.0121, -0.0494)),
    ("Stone_Pumpkin_2_cell.001", (-0.2015, -0.0349, -0.2527), (-0.0199, -0.0505, 0.1250)),
    ("Stone_Pumpkin_2_cell.002", (0.1038, -0.2403, -0.2656), (-0.0006, 0.1044, 0.1281)),
    ("Stone_Pumpkin_2_cell.003", (-0.0314, 0.2872, 0.0702), (0.0157, -0.0617, -0.0074)),
    ("Stone_Pumpkin_2_cell.004", (0.3145, -0.0163, -0.2082), (-0.0116, -0.0513, 0.0863)),
    ("Stone_Pumpkin_2_cell.005", (-0.1698, -0.2643, 0.2437), (0.0384, 0.1090, -0.0192)),
    ("Stone_Pumpkin_2_cell.006", (0.2564, 0.1449, 0.2886), (-0.0437, -0.1082, -0.0504)),
]


def build_boulder():
    coll = collection("Xmas_Snow_Boulder")
    # Stone_Pumpkin.fbx in Unity mesh space (y up): the body spans y -1.19..about 1.0 (its stem above), x/z radius
    # about 1.31; the SphereCollider is centre (-0.19, -0.18, 0.01), radius 1.22 (kept). A lumpy packed-snow ball.
    body = Body(U2B(-0.186, -0.07, 0.009), Vector((1.24, 1.27, 1.17)), lump=0.05, seed=31)
    bm = new_bm()
    add_body(bm, body, cuts=6)
    boulder = to_object(bm, "XS_Snow_Boulder", coll, "Snow_Boulder", "Stone_Pumpkin", zrange=(body.zmin, body.zmax))
    bm.free()
    # The pieces fill the old pieces' box: centre (0.0037, 0.0344, 0.0730), size (1.052, 1.003, 1.033).
    cb = Body(U2B(0.0037, 0.0344, 0.0730), Vector((0.51, 0.50, 0.487)), lump=0.04, seed=33)
    chunks = build_chunks("Boulder", BOULDER_CELLS, cb, lambda b, bd: None, "Snow_Boulder_Chunks", coll,
                          Vector((3.2, 0, 0)))
    return dict(boulder=boulder, boulder_chunks=chunks)


def plain_snowball_body():
    """The plain snowball's Body (as build_snowballs makes it) without building the snowballs."""
    m1 = measure("Bedroom_Stuffs/pumpkin_1.fbx")
    zb, zt = float(m1["lo"][2]), m1["body_top"] + 0.07
    fb, ft = 0.88, 0.9
    rz = (zt - zb) / ((fb + (1 - fb) * 0.25) + (ft + (1 - ft) * 0.35))
    c1 = Vector((float(m1["c"][0]), float(m1["c"][1]), zb + rz * (fb + (1 - fb) * 0.25)))
    return Body(c1, Vector((float(m1["size"][0]) / 2 * 0.94, float(m1["size"][1]) / 2 * 0.94, rz)),
                lump=0.012, seed=9, flat=fb, flat_top=ft)


def export_all():
    os.makedirs(MODELS_OUT, exist_ok=True)
    groups = {}
    for o in bpy.data.objects:
        f = o.get("export_file")
        if f and o.type == "MESH":
            groups.setdefault(f, []).append(o)
    only = [f for f in (arg("--export") or "").split(",") if f]
    for f, objs in sorted(groups.items()):
        if only and f not in only:
            continue
        if f in RETIRED_FILES:
            print("SKIPPED", f, "(not used any more)")
            continue
        export_file(f, objs)


# FBX files the game no longer uses: never exported again (user 2026-12-08: "use the old pumpkin_tree. The new tree is
# not needed, remove it" -> at Christmas the rooftop keeps the old Pumpkin_Tree; the pine cones stay).
RETIRED_FILES = {"Pine_Tree"}


def export_file(fname, objs):
    view = bpy.context.view_layer
    # A head with hand-placed face pieces goes out as one mesh: a joined copy stands in for it.
    joined = []
    for i, o in enumerate(objs):
        if any(c.type == "MESH" for c in o.children):
            t = bpy.data.objects.new(o.name + "_joined", joined_mesh(o, o.name + "_joined"))
            t["export_name"] = o["export_name"]
            t.matrix_world = o.matrix_world.copy()
            bpy.context.scene.collection.objects.link(t)
            objs[i] = t
            joined.append(t)
    renamed = {}
    # Free the export names (other objects may hold them), then name each object and mesh after the Halloween mesh.
    for o in objs:
        want = o["export_name"]
        clash = bpy.data.objects.get(want)
        if clash is not None and clash not in objs:
            renamed[clash] = clash.name
            clash.name = clash.name + "_tmp_export"
    old = {}
    for o in objs:
        old[o] = (o.name, o.data.name, o.location.copy())
        o.name = o["export_name"] + "__x"
    for o in objs:
        o.name = o["export_name"]
        o.data.name = o["export_name"]
    # A collection hidden with the outliner's eye (saved in the file) can't have its objects selected, and the FBX
    # export would come out empty: open the eye while exporting, then put it back.
    shut = []
    def open_eyes(lc):
        if lc.hide_viewport and any(o.name in lc.collection.all_objects for o in objs):
            shut.append(lc)
            lc.hide_viewport = False
        for c in lc.children:
            open_eyes(c)
    open_eyes(view.layer_collection)
    for o in bpy.data.objects:
        o.select_set(False)
    for o in objs:
        o.hide_set(False)
        o.hide_viewport = False
        o.location = (0, 0, 0)  # mesh data is relative to the object's origin; the FBX keeps no offset
        o.select_set(True)
        view.objects.active = o
    path = f"{MODELS_OUT}/{fname}.fbx"
    left_out = [o.name for o in objs if not o.select_get()]
    if left_out:
        raise RuntimeError(f"{fname}.fbx: can't select {left_out} (hidden?), not exporting an incomplete file")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z",
                             axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False, use_custom_props=False, path_mode="STRIP")
    for o in objs:
        n, dn, loc = old[o]
        o.name = n
        o.data.name = dn
        o.location = loc
        o.select_set(False)
    for o, n in renamed.items():
        o.name = n
    for lc in shut:
        lc.hide_viewport = True
    print("EXPORTED", path, [o["export_name"] for o in objs])
    for t in joined:
        me = t.data
        bpy.data.objects.remove(t)
        bpy.data.meshes.remove(me)
    view.update()


def setup_render():
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading
    sh.light = "STUDIO"
    sh.color_type = "TEXTURE"
    sh.show_cavity = False
    sh.show_shadows = True
    try:
        scene.view_settings.view_transform = "Standard"
    except TypeError:
        pass
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.color = (0.035, 0.045, 0.075)
    scene.render.resolution_x = 900
    scene.render.resolution_y = 600
    cam = bpy.data.objects.get("_claude_cam")
    if cam is None:
        cam = bpy.data.objects.new("_claude_cam", bpy.data.cameras.new("_claude_cam"))
        scene.collection.objects.link(cam)
    cam.data.type = "ORTHO"
    scene.camera = cam
    return cam


def render(objs, path, view=(0.55, -1.0, 0.35), margin=1.2, res=(900, 600)):
    scene = bpy.context.scene
    cam = setup_render()
    scene.render.resolution_x, scene.render.resolution_y = res
    bpy.context.view_layer.update()  # matrix_world is stale after export_file moved and restored the objects
    objs = list(objs) + [c for o in objs for c in o.children_recursive if c.type == "MESH" and c not in objs]
    shown = set(objs)
    hidden = []
    for o in scene.objects:
        if o.type == "MESH" and o not in shown and not o.hide_render:
            o.hide_render = True
            hidden.append(o)
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    c = (lo + hi) / 2
    d = Vector(view).normalized()
    cam.location = c + d * 20
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    cam.data.clip_end = 100
    size = (hi - lo).length
    cam.data.ortho_scale = size * margin
    scene.render.filepath = path
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.render.render(write_still=True)
    for o in hidden:
        o.hide_render = False
    print("RENDER", path)


# ------------------------------------------------------------------------------------------------ decor (step 6)
# Christmas decor for the kit rooms and the rooftop, all in Unity numbers (metres, y up). Wall pieces (wreath, garland,
# light string, stockings) have their origin on the wall, their front towards +Z (into the room); floor pieces (gifts,
# small tree, candy cane) stand on y = 0 round their origin. One FBX: Xmas_Decor (a mesh per piece).
BM_U = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))  # a Unity direction -> Blender (as U2B)
DECOR_FBX = "Xmas_Decor"
DECOR_SHOW = Vector((-14.0, 0.0, 0.0))  # where the pieces stand in the .blend (the export puts each at the origin)


def urot(yaw=0.0, pitch=0.0, roll=0.0):
    """A box frame in Unity numbers (degrees round up, right and forward), as the Blender matrix add_box takes."""
    y, p, r = (math.radians(a) for a in (yaw, pitch, roll))
    Ry = Matrix(((math.cos(y), 0, math.sin(y)), (0, 1, 0), (-math.sin(y), 0, math.cos(y))))
    Rx = Matrix(((1, 0, 0), (0, math.cos(p), -math.sin(p)), (0, math.sin(p), math.cos(p))))
    Rz = Matrix(((math.cos(r), -math.sin(r), 0), (math.sin(r), math.cos(r), 0), (0, 0, 1)))
    return BM_U @ (Ry @ Rx @ Rz)


def ubox(bm, c, size, sw, yaw=0.0, pitch=0.0, roll=0.0, rnd=None, jitter=0.0):
    add_box(bm, U2B(*c), urot(yaw, pitch, roll), size, sw, rnd=rnd, jitter=jitter)


def uball(bm, c, r, sw, squash=1.0, seed=1):
    """A small ball (24 quads) at a Unity point; squash flattens it (Unity y)."""
    add_body(bm, Body(U2B(*c), Vector((r, r, r * squash)), lump=0.0, seed=seed), cuts=1, sw=sw)


def ubulb(bm, top, r, sw, cap="GOLD", stretch=1.4, segs=6):
    add_hanging_ball(bm, U2B(*top), r, sw, stretch=stretch, cap_sw=cap, segs=segs, rings_n=3)


def bow(bm, c, s, sw="RED", yaw=0.0):
    """A ribbon bow (Unity point c, width s) facing +Z turned by yaw: two loops, a knot and two tails."""
    cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))

    def at(dx, dy, dz):
        return (c[0] + dx * cy + dz * sy, c[1] + dy, c[2] - dx * sy + dz * cy)

    for side in (-1, 1):
        ubox(bm, at(side * s * 0.27, s * 0.06, 0.0), (s * 0.42, s * 0.26, s * 0.12), sw, yaw=yaw, roll=side * 28)
        ubox(bm, at(side * s * 0.12, -s * 0.30, -s * 0.02), (s * 0.13, s * 0.48, s * 0.05), sw, yaw=yaw, roll=side * 18)
    ubox(bm, at(0.0, s * 0.02, s * 0.02), (s * 0.16, s * 0.16, s * 0.15), sw, yaw=yaw)


def tuft(bm, rnd, c, along_deg, sw):
    """A little bunch of needles: a jittered flat box along a direction (degrees in the wall plane)."""
    ubox(bm, c, (0.11, 0.045, 0.032), sw, yaw=rnd.uniform(-25, 25), pitch=rnd.uniform(-35, 35),
         roll=along_deg + rnd.uniform(-35, 35), rnd=rnd, jitter=0.15)


def cane_path(H, rr, ext, below=0.05, step=0.01):
    """A candy cane's centre line in Unity numbers: up the shaft from below the floor, over the hook (a half circle
    round (rr, H)) and a short drop at the tip."""
    pts = []
    n = max(2, int(math.ceil((H + below) / step)))
    for i in range(n):
        pts.append(Vector((0.0, -below + (H + below) * i / n, 0.0)))
    m = max(8, int(math.ceil(math.pi * rr / step)))
    for i in range(m):
        th = math.pi - math.pi * i / m
        pts.append(Vector((rr + rr * math.cos(th), H + rr * math.sin(th), 0.0)))
    k = max(2, int(math.ceil(ext / step)))
    for i in range(k + 1):
        pts.append(Vector((2 * rr, H - ext * i / k, 0.0)))
    return pts


def add_candy_cane_tube(bm, rnd, pts, r, band=0.15, tilt=30.0, sw_a="RED", sw_b="WHITE", sides=16, rows=3,
                        tip_band=None, dots=2):
    """A candy cane (user, 2026-12-08 picture): a thick tube through Unity points with wide tilted rings of sw_a and
    sw_b, band metres long, their edges tilted by tilt degrees. The mesh rows follow the ring edges (w = s / band +
    A cos(angle), a band per whole w), so every edge is a clean slanted line. The foot is closed flat (it stands in
    the snow), the tip is a round dome. tip_band: shift the rings so the tip sits mid-band in that colour. dots: pairs
    of little white sugar sparkles per sw_a band."""
    import bisect
    tmp = new_bm()
    L = layer(tmp)
    dist = [0.0]
    for i in range(1, len(pts)):
        dist.append(dist[-1] + (pts[i] - pts[i - 1]).length)
    Ls = dist[-1]
    dirs, aas, prev = [], [], None
    for i in range(len(pts)):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if prev is None:
            a = Vector((0, 0, 1)).cross(d)
            if a.length < 1e-4:
                a = Vector((1, 0, 0)).cross(d)
        else:
            a = prev - d * prev.dot(d)  # carried along the bend, so the rings don't twist
        a.normalize()
        prev = a
        dirs.append(d)
        aas.append(a)

    def frame(s):
        s = min(max(s, 0.0), Ls)
        i = min(max(bisect.bisect_right(dist, s) - 1, 0), len(pts) - 2)
        t = (s - dist[i]) / max(1e-9, dist[i + 1] - dist[i])
        d = dirs[i].lerp(dirs[i + 1], t).normalized()
        a = aas[i].lerp(aas[i + 1], t)
        a = (a - d * a.dot(d)).normalized()
        return pts[i].lerp(pts[i + 1], t), d, a, d.cross(a).normalized()

    def surface(s, u, rad=r):
        p, d, a, b = frame(s)
        ang = 2 * math.pi * u
        nrm = a * math.cos(ang) + b * math.sin(ang)
        return p + nrm * rad, nrm, d

    A = math.tan(math.radians(tilt)) * r / band
    phase = 0.0
    if tip_band is not None:  # the tip mid-band in that colour (an even band is sw_a)
        want = 0 if tip_band == sw_a else 1
        w_tip = Ls / band
        n = math.floor(w_tip)
        if n % 2 != want:
            n -= 1
        phase = n + 0.5 - w_tip

    def s_of(w, u):
        return (w - phase - A * math.cos(2 * math.pi * u)) * band

    def colour(w):
        return sw_a if int(math.floor(w)) % 2 == 0 else sw_b

    verts = {}

    def vert(j, k):
        k %= sides
        s = s_of(j / rows, k / sides)
        if s <= 0.0:
            key, s = ("foot", k), 0.0
        elif s >= Ls:
            key, s = ("tip", k), Ls
        else:
            key = (j, k)
        v = verts.get(key)
        if v is None:
            co, _, _ = surface(s, k / sides)
            v = verts[key] = tmp.verts.new(U2B(*co))
        return v

    j0 = int(math.floor((phase - A) * rows)) - 1
    j1 = int(math.ceil((Ls / band + phase + A) * rows)) + 1
    for j in range(j0, j1):
        for k in range(sides):
            quad = [vert(j, k), vert(j, k + 1), vert(j + 1, k + 1), vert(j + 1, k)]
            vs = []
            for v in quad:
                if v not in vs:
                    vs.append(v)
            if len(vs) < 3:
                continue
            try:
                f = tmp.faces.new(vs)
            except ValueError:
                continue
            f[L] = swi(colour((j + 0.5) / rows))
            f.smooth = True
    # The foot: closed flat (in the snow).
    f = tmp.faces.new([verts[("foot", k)] for k in range(sides)][::-1])
    f[L] = swi(sw_b)
    f.smooth = False
    # The tip: a round dome.
    p, d, a, b = frame(Ls)
    ring = [verts[("tip", k)] for k in range(sides)]
    for th in (35.0, 65.0):
        t = math.radians(th)
        nxt = []
        for k in range(sides):
            ang = 2 * math.pi * k / sides
            nxt.append(tmp.verts.new(U2B(*(p + d * r * math.sin(t) + (a * math.cos(ang) + b * math.sin(ang)) * r * math.cos(t)))))
        for k in range(sides):
            f = tmp.faces.new((ring[k], ring[(k + 1) % sides], nxt[(k + 1) % sides], nxt[k]))
            f[L] = swi(colour(Ls / band + phase + A * math.cos(2 * math.pi * (k + 0.5) / sides)))
            f.smooth = True
        ring = nxt
    apex = tmp.verts.new(U2B(*(p + d * r)))
    for k in range(sides):
        f = tmp.faces.new((ring[k], ring[(k + 1) % sides], apex))
        f[L] = swi(colour(Ls / band + phase))
        f.smooth = True
    # Sugar sparkles: pairs of little white dots on the sw_a bands, round the tube.
    if dots:
        rd, up, down = 0.13 * r, 0.035 * r, 0.12 * r
        for n in range(int(math.floor(phase - A)) - 1, int(math.ceil(Ls / band + phase + A)) + 1):
            if colour(n + 0.5) != sw_a:
                continue
            for i in range(dots):
                u = (i + rnd.uniform(0.15, 0.85)) / dots
                for ds, du in ((-0.065, -0.02), (0.065, 0.02)):
                    uu = u + du
                    s = s_of(n + 0.5 + ds, uu)
                    if s < 0.12 or s > Ls - 1.2 * r:
                        continue
                    c, nrm, dd = surface(s, uu)
                    t2 = nrm.cross(dd).normalized()
                    top, bot = [], []
                    for q in range(6):
                        ang = 2 * math.pi * q / 6
                        off = (dd * math.cos(ang) + t2 * math.sin(ang)) * rd
                        top.append(tmp.verts.new(U2B(*(c + nrm * up + off))))
                        bot.append(tmp.verts.new(U2B(*(c - nrm * down + off))))
                    faces = [tmp.faces.new(top), tmp.faces.new(bot[::-1])]
                    for q in range(6):
                        faces.append(tmp.faces.new((top[q], bot[q], bot[(q + 1) % 6], top[(q + 1) % 6])))
                    for f in faces:
                        f[L] = swi("WHITE")
                        f.smooth = False
    tmp.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(tmp, faces=tmp.faces[:])
    merge_into(bm, tmp)
    tmp.free()


def cone_tier(bm, y0, y1, R, rnd, n=12, sw="PINE", sw_under="PINE_DARK"):
    """One tier of a little pine: a cone with a jagged rim (branch tips and gaps) and a dark underside."""
    L = layer(bm)
    apex = bm.verts.new(U2B(0, y1, 0))
    under = bm.verts.new(U2B(0, y0 + (y1 - y0) * 0.22, 0))
    ring = []
    for k in range(n):
        a = 2 * math.pi * k / n + rnd.uniform(-0.05, 0.05)
        rr = R * (1.0 if k % 2 == 0 else 0.78)
        ring.append(bm.verts.new(U2B(rr * math.sin(a), y0 - (0.045 if k % 2 == 0 else 0.0), rr * math.cos(a))))
    faces = []
    for k in range(n):
        for vs, s in (((apex, ring[k], ring[(k + 1) % n]), sw), ((under, ring[(k + 1) % n], ring[k]), sw_under)):
            f = bm.faces.new(vs)
            f[L] = swi(s)
            f.smooth = False
            faces.append(f)
    bm.normal_update()  # recalc reads the stored face normals: stale ones flip pieces inside out
    bmesh.ops.recalc_face_normals(bm, faces=faces)


def decor_wreath(bm, rnd):
    R, r, z0 = 0.25, 0.075, 0.085
    add_torus(bm, U2B(0, 0, z0), R, r, "PINE", segs=16, sides=6, axis=Vector((0, -1, 0)))
    for k in range(28):
        a = 2 * math.pi * k / 28 + rnd.uniform(-0.08, 0.08)
        phi = math.radians(rnd.uniform(-40, 140))  # round the ring's tube: 0 = outward, 90 = the front
        rad = R + r * 0.85 * math.cos(phi)
        tuft(bm, rnd, (rad * math.cos(a), rad * math.sin(a), z0 + r * 0.85 * math.sin(phi)), math.degrees(a) + 90,
             ("PINE_DARK", "HOLLY", "PINE")[k % 3])
    for k in range(8):  # holly berries in threes
        a = 2 * math.pi * (k + 0.3) / 8
        for j in range(3):
            rad = R + rnd.uniform(-0.03, 0.03)
            c = (rad * math.cos(a) + rnd.uniform(-0.02, 0.02), rad * math.sin(a) + rnd.uniform(-0.02, 0.02), z0 + r * 0.9)
            ubox(bm, c, (0.032, 0.032, 0.032), "BERRY", yaw=rnd.uniform(0, 90), roll=rnd.uniform(0, 90), rnd=rnd,
                 jitter=0.2)
    for a_deg, sw in ((35, "GOLD"), (145, "RED"), (215, "SILVER"), (325, "GOLD")):
        a = math.radians(a_deg)
        uball(bm, (R * math.cos(a), R * math.sin(a), z0 + r * 0.8), 0.036, sw)
    bow(bm, (0.0, -R - 0.03, z0 + r + 0.01), 0.24, "RED")


def rope(x0, x1, sag, n, z):
    """Points of a hanging rope from x0 to x1 (both at y = 0), sagging by sag in the middle."""
    pts = []
    for i in range(n):
        t = i / (n - 1)
        u = 2 * t - 1
        pts.append((x0 + (x1 - x0) * t, -sag * (1 - u * u), z))
    return pts


def decor_garland(bm, rnd, length=2.9, sag=0.32):
    h, z = length / 2, 0.075
    pts = rope(-h, h, sag, 25, z)
    add_tube(bm, [U2B(*p) for p in pts], [0.05] * len(pts), "PINE", sides=6)
    for side in (-1, 1):  # the ends drape down a little
        tail = [(side * h, 0.0, z), (side * (h + 0.04), -0.13, z), (side * (h + 0.03), -0.30, z)]
        add_tube(bm, [U2B(*p) for p in tail], [0.05, 0.045, 0.03], "PINE", sides=6)
    for i in range(50):
        t = rnd.random()
        x = -h + length * t
        u = 2 * t - 1
        slope = math.degrees(math.atan(sag * 4 * u / length))
        ang = rnd.uniform(0, 2 * math.pi)
        c = (x, -sag * (1 - u * u) + 0.045 * math.cos(ang), z + 0.045 * abs(math.sin(ang)))
        tuft(bm, rnd, c, slope, ("PINE_DARK", "HOLLY", "PINE")[i % 3])
    for i in range(9):  # light bulbs under the rope
        t = (i + 0.5) / 9
        u = 2 * t - 1
        ubulb(bm, (-h + length * t, -sag * (1 - u * u) - 0.045, z + 0.025), 0.025, BULB_SW[i % 4])
    for t, sw in ((0.25, "RED"), (0.5, "GOLD"), (0.75, "SILVER")):  # three baubles
        u = 2 * t - 1
        ubulb(bm, (-h + length * t + 0.06, -sag * (1 - u * u) - 0.04, z + 0.05), 0.045, sw, stretch=1.0)
    for side in (-1, 1):
        bow(bm, (side * h, 0.03, z + 0.06), 0.22, "RED")


def decor_lights(bm, rnd, length=3.0, scallops=3, sag=0.10):
    """A string of bulbs: a thin black wire in scallops (about a metre each) and a bulb every 20 cm. One per kit wall
    piece: 3 m, 1.5 m and 0.75 m strings."""
    h, z, per = length / 2, 0.03, 8
    pts = []
    for s in range(scallops):
        x0 = -h + length * s / scallops
        x1 = -h + length * (s + 1) / scallops
        for i in range(per + (1 if s == scallops - 1 else 0)):
            t = i / per
            u = 2 * t - 1
            pts.append((x0 + (x1 - x0) * t, -sag * (1 - u * u), z))
    add_tube(bm, [U2B(*p) for p in pts], [0.008] * len(pts), "BLACK", sides=4, smooth=False)
    nb = max(2, int(round(length / 0.2)))
    for i in range(nb):
        x = -h + length * (i + 0.5) / nb
        s = min(int((x + h) / (length / scallops)), scallops - 1)
        u = 2 * ((x + h) / (length / scallops) - s) - 1
        ubulb(bm, (x, -sag * (1 - u * u) - 0.004, z), 0.021, BULB_SW[i % 4], cap="BLACK", stretch=1.5, segs=5)


def decor_stockings(bm, rnd):
    ubox(bm, (0, 0, 0.03), (1.15, 0.07, 0.06), "WOOD")  # the peg rail
    path = [(0, -0.10), (0, -0.22), (0, -0.34), (0.015, -0.43), (0.07, -0.49), (0.15, -0.51), (0.205, -0.50)]
    rad = [0.072, 0.072, 0.070, 0.066, 0.062, 0.056, 0.044]
    for x, sw in ((-0.38, "RED"), (0.0, "GREEN"), (0.38, "RED")):
        ubox(bm, (x, 0.0, 0.075), (0.03, 0.03, 0.05), "GOLD")  # the peg
        sock = new_bm()
        add_tube(sock, [U2B(x + px, py, 0.095) for px, py in path], rad, sw, sides=8)
        add_tube(sock, [U2B(x, -0.015, 0.095), U2B(x, -0.13, 0.095)], [0.085, 0.085], "WHITE", sides=8)  # the cuff
        Ls = layer(sock)
        for f in sock.faces:  # a white toe
            cu = f.calc_center_median()
            if -cu.x > x + 0.13 and f[Ls] == swi(sw):
                f[Ls] = swi("WHITE")
        yc = U2B(0, 0, 0.095).y
        for v in sock.verts:  # flat, like a real stocking
            v.co.y = yc + (v.co.y - yc) * 0.55
        merge_into(bm, sock)
        sock.free()


GIFTS = [  # centre (Unity, sitting on the floor), size (w, h, d), yaw, paper, ribbon
    ((-0.18, 0.15, 0.00), (0.40, 0.30, 0.34), 8, "RED", "GOLD"),
    ((0.24, 0.11, 0.06), (0.30, 0.22, 0.30), -15, "GREEN", "RED"),
    ((-0.12, 0.38, 0.01), (0.24, 0.16, 0.22), 30, "BLUE", "SILVER"),
    ((-0.02, 0.09, 0.32), (0.22, 0.18, 0.22), 40, "GOLD", "RED"),
    ((0.30, 0.07, -0.24), (0.18, 0.14, 0.18), 5, "WHITE", "GREEN"),
]


def decor_gifts(bm, rnd):
    for c, (w, h, d), yaw, paper, rib in GIFTS:
        ubox(bm, c, (w, h, d), paper, yaw=yaw)
        ubox(bm, c, (w + 0.012, h + 0.012, 0.045), rib, yaw=yaw)
        ubox(bm, c, (0.045, h + 0.012, d + 0.012), rib, yaw=yaw)
        bow(bm, (c[0], c[1] + h / 2 + 0.035, c[2]), 0.12, rib, yaw=yaw)


SMALL_TREE_TIERS = [(0.42, 1.00, 0.56), (0.78, 1.27, 0.45), (1.08, 1.50, 0.34), (1.33, 1.72, 0.22)]


def small_tree_radius(y):
    best = 0.0
    for y0, y1, R in SMALL_TREE_TIERS:
        if y0 <= y <= y1:
            best = max(best, R * 0.9 * (y1 - y) / (y1 - y0))
    return best


def decor_small_tree(bm, rnd):
    add_tube(bm, [U2B(0, 0, 0), U2B(0, 0.26, 0)], [0.17, 0.21], "RED", sides=8, smooth=False)  # the pot
    add_torus(bm, U2B(0, 0.26, 0), 0.205, 0.022, "GOLD", segs=12, sides=4, axis=Vector((0, 0, 1)))
    add_tube(bm, [U2B(0, 0.2, 0), U2B(0, 0.6, 0)], [0.05, 0.045], "BARK", sides=6)
    for i, (y0, y1, R) in enumerate(SMALL_TREE_TIERS):
        cone_tier(bm, y0, y1, R, rnd)
        for k in range(5 - i // 2):  # baubles hanging under the branch tips
            a = 2 * math.pi * (k + 0.37 * i) / (5 - i // 2)
            rr = R * 0.86
            ubulb(bm, (rr * math.sin(a), y0 + 0.02, rr * math.cos(a)), 0.042 - 0.004 * i,
                  BAUBLE_SW[(k + i) % len(BAUBLE_SW)], stretch=1.0)
    for i in range(26):  # a spiral of lights
        t = i / 25
        y = 0.5 + 1.15 * t
        a = t * 3.3 * 2 * math.pi
        rr = small_tree_radius(y) + 0.012
        ubox(bm, (rr * math.sin(a), y, rr * math.cos(a)), (0.03, 0.04, 0.03), BULB_SW[i % 4], yaw=math.degrees(a))
    for yaw in (0, 90):
        add_star(bm, (0, 1.82, 0), 0.12, 0.05, 0.045, yaw, "STAR")


def decor_candy_cane(bm, rnd, H=0.92, rr=0.145, r=0.068, ext=0.13):
    """User, 2026-12-08 (a picture): a thick cane (about a ninth of its height across) with wide tilted red and white
    rings, white sugar dots in pairs on the red, a round white tip; in a little snow."""
    add_candy_cane_tube(bm, rnd, cane_path(H, rr, ext), r, band=0.15, tilt=30.0, tip_band="WHITE")
    uball(bm, (0, 0.0, 0), 0.13, "SNOW", squash=0.45)  # a little snow round its foot


# Decor whose colours stay bright from top to bottom (the palette's lower, darker end not used): name -> the share of
# the swatch's dark-to-light strip used (from the top).
DECOR_BRIGHT = {"Xmas_Candy_Cane": 0.3}


def decor_zrange(name, bm):
    share = DECOR_BRIGHT.get(name)
    if share is None:
        return None
    zs = [v.co.z for v in bm.verts]
    z0, z1 = min(zs), max(zs)
    return (z1 - (z1 - z0) / share, z1)


DECOR = [  # name, builder, render view
    ("Xmas_Wreath", decor_wreath, (0.3, -1.0, 0.2)),
    ("Xmas_Garland", decor_garland, (0.25, -1.0, 0.15)),
    ("Xmas_Lights", decor_lights, (0.2, -1.0, 0.1)),
    ("Xmas_Stockings", decor_stockings, (0.35, -1.0, 0.2)),
    ("Xmas_Gifts", decor_gifts, (0.6, -1.0, 0.6)),
    ("Xmas_Small_Tree", decor_small_tree, (0.4, -1.0, 0.3)),
    ("Xmas_Candy_Cane", decor_candy_cane, (0.2, -1.0, 0.2)),
    # shorter strings for the kit rooms' 1.5 m and 0.75 m wall pieces (last, so the others keep their seeds)
    ("Xmas_Lights_1p5", lambda bm, rnd: decor_lights(bm, rnd, length=1.5, scallops=2, sag=0.08), (0.2, -1.0, 0.1)),
    ("Xmas_Lights_0p75", lambda bm, rnd: decor_lights(bm, rnd, length=0.75, scallops=1, sag=0.08), (0.2, -1.0, 0.1)),
]


def build_decor():
    coll = collection("Xmas_Decor")
    made = {}
    for i, (name, fn, _) in enumerate(DECOR):
        bm = new_bm()
        fn(bm, random.Random(100 + i))
        loc = DECOR_SHOW + Vector((-2.2 * i, 0, 0))
        zr = decor_zrange(name, bm)
        ob = to_object(bm, name, coll, export_file=DECOR_FBX, export_name=name, location=loc,
                       zrange=(zr[0] + loc.z, zr[1] + loc.z) if zr else None)
        bm.free()
        made[name] = ob
        print(f"DECOR {name}: {len(ob.data.polygons)} faces")
    return made


# ------------------------------------------------------------------------------------------------ main
def main():
    if os.path.exists(BLEND):
        bpy.ops.wm.open_mainfile(filepath=BLEND)
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    if "palette" in PARTS or not os.path.exists(PALETTE_PNG):
        make_palette()
    made = {}
    if "snowballs" in PARTS or "chunks" in PARTS:
        made["snowballs"] = build_snowballs()
    if "extras" in PARTS:
        made["extras"] = build_extras()
    if "hats" in PARTS:
        made["hats"] = build_runner_hats()
    if "boss" in PARTS:
        made["boss"] = build_snowman_boss()
    if "pine" in PARTS:
        made["pine"] = build_pine_tree()
    if "cone" in PARTS:
        made["cone"] = build_pine_cone()
    if "boulder" in PARTS:
        made["boulder"] = build_boulder()
        made["boulder_chunks"] = made["boulder"]["boulder_chunks"]
    if "decor" in PARTS:
        made["decor"] = build_decor()
    if "plainchunks" in PARTS:
        coll = collection("Xmas_Snow_Chunks_Plain")
        body = SNOWBALLS.get("plain") or plain_snowball_body()
        made["chunks_plain"] = build_chunks("Plain", PLAIN_CELLS, body, lambda b, bd: None, "Snow_Chunks_Plain", coll,
                                            Vector((1.6, 1.6, 0)))
    if "chunks" in PARTS:
        coll = collection("Xmas_Snow_Chunks")
        made["chunks_evil"] = build_chunks("Evil", EVIL_CELLS, SNOWBALLS["evil"], pieces_into("XS_Snowball_Evil"), "Snow_Chunks_Evil", coll,
                                           Vector((0, 1.6, 0)))
        made["chunks_face"] = build_chunks("Face", FACE_CELLS, SNOWBALLS["face"], face_friendly, "Snow_Chunks_Face",
                                           coll, Vector((0.8, 1.6, 0)))
    # Saved first, so the exports' renames never stay in the file.
    try:
        bpy.data.orphans_purge(do_local_ids=True, do_linked_ids=True, do_recursive=True)
    except Exception as e:
        print("purge", e)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    try:
        bpy.ops.file.make_paths_relative()
    except Exception as e:
        print("paths", e)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print("SAVED", BLEND)
    if EXPORT:
        export_all()
    if RENDER:
        if "snowballs" in made:
            objs = list(made["snowballs"].objects)
            render(objs, PICS + "/snowballs_all.png", view=(0.35, -1.0, 0.45))
            for o in objs:
                render([o], PICS + f"/{o.name}.png", view=(0.45, -1.0, 0.25), margin=1.0, res=(600, 600))
        if "extras" in made:
            ex = made["extras"]
            render(ex["z"], PICS + "/extras_pumpkin_z.png", view=(0.35, -1.0, 0.35), res=(1200, 500))
            for key in ("bowl", "butt", "hat", "sack", "music"):
                render([ex[key]], PICS + f"/{ex[key].name}.png", view=(0.45, -1.0, 0.25), margin=1.0, res=(600, 600))
            back = ex["butt"]
            render([back], PICS + "/XS_Snow_Butt_back.png", view=(-0.3, 1.0, 0.1), margin=1.0, res=(600, 600))
        if "hats" in made:
            h = made["hats"]
            for key in ("santa", "elf"):
                both = [h[key], h["head_" + key]]
                render(both, PICS + f"/runner_{key}_hat.png", view=(0.45, -1.0, 0.25), margin=1.0, res=(600, 600))
                render(both, PICS + f"/runner_{key}_hat_front.png", view=(0.0, -1.0, 0.1), margin=1.0, res=(600, 600))
                render(both, PICS + f"/runner_{key}_hat_side.png", view=(1.0, 0.1, 0.15), margin=1.0, res=(600, 600))
                render([h[key]], PICS + f"/runner_{key}_hat_alone.png", view=(0.45, -1.0, -0.25), margin=1.0, res=(600, 600))
        if "boss" in made:
            objs = list(made["boss"].values())
            render(objs, PICS + "/boss_snowman_front.png", view=(0.0, -1.0, 0.12), margin=1.1, res=(700, 900))
            render(objs, PICS + "/boss_snowman_side.png", view=(1.0, -0.35, 0.15), margin=1.1, res=(700, 900))
            render(objs, PICS + "/boss_snowman_back.png", view=(-0.3, 1.0, 0.3), margin=1.1, res=(700, 900))
        if "pine" in made:
            objs = list(made["pine"].values())
            render(objs, PICS + "/pine_tree_front.png", view=(0.0, -1.0, 0.15), margin=1.05, res=(800, 1000))
            render(objs, PICS + "/pine_tree_high.png", view=(0.5, -0.8, 0.9), margin=1.05, res=(900, 900))
        if "cone" in made:
            render([made["cone"]["cone"]], PICS + "/pine_cone.png", view=(0.45, -1.0, 0.35), margin=1.0, res=(600, 600))
            render([made["cone"]["cone"]], PICS + "/pine_cone_tip.png", view=(-1.0, -0.6, 0.5), margin=1.0, res=(600, 600))
        if "boulder" in made:
            render([made["boulder"]["boulder"]], PICS + "/snow_boulder.png", view=(0.45, -1.0, 0.35), margin=1.0,
                   res=(600, 600))
        if "decor" in made:
            dec = made["decor"]
            for name, _, view in DECOR:
                render([dec[name]], PICS + f"/decor_{name}.png", view=view, margin=1.05, res=(700, 700))
            render(list(dec.values()), PICS + "/decor_all.png", view=(0.0, -1.0, 0.3), margin=1.0, res=(1600, 500))
        for k in ("chunks_evil", "chunks_face", "music_chunks", "sack_chunks", "chunks_plain", "boulder_chunks"):
            src = made.get(k) or (made.get("extras") or {}).get(k)
            if src:
                objs = src
                # exploded view
                mid = sum((o.location for o in objs), Vector()) / len(objs)
                keep = [o.location.copy() for o in objs]
                for o in objs:
                    o.location = mid + (o.location - mid) * 1.8
                bpy.context.view_layer.update()
                render(objs, PICS + f"/{k}_exploded.png", view=(0.45, -1.0, 0.35), res=(700, 600))
                for o, l in zip(objs, keep):
                    o.location = l
    cam = bpy.data.objects.get("_claude_cam")
    if cam is not None:
        bpy.data.objects.remove(cam)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print("DONE")


main()

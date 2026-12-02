"""Gate 2 ball vine v3, LOW (2026-12-02). User: "check bowling gate kit, make the vine to go near to floor instead of
growing high like a flower", then picked "On the dirt": the ball lies on the dirt at the vine's tip, like a real pumpkin
patch (v2 held it in a leafy cup 0.8 m up on a tall stem).

One mesh, SlimeBowl_Kit_Vine (same name, palette and frame as the kit's vine and v2), written to its own FBX:
Assets/Models/Gates/SlimeBowl/SlimeBowl_Kit_Vine_v3.fbx (a later re-export of SlimeBowl_Kit.fbx never touches it).
Unity: Tools > 429 Game > Bowling > Hand Set Up > Low Ball Vine On The Dirt (v3) (BowlingVineMenu.cs) points
SlimeBowl_Kit_Vine.prefab at it and lowers the 8 cradles and ball spots to the dirt.

Frame (Blender, metres, Z up): origin = the ball's spot on the dirt top (the Kit Sprout holder). +Y = towards the
island's middle (where the player stands), -Y = out. The approach stone of the nearest lane sits 0.48 m to one side,
(+-0.479, -0.055), r 0.3 (which side depends on the sprout), so nothing spreads sideways near the ball.
  - the vine (5-sided, like a real pumpkin vine) comes out of a little dirt mound 0.57 m towards the middle, creeps
    along the dirt in an S, and coils round the ball's foot (r 0.14 m, under the ball's bulge: the ball lies in the
    coil), its tip curling up on the left;
  - 3 big lobed pumpkin leaves on short stalks, held low (tops under 0.2 m): one each side near the root, one behind
    the ball; 2 small young leaves;
  - a golden flower near the root, its throat glowing (reads at night), a coiled tendril on the dirt, 3 root flares.
The ball rests on 3 cradle spheres at the holder (Unity), its middle 0.177 m up, its bottom 1.6 cm over the dirt.

Run (Blender 5.x, headless; never touches the user's open Blender):
  blender -b --factory-startup --python Exports/Gates/gate2/tools/vine3_low.py -- [--pics DIR] [--no-export] [--no-render]
Writes renders to DIR (default Documents/429R_claude_backups/2026-12-02/gate2_vine3), and unless --no-export: the FBX
and Exports/Gates/gate2/SlimeBowl_Kit_Vine_v3.blend (the model + preview stand-ins; the user may edit it, then export
the SlimeBowl_Kit_Vine object with the kit's FBX settings, see export_slimebowl_kit.py).
"""
import bpy, bmesh, sys, os, math, random, zlib
from mathutils import Vector, Matrix

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
HERE = os.path.dirname(os.path.abspath(__file__))
GATE2 = os.path.dirname(HERE)
REPO = os.path.abspath(os.path.join(GATE2, "..", "..", ".."))
TEX = os.path.join(GATE2, "textures")
OUT_FBX = os.path.join(REPO, "Assets", "Models", "Gates", "SlimeBowl", "SlimeBowl_Kit_Vine_v3.fbx")
OUT_BLEND = os.path.join(GATE2, "SlimeBowl_Kit_Vine_v3.blend")
V2_FBX = os.path.join(REPO, "Assets", "Models", "Gates", "SlimeBowl", "SlimeBowl_Kit_Vine_v2.fbx")
PICS = os.path.join(os.path.expanduser("~"), "Documents", "429R_claude_backups", "2026-12-02", "gate2_vine3")
if "--pics" in ARGS:
    PICS = os.path.abspath(ARGS[ARGS.index("--pics") + 1])
EXPORT = "--no-export" not in ARGS
RENDER = "--no-render" not in ARGS

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

# --------------------------------------------------------------------------------------- the game's numbers (Unity)
BALL_R = 0.161                 # Bowling_Ball: sphere 0.2303 x 0.7
CRADLE_RING, CRADLE_BALL = 0.085, 0.035
BALL_Z = math.sqrt((BALL_R + CRADLE_BALL) ** 2 - CRADLE_RING ** 2)   # 0.177: the ball's middle over the cradle
STONE = (0.479, -0.055, 0.30)  # the nearest approach stone (x on either side), its radius

# ----------------------------------------------------------------------- palette (= slimebowl_kit.py, do not reorder)
SWATCHES = ["wood_honey", "wood_dark", "groove", "candy_red", "candy_white", "stone", "stone_dark", "moss",
            "grass_dark", "dirt", "rock", "iron", "pumpkin", "stem", "leaf", "vine", "slime", "slime_dark", "gold",
            "glow_gold", "glow_mist", "glow_flame", "glow_coal", "glow_lantern", "glow_green", "glow_red", "glow_blue",
            "glow_yellow", "cloud", "white", "black"]
INDEX = {s: i for i, s in enumerate(SWATCHES)}
COL_W, TEX_W = 32, 1024


def palette_material():
    m = bpy.data.materials.new("SlimeBowl_Palette")
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tc = nt.nodes.new("ShaderNodeTexImage")
    te = nt.nodes.new("ShaderNodeTexImage")
    tc.image = bpy.data.images.load(os.path.join(TEX, "SlimeBowl_Palette.png"), check_existing=True)
    tc.image.alpha_mode = 'CHANNEL_PACKED'
    te.image = bpy.data.images.load(os.path.join(TEX, "SlimeBowl_Palette_Emission.png"), check_existing=True)
    tc.interpolation = te.interpolation = 'Linear'
    rough = nt.nodes.new("ShaderNodeMath")
    rough.operation = 'SUBTRACT'
    rough.inputs[0].default_value = 1.0
    nt.links.new(tc.outputs["Color"], bsdf.inputs["Base Color"])
    nt.links.new(tc.outputs["Alpha"], rough.inputs[1])
    nt.links.new(rough.outputs[0], bsdf.inputs["Roughness"])
    nt.links.new(te.outputs["Color"], bsdf.inputs["Emission Color"])
    bsdf.inputs["Emission Strength"].default_value = 1.6
    return m


# ------------------------------------------------------------------------------- mesh builder (= slimebowl_kit.py)
def R(sw, lo=0.0, hi=1.0, tint=None, top=0.0, smooth=False, up=None, keep=False, v=None):
    return dict(sw=sw, lo=lo, hi=hi, tint=tint, top=top, smooth=smooth, up=up, keep=keep, v=v)


class Part:
    def __init__(self):
        self.co, self.pool, self.faces = [], {}, []

    def vid(self, p, group):
        key = (group, round(p[0], 5), round(p[1], 5), round(p[2], 5))
        i = self.pool.get(key)
        if i is None:
            i = len(self.co)
            self.co.append(Vector(p))
            self.pool[key] = i
        return i

    def face(self, pts, rule, group):
        idx = []
        for p in pts:
            i = self.vid(p, group)
            if not idx or idx[-1] != i:
                idx.append(i)
        if len(idx) > 1 and idx[0] == idx[-1]:
            idx.pop()
        if len(set(idx)) >= 3:
            self.faces.append((idx, rule, group))


def hash01(*a):
    return (zlib.crc32(repr(a).encode()) % 1000) / 1000.0


def T(M, p):
    return tuple(M @ Vector(p)) if M is not None else tuple(p)


def loft(P, rings, rule, group, cap0=None, cap1=None, closed=True):
    rk = rule if callable(rule) else (lambda k, j: rule)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        if len(a) == 1 and len(b) == 1:
            continue
        n = max(len(a), len(b))
        for j in range(n if closed else n - 1):
            jj = (j + 1) % n
            if len(a) == 1:
                P.face([a[0], b[jj], b[j]], rk(k, j), group)
            elif len(b) == 1:
                P.face([a[j], a[jj], b[0]], rk(k, j), group)
            else:
                P.face([a[j], a[jj], b[jj], b[j]], rk(k, j), group)
    if cap0 is not None and len(rings[0]) > 2:
        P.face(list(reversed(rings[0])), cap0, group)
    if cap1 is not None and len(rings[-1]) > 2:
        P.face(rings[-1], cap1, group)


def lathe(P, profile, segs, rule, group, M=None, radial=None, phase=0.0, cap0=None, cap1=None):
    rings = []
    for k, (r, z) in enumerate(profile):
        if r <= 1e-6:
            rings.append([T(M, (0.0, 0.0, z))])
            continue
        ring = []
        for j in range(segs):
            a = phase + 2 * math.pi * j / segs
            f = radial(k, j) if radial else 1.0
            ring.append(T(M, (r * f * math.cos(a), r * f * math.sin(a), z)))
        rings.append(ring)
    loft(P, rings, rule, group, cap0, cap1)


def tube(P, path, radii, sides, rule, group, cap0=None, cap1=None, phase=0.0):
    path = [Vector(p) for p in path]
    n = len(path)
    tans = [(path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized() for i in range(n)]
    ref = Vector((0, 0, 1)) if abs(tans[0].z) < 0.9 else Vector((1, 0, 0))
    nrm = tans[0].cross(ref).normalized()
    rings = []
    for i in range(n):
        t = tans[i]
        nrm = (nrm - t * nrm.dot(t)).normalized()
        bi = t.cross(nrm)
        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        if r <= 1e-6:
            rings.append([tuple(path[i])])
            continue
        rings.append([tuple(path[i] + (nrm * math.cos(phase + 2 * math.pi * j / sides) +
                                       bi * math.sin(phase + 2 * math.pi * j / sides)) * r) for j in range(sides)])
    loft(P, rings, rule, group, cap0, cap1)


def build(P, name, coll, mat, sharp_angle=70.0):
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    verts = [bm.verts.new(c) for c in P.co]
    made = []
    for idx, rule, group in P.faces:
        try:
            f = bm.faces.new([verts[i] for i in idx])
        except ValueError:
            continue
        made.append((f, rule, group))
    bm.faces.ensure_lookup_table()
    recalc = [f for f, r, g in made if not r["keep"]]
    if recalc:
        bmesh.ops.recalc_face_normals(bm, faces=recalc)
    bm.normal_update()
    uv = bm.loops.layers.uv.new("UVMap")
    for f, rule, group in made:
        sw = rule["sw"]
        if rule["up"] and f.normal.z > 0.55:
            sw = rule["up"]
        col = INDEX[sw]
        tint = rule["tint"] if rule["tint"] is not None else hash01(name, group)
        u = (col * COL_W + 4 + tint * (COL_W - 8)) / TEX_W
        bonus = rule["top"] if f.normal.z > 0.7 else 0.0
        for l in f.loops:
            vv = rule["v"] if rule["v"] is not None else (l.vert.co.z - rule["lo"]) / max(1e-6, rule["hi"] - rule["lo"]) + bonus
            l[uv].uv = (u, min(0.97, max(0.03, vv)))
        f.smooth = rule["smooth"]
    for e in bm.edges:
        fs = e.link_faces
        if len(fs) == 2 and (fs[0].smooth != fs[1].smooth or
                             (fs[0].smooth and fs[0].normal.angle(fs[1].normal, 0.0) > math.radians(sharp_angle))):
            e.smooth = False
    tris = sum(len(f.verts) - 2 for f, r, g in made)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob, tris


# ------------------------------------------------------------------------------------------------------ the vine
def catmull(ctrl, radii, per):
    """A smooth path through ctrl (Catmull-Rom, per points a span) and its radii, eased along."""
    P = [Vector(p) for p in ctrl]
    ext = [P[0] + (P[0] - P[1])] + P + [P[-1] + (P[-1] - P[-2])]
    pts, rr = [], []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
        for s in range(per):
            t = s / per
            pts.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t +
                              (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t))
            rr.append(radii[i - 1] + (radii[i] - radii[i - 1]) * t)
    pts.append(P[-1])
    rr.append(radii[-1])
    return pts, rr


def leaf(P, attach, a_deg, tilt_deg, size, group, curl=0.010):
    """A pumpkin leaf: 5 shallow pointed lobes, a heart-shaped base whose notch is the attach point (its stalk's end).
    a_deg: which way it points (seen from above); tilt_deg: tip up. A closed soft slab (domed top, flat underside)."""
    a, t = math.radians(a_deg), math.radians(tilt_deg)
    u = Vector((math.cos(a), math.sin(a), 0.0))
    w = Vector((-math.sin(a), math.cos(a), 0.0))
    z = Vector((0.0, 0.0, 1.0))
    u2 = u * math.cos(t) + z * math.sin(t)
    n2 = z * math.cos(t) - u * math.sin(t)
    A = Vector(attach)
    R0 = 0.5 * size
    c = A + u2 * (0.30 * R0)
    out, lifts = [A.copy()], [0.0]
    for j in range(15):
        phi = math.radians(-161 + 23 * j)
        if j in (1, 4, 7, 10, 13):
            rr, lift = 1.0, curl
        elif j in (0, 14):
            rr, lift = 0.66, curl * 0.3
        else:
            rr, lift = 0.80, -curl * 0.25
        out.append(c + (u2 * math.cos(phi) + w * math.sin(phi)) * (R0 * rr))
        lifts.append(lift)
    n = len(out)
    o = [tuple(out[j] + n2 * lifts[j]) for j in range(n)]
    m = [tuple(c + (out[j] - c) * 0.52 + n2 * (0.007 + lifts[j] * 0.3)) for j in range(n)]
    top, bot = tuple(c + n2 * 0.009), tuple(c - n2 * 0.004)
    rule = R("leaf", lo=0.0, hi=0.24, smooth=True)
    for j in range(n):
        jj = (j + 1) % n
        P.face([top, m[j], m[jj]], rule, group)
        P.face([m[j], o[j], o[jj], m[jj]], rule, group)
        P.face([bot, o[jj], o[j]], rule, group)
    return c


def nearest(path, p):
    p = Vector(p)
    return min(path, key=lambda q: (Vector((q.x, q.y, 0)) - Vector((p.x, p.y, 0))).length)


def stalk(P, path, attach, group, r0=0.011, r1=0.007, rise=0.015):
    V = nearest(path, attach) + Vector((0, 0, 0.008))
    A = Vector(attach)
    mid = (V + A) * 0.5 + Vector((0, 0, rise))
    rule = R("vine", lo=-0.04, hi=0.16, smooth=True, tint=0.42)
    tube(P, [V, mid, A], [r0, (r0 + r1) * 0.5, r1], 4, rule, group, cap0=rule, cap1=rule)


def flower(P, base, axis, group):
    """A pumpkin flower: a golden trumpet, 5 pointed petals, its inside glowing orange to pale yellow, a glowing knob."""
    d = Vector(axis).normalized()
    ref = Vector((1, 0, 0)) if abs(d.x) < 0.9 else Vector((0, 1, 0))
    e1 = d.cross(ref).normalized()
    e2 = d.cross(e1)
    B = Vector(base)
    loop = [(0.011, 0.000), (0.020, 0.030), (0.034, 0.062), (0.064, 0.092), (0.082, 0.100),
            (0.070, 0.104), (0.036, 0.074), (0.014, 0.040)]
    segs = 10
    rings = []
    for r, h in loop + [loop[0]]:
        ring = []
        for j in range(segs):
            ang = 2 * math.pi * j / segs
            f = (1.0 if j % 2 == 0 else 0.72) if h >= 0.088 else 1.0
            ring.append(tuple(B + (e1 * math.cos(ang) + e2 * math.sin(ang)) * (r * f) + d * h))
        rings.append(ring)
    # Gold outside and on the petals' inner faces (k 4-5), the deep throat (k 6-7) glowing orange.
    gold = R("gold", lo=B.z - 0.01, hi=B.z + 0.11, smooth=True, tint=0.6)
    throat = R("glow_coal", lo=B.z, hi=B.z + 0.08, smooth=True, tint=0.6)
    loft(P, rings, lambda k, j: gold if k < 6 else throat, group)
    M = Matrix(((e1.x, e2.x, d.x, 0.0), (e1.y, e2.y, d.y, 0.0), (e1.z, e2.z, d.z, 0.0), (0.0, 0.0, 0.0, 1.0)))
    M = Matrix.Translation(B + d * 0.028) @ M
    lathe(P, [(0.0, 0.0), (0.011, 0.010), (0.009, 0.040), (0.0, 0.050)], 6, R("glow_gold", v=0.6, smooth=True),
          group + "_knob", M=M)


def helix(P, lead, start, end, r0, turns, wire, group):
    """A coiled tendril lying on the dirt, from the vine (lead) along start -> end."""
    S, E = Vector(start), Vector(end)
    ax = E - S
    L = ax.length
    ax.normalize()
    side = ax.cross(Vector((0, 0, 1))).normalized()
    upp = side.cross(ax).normalized()
    pts = [Vector(lead)]
    N = 18
    for i in range(N + 1):
        t = i / N
        ph = t * turns * 2 * math.pi
        rr = r0 * (1.0 - 0.45 * t)
        pts.append(S + ax * (L * t) + (upp * math.cos(ph) + side * math.sin(ph)) * rr)
    radii = [wire] * (len(pts) - 1) + [0.0]
    rule = R("vine", lo=-0.02, hi=0.08, smooth=True, tint=0.7)
    tube(P, pts, radii, 4, rule, group, cap0=rule)


def piece_vine_low():
    P = Part()
    # The vine: root mound (towards the middle) -> an S along the dirt -> a coil round the ball's foot -> a curled tip.
    ctrl = [(0.026, 0.610, -0.040), (0.030, 0.548, 0.026), (-0.025, 0.472, 0.040), (-0.098, 0.400, 0.037),
            (-0.108, 0.310, 0.040), (-0.040, 0.232, 0.034), (0.062, 0.182, 0.030)]
    rads = [0.030, 0.035, 0.033, 0.032, 0.031, 0.030, 0.029]
    coil = [38, -2, -42, -82, -122, -162, -190]
    for i, th in enumerate(coil):
        k = i / (len(coil) - 1)
        rr = 0.152 - 0.014 * k
        tr = 0.028 - 0.007 * k
        a = math.radians(th)
        ctrl.append((rr * math.cos(a), rr * math.sin(a), tr - 0.001))
        rads.append(tr)
    for p, r in (((-0.140, 0.090, 0.030), 0.019), ((-0.150, 0.125, 0.034), 0.017), ((-0.180, 0.140, 0.044), 0.015),
                 ((-0.200, 0.115, 0.054), 0.012), ((-0.182, 0.098, 0.062), 0.009), ((-0.170, 0.112, 0.068), 0.0)):
        ctrl.append(p)
        rads.append(r)
    path, radii = catmull(ctrl, rads, 2)
    vr = R("vine", lo=-0.04, hi=0.09, smooth=True, tint=0.55)
    tube(P, path, radii, 5, vr, "vine", cap0=vr)

    # Where it comes out of the dirt: a little mound and three root flares.
    rng = random.Random(429)
    jit = {(k, j): rng.uniform(0.86, 1.12) for k in range(4) for j in range(8)}
    lathe(P, [(0.0, 0.030), (0.045, 0.026), (0.080, 0.012), (0.098, -0.012)], 8,
          R("dirt", lo=-0.02, hi=0.05, smooth=True, tint=0.6), "mound",
          M=Matrix.Translation((0.030, 0.578, 0.0)), radial=lambda k, j: jit[(k, j)], cap1=None,
          cap0=None)
    base = Vector((0.030, 0.566, 0.024))
    for i, ang in enumerate((28, 92, 152)):
        d = Vector((math.cos(math.radians(ang)), math.sin(math.radians(ang)), 0.0))
        rule = R("vine", lo=-0.04, hi=0.09, smooth=True, tint=0.3)
        tube(P, [base, base + d * 0.055 + Vector((0, 0, -0.004)), base + d * 0.10 + Vector((0, 0, -0.028))],
             [0.017, 0.012, 0.0], 4, rule, "root%d" % i, cap0=rule)

    # Leaves on short stalks, all low: (attach, points to, tip up, size).
    leaves = [((0.080, 0.548, 0.105), 14, 10, 0.30, 0.013),     # A: big, +X side by the root
              ((-0.168, 0.428, 0.095), 190, 14, 0.28, 0.012),   # B: big, -X side
              ((0.000, -0.200, 0.075), -92, 30, 0.33, 0.012),   # D: big, behind the ball (a backdrop)
              ((-0.070, 0.636, 0.062), 115, 20, 0.16, 0.008),   # E: young, by the root
              ((0.062, 0.300, 0.066), -15, 16, 0.16, 0.008)]    # F: young, +X side
    for i, (att, a, tilt, size, curl) in enumerate(leaves):
        stalk(P, path, att, "leafstalk%d" % i)
        leaf(P, att, a, tilt, size, "leaf%d" % i, curl=curl)

    # The flower near the root (opening up, leaning to the middle and -X), on its own stalk.
    fb = (-0.150, 0.520, 0.050)
    stalk(P, path, fb, "flowerstalk", r0=0.010, r1=0.008, rise=0.010)
    flower(P, fb, (-0.35, 0.30, 0.89), "flower")

    # A coiled tendril lying on the dirt, -X side (clear of the approach stone).
    lead = nearest(path, (-0.12, 0.30, 0.0)) + Vector((0, 0, 0.005))
    helix(P, lead, (-0.14, 0.292, 0.022), (-0.245, 0.205, 0.020), 0.018, 3.0, 0.0055, "tendril")
    return P, path


# --------------------------------------------------------------------------------------------------------- scene
MAT = palette_material()
kit = bpy.data.collections.new("SlimeBowl_Kit")
sc.collection.children.link(kit)
prev = bpy.data.collections.new("Preview (not exported)")
sc.collection.children.link(prev)

P, PATH = piece_vine_low()
vine, TRIS = build(P, "SlimeBowl_Kit_Vine", kit, MAT)
me = vine.data
xs = [v.co.x for v in me.vertices]
ys = [v.co.y for v in me.vertices]
zs = [v.co.z for v in me.vertices]
print("VINE3 tris %d verts %d  x %.3f..%.3f  y %.3f..%.3f  z %.3f..%.3f" % (TRIS, len(me.vertices), min(xs), max(xs),
                                                                         min(ys), max(ys), min(zs), max(zs)))
# Clearance from both possible approach stones (flat, top at 0.045): any vertex inside the stone's circle?
for sx in (1, -1):
    cx, cy, cr = STONE[0] * sx, STONE[1], STONE[2]
    inside = [v.co for v in me.vertices if math.hypot(v.co.x - cx, v.co.y - cy) < cr]
    near = min(math.hypot(v.co.x - cx, v.co.y - cy) for v in me.vertices)
    print("VINE3 stone %+d: %d vertices over it, nearest %.3f m from its middle (edge at %.2f)" % (sx, len(inside), near, cr))
# Clearance from the ball: vertices inside the ball's sphere (middle at BALL_Z)?
bc = Vector((0, 0, BALL_Z))
inb = [v.co for v in me.vertices if (v.co - bc).length < BALL_R + 0.004]
print("VINE3 ball: %d vertices inside the ball (+4 mm), ball middle %.3f m" % (len(inb), BALL_Z))


def mat_flat(name, rgb, emit=0.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1.0)
    b.inputs["Roughness"].default_value = 0.9
    if emit:
        b.inputs["Emission Color"].default_value = (*rgb, 1.0)
        b.inputs["Emission Strength"].default_value = emit
    return m


def add_mesh(name, verts, faces, mat, coll, smooth=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    for p in me.polygons:
        p.use_smooth = smooth
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    return ob


# Stand-ins (not exported): the dirt, both possible approach stones, the ball in the coil.
add_mesh("Dirt", [(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [(0, 1, 2, 3)],
         mat_flat("dirt", (0.16, 0.085, 0.04)), prev)
stone_m = mat_flat("stone", (0.30, 0.28, 0.38))
for sx in (1, -1):
    cx, cy, cr = STONE[0] * sx, STONE[1], STONE[2]
    ring = [(cx + cr * math.cos(math.pi / 8 + i * math.pi / 4), cy + cr * math.sin(math.pi / 8 + i * math.pi / 4)) for i in range(8)]
    vs = [(x, y, 0.0) for x, y in ring] + [(x, y, 0.035) for x, y in ring]
    fs = [tuple(range(8, 16))] + [(i, (i + 1) % 8, 8 + (i + 1) % 8, 8 + i) for i in range(8)]
    add_mesh("Approach_Stone_%+d" % sx, vs, fs, stone_m, prev)


def ball(name, centre, coll):
    Pb = Part()
    prof = []
    for phi in (-90, -60, -30, 0, 30, 60, 90):
        a = math.radians(phi)
        prof.append((0.0 if abs(phi) == 90 else BALL_R * math.cos(a), BALL_R * math.sin(a) * 0.97))
    lathe(Pb, prof, 16, R("pumpkin", lo=-BALL_R, hi=BALL_R, smooth=True, tint=0.5), "ball",
          M=Matrix.Translation(centre), radial=lambda k, j: 1.0 if j % 2 == 0 else 0.93)
    tube(Pb, [Vector(centre) + Vector((0, 0, BALL_R * 0.9)), Vector(centre) + Vector((0.01, 0, BALL_R * 1.2))],
         [0.018, 0.012], 5, R("stem", v=0.5), "ballstem", cap1=R("stem", v=0.7))
    ob, _ = build(Pb, name, coll, MAT)
    return ob


ball("Ball (stand-in)", (0.0, 0.0, BALL_Z), prev)

# v2 next to it for the before/after (imported from its FBX; its ball in the cup, middle 0.83 + 0.177 m up).
V2_X = -1.15
try:
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=V2_FBX)
    for o in set(bpy.data.objects) - before:
        for c in list(o.users_collection):
            c.objects.unlink(o)
        prev.objects.link(o)
        if o.type == "MESH":
            o.data.materials.clear()
            o.data.materials.append(MAT)
        o.location.x += V2_X
    ball("Ball on v2 (stand-in)", (V2_X, 0.0, 0.83 + BALL_Z), prev)
except Exception as e:  # the picture is a nice-to-have
    print("VINE3 could not import v2:", e)

if EXPORT:
    for o in bpy.data.objects:
        o.select_set(o is vine)
    bpy.context.view_layer.objects.active = vine
    os.makedirs(os.path.dirname(OUT_FBX), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z",
                             axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", embed_textures=False)
    print("VINE3 saved", OUT_FBX)

# ---------------------------------------------------------------------------------------------------------- renders
if RENDER:
    os.makedirs(PICS, exist_ok=True)
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "BLENDER_WORKBENCH"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            continue
    try:
        sc.eevee.taa_render_samples = 32
    except Exception:
        pass
    sc.view_settings.view_transform = "Standard"
    sc.render.resolution_x, sc.render.resolution_y = 1200, 900
    world = bpy.data.worlds.new("World")
    sc.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.20, 0.21, 0.26, 1.0)
    bg.inputs[1].default_value = 1.0
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
    sun.data.energy = 3.2
    sun.rotation_euler = (math.radians(48), 0.0, math.radians(200))
    prev.objects.link(sun)

    def shoot(name, loc, target, lens=32.0, ortho=None, res=(1200, 900)):
        cam = bpy.data.objects.new("Cam_" + name, bpy.data.cameras.new("Cam_" + name))
        prev.objects.link(cam)
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        cam.data.lens = lens
        cam.data.clip_start = 0.01
        if ortho:
            cam.data.type = "ORTHO"
            cam.data.ortho_scale = ortho
        sc.camera = cam
        sc.render.resolution_x, sc.render.resolution_y = res
        sc.render.filepath = os.path.join(PICS, name + ".png")
        bpy.ops.render.render(write_still=True)
        print("VINE3 render", sc.render.filepath)

    shoot("v3_player_eye", (0.0, 1.10, 1.55), (0.0, 0.16, 0.08), lens=30)
    shoot("v3_side_low", (0.95, -0.60, 0.42), (-0.03, 0.22, 0.07), lens=35)
    shoot("v3_back", (-0.35, -1.05, 0.70), (0.0, 0.18, 0.08), lens=35)
    shoot("v3_top", (0.0, 0.18, 2.5), (0.0, 0.18, 0.0), ortho=1.45, res=(1000, 1000))
    shoot("v2_v3_compare", (V2_X * 0.5, 2.55, 1.35), (V2_X * 0.5, 0.05, 0.38), lens=38, res=(1400, 900))

if EXPORT:
    bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND, compress=True)
    print("VINE3 saved", OUT_BLEND)

"""Christmas Steam art (2026-12-11): a COPY of the user's posed v6 scene with the game's Christmas pieces swapped in.
The knight, his pose, the cameras, the moon and the logo stay exactly as the user saved them.
  blender -b Exports/Steam_Art/Steam_Art_v6_pose.blend --python Exports/Steam_Art/xmas/build_xmas.py
Saves Exports/Steam_Art/Steam_Art_xmas.blend (Steam_Art_v6_pose.blend is never written). Safe to run again: it always
starts from the user's v6 pose file.

Swaps:
  boss      ST_Pumpkin_Boss's mesh -> the Snowman boss (Xmas_Models.blend, Xmas_Snowman_Boss) in the user's boss pose
            (bone matrices fitted from the baked pumpkin boss, parts skinned like ChristmasThemeSetup.BossRules)
  pumpkins  the 8 small menace pumpkins -> snowballs wearing the game's 2D faces (Snow_Faces.png); tree pumpkins ->
            plain snowballs
  rooftop   floor, lid and pit -> the Christmas rooftop textures; walls + background get snow on top
  tree      red leaves -> green with snow on top (the game's Christmas tree keeps green leaves)
  embers    -> falling snow
"""
import bpy, bmesh, os, sys, math, random, json
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.normpath(os.path.join(HERE, ".."))
REPO = os.path.normpath(os.path.join(ART, "..", ".."))
XM = os.path.join(REPO, "Exports", "Xmas", "Xmas_Models.blend")
XT = os.path.join(REPO, "Assets", "Themes", "Christmas", "Textures")
OUT_BLEND = os.path.join(ART, "Steam_Art_xmas.blend")
SC = bpy.context.scene
D = bpy.data
OBJ = D.objects
MAIN_CAM = OBJ["CAM_V6_Main_Capsule_1232x706"]

# ---------------------------------------------------------------- knobs
SNOW_COL = (0.82, 0.88, 1.0)          # snow albedo on tops (a little blue, like the game's snow)
FACE_CELLS = [8, 0, 11, 1, 2, 7, 4, 6]  # Snow_Faces.png cells (4x4, row-major from the top) for the 8 small snowballs
FLAKES = 160                           # extra snowflakes added to the 70 old embers
FLAKE_COL = (0.85, 0.92, 1.0)
FLAKE_STRENGTH = 6.0
LEAF_HUE = 0.28                        # hue shift that turns the orange leaves green
LEAF_GLOW = 0.6                        # the leaves' own glow (v6 tree_glow had 1.2)
# snowman arm chains (user 2026-12-14: "fill the chain snowball arms"), sizes x the end balls like SnowArmChain.cs
ARM_SHOULDER, ARM_ELBOW, ARM_FIST = 0.9, 1.0, 0.75
ARM_SIZE = 1.0                         # all chain balls x this
ARM_SPACING = 0.6                      # x a ball's width (under 1: they overlap into one lumpy arm)
# tree (user 2026-12-14: "make that tree bigger") + presents round it ("add more x-mas present boxes near the tree")
TREE_SCALE = 1.45
# little snowmen (user 2026-12-14: "make few stack of snowman, 2 or 3 layers for variations ... make it fun"):
# snowball index -> (layers, hat mesh name or None); the face goes on the top ball
STACKS = {1: (2, "Runner_Elf_Hat"), 4: (3, "Santa_Hat"), 5: (3, "Santa_Hat"), 6: (2, None), 7: (3, "Runner_Elf_Hat")}
STACK_SIZES = (0.76, 0.74)             # 2nd and 3rd ball, x the ball under it
HAT_SIZE = 0.95                        # hat width x its ball's width
PRESENTS = 9
SEE_THROUGH = ("Logo_", "LOGO_", "BG2_Moon_Halo", "V6_Haze", "LP_Set_Haze", "V6_Ember", "XS_Art_Flake", "V6_Spark", "BG2_Fog",
               "LP_Moon", "V6_Sword_Glow")  # what scene ray casts look through
PRESENT_SIZE = (0.10, 0.17)            # box width range, scene units (the face snowballs are about 0.15)
rnd = random.Random(429)


def log(*a):
    print("XMAS", *a)


# ---------------------------------------------------------------- append Christmas models
with D.libraries.load(XM, link=False) as (src, dst):
    dst.collections = ["Xmas_Snowman_Boss", "Xmas_Snowballs"]
XCOL = {c.name: c for c in dst.collections}
PAL = D.materials["Xmas_Palette"]
for nd in PAL.node_tree.nodes:
    if nd.type == "TEX_IMAGE" and nd.image:
        nd.image.filepath = os.path.join(XT, "Xmas_Palette.png")
        nd.image.reload()


def mesh_copy(name):
    return OBJ[name].data.copy()


# ---------------------------------------------------------------- 1. boss -> snowman
body = OBJ["pumpkin_boss"]
st = OBJ["ST_Pumpkin_Boss"]
gn = {g.index: g.name for g in body.vertex_groups}
rest = np.array([v.co[:] for v in body.data.vertices])
baked = np.array([v.co[:] for v in st.data.vertices])
W = np.zeros((len(rest), len(gn)))
for v in body.data.vertices:
    for g in v.groups:
        W[v.index, g.group] = g.weight
W /= np.maximum(W.sum(1, keepdims=True), 1e-9)
# joint least squares for one affine 3x4 matrix per bone: baked = sum_b w_b * A_b @ [rest, 1]
nb = W.shape[1]
H = np.hstack([rest, np.ones((len(rest), 1))])           # n x 4
X = (W[:, :, None] * H[:, None, :]).reshape(len(rest), nb * 4)
lam = 1e-4
A = np.linalg.solve(X.T @ X + lam * np.eye(nb * 4), X.T @ baked)  # (nb*4) x 3
A = A.reshape(nb, 4, 3)
fit = np.einsum("nb,nk,bkj->nj", W, H, A)
res = np.linalg.norm(fit - baked, axis=1)
log("boss pose fit: mean %.4f max %.4f" % (res.mean(), res.max()))
BONE = {gn[i]: A[i] for i in range(nb)}
dominant = W.argmax(1)
kd_all = {}


def nearest_weights(co, allowed):
    """weights of the nearest old-boss vertex whose main bone is one of `allowed` (BossRules Follow.Vertex)"""
    key = tuple(allowed)
    if key not in kd_all:
        from mathutils.kdtree import KDTree
        idx = [i for i in range(len(rest)) if gn[dominant[i]] in allowed]
        kd = KDTree(len(idx))
        for j, i in enumerate(idx):
            kd.insert(rest[i], j)
        kd.balance()
        kd_all[key] = (kd, idx)
    kd, idx = kd_all[key]
    _, j, _ = kd.find(co)
    return W[idx[j]]


def one_bone(name):
    w = np.zeros(nb)
    w[[k for k, n in gn.items() if n == name][0]] = 1.0
    return w


def skin(co, w):
    h = np.array([co[0], co[1], co[2], 1.0])
    return np.einsum("b,k,bkj->j", w, h, A)


CHEST = ["Chest", "Spine"]
RULES = [  # ChristmasThemeSetup.BossRules
    ("Snowman_Base", ["Hips"], "Bone"), ("Snowman_Waist", ["Waist"], "Vertex"), ("Snowman_Chest", CHEST, "Vertex"),
    ("Snowman_Buttons", ["Waist", "Chest", "Spine"], "Piece"), ("Snowman_Collars", ["Waist", "Chest", "Spine"], "Vertex"),
    ("Snowman_Light_Wire", ["Waist"], "Vertex"), ("Snowman_Light_Bulbs", ["Waist"], "Piece"),
    ("Snowman_Shoulder.L", ["UpperArm.L"], "Vertex"), ("Snowman_Shoulder.R", ["UpperArm.R"], "Vertex"),
    ("Snowman_Elbow.L", ["LowerArm.L"], "Vertex"), ("Snowman_Elbow.R", ["LowerArm.R"], "Vertex"),
    ("Snowman_Fist.L", ["Hand.L"], "Vertex"), ("Snowman_Fist.R", ["Hand.R"], "Vertex"),
    ("Snowman_Head", ["Head"], "Bone"), ("Snowman_Eyes", ["HeadTop"], "Bone"), ("Snowman_Brows", ["HeadTop"], "Bone"),
    ("Snowman_Nose", ["HeadTop"], "Bone"), ("Snowman_Mouth", ["HeadTop"], "Bone"), ("Snowman_Hat", ["HeadTop"], "Bone"),
    ("Snowman_Scarf", CHEST, "Part"),
]
ARM_BALL = {}
bm_all = bmesh.new()
for part, frm, follow in RULES:
    src = OBJ["XB_" + part]
    bm = bmesh.new()
    bm.from_mesh(src.data)
    bm.transform(src.matrix_world)
    bm.verts.ensure_lookup_table()
    if follow == "Bone":
        w = one_bone(frm[0])
        new = [skin(v.co, w) for v in bm.verts]
    elif follow == "Vertex":
        new = [skin(v.co, nearest_weights(v.co, frm)) for v in bm.verts]
    else:  # Piece / Part: one weight set per loose piece (or the whole part), from its centre
        if follow == "Part":
            groups = [list(bm.verts)]
        else:
            seen, groups = set(), []
            for v in bm.verts:
                if v.index in seen:
                    continue
                stack, g = [v], []
                seen.add(v.index)
                while stack:
                    a = stack.pop()
                    g.append(a)
                    for e in a.link_edges:
                        b = e.other_vert(a)
                        if b.index not in seen:
                            seen.add(b.index)
                            stack.append(b)
                groups.append(g)
        new = [None] * len(bm.verts)
        for g in groups:
            c = sum((v.co for v in g), Vector()) / len(g)
            w = nearest_weights(c, frm)
            for v in g:
                new[v.index] = skin(v.co, w)
    for v, p in zip(bm.verts, new):
        v.co = Vector(p)
    if part.startswith(("Snowman_Shoulder", "Snowman_Elbow", "Snowman_Fist")):
        P = np.array([v.co[:] for v in bm.verts])
        c = P.mean(0)
        ARM_BALL[part] = (Vector(c), float(np.linalg.norm(P - c, axis=1).mean()))
    me = D.meshes.new("tmp_" + part)
    bm.to_mesh(me)
    bm.free()
    bm_all.from_mesh(me)
    D.meshes.remove(me)


# 1b. the snowball chain arms (SnowArmChain.cs: in the jump slam both gaps of each arm, shoulder-elbow and elbow-fist,
# fill with snowballs). Balls = the elbow ball's own mesh, centred; sizes blend from one end's ball to the other's.
def arm_chains(bm_all):
    src = OBJ["XB_Snowman_Elbow.L"]
    P = [src.matrix_world @ v.co for v in src.data.vertices]
    c0 = sum(P, Vector()) / len(P)
    r0 = sum((p - c0).length for p in P) / len(P)
    tmpl = src.data.copy()
    tmpl.transform(Matrix.Translation(-c0) @ src.matrix_world)
    n = 0
    for side in ("L", "R"):
        sh, el, fi = (ARM_BALL["Snowman_%s.%s" % (k, side)] for k in ("Shoulder", "Elbow", "Fist"))
        for (ca, ra, ka), (cb, rb, kb) in (((sh[0], sh[1], ARM_SHOULDER), (el[0], el[1], ARM_ELBOW)),
                                           ((el[0], el[1], ARM_ELBOW), (fi[0], fi[1], ARM_FIST))):
            L = (cb - ca).length
            d = (cb - ca).normalized()
            log("  arm gap %s: %.3f, end radii %.3f %.3f" % (side, L, ra, rb))
            s = ra * 0.7
            while s < L - rb * 0.7:
                t = s / L
                r = (ra * ka * (1 - t) + rb * kb * t) * ARM_SIZE
                m = (Matrix.Translation(ca + d * s) @ Matrix.Rotation(rnd.uniform(0, math.tau), 4, "Z")
                     @ Matrix.Rotation(rnd.uniform(-0.6, 0.6), 4, "X") @ Matrix.Scale(r / r0, 4))
                me = tmpl.copy()
                me.transform(m)
                bm_all.from_mesh(me)
                D.meshes.remove(me)
                s += 2 * r * ARM_SPACING
                n += 1
    D.meshes.remove(tmpl)
    log("arm chains:", n, "snowballs")


arm_chains(bm_all)
snow_me = D.meshes.new("ST_Snowman_Boss_Mesh")
bm_all.to_mesh(snow_me)
bm_all.free()
snow_me.materials.append(PAL)
for p in snow_me.polygons:
    p.use_smooth = True
st.data = snow_me
st.data.materials.clear()
st.data.materials.append(PAL)
log("boss -> snowman", len(snow_me.vertices), "verts")

# ---------------------------------------------------------------- 2. snowballs
FACE_IMG = D.images.load(os.path.join(XT, "Faces", "Snow_Faces.png"), check_existing=True)


def face_material():
    m = D.materials.get("XS_Snow_Face_Art") or D.materials.new("XS_Snow_Face_Art")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bs = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tx = nt.nodes.new("ShaderNodeTexImage")
    tx.image = FACE_IMG
    tx.interpolation = "Cubic"
    nt.links.new(tx.outputs["Color"], bs.inputs["Base Color"])
    nt.links.new(tx.outputs["Alpha"], bs.inputs["Alpha"])
    bs.inputs["Roughness"].default_value = 0.6
    nt.links.new(bs.outputs[0], out.inputs[0])
    try:
        m.surface_render_method = "DITHERED"
    except Exception:
        pass
    return m


FACE_MAT = face_material()


def snowball_like(target, name, mesh_src="XS_Snowball_Plain", sit_on_floor=True):
    """a plain snowball the size of `target` (an object) at its place"""
    lo, hi = wbb(target)
    size = max(hi.x - lo.x, hi.y - lo.y)
    me = mesh_copy(mesh_src)
    o = D.objects.new(name, me)
    for c in target.users_collection:
        c.objects.link(o)
    slo, shi = Vector(OBJ[mesh_src].bound_box[0]), Vector(OBJ[mesh_src].bound_box[6])
    s = size / max(shi.x - slo.x, shi.y - slo.y)
    o.scale = (s, s, s)
    o.rotation_euler = (0, 0, rnd.uniform(0, math.tau))
    c = (lo + hi) * 0.5
    bpy.context.view_layer.update()
    olo, ohi = wbb(o)
    off = Vector((c.x - (olo.x + ohi.x) / 2, c.y - (olo.y + ohi.y) / 2, (lo.z - olo.z) if sit_on_floor else c.z - (olo.z + ohi.z) / 2))
    o.location = o.location + off
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def wbb(o):
    bb = [o.matrix_world @ Vector(v) for v in o.bound_box]
    return (Vector((min(v.x for v in bb), min(v.y for v in bb), min(v.z for v in bb))),
            Vector((max(v.x for v in bb), max(v.y for v in bb), max(v.z for v in bb))))


def face_patch(ball, cell, name, cam=MAIN_CAM, half=0.74, n=12):
    """the game's 2D face: a patch on the ball's front (towards the camera), shrink-wrapped onto it, UVs on one atlas cell"""
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromObject(ball, dg)
    inv = ball.matrix_world.inverted()
    lo, hi = wbb(ball)
    c = (lo + hi) * 0.5
    c.z = lo.z + (hi.z - lo.z) * 0.52
    d = (cam.location - c)
    d.z *= 0.35
    d.normalize()
    right = d.cross(Vector((0, 0, 1))).normalized()
    up = right.cross(d).normalized()
    col, row = cell % 4, cell // 4
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new()
    grid = {}
    for j in range(n + 1):
        for i in range(n + 1):
            u, v = i / n * 2 - 1, j / n * 2 - 1
            dirw = (d + right * (-u * half) + up * (v * half)).normalized()
            # ray from the centre outwards (object space)
            o_l = inv @ c
            d_l = (inv.to_3x3() @ dirw).normalized()
            hit = bvh.ray_cast(o_l, d_l)
            p = (ball.matrix_world @ hit[0]) if hit[0] is not None else c + dirw * (hi.x - lo.x) / 2
            p = p + dirw * 0.0012
            grid[i, j] = (bm.verts.new(p), ((col + (i / n)) / 4.0, 1.0 - (row + 1 - j / n) / 4.0))
    for j in range(n):
        for i in range(n):
            q = [grid[i, j], grid[i + 1, j], grid[i + 1, j + 1], grid[i, j + 1]]
            f = bm.faces.new([a[0] for a in q])
            for lp, a in zip(f.loops, q):
                lp[uvl].uv = a[1]
            f.smooth = True
    me = D.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(FACE_MAT)
    o = D.objects.new(name, me)
    for cc in ball.users_collection:
        cc.objects.link(o)
    return o


def fbx_meshes(fname):
    """the game's FBX meshes, baked flat: centred, standing on z 0, 1 wide, wearing the palette"""
    before = set(D.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(REPO, "Assets", "Themes", "Christmas", "Models", fname))
    new = [o for o in D.objects if o not in before]
    out = {}
    for o in new:
        if o.type == "MESH":
            me = o.data.copy()
            me.transform(o.matrix_world)
            P = [v.co for v in me.vertices]
            lo = Vector((min(p.x for p in P), min(p.y for p in P), min(p.z for p in P)))
            hi = Vector((max(p.x for p in P), max(p.y for p in P), max(p.z for p in P)))
            me.transform(Matrix.Scale(1.0 / max(hi.x - lo.x, hi.y - lo.y), 4)
                         @ Matrix.Translation(Vector(((lo.x + hi.x) / -2, (lo.y + hi.y) / -2, -lo.z))))
            me.materials.clear()
            me.materials.append(PAL)
            for p in me.polygons:
                p.material_index = 0
                p.use_smooth = True
            out[o.name] = me
    for o in new:
        D.objects.remove(o)
    return out


HATS = {}
for f in ("Santa_Hat.fbx", "Runner_Elf_Hat.fbx"):   # keyed by file name (the meshes inside are named otherwise)
    got = fbx_meshes(f)
    HATS[f[:-4]] = max(got.values(), key=lambda m: len(m.vertices))
log("hats:", list(HATS))


def stack_on(lower, name, k_size, lean):
    """a smaller snowball sitting on `lower`, sunk a little into it (a snowman's next ball)"""
    bpy.context.view_layer.update()
    lo, hi = wbb(lower)
    w = (hi.x - lo.x) * k_size
    me = mesh_copy("XS_Snowball_Plain")
    o = D.objects.new(name, me)
    for c in lower.users_collection:
        c.objects.link(o)
    slo, shi = Vector(OBJ["XS_Snowball_Plain"].bound_box[0]), Vector(OBJ["XS_Snowball_Plain"].bound_box[6])
    s = w / max(shi.x - slo.x, shi.y - slo.y)
    o.scale = (s, s, s)
    o.rotation_euler = (lean[0], lean[1], rnd.uniform(0, math.tau))
    bpy.context.view_layer.update()
    olo, ohi = wbb(o)
    c = (lo + hi) * 0.5
    sink = (ohi.z - olo.z) * 0.16
    o.location = o.location + Vector((c.x - (olo.x + ohi.x) / 2 + lean[1] * w * 0.3,
                                      c.y - (olo.y + ohi.y) / 2 - lean[0] * w * 0.3, hi.z - olo.z - sink))
    for p in o.data.polygons:
        p.use_smooth = True
    return o


def hat_on(ball, hat, name, tilt):
    bpy.context.view_layer.update()
    lo, hi = wbb(ball)
    w = (hi.x - lo.x) * HAT_SIZE
    o = D.objects.new(name, HATS[next(n for n in HATS if n.startswith(hat))])
    for c in ball.users_collection:
        c.objects.link(o)
    o.scale = (w, w, w)
    yaw = math.atan2(MAIN_CAM.location.y - lo.y, MAIN_CAM.location.x - lo.x)
    o.rotation_euler = (tilt[0], tilt[1], yaw + rnd.uniform(-0.5, 0.5))
    o.location = ((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, hi.z - (hi.z - lo.z) * 0.30)
    return o


for k in range(8):
    body_k = OBJ["Menace_Pumpkin_Small_%d_Body" % k]
    ball = snowball_like(body_k, "XS_Art_Snowball_%d" % k)
    layers, hat = STACKS.get(k, (1, None))
    top = ball
    for j in range(1, layers):   # user 2026-12-14: "make few stack of snowman, 2 or 3 layers ... make it fun"
        lean = (rnd.uniform(-0.18, 0.18), rnd.uniform(-0.18, 0.18))
        top = stack_on(top, "XS_Art_Snowball_%d_Layer%d" % (k, j), STACK_SIZES[j - 1], lean)
    face_patch(top, FACE_CELLS[k], "XS_Art_Snowball_%d_Face" % k)
    if hat:
        hat_on(top, hat, "XS_Art_Snowball_%d_Hat" % k, (rnd.uniform(-0.3, 0.3), rnd.uniform(-0.3, 0.3)))
    body_k.hide_render = True
    body_k.hide_viewport = True
    li = OBJ.get("Menace_Pumpkin_Small_%d_Inner_Light" % k)
    if li:
        li.hide_render = True
log("small pumpkins -> 8 face snowballs")
for k in range(7):
    tp = OBJ["ST_Tree_Pumpkin_%d" % k]
    snowball_like(tp, "XS_Art_Tree_Snowball_%d" % k, sit_on_floor=False)
    tp.hide_render = True
    tp.hide_viewport = True
log("tree pumpkins -> 7 plain snowballs")

# ---------------------------------------------------------------- 2b. bigger tree, presents round it
bpy.context.view_layer.update()   # the last tree snowball's matrix_world is stale until now
TREE = OBJ["ST_Pumpkin_Tree"]
PIVOT = TREE.matrix_world.translation.copy()
S = Matrix.Translation(PIVOT) @ Matrix.Scale(TREE_SCALE, 4) @ Matrix.Translation(-PIVOT)
tree_objs = [TREE] + [OBJ["XS_Art_Tree_Snowball_%d" % k] for k in range(7)]
for o in tree_objs:
    o.matrix_world = S @ o.matrix_world
for n in ("V6_Tree_Glow", "ST_Tree_Light", "ST_Tree_Face_Light"):
    li = OBJ.get(n)
    if li:
        li.matrix_world = S @ li.matrix_world
        li.data.energy *= TREE_SCALE ** 2
log("tree x%.2f" % TREE_SCALE)


def presents():
    before = set(D.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(REPO, "Assets", "Themes", "Christmas", "Models", "Present_Box.fbx"))
    boxes = [o for o in D.objects if o not in before and o.type == "MESH"]
    for o in [o for o in D.objects if o not in before and o.type != "MESH"]:
        D.objects.remove(o)
    looks = []
    for o in boxes:                       # bake the import's axis/scale into a flat mesh standing on its base, centred
        me = o.data.copy()
        me.transform(o.matrix_world)
        P = [v.co for v in me.vertices]
        lo = Vector((min(p.x for p in P), min(p.y for p in P), min(p.z for p in P)))
        hi = Vector((max(p.x for p in P), max(p.y for p in P), max(p.z for p in P)))
        me.transform(Matrix.Translation(Vector(((lo.x + hi.x) / -2, (lo.y + hi.y) / -2, -lo.z))))
        me.transform(Matrix.Scale(1.0 / max(hi.x - lo.x, hi.y - lo.y), 4))   # width 1
        me.materials.clear()
        me.materials.append(PAL)
        for p in me.polygons:
            p.material_index = 0
        looks.append(me)
        D.objects.remove(o)
    log("present looks:", len(looks), [m.name for m in looks])
    coll = D.collections.get("XS_Art_Presents") or D.collections.new("XS_Art_Presents")
    if coll.name not in SC.collection.children:
        SC.collection.children.link(coll)
    # keep clear of: the trunk, the candles, the snowballs, each other
    avoid = [(Vector((PIVOT.x, PIVOT.y)), 0.16 * TREE_SCALE)]
    for n in ("Candles_R_Foot", "Candles_L_Foot"):
        p = OBJ[n].matrix_world.translation
        avoid.append((Vector((p.x, p.y)), 0.10))
    for k in range(8):
        lo, hi = wbb(OBJ["XS_Art_Snowball_%d" % k])
        avoid.append((Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2)), (hi.x - lo.x) / 2 + 0.02))
    to_cam = Vector((MAIN_CAM.location.x - PIVOT.x, MAIN_CAM.location.y - PIVOT.y)).normalized()
    base_ang = math.atan2(to_cam.y, to_cam.x)
    dg = bpy.context.evaluated_depsgraph_get()
    placed, tries, miss = [], 0, {}
    while len(placed) < PRESENTS and tries < 4000:
        tries += 1
        a = base_ang + rnd.uniform(-1.9, 1.9)                    # the camera side of the tree, and round its flanks
        rad = rnd.uniform(0.22, 0.48) * TREE_SCALE
        p = Vector((PIVOT.x + math.cos(a) * rad, PIVOT.y + math.sin(a) * rad))
        w = rnd.uniform(*PRESENT_SIZE)
        if any((p - q).length < r + w * 0.62 for q, r in avoid):
            continue
        start = Vector((p.x, p.y, 1.5))
        for _ in range(40):  # through haze boxes and flakes
            hit, loc, nor, idx, ob, _m = SC.ray_cast(dg, start, Vector((0, 0, -1)))
            if not hit or not (ob.hide_render or ob.name.startswith(SEE_THROUGH)):
                break
            start = loc - Vector((0, 0, 1e-4))
        if not hit or loc.z > 0.08:
            miss[ob.name if hit else "-"] = miss.get(ob.name if hit else "-", 0) + 1
            continue
        me = looks[len(placed) % len(looks)]
        o = D.objects.new("XS_Art_Present_%d" % len(placed), me)
        coll.objects.link(o)
        o.location = (p.x, p.y, loc.z)
        o.rotation_euler = (0, 0, rnd.uniform(0, math.tau))
        o.scale = (w, w, w * rnd.uniform(0.85, 1.25))
        avoid.append((p, w * 0.62))
        placed.append(o)
    # a little pile: two small boxes on top of the two biggest
    bpy.context.view_layer.update()   # matrix_world of the new boxes (wbb reads it)
    for big in sorted(placed, key=lambda o: -o.scale.x)[:2]:
        w = big.scale.x * 0.62
        top = wbb(big)[1].z
        o = D.objects.new("XS_Art_Present_%d" % len(placed), looks[(len(placed) + 2) % len(looks)])
        coll.objects.link(o)
        o.location = (big.location.x + rnd.uniform(-0.01, 0.01), big.location.y + rnd.uniform(-0.01, 0.01), top)
        o.rotation_euler = (0, 0, big.rotation_euler.z + rnd.uniform(0.3, 0.9))
        o.scale = (w, w, w)
        placed.append(o)
    log("presents:", len(placed), "misses", sorted(miss.items(), key=lambda kv: -kv[1])[:5])


presents()


# ---------------------------------------------------------------- 3. textures: Christmas rooftop
def swap_img(mat_name, old_part, new_path):
    m = D.materials[mat_name]
    for nd in m.node_tree.nodes:
        if nd.type == "TEX_IMAGE" and nd.image and old_part in nd.image.name:
            cs = nd.image.colorspace_settings.name
            nd.image = D.images.load(new_path, check_existing=True)
            nd.image.colorspace_settings.name = cs
            return True
    log("!! no", old_part, "in", mat_name)
    return False


R = os.path.join(XT, "Rooftop")
swap_img("ST_Roof_Rooftop_Cursed", "rooftop_cursed_albedo", os.path.join(R, "rooftop_cursed_albedo_Xmas.png"))
swap_img("ST_Roof_Rooftop_Cursed", "rooftop_cursed_normal", os.path.join(R, "rooftop_cursed_normal_Xmas.png"))
swap_img("ST_Roof_Rooftop_Base_Lid", "rooftop_lid_cursed_albedo", os.path.join(R, "rooftop_lid_cursed_albedo_Xmas.png"))
swap_img("ST_Roof_Rooftop_Base_Lid", "rooftop_lid_cursed_emission", os.path.join(R, "rooftop_lid_cursed_emission_Xmas.png"))
swap_img("ST_Roof_Rooftop_Pit_Cursed", "rooftop_pit_cursed_albedo", os.path.join(R, "rooftop_pit_cursed_albedo_Xmas.png"))
swap_img("ST_Roof_Rooftop_Pit_Cursed", "rooftop_pit_cursed_emission", os.path.join(R, "rooftop_pit_cursed_emission_Xmas.png"))
# the floor's purple crack glow is Halloween only
for nd in D.materials["ST_Roof_Rooftop_Cursed"].node_tree.nodes:
    if nd.type == "BSDF_PRINCIPLED":
        nd.inputs["Emission Strength"].default_value = 0.0
log("rooftop textures -> Christmas")


# ---------------------------------------------------------------- 4. snow on top (walls, background, tree)
def snow_on_top(mat_name, start=0.55, full=0.8, col=SNOW_COL, noise_scale=None):
    m = D.materials.get(mat_name)
    if not m:
        log("!! no material", mat_name)
        return
    nt = m.node_tree
    for bs in [n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"]:
        inp = bs.inputs["Base Color"]
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(geo.outputs["Normal"], sep.inputs[0])
        mr = nt.nodes.new("ShaderNodeMapRange")
        mr.inputs["From Min"].default_value = start
        mr.inputs["From Max"].default_value = full
        nt.links.new(sep.outputs["Z"], mr.inputs["Value"])
        fac = mr.outputs["Result"]
        if noise_scale:
            nz = nt.nodes.new("ShaderNodeTexNoise")
            nz.inputs["Scale"].default_value = noise_scale
            mul = nt.nodes.new("ShaderNodeMath")
            mul.operation = "MULTIPLY"
            mr2 = nt.nodes.new("ShaderNodeMapRange")
            mr2.inputs["From Min"].default_value = 0.35
            mr2.inputs["From Max"].default_value = 0.6
            nt.links.new(nz.outputs["Fac"], mr2.inputs["Value"])
            nt.links.new(fac, mul.inputs[0])
            nt.links.new(mr2.outputs["Result"], mul.inputs[1])
            fac = mul.outputs[0]
        mix = nt.nodes.new("ShaderNodeMix")
        mix.data_type = "RGBA"
        if inp.is_linked:
            nt.links.new(inp.links[0].from_socket, mix.inputs["A"])
        else:
            mix.inputs["A"].default_value = inp.default_value
        mix.inputs["B"].default_value = (*col, 1.0)
        nt.links.new(fac, mix.inputs["Factor"])
        nt.links.new(mix.outputs["Result"], inp)
        # snow is rough
        r = bs.inputs["Roughness"]
        if not r.is_linked:
            r.default_value = max(r.default_value, 0.5)


snow_on_top("ST_Roof_Rooftop_Wall", 0.6, 0.85, noise_scale=6.0)
for mn in ("BG2_Ground", "BG2_Hill_Rock", "BG2_Path", "BG2_DeadGrass", "BG2_Castle_Roof", "BG2_Castle_Stone",
           "BG2_DeadTree"):
    snow_on_top(mn, 0.45, 0.75, noise_scale=3.0)
log("snow on tops")

# tree: green leaves with snow
lm = D.materials["ST_Pumpkin_Leaves_Mat"]
nt = lm.node_tree
bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
inp = bs.inputs["Base Color"]
hs = nt.nodes.new("ShaderNodeHueSaturation")
hs.inputs["Hue"].default_value = 0.5 + LEAF_HUE
hs.inputs["Saturation"].default_value = 0.9
hs.inputs["Value"].default_value = 0.75
nt.links.new(inp.links[0].from_socket, hs.inputs["Color"])
nt.links.new(hs.outputs["Color"], inp)
# the leaves glow from their own texture (tree_glow): that glow must turn green too, and softer
nt.links.new(hs.outputs["Color"], bs.inputs["Emission Color"])
bs.inputs["Emission Strength"].default_value = LEAF_GLOW
snow_on_top("ST_Pumpkin_Leaves_Mat", 0.5, 0.8, noise_scale=8.0)
log("tree leaves -> green + snow")

# ---------------------------------------------------------------- 5. embers -> snowfall
em = D.materials["V6_Ember_Mat"]
for nd in em.node_tree.nodes:
    if nd.type == "EMISSION":
        nd.inputs["Color"].default_value = (*FLAKE_COL, 1.0)
        nd.inputs["Strength"].default_value = FLAKE_STRENGTH
src = OBJ["V6_Ember_0"]
coll = src.users_collection[0]
knight_head = Vector((-0.27, 0.13, 0.42))
made = 0
while made < FLAKES:
    p = Vector((rnd.uniform(-2.2, 2.0), rnd.uniform(-3.0, 1.3), rnd.uniform(0.04, 1.9)))
    if (p - knight_head).length < 0.32:
        continue
    o = D.objects.new("XS_Art_Flake_%d" % made, src.data)
    coll.objects.link(o)
    o.location = p
    s = rnd.uniform(0.45, 1.1)
    o.scale = (s * src.scale.x, s * src.scale.y, s * src.scale.z)
    made += 1
log("snowfall:", 70 + FLAKES, "flakes")

# ---------------------------------------------------------------- 6. fairy lights on the wall tops
# Bulbs only (no wire), along the wall tops as the main camera sees them: scan each screen column down from the top
# until the first thing hit; when it is the rooftop wall, a bulb goes just under that top edge.
def wall_lights():
    roof = {"ST_Roof_Rooftop_Base_Z_Battlements", "ST_Roof_Rooftop_Base_Z.001"}
    cam = MAIN_CAM
    SC.render.resolution_x, SC.render.resolution_y = int(cam["steam_w"]), int(cam["steam_h"])
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    tr, br, bl, tl = [cam.matrix_world @ v for v in cam.data.view_frame(scene=SC)]
    o = cam.matrix_world.translation
    mats = []
    for i, c in enumerate(BULB_COLS):
        m = D.materials.new("XS_Art_Bulb_%d" % i)
        m.use_nodes = True
        nt = m.node_tree
        nt.nodes.clear()
        e = nt.nodes.new("ShaderNodeEmission")
        e.inputs["Color"].default_value = (*c, 1)
        e.inputs["Strength"].default_value = BULB_STRENGTH
        out = nt.nodes.new("ShaderNodeOutputMaterial")
        nt.links.new(e.outputs[0], out.inputs[0])
        mats.append(m)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=BULB_R)
    proto = bpy.context.active_object
    proto_me = proto.data
    D.objects.remove(proto)
    coll = D.collections.get("XS_Art_Lights") or D.collections.new("XS_Art_Lights")
    if coll.name not in SC.collection.children:
        SC.collection.children.link(coll)
    pts = []
    hits = {}
    ncol = BULB_COLUMNS
    for k in range(ncol + 1):
        sx = k / ncol
        top = tl + (tr - tl) * sx
        bot = bl + (br - bl) * sx
        for j in range(160):
            sy = j / 159 * 0.75                              # top 75 % of the frame
            p = top + (bot - top) * sy
            d = (p - o).normalized()
            start = o
            for _ in range(40):  # see through haze boxes, flakes, sparks and anything that does not render
                hit, loc, nor, idx, ob, _m = SC.ray_cast(dg, start, d)
                if not hit or not (ob.hide_render or ob.name.startswith(SEE_THROUGH)):
                    break
                start = loc + d * 1e-4
            if not hit:
                continue
            if ob.name in roof and abs(nor.z) >= 0.5 and loc.z > 0.12:
                continue                                      # a wall's top face: go on down to its front face
            if ob.name in roof and abs(nor.z) < 0.5 and loc.z > 0.12:
                pts.append(loc - d * 0.004 + Vector((0, 0, -BULB_DROP)))
                break
            hits[ob.name] = hits.get(ob.name, 0) + 1          # sky, background, boss...: go on down
    n = 0
    last = None
    for p in pts:
        if last is not None and (p - last).length < BULB_GAP:
            continue
        b = D.objects.new("XS_Art_Bulb_%d" % n, proto_me.copy())
        b.data.materials.append(mats[n % len(mats)])
        b.location = p
        coll.objects.link(b)
        last = p
        n += 1
    log("wall lights:", n, "bulbs; passed over", sorted(hits.items(), key=lambda kv: -kv[1])[:8])


BULB_COLS = [(1.0, 0.12, 0.08), (0.15, 1.0, 0.25), (0.2, 0.45, 1.0), (1.0, 0.75, 0.15)]
BULB_STRENGTH = 22.0
BULB_R = 0.011
BULB_DROP = 0.012       # under the top edge
BULB_GAP = 0.05         # bulb spacing (scene units; the knight is about 0.5 tall)
BULB_COLUMNS = 900
wall_lights()

# the boss's warm under-light was for a glowing pumpkin: make it cold, like snow light
for n, col, k in (("V6_Boss_Under", (0.55, 0.7, 1.0), 0.6), ("ST_Boss_Face_Light", (0.6, 0.75, 1.0), 0.3)):
    li = OBJ.get(n)
    if li and li.type == "LIGHT":
        li.data.color = col
        li.data.energy *= k

for img in D.images:
    if img.filepath and not img.packed_file:
        try:
            img.filepath = bpy.path.relpath(img.filepath, start=ART)
        except ValueError:
            pass
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND, relative_remap=True, copy=False)
log("SAVED", OUT_BLEND)

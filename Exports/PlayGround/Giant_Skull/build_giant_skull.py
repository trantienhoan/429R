"""Builds the new Giant Skull (PlayGround haunted prop) from the user's own models, 2026-12-08.

The old Giant_Skull (play_ground_z.blend) was a tipped-back orange blob (its eyes looked 30 deg up at the sky) with its
crossbones sticking out under it like legs, in the slime material. This remodels the user's cracked bone skull
(Assets/Models/Livingroom_Stuffs/Skull_2.fbx, Bedroom_Set_1 atlas) into a giant one that sits upright on its own
resting face, with the old Bone_Fuel bone (two copies) as crossbones lying flat under it, and glowing eyes that take
the old skull's painted eye glow (Giant_Slime_Mat's atlas, so the glow is the same as before).

Builds (nothing is written into Assets unless --to-assets is given; the default writes the FBX files to fbx_stage/):
  Giant_Skull.fbx          the giant (2 materials: Bedroom_Furniture_Set1 = skull + bones, Giant_Skull_Eyes = eyes)
                           pivot = on the ground under the middle; face looks along Blender -Y (= Unity +Z)
  Giant_Skull_Collider.fbx the skull alone (no bones) for the MeshCollider (convex), so the bones lying on the ground
                           don't make a wide invisible ramp
  Giant_Skull_Mini.fbx     the small skull it leaves behind when broken (the 'bush' that grows back into the giant)
  Giant_Skul_Drop.fbx      11 break pieces, same object names as the old ones (Giant_Skul_Drop_cell .. .010):
                           cell..cell.004 = the user's Skull_drop pieces, .005/.006 = the eyes, .007-.010 = bone halves
  Bone_Fuel.fbx            the dropped bone (cauldron fuel), same shape, now bone-coloured (UVs onto the bone patch)
Paint: none. Skull pieces keep the user's own UVs; bones + caps get a small bone-coloured patch of the same atlas (the
top of the skull's own island); eyes map onto the old skull's eye glow in Flying_Slime_Emission.png.
Saves its OWN file Giant_Skull_Remodel.blend next to this script (never the user's .blend files).

Run: blender -b --factory-startup --python Exports/PlayGround/Giant_Skull/build_giant_skull.py [-- --to-assets]
"""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
A = lambda p: os.path.join(REPO, *p.split("/"))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
TO_ASSETS = "--to-assets" in ARGS
STAGE = os.path.join(HERE, "fbx_stage")
PICS = os.path.join(HERE, "pics")
os.makedirs(STAGE, exist_ok=True); os.makedirs(PICS, exist_ok=True)

ALBEDO = A("Assets/M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png")
SLIME_BASE = A("Assets/M_Textures/Flying_Slime/Giant_Slime_Base.png")
SLIME_EMIS = A("Assets/M_Textures/Flying_Slime/Flying_Slime_Emission.png")

# ---- sizes (metres) ----
GIANT_LEN = 1.55        # skull front-to-back
MINI_LEN = 0.55
BONE_LEN = 2.15         # each crossbone, giant
BONE_KNOB = 0.42        # knob width, giant (the bone's thickest side)
BONE_SINK = 0.05        # bones pushed this far into the ground so they lie, not hover
BONE_ANGLE = 45.0       # each bone this far off the front-back line
BONE_BACK = 0.12        # the crossing sits this far behind the skull's middle
EYE_R = 0.085           # eye glow radius, for a skull 1 long (both eyes the same, mirrored)
EYE_DEPTH = 0.5         # eye glow depth vs its radius
EYE_IN = 0.45           # how far (of its depth) the glow sits inside the socket
SHARP = 80.0            # edges sharper than this stay hard, the rest is smooth

for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob)


def log(*a):
    print("GS", *a)


def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    meshes = []
    for o in new:
        if o.type == "MESH":
            mw = o.matrix_world.copy()
            o.parent = None
            o.matrix_world = Matrix.Identity(4)
            o.data.transform(mw)
            name_uv(o)
            meshes.append(o)
    for o in new:
        if o.type != "MESH":
            bpy.data.objects.remove(o)
    return meshes


def append_obj(blend, name):
    with bpy.data.libraries.load(blend, link=False) as (src, dst):
        dst.objects = [name]
    o = dst.objects[0]                     # the mesh as authored round its own pivot (what its FBX held)
    bpy.context.scene.collection.objects.link(o)
    o.parent = None
    o.matrix_world = Matrix.Identity(4)
    o.name = "_src_" + name; o.data.name = "_src_" + name   # Unity names meshes after the mesh data: keep ours free
    name_uv(o)
    return o


def name_uv(o):
    if o.data.uv_layers:
        o.data.uv_layers[0].name = "UVMap"   # one name, so merged pieces share one UV layer


def verts(o):
    return np.array([tuple(v.co) for v in o.data.vertices])


def image_px(path):
    img = bpy.data.images.load(path, check_existing=True)
    w, h = img.size
    return img, np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)


def sample(px, uv):
    h, w = px.shape[:2]
    x = int(np.clip(uv[0] % 1.0, 0, 0.99999) * w); y = int(np.clip(uv[1] % 1.0, 0, 0.99999) * h)
    return px[y, x]


# ---------------------------------------------------------------- the user's skull, upright, face -> -Y
skull = import_fbx(A("Assets/Models/Livingroom_Stuffs/Skull_2.fbx"))[0]
drops = sorted(import_fbx(A("Assets/Models/Bedroom_Stuffs/Furniture_Drops/Skull_drop.fbx")), key=lambda o: o.name)
V = verts(skull)
lo, hi = V.min(0), V.max(0)
low = V[V[:, 2] < lo[2] + 0.03]
face_plus_x = low[:, 0].mean() > (lo[0] + hi[0]) / 2          # the teeth end is the face
turn = Matrix.Rotation(math.radians(-90 if face_plus_x else 90), 4, "Z")
Vt = np.array([tuple(turn @ Vector(p)) for p in V])
# rest on the convex hull face nearest 'down' that holds the middle (a real resting pose, not a guess)
bm = bmesh.new()
for p in Vt:
    bm.verts.new(tuple(p))
bmesh.ops.convex_hull(bm, input=bm.verts)
bm.faces.ensure_lookup_table(); bm.normal_update()
com = Vector(Vt.mean(0)); down = Vector((0, 0, -1)); rest = None
for f in bm.faces:
    n = f.normal
    p = com - n * (com - f.verts[0].co).dot(n)
    inside = all(((f.verts[(i + 1) % len(f.verts)].co - f.verts[i].co).cross(p - f.verts[i].co)).dot(n) >= -1e-6
                 for i in range(len(f.verts)))
    if inside and (rest is None or n.angle(down) < rest.angle(down)):
        rest = n.copy()
bm.free()
tilt = rest.rotation_difference(down).to_matrix().to_4x4()
log("face end", "+X" if face_plus_x else "-X", "rest tilt %.1f deg" % math.degrees(rest.angle(down)))
base = tilt @ turn
Vb = np.array([tuple(base @ Vector(p)) for p in V])
blo, bhi = Vb.min(0), Vb.max(0)
length0 = bhi[1] - blo[1]


def skull_matrix(length):
    s = length / length0
    centre = Vector(((blo[0] + bhi[0]) / 2, (blo[1] + bhi[1]) / 2, blo[2]))
    return Matrix.Diagonal((s, s, s, 1)) @ Matrix.Translation(-centre) @ base


# ---------------------------------------------------------------- textures, patches
albedo_img, albedo = image_px(ALBEDO)
emis_img, emis = image_px(SLIME_EMIS)
uvl = skull.data.uv_layers.active.data
me = skull.data
Vg = np.array([tuple(skull_matrix(1.0) @ v.co) for v in me.vertices])   # unit-length skull, for picking parts
H0 = Vg[:, 2].max(); W0 = Vg[:, 0].max() - Vg[:, 0].min()
lum = lambda c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]

face_info = []
for f in me.polygons:
    c = Vg[list(f.vertices)].mean(0)
    uv = np.mean([tuple(uvl[l].uv) for l in f.loop_indices], 0)
    pts = Vg[list(f.vertices)]
    n = Vector(np.cross(pts[1] - pts[0], pts[2] - pts[0]).tolist()).normalized()
    if n.dot(Vector(c.tolist()) - Vector((0, 0, H0 / 2))) < 0:
        n = -n
    face_info.append((f.index, c, n, uv, lum(sample(albedo, uv)), f.area))

# bone patch: the biggest-in-UV top-of-head face of ordinary brightness; a small square inside it
tops = [fi for fi in face_info if fi[2].z > 0.75]
med = float(np.median([fi[4] for fi in tops]))
best = None
for fi in tops:
    f = me.polygons[fi[0]]
    uvs = np.array([tuple(uvl[l].uv) for l in f.loop_indices]); cu = uvs.mean(0)
    inr = min(abs(np.cross(uvs[(i + 1) % len(uvs)] - uvs[i], cu - uvs[i])) / max(1e-9, np.linalg.norm(uvs[(i + 1) % len(uvs)] - uvs[i]))
              for i in range(len(uvs)))
    score = inr - abs(fi[4] - med) * 0.05
    if best is None or score > best[0]:
        best = (score, cu, inr, fi[4])
BONE_UV_C, BONE_UV_R = best[1], best[2] * 0.55
log("bone patch uv", np.round(BONE_UV_C, 4), "half-size %.4f" % BONE_UV_R, "lum %.3f (head median %.3f)" % (best[3], med))

# eye sockets: dark front faces in the upper half, left and right
front = [fi for fi in face_info if fi[2].y < -0.35 and 0.42 * H0 < fi[1][2] < 0.88 * H0 and abs(fi[1][0]) > 0.04 * W0]
flum = np.array([fi[4] for fi in front])
cut = np.percentile(flum, 35)
sockets = []
for side in (-1, 1):
    fs = [fi for fi in front if fi[4] <= cut and np.sign(fi[1][0]) == side]
    a = np.array([fi[5] for fi in fs]); C = np.array([fi[1] for fi in fs])
    c = (C * a[:, None]).sum(0) / a.sum()
    n = Vector(np.sum([np.array(fi[2]) * fi[5] for fi in fs], 0).tolist()).normalized()
    r = math.sqrt(a.sum() / math.pi)
    sockets.append((c, n, r))
    log("socket found", side, "centre", np.round(c, 3), "normal", tuple(round(x, 2) for x in n), "r %.3f" % r, "faces", len(fs))
# the two found sockets differ a little (paint, not shape): use their mirrored average, one size for both
mc = np.array([(abs(sockets[0][0][0]) + abs(sockets[1][0][0])) / 2, (sockets[0][0][1] + sockets[1][0][1]) / 2,
               (sockets[0][0][2] + sockets[1][0][2]) / 2])
mn = Vector(((abs(sockets[0][1].x) + abs(sockets[1][1].x)) / 2, (sockets[0][1].y + sockets[1][1].y) / 2, 0)).normalized()
sockets = [(mc * [side, 1, 1], Vector((mn.x * side, mn.y, 0)).normalized(), EYE_R) for side in (-1, 1)]
log("eyes at", [tuple(np.round(c, 3)) for c, n, r in sockets], "normal", tuple(round(x, 2) for x in mn), "r", EYE_R)

# old eye glow: brightest emission texel among the old skull's eye UVs, and the glow's radius in UV
old = append_obj(A("Assets/Blender/play_ground_z.blend"), "Giant_Skull")
ouv = old.data.uv_layers.active.data
eye_uvs = []
for f in old.data.polygons:
    u = np.mean([tuple(ouv[l].uv) for l in f.loop_indices], 0)
    if sample(emis, u)[:3].max() > 0.3:
        eye_uvs += [tuple(ouv[l].uv) for l in f.loop_indices]
eye_uvs = np.array(eye_uvs)
hE, wE = emis.shape[:2]
x0, y0 = (eye_uvs.min(0) * [wE, hE]).astype(int); x1, y1 = (eye_uvs.max(0) * [wE, hE]).astype(int)
win = emis[y0:y1 + 1, x0:x1 + 1, :3].max(-1)
yy, xx = np.unravel_index(np.argmax(win), win.shape)
GLOW_C = np.array([(x0 + xx + 0.5) / wE, (y0 + yy + 0.5) / hE])
peak = win.max(); rad = 1
while rad < 200:
    ring = [emis[int(np.clip(y0 + yy + rad * math.sin(t), 0, hE - 1)), int(np.clip(x0 + xx + rad * math.cos(t), 0, wE - 1)), :3].max()
            for t in np.linspace(0, 2 * math.pi, 24, endpoint=False)]
    if np.mean(ring) < 0.35 * peak:
        break
    rad += 1
GLOW_R = rad / wE
log("eye glow uv", np.round(GLOW_C, 4), "radius %.4f (%d px), peak %.2f" % (GLOW_R, rad, peak))
bpy.data.objects.remove(old)

# ---------------------------------------------------------------- materials (names = the FBX slots)
def make_mat(name, base, emission=None, strength=1.6):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = base
    nt.links.new(t.outputs[0], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8
    if emission is not None:
        e = nt.nodes.new("ShaderNodeTexImage"); e.image = emission
        nt.links.new(e.outputs[0], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = strength
    return m


slime_img, _ = image_px(SLIME_BASE)
MAT_BONE = make_mat("Bedroom_Furniture_Set1", albedo_img)
MAT_EYE = make_mat("Giant_Skull_Eyes", slime_img, emis_img)


# ---------------------------------------------------------------- builders
def new_obj(name, bm, mats):
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        e.smooth = not (e.is_manifold and e.calc_face_angle(0.0) > math.radians(SHARP))
    m = bpy.data.meshes.new(name)
    bm.to_mesh(m); bm.free()
    for mt in mats:
        m.materials.append(mt)
    o = bpy.data.objects.new(name, m)
    bpy.context.scene.collection.objects.link(o)
    return o


def bm_from(o, matrix, mat_index=0):
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts)
    if matrix.determinant() < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    for f in bm.faces:
        f.material_index = mat_index
    return bm


def merge(dst, src):
    """Appends bmesh src into dst (keeps UVs by layer name 'UVMap' / the first layer)."""
    tmp = bpy.data.meshes.new("_claude_tmp"); src.to_mesh(tmp); src.free()
    dst.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)


def eye_bm(centre, normal, r, mat_index):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=10, radius=1.0)
    uv = bm.loops.layers.uv.new("UVMap")
    depth = r * EYE_DEPTH
    for v in bm.verts:
        v.co = Vector((v.co.x * r, v.co.y * depth, v.co.z * r))
    for f in bm.faces:
        f.material_index = mat_index
        f.smooth = True
        for l in f.loops:
            x, z = l.vert.co.x / r, l.vert.co.z / r
            l[uv].uv = (GLOW_C[0] + x * GLOW_R, GLOW_C[1] + z * GLOW_R)
    q = Vector((0, -1, 0)).rotation_difference(normal)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=q.to_matrix())
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector(centre) - normal * depth * EYE_IN)
    return bm


bone_src = append_obj(A("Assets/Blender/play_ground_z.blend"), "Bone_Fuel")
BV = verts(bone_src); bc = BV.mean(0)
w_, vecs = np.linalg.eigh(np.cov((BV - bc).T))
axes = [Vector(vecs[:, i].tolist()) for i in (2, 1, 0)]         # long, middle, thin
to_local = Matrix((axes[0], axes[1], axes[2])).to_4x4() @ Matrix.Translation(-Vector(bc.tolist()))
BL = np.array([tuple(to_local @ Vector(p)) for p in BV])
bone_len0 = BL[:, 0].max() - BL[:, 0].min(); bone_wid0 = BL[:, 1].max() - BL[:, 1].min()
log("bone", "len %.3f wid %.3f thick %.3f" % (bone_len0, bone_wid0, BL[:, 2].max() - BL[:, 2].min()))


def bone_uv(bm):
    """All the bone's UVs into the bone patch, keeping their old layout shape."""
    uv = bm.loops.layers.uv.verify()
    U = np.array([tuple(l[uv].uv) for f in bm.faces for l in f.loops])
    ulo, uhi = U.min(0), U.max(0); span = max(1e-6, (uhi - ulo).max())
    for f in bm.faces:
        for l in f.loops:
            t = (np.array(tuple(l[uv].uv)) - (ulo + uhi) / 2) / span      # -0.5..0.5
            l[uv].uv = tuple(BONE_UV_C + t * 2 * BONE_UV_R * 0.95)


def bone_bm(length, knob, yaw_deg, at, sink, mat_index=0):
    s_len = length / bone_len0; s_w = knob / bone_wid0
    m = Matrix.Diagonal((s_len, s_w, s_w, 1)) @ to_local
    bm = bm_from(bone_src, m, mat_index)
    bone_uv(bm)
    zmin = min(v.co.z for v in bm.verts)
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(yaw_deg), 3, "Z"))
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((at[0], at[1], -zmin - sink)))
    return bm


def build_skull(name, length, bones=True, with_eyes=True):
    M = skull_matrix(length)
    s = length / 1.0
    bm = bm_from(skull, M, 0)
    if with_eyes:
        for c, n, r in sockets:
            merge(bm, eye_bm(Vector(c.tolist()) * s, n, r * s, 1))
    if bones:
        k = length / GIANT_LEN
        for yaw in (90 - BONE_ANGLE, 90 + BONE_ANGLE):
            merge(bm, bone_bm(BONE_LEN * k, BONE_KNOB * k, yaw, (0, BONE_BACK * k), BONE_SINK * k))
    o = new_obj(name, bm, [MAT_BONE, MAT_EYE])
    return o, M


giant, GM = build_skull("Giant_Skull", GIANT_LEN)
collider = new_obj("Giant_Skull_Collider", bm_from(skull, GM, 0), [MAT_BONE])
mini, _ = build_skull("Giant_Skull_Mini", MINI_LEN)
for o in (giant, collider, mini):
    V_ = verts(o)
    log(o.name, "size", np.round(V_.max(0) - V_.min(0), 3), "z %.3f..%.3f" % (V_[:, 2].min(), V_[:, 2].max()),
        "faces", len(o.data.polygons))

# ---------------------------------------------------------------- break pieces (old names)
cells = []
for i, d in enumerate(drops):                                   # the user's Skull_drop pieces
    cells.append((bm_from(d, GM, 0), 0.0))
for c, n, r in sockets:                                          # the eyes
    cells.append((eye_bm(Vector(c.tolist()) * GIANT_LEN, n, r * GIANT_LEN, 0), 0.0))
for yaw in (90 - BONE_ANGLE, 90 + BONE_ANGLE):                   # each bone in two
    full = bone_bm(BONE_LEN, BONE_KNOB, yaw, (0, BONE_BACK), BONE_SINK)
    axis = Vector((math.cos(math.radians(yaw)), math.sin(math.radians(yaw)), 0))
    mid = Vector((0, BONE_BACK, 0))
    for keep in (1, -1):
        bm = full.copy()
        geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        res = bmesh.ops.bisect_plane(bm, geom=geom, plane_co=mid, plane_no=axis, clear_inner=keep > 0, clear_outer=keep < 0)
        edges = [e for e in bm.edges if e.is_boundary]
        filled = bmesh.ops.holes_fill(bm, edges=edges, sides=0)
        log("bone half", yaw, keep, "open edges", len(edges), "caps", len(filled["faces"]))
        uv = bm.loops.layers.uv.verify()
        for f in filled["faces"]:
            for l in f.loops:
                l[uv].uv = tuple(BONE_UV_C)
        cells.append((bm, yaw))
    full.free()
names = ["Giant_Skul_Drop_cell"] + ["Giant_Skul_Drop_cell.%03d" % i for i in range(1, 11)]
assert len(cells) == 11, len(cells)
drop_objs = []
for nm, (bm, yaw), eye in zip(names, cells, [False] * 5 + [True] * 2 + [False] * 4):
    c = Vector(np.array([tuple(v.co) for v in bm.verts]).mean(0).tolist())
    bmesh.ops.translate(bm, verts=bm.verts, vec=-c)
    # a bone half lies along its own X (turned back by its yaw), so Unity's box collider fits it
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(-yaw), 3, "Z"))
    o = new_obj(nm, bm, [MAT_EYE if eye else MAT_BONE])
    o.location = c
    o.rotation_euler = (0.0, 0.0, math.radians(yaw))
    drop_objs.append(o)

# ---------------------------------------------------------------- bone fuel, same shape (own pivot), bone UVs
fuel_bm = bm_from(bone_src, Matrix.Identity(4), 0)
bone_uv(fuel_bm)
fuel = new_obj("Bone_Fuel", fuel_bm, [MAT_BONE])

# hide the sources
for o in [skull, bone_src] + drops:
    o.hide_set(True); o.hide_render = True

# lay things out for looking (export puts each at the origin)
mini.location = (2.2, 0, 0); collider.location = (0, 3.5, 0); fuel.location = (-2.0, 0, 0)
for o in drop_objs:
    o.location = o.location + Vector((0, -3.5, 0))

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Giant_Skull_Remodel.blend"), copy=True)
log("saved", os.path.join(HERE, "Giant_Skull_Remodel.blend"))


# ---------------------------------------------------------------- export (project FBX recipe)
def export(objs, fbx_name, keep_layout=False):
    out = A("Assets/Models/PlayGround/" + fbx_name) if TO_ASSETS else os.path.join(STAGE, fbx_name)
    if TO_ASSETS and fbx_name == "Giant_Skul_Drop.fbx":
        out = A("Assets/Models/Bedroom_Stuffs/Furniture_Drops/" + fbx_name)
    saved = [(o, o.location.copy()) for o in objs]
    for o in bpy.data.objects:
        o.select_set(False)
    for o in objs:
        if not keep_layout:
            o.location = (0, 0, 0)
        o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                             add_leaf_bones=False, bake_anim=False, path_mode="STRIP", use_custom_props=False)
    for o, loc in saved:
        o.location = loc; o.select_set(False)
    log("exported", out)


export([giant], "Giant_Skull.fbx")
export([collider], "Giant_Skull_Collider.fbx")
export([mini], "Giant_Skull_Mini.fbx")
export([fuel], "Bone_Fuel.fbx")
for o in drop_objs:
    o.location = o.location - Vector((0, -3.5, 0))
export(drop_objs, "Giant_Skul_Drop.fbx", keep_layout=True)
for o in drop_objs:
    o.location = o.location + Vector((0, -3.5, 0))

# ---------------------------------------------------------------- pictures
scn = bpy.context.scene
eng = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
for e in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "BLENDER_WORKBENCH"):
    if e in eng:
        scn.render.engine = e; break
world = bpy.data.worlds.new("_w"); scn.world = world; world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND"); bg.inputs[0].default_value = (0.05, 0.05, 0.07, 1); bg.inputs[1].default_value = 1.0
sun = bpy.data.objects.new("_sun", bpy.data.lights.new("_sun", "SUN")); scn.collection.objects.link(sun)
sun.data.energy = 3.0; sun.rotation_euler = (math.radians(50), 0, math.radians(-35))
fill = bpy.data.objects.new("_fill", bpy.data.lights.new("_fill", "SUN")); scn.collection.objects.link(fill)
fill.data.energy = 0.8; fill.rotation_euler = (math.radians(70), 0, math.radians(150))
bpy.ops.mesh.primitive_plane_add(size=30); ground = bpy.context.active_object
gm = bpy.data.materials.new("_ground"); gm.use_nodes = True
next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.08, 0.12, 0.07, 1)
ground.data.materials.append(gm)
cam = bpy.data.objects.new("_cam", bpy.data.cameras.new("_cam")); scn.collection.objects.link(cam); scn.camera = cam
scn.render.resolution_x = 900; scn.render.resolution_y = 700


def shot(name, target, direction, dist, lens=40):
    d = Vector(direction).normalized(); cam.data.lens = lens
    cam.location = Vector(target) + d * dist
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    scn.render.filepath = os.path.join(PICS, name + ".png")
    bpy.ops.render.render(write_still=True)


for o in [collider] + drop_objs:
    o.hide_render = True
shot("giant_front", (0, 0, 0.6), (0.25, -1, 0.35), 5.0)
shot("giant_side", (0, 0, 0.55), (1, 0.05, 0.12), 5.0)
shot("giant_back", (0, 0, 0.6), (-0.4, 1, 0.5), 5.0)
shot("giant_low", (0, 0, 0.45), (0.6, -1, 0.05), 4.6)
shot("mini_and_fuel", (0.1, 0, 0.3), (0.2, -1, 0.45), 6.5)
for o in drop_objs:
    o.hide_render = False
giant.hide_render = True; mini.hide_render = True; fuel.hide_render = True
shot("drop_cells", (0, -3.5, 0.5), (0.3, -1, 0.6), 5.5)
log("pictures", PICS)
log("DONE")

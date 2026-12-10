# Slime_Racer: the Snowman Bridge's slime racers as real slimes (user 2026-12-10: "make the slime racers look more like
# slimes, not pumpkins").
# A remodel of the user's own Flying_Slime (Assets/Models/Enemies/Flying_Slime.fbx, never written): the stem and the
# wings go, the user's eyes stay (moved onto the new surface, same UVs and atlas) and a small smile tube is added (its
# UVs all on one dark texel of the same atlas). The body is a new smooth sphere shaped into a jelly drop (flat puddle
# bottom with a soft lip, round dome on top) at the old body's size: the old body has the jack-o'-lantern mouth cut
# into it (a cavity), which left dents and folds when it was reshaped. Unity paints the body one colour (429/Slime Lit, no paint map), so the pumpkin mouth and the
# stem patch of the paint texture don't show.
# Run headless:  blender.exe -b --factory-startup --python build_slime_racer.py
# Writes Assets/Models/Bonus/Slime_Racer.fbx, its own Slime_Racer.blend and pictures next to this script.
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

HERE = "K:/Repository/429R/Exports/Special_Stages/Slime_Racer"
SRC = "K:/Repository/429R/Assets/Models/Enemies/Flying_Slime.fbx"
FBX_OUT = "K:/Repository/429R/Assets/Models/Bonus/Slime_Racer.fbx"
PAINT = "K:/Repository/429R/Assets/M_Textures/Flying_Slime/Flying_Slime_Paint.png"
GLOW = "K:/Repository/429R/Assets/M_Textures/Flying_Slime/Flying_Slime_Emission.png"

# The drop's side, bottom middle to top middle, in body radii (r out, z up): flat bottom, a soft lip (widest low down,
# like a puddle), then a dome.
PROFILE = [(0.0, 0.0), (0.55, 0.0), (0.85, 0.0), (1.02, 0.03), (1.12, 0.08), (1.16, 0.15), (1.17, 0.30),
           (1.14, 0.50), (1.08, 0.72), (0.97, 0.94), (0.82, 1.14), (0.62, 1.31), (0.40, 1.44), (0.22, 1.52),
           (0.09, 1.565), (0.0, 1.58)]
LIP_END = 5             # PROFILE index where the bottom + lip end (the sphere's bottom cap maps onto them)
BOTTOM_CAP_DEG = 50.0   # the sphere's bottom cap (from its bottom pole) that becomes the flat bottom + lip
SMILE_BELOW_DEG = 23.0  # the smile's middle, this far below the eyes (degrees of the old sphere)
SMILE_HALF_DEG = 11.0   # half its width, round the body
SMILE_CURL_DEG = 4.5    # its ends this much higher
EYE_SCALE = 1.35        # the user's eyes, this much bigger...
EYE_IN = 0.82           # ...and this much closer to the middle (their angle round the body)
SMILE_R = 0.0055        # tube radius (model metres; the body is ~0.25 m across)


def log(*a):
    print("SLIME", *a)


bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC, use_custom_normals=False)
for name in ("Slime_Stem", "Slime_Wing_L", "Slime_Wing_R"):
    bpy.data.objects.remove(bpy.data.objects[name], do_unlink=True)
body = bpy.data.objects["Slime_Body"]
eyes = [bpy.data.objects["Slime_Eye_L"], bpy.data.objects["Slime_Eye_R"]]
parts = [body] + eyes

# Everything into world space (no parents, identity transforms).
worlds = {o: o.matrix_world.copy() for o in parts}
for o in parts:
    o.parent = None
for o in parts:
    o.data = o.data.copy()
    o.data.transform(worlds[o])
    o.matrix_world = Matrix.Identity(4)
for o in bpy.data.objects:
    if o not in parts:
        bpy.data.objects.remove(o, do_unlink=True)

# --- the body -----------------------------------------------------------------------------------------------------
bme = body.data
pts = [v.co.copy() for v in bme.vertices]
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
c = (lo + hi) * 0.5
R0 = sum((p - c).length for p in pts) / len(pts)
log("old body", tuple(round(x, 3) for x in lo), tuple(round(x, 3) for x in hi), "radius", round(R0, 4))


def theta_of(d):
    return math.acos(max(-1.0, min(1.0, -d.z)))  # 0 = bottom pole, pi = top


BINS = 24
sums, cnt = [0.0] * BINS, [0] * BINS
for p in pts:
    d = (p - c)
    b = min(BINS - 1, int(theta_of(d.normalized()) / math.pi * BINS))
    sums[b] += d.length
    cnt[b] += 1
ring = [sums[i] / cnt[i] if cnt[i] else None for i in range(BINS)]
for i in range(BINS):
    if ring[i] is None:
        near = [ring[j] for j in range(BINS) if ring[j] is not None]
        ring[i] = sum(near) / len(near)


def ring_radius(t):
    x = t / math.pi * BINS - 0.5
    i = max(0, min(BINS - 2, int(math.floor(x))))
    f = max(0.0, min(1.0, x - i))
    return ring[i] * (1 - f) + ring[i + 1] * f


# The profile, smoothed (Chaikin, ends kept) and measured along.
prof = [Vector(p) for p in PROFILE]
lip = prof[LIP_END].copy()
for _ in range(4):
    out = [prof[0]]
    for a, b in zip(prof, prof[1:]):
        out += [a.lerp(b, 0.25), a.lerp(b, 0.75)]
    out.append(prof[-1])
    prof = out
lens = [0.0]
for a, b in zip(prof, prof[1:]):
    lens.append(lens[-1] + (b - a).length)
total = lens[-1]
lip_i = min(range(len(prof)), key=lambda i: (prof[i] - lip).length)
fb = lens[lip_i] / total


def at(s):
    """Point (r, z) and outward normal on the profile at arc fraction s, in body radii."""
    L = max(0.0, min(1.0, s)) * total
    i = 0
    while i < len(lens) - 2 and lens[i + 1] < L:
        i += 1
    f = (L - lens[i]) / max(1e-9, lens[i + 1] - lens[i])
    p = prof[i].lerp(prof[i + 1], f)
    t = (prof[i + 1] - prof[i]).normalized()
    return p, Vector((t.y, -t.x))


def s_of(t):
    tb = math.radians(BOTTOM_CAP_DEG)
    if t <= tb:
        return fb * t / tb
    return fb + (1 - fb) * (t - tb) / (math.pi - tb)


def surface(t, phi, lift=0.0):
    """The new surface at old-sphere angles (t from the bottom, phi round): world point and normal."""
    p, n = at(s_of(t))
    ca, sa = math.cos(phi), math.sin(phi)
    pos = Vector((c.x + ca * p.x * R0, c.y + sa * p.x * R0, lo.z + p.y * R0))
    nrm = Vector((ca * n.x, sa * n.x, n.y)).normalized()
    return pos + nrm * lift, nrm


# A new smooth body (32 round, 24 up): each point goes to the drop at its own sphere angles.
old_mats = list(bme.materials)
old_body = bme  # kept for its UVs: the smile's dark texel is in its painted mouth
sphere = bpy.data.meshes.new("Slime_Racer_Body")
bm = bmesh.new()
bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=24, radius=1.0, calc_uvs=True)
for v in bm.verts:
    d = v.co.normalized()
    pos, nrm = surface(theta_of(d), math.atan2(d.y, d.x))
    v.co = pos
bm.to_mesh(sphere)
bm.free()
for m in old_mats:
    sphere.materials.append(m)
body.data = sphere
bme = sphere
bme.shade_smooth()

# --- the eyes: onto the new surface, turned with it ----------------------------------------------------------------
eye_t = []
for e in eyes:
    vs = [v.co for v in e.data.vertices]
    ec = sum(vs, Vector()) / len(vs)
    d = (ec - c).normalized()
    t, phi = theta_of(d), math.atan2(d.y, d.x)
    old = c + d * ring_radius(t)
    phi = -math.pi / 2 + (phi + math.pi / 2) * EYE_IN
    t += math.radians(3.0)
    eye_t.append((t, phi))
    new, n = surface(t, phi)
    q = d.rotation_difference(n)
    for v in e.data.vertices:
        v.co = new + q @ ((v.co - old) * EYE_SCALE)
    # Its front 3.5 mm proud of the smooth body (it sat in a dent of the old one).
    proud = max((v.co - new).dot(n) for v in e.data.vertices)
    for v in e.data.vertices:
        v.co += n * (0.0035 - proud)
    e.data.update()
    e.data.shade_smooth()
    try:
        e.data.set_sharp_from_angle(angle=math.radians(50))
    except Exception:
        pass
    log(e.name, "old centre", tuple(round(x, 3) for x in ec), "theta", round(math.degrees(t), 1), "phi", round(math.degrees(phi), 1))

# --- the smile: a small tube under the eyes, on one dark texel of the atlas ----------------------------------------
paint = bpy.data.images.load(PAINT)
glow = bpy.data.images.load(GLOW)
W, H = paint.size
px = list(paint.pixels)
gx = list(glow.pixels)


def texel(uv, img, data):
    w, h = img.size
    x = min(w - 1, max(0, int(uv.x % 1.0 * w)))
    y = min(h - 1, max(0, int(uv.y % 1.0 * h)))
    i = (y * w + x) * 4
    return data[i:i + 4]


def darkness(uv):
    """Mean brightness of the paint + glow over a 7x7 patch round uv (lower = a darker, flatter spot)."""
    tot = 0.0
    for dx in range(-3, 4):
        for dy in range(-3, 4):
            u = Vector((uv.x + dx / W, uv.y + dy / H))
            p = texel(u, paint, px)
            g = texel(u, glow, gx)
            tot += (p[0] + p[1] + p[2]) / 3 + 2 * (g[0] + g[1] + g[2]) / 3
    return tot / 49


best, best_uv = 9.0, None
for me_ in [old_body] + [e.data for e in eyes]:
    uvl = me_.uv_layers.active.data
    for i in range(0, len(uvl), 3):
        uv = uvl[i].uv.copy()
        dk = darkness(uv)
        if dk < best:
            best, best_uv = dk, uv
log("smile texel", tuple(round(x, 4) for x in best_uv), "darkness", round(best, 4))

t_mid = sum(t for t, _ in eye_t) / 2 - math.radians(SMILE_BELOW_DEG)
phi_mid = sum(p for _, p in eye_t) / 2
N = 13
path = []
for k in range(N):
    a = -1 + 2 * k / (N - 1)
    t = t_mid + math.radians(SMILE_CURL_DEG) * a * a
    phi = phi_mid + math.radians(SMILE_HALF_DEG) * a
    path.append(surface(t, phi, -SMILE_R * 0.35))

bm = bmesh.new()
SIDES = 8
rings = []
for k, (p, n) in enumerate(path):
    tan = (path[min(k + 1, N - 1)][0] - path[max(k - 1, 0)][0]).normalized()
    side = tan.cross(n).normalized()
    up = side.cross(tan).normalized()
    ringv = []
    for j in range(SIDES):
        a = 2 * math.pi * j / SIDES
        ringv.append(bm.verts.new(p + (side * math.cos(a) + up * math.sin(a)) * SMILE_R))
    rings.append(ringv)
for r0, r1 in zip(rings, rings[1:]):
    for j in range(SIDES):
        bm.faces.new((r0[j], r0[(j + 1) % SIDES], r1[(j + 1) % SIDES], r1[j]))
for k, ringv, sign in ((0, rings[0], -1), (N - 1, rings[-1], 1)):
    tan = (path[min(k + 1, N - 1)][0] - path[max(k - 1, 0)][0]).normalized()
    tip = bm.verts.new(path[k][0] + tan * sign * SMILE_R * 0.9)
    for j in range(SIDES):
        a, b = ringv[j], ringv[(j + 1) % SIDES]
        bm.faces.new((b, a, tip) if sign < 0 else (a, b, tip))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
mouth_me = bpy.data.meshes.new("Slime_Racer_Mouth")
bm.to_mesh(mouth_me)
bm.free()
mouth_me.materials.append(eyes[0].data.materials[0])
uvl = mouth_me.uv_layers.new(name="UVMap")
for l in uvl.data:
    l.uv = best_uv
mouth_me.shade_smooth()
mouth = bpy.data.objects.new("Slime_Mouth", mouth_me)
bpy.context.scene.collection.objects.link(mouth)
parts.append(mouth)

# --- origin at the bottom middle, names, save, export --------------------------------------------------------------
shift = Matrix.Translation(Vector((-c.x, -c.y, -lo.z)))
for o in parts:
    o.data.transform(shift)
body.data.name = "Slime_Racer_Body"
eyes[0].data.name = "Slime_Racer_Eye_L"
eyes[1].data.name = "Slime_Racer_Eye_R"
for o in parts:
    o.data.update()
allv = [v.co for o in parts for v in o.data.vertices]
log("new size", tuple(round(max(v[i] for v in allv) - min(v[i] for v in allv), 3) for i in range(3)),
    "body verts", len(body.data.vertices), "mouth verts", len(mouth_me.vertices))

os.makedirs(HERE, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=HERE + "/Slime_Racer.blend", check_existing=False)

for o in bpy.data.objects:
    o.select_set(o in parts)
bpy.context.view_layer.objects.active = body
bpy.ops.export_scene.fbx(filepath=FBX_OUT, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                         apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                         bake_space_transform=True, mesh_smooth_type="FACE", use_mesh_modifiers=True,
                         add_leaf_bones=False, bake_anim=False, path_mode="STRIP", use_custom_props=False)
log("exported", FBX_OUT)

# --- pictures: the body in a test colour, eyes and smile with the atlas --------------------------------------------
sc = bpy.context.scene
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "STUDIO"
sc.display.shading.color_type = "MATERIAL"
sc.render.resolution_x, sc.render.resolution_y = 600, 500
test = bpy.data.materials.new("_claude_test_body")
test.diffuse_color = (0.25, 0.55, 1.0, 1.0)
body.data.materials.clear()
body.data.materials.append(test)
dark = bpy.data.materials.new("_claude_test_dark")
dark.diffuse_color = (0.03, 0.02, 0.03, 1.0)
sc.display.shading.color_type = "TEXTURE"
glowm = bpy.data.materials.new("_claude_test_eye")
glowm.use_nodes = True
tex = glowm.node_tree.nodes.new("ShaderNodeTexImage")
tex.image = paint
paint.alpha_mode = "NONE"  # the alpha is the paint mask, not see-through
glowm.node_tree.links.new(tex.outputs[0], next(n for n in glowm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs[0])
glowm.node_tree.nodes.active = tex
for o in eyes + [mouth]:
    o.data.materials.clear()
    o.data.materials.append(glowm)
btex = bpy.data.images.new("_claude_blue", 4, 4)
btex.pixels = [0.25, 0.55, 1.0, 1.0] * 16
bt = test.node_tree.nodes.new("ShaderNodeTexImage") if test.use_nodes else None
test.use_nodes = True
bt = test.node_tree.nodes.new("ShaderNodeTexImage")
bt.image = btex
test.node_tree.nodes.active = bt
cam = bpy.data.objects.new("_claude_cam", bpy.data.cameras.new("_claude_cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.type = "ORTHO"
cam.data.ortho_scale = 0.42
mid = Vector((0, 0, 0.1))
for name, loc in (("front", (0, -2, 0.12)), ("side", (2, 0, 0.12)), ("three_q", (1.3, -1.5, 0.7))):
    cam.location = loc
    cam.rotation_euler = (mid - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = HERE + "/pic_" + name + ".png"
    bpy.ops.render.render(write_still=True)
log("done")

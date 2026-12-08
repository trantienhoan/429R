# The 3 Christmas paintings (user 2026-12-07: "Claude paints them"). The Halloween ones show a pumpkin being hit:
#   Picture_Hang_3 (the jigsaw painting): a slipper lands on it (squinting, tongue out)
#   Picture_Hang_2: a wooden club hits its top (big eyes, buck teeth, tongue)
#   Picture_Hang_1: a hammer smashes its top (angry glowing eyes)
# These show the game's snowball getting the same, built with the snowball helpers of xmas_models.py and rendered
# with a transparent background. compose_paintings.py paints the backgrounds and puts them in the atlas copy.
#   blender -b --python Exports/Xmas/tools/xmas_paintings.py [-- --shots 1,2,3]
# Writes Exports/Xmas/Pictures/paintings/subject_<n>.png. Opens an empty scene; saves no .blend.
import math
import os
import random
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SHOTS = [int(s) for s in (ARGS[ARGS.index("--shots") + 1] if "--shots" in ARGS else "1,2,3").split(",")]

src = open(os.path.join(HERE, "xmas_models.py"), encoding="utf-8").read()
src = src[: src.rindex("\nmain()")]  # the helpers only
sys.argv = [sys.argv[0], "--", "--parts", "none"]
NS = {"__name__": "xmas_models_helpers", "__file__": os.path.join(HERE, "xmas_models.py")}
exec(compile(src, "xmas_models.py", "exec"), NS)
for k in ("Body", "new_bm", "add_body", "add_box", "add_tube", "coal", "carrot", "merge_into", "surface_dir",
          "frame_at", "to_object", "collection", "cut_keep", "REPO"):
    globals()[k] = NS[k]

OUT = REPO + "/Exports/Xmas/Pictures/paintings"
UP = Vector((0, 0, 1))


# ------------------------------------------------------------------------------------------------ helpers
def rot_xyz(deg):
    return (Matrix.Rotation(math.radians(deg[2]), 4, "Z") @ Matrix.Rotation(math.radians(deg[1]), 4, "Y")
            @ Matrix.Rotation(math.radians(deg[0]), 4, "X"))


def place(tmp, rot_deg=(0, 0, 0), loc=(0, 0, 0), about=None, scale=1.0):
    """Scales and turns tmp around About (default: the origin), then moves it by Loc."""
    about = Vector(about) if about is not None else Vector((0, 0, 0))
    M = (Matrix.Translation(about + Vector(loc)) @ rot_xyz(rot_deg) @ Matrix.Scale(scale, 4)
         @ Matrix.Translation(-about))
    bmesh.ops.transform(tmp, matrix=M, verts=tmp.verts[:])
    return tmp


def centroid(tmp):
    return sum((v.co for v in tmp.verts), Vector()) / max(1, len(tmp.verts))


def on_surface(bm, body, yaw, pitch, build, lift=0.0, twist=0.0, rot=(0, 0, 0)):
    """Builds a part in the surface frame at (yaw, pitch): x = viewer's right, y = up along the surface, z = out."""
    d = surface_dir(yaw, pitch)
    p = body.shape(d)
    n = body.normal(d)
    F = frame_at(p, n, twist).to_4x4()
    tmp = new_bm()
    build(tmp)
    bmesh.ops.transform(tmp, matrix=Matrix.Translation(p + n * lift) @ F @ rot_xyz(rot), verts=tmp.verts[:])
    merge_into(bm, tmp)
    tmp.free()
    return p, n


def oval(c, r, sw, cuts=3, lump=0.0, seed=1):
    sw = EXTRA[sw][0] if sw in EXTRA else sw  # a hand-coloured swatch is built on its stand-in
    return lambda tmp: add_body(tmp, Body(Vector(c), Vector(r), lump=lump, seed=seed), cuts=cuts, sw=sw)


def head_body(r, seed, flat=0.86):
    return Body(Vector((0, 0, 0)), Vector(r), lump=0.03, seed=seed, flat=flat)


def broken_head(bm, body, planes, strips, cuts=6):
    """The head with its top cut off by Planes [(co, no)] (SNOW_IN cut faces, a jagged edge when two) and the cap of
    the first plane broken into strips that fly away: strips = [(move, turn deg)], left to right along the cut."""
    main = new_bm()
    add_body(main, body, cuts=cuts)
    for co, no in planes:
        cut_keep(main, Vector(co), Vector(no).normalized())
    merge_into(bm, main)
    main.free()
    co, no = Vector(planes[0][0]), Vector(planes[0][1]).normalized()
    cap = new_bm()
    add_body(cap, body, cuts=cuts + 2)
    cut_keep(cap, co, -no)
    X = Vector((1, 0, 0))
    axis = (X - no * X.dot(no)).normalized()  # along the cut, viewer's left to right
    c0 = centroid(cap)
    xs = [(v.co - c0).dot(axis) for v in cap.verts]
    lo, hi = min(xs), max(xs)
    n = len(strips)
    for k, (move, turn) in enumerate(strips):
        piece = new_bm()
        merge_into(piece, cap)
        a = lo + (hi - lo) * k / n
        b = lo + (hi - lo) * (k + 1) / n
        if k > 0:
            cut_keep(piece, c0 + axis * a, -axis)
        if k < n - 1:
            cut_keep(piece, c0 + axis * b, axis)
        if piece.verts:
            place(piece, turn, move, about=centroid(piece))
            merge_into(bm, piece)
        piece.free()
    cap.free()


def chunks(bm, centre, n, spread, size, seed, up=0.4, back=0.3, side=1.0, sw="SNOW"):
    """Snow chunks flying out of a hit: lumpy bits around Centre, bigger ones closer."""
    rnd = random.Random(seed)
    for i in range(n):
        d = Vector((rnd.uniform(-1, 1) * side, rnd.uniform(-0.7, back), rnd.uniform(-0.35, 1) + up)).normalized()
        t = 0.35 + 0.65 * rnd.random()
        r = size * (1.25 - 0.7 * t) * rnd.uniform(0.7, 1.15)
        c = Vector(centre) + d * spread * t
        add_body(bm, Body(c, Vector((r, r * rnd.uniform(0.65, 1.0), r * rnd.uniform(0.6, 0.95))), lump=0.28,
                          seed=seed * 31 + i), cuts=1, sw=sw)


def big_chunks(bm, spots, seed):
    """Big broken-off lumps of the head: spots = [(x, y, z, size)]."""
    rnd = random.Random(seed)
    for i, (x, y, z, r) in enumerate(spots):
        piece = new_bm()
        add_body(piece, Body(Vector((0, 0, 0)), Vector((r * 1.25, r * 0.9, r * 0.8)), lump=0.22, seed=seed * 7 + i),
                 cuts=2)
        cut_keep(piece, Vector((0, 0, -r * 0.25)), Vector((rnd.uniform(-0.4, 0.4), rnd.uniform(-0.3, 0.3), -1)))
        place(piece, (rnd.uniform(-40, 40), rnd.uniform(-40, 40), rnd.uniform(0, 360)), (x, y, z))
        merge_into(bm, piece)
        piece.free()


def ground_chunks(bm, body, n, seed, ring=(0.30, 0.52), size=0.04, front=True):
    rnd = random.Random(seed)
    z0 = body.zmin
    for i in range(n):
        a = math.radians(rnd.uniform(-170, -10) if front else rnd.uniform(0, 360))
        rr = rnd.uniform(*ring)
        r = size * rnd.uniform(0.5, 1.2)
        c = Vector((math.cos(a) * rr * 1.25, math.sin(a) * rr, z0 + r * 0.55))
        add_body(bm, Body(c, Vector((r * 1.2, r, r * 0.7)), lump=0.3, seed=seed * 17 + i), cuts=1)


def chevron(bm, body, yaw, pitch, points_right, size=(0.072, 0.019, 0.03), rnd=None):
    """A squinting eye: two coal bars meeting in a point (">" when points_right)."""
    half = 0.5 * math.degrees(size[0] / 0.3)
    dx, dy = half * math.cos(math.radians(25)), half * math.sin(math.radians(25))
    s = 1 if points_right else -1
    tip_yaw = yaw + s * dx
    for up in (1, -1):
        tw = -25 * up * s
        coal(bm, body, tip_yaw - s * dx, pitch + up * dy, size, twist=tw, rnd=rnd)


# ------------------------------------------------------------------------------------------------ props
def slipper(bm):
    """A red house slipper with a white fluffy cuff, toes along +X, sole at z = 0."""
    add_body(bm, Body(Vector((0, 0, 0)), Vector((0.17, 0.07, 0.022)), lump=0.0, seed=5, flat=0.5, flat_top=0.5),
             cuts=4, sw="CREAM")
    dome = new_bm()
    add_body(dome, Body(Vector((0.045, 0, 0.012)), Vector((0.12, 0.072, 0.07)), lump=0.0, seed=6), cuts=5, sw="RED")
    cut_keep(dome, Vector((0, 0, 0.006)), Vector((0, 0, -1)), cap_sw="RED")
    cut_keep(dome, Vector((-0.03, 0, 0)), Vector((-1, 0, 0.35)), cap_sw="MOUTH")  # the opening
    merge_into(bm, dome)
    dome.free()
    pts, rads = [], []
    for k in range(9):
        a = math.pi * k / 8
        pts.append(Vector((-0.03 + 0.016 * math.sin(a), 0.064 * math.cos(a), 0.01 + 0.05 * math.sin(a))))
        rads.append(0.017)
    add_tube(bm, pts, rads, "WHITE", sides=6)
    add_body(bm, Body(Vector((0.105, 0, 0.068)), Vector((0.03, 0.03, 0.028)), lump=0.15, seed=8), cuts=2, sw="WHITE")


def club(bm, start, end, r0, r1, seed=4):
    """A knobbly wooden club from Start (grip) to End (the round, cut end)."""
    start, end = Vector(start), Vector(end)
    axis = (end - start)
    side = axis.cross(UP).normalized()
    pts, rads = [], []
    for k in range(7):
        t = k / 6
        wob = math.sin(t * 7.0 + seed) * 0.012 * (1 - t)
        pts.append(start + axis * t + side * wob)
        rads.append(r0 + (r1 - r0) * t ** 0.8)
    add_tube(bm, pts, rads, "WOOD", sides=8)
    dirn = axis.normalized()
    add_tube(bm, [end - dirn * 0.004, end + dirn * 0.012], [r1 * 0.86, r1 * 0.8], "CREAM", sides=8)
    rnd = random.Random(seed)
    for k in range(3):
        t = 0.35 + 0.18 * k
        a = rnd.uniform(0, 6.28)
        q = side * math.cos(a) + dirn.cross(side) * math.sin(a)
        p = start + axis * t + q * (r0 + (r1 - r0) * t ** 0.8) * 0.9
        add_body(bm, Body(p, Vector((0.022, 0.022, 0.022)), lump=0.1, seed=seed + k), cuts=1, sw="BARK")


def hammer(bm):
    """A sledgehammer: a hexagonal iron head across Z at the origin, the handle along -X."""
    add_tube(bm, [Vector((0, 0, -0.135)), Vector((0, 0, 0.135))], [0.088, 0.088], "SILVER", sides=6)
    add_tube(bm, [Vector((0, 0, -0.15)), Vector((0, 0, -0.135))], [0.072, 0.088], "SILVER", sides=6)
    add_tube(bm, [Vector((0, 0, 0.135)), Vector((0, 0, 0.15))], [0.088, 0.072], "SILVER", sides=6)
    add_tube(bm, [Vector((-0.05, 0, 0)), Vector((-0.5, 0, 0.004)), Vector((-1.0, 0, 0.0))], [0.034, 0.032, 0.036],
             "WOOD", sides=8)


# ------------------------------------------------------------------------------------------------ the 3 scenes
# Each returns (objects, marks): marks are 3D points the 2D step needs (impact, glows, the head's base).
def build_1(coll):
    """Picture_Hang_3: the slipper. Squinting eyes, mouth open, tongue out, snow flying off the top."""
    rnd = random.Random(1)
    bm = new_bm()
    body = head_body((0.31, 0.30, 0.265), 41, flat=0.84)
    add_body(bm, body, cuts=6)
    chevron(bm, body, -18, 16, True, rnd=rnd)
    chevron(bm, body, 18, 16, False, rnd=rnd)
    carrot(bm, body, 0, 2, 0.13, 0.030, droop=0.012)
    on_surface(bm, body, 0, -24, oval((0, 0, 0), (0.082, 0.06, 0.022), "MOUTH"), lift=0.004)
    on_surface(bm, body, 4, -27, oval((0.0, -0.045, 0.012), (0.045, 0.06, 0.014), "TONGUE", seed=3), lift=0.012,
               rot=(-18, 0, 0))
    s = new_bm()
    slipper(s)
    place(s, rot_deg=(-24, 16, 196), loc=(-0.07, -0.02, 0.3), scale=1.5)
    merge_into(bm, s)
    s.free()
    chunks(bm, (-0.02, -0.02, 0.25), 16, 0.36, 0.042, seed=11, up=0.35)
    ground_chunks(bm, body, 7, seed=21)
    marks = dict(impact=[(-0.06, -0.03, 0.30)], swoosh=[(-0.16, -0.03, 0.47)], base=body_base(body))
    return [to_object(bm, "XP_Painting_1", coll, zrange=(-0.62, 0.5))], marks


def build_2(coll):
    """Picture_Hang_2: the club. Big eyes, buck teeth, tongue out, the top breaking off."""
    rnd = random.Random(2)
    bm = new_bm()
    body = head_body((0.31, 0.30, 0.285), 43)
    broken_head(bm, body, [((-0.13, -0.02, 0.17), (-0.62, -0.12, 0.78)), ((-0.02, -0.02, 0.24), (-0.25, -0.1, 0.96))],
                [])
    big_chunks(bm, [(-0.05, -0.08, 0.36, 0.075), (0.1, -0.06, 0.38, 0.06), (-0.17, -0.1, 0.42, 0.05)], seed=32)
    for side in (-1, 1):
        on_surface(bm, body, side * 15, 13, oval((0, 0, 0), (0.037, 0.043, 0.02), "COAL", seed=side + 5), lift=0.004)
        on_surface(bm, body, side * 15 + 2.2, 15.5, oval((0, 0, 0), (0.011, 0.011, 0.007), "WHITE"), lift=0.022)
        coal(bm, body, side * 17, 28, (0.08, 0.02, 0.03), twist=side * -15, rnd=rnd)
    carrot(bm, body, 2, 3, 0.13, 0.030, droop=0.022)
    on_surface(bm, body, 0, -23, oval((0, 0, 0), (0.1, 0.055, 0.022), "MOUTH"), lift=0.004)
    for side in (-1, 1):
        on_surface(bm, body, side * 2.6, -15.8, lambda t: add_box(t, Vector((0, 0, 0)), Matrix.Identity(3),
                                                                   (0.024, 0.03, 0.02), "WHITE"), lift=0.013)
    on_surface(bm, body, 9, -27, oval((0.0, -0.045, 0.01), (0.036, 0.052, 0.013), "TONGUE", seed=4), lift=0.012,
               rot=(-18, 0, 16))
    hit = Vector((-0.23, -0.07, 0.17))
    club(bm, (-1.05, -0.34, 0.86), hit, 0.034, 0.074)
    chunks(bm, hit + Vector((0.05, 0, 0.03)), 18, 0.42, 0.045, seed=12, up=0.2, side=0.8)
    ground_chunks(bm, body, 8, seed=22)
    marks = dict(impact=[tuple(hit)], base=body_base(body))
    return [to_object(bm, "XP_Painting_2", coll, zrange=(-0.62, 0.5))], marks


def build_3(coll):
    """Picture_Hang_1: the hammer. Angry glowing eyes and mouth, the top smashed into pieces."""
    rnd = random.Random(3)
    bm = new_bm()
    body = head_body((0.33, 0.31, 0.27), 47, flat=0.85)
    broken_head(bm, body, [((-0.08, -0.02, 0.19), (-0.4, -0.1, 0.9)), ((0.06, -0.02, 0.23), (0.2, -0.1, 0.97))],
                [])
    big_chunks(bm, [(0.1, -0.07, 0.38, 0.08), (0.26, -0.04, 0.3, 0.065), (-0.36, -0.06, 0.2, 0.06),
                    (0.0, -0.1, 0.47, 0.05)], seed=33)
    glows = []
    for side in (-1, 1):
        on_surface(bm, body, side * 17, 12, oval((0, 0, 0), (0.06, 0.036, 0.02), "MOUTH"), lift=0.004,
                   twist=side * 16)
        p, n = on_surface(bm, body, side * 17, 12, oval((0, -0.004, 0.0), (0.042, 0.02, 0.014), "WARM_LIGHT"),
                          lift=0.012, twist=side * 16)
        glows.append((tuple(p + n * 0.02), 0.07))
        coal(bm, body, side * 19, 26, (0.09, 0.024, 0.032), twist=side * 28, rnd=rnd)
    carrot(bm, body, 0, 1, 0.14, 0.032, droop=0.016)
    on_surface(bm, body, 0, -19, oval((0, 0, 0), (0.13, 0.05, 0.022), "MOUTH"), lift=0.004)
    p, n = on_surface(bm, body, 0, -19, oval((0, -0.004, 0), (0.095, 0.026, 0.014), "WARM_LIGHT"), lift=0.012)
    glows.append((tuple(p + n * 0.02), 0.1))
    for k in range(5):
        t = (k - 2) / 2
        coal(bm, body, t * 19, -14.2 - 2.0 * t * t, (0.026, 0.026, 0.026), twist=45, rnd=rnd, sink=0.3)
    for k in range(4):
        t = (k - 1.5) / 1.5
        coal(bm, body, t * 15, -24.2 + 1.5 * t * t, (0.024, 0.024, 0.026), twist=45, rnd=rnd, sink=0.3)
    h = new_bm()
    hammer(h)
    place(h, rot_deg=(8, 18, 12), loc=(-0.13, -0.06, 0.33))
    merge_into(bm, h)
    h.free()
    chunks(bm, (-0.06, -0.05, 0.22), 24, 0.5, 0.05, seed=13, up=0.4)
    ground_chunks(bm, body, 10, seed=23, size=0.045)
    marks = dict(impact=[(-0.14, -0.06, 0.2)], swoosh=[(-0.3, -0.06, 0.48)], glows=glows, base=body_base(body))
    return [to_object(bm, "XP_Painting_3", coll, zrange=(-0.62, 0.5))], marks


def body_base(body):
    z = body.zmin
    return [(0, 0, z), (-body.r.x, 0, z), (body.r.x, 0, z), (0, -body.r.y, z), (0, 0, body.c.z + body.r.z)]


# Swatches the paintings colour by hand (Workbench shows a material's own colour when it has no texture).
EXTRA = {"TONGUE": ("PURPLE", (0.95, 0.42, 0.52, 1.0))}


def recolour(objs):
    for ob in objs:
        me = ob.data
        uv = me.uv_layers.active.data
        for name, (stand_in, rgba) in EXTRA.items():
            mat = bpy.data.materials.get("XP_" + name) or bpy.data.materials.new("XP_" + name)
            mat.diffuse_color = rgba
            if mat.name not in me.materials:
                me.materials.append(mat)
            idx = list(me.materials).index(mat)
            col = NS["SW"][stand_in][0]
            for poly in me.polygons:
                u = uv[poly.loop_start].uv[0]
                if int(u * NS["NSW"]) == col:
                    poly.material_index = idx


# ------------------------------------------------------------------------------------------------ render
def render_subject(objs, path, target, yaw=16, pitch=10, dist=1.5, lens=50, res=1024):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    sh = scene.display.shading
    sh.light = "STUDIO"
    sh.color_type = "TEXTURE"
    sh.show_shadows = True
    sh.shadow_intensity = 0.3
    sh.show_cavity = True
    sh.cavity_type = "WORLD"
    try:
        scene.view_settings.view_transform = "Standard"
    except TypeError:
        pass
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = res
    scene.render.image_settings.color_mode = "RGBA"
    for o in scene.objects:
        if o.type == "MESH":
            o.hide_render = o not in objs
    cam = bpy.data.objects.get("_paint_cam")
    if cam is None:
        cam = bpy.data.objects.new("_paint_cam", bpy.data.cameras.new("_paint_cam"))
        scene.collection.objects.link(cam)
    scene.camera = cam
    cam.data.lens = lens
    y, p = math.radians(yaw), math.radians(pitch)
    tgt = Vector(target)
    cam.location = tgt + Vector((math.sin(y) * math.cos(p), -math.cos(y) * math.cos(p), math.sin(p))) * dist
    cam.rotation_euler = (tgt - cam.location).normalized().to_track_quat("-Z", "Y").to_euler()
    bpy.context.view_layer.update()
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("RENDER", path)
    return cam


def to_image(scene, cam, co, res):
    from bpy_extras.object_utils import world_to_camera_view
    v = world_to_camera_view(scene, cam, Vector(co))
    return [round(v.x * res, 1), round((1 - v.y) * res, 1)]


def main():
    import json
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    coll = collection("Xmas_Paintings")
    shots = {1: (build_1, (-0.03, 0, 0.1), 16), 2: (build_2, (-0.06, 0, 0.1), 14), 3: (build_3, (-0.05, 0, 0.1), 14)}
    for i in SHOTS:
        build, tgt, yaw = shots[i]
        objs, marks = build(coll)
        recolour(objs)
        res = 1024
        cam = render_subject(objs, f"{OUT}/subject_{i}.png", tgt, yaw=yaw, res=res)
        scene = bpy.context.scene
        out = {}
        for key, pts in marks.items():
            if key == "glows":
                out[key] = []
                for co, r in pts:
                    a = to_image(scene, cam, co, res)
                    b = to_image(scene, cam, Vector(co) + Vector((r, 0, 0)), res)
                    out[key].append(a + [round(abs(b[0] - a[0]), 1)])
            else:
                out[key] = [to_image(scene, cam, co, res) for co in pts]
        with open(f"{OUT}/subject_{i}.json", "w", encoding="utf-8") as f:
            json.dump(out, f, indent=1)
        for o in objs:
            o.hide_render = True
    print("DONE")


main()

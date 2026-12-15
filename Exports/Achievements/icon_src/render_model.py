# Headless: blender -b <file.blend> --python render_model.py -- <out_prefix> <size> <obj1,obj2,...> <yaw1,yaw2,...> [pitch]
# Renders only the named objects (their armatures still deform them), transparent background, one PNG per yaw angle.
# Never saves the .blend.
import bpy, sys, math
from mathutils import Vector
a = sys.argv[sys.argv.index("--") + 1:]
out, size, names, yaws = a[0], int(a[1]), a[2].split(","), [float(y) for y in a[3].split(",")]
pitch = float(a[4]) if len(a) > 4 else 18.0
sc = bpy.context.scene
want = set(names)
for o in sc.objects:
    show = o.name in want
    o.hide_render = not show
    if show:
        o.hide_viewport = False
        try: o.hide_set(False)
        except Exception: pass
for c in bpy.data.collections:
    if any(o.name in want for o in c.all_objects):
        c.hide_render = False
# make sure the collections holding targets are in the view layer and enabled
def enable(lc):
    if any(o.name in want for o in lc.collection.all_objects):
        lc.exclude = False
        lc.hide_viewport = False
    for ch in lc.children: enable(ch)
enable(bpy.context.view_layer.layer_collection)
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get()
pts = []
for o in sc.objects:
    if o.name not in want or o.type != "MESH": continue
    ev = o.evaluated_get(dg)
    me = ev.to_mesh()
    mw = ev.matrix_world
    pts += [mw @ v.co for v in me.vertices]
    ev.to_mesh_clear()
if not pts: raise SystemExit("no target points: " + str(names))
lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
center = (lo + hi) / 2
radius = max((p - center).length for p in pts)
# render settings
for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE"):
    try:
        sc.render.engine = eng; break
    except TypeError: pass
sc.render.film_transparent = True
sc.render.resolution_x = sc.render.resolution_y = size
sc.render.resolution_percentage = 100
sc.render.image_settings.file_format = "PNG"
sc.render.image_settings.color_mode = "RGBA"
try: sc.view_settings.view_transform = "Standard"
except TypeError: pass
sc.view_settings.look = "None" if "None" in [i.identifier for i in bpy.types.ColorManagedViewSettings.bl_rna.properties["look"].enum_items] else sc.view_settings.look
# world: soft grey light
w = bpy.data.worlds.new("_claude_world"); sc.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs[0].default_value = (0.55, 0.55, 0.6, 1); bg.inputs[1].default_value = 0.9
# turn off scene lights, add our own
for o in sc.objects:
    if o.type == "LIGHT": o.hide_render = True
def light(name, kind, energy, rot):
    ld = bpy.data.lights.new(name, kind); ld.energy = energy
    lo_ = bpy.data.objects.new(name, ld); sc.collection.objects.link(lo_)
    lo_.rotation_euler = [math.radians(r) for r in rot]
    return lo_
light("_claude_key", "SUN", 3.2, (50, 0, -35))
light("_claude_fill", "SUN", 1.2, (60, 0, 140))
light("_claude_rim", "SUN", 1.6, (-60, 0, 10))
cam_d = bpy.data.cameras.new("_claude_cam"); cam_d.type = "ORTHO"; cam_d.ortho_scale = radius * 2.15
cam = bpy.data.objects.new("_claude_cam", cam_d); sc.collection.objects.link(cam); sc.camera = cam
cam_d.clip_start = 0.001; cam_d.clip_end = radius * 20
for yaw in yaws:
    # yaw 0 = looking from -Y (Blender front) towards +Y
    yr, pr = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(yr) * math.cos(pr), -math.cos(yr) * math.cos(pr), math.sin(pr)))
    cam.location = center + d * radius * 6
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = f"{out}_{int(yaw)}.png"
    bpy.ops.render.render(write_still=True)
print("RENDERED", out, len(pts), "pts radius", round(radius, 3))

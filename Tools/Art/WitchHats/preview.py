"""Pictures of the hats for checking their shape (build_hats.py --render <folder>)."""
import bpy, math, os
from mathutils import Vector


def shots(objects, folder):
    os.makedirs(folder, exist_ok=True)
    sc = bpy.context.scene
    for e in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", "CYCLES"):
        try:
            sc.render.engine = e
            break
        except TypeError:
            continue
    sc.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("w")
    sc.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value, bg.inputs[1].default_value = (0.10, 0.12, 0.16, 1), 1.2
    for m in bpy.data.materials:
        m.use_backface_culling = True                        # a facet that looks the wrong way shows as a hole
    for at, power, tint in (((-0.6, 1.3, 1.2), 3.0, (1, .95, .86)), ((1.2, 0.4, 0.8), 0.9, (.8, .88, 1)), ((0, 0.8, -1.4), 1.2, (.8, .88, 1)), ((0, -1.0, 0.6), 0.5, (1, 1, 1))):
        l = bpy.data.lights.new("l", "SUN")
        l.energy, l.color, l.angle = power, tint, 0.1
        o = bpy.data.objects.new("l", l)
        o.rotation_euler = Vector((at[0], -at[2], at[1])).to_track_quat("Z", "Y").to_euler()
        sc.collection.objects.link(o)
    me = bpy.data.meshes.new("table")
    me.from_pydata([(-2, -0.6, 0), (2, -0.6, 0), (2, 0.6, 0), (-2, 0.6, 0)], [], [(0, 1, 2, 3)])
    table = bpy.data.objects.new("table", me)
    tm = bpy.data.materials.new("t")
    tm.use_nodes = True
    next(n for n in tm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.09, 0.035, 0.018, 1)
    me.materials.append(tm)
    sc.collection.objects.link(table)
    cam = bpy.data.cameras.new("c")
    co = bpy.data.objects.new("c", cam)
    sc.collection.objects.link(co)
    sc.camera = co
    cam.lens_unit = "FOV"

    def take(name, eye, at, fov, w=1500, h=640, only=None, floor=True):
        for o in objects:
            o.hide_render = only is not None and o is not only
        table.hide_render = not floor
        eye, at = Vector((eye[0], -eye[2], eye[1])), Vector((at[0], -at[2], at[1]))
        co.location = eye
        co.rotation_euler = (eye - at).to_track_quat("Z", "Y").to_euler()
        cam.angle = math.radians(fov)
        sc.render.resolution_x, sc.render.resolution_y = w, h
        sc.render.filepath = os.path.join(folder, name + ".png")
        bpy.ops.render.render(write_still=True)

    take("all_front", (0, 0.42, 2.4), (0, 0.15, 0), 42)
    take("all_standing", (0, 1.04, 1.25), (0, 0.12, 0), 62)
    take("all_below", (0, -0.9, 1.1), (0, 0.10, 0), 62, floor=False)
    for o in objects:
        x, n = o.location.x, o.name.split("_")[-1]
        take(n + "_front", (x, 0.40, 1.25), (x, 0.145, 0), 30, 700, 560, o)
        take(n + "_side", (x + 1.25, 0.40, 0.1), (x, 0.145, 0), 30, 700, 560, o)
        take(n + "_back", (x + 0.4, 0.50, -1.2), (x, 0.145, 0), 30, 700, 560, o)
        take(n + "_other_side", (x - 1.2, 0.45, 0.35), (x, 0.145, 0), 30, 700, 560, o)

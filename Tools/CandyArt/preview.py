"""Pictures of the candies: lineups for checking the shapes (build_candies.py --render <folder>) and icons (--icons <folder>)."""
import bpy, math, os
from mathutils import Vector


def _engine(sc):
    names = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    for e in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT", *names):
        try:
            sc.render.engine = e
            break
        except TypeError:
            continue


def icons(objects, folder, size=256):
    """One see-through picture of each candy, seen as the game's icon maker sees it: a little from the right and from above."""
    os.makedirs(folder, exist_ok=True)
    sc = bpy.context.scene
    _engine(sc)
    sc.view_settings.view_transform = "Standard"
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.resolution_x = sc.render.resolution_y = size
    world = bpy.data.worlds.new("icon")
    sc.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.80, 0.84, 0.92, 1)
    bg.inputs[1].default_value = 0.42
    for at, power in (((-0.7, 1.5, 1.6), 1.9), ((1.2, 0.2, 1.2), 0.55)):
        l = bpy.data.lights.new("icon", "SUN")
        l.energy, l.angle = power, 0.2
        lo = bpy.data.objects.new("icon", l)
        lo.rotation_euler = Vector((at[0], -at[2], at[1])).to_track_quat("Z", "Y").to_euler()
        sc.collection.objects.link(lo)
    az, up = math.radians(12.8), math.radians(19.3)
    away = Vector((math.sin(az) * math.cos(up), -math.cos(az) * math.cos(up), math.sin(up)))
    turn = away.to_track_quat("Z", "Y")
    cam = bpy.data.cameras.new("icon")
    cam.type = "ORTHO"
    co = bpy.data.objects.new("icon", cam)
    sc.collection.objects.link(co)
    co.rotation_euler = turn.to_euler()
    sc.camera = co
    for ob in objects:
        for o in objects:
            o.hide_render = o is not ob
        seen = [turn.inverted() @ v.co for v in ob.data.vertices]
        lo, hi = [min(p[i] for p in seen) for i in (0, 1)], [max(p[i] for p in seen) for i in (0, 1)]
        cam.ortho_scale = max(hi[0] - lo[0], hi[1] - lo[1]) * 1.09
        co.location = ob.location + turn @ Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, 2))
        sc.render.filepath = os.path.join(folder, ob.name + ".png")
        bpy.ops.render.render(write_still=True)
    for o in objects:
        o.hide_render = False


def shots(objects, folder):
    os.makedirs(folder, exist_ok=True)
    sc = bpy.context.scene
    _engine(sc)
    sc.view_settings.view_transform = "Standard"
    world = bpy.data.worlds.new("w")
    sc.world = world
    world.use_nodes = True
    bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs[0].default_value = (0.03, 0.09, 0.06, 1)
    bg.inputs[1].default_value = 1.0
    for m in bpy.data.materials:
        m.use_backface_culling = True                        # a facet that looks the wrong way shows as a hole
    fill = [((-1, 1.6, 1.4), 2.6), ((1.2, 0.3, 1.0), 0.9), ((0, -1, 0.6), 0.5)]
    def camera(turn, name, tilt=0.0, w=1800, rows=None):
        cols = min(6, len(objects))
        rows = (len(objects) + 5) // 6
        mid = Vector(((cols - 1) * 0.21, 0, -(rows - 1) * 0.12))
        for o in objects:
            o.rotation_euler = (tilt, 0, turn)
        cam = bpy.data.cameras.new("c")
        cam.type = "ORTHO"
        cam.ortho_scale = cols * 0.42
        co = bpy.data.objects.new("c", cam)
        sc.collection.objects.link(co)
        co.location = mid + Vector((0, -3, 0))
        co.rotation_euler = (math.pi / 2, 0, 0)
        sc.camera = co
        lights = []
        for at, power in fill:
            l = bpy.data.lights.new("s", "SUN")
            l.energy = power
            l.angle = 0.2
            lo = bpy.data.objects.new("s", l)
            lo.rotation_euler = Vector((at[0], -at[2], at[1])).to_track_quat("Z", "Y").to_euler()
            sc.collection.objects.link(lo)
            lights.append(lo)
        sc.render.resolution_x = w
        sc.render.resolution_y = int(w * rows * 0.24 / (cols * 0.42))
        sc.render.filepath = os.path.join(folder, name + ".png")
        bpy.ops.render.render(write_still=True)
        for o in (co, *lights):
            bpy.data.objects.remove(o)
        for o in objects:
            o.rotation_euler = (0, 0, 0)
    camera(0, "front")
    camera(math.pi, "back")
    camera(math.radians(38), "threequarter", math.radians(18))
    camera(math.radians(90), "side")

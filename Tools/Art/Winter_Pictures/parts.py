"""Winter pictures: the game's own models (read only, from their FBX files) and a few small helpers. Used by portrait.py and spiders.py."""
import bpy, math, os
from mathutils import Vector, Matrix, Euler
HERE = os.path.dirname(os.path.abspath(__file__))
A = os.path.normpath(os.path.join(HERE, '..', '..', '..', 'Assets'))
XT = 'Themes/Christmas/Textures/'
PNG = {'snowman': XT + 'Snowman_Boss/Snowman_Boss.png', 'spider': XT + 'Bugs/Spider_Snow_Body.png', 'spider_faces': XT + 'Bugs/Spider_Snow_Faces.png',
       'spider_boss': XT + 'Bugs/Spider_Snow_Boss_Body.png', 'spider_boss_green': XT + 'Bugs/Spider_Snow_Boss_Green_Body.png'}


def nodes_of(m):
    m.use_nodes = True
    return m.node_tree, next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')


def flat(name, col, rough=.8, glow=None, power=0., alpha=1.):
    """A plain colour (linear values)."""
    m = bpy.data.materials.new(name); t, b = nodes_of(m)
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough; b.inputs['Alpha'].default_value = alpha
    if glow: b.inputs['Emission Color'].default_value = (*glow, 1); b.inputs['Emission Strength'].default_value = power
    return m


def painted(name, png, rough=.8, glow=0., alpha=False, shift=None):
    """One of the game's own pictures. shift moves the UVs, to another drawing on a sheet of faces."""
    m = bpy.data.materials.new(name); t, b = nodes_of(m); i = t.nodes.new('ShaderNodeTexImage')
    i.image = bpy.data.images.load(os.path.join(A, png), check_existing=True)
    t.links.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough
    if shift:
        u = t.nodes.new('ShaderNodeUVMap'); k = t.nodes.new('ShaderNodeMapping'); k.inputs['Location'].default_value = (*shift, 0); t.links.new(u.outputs[0], k.inputs[0]); t.links.new(k.outputs[0], i.inputs[0])
    if glow: t.links.new(i.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow
    if alpha: t.links.new(i.outputs[1], b.inputs['Alpha'])
    return m


def fbx(path):
    """Imports a model; {name: object}, meshes moved into world space so that they are easy to place."""
    have = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(A, path)); new = [o for o in bpy.data.objects if o not in have]
    bpy.context.view_layer.update(); out = {}
    for o in [x for x in new if x.type == 'MESH']:
        dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world)
        q = bpy.data.objects.new(o.name, me); bpy.context.scene.collection.objects.link(q); out[o.name.split('.0')[0]] = q
        for g in o.vertex_groups: q.vertex_groups.new(name=g.name)      # same order, so the weights keep their bones
    for o in new: bpy.data.objects.remove(o)
    return out


def wear(o, *mats):
    slots = [p.material_index for p in o.data.polygons]; o.data.materials.clear()          # (clear() forgets which face wears which)
    for m in mats: o.data.materials.append(m)
    o.data.polygons.foreach_set('material_index', [min(i, len(mats) - 1) for i in slots]); return o


def box(o):
    v = [x.co for x in o.data.vertices]; return Vector([min(p[i] for p in v) for i in range(3)]), Vector([max(p[i] for p in v) for i in range(3)])


def eevee(samples=32, px=1024, look='Standard'):
    s = bpy.context.scene
    for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try: s.render.engine = e; break
        except TypeError: pass
    s.eevee.taa_render_samples = samples; s.render.resolution_x = s.render.resolution_y = px; s.render.resolution_percentage = 100
    s.view_settings.view_transform = look; s.render.image_settings.file_format = 'PNG'; s.render.threads_mode = 'FIXED'; s.render.threads = 6
    return s


def world(col, power):
    s = bpy.context.scene; w = bpy.data.worlds.new('World'); s.world = w; w.use_nodes = True
    b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = (*col, 1); b.inputs[1].default_value = power


def aim(o, frm, at):
    o.location = frm; o.rotation_euler = (Vector(at) - Vector(frm)).to_track_quat('-Z', 'Y').to_euler()


def lamp(kind, name, frm, at, power, col, size=.5):
    l = bpy.data.lights.new(name, kind); l.energy = power; l.color = col
    if kind == 'AREA': l.size = size
    elif kind == 'SUN': l.angle = size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new(name, l); bpy.context.scene.collection.objects.link(o); aim(o, frm, at); return o


def camera(frm, at, lens=60, ortho=None):
    c = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); s = bpy.context.scene; s.collection.objects.link(c); s.camera = c; aim(c, frm, at)
    c.data.lens = lens
    if ortho: c.data.type = 'ORTHO'; c.data.ortho_scale = ortho
    return c


def shoot(path):
    bpy.context.scene.render.filepath = path; bpy.ops.render.render(write_still=True)

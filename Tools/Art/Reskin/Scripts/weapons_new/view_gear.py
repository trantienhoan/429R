"""Headless look at the two: blender -b --factory-startup --python view_gear.py -- <out folder>"""
import bpy, sys, math, os
from mathutils import Matrix, Vector
exec(open(os.path.dirname(os.path.abspath(__file__)) + '/wooden_gear.py', encoding='utf-8').read())
out = sys.argv[sys.argv.index('--') + 1]; os.makedirs(out, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); GEAR_PNG = os.environ.get('PNG', GEAR_PNG); M = build_gear(); sc = bpy.context.scene
for n, me in M.items():
    b = bmesh.new(); b.from_mesh(me); P = [v.co for v in me.vertices]; print('##', n, 'tris', sum(len(p.vertices) - 2 for p in me.polygons), 'verts', len(me.vertices), 'lo', [round(min(p[k] for p in P), 3) for k in range(3)], 'hi', [round(max(p[k] for p in P), 3) for k in range(3)], 'flat faces', sum(1 for f in b.faces if f.calc_area() < 1e-8)); b.free()
s = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); s.data.energy = 3.0; sc.collection.objects.link(s); s.rotation_euler = (math.radians(48), 0, math.radians(-28))
w = bpy.data.worlds.new('W'); w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.16, .17, .23, 1); sc.world = w
ma = bpy.data.materials['New Wooden Gear']; ma.use_backface_culling = True
R = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax); face = R(-90, 'Z')      # the front (+x) to the camera, which looks along +y
c = bpy.data.objects.new('C', bpy.data.cameras.new('C')); c.data.type = 'ORTHO'; c.location = (0, -10, 0); c.rotation_euler = (math.pi / 2, 0, 0); sc.collection.objects.link(c); sc.camera = c; sc.view_settings.view_transform = 'Standard'
sc.render.engine = 'BLENDER_EEVEE' if 'BLENDER_EEVEE' in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] else 'BLENDER_EEVEE_NEXT'
def shot(name, items, wide, W, H):
    obs = []
    for me, x, z, rot, size, mid in items: o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation((x, 0, z)) @ rot @ Matrix.Scale(size, 4) @ Matrix.Translation(-Vector(mid)); obs.append(o)
    c.data.ortho_scale = wide; sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.filepath = f'{out}/{name}.png'; bpy.ops.render.render(write_still=True)
    for o in obs: bpy.data.objects.remove(o)
card = R(28, 'Y') @ R(180, 'Y'); mid = (0, 0, -.17); sw, sh = M['Wooden_Sword'], M['Wooden_Shield']; tilt = R(12, 'Y')
shot('sword', [(sw, -.42, 0, card @ R(28, 'Z') @ face, 1, mid), (sw, .05, 0, R(180, 'Y') @ face, 1, mid), (sw, .40, 0, R(180, 'Y') @ R(65, 'Z') @ face, 1, mid), (sw, .72, 0, card @ R(150, 'Z') @ face, 1, mid)], 2.0, 1600, 780)
shot('shield', [(sh, -.58, 0, tilt @ R(-8, 'X') @ R(33, 'Z') @ face, 1, (0, 0, 0)), (sh, -.08, 0, face, 1, (0, 0, 0)), (sh, .34, 0, R(80, 'Z') @ face, 1, (0, 0, 0)), (sh, .74, 0, R(-15, 'X') @ R(150, 'Z') @ face, 1, (0, 0, 0))], 2.0, 1600, 540)

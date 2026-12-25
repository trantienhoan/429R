"""Headless look at the three beside their cards: blender -b --factory-startup --python view.py -- <out.png>"""
import bpy, sys, math, os
from mathutils import Matrix, Vector
exec(open(os.path.dirname(os.path.abspath(__file__)) + '/model.py', encoding='utf-8').read())
out = sys.argv[sys.argv.index('--') + 1]; bpy.ops.wm.read_factory_settings(use_empty=True); M = build(); sc = bpy.context.scene
for n, me in M.items():
    b = bmesh.new(); b.from_mesh(me); P = [v.co for v in me.vertices]; bad = sum(1 for e in b.edges if not e.is_manifold)
    print('##', n, 'tris', sum(len(p.vertices) - 2 for p in me.polygons), 'verts', len(me.vertices), 'lo', [round(min(p[k] for p in P), 3) for k in range(3)], 'hi', [round(max(p[k] for p in P), 3) for k in range(3)], 'open edges', bad); b.free()
R = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax)
def put(me, x, z, rot, size, mid): o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation((x, 0, z)) @ rot @ Matrix.Scale(size, 4) @ Matrix.Translation(-Vector(mid)); return o
# the camera looks along +y: x right, z up
face = R(-90, 'Z')                                   # +x (the pan's open side, the bow's side) to the camera
put(M['Frying_Pan'], 0, 0, R(-40, 'X') @ R(40, 'Y') @ face, 1.6, (0, 0, .32)); put(M['Frying_Pan'], 1.1, 0, R(-10, 'X') @ R(150, 'Z') @ face, 1.5, (0, 0, .32))
put(M['Magic_Bow'], 2.2, 0, R(10, 'Y') @ R(-4, 'Z') @ face, .80, (0, .05, 0)); put(M['Magic_Bow'], 3.1, 0, R(8, 'Y') @ R(60, 'Z') @ face, .80, (0, .05, 0))
put(M['Light_Arrow'], 4.2, 0, R(-45, 'Y') @ R(90, 'Z') @ R(45, 'Y'), 1.25, (0, -.40, 0)); put(M['Light_Arrow'], 5.3, 0, R(-20, 'Y') @ R(60, 'Z'), 1.25, (0, -.40, 0))
s = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); s.data.energy = 3.0; s.rotation_euler = (math.radians(48), 0, math.radians(-28)); sc.collection.objects.link(s)
w = bpy.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.16, .17, .23, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1; sc.world = w
c = bpy.data.objects.new('C', bpy.data.cameras.new('C')); c.data.type = 'ORTHO'; c.data.ortho_scale = 6.5; c.location = (2.68, -10, 0); c.rotation_euler = (math.pi / 2, 0, 0); sc.collection.objects.link(c); sc.camera = c
sc.render.engine = next(e for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT') if e in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items] or e == 'BLENDER_EEVEE'); sc.view_settings.view_transform = 'Standard'
sc.render.resolution_x, sc.render.resolution_y = 2080, 380; sc.render.filepath = out; sc.render.film_transparent = False; bpy.ops.render.render(write_still=True)

"""Headless look at the new gate: blender -b --factory-startup --python view.py -- <out folder> [roof]   (roof: standing on the rooftop)"""
import bpy, sys, math, os
from mathutils import Vector
A = sys.argv[sys.argv.index('--') + 1:]; O = A[0]; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
if 'roof' in A: bpy.ops.import_scene.fbx(filepath='K:/Repository/429R/Assets/Models/Walls/Rooftop_Base_Z.fbx')
for o in list(bpy.data.objects):
    if any(k in o.name for k in ('Door_Set', 'Gate')): bpy.data.objects.remove(o)
exec(open('K:/Repository/429R/Tools/Art/Reskin/Scripts/gate_new/model.py', encoding='utf-8').read()); M = build()
for n, me in M.items():
    P = [v.co for v in me.vertices]; print('##', n, 'tris', sum(len(p.vertices) - 2 for p in me.polygons), 'verts', len(me.vertices), 'lo', [round(min(p[k] for p in P), 3) for k in range(3)], 'hi', [round(max(p[k] for p in P), 3) for k in range(3)])
if 'roof' in A:
    st = bpy.data.materials['New Gate Stone']
    for o in bpy.data.objects:
        if o.type == 'MESH':
            for s in o.material_slots:
                if s.material and 'Wall' in s.material.name: s.material = st
                elif s.material: s.material.diffuse_color = (.6, .62, .7, 1)
D = 5.67 if 'roof' in A else 0
def put(me, x, y, rz=0): o = bpy.data.objects.new(me.name, me); sc.collection.objects.link(o); o.location = (x, y, 0); o.rotation_euler.z = rz; return o
if 'roof' in A:
    for k in range(4):
        a = k * math.pi / 2; v = Vector((math.sin(a) * D, -math.cos(a) * D, 0))
        for n in M: put(M[n], v.x, v.y, a) if n != 'New_Gate_Snow' or 'snow' in A else None
else: put(M['New_Gate'], 0, 0); 'snow' in A and put(M['New_Gate_Snow'], 0, 0); put(M['New_Gate_Metal'], 0, .02); put(M['New_Gate_Metal'], -4.3, 0)
s = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); s.data.energy = 3.2; s.rotation_euler = (math.radians(-48), 0, math.radians(28)); sc.collection.objects.link(s)
w = bpy.data.worlds.new('W'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.30, .32, .42, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1; sc.world = w
c = bpy.data.objects.new('C', bpy.data.cameras.new('C')); sc.collection.objects.link(c); sc.camera = c; c.data.clip_end = 100
sc.render.engine = 'BLENDER_EEVEE'; sc.view_settings.view_transform = 'Standard'; sc.eevee.taa_render_samples = 16
def shot(n, at, look, fov, W=1300, H=760): c.location = at; c.rotation_euler = (Vector(look) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov); sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.filepath = os.path.join(O, n + '.png'); bpy.ops.render.render(write_still=True)
if 'roof' in A: shot('roof_mid', (0, .6, 1.6), (0, -6, 1.7), 78); shot('roof_side', (4.2, .5, 2.2), (0, -6, 1.5), 70); shot('roof_high', (7, 7, 8), (0, -1.5, 0), 62)
else: shot('gate_front', (-2.3, 9.5, 2.6), (-1.6, 0, 1.75), 55, 1500, 760); shot('gate_close', (.9, 4.2, 2.0), (.8, 0, 2.0), 62)

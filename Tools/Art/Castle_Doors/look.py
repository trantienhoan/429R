"""Pictures of the model: blender -b Castle_Doors.blend -P look.py -- out.png x y z  tx ty tz  lens w h"""
import bpy, sys, math
from mathutils import Vector
shown = [o for o in bpy.data.objects if '_Cracks_' in o.name]
a = sys.argv[sys.argv.index('--') + 1:]; s = bpy.context.scene
for job in ' '.join(a).split('+'):
    j = job.split(); out = j[0]; v = [float(q) for q in j[1:10]]; stage = int(j[10]) if len(j) > 10 else 0
    for o in shown: n = int(o.name[-1]); o.hide_render = n != stage; o.location.z = 0
    if 'cam' not in bpy.data.objects:
        c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(c); s.camera = c
        for n, e, rot in (('sun', 3.0, (48, 0, -25)), ('fill', 1.0, (65, 0, 60))):
            l = bpy.data.objects.new(n, bpy.data.lights.new(n, 'SUN')); l.data.energy = e; l.rotation_euler = [math.radians(q) for q in rot]; s.collection.objects.link(l)
        w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.35, .33, .33, 1); bg.inputs[1].default_value = .9
        s.view_settings.view_transform = 'Standard'
        for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
            try: s.render.engine = e; break
            except TypeError: pass
        s.eevee.taa_render_samples = 16
    c = s.camera; c.location = v[:3]; c.rotation_euler = (Vector(v[3:6]) - c.location).to_track_quat('-Z', 'Y').to_euler(); c.data.lens = v[6]; s.render.resolution_x, s.render.resolution_y = int(v[7]), int(v[8]); s.render.filepath = out; bpy.ops.render.render(write_still=True)

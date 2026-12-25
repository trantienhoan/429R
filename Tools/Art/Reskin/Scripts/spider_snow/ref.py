# close pictures of the user's mesh (faces coloured by dominant bone) + wire, and the GPT card crop
import bpy, numpy as np, collections, colorsys, sys
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/spider1/live_before.blend') as (a,b): b.objects=['Spider_Smol']
o=bpy.data.objects['Spider_Smol']; bpy.context.scene.collection.objects.link(o); o.hide_render=False; o.hide_viewport=False
gn=[x.name for x in o.vertex_groups]; dom=[gn[max(v.groups,key=lambda q:q.weight).group].replace('.L','').replace('.R','').replace('.001','') for v in o.data.vertices]
o.data.materials.clear(); ks=sorted(set(dom))
for i,k in enumerate(ks):
    m=bpy.data.materials.new(k); m.diffuse_color=(*colorsys.hsv_to_rgb((i*.381)%1,.65,.9),1); o.data.materials.append(m)
for f in o.data.polygons: f.material_index=ks.index(collections.Counter(dom[v] for v in f.vertices).most_common(1)[0][0]); f.use_smooth=False
w=o.copy(); w.data=o.data.copy(); bpy.context.scene.collection.objects.link(w); md=w.modifiers.new('w','WIREFRAME'); md.thickness=.0012; w.data.materials.clear(); mm=bpy.data.materials.new('k'); mm.diffuse_color=(0,0,0,1); w.data.materials.append(mm); [setattr(f,'material_index',0) for f in w.data.polygons]
s=bpy.context.scene; s.render.engine='BLENDER_WORKBENCH'; s.display.shading.light='STUDIO'; s.display.shading.color_type='MATERIAL'; s.render.resolution_x=s.render.resolution_y=900
s.world=bpy.data.worlds.new('w'); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.type='ORTHO'
for n,(d,c,sc) in {'front':((0,-1,0),(0,0,.2),.62),'head':((.5,-1,.35),(0,-.06,.18),.34),'headside':((1,0,0),(0,-.05,.19),.34),'side':((1,0,0),(0,.2,.23),.8)}.items():
    d=Vector(d).normalized(); cam.location=Vector(c)+d*3; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); cam.data.ortho_scale=sc; s.render.filepath=f'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/spider1/ref_{n}.png'; bpy.ops.render.render(write_still=True)

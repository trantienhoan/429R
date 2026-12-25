import bpy, sys, math; from mathutils import Vector
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/bee1/'; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
bpy.ops.wm.open_mainfile(filepath=D+'Bee_Snow.blend'); stage(); s=bpy.context.scene; f=bpy.data.objects['Bee_Snow_Face']; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam
s.render.resolution_x=s.render.resolution_y=700; s.render.film_transparent=False
for i,(n,fc,d,c,dist) in enumerate((('a',0,(0,-1,.12),(0,.02,.26),2.0),('b',1,(.62,-1,.2),(0,.05,.26),1.9),('c',0,(.95,-.35,.12),(0,.08,.27),2.0),('d',0,(-.7,.8,.5),(0,.08,.26),2.1))):
    f['Face']=fc; f.update_tag(); d=Vector(d).normalized(); cam.location=Vector(c)+d*dist; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); cam.data.lens=60; s.render.filepath=D+f'v_{n}.png'; bpy.ops.render.render(write_still=True)

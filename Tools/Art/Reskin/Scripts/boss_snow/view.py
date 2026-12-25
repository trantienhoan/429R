import bpy, sys; from mathutils import Vector
a_=sys.argv[sys.argv.index('--')+1:]; BUG=a_[0]; GREEN='Green' in a_; D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/boss/'+('green/' if GREEN else '')+BUG.lower()+'/'; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
bpy.ops.wm.open_mainfile(filepath=D+BUG+'_Snow_Boss'+('_Green' if GREEN else '')+'.blend'); stage(); s=bpy.context.scene; f=bpy.data.objects[BUG+'_Snow_Face']; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam
s.render.resolution_x=s.render.resolution_y=640; s.render.film_transparent=False; c={'Spider':(0,.12,.29),'Cockroach':(0,.06,.24),'Bee':(0,.05,.27)}[BUG]; k={'Spider':1.15,'Cockroach':1.1,'Bee':1.}[BUG]
for n,fc,d in(('a',0,(0,-1,.14)),('b',1,(.62,-1,.28)),('c',0,(.95,-.30,.30)),('d',0,(-.6,.8,.9))):
    f['Face']=fc; f.update_tag(); d=Vector(d).normalized(); cam.location=Vector(c)+d*1.42*k; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); cam.data.lens=62; s.render.filepath=D+f'v_{n}.png'; bpy.ops.render.render(write_still=True)

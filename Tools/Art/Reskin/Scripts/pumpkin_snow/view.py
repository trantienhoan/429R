"""Pictures of the snowballs beside each other: blender -b --factory-startup --python view.py -- file.blend out.png"""
import bpy, sys; from mathutils import Vector
a_=sys.argv[sys.argv.index('--')+1:]; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read()); bpy.ops.wm.open_mainfile(filepath=a_[0]); stage(); s=bpy.context.scene; O=bpy.data.objects
def dup(n,x,z,face,rz=0,open_=0):
    g=O[n]; r=bpy.data.objects.new('v',None); s.collection.objects.link(r); r.location=(x,0,z); r.rotation_euler.z=rz
    for o in [g]+[c for c in O if c.parent==g and c.name in s.collection.all_objects and not c.name.startswith('v')]:
        c=o.copy(); s.collection.objects.link(c); c.parent=r; c.matrix_parent_inverse.identity(); c.location=o.location
        if 'Face' in o: c['Face']=face
        c.name='v_'+o.name
    return r
import math; src=[o for o in O if o.type=='MESH' and o.name.startswith('Snow_')]
X=[(0,0),(1,8),(2,12)]
for i,(k,f) in enumerate(X):
    dup('Snow_Ball',i*.62,0,[2,8,12][i],[-.35,.1,.45][i]); dup('Snow_Bowling',i*.62+1.86,.19,[15,8,13][i],-math.atan2(.804,.594)+[-.35,.1,.45][i])
    r=dup('Snow_Fat_Below',i*.86+.1,-.72,0,[-.3,.1,.5][i]); u=dup('Snow_Fat_Upper',0,0,[5,8,9][i]); u.parent=r; u.location=(0,0,0); u.rotation_euler.x=[0,-.45,0][i]
    dup("Snow_Mob_Head",i*.56+2.42,-1.4,[5,8,9][i],[-.35,.1,.45][i])
for o in src: o.hide_render=True
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; d=Vector((0,-1,.16)).normalized(); t=Vector((1.62,0,-.22)); cam.location=t+d*9; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); cam.data.type='ORTHO'; cam.data.ortho_scale=4.1; s.render.resolution_x=1500; s.render.resolution_y=620; s.render.film_transparent=False; s.render.filepath=a_[1]; bpy.ops.render.render(write_still=True)

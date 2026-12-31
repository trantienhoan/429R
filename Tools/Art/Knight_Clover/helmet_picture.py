"""The HUD's picture of the clover helmet, at the same place in the square as the old Knight_Helmet_Bar.png (its corners in pixels).

    blender -b plan/game/Knight-Reveal/Final-2/Knight-Armor.blend --python Tools/Art/Knight_Clover/helmet_picture.py -- 1080 1080 126 0 950 674 <out.png>"""
import bpy, sys, numpy as np, math
from mathutils import Vector, Matrix
W,H,X0,Y0,X1,Y1=[int(x) for x in sys.argv[sys.argv.index('--')+1:][:6]]; out=sys.argv[-1]
def inc(lc):
    lc.exclude=False; lc.hide_viewport=False
    for c in lc.children: inc(c)
inc(bpy.context.view_layer.layer_collection); sc=bpy.context.scene
A=bpy.data.objects['Pie_Knight_Armature']; o=bpy.data.objects['Pie_Knight_Helmet_Clover']; me=o.data.copy(); me.transform(A.matrix_world.inverted()@o.matrix_world); me.transform(Matrix.Rotation(math.pi/2,4,'X')@Matrix.Scale(.01,4))
sc2=bpy.data.scenes.new('icon'); n=bpy.data.objects.new('h',me); sc2.collection.objects.link(n); bpy.context.window.scene=sc2
co=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',co); co=co.reshape(-1,3); lo,hi=co.min(0),co.max(0); print('box',lo,hi)
bv=n.modifiers.new('b','BEVEL'); bv.width=.006; bv.segments=2; bv.limit_method='ANGLE'
cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; c=bpy.data.objects.new('c',cam); sc2.collection.objects.link(c); sc2.camera=c
sc2.render.resolution_x=W; sc2.render.resolution_y=H; sc2.render.resolution_percentage=100; sc2.render.film_transparent=True
ppm=min((X1-X0)/(hi[0]-lo[0]),(Y1-Y0)/(hi[2]-lo[2])); cam.ortho_scale=max(W,H)/ppm; cx=(lo[0]+hi[0])/2-((X0+X1)/2-W/2)/ppm; cz=(lo[2]+hi[2])/2+((Y0+Y1)/2-H/2)/ppm
c.location=(cx,-5,cz); c.rotation_euler=(math.pi/2,0,0)
for loc,e,s in (((-2,-4,3),190,2),((2.5,-3,1),80,2),((0,3,3),120,2)):
    l=bpy.data.lights.new('l','AREA'); l.energy=e; l.size=s; q=bpy.data.objects.new('l',l); q.location=loc; q.rotation_euler=(Vector((0,0,.7))-Vector(loc)).to_track_quat('-Z','Y').to_euler(); sc2.collection.objects.link(q)
w=bpy.data.worlds.new('w'); w.color=(.12,.12,.12); sc2.world=w
sc2.render.engine='CYCLES'; sc2.cycles.device='CPU'; sc2.cycles.samples=48; sc2.cycles.use_denoising=True; sc2.view_settings.view_transform='Standard'
sc2.render.image_settings.file_format='PNG'; sc2.render.image_settings.color_mode='RGBA'; sc2.render.filepath=out; bpy.ops.render.render(write_still=True); print('ICON ok')

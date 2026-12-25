"""Pictures of the boss.   blender -b <file.blend> --python view.py -- <out folder>"""
import bpy, sys, numpy as np
from mathutils import Vector
D=sys.argv[-1]; S=bpy.context.scene; S.render.engine=[e for e in('BLENDER_EEVEE','BLENDER_EEVEE_NEXT') if e in [i.identifier for i in S.render.bl_rna.properties['engine'].enum_items]][0]; S.view_settings.view_transform='Standard'; S.render.film_transparent=False
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.012,.016,.06,1); 
def lamp(k,e,r,c,**a): l=bpy.data.lights.new(k,k and 'SUN'); l.energy=e; l.color=c; o=bpy.data.objects.new(k,l); o.rotation_euler=r; S.collection.objects.link(o)
lamp('a',2.6,(.75,-.35,0),(1,1,1)); lamp('b',1.2,(1.2,.9,0),(.8,.8,1)); lamp('c',.8,(-1.2,0,3.1),(.7,.7,1)); amb=bpy.data.lights.new('d','SUN'); amb.energy=.7; o=bpy.data.objects.new('d',amb); o.rotation_euler=(3.0,0,0); S.collection.objects.link(o)
cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); S.collection.objects.link(cam); S.camera=cam; cam.data.lens=60; bpy.data.objects['Boss_Arm_Ball'].hide_render=True; F=bpy.data.objects['Snowman_Face']
def shot(n,at,frm,W,H,face=0,lens=60): cam.data.lens=lens; cam.location=frm; cam.rotation_euler=(Vector(at)-Vector(frm)).to_track_quat('-Z','Y').to_euler(); F['Face']=face; F.data.update(); F.update_tag(); S.render.resolution_x=W; S.render.resolution_y=H; S.render.filepath=D+'/'+n+'.png'; bpy.ops.render.render(write_still=True)
shot('front0',(0,0,1.36),(0,-7.4,1.5),900,900,0); shot('front1',(0,0,1.36),(0,-7.4,1.5),900,900,1); shot('q',(0,0,1.36),(4.3,-6,2.2),900,900,0); shot('back',(0,0,1.36),(-2.6,6.9,2.2),900,900,0)
shot('low',(0,0,1.6),(-1.3,-3.9,.5),900,900,2,40)
for i in range(8): shot(f'face{i}',(0,0,2.12),(.45,-3.6,2.05),420,420,i,75)

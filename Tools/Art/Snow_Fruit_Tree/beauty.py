# the sheet's own angles and background, with the game's snowballs: blender -b work.blend --python beauty.py -- front,right,back,left,low,rear3
import os,sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
a=sys.argv[sys.argv.index('--')+1:]; s=bpy.context.scene; s.frame_set(420); setup((900,820))
bg=next(n for n in s.world.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.001,.012,.022,1); bg.inputs[1].default_value=1
for o in bpy.data.objects:
    if o.type=='LIGHT': o.data.energy*=.95 if o.name=='key' else 1.6; o.data.color=(1,.98,.95) if o.name=='key' else (.75,.82,1)
l=bpy.data.lights.new('low','SUN'); l.energy=.9; l.color=(.75,.8,1); l.use_shadow=False; o=bpy.data.objects.new('low',l); o.rotation_euler=(math.radians(125),0,0); s.collection.objects.link(o)
m=mat('ball',(.78,.74,.95)); e=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); e.inputs['Emission Color'].default_value=(.45,.42,.6,1); e.inputs['Emission Strength'].default_value=.35
for i,p in SLOTS:
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=p-Vector((0,0,.225))); b=bpy.context.object; b.scale=(.28,.28,.222); b.data.materials.append(m)
VIEWS.update({k:(v[0],v[1],6.5) for k,v in VIEWS.items()})
shots('b',a[0].split(','))

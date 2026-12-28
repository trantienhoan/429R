import os
import sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
a=sys.argv[sys.argv.index('--')+1:]; bpy.context.scene.frame_set(420); setup((760,640))
if 'noballs' not in a: 
    for i,p in SLOTS:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=p-Vector((0,0,.225))); o=bpy.context.object; o.scale=(.28,.28,.222); o.data.materials.append(bpy.data.materials.get('ball') or mat('ball',(.80,.76,.97)))
shots('new',a[0].split(','))

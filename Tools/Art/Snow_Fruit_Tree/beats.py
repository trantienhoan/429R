import os
# the sheet's own cameras at the 5 beats, new over old
import sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
setup((560,500)); s=bpy.context.scene; new=bpy.data.objects['Pumpkin_Tree']; core=bpy.data.objects['Core_Preview']; old=bpy.data.objects['Pumpkin_Tree_Old']; st=bpy.data.objects['Stone_Pumpkin']
bpy.ops.mesh.primitive_plane_add(size=60); bpy.context.object.data.materials.append(mat('ground',(.05,.09,.11)))
s.camera=bpy.data.objects['Front 3Q']
for who in ('new',) if os.environ.get('NEWONLY') else ('new','old'):
    for o in (new,core): o.hide_render=who=='old'
    for o in (old,st): o.hide_render=who=='new'; o.hide_viewport=False
    for f in (150,240,360,390,420): s.frame_set(f); s.render.filepath=f'{W}/r_beat_{who}_{f}.png'; bpy.ops.render.render(write_still=True)

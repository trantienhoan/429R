import os
# growth at 150, 240, 360, 390, 420: the new tree over the old one; blender -b work.blend --python grow.py
import sys; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
setup((520,520)); s=bpy.context.scene
bpy.ops.mesh.primitive_plane_add(size=40); g=bpy.context.object; g.data.materials.append(mat('ground',(.10,.13,.16)))
c=bpy.data.cameras.new('g'); cam=bpy.data.objects.new('g',c); s.collection.objects.link(cam); s.camera=cam; look(cam,(0,0,2.5),(3.2,-9.5,3.2),lens=38)
new=bpy.data.objects['Pumpkin_Tree']; core=bpy.data.objects['Core_Preview']; old=bpy.data.objects['Pumpkin_Tree_Old']; st=bpy.data.objects['Stone_Pumpkin']
for who in ('new',) if os.environ.get('NEWONLY') else ('new','old'):
    for o in (new,core): o.hide_render=who=='old'
    for o in (old,st): o.hide_render=who=='new'; o.hide_viewport=False
    for f in (150,240,300,360,375,390,405,420): s.frame_set(f); s.render.filepath=f'{W}/r_g{who}_{f}.png'; bpy.ops.render.render(write_still=True)
s.frame_set(240); dg=bpy.context.evaluated_depsgraph_get()
for f in (0,120,150,240,360,390,420):
    s.frame_set(f); q=[]
    for o in (new,old):
        e=o.evaluated_get(bpy.context.evaluated_depsgraph_get()); m=e.to_mesh(); z=[(e.matrix_world@v.co) for v in m.vertices]; q.append((round(min(v.z for v in z),2),round(max(v.z for v in z),2),round(max(v.x for v in z)-min(v.x for v in z),2),round(max(v.y for v in z)-min(v.y for v in z),2))); e.to_mesh_clear()
    print('frame',f,'new low/top/wide/deep',q[0],'old',q[1])

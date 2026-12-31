from pathlib import Path
import bpy as b
p=Path(__file__).resolve().parent
def check(path):
 b.ops.wm.open_mainfile(filepath=str(path))
 o=b.data.objects['Pie_Knight'];m=o.data
 return ([v.co[:] for v in m.vertices],[tuple(f.vertices) for f in m.polygons],[l.uv[:] for l in m.uv_layers.active.data],[tuple((g.group,g.weight) for g in v.groups) for v in m.vertices],o.data.materials[0].name,[(n.image.name,n.image.size[:]) for n in o.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE' and n.image])
src=check(p.parents[3]/'Assets/Blender/Knight_429.blend')
for n in ('Knight-Clover.blend','420-Reveal.blend'):
 dst=check(p/n)
 print(n,[a==b1 for a,b1 in zip(src,dst)],dst[-1],flush=True)
 assert src==dst


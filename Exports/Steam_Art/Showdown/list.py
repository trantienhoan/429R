import bpy
from collections import Counter
D=bpy.data
print('LIST',Counter(o.name.split('.')[0].split('_')[0] for o in bpy.context.scene.objects if not o.hide_render).most_common(55))
print('KN',[(o.name,len(o.data.vertices)) for o in D.objects if o.type=='MESH' and 'Pie_Knight' in o.name][:20])
with D.libraries.load('C:/Github_Repository/429R/Assets/Blender/Knight_429.blend') as (a,b):
 print('NEW',a.objects[:55])
print('FIND',list(set(o.name.split('.')[0][:12] for o in D.objects if any(t in o.name.lower() for t in ['tree','snow','leaf','fruit','ember','xmas']) and not o.hide_render))[:55])

print(Counter('_'.join(o.name.split('_')[:2]).split('.')[0] for o in D.objects if o.name.startswith(('ST_','XS_','LP_')) and not o.hide_render))
print(Counter('_'.join(o.name.split('_')[:3]).split('.')[0] for o in D.objects if o.name.startswith('XS_Art')))
with D.libraries.load('C:/Github_Repository/429R/Assets/Blender/Knight_429.blend') as (a,b):b.objects=[n for n in a.objects if n.startswith('Pie_Knight')]
for n in b.objects:
 if n.type!='MESH':continue
 old=D.objects[n.name.split('.')[0]]
 print(n.name,len(n.data.vertices),[m.name for m in n.data.materials],[m.name for m in old.data.materials],(n.data.vertices[0].co-old.data.vertices[0].co).length,[g.name for g in n.vertex_groups][:2],[g.name for g in old.vertex_groups][:2])

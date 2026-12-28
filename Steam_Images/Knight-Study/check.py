import bpy,bmesh
from mathutils import Vector
D=bpy.data.objects
s=D['Pie_Knight_Sword']
a=D['Pie_Knight_Armature']
print(s.matrix_world)
for b in a.pose.bones:
 if 'RightHand' in b.name and ('1' in b.name or b.name.endswith('Hand')):print(b.name,s.matrix_world.inverted()@a.matrix_world@b.head)
bm=bmesh.new();bm.from_mesh(s.data)
seen=set()
for v in bm.verts:
 if v in seen:continue
 q=[v];seen.add(v)
 for p in q:
  for e in p.link_edges:
   u=e.other_vert(p)
   if u not in seen:q.append(u);seen.add(u)
 print(v.index,len(q),[(round(min(k),3),round(max(k),3)) for k in zip(*(p.co for p in q))])
print(sorted(set(round(v.co.z,3) for v in s.data.vertices)))

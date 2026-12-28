import bpy,bmesh
s=bpy.data.objects['Pie_Knight_Sword']
bm=bmesh.new();bm.from_mesh(s.data)
seen=set()
for v in bm.verts:
 if v in seen:continue
 q=[v];seen.add(v)
 for p in q:
  for e in p.link_edges:
   u=e.other_vert(p)
   if u not in seen:q.append(u);seen.add(u)
 if v.index in [34,50]:print([(round(p.co.x,3),round(p.co.y,3),round(p.co.z,3)) for p in q][:16])

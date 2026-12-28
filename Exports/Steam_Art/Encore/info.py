import bpy,os,sys
root=os.path.dirname(os.path.abspath(__file__))
exec(open(root+'/../Frost/render.py').read().split('shots={')[0])
for n in ['Hips','LeftHand','RightHand','LeftFoot','RightFoot','LeftLeg','RightLeg','LeftArm','RightArm','Head']:print(n,head_w(n))
print(SW.parent,SW.parent_bone, SW.matrix_world,SW.bound_box[0][:],SW.bound_box[6][:])
for o in SC.objects:
 if o.name.startswith(('Pie_Knight','V6_Sword','V6_Spark')) and not o.hide_render:print(o.name,o.parent and o.parent.name, o.location)
print(BOSS.dimensions,[m.name for m in BOSS.data.materials])
import bmesh
bm=bmesh.new();bm.from_mesh(BOSS.data);bm.transform(BOSS.matrix_world)
seen=set()
for v in bm.verts:
 if v in seen:continue
 q=[v];seen.add(v)
 for p in q:
  for e in p.link_edges:
   u=e.other_vert(p)
   if u not in seen:q.append(u);seen.add(u)
 c=sum((p.co for p in q),Vector())/len(q)
 if (c-FACE_USER).length<1.4:print(v.index,len(q),tuple(round(z,2) for z in c),round(max((p.co-c).length for p in q),2))

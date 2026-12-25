import bpy, bmesh, numpy as np
bpy.ops.wm.open_mainfile(filepath='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/roach/Cockroach_Snow.blend'); o=bpy.data.objects['Cockroach_Snow']; bm=bmesh.new(); bm.from_mesh(o.data); seen=set(); n=bad=0
for f in bm.faces:
    if f.index in seen: continue
    st=[f]; isl=[]; seen.add(f.index)
    while st:
        g=st.pop(); isl.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.index not in seen: seen.add(h.index); st.append(h)
    if len(isl)==3:
        n+=1; vs={v for g in isl for v in g.verts}; c=sum((v.co for v in vs),isl[0].verts[0].co*0)/len(vs); bad+=any(g.normal.dot(g.calc_center_median()-c)<=0 for g in isl)
ws=[sum(g.weight for g in v.groups) for v in o.data.vertices]; print('## thorns',n,'facing in',bad,'weights',round(min(ws),3),round(max(ws),3),'most bones',max(len(v.groups) for v in o.data.vertices),'lowest',round(min(v.co.z for v in o.data.vertices),4))

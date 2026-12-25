import bpy, bmesh, numpy as np
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/roach/'; bpy.ops.wm.open_mainfile(filepath=D+'Cockroach_Snow.blend')
for o in (bpy.data.objects['Cockroach_Snow'],bpy.data.objects['Cockroach_Snow_Face']):
    m=o.data; bm=bmesh.new(); bm.from_mesh(m); W=[sum(g.weight for g in v.groups) for v in m.vertices]; uv=m.uv_layers[0].data; cn=m.corner_normals
    u={(l.vertex_index,tuple(round(x,3) for x in cn[l.index].vector),round(uv[l.index].uv.x,4),round(uv[l.index].uv.y,4)) for l in m.loops}
    P=np.array([v.co[:] for v in m.vertices]); U=np.array([d.uv[:] for d in uv])
    print('##',o.name,'game verts',len(u),'tris',sum(len(p.vertices)-2 for p in m.polygons),'weights',round(min(W),3),round(max(W),3),'most bones per vert',max(len(v.groups) for v in m.vertices),'open edges',sum(e.is_boundary for e in bm.edges),'zero faces',sum(f.calc_area()<1e-9 for f in bm.faces),'size',P.min(0).round(3),P.max(0).round(3),'uv',U.min(0).round(3),U.max(0).round(3))
    vol=0
    part=[x.value for x in m.attributes['part'].data] if 'part' in m.attributes else None
    if part:
        for k in sorted(set(part)):
            fs=[p for p,a in zip(m.polygons,part) if a==k]; seen={}
            c=np.mean([p.center[:] for p in fs],0); print('   part',k,'volume sign', round(sum(np.dot(p.center[:],p.normal[:])*p.area for p in fs)/3*1e6,1))

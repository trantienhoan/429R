import bpy
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Cockroach_Enemy_NEW.blend'); m=bpy.data.objects['Cockroach_Smol'].data; uv=m.uv_layers[0].data; cn=m.corner_normals
print('## game roach tris',sum(len(p.vertices)-2 for p in m.polygons),'game verts',len({(l.vertex_index,tuple(round(x,3) for x in cn[l.index].vector),round(uv[l.index].uv.x,4),round(uv[l.index].uv.y,4)) for l in m.loops}))

"""Run in background on local .blend files. Never saves the blend."""
import bpy, json, sys, hashlib, struct
from pathlib import Path
def digest(items):
    h=hashlib.sha256()
    for row in items:
        h.update(repr(row).encode('utf8')+b'\n')
    return h.hexdigest()
def rounded(v):
    return tuple(round(x,6) for x in v)
def matrix(m):
    return [rounded(row) for row in m]
def info(o):
    d=o.data
    a=dict(name=o.name,kind=o.type,parent=o.parent.name if o.parent else None,scale=rounded(o.scale),collections=sorted(c.name for c in o.users_collection))
    if o.type=='ARMATURE':
        a['rest']={b.name:dict(parent=b.parent.name if b.parent else None,bind=matrix(b.matrix_local),deforms=b.use_deform) for b in d.bones}
    elif o.type=='MESH':
        d.calc_loop_triangles()
        a.update(vertices=len(d.vertices),triangles=len(d.loop_triangles),slots=[s.name for s in o.material_slots],
            group_names=[g.name for g in o.vertex_groups],rigs=[m.object.name for m in o.modifiers if m.type=='ARMATURE' and m.object],
            topology=digest(tuple(p.vertices) for p in d.polygons),
            vertex_positions=digest(rounded(v.co) for v in d.vertices),
            material_indices=digest(p.material_index for p in d.polygons),
            weights=digest(tuple((g.group,round(g.weight,6)) for g in v.groups) for v in d.vertices),
            uv={u.name:digest(rounded(t.uv) for t in u.data) for u in d.uv_layers})
    return a
dst=Path(sys.argv[sys.argv.index('--')+1])
dst.parent.mkdir(parents=True,exist_ok=True)
with dst.open('x',encoding='utf8') as f:
    json.dump(dict(file=bpy.data.filepath,version=bpy.app.version_string,actions={a.name:rounded(a.frame_range) for a in bpy.data.actions},objects=[info(o) for o in bpy.data.objects if o.type in {'MESH','ARMATURE'}]),f,indent=2)
print('429 audit',dst)

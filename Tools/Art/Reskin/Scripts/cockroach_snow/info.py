import bpy, numpy as np, collections, sys
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/'+sys.argv[-1])
for o in bpy.data.objects: print('OBJ',o.name,o.type,o.parent and o.parent.name,[round(x,3) for x in o.location],[round(x,3) for x in o.scale],[round(x,2) for x in o.rotation_euler], len(o.data.vertices) if o.type=='MESH' else '')
ar=next(o for o in bpy.data.objects if o.type=='ARMATURE'); M=ar.matrix_world
for b in ar.data.bones:
    if b.use_deform and not b.name.endswith('.L'): print('BONE',b.name,b.parent and b.parent.name,[round(x,3) for x in M@b.head_local],[round(x,3) for x in M@b.tail_local])
print('NODEF',[b.name for b in ar.data.bones if not b.use_deform])
print('ACT',[(a.name,[int(x) for x in a.frame_range]) for a in bpy.data.actions])
o=bpy.data.objects['Cockroach_Smol']; P=np.array([(o.matrix_world@v.co)[:] for v in o.data.vertices]); gn=[x.name for x in o.vertex_groups]
dom=[gn[max(v.groups,key=lambda q:q.weight).group] for v in o.data.vertices]; c=collections.Counter(dom)
for k in sorted(c):
    if not k.endswith('.L'): q=P[[i for i,x in enumerate(dom) if x==k]]; print('DOM',k,c[k],q.min(0).round(3),q.max(0).round(3))

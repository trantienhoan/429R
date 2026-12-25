import bpy, numpy as np, collections
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Spider_Enemy_NEW.blend')
for o in bpy.data.objects: print('OBJ',o.name,o.type,o.parent and o.parent.name,[round(x,3) for x in o.location],[round(x,3) for x in o.scale],[round(x,2) for x in o.rotation_euler], len(o.data.vertices) if o.type=='MESH' else '')
ar=next(o for o in bpy.data.objects if o.type=='ARMATURE')
M=ar.matrix_world
for b in ar.data.bones:
    if b.use_deform and not b.name.endswith('.L') and '.001' not in b.name: print('BONE',b.name,b.parent and b.parent.name,[round(x,3) for x in M@b.head_local],[round(x,3) for x in M@b.tail_local])
print('ACT',[(a.name,[int(x) for x in a.frame_range]) for a in bpy.data.actions])
g={o.name:np.array([(o.matrix_world@v.co)[:] for v in o.data.vertices]) for o in bpy.data.objects if o.type=='MESH' and 'pider' in o.name}
with bpy.data.libraries.load('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/spider1/live_before.blend') as (a,b): b.objects=['Spider_Smol']
o=bpy.data.objects[[k for k in bpy.data.objects.keys() if k.startswith('Spider_Smol') and bpy.data.objects[k].get('fbx')][0]]
P=np.array([v.co[:] for v in o.data.vertices])
for k,Q in g.items():
    d=np.sqrt(((P[:,None]-Q[None])**2).sum(-1)); print('CMP',k,len(Q),'user verts not in it',(d.min(1)>1e-4).sum(),'its verts gone',(d.min(0)>1e-4).sum(), Q.min(0).round(3),Q.max(0).round(3))
gn=[x.name for x in o.vertex_groups]
dom=[gn[max(v.groups,key=lambda q:q.weight).group] for v in o.data.vertices]
c=collections.Counter(dom)
for k in sorted(c):
    if k.endswith('.L'): continue
    q=P[[i for i,x in enumerate(dom) if x==k]]; print('DOM',k,c[k],q.min(0).round(3),q.max(0).round(3),'c',q.mean(0).round(3))
fd=collections.Counter()
for f in o.data.polygons: fd[collections.Counter(dom[v] for v in f.vertices).most_common(1)[0][0][:4]]+=len(f.vertices)-2
print('TRIS',dict(fd)); print('SMOOTH',sum(f.use_smooth for f in o.data.polygons),len(o.data.polygons))
# head outline: verts of the head group listed by y slice
H=[i for i,x in enumerate(dom) if x in('Head','Spine') or x.startswith('Eye')]
q=P[H]
for y0 in np.arange(-.17,.12,.02):
    s=q[(q[:,1]>=y0)&(q[:,1]<y0+.02)]
    if len(s): print('SLICE',round(y0,2),len(s),'x',s[:,0].min().round(3),s[:,0].max().round(3),'z',s[:,2].min().round(3),s[:,2].max().round(3))
B=[i for i,x in enumerate(dom) if x=='Butt']; q=P[B]
for y0 in np.arange(0,.6,.05):
    s=q[(q[:,1]>=y0)&(q[:,1]<y0+.05)]
    if len(s): print('BUTT',round(y0,2),len(s),'x',s[:,0].min().round(3),s[:,0].max().round(3),'z',s[:,2].min().round(3),s[:,2].max().round(3))

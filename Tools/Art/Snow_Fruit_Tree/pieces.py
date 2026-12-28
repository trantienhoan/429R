# the leaves for 4, 5, 6 and 9 seed pieces, worked out like SeedTreeLeaves.cs does; blender -b work.blend --python pieces.py -- 4,9 eye,front
import sys, os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
import bmesh, numpy as np
from mathutils import Quaternion, kdtree
a=sys.argv[sys.argv.index('--')+1:]; o=bpy.data.objects['Pumpkin_Tree']; me=o.data; bpy.context.scene.frame_set(420); setup((760,640))
for i,p in SLOTS:
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=p-Vector((0,0,.225))); b=bpy.context.object; b.scale=(.28,.28,.222); b.data.materials.append(bpy.data.materials.get('ball') or mat('ball',(.80,.76,.97)))
bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); seen=set(); isl=[]
for f in bm.faces:
    if f.material_index!=1 or f in seen: continue
    st=[f]; seen.add(f); n=[]
    while st:
        x=st.pop(); n.append(x)
        for v in x.verts:
            for y in v.link_faces:
                if y not in seen and y.material_index==1: seen.add(y); st.append(y)
    isl.append(n)
vs=[list({v for f in n for v in f.verts}) for n in isl]; mid=np.array([np.mean([v.co for v in q],0) for q in vs])
bark=[v.co for v in bm.verts if any(f.material_index==0 for f in v.link_faces)]; kd=kdtree.KDTree(len(bark)); [kd.insert(c,i) for i,c in enumerate(bark)]; kd.balance()
size=max((v.co-Vector(mid[k])).length for k,q in enumerate(vs) for v in q); print('islands',len(isl),'biggest leaf reach',round(size,2))
buds=[min(((kd.find(v.co)[2],tuple(v.co)) for v in q))[1] for q in vs]
far=[(round((Vector(buds[k])-Vector(mid[k])).length,2)) for k in range(len(isl)) if len(isl[k])>60]; print('big ones: bud to middle',far)
crown=mid.mean(0); nxt=int(((mid-crown)**2).sum(1).argmin()); gap=np.full(len(mid),1e9); taken=np.zeros(len(mid),bool); od=[]
for _ in range(len(mid)): od.append(nxt); taken[nxt]=True; gap=np.minimum(gap,((mid-mid[nxt])**2).sum(1)); nxt=int(np.where(taken,-1,gap).argmax())
print('big ones at',sorted(od.index(k) for k in range(len(isl)) if len(isl[k])>60)); turns=[110,140,165,125]; names=[]
o.hide_render=True; uv=bm.loops.layers.uv[0]
for pc in map(int,a[0].split(',')):
    n=len(isl); count=round(n*min(2.6,max(.2,1+.4*(pc-5)))); b2=bmesh.new(); u2=b2.loops.layers.uv.new('UVMap'); m={}
    def put(f,fn,key):
        q=[]
        for v in f.verts:
            if (key,v.index) not in m: m[(key,v.index)]=b2.verts.new(fn(v.co))
            q.append(m[(key,v.index)])
        g=b2.faces.new(q); g.material_index=f.material_index
        for l,k in zip(g.loops,f.loops): l[u2].uv=k[uv].uv
    for f in bm.faces:
        if f.material_index==0: put(f,lambda c:c,'w')
    for k in od[:min(n,count)]:
        for f in isl[k]: put(f,lambda c:c,('l',k))
    for k in range(max(0,count-n)):
        L=od[k%n]; r=k//n; an=turns[(k*7+r*3)%4]*(-1 if k%2 else 1); q=Quaternion((0,0,1),math.radians(an)); bd=Vector(buds[L])
        for f in isl[L]: put(f,lambda c:bd+q@((c-bd)*.9),('c',k))
    M=bpy.data.meshes.new('p%d'%pc); b2.to_mesh(M); [M.materials.append(x) for x in me.materials]; O=bpy.data.objects.new('p%d'%pc,M); bpy.context.scene.collection.objects.link(O)
    print(pc,'pieces',count,'leaves, triangles',len(M.polygons),'height',round(max(v.co.z for v in M.vertices),2),'reach x',round(min(v.co.x for v in M.vertices),2),round(max(v.co.x for v in M.vertices),2),'y',round(min(v.co.y for v in M.vertices),2),round(max(v.co.y for v in M.vertices),2))
    shots('p%d'%pc,a[1].split(',')); O.hide_render=True

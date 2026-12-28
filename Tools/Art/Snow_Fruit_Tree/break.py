import os
# The winter tree's 18 broken pieces: every face goes to the old piece nearest to it, so each new piece flies from the same place with the
# same collider. Wood is closed where it was cut. blender -b work.blend --python break.py -> pieces.blend + Snow_Fruit_Tree_Drop.fbx
import bpy, bmesh, sys
from mathutils import Vector, kdtree
W=os.path.dirname(os.path.abspath(__file__))+'/'
OLD='C:/Github_Repository/429R/Assets/Models/Bedroom_Stuffs/Furniture_Drops/Pumpkin_Tree_Drop.fbx'
bpy.context.scene.frame_set(420); before=set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=OLD); bpy.context.view_layer.update()
olds=sorted((o for o in set(bpy.data.objects)-before if o.type=='MESH'),key=lambda o:o.name)
pts=[(o.matrix_world@v.co,k) for k,o in enumerate(olds) for v in o.data.vertices]; kd=kdtree.KDTree(len(pts)); [kd.insert(p,i) for i,(p,_) in enumerate(pts)]; kd.balance()
src=bpy.data.objects['Pumpkin_Tree'].data; bm=bmesh.new(); bm.from_mesh(src); uv=bm.loops.layers.uv[0]
who={}
def isl(f0,mi):
    st=[f0]; got={f0}
    while st:
        x=st.pop()
        for v in x.verts:
            for y in v.link_faces:
                if y not in got and y.material_index==mi: got.add(y); st.append(y)
    return got
done=set(); parts=[]
for f in bm.faces:
    if f in done: continue
    g=isl(f,f.material_index); done|=g; parts.append(g)
parts.sort(key=len,reverse=True)
def owner(p): return pts[kd.find(p)[1]][1]
wood=parts[0] if next(iter(parts[0])).material_index==0 else max((p for p in parts if next(iter(p)).material_index==0),key=len)
for p in parts:
    if p is wood:
        for f in p: who[f]=owner(f.calc_center_median())
    else:                                                  # a leaf, a stem, a sap line, a peg: whole
        c=sum((f.calc_center_median() for f in p),Vector())/len(p); k=owner(c)
        for f in p: who[f]=k
# sap lines cross several pieces of wood: face by face
for p in parts:
    if p is not wood and next(iter(p)).material_index==0 and len(p)>36:
        for f in p: who[f]=owner(f.calc_center_median())
# lone specks of wood go with their neighbours
for _ in range(4):
    for f in wood:
        n=[who[y] for e in f.edges for y in e.link_faces if y is not f]
        if n and n.count(who[f])==0: who[f]=max(set(n),key=n.count)
cen=lambda p: sum((f.calc_center_median() for f in p),Vector())/len(p)
def many(k): return sum(1 for f in who if who[f]==k)
small=[p for p in parts if p is not wood and 8<=len(p)<=36]
for k,o in enumerate(olds):                                # a twig tip that got next to nothing takes the nearest stem or leaf of a bigger piece
    if many(k)>=10: continue
    c=o.matrix_world.translation
    for p in sorted(small,key=lambda p:(cen(p)-c).length):
        h=who[next(iter(p))]
        if h!=k and many(h)>len(p)+40:
            for f in p: who[f]=k
            break
new=[]
for k,o in enumerate(olds):
    b=bmesh.new(); u=b.loops.layers.uv.new('UVMap'); m={}; inv=o.matrix_world.inverted()
    for f in bm.faces:
        if who[f]!=k: continue
        q=[]
        for v in f.verts:
            if v.index not in m: m[v.index]=b.verts.new(inv@v.co)
            q.append(m[v.index])
        g=b.faces.new(q); g.material_index=f.material_index
        for l,s in zip(g.loops,f.loops): l[u].uv=s[uv].uv
    wd=[e for e in b.edges if e.is_boundary and e.link_faces[0].material_index==0 and len(e.link_faces)==1]
    if wd:
        r=bmesh.ops.holes_fill(b,edges=wd,sides=0)
        for f in r['faces']:
            f.material_index=0
            for l in f.loops: l[u].uv=(.80,.125)           # fresh pale wood where it broke
    bmesh.ops.triangulate(b,faces=b.faces)
    bmesh.ops.recalc_face_normals(b,faces=[f for f in b.faces if f.material_index==0])
    M=bpy.data.meshes.new('Snow_Tree_Piece_%03d'%k); b.to_mesh(M); [M.materials.append(x) for x in src.materials]
    O=bpy.data.objects.new(M.name,M); O.matrix_world=o.matrix_world.copy(); bpy.context.scene.collection.objects.link(O); new.append(O)
    c=[O.matrix_world@v.co for v in M.vertices]
    print(M.name,'faces',len(M.polygons),'wood',sum(1 for p in M.polygons if p.material_index==0),[(round(min(v[i] for v in c),2),round(max(v[i] for v in c),2)) for i in range(3)])
    while len(M.materials)>1: M.materials.pop()          # one material: the prefab's pieces have one slot each, and wood and leaves share the picture
    M.polygons.foreach_set('material_index',[0]*len(M.polygons)); M.update()
print('faces in all',sum(len(o.data.polygons) for o in new))
for o in olds: bpy.data.objects.remove(o)
for o in bpy.context.view_layer.objects: o.select_set(False)
for o in new: o.select_set(True)
bpy.context.view_layer.objects.active=new[0]
bpy.ops.export_scene.fbx(filepath=W+'Snow_Fruit_Tree_Drop.fbx',use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',axis_forward='-Z',axis_up='Y',bake_space_transform=False,mesh_smooth_type='OFF',bake_anim=False,path_mode='AUTO')
bpy.ops.wm.save_as_mainfile(filepath=W+'pieces.blend',compress=True)
# a look at them, pulled apart
sys.path.insert(0,W); from lib import *
for o in bpy.data.objects:
    if o.type=='MESH' and o not in new: o.hide_render=True
setup((900,700)); mid=Vector((0,0,2.6))
for o in new:
    c=sum((o.matrix_world@v.co for v in o.data.vertices),Vector())/max(1,len(o.data.vertices)); o.location+=(c-mid)*.55
s=bpy.context.scene; c=bpy.data.cameras.new('g'); cam=bpy.data.objects.new('g',c); s.collection.objects.link(cam); s.camera=cam
for n,fr in (('a',(5,-13,6)),('b',(-6,13,5))): look(cam,(0,0,2.8),fr,lens=38); s.render.filepath=f'{W}/r_break_{n}.png'; bpy.ops.render.render(write_still=True)

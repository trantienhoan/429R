"""Shared parts for the Christmas bugs (spider_snow has its own older copy of these). exec this after setting BLEND, HEAD_C, HEAD_R."""
import os
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
import bmesh; from mathutils import Vector; from mathutils.bvhtree import BVHTree
V=lambda *a:np.array(a,float); nz=lambda v:v/np.linalg.norm(v)
def bones(blend):
    bpy.ops.wm.open_mainfile(filepath=blend); ar=next(o for o in bpy.data.objects if o.type=='ARMATURE'); r={b.name:(np.array(ar.matrix_world@b.head_local),np.array(ar.matrix_world@b.tail_local)) for b in ar.data.bones}
    bpy.ops.wm.read_factory_settings(use_empty=True); return r
verts,faces,uvs,part,wts,smooth=[],[],[],[],[],[]
PX=512.
def add(vs,fs,us,p,ws,sm=False):
    n=len(verts); verts.extend([tuple(v) for v in vs]); wts.extend(ws)
    for f,u in zip(fs,us): faces.append([n+i for i in f]); uvs.append([(a/PX,b/PX) for a,b in u]); part.append(p); smooth.append(sm)
def pebble(n,seed,sym=False,jit=.3,relax=6):
    """Points on a ball -> one flat facet per point (cut planes touching the ball). Returns verts, faces, centres."""
    r=np.random.RandomState(seed)
    def unit(q): return q/np.linalg.norm(q,axis=1,keepdims=True)
    if sym:
        k=n//2; q=unit(r.normal(size=(k,3))); q[:,0]=np.abs(q[:,0])+.05; q=unit(q)
        full=lambda q:np.concatenate([q,q*[-1,1,1]])
    else: q=unit(r.normal(size=(n,3))); full=lambda q:q
    for it in range(260):
        a=full(q); d=q[:,None]-a[None]; l=np.linalg.norm(d,axis=2)+1e-9; l[l<1e-6]=1e9; q=unit(q+ (d/l[...,None]**3).sum(1)*.35/n)
        if sym: q[:,0]=np.maximum(q[:,0],.02)
    q=unit(q+r.normal(size=q.shape)*jit*np.sqrt(4*np.pi/n)*.5); a=full(q)
    bm=bmesh.new(); [bm.verts.new(p) for p in a]; bmesh.ops.convex_hull(bm,input=bm.verts); bm.verts.ensure_lookup_table(); bmesh.ops.triangulate(bm,faces=bm.faces); bm.faces.ensure_lookup_table()
    vv=[np.linalg.solve(np.array([a[v.index] for v in f.verts]),np.ones(3)) for f in bm.faces]; ff=[]
    for i in range(len(a)):
        fs=[f.index for f in bm.verts[i].link_faces]; e1=nz(np.cross(a[i],V(.3,.5,.81))); e2=np.cross(a[i],e1); fs.sort(key=lambda k:np.arctan2(vv[k]@e2,vv[k]@e1)); ff.append(fs)
    bm.free(); bm=bmesh.new(); X=[bm.verts.new(v) for v in vv]
    for f in ff: bm.faces.new([X[i] for i in f])
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.16*np.sqrt(4*np.pi/n)); bm.verts.index_update(); vv=np.array([v.co[:] for v in bm.verts]); ff=[[v.index for v in f.verts] for f in bm.faces if len(f.verts)>2]; bm.free()
    return vv*.975,ff
def disc(vv,ff,axis,up,c,R,tmax,cap,capR):
    """Unfolds a ball as a flat round picture seen from `axis`; what is behind goes to a small second circle."""
    ax=nz(np.array(axis,float)); u=nz(np.array(up,float)-ax*(np.array(up,float)@ax)); s=np.cross(u,ax); out=[]
    for f in ff:
        m=nz(vv[f].mean(0)); back=np.arccos(np.clip(m@ax,-1,1))>tmax; a=-ax if back else ax; o,r,t=(cap,capR,np.pi-tmax+.35) if back else (c,R,tmax+.32); w=[]
        for p in vv[f]: p=nz(p); th=min(np.arccos(np.clip(p@a,-1,1)),t); q=p-a*(p@a); q=q/max(1e-6,np.linalg.norm(q)); w.append((o[0]+r*th/t*(q@s),o[1]+r*th/t*(q@u)))
        out.append(w)
    return out
HEX=[(-.62,1),(.62,1),(1.04,0),(.62,-1),(-.62,-1),(-1.04,0)]; COL=[(0,1),(1,2),(2,3),(3,4),(3,2),(2,1)]; SX,SW=8,21      # column edges in the strip
def tube(rings,side,p,x0=SX,sw=SW,tip=None,hexa=HEX,col=COL,w=None):
    vs,ws,fs,us=[],[],[],[]
    for c,d,a,b,wt,v in rings:
        d=nz(d); n=np.cross(d,w); n=n/np.linalg.norm(n)
        if p!='fang' and n@side<0: n=-n
        for i,(q,r) in enumerate(hexa): vs.append(c+w*q*a+n*r*b); ws.append(wt)
    k=len(hexa)
    for j in range(len(rings)-1):
        for i in range(k):
            i2=(i+1)%k; e=col[i]; f=[j*k+i,j*k+i2,(j+1)*k+i2,(j+1)*k+i]; v0,v1=rings[j][5],rings[j+1][5]; fs.append(f); us.append([(x0+sw*e[0],v0),(x0+sw*e[1],v0),(x0+sw*e[1],v1),(x0+sw*e[0],v1)])
    if tip:
        vs.append(tip[0]); ws.append(tip[1]); t=len(vs)-1; j=len(rings)-1
        for i in range(k): i2=(i+1)%k; e=col[i]; fs.append([j*k+i,j*k+i2,t]); us.append([(x0+sw*e[0],rings[j][5]),(x0+sw*e[1],rings[j][5]),(x0+sw*(e[0]+e[1])/2,tip[2])])
    add(vs,fs,us,p,ws)
def mir(v,Z): return v*V(-1,1,1) if Z else v
def make(name,vs,fs,us,sm,ws):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(map(float,v)) for v in vs],[],fs); ul=me.uv_layers.new(name='UVMap'); i=0
    for p,u in zip(me.polygons,us):
        for l,c in zip(p.loop_indices,u): ul.data[l].uv=c
    for p,s in zip(me.polygons,sm): p.use_smooth=s
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    for i,w in enumerate(ws):
        for g,x in w.items(): (o.vertex_groups.get(g) or o.vertex_groups.new(name=g)).add([i],x,'REPLACE')
    return o
def face_patch(name,hv,hf,HEAD_C,HEAD_R,FA=np.radians(69),FZ=-.004,FH=.064,lift=1.012):
    """The head's own front facets, a hair in front of them, cut to the window of one face cell (cell 0 = top left)."""
    bm=bmesh.new(); X=[bm.verts.new(v*HEAD_R*lift+HEAD_C) for v in hv]; [bm.faces.new([X[i] for i in f]) for f in hf]; geo=lambda:bm.verts[:]+bm.edges[:]+bm.faces[:]
    for co,no in ((HEAD_C+V(0,0,FZ+FH),V(0,0,1)),(HEAD_C+V(0,0,FZ-FH),V(0,0,-1)),(HEAD_C,V(np.cos(FA),np.sin(FA),0)),(HEAD_C,V(-np.cos(FA),np.sin(FA),0))): bmesh.ops.bisect_plane(bm,geom=geo(),plane_co=co,plane_no=no,clear_outer=True)
    bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bmesh.ops.subdivide_edges(bm,edges=[e for e in bm.edges if e.calc_length()>.03],cuts=1,use_grid_fill=True); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    if sum(f.normal.dot(f.calc_center_median()-Vector(HEAD_C)) for f in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    bm.verts.index_update(); vs=[np.array(v.co[:]) for v in bm.verts]; fs=[[v.index for v in f.verts] for f in bm.faces]; bm.free()
    def fuv(p): q=p-HEAD_C; az=np.arctan2(q[0]/HEAD_R[0],-q[1]/HEAD_R[1]); return ((az/FA*.5+.5)*.5,.75+((q[2]-FZ)/FH*.5+.5)*.25)
    o=make(name,vs,fs,[[fuv(vs[i]) for i in f] for f in fs],[True]*len(fs),[{'Head':1}]*len(vs)); o.data.normals_split_custom_set_from_vertices([tuple(nz((v-HEAD_C)/HEAD_R)) for v in vs]); return o
def rim_dist(b,me,m):
    """Distance from each texel to the rim of its own flat face."""
    d=np.full(m.sum(),9.,np.float32); fa=b.fa[m]; P=b.P[m]
    for i in np.unique(fa):
        k=fa==i; v=np.array([me.vertices[j].co[:] for j in me.polygons[i].vertices]); p=P[k]; dd=np.full(len(p),9.)
        for a,c in zip(v,np.roll(v,-1,0)): e=c-a; t=np.clip(((p-a)@e)/max(1e-9,e@e),0,1); dd=np.minimum(dd,np.linalg.norm(p-a-t[:,None]*e,axis=1))
        d[k]=dd
    return d
def save_half(b,col,path,bg):
    a=np.zeros((1024,1024,3),np.float32); a[:]=C(bg); col=np.clip(col,0,1); a[b.mask]=col; a.reshape(-1,3)[b.dst]=col[b.src]; a=a.reshape(512,2,512,2,3).mean((1,3))
    im=bpy.data.images.new('t',512,512,alpha=False); im.pixels.foreach_set(np.concatenate([a,np.ones((512,512,1),np.float32)],2).ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save(); bpy.data.images.remove(im)
def face_material(name,img):
    """Cut-out face sheet; the object's own "Face" property (0-7) picks the cell."""
    mf=bpy.data.materials.new(name); mf.use_nodes=True; nt=mf.node_tree; nt.nodes.clear(); N=lambda t,x,y:(lambda n:(setattr(n,'location',(x,y)),n)[1])(nt.nodes.new(t)); K=nt.links.new
    out=N('ShaderNodeOutputMaterial',900,0); bs=N('ShaderNodeBsdfPrincipled',600,0); ti=N('ShaderNodeTexImage',250,0); ti.image=img; ti.interpolation='Linear'
    uvn=N('ShaderNodeUVMap',-150,150); uvn.uv_map='UVMap'; atn=N('ShaderNodeAttribute',-950,-100); atn.attribute_type='OBJECT'; atn.attribute_name='Face'
    def mth(op,x,y,a,bv=None):
        n=N('ShaderNodeMath',x,y); n.operation=op; K(a,n.inputs[0]); 
        if bv is not None: n.inputs[1].default_value=bv
        return n.outputs[0]
    fi=atn.outputs['Factor' if 'Factor' in atn.outputs else 'Fac']; fr=mth('ROUND',-770,-100,fi); cx_=mth('MULTIPLY',-400,-60,mth('MODULO',-590,-60,fr,2.),.5); cy=mth('MULTIPLY',-400,-240,mth('FLOOR',-500,-300,mth('DIVIDE',-590,-240,fr,2.)),-.25)
    co=N('ShaderNodeCombineXYZ',-200,-120); K(cx_,co.inputs[0]); K(cy,co.inputs[1]); va=N('ShaderNodeVectorMath',50,0); va.operation='ADD'; K(uvn.outputs[0],va.inputs[0]); K(co.outputs[0],va.inputs[1]); K(va.outputs[0],ti.inputs[0])
    K(ti.outputs[0],bs.inputs['Base Color']); K(ti.outputs[0],bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value=.55; bs.inputs['Roughness'].default_value=.6
    gt=mth('GREATER_THAN',400,-250,ti.outputs[1],.5); K(gt,bs.inputs['Alpha']); K(bs.outputs[0],out.inputs[0]); nt.nodes.active=ti
    return mf
FACES='0 Calm, 1 Attack, 2 Alert, 3 Hurt, 4 Laugh, 5 Dizzy, 6 Dead, 7 Sleepy'
def face_prop(o,v=0): o['Face']=v; o.id_properties_ui('Face').update(min=0,max=7,soft_min=0,soft_max=7,description=FACES)

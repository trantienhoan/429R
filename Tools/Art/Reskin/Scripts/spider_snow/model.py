"""Christmas spider (Spider_Smol): snowball back, big round head, thick legs, ice fangs, holly + a separate swap-face patch.
Same skeleton, same bone names, every part moved by the bones that moved it before."""
import os
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
import bmesh; from mathutils import Vector, geometry; from mathutils.bvhtree import BVHTree
D=JOB+'spider1/'; SEED=int(os.environ.get('SEED',4)); V=lambda *a:np.array(a,float); nz=lambda v:v/np.linalg.norm(v)
B={}                                                         # rest positions of the game's bones, right side (x < 0)
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Spider_Enemy_NEW.blend')
ar=next(o for o in bpy.data.objects if o.type=='ARMATURE'); B={b.name:(np.array(ar.matrix_world@b.head_local),np.array(ar.matrix_world@b.tail_local)) for b in ar.data.bones}
bpy.ops.wm.read_factory_settings(use_empty=True)
HEAD_C,HEAD_R=V(0,-.074,.218),V(.108,.104,.104); BALL_C,BALL_R=V(0,.305,.292),V(.224,.232,.198)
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
# ---- the snowball back and the head
bv,bf=pebble(72,SEED,False,.62); add(bv*BALL_R+BALL_C,bf,disc(bv,bf,(0,-.35,.94),(0,1,0),(132,380),126,1.72,(246,94),80),'ball',[{'Butt':1}]*len(bv))
hv,hf=pebble(44,11,True,.16); add(hv*HEAD_R+HEAD_C,hf,disc(hv,hf,(0,-1,.12),(0,0,1),(382,386),120,1.9,(382,60),46),'head',[{'Head':1}]*len(hv))
tv,tf=pebble(16,3,True,.1); add(tv*V(.078,.105,.045)+V(0,.035,.163),tf,disc(tv,tf,(0,0,-1),(0,1,0),(470,56),34,1.9,(470,130),28),'thorax',[{'Head':1}]*len(tv))
# ---- legs: square-ish tubes along the bones. The strip on the picture has 4 columns (outer, side, lower side, inner); all legs share it.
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
for Z in (0,1):
    sfx='.L' if Z else '.R'
    for g in ('M_Up_0','M2_Up_0','B_Up_0'):
        P=[mir(B[g+'1.R'][0],Z)]+[mir(B[g+f'{i}.R'][1],Z) for i in (1,2,3,4)]; b=[g+f'{i}{sfx}' for i in (1,2,3,4)]; t=[nz(P[i+1]-P[i]) for i in range(4)]
        w=nz(np.cross(t[0],t[1])); K=.029 if g[0]!='M' or g[1]=='2' else .027; side=nz(t[0]-t[1])
        rings=[(P[0]+t[0]*.0,t[0],K*.62,K*.62,{b[0]:1},20),(P[1]-t[0]*K*.80,t[0]+t[1]*.30,K*.94,K*.94,{b[0]:.8,b[1]:.2},82),(P[1]+t[1]*K*.80,t[0]*.30+t[1],K*1.02,K*1.02,{b[0]:.2,b[1]:.8},98),
               (P[2],t[1]+t[2],K*.86,K*.86,{b[1]:.5,b[2]:.5},140),(P[3]-t[2]*.004,t[2],K*.68,K*.68,{b[2]:1},166),(P[3]-t[2]*.004,t[2],K*.64,K*.64,{b[2]:.4,b[3]:.6},168)]
        tube(rings,side,'leg',tip=(P[4],{b[3]:1},204),w=w)
    # the two small front arms, moved out and down so the big head clears them
    g='F_Up_0'; sh=V(-.030,-.004,-.018); P=[B[g+'1.R'][0]]+[B[g+f'{i}.R'][1]+sh*(1 if i>1 else .5) for i in (1,2,3,4)]; P[4]=P[4]+V(.0,-.004,-.012); P=[mir(p,Z) for p in P]; b=[g+f'{i}{sfx}' for i in (1,2,3,4)]; t=[nz(P[i+1]-P[i]) for i in range(4)]
    w=nz(np.cross(t[1],t[2])); K=.0185; side=nz(t[1]-t[2])
    rings=[(P[0],nz(P[2]-P[0]),K*.7,K*.7,{b[0]:1},20),(P[2]-t[1]*K*.7,t[1]+t[2]*.3,K*.9,K*.9,{b[1]:.8,b[2]:.2},82),(P[2]+t[2]*K*.7,t[1]*.3+t[2],K*1.05,K*1.05,{b[1]:.2,b[2]:.8},98),(P[3]-t[2]*.004,t[2]+t[3]*.4,K*.86,K*.86,{b[2]:.8,b[3]:.2},166),(P[3]-t[2]*.004,t[2]+t[3]*.4,K*.72,K*.72,{b[2]:.3,b[3]:.7},168)]
    tube(rings,side,'leg',tip=(P[4],{b[3]:1},204),w=w)
    # fangs: ice
    P=[mir(V(*p),Z) for p in ((-.046,-.128,.150),(-.049,-.139,.118),(-.043,-.136,.086))]; PENT=[(np.sin(a),np.cos(a)) for a in np.arange(5)*2*np.pi/5]; CP=[(0,1),(1,2),(2,3),(2,1),(1,0)]
    J,JF='Jaw'+sfx,'Jaw_Fang'+sfx; tube([(P[0],P[1]-P[0],.0165,.0165,{J:1},20),(P[1],P[2]-P[0],.0135,.0135,{J:.4,JF:.6},50)],V(0,-1,0),'fang',x0=104,sw=14,tip=(P[2],{JF:1},84),hexa=PENT,col=CP,w=V(1,0,0))
# ---- holly on top (2026-12-25: the USER deleted it in 429_Reskin.blend; the game has it without. Leave it off if this is ever rebuilt)
bt=BVHTree.FromPolygons([Vector(v) for v in bv*BALL_R+BALL_C],bf); top=np.array(bt.ray_cast(Vector((0,.235,1)),Vector((0,0,-1)))[0])
OL=[(0,0),(.16,.10),(.20,.33),(.42,.20),(.52,.46),(.70,.20),(.86,.30),(1,0)]; RI=[0,.18,.42,.70,1.]
for Z in (0,1):
    di=nz(mir(V(-.72,.10,.74),Z)); fr=nz(V(0,-.85,.45)-di*(V(0,-.85,.45)@di)); sd=np.cross(di,fr); LN,WD=.165,.165; base=top+V(0,.010,-.012)+mir(V(-.012,0,0),Z)
    pt=lambda a,h,bend:base+di*a*LN+sd*h*WD+fr*bend*LN
    vs=[]; idx={}
    def vid(k,p):
        if k not in idx: idx[k]=len(vs); vs.append(p)
        return idx[k]
    rid=[vid(('r',i),pt(a,0,-.10*np.sin(np.pi*min(a,1))-.16*a*a)) for i,a in enumerate(RI)]; fs,us=[],[]
    TRI=[(0,1,('r',1)),(1,2,3),(1,3,('r',1)),(3,('r',2),('r',1)),(3,4,5),(3,5,('r',2)),(5,('r',3),('r',2)),(5,6,7),(5,7,('r',3))]
    for s in (1,-1):
        def P_(k):
            if isinstance(k,tuple): return rid[k[1]],(RI[k[1]],0)
            a,h=OL[k]
            if h==0: return rid[0 if a==0 else 4],(a,0)
            return vid((s,k),pt(a,h*s,.05-.16*a*a)),(a,h)
        for tr in TRI:
            q=[P_(k) for k in tr]
            if len({i for i,_ in q})<3: continue
            fs.append([i for i,_ in q]); us.append([(300+a*150,196+h*150) for _,(a,h) in q])
    n=len(vs); vs=vs+[v-fr*.0025 for v in vs]; fs=fs+[[i+n for i in f][::-1] for f in fs]; us=us+[u[::-1] for u in us]; add(vs,fs,us,'leafF' ,[{'Butt':1}]*len(vs))
for c in (V(-.024,-.026,.010),V(.026,-.028,.008),V(.002,-.012,.040)):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=7,v_segments=4,radius=.0265); vs=[np.array(v.co[:])+top+c for v in bm.verts]; fs=[[v.index for v in f.verts] for f in bm.faces]
    us=[[(276+18*(vs[i]-top-c)[0]/.0265,212+18*(vs[i]-top-c)[2]/.0265) for i in f] for f in fs]; bm.free(); add(vs,fs,us,'berry',[{'Butt':1}]*len(vs),True)
# ---- mesh
def make(name,vs,fs,us,sm,ws):
    me=bpy.data.meshes.new(name); me.from_pydata([tuple(map(float,v)) for v in vs],[],fs); ul=me.uv_layers.new(name='UVMap'); i=0
    for p,u in zip(me.polygons,us):
        for l,c in zip(p.loop_indices,u): ul.data[l].uv=c
    for p,s in zip(me.polygons,sm): p.use_smooth=s
    o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    for i,w in enumerate(ws):
        for g,x in w.items(): (o.vertex_groups.get(g) or o.vertex_groups.new(name=g)).add([i],x,'REPLACE')
    return o
body=make('Spider_Snow',verts,faces,uvs,smooth,wts); at=body.data.attributes.new('part','INT','FACE'); NM=sorted(set(part)); at.data.foreach_set('value',[NM.index(p) for p in part])
bm=bmesh.new(); bm.from_mesh(body.data); pl=bm.faces.layers.int['part']; closed=[f for f in bm.faces if NM[f[pl]]!='leafF']; bmesh.ops.recalc_face_normals(bm,faces=closed); bm.to_mesh(body.data); bm.free()
# leaves: front skin must look to the front
# ---- the face patch: the head's own front facets, a hair in front of them, cut to the picture's window
bm=bmesh.new(); X=[bm.verts.new(v*HEAD_R*1.012+HEAD_C) for v in hv]; [bm.faces.new([X[i] for i in f]) for f in hf]; FZ,FH,FA=-.004,.064,np.radians(69)
geo=lambda:bm.verts[:]+bm.edges[:]+bm.faces[:]
for co,no in ((HEAD_C+V(0,0,FZ+FH),V(0,0,1)),(HEAD_C+V(0,0,FZ-FH),V(0,0,-1)),(HEAD_C,V(np.cos(FA),np.sin(FA),0)),(HEAD_C,V(-np.cos(FA),np.sin(FA),0))): bmesh.ops.bisect_plane(bm,geom=geo(),plane_co=co,plane_no=no,clear_outer=True)
bmesh.ops.triangulate(bm,faces=[f for f in bm.faces if len(f.verts)>4]); bmesh.ops.subdivide_edges(bm,edges=[e for e in bm.edges if e.calc_length()>.03],cuts=1,use_grid_fill=True); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.verts.index_update()
if sum(f.normal.dot(f.calc_center_median()-Vector(HEAD_C)) for f in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
vs=[np.array(v.co[:]) for v in bm.verts]; fs=[[v.index for v in f.verts] for f in bm.faces]; bm.free()
def fuv(p): q=(p-HEAD_C); az=np.arctan2(q[0]/HEAD_R[0],-q[1]/HEAD_R[1]); return ((az/FA*.5+.5)*.5,.75+((q[2]-FZ)/FH*.5+.5)*.25)
face=make('Spider_Snow_Face',vs,fs,[[fuv(vs[i]) for i in f] for f in fs],[True]*len(fs),[{'Head':1}]*len(vs))
# smooth light on the drawn eyes: normals straight from the head's centre
nn=[tuple(nz((v-HEAD_C)/HEAD_R)) for v in vs]; face.data.normals_split_custom_set_from_vertices(nn)
body['fbx']='spider1/model.py'; body['src']='Spider_Snow'; face['src']='Spider_Snow_Face'
for o in (body,face): print('## ',o.name,len(o.data.vertices),'v',sum(len(p.vertices)-2 for p in o.data.polygons),'tris', {n:sum(len(p.vertices)-2 for p,a in zip(o.data.polygons,part) if a==n) for n in NM} if o is body else '')
# ---- paint
b=Bake([body],1024); b.names(); fp=np.array([NM.index(p) for p in part])[b.fa]; col=np.zeros((b.n,3),np.float32); q=lambda n:fp==NM.index(n)
def edge(m):                                                 # distance from each texel to the rim of its own flat face
    d=np.full(m.sum(),9.,np.float32); fa=b.fa[m]; P=b.P[m]; me=body.data
    for i in np.unique(fa):
        k=fa==i; v=np.array([me.vertices[j].co[:] for j in me.polygons[i].vertices]); p=P[k]; dd=np.full(len(p),9.)
        for a,c in zip(v,np.roll(v,-1,0)): e=c-a; t=np.clip(((p-a)@e)/max(1e-9,e@e),0,1); dd=np.minimum(dd,np.linalg.norm(p-a-t[:,None]*e,axis=1))
        d[k]=dd
    return d
fc=np.array([p.center[:] for p in body.data.polygons]); fn=np.array([p.normal[:] for p in body.data.polygons])
def snow(m,C0,R0,stops,facet):
    z=(b.P[m,2]-C0[2])/R0[2]; zf=(fc[b.fa[m],2]-C0[2])/R0[2]; up=b.nf[m]@nz(V(0,-.25,.95)); r=(np.sin(b.fa[m]*12.9898)*43758.5)%1-.5
    k=np.clip(.5+.5*(z*(1-facet)+(.5*zf+.5*up)*facet)+r*.20*facet,0,1); c=ramp(k,*[(a,C(h)) for a,h in stops]); return L(c,C('FFFFFF'),S(.0045,.0010,edge(m))*.28)
m=q('ball'); col[m]=snow(m,BALL_C,BALL_R,((0,'7F69CC'),(.25,'A491E6'),(.5,'CFC2F6'),(.72,'E9E2FE'),(1,'FBF9FF')),.75)
m=q('head'); col[m]=snow(m,HEAD_C,HEAD_R,((0,'9A86DE'),(.25,'BDAEF1'),(.5,'DDD3FB'),(.75,'F0EBFF'),(1,'FDFCFF')),.5)
m=q('thorax'); col[m]=L(C('3A1822'),C('5E2A30'),S(-.4,.7,b.nf[m]@V(0,-.3,-.95)))
# legs from the strip itself: 4 columns
def strip(m,x0,sw,cols,vr):
    u=(b.uvpx[m,0]*512-x0)/sw; v=b.uvpx[m,1]*512; i=np.clip(np.floor(u).astype(int),0,len(cols)-1); c=np.stack([C(h) for h in cols])[i]; f=u-i; rim=np.minimum(f,1-f); return u,v,i,c,rim
m=q('leg'); u,v,i,c,rim=strip(m,SX,SW,('A3564A','86413D','662E33','47202B'),0); c=L(c,C('2E1220'),S(60,20,v)*.75); c=L(c,C('C67A63'),S(.12,.03,rim)*.45); c=L(c,C('C67A63'),(S(82,86,v)*S(98,94,v))*(i<2)*.45); c=L(c,C('3A1622'),S(150,166,v)*.35)
cl=np.stack([C(h) for h in ('FFB92C','F7A114','DB800C','B9640A')])[i]; cl=L(cl,C('FFE08A'),S(184,204,v)*.55); cl=L(cl,C('FFE9A8'),S(.12,.03,rim)*.45); col[m]=L(c,cl,S(166.6,167.4,v))
m=q('fang'); u,v,i,c,rim=strip(m,104,14,('EAF6FF','C3DEFB','93B9EF'),0); c=L(c,C('7FA6E8'),S(46,20,v)*.6); c=L(c,C('FFFFFF'),np.maximum(S(66,84,v),S(.14,.03,rim)*.7)); col[m]=c
m=q('leafF'); a=(b.uvpx[m,0]*512-300)/150; h=(b.uvpx[m,1]*512-196)/150; c=ramp(a+h*.5,(0,C('1D5B1E')),(.5,C('3B8A22')),(1.1,C('6DB52A'))); c=L(c,C('A9DC55'),S(.022,.008,h)*.8); c=L(c,C('1B5420'),S(.05,.03,h)*S(.018,.03,h)*.4); col[m]=c
rim=edge(m); 
m=q('berry'); u=(b.uvpx[m,0]*512-276)/18; v=(b.uvpx[m,1]*512-212)/18; c=ramp(v*.5+.5,(0,C('7E0A18')),(.45,C('CF1620')),(1,C('F0383A'))); c=L(c,C('FFC9C0'),S(.30,.18,np.hypot(u+.32,v-.42))); col[m]=c
a=np.zeros((1024,1024,3),np.float32); a[:]=C('CFC2F6'); a[b.mask]=np.clip(col,0,1); a.reshape(-1,3)[b.dst]=np.clip(col,0,1)[b.src]; a=a.reshape(512,2,512,2,3).mean((1,3))
im=bpy.data.images.new('t',512,512,alpha=False); im.pixels.foreach_set(np.concatenate([a,np.ones((512,512,1),np.float32)],2).ravel()); im.filepath_raw=D+'tex/Spider_Snow_Body.png'; im.file_format='PNG'; im.save(); bpy.data.images.remove(im)
print('## clash texels',int(b.clash.sum()),'used',round(float(b.mask.mean()),2))
# ---- materials: one Face slider per object picks the cell
mb=material('Spider Snow body',tex(D+'tex/Spider_Snow_Body.png','Spider_Snow_Body'),rough=.75)
mf=bpy.data.materials.new('Spider Snow faces'); mf.use_nodes=True; nt=mf.node_tree; nt.nodes.clear(); N=lambda t,x,y:(lambda n:(setattr(n,'location',(x,y)),n)[1])(nt.nodes.new(t)); K=nt.links.new
out=N('ShaderNodeOutputMaterial',900,0); bs=N('ShaderNodeBsdfPrincipled',600,0); ti=N('ShaderNodeTexImage',250,0); ti.image=tex(D+'tex/Spider_Snow_Faces.png','Spider_Snow_Faces'); ti.interpolation='Linear'
uvn=N('ShaderNodeUVMap',-150,150); uvn.uv_map='UVMap'; atn=N('ShaderNodeAttribute',-950,-100); atn.attribute_type='OBJECT'; atn.attribute_name='Face'
def mth(op,x,y,a,bv=None):
    n=N('ShaderNodeMath',x,y); n.operation=op; K(a,n.inputs[0]); 
    if bv is not None: n.inputs[1].default_value=bv
    return n.outputs[0]
fi=atn.outputs['Factor' if 'Factor' in atn.outputs else 'Fac']; fr=mth('ROUND',-770,-100,fi); cx_=mth('MULTIPLY',-400,-60,mth('MODULO',-590,-60,fr,2.),.5); cy=mth('MULTIPLY',-400,-240,mth('FLOOR',-500,-300,mth('DIVIDE',-590,-240,fr,2.)),-.25)
co=N('ShaderNodeCombineXYZ',-200,-120); K(cx_,co.inputs[0]); K(cy,co.inputs[1]); va=N('ShaderNodeVectorMath',50,0); va.operation='ADD'; K(uvn.outputs[0],va.inputs[0]); K(co.outputs[0],va.inputs[1]); K(va.outputs[0],ti.inputs[0])
K(ti.outputs[0],bs.inputs['Base Color']); K(ti.outputs[0],bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value=.55; bs.inputs['Roughness'].default_value=.6
gt=mth('GREATER_THAN',400,-250,ti.outputs[1],.5); K(gt,bs.inputs['Alpha']); K(bs.outputs[0],out.inputs[0]); nt.nodes.active=ti
body.data.materials.append(mb); face.data.materials.append(mf); face['Face']=0; u=face.id_properties_ui('Face'); u.update(min=0,max=7,soft_min=0,soft_max=7,description='0 Calm, 1 Attack, 2 Alert, 3 Hurt, 4 Laugh, 5 Dizzy, 6 Dead, 7 Sleepy')
face.parent=body; bpy.ops.wm.save_as_mainfile(filepath=D+'Spider_Snow.blend'); print('## saved')

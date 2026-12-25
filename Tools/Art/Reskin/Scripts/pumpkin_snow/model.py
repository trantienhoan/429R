"""Christmas pumpkins = faceted snowballs: Pumpkin/Evil (one ball), Bowling (2 plum stripes), Fat (two halves + cheeks), Mob head.
Same sizes, pivots and front as the snowballs in the game (Blender: front = -Y, up = Z). One 64 px picture: every facet's
corners sit on a colour ramp, so no picture space is spent on the shape. The faces are the user's own sheet (Snow_Faces.png),
laid on the facets as a thin patch: UVs 0..1 = one whole drawing (Fat, Mob: a window of it, eyes and brows only).
  blender -b --factory-startup --python model.py -- [out .blend] [out .png]"""
import bpy, bmesh, sys, os
import numpy as np
from mathutils import Vector
J='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/'; a_=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
OUT=a_[0] if a_ else J+'snowballs/Snow_Pumpkins.blend'; PNG=a_[1] if len(a_)>1 else J+'snowballs/Snow_Pumpkins.png'; SHEET='K:/Repository/429R/Assets/Themes/Christmas/Textures/Faces/Snow_Faces.png'
bpy.ops.wm.read_factory_settings(use_empty=True); V=lambda *a:np.array(a,float); nz=lambda v:v/np.linalg.norm(v)
C=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
# ---- the picture: 8 bands of 8 px, dark (left) to light (right)
BANDS={'snow':['7F6BCB','A08EE2','C4B7F3','DDD4FC','EEE8FF','FBF9FF'],'plum':['2C1140','431C5C','5B2A78','7A3F96'],'carrot':['B24A12','E06E17','F88F22','FFB347'],'coal':['1A1526','2C2540','453C5E','665C82'],'mouth':['1C0726','33103F','52194F','7E2A5C'],'cheek':['9484DC','B5A7EE','D5CBFA','EDE7FF','FFFFFF'],
       'core':['1E0A34','3A1660','5C2C92','7C48BC','9B6CDA']}        # core: the inside of a broken one (pieces.py)
KEY=list(BANDS); PX=64
def picture():
    im=np.ones((PX,PX,4))
    for i,k in enumerate(KEY):
        c=np.array([C(h) for h in BANDS[k]]); x=np.linspace(0,1,PX-4); s=np.linspace(0,1,len(c)); r=np.stack([np.interp(x,s,c[:,j]) for j in range(3)],1); r=np.concatenate([r[:1]]*2+[r]+[r[-1:]]*2); im[i*8:(i+1)*8,:,:3]=r[None]
    im[len(KEY)*8:,:,:3]=im[4,:,:3][None]
    t=bpy.data.images.new('Snow_Pumpkins',PX,PX); t.pixels.foreach_set(im.astype(np.float32).ravel()); t.filepath_raw=PNG; t.file_format='PNG'; t.save(); t.pack(); return t
def ramp_uv(band,k): return ((2+(PX-4)*float(np.clip(k,0.01,.99)))/PX,(KEY.index(band)*8+4)/PX)
# ---- flat stones: cut planes touching a ball
def pebble(n,seed,sym=True,jit=.2):
    r=np.random.RandomState(seed); unit=lambda q:q/np.linalg.norm(q,axis=1,keepdims=True); k=n//2 if sym else n
    q=unit(r.normal(size=(k,3))); q[:,0]=np.abs(q[:,0])+.05 if sym else q[:,0]; q=unit(q); full=(lambda q:np.concatenate([q,q*[-1,1,1]])) if sym else (lambda q:q)
    for it in range(260):
        a=full(q); d=q[:,None]-a[None]; l=np.linalg.norm(d,axis=2)+1e-9; l[l<1e-6]=1e9; q=unit(q+(d/l[...,None]**3).sum(1)*.35/n)
        if sym: q[:,0]=np.maximum(q[:,0],.02)
    q=unit(q+r.normal(size=q.shape)*jit*np.sqrt(4*np.pi/n)*.5); a=full(q)
    bm=bmesh.new(); [bm.verts.new(p) for p in a]; bmesh.ops.convex_hull(bm,input=bm.verts); bm.verts.ensure_lookup_table(); bmesh.ops.triangulate(bm,faces=bm.faces); bm.faces.ensure_lookup_table()
    vv=[np.linalg.solve(np.array([a[v.index] for v in f.verts]),np.ones(3)) for f in bm.faces]; ff=[]
    for i in range(len(a)):
        fs=[f.index for f in bm.verts[i].link_faces]; e1=nz(np.cross(a[i],V(.3,.5,.81))); e2=np.cross(a[i],e1); fs.sort(key=lambda k:np.arctan2(vv[k]@e2,vv[k]@e1)); ff.append(fs)
    bm.free(); bm=bmesh.new(); X=[bm.verts.new(v) for v in vv]
    for f in ff: bm.faces.new([X[i] for i in f])
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.16*np.sqrt(4*np.pi/n)); return bm
def stone(n,seed,lo,hi,**k):
    """Scaled so its box is exactly lo..hi."""
    bm=pebble(n,seed,**k); p=np.array([v.co[:] for v in bm.verts]); a,b=p.min(0),p.max(0); lo,hi=np.array(lo,float),np.array(hi,float)
    for v in bm.verts: v.co=Vector((np.array(v.co)-a)/(b-a)*(hi-lo)+lo)
    bm.faces.layers.int.new('band'); return bm
def cut(bm,co,no,clear=False,fill=False):
    """Cuts along a plane; clear: what is on the side the normal points to goes."""
    r=bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],dist=1e-5,plane_co=co,plane_no=no,clear_outer=clear); e=[g for g in r['geom_cut'] if isinstance(g,bmesh.types.BMEdge)]
    return bmesh.ops.contextual_create(bm,geom=e)['faces'] if fill else e
def merge(dst,src):
    m={v:dst.verts.new(v.co) for v in src.verts}; L,S=dst.faces.layers.int['band'],src.faces.layers.int['band']
    for f in src.faces: g=dst.faces.new([m[v] for v in f.verts]); g[L]=f[S]
    src.free(); return dst
def inside(p,planes,m=.0): return all((p-c)@n<-m for c,n in planes)
def planes(bm): return [(np.array(f.calc_center_median()),np.array(f.normal)) for f in bm.faces]
def drop_hidden(bm,pl):
    k=[f for f in bm.faces if all(inside(np.array(v.co),pl,.001) for v in f.verts)]; bmesh.ops.delete(bm,geom=k,context='FACES')
MAT={}
def finish(bm,name,z0,z1,facet=.62,up=(0,-.25,.95),seed=1.):
    """Colours: a facet's own tilt + its corners' height -> a place on the ramp."""
    bm.normal_update(); uv=bm.loops.layers.uv.new('UVMap'); B=bm.faces.layers.int['band']; u=nz(V(*up)); c=(z0+z1)/2; h=(z1-z0)/2; bm.faces.ensure_lookup_table(); bm.faces.index_update()
    for f in bm.faces:
        n=np.array(f.normal); zf=(f.calc_center_median().z-c)/h; r=(np.sin((f.index+1)*12.9898*seed)*43758.5453)%1-.5; band=KEY[f[B]]
        for l in f.loops:
            z=(l.vert.co.z-c)/h; k=.52+.47*(z*(1-facet)+(.45*zf+.55*(n@u))*facet)+r*.19
            if band=='mouth': k=.35+.5*abs(z)
            l[uv].uv=ramp_uv(band,k)
        f.smooth=False
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(MAT['body']); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def patch(body,name,c,d,side,win=1.,lift=.0035,least=.12):
    """The face's thin skin: the body's own facets inside the drawing's frame, lifted a little. UVs 0..1 over the frame (win: its height / width)."""
    d=nz(V(*d)); r=nz(np.cross(V(0,0,1),d)); u=np.cross(d,r); c=V(*c); bm=bmesh.new(); bm.from_mesh(body.data); bm.normal_update(); bmesh.ops.delete(bm,geom=[f for f in bm.faces if np.array(f.normal)@d<least or (np.array(f.calc_center_median())-c)@d<-.02],context='FACES'); h=side*win
    for no,s in((r,side/2),(-r,side/2),(u,h/2),(-u,h/2)): cut(bm,Vector(c+no*s),Vector(no),clear=True)
    for x,y in EXTRA if win<1 else (): cut(bm,Vector(c+r*side*(x-.5)),Vector(r)); cut(bm,Vector(c+u*h*(y-.5)),Vector(u))
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-5); bm.normal_update(); mv={}
    for v in bm.verts:
        ns=[np.array(f.normal) for f in v.link_faces]; m=nz(sum(ns)); mv[v]=m*lift/max(.5,min(m@n for n in ns))
    uv=bm.loops.layers.uv.active or bm.loops.layers.uv.new('UVMap'); K=lambda x:float(np.clip(x,0,1))
    for f in bm.faces:
        f.smooth=False
        for l in f.loops: p=np.array(l.vert.co)-c; l[uv].uv=(K(p@r/side+.5),K(p@u/h+.5))
    for v,m in mv.items(): v.co+=Vector(m)
    bl=bm.faces.layers.int.get('band'); bl and bm.faces.layers.int.remove(bl); me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.parent=body
    me.materials.append(MAT['eyes' if win<1 else 'faces']); o['Face']=5 if win<1 else 0; o.id_properties_ui('Face').update(min=0,max=15,soft_min=0,soft_max=15,description='Which of your 16 drawings, from the top left: 0-7, 14, 15 funny; 8 fight, 9 hurt, 10 tired, 11 crazy, 12 scared, 13 dizzy'); return o
EXTRA=[(.722,.125),(.318,.225)]        # cuts of the eyes window: Unity leaves out the corner with half a sweat drop (8) or spark (9)
# ---- materials
def nodes(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=lambda k,x,y:(lambda n:(setattr(n,'location',(x,y)),n)[1])(t.nodes.new('ShaderNode'+k)); return m,t,N,t.links.new
def body_mat():
    m,t,N,K=nodes('Snow Pumpkins'); o=N('OutputMaterial',500,0); b=N('BsdfPrincipled',200,0); i=N('TexImage',-150,0); i.image=picture(); K(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.75; K(b.outputs[0],o.inputs[0]); t.nodes.active=i; return m
CUT=[.625,.490,.545,.580,.500,.592,.582,.602,.5555,.612,.4915,.575,.6045,.600,.520,.582]; WIN=.44        # where each drawing's eyes end (from its top), how much of it the eyes window shows
def face_mat(name,eyes):
    m,t,N,K=nodes(name); o=N('OutputMaterial',1100,0); b=N('BsdfPrincipled',800,0); i=N('TexImage',450,0); im=bpy.data.images.load(SHEET,check_existing=True); i.image=im; i.extension='CLIP'; u=N('UVMap',-500,250); u.uv_map='UVMap'; a=N('Attribute',-1100,-100); a.attribute_type='OBJECT'; a.attribute_name='Face'
    def mt(op,x,y,p,q=None):
        n=N('Math',x,y); n.operation=op
        for k,w in enumerate((p,q)):
            if w is None: continue
            if isinstance(w,(int,float)): n.inputs[k].default_value=w
            else: K(w,n.inputs[k])
        return n.outputs[0]
    f=mt('ROUND',-920,-100,a.outputs['Fac'] if 'Fac' in a.outputs else a.outputs['Factor']); col=mt('MODULO',-740,-60,f,4.); row=mt('FLOOR',-600,-260,mt('DIVIDE',-740,-260,f,4.)); s=N('SeparateXYZ',-320,250); K(u.outputs[0],s.inputs[0]); x=mt('DIVIDE',0,100,mt('ADD',-150,100,s.outputs[0],col),4.); y=s.outputs[1]
    if eyes:
        r=N('ValToRGB',-560,-450); r.color_ramp.interpolation='CONSTANT'; e=r.color_ramp.elements
        while len(e)<16: e.new(.5)
        for k in range(16): e[k].position=k/16; e[k].color=(CUT[k],)*3+(1,)
        K(mt('DIVIDE',-740,-450,mt('ADD',-900,-450,f,.5),16.),r.inputs[0]); g=N('SeparateColor',-280,-450); K(r.outputs[0],g.inputs[0]); y=mt('ADD',-60,-300,mt('MULTIPLY',-200,-200,s.outputs[1],WIN),mt('SUBTRACT',-120,-450,1.,g.outputs[0]))
    v=mt('DIVIDE',200,-60,mt('ADD',60,-60,y,mt('SUBTRACT',-420,-260,3.,row)),4.); c=N('CombineXYZ',300,60); K(x,c.inputs[0]); K(v,c.inputs[1]); K(c.outputs[0],i.inputs[0]); K(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6
    alpha=mt('GREATER_THAN',640,-200,i.outputs[1],.5)
    if eyes:        # no half sweat drop (8), no half spark (9): the same corners Unity leaves out (EXTRA)
        for face,op,(cu,cv) in ((8.,'GREATER_THAN',EXTRA[0]),(9.,'LESS_THAN',EXTRA[1])):
            alpha=mt('SUBTRACT',760,-300,alpha,mt('MULTIPLY',600,-60*face,mt('LESS_THAN',420,-60*face,mt('ABSOLUTE',300,-60*face,mt('SUBTRACT',180,-60*face,f,face)),.5),mt('MULTIPLY',420,-60*face-200,mt(op,180,-60*face-200,s.outputs[0],cu),mt('LESS_THAN',180,-60*face-350,s.outputs[1],cv))))
    K(alpha,b.inputs['Alpha']); K(b.outputs[0],o.inputs[0]); t.nodes.active=i; return m
MAT.update(body=body_mat(),faces=face_mat('Snow Pumpkin faces',False),eyes=face_mat('Snow Pumpkin eyes',True))
# ---- 1 Pumpkin and Evil: one ball
b=stone(46,int(os.environ.get('S1',3)),(-.247,-.255,.009),(.247,.243,.386)); ball=finish(b,'Snow_Ball',.009,.386); patch(ball,'Snow_Ball_Face',(0,0,.188),(0,-1,0),.43)
# ---- 2 Bowling: the ball in its own turned frame (its front is where the old face was), two plum stripes
FB=nz(V(.804,-.594,0)); b=stone(46,int(os.environ.get('S2',8)),(-.2225,-.2225,-.1955),(.2225,.2225,.249)); ang=np.arctan2(FB[0],-FB[1]); bmesh.ops.rotate(b,verts=b.verts,cent=(0,0,0),matrix=__import__('mathutils').Matrix.Rotation(ang,3,'Z'))
BZ=.027; S=[(BZ+.093,BZ+.140),(BZ-.140,BZ-.093)]
for lo,hi in S: cut(b,(0,0,lo),(0,0,1)); cut(b,(0,0,hi),(0,0,1))
L=b.faces.layers.int['band']
for f in b.faces:
    z=f.calc_center_median().z
    if any(lo<z<hi for lo,hi in S): f[L]=KEY.index('plum')
bowl=finish(b,'Snow_Bowling',-.1955,.249,up=(0,0,1)); patch(bowl,'Snow_Bowling_Face',(0,0,BZ+.004),FB,.40)
# ---- 3 Fat: a dome on a bowl; the mouth is the split between them, two cheeks sit on the lower half
YC=-.294; full=lambda s,rz,rx,ry:stone(60,s,(-rx,YC-ry,-rz),(rx,YC+ry,rz)); SF=int(os.environ.get('S3',5))
def hollow(b,fs,z,deep,inn=.86):
    """A mouth: the flat lid gets a rim and sinks in."""
    f=fs[0]; Lb=b.faces.layers.int['band']; f[Lb]=KEY.index('cheek'); c=f.calc_center_median().copy(); r=bmesh.ops.inset_individual(b,faces=[f],thickness=.032,depth=0); f[Lb]=KEY.index('mouth'); r=bmesh.ops.inset_individual(b,faces=[f],thickness=.05,depth=-deep)
    for g in r['faces']: g[Lb]=KEY.index('mouth')
up=full(SF,.296,.305,.330); pl_up=planes(up); hollow(up,cut(up,(0,0,0),(0,0,-1),clear=True,fill=True),0,.055)
lo=full(SF+6,.140,.300,.318); hollow(lo,cut(lo,(0,0,0),(0,0,1),clear=True,fill=True),0,.045)
for sx in(-1,1):
    k=stone(24,21,(-.118,-.165,-.110),(.118,.165,.112),sym=False); sx<0 and [setattr(v.co,'x',-v.co.x) for v in k.verts]; sx<0 and bmesh.ops.reverse_faces(k,faces=k.faces); bmesh.ops.translate(k,verts=k.verts,vec=(sx*.225,YC-.075,-.012)); k.normal_update(); LL=k.faces.layers.int['band']
    pk=planes(k); lo.normal_update(); drop_hidden(lo,pk); merge(lo,k)
upper=finish(up,'Snow_Fat_Upper',-.14,.296); lower=finish(lo,'Snow_Fat_Below',-.14,.296); patch(upper,'Snow_Fat_Face',(0,YC,.138),(0,-1,.20),.56,WIN,lift=.004)
# ---- 4 Mob: the head on its bone, a carrot, coal smile (on the jaw)
b=stone(46,int(os.environ.get('S4',12)),(-.256,-.236,.591),(.256,.236,1.033)); pm=planes(b)
def cone(b,c,d,r,l,band,n=5):
    d=nz(V(*d)); r1=nz(np.cross(d,V(0,0,1))); r2=np.cross(r1,d); c=V(*c); ring=[[b.verts.new(Vector(c+d*t+(r1*np.cos(q)+r2*np.sin(q))*s)) for q in np.arange(n)*2*np.pi/n] for t,s in((0,r),(l*.45,r*.72))]; tip=b.verts.new(Vector(c+d*l)); fs=[]
    for i in range(n): j=(i+1)%n; fs+=[b.faces.new((ring[0][i],ring[0][j],ring[1][j],ring[1][i])),b.faces.new((ring[1][i],ring[1][j],tip))]
    Lb=b.faces.layers.int['band']
    for f in fs: f[Lb]=KEY.index(band)
    return fs
fs=cone(b,(0,-.205,.806),(0,-1,.02),.045,.215,'carrot'); b.normal_update(); (sum(np.array(f.normal)@(np.array(f.calc_center_median())-V(0,-.25,.806)) for f in fs)<0) and bmesh.ops.reverse_faces(b,faces=fs)
mob=finish(b,'Snow_Mob_Head',.591,1.033); mf=patch(mob,'Snow_Mob_Face',(0,0,.902),(0,-1,.12),.40,WIN)
k=bmesh.new(); k.faces.layers.int.new('band')
for x,y,z in((.138,-.231,.783),(.095,-.246,.757),(.051,-.253,.741),(.007,-.256,.736),(-.036,-.254,.741),(-.08,-.246,.757),(-.122,-.231,.783)):
    t=bmesh.new(); bmesh.ops.create_icosphere(t,subdivisions=1,radius=1); t.faces.layers.int.new('band'); o=nz(V(x,y,0)); hit=min(((c@n-V(0,0,z)@n)/(o@n) for c,n in pm if o@n>1e-6)); p=V(0,0,z)+o*(hit+.003)
    for f in t.faces: f[t.faces.layers.int['band']]=KEY.index('coal')
    for v in t.verts: v.co=Vector(p+np.array(v.co)*V(.0225,.016,.0205))
    merge(k,t)
mouth=finish(k,'Snow_Mob_Mouth',.72,.80,up=(0,-.5,.8)); mouth.parent=mob
for o in bpy.data.objects:
    if o.type!='MESH': continue
    P=np.array([v.co[:] for v in o.data.vertices]); o.data.calc_loop_triangles(); print('##',o.name,'tris',len(o.data.loop_triangles),'faces',len(o.data.polygons),'min',P.min(0).round(3),'max',P.max(0).round(3))
bpy.ops.wm.save_as_mainfile(filepath=OUT)

"""The Christmas snowman boss, chubby like the card FinalBoss.jpg (user, 2026-12-25): a fat belly right on the floor, a chest ball
nearly as wide, a big head and fists as big as it, all faceted snowballs on the old boss's bones, so his moves still play.
Parts are placed in his rest pose (Blender front = -Y, up = Z); only the arms' balls aren't: their meshes sit on their bones (hidden
in the fat body) and the objects are moved out to where the game holds them (Snow Boss Body, the same numbers: ARMS). The faces are
drawings (faces.py) on a thin patch of the head. One 64 px picture: every facet's corners sit on a colour ramp. Also
Boss_Arm_Ball, the ball of his arms' chain. The meshes are called New_<part>: the old boss's own Snowman_* meshes are in
429_Reskin.blend too.
  blender -b --factory-startup --python model.py -- <out .blend> <out .png> <faces .png>"""
import bpy, bmesh, sys, os
import numpy as np
from mathutils import Vector, Matrix
HERE=os.path.dirname(os.path.abspath(__file__)); OUT,PNG,FACES=sys.argv[sys.argv.index('--')+1:][:3]
bpy.ops.wm.read_factory_settings(use_empty=True); V=lambda *a:np.array(a,float); nz=lambda v:v/np.linalg.norm(v); C=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
# ---- the picture: 8 bands of 8 px, dark (left) to light (right); 'light' = four lamps, one colour each
BANDS={'snow':['7F6BCB','A08EE2','C4B7F3','DDD4FC','EEE8FF','FBF9FF'],'crimson':['3C0418','6C0929','9C1035','BF1F45','DB4562'],'gold':['A3500F','DB8415','F9B529','FFE07A'],'gem':['3A0A8E','7B1FE3','B540FF','F0B4FF'],'carrot':['B24A12','E06E17','F88F22','FFB347'],
       'coal':['1A1526','2C2540','453C5E','665C82'],'core':['1E0A34','3A1660','5C2C92','7C48BC','9B6CDA'],'light':['FF3158','FFC928','3BE08F','42B8FF']}
KEY=list(BANDS); PX=64
def picture():
    im=np.ones((PX,PX,4))
    for i,k in enumerate(KEY):
        c=np.array([C(h) for h in BANDS[k]])
        if k=='light': r=np.repeat(c,PX//4,0)
        else: x=np.linspace(0,1,PX-4); s=np.linspace(0,1,len(c)); r=np.stack([np.interp(x,s,c[:,j]) for j in range(3)],1); r=np.concatenate([r[:1]]*2+[r]+[r[-1:]]*2)
        im[i*8:(i+1)*8,:,:3]=r[None]
    t=bpy.data.images.new('Snowman_Boss',PX,PX); t.pixels.foreach_set(im.astype(np.float32).ravel()); t.filepath_raw=PNG; t.file_format='PNG'; t.save(); t.pack(); return t
def ramp_uv(band,k): return ((2+(PX-4)*float(np.clip(k,.01,.99)))/PX,(KEY.index(band)*8+4)/PX)
# pebble, stone, cut, merge, planes, drop_hidden: the snowballs' own (pumpkin_snow/model.py)
s=open(os.path.join(HERE,'..','pumpkin_snow','model.py'),encoding='utf-8').read(); exec(s[s.index('# ---- flat stones'):s.index('MAT={}')])
MAT={}
def finish(bm,name,z0=None,z1=None,facet=.62,up=(0,-.25,.95)):
    """Colours: a facet's own tilt + its corners' height -> a place on its band's ramp (the lamps: their own colour)."""
    bm.normal_update(); uv=bm.loops.layers.uv.new('UVMap'); B=bm.faces.layers.int['band']; lamp=bm.faces.layers.int.get('lamp'); u=nz(V(*up)); zs=[v.co.z for v in bm.verts]; z0=min(zs) if z0 is None else z0; z1=max(zs) if z1 is None else z1; c=(z0+z1)/2; h=(z1-z0)/2; bm.faces.ensure_lookup_table(); bm.faces.index_update()
    for f in bm.faces:
        n=np.array(f.normal); zf=(f.calc_center_median().z-c)/h; r=(np.sin((f.index+1)*12.9898)*43758.5453)%1-.5; band=KEY[f[B]]
        for l in f.loops:
            z=(l.vert.co.z-c)/h; k=.52+.47*(z*(1-facet)+(.45*zf+.55*(n@u))*facet)+r*.19
            if band in('gold','gem'): k=.50+.55*(n@u)+r*.34
            if band=='crimson': k=.50+.30*(n@u)+r*.16
            if band=='light': k=(f[lamp]+.5)/4
            l[uv].uv=ramp_uv(band,k)
        f.smooth=False
    me=bpy.data.meshes.new('New_'+name); bm.to_mesh(me); bm.free()
    for a in('band','lamp'): a in me.attributes and me.attributes.remove(me.attributes[a])
    me.materials.append(MAT['body']); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def new(): b=bmesh.new(); b.faces.layers.int.new('band'); b.faces.layers.int.new('lamp'); return b
def band(bm,fs,name,lamp=0):
    for f in fs: f[bm.faces.layers.int['band']]=KEY.index(name); f[bm.faces.layers.int['lamp']]=lamp
def out(bm,fs,c):
    """Faces turned outwards from c."""
    bm.normal_update(); bad=[f for f in fs if np.array(f.normal)@(np.array(f.calc_center_median())-c)<0]; bad and bmesh.ops.reverse_faces(bm,faces=bad)
def loft(bm,rings,name,close=True):
    """Rings of points (all the same count) joined one after the other; both ends closed."""
    R=[[bm.verts.new(p) for p in r] for r in rings]; n=len(R[0]); fs=[bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for a,b in zip(R,R[1:]) for i in range(n)]
    if close: fs+=[bm.faces.new(R[0][::-1]),bm.faces.new(R[-1])]
    band(bm,fs,name); return fs
def torus(bm,c,R,rr,rz,name,n=12,m=5,jit=0.,seed=1,sx=1.):
    r=np.random.RandomState(seed); G=[[bm.verts.new(Vector(V(*c)+V(np.cos(a)*(R+rr*np.cos(b))*sx,np.sin(a)*(R+rr*np.cos(b)),rz*np.sin(b))*(1+0*a)+r.normal(size=3)*jit)) for b in np.arange(m)*2*np.pi/m+.3] for a in np.arange(n)*2*np.pi/n+np.pi/n]
    fs=[bm.faces.new((G[i][j],G[(i+1)%n][j],G[(i+1)%n][(j+1)%m],G[i][(j+1)%m])) for i in range(n) for j in range(m)]; band(bm,fs,name); return fs
def box(n,seed,c,s,**k): c,s=V(*c),V(*s); return stone(n,seed,c-s/2,c+s/2,**k)
def slab(bm,pts,wide,thick,name,out_=(0,-1,0)):
    """A cloth end: a flat strip along pts, wide[i] across, thick deep (towards out_)."""
    rings=[]; pts=[V(*p) for p in pts]; o=nz(V(*out_))
    for i,p in enumerate(pts):
        t=nz(pts[min(i+1,len(pts)-1)]-pts[max(i-1,0)]); s=nz(np.cross(o,t)); q=nz(np.cross(t,s)); w=wide[i]/2; rings.append([p-s*w-q*thick/2,p+s*w-q*thick/2,p+s*w+q*thick/2,p-s*w+q*thick/2])
    fs=loft(bm,rings,name); cs=sum(pts)/len(pts); bmesh.ops.recalc_face_normals(bm,faces=fs); return fs
# ---- materials
def nodes(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=lambda k,x,y:(lambda n:(setattr(n,'location',(x,y)),n)[1])(t.nodes.new('ShaderNode'+k)); return m,t,N,t.links.new
def body_mat():
    m,t,N,K=nodes('Snowman Boss'); o=N('OutputMaterial',500,0); b=N('BsdfPrincipled',200,0); i=N('TexImage',-150,0); i.image=picture(); K(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.75; K(b.outputs[0],o.inputs[0]); t.nodes.active=i; return m
MOODS=['Calm','Attack','Roar','Hurt','Laugh','Dizzy','Dead','Spew']
def face_mat():
    """The object's own number 'Face' (0-7) picks the drawing: 4 across, 2 down, from the top left."""
    m,t,N,K=nodes('Snowman Boss faces'); o=N('OutputMaterial',900,0); b=N('BsdfPrincipled',650,0); i=N('TexImage',300,0); im=bpy.data.images.load(FACES); im.name='Snowman_Boss_Faces'; im.pack(); i.image=im; i.extension='CLIP'; u=N('UVMap',-700,250); u.uv_map='UVMap'; a=N('Attribute',-1000,-100); a.attribute_type='OBJECT'; a.attribute_name='Face'
    def mt(op,x,y,p,q=None):
        n=N('Math',x,y); n.operation=op
        for k,w in enumerate((p,q)):
            if w is None: continue
            if isinstance(w,(int,float)): n.inputs[k].default_value=w
            else: K(w,n.inputs[k])
        return n.outputs[0]
    f=mt('ROUND',-820,-100,a.outputs['Fac'] if 'Fac' in a.outputs else a.outputs['Factor']); s=N('SeparateXYZ',-500,250); K(u.outputs[0],s.inputs[0]); x=mt('DIVIDE',-150,100,mt('ADD',-320,100,s.outputs[0],mt('MODULO',-640,-60,f,4.)),4.); y=mt('DIVIDE',-150,-100,mt('ADD',-320,-100,s.outputs[1],mt('SUBTRACT',-500,-260,1.,mt('FLOOR',-640,-260,mt('DIVIDE',-740,-360,f,4.)))),2.)
    c=N('CombineXYZ',60,60); K(x,c.inputs[0]); K(y,c.inputs[1]); K(c.outputs[0],i.inputs[0]); K(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.6; K(mt('GREATER_THAN',480,-200,i.outputs[1],.5),b.inputs['Alpha']); K(b.outputs[0],o.inputs[0]); t.nodes.active=i; return m
MAT.update(body=body_mat(),faces=face_mat())
# ---- the balls: (centre), (half sizes). The game's fist rule knows the first three (they are measured there)
BELLY=((0,.01,.605),(.80,.77,.635)); CHEST=((0,0,1.40),(.70,.66,.52)); HEAD=((0,-.01,2.12),(.50,.48,.46))
ARMS={'Shoulder':((.24705596,.09465752,1.73946631),.175,(.690,.020,1.600)),'Elbow':((.47003728,.08260446,1.23062611),.160,(1.045,.000,1.200)),'Fist':((.55143589,-.12100440,.82964909),.360,(1.150,-.200,.690))}  # bone, radius, where he holds it
at_=lambda ball,x,z,k=1.: -ball[1][1]*k*np.sqrt(max(.0,1-(x/ball[1][0])**2-((z-ball[0][2])/ball[1][2])**2))+ball[0][1]   # y of a ball's front at x, z
def ball(name,n,seed,c,h,**k): return finish(box(n,seed,c,V(*h)*2,**k),name)
belly=box(64,5,BELLY[0],V(*BELLY[1])*2); finish(belly,'Snowman_Base',.02,1.24)
# (no feet: user, 2026-12-25, "remove the boss's legs too"; the belly reaches 3 cm under the floor instead)
ball('Snowman_Chest',46,7,*CHEST); head=ball('Snowman_Head',46,3,*HEAD)
for side,sx,sd in(('L',1,(2,9,8)),('R',-1,(6,11,10))):
    for (part,(c,r,to)),n,q in zip(ARMS.items(),(26,22,40),sd):
        o=ball(f'Snowman_{part}.{side}',n,q,(c[0]*sx,c[1],c[2]),(r,r,r),sym=False); o.location=(sx*(to[0]-c[0]),to[1]-c[1],to[2]-c[2])
ball('Boss_Arm_Ball',22,13,(0,0,0),(.12,.12,.12),sym=False)
# ---- packed snow where the belly and the chest meet
b=new(); torus(b,(0,.005,1.090),.520,.066,.075,'snow',14,5,.010,2); finish(b,'Snowman_Collars',facet=.8)
# ---- the string of lights round his middle: a dark wire and 12 lamps
b=new(); W=12; Rx=lambda z:CHEST[1][0]*np.sqrt(1-((z-CHEST[0][2])/CHEST[1][2])**2); Q=1.5; at=lambda a,z,r:V(np.cos(a)*(Rx(z)+r),np.sin(a)*(Rx(z)*.95+r),z)
ang=np.arange(W*2)*np.pi/W+np.pi/W/2; zz=[1.215 if i%2 else 1.180 for i in range(W*2)]
rings=[]
for a,z in zip(ang,zz):
    c=at(a,z,.012); o=V(np.cos(a),np.sin(a),0); rings.append([b.verts.new(Vector(c+(o*np.cos(q)+V(0,0,1)*np.sin(q))*.015)) for q in(.5,2.6,4.7)])
fs=[b.faces.new((rings[i][j],rings[(i+1)%len(rings)][j],rings[(i+1)%len(rings)][(j+1)%3],rings[i][(j+1)%3])) for i in range(len(rings)) for j in range(3)]; bmesh.ops.recalc_face_normals(b,faces=fs); band(b,fs,'coal'); finish(b,'Snowman_Light_Wire')
b=new()
for i in range(W):
    a,z=ang[2*i],zz[2*i]; o=V(np.cos(a),np.sin(a),0); s=V(-np.sin(a),np.cos(a),0); d=nz(V(0,0,-1)+o*.55); e=nz(np.cross(s,d)); c=at(a,z,.026); ring=lambda t,r:[c+d*t*Q+(s*np.cos(q)+e*np.sin(q))*r*Q for q in np.arange(5)*2*np.pi/5]
    cap=loft(b,[ring(-.012,.012),ring(.014,.014)],'gold'); g=loft(b,[ring(.012,.013),ring(.036,.025),ring(.060,.018)],'light'); band(b,g,'light',i%4); tip=[f for f in g if len(f.verts)==5][-1]; r=bmesh.ops.poke(b,faces=[tip],offset=.014*Q); band(b,r['faces'],'light',i%4); bmesh.ops.recalc_face_normals(b,faces=cap+[f for f in g if f.is_valid]+r['faces'])
finish(b,'Snowman_Light_Bulbs')
# ---- scarf: a blocky roll as wide as his head and two broad ends on his left
b=new(); fs=torus(b,(0,-.005,1.725),.440,.108,.108,'crimson',14,6,.006,4,1.04); k=stone(16,5,(.150,-.665,1.590),(.360,-.450,1.800),sym=False); m={v:b.verts.new(v.co) for v in k.verts}; band(b,[b.faces.new([m[v] for v in f.verts]) for f in k.faces],'crimson'); k.free()
hang=lambda x,z,d:(x,min(at_(CHEST,x,max(z,1.40))-d,-.10),z)
slab(b,[(.330,-.520,1.680),hang(.400,1.560,.045),hang(.455,1.380,.040),hang(.480,1.225,.035)],[.170,.215,.235,.245],.055,'crimson',(.55,-1,0)); slab(b,[(.235,-.560,1.680),hang(.250,1.540,.075),hang(.262,1.320,.075),hang(.262,1.075,.060)],[.170,.215,.240,.255],.058,'crimson',(.22,-1,.05)); finish(b,'Snowman_Scarf',1.0,1.85)
# ---- the gem (the old buttons' part): a big cut stone on his chest
b=new(); G=V(-.045,at_(CHEST,.045,1.43)-.005,1.43); d=nz(V(-.07,-1,.04)); r=nz(np.cross(V(0,0,1),d)); u=np.cross(d,r); r=-r if r[0]<0 else r; P=lambda x,y,z:Vector(G+r*x+u*y+d*z); k=1.90
rim=[(-.050,.052),(0,.056),(.050,.052),(.084,.014),(.045,-.038),(0,-.090),(-.045,-.038),(-.084,.014)]; top=[(-.030,.030),(0,.032),(.030,.030),(.046,.010),(.026,-.020),(0,-.044),(-.026,-.020),(-.046,.010)]
fs=loft(b,[[P(x*k*.86,y*k*.86,-.080) for x,y in rim],[P(x*k,y*k,-.002) for x,y in rim],[P(x*k,y*k,.066) for x,y in top]],'gem'); bmesh.ops.recalc_face_normals(b,faces=fs); finish(b,'Snowman_Buttons',up=(-.5,-.45,.75))
# ---- carrot nose
b=new(); zn=2.150; q=np.arange(6)*np.pi/3; R=lambda y,r,z:[(np.cos(a)*r,y,z+np.sin(a)*r) for a in q]; fs=loft(b,[R(-.440,.070,zn),R(-.605,.052,zn+.003),R(-.725,.026,zn+.007)],'carrot'); t=[f for f in fs if len(f.verts)==6][-1]; r=bmesh.ops.poke(b,faces=[t],offset=.052); band(b,r['faces'],'carrot'); bmesh.ops.recalc_face_normals(b,faces=b.faces); finish(b,'Snowman_Nose')
# ---- Santa hat with a gold crown for a brim, tipped back a little so the brows show; it sits on the head itself
b=new(); n=11; H=[((0,.012,2.430),.375,0),((0,.018,2.600),.360,0),((.018,.028,2.765),.300,.10),((.080,.044,2.895),.218,.45),((.186,.058,2.950),.155,.95),((.305,.070,2.910),.103,1.45),((.395,.078,2.810),.066,2.0)]
rg=[]
for c,r,t in H: a1=V(np.cos(t),0,-np.sin(t)); a2=V(0,1,0); rg.append([V(*c)+(a1*np.cos(q)+a2*np.sin(q))*r for q in np.arange(n)*2*np.pi/n+np.pi/n])
fs=loft(b,rg,'crimson'); bmesh.ops.recalc_face_normals(b,faces=fs)
p=stone(24,9,(.290,-.065,2.565),(.585,.225,2.840),sym=False); m={v:b.verts.new(v.co) for v in p.verts}; band(b,[b.faces.new([m[v] for v in f.verts]) for f in p.faces],'snow'); p.free()
K=16; ring=lambda r,zf:[b.verts.new((np.cos(a)*r,.012+np.sin(a)*r*.97,zf(i))) for i,a in enumerate(np.arange(K)*2*np.pi/K-np.pi/2)]
hi=lambda i:2.715 if i%2==0 else 2.545; ro=ring(.422,lambda i:2.400); rt=ring(.446,hi); ri=ring(.414,lambda i:hi(i)-.010); rb=ring(.360,lambda i:2.405); fs=[]
for i in range(K):
    j=(i+1)%K
    for x,y in((ro,rt),(rt,ri),(ri,rb),(rb,ro)): fs.append(b.faces.new((x[i],x[j],y[j],y[i])))
band(b,fs,'gold'); bmesh.ops.recalc_face_normals(b,faces=fs); bmesh.ops.rotate(b,verts=b.verts,cent=(0,.012,2.40),matrix=Matrix.Rotation(np.radians(-8),3,'X')); finish(b,'Snowman_Hat')
# ---- the face's thin patch: the head's own facets inside the drawing's frame
def patch(body,name,c,d,side,win,lift=.004,least=.12):
    d=nz(V(*d)); r=nz(np.cross(V(0,0,1),d)); u=np.cross(d,r); c=V(*c); bm=bmesh.new(); bm.from_mesh(body.data); bm.normal_update(); bmesh.ops.delete(bm,geom=[f for f in bm.faces if np.array(f.normal)@d<least or (np.array(f.calc_center_median())-c)@d<-.02],context='FACES'); h=side*win
    for no,s in((r,side/2),(-r,side/2),(u,h/2),(-u,h/2)): cut(bm,Vector(c+no*s),Vector(no),clear=True)
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-5); bm.normal_update(); mv={}
    for v in bm.verts: ns=[np.array(f.normal) for f in v.link_faces]; m=nz(sum(ns)); mv[v]=m*lift/max(.5,min(m@n for n in ns))
    uv=bm.loops.layers.uv.active; K=lambda x:float(np.clip(x,.004,.996))
    for f in bm.faces:
        f.smooth=False
        for l in f.loops: p=np.array(l.vert.co)-c; l[uv].uv=(K(p@r/side+.5),K(p@u/h+.5))
    for v,m in mv.items(): v.co+=Vector(m)
    me=bpy.data.meshes.new('New_'+name); bm.to_mesh(me); bm.free(); me.materials.append(MAT['faces']); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o['Face']=0; o.id_properties_ui('Face').update(min=0,max=7,soft_min=0,soft_max=7,description='Which drawing: '+', '.join(f'{i} {k}' for i,k in enumerate(MOODS))); return o
patch(head,'Snowman_Face',(0,-.01,2.145),(0,-1,0),.770,.75,.006)
tot=0
for o in bpy.data.objects:
    P=np.array([v.co[:] for v in o.data.vertices]); o.data.calc_loop_triangles(); t=len(o.data.loop_triangles); tot+=t if o.name!='Boss_Arm_Ball' else 0; bm=bmesh.new(); bm.from_mesh(o.data); op=sum(1 for e in bm.edges if e.is_boundary); vol=bm.calc_volume(signed=True); bm.free(); print('##',o.name,'tris',t,'open edges',op,'volume %.4f'%vol,'c',((P.min(0)+P.max(0))/2).round(3),'s',np.ptp(P,0).round(3))
print('## all',tot); A=bpy.data.objects['Boss_Arm_Ball']; A.location=(1.9,0,.3)
for sx in(-1,1):   # the balls the game grows between his shoulder, elbow and fist, only to look at
    for k,(p,q,t,rad) in enumerate((('Shoulder','Elbow',.5,.135),('Elbow','Fist',.42,.185))): o=bpy.data.objects.new(f'Arm ball {k+1} (made by the game) '+'RL'[sx>0],A.data); bpy.context.scene.collection.objects.link(o); u,w=V(*ARMS[p][2]),V(*ARMS[q][2]); c=u+(w-u)*t; o.location=(c[0]*sx,c[1],c[2]); o.scale=(rad/.12,)*3; bpy.ops.wm.save_as_mainfile(filepath=OUT)

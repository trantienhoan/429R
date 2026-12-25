"""The rest of the Christmas set, faceted like the snowballs (card Snowball.jpg for the plain one): plain snowball (tree, thrown,
baskets, secret giant), the tree's boulder, the candle bowl, the snowman music player, Santa's sack, the rooftop giant's head;
and the pieces each one breaks into, cut from the new shape itself and put on the old pieces' own points (places.json: where
the old ones are, Unity axes). Same boxes and pivots as the old ones (Blender: front = -Y, up = Z). One 64 px picture:
16 colour ramps of 4 px; every facet's corners sit on a ramp. The drawn faces are the user's own sheet (Snow_Faces.png).
  blender -b --factory-startup --python model.py -- <out .blend> <out .png>"""
import bpy, bmesh, sys, os, json
import numpy as np
from mathutils import Vector, Matrix, Euler
HERE=os.path.dirname(os.path.abspath(__file__)); a_=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []; OUT,PNG=a_[:2]
REPO=os.path.normpath(os.path.join(HERE,'..','..','..','..','..')); SHEET=os.path.join(REPO,'Assets/Themes/Christmas/Textures/Faces/Snow_Faces.png'); AT=json.load(open(os.path.join(HERE,'places.json')))
bpy.ops.wm.read_factory_settings(use_empty=True); V=lambda *a:np.array(a,float); nz=lambda v:v/np.linalg.norm(v); C=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)]); U2B=lambda p:V(-p[0],-p[2],p[1])
# ---- the picture: 16 bands of 4 px, dark (left) to light (right)
BANDS={'ice':['73A4E8','99C2F6','BFDCFC','DCECFF','F1F8FF','FFFFFF'],'deep':['16265C','274489','4672BE','7FAAE6','A9CBF5'],'frost':['2F57A8','4E7DCB','7BA6E6','A9CBF6','CFE3FC'],'snow':['7F6BCB','A08EE2','C4B7F3','DDD4FC','EEE8FF','FBF9FF'],
       'core':['1E0A34','3A1660','5C2C92','7C48BC','9B6CDA'],'crimson':['4A0519','7A0B2B','B0183C','D43450','EE5F70'],'gold':['A3500F','DB8415','F9B529','FFE07A'],'green':['0B3B2C','12664A','1F9A66','5CCB8C'],
       'coal':['1A1526','2C2540','453C5E','665C82'],'mouth':['1C0726','33103F','52194F','7E2A5C'],'cream':['D2B78C','EBD8B4','FAF0DA','FFFDF6'],'glow':['C25A12','F08A2B','FFBE55','FFE6A3'],
       'horn':['2A0A2E','5C1030','A01B3E','E04A55'],'bone':['7C6A8E','AFA0B4','DDD2D0','F7F1E6'],'cloth':['1C0210','36061C','540B2A'],'tooth':['9CC8F2','CFE6FC','F4FAFF','FFFFFF']}
KEY=list(BANDS); PX=64; H=4
def picture():
    im=np.ones((PX,PX,4))
    for i,k in enumerate(KEY):
        c=np.array([C(h) for h in BANDS[k]]); x=np.linspace(0,1,PX-4); s=np.linspace(0,1,len(c)); r=np.stack([np.interp(x,s,c[:,j]) for j in range(3)],1); im[i*H:(i+1)*H,:,:3]=np.concatenate([r[:1]]*2+[r]+[r[-1:]]*2)[None]
    t=bpy.data.images.new('Snow_Props',PX,PX); t.pixels.foreach_set(im.astype(np.float32).ravel()); t.filepath_raw=PNG; t.file_format='PNG'; t.save(); t.pack(); return t
def ramp_uv(band,k): return ((2+(PX-4)*float(np.clip(k,.01,.99)))/PX,(KEY.index(band)*H+H/2)/PX)
# pebble, stone, cut, merge, planes, drop_hidden, patch, the face materials: the snowballs' own (pumpkin_snow/model.py)
s=open(os.path.join(HERE,'..','pumpkin_snow','model.py'),encoding='utf-8').read(); exec(s[s.index('# ---- flat stones'):s.index('MAT={}')]); exec(s[s.index('def patch('):s.index('def body_mat')]); exec(s[s.index('CUT=['):s.index('MAT.update')])
MAT={}
def body_mat():
    m,t,N,K=nodes('Snow Props'); o=N('OutputMaterial',500,0); b=N('BsdfPrincipled',200,0); i=N('TexImage',-150,0); i.image=picture(); K(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.75; K(b.outputs[0],o.inputs[0]); t.nodes.active=i; return m
MAT.update(body=body_mat(),faces=face_mat('Snow Prop faces',False),eyes=face_mat('Snow Prop eyes',True))
# ---- helpers
def new(): b=bmesh.new(); b.faces.layers.int.new('band'); return b
def paint(bm,fs,name):
    L=bm.faces.layers.int.get('band') or bm.faces.layers.int.new('band')
    for f in fs: f[L]=KEY.index(name)
def shade(bm,z0,z1,facet=.62,up=(0,-.25,.95)):
    """Colours: a facet's own tilt + its corners' height -> a place on its band's ramp."""
    bm.normal_update(); uv=bm.loops.layers.uv.active or bm.loops.layers.uv.new('UVMap'); B=bm.faces.layers.int['band']; u=nz(V(*up)); c=(z0+z1)/2; h=(z1-z0)/2; bm.faces.ensure_lookup_table(); bm.faces.index_update()
    for f in bm.faces:
        n=np.array(f.normal); zf=(f.calc_center_median().z-c)/h; r=(np.sin((f.index+1)*12.9898)*43758.5453)%1-.5; b=KEY[f[B]]
        for l in f.loops:
            z=(l.vert.co.z-c)/h; k=.52+.47*(z*(1-facet)+(.45*zf+.55*(n@u))*facet)+r*.19
            if b in('gold','green','cream','horn','tooth'): k=.52+.42*(n@u)+r*.26
            if b=='crimson': k=.50+.26*(n@u)+.16*z+r*.20
            if b in('mouth','cloth'): k=.35+.35*z+r*.2
            if b=='glow': k=.62+.3*z+r*.2
            l[uv].uv=ramp_uv(b,k)
        f.smooth=False
    return bm
def obj(bm,name,at=(0,0,0),mat='body'):
    bm=bm; me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for a in('band','core'): a in me.attributes and me.attributes.remove(me.attributes[a])
    for p in me.polygons: p.use_smooth=False
    me.materials.append(MAT[mat]); o=bpy.data.objects.new(name,me); o.location=at; bpy.context.scene.collection.objects.link(o); ed={}
    for p in me.polygons:
        for k in p.edge_keys: ed[k]=ed.get(k,0)+1
    P=np.array([v.co[:] for v in me.vertices]); print('##',name,'tris',sum(len(p.vertices)-2 for p in me.polygons),'open',sum(v!=2 for v in ed.values()),'min',P.min(0).round(3).tolist(),'max',P.max(0).round(3).tolist()); return o
def outward(bm,fs,c):
    bm.normal_update(); bad=[f for f in fs if np.array(f.normal)@(np.array(f.calc_center_median())-V(*c))<0]; bad and bmesh.ops.reverse_faces(bm,faces=bad)
def ring(c,ax,r,n=10,turn=0.,squash=1.):
    d=nz(V(*ax)); a=nz(np.cross(d,V(1,0,0)) if abs(d[0])<.9 else np.cross(d,V(0,1,0))); b=np.cross(d,a); r=np.broadcast_to(r,(n,)); return [V(*c)+(a*np.cos(q)*squash+b*np.sin(q))*r[i] for i,q in enumerate(np.arange(n)*2*np.pi/n+turn)]
def loft(bm,rings,names,ends=(True,True)):
    """Rings joined one after the other; names: a band for each step."""
    R=[[bm.verts.new(Vector(p)) for p in r] for r in rings]; n=len(R[0]); names=[names]*(len(R)-1) if isinstance(names,str) else names; fs=[]
    for a,b,k in zip(R,R[1:],names): g=[bm.faces.new((a[i],a[(i+1)%n],b[(i+1)%n],b[i])) for i in range(n)]; paint(bm,g,k); fs+=g
    if ends[0]: g=[bm.faces.new(R[0][::-1])]; paint(bm,g,names[0]); fs+=g
    if ends[1]: g=[bm.faces.new(R[-1])]; paint(bm,g,names[-1]); fs+=g
    return fs
def spin(bm,c,R,r,rz,name,n=10,m=4):
    G=[[bm.verts.new(Vector(V(*c)+V(np.cos(a)*(R+r*np.cos(b)),np.sin(a)*(R+r*np.cos(b)),rz*np.sin(b)))) for b in np.arange(m)*2*np.pi/m+np.pi/m] for a in np.arange(n)*2*np.pi/n]; fs=[bm.faces.new((G[i][j],G[(i+1)%n][j],G[(i+1)%n][(j+1)%m],G[i][(j+1)%m])) for i in range(n) for j in range(m)]; paint(bm,fs,name); return fs
def box(c,s): c,s=V(*c),V(*s); return c-s/2,c+s/2
def ball(n,seed,c,s,name,**k): lo,hi=box(c,s); b=stone(n,seed,lo,hi,**k); paint(b,b.faces,name); return b
# ---- pieces: each solid cut where it's nearer to one old piece than to the others, less half a gap; the cut is dark
def cell(bm0,Q,i,gap,core,mid,reach):
    bm=bm0.copy(); uv=bm.loops.layers.uv.active; L=bm.faces.layers.int.new('core')
    for j,q in enumerate(Q):
        if j==i: continue
        n=(q-Q[i])/np.linalg.norm(q-Q[i]); r=bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],dist=1e-6,plane_co=Vector((Q[i]+q)/2-n*gap/2),plane_no=Vector(n),clear_outer=True); e=[g for g in r['geom_cut'] if isinstance(g,bmesh.types.BMEdge)]
        if len(e)>2:
            for f in bmesh.ops.contextual_create(bm,geom=e)['faces']: f[L]=1
    if not bm.faces: return bm
    bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=gap*.4); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-4); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    for f in bm.faces:
        if f[L]:
            for l in f.loops: k=(np.linalg.norm((np.array(l.vert.co)-mid)/reach)-.15)/.8; l[uv].uv=ramp_uv(core,k)
    return bm
def pieces(solid,name,old,gap,core,to=None,whole={}):
    """old: the old pieces' points and middles (Unity axes); to: a 4x4 that takes the solid into the pieces' space first."""
    at=[U2B(p) for p in old['at']]; mid=[U2B(p) for p in old['mid']]; use=[i for i in range(len(at)) if i not in whole]; Q=[mid[i] for i in use]; b0=solid.copy()
    if to is not None: bmesh.ops.transform(b0,matrix=to,verts=b0.verts)
    P=np.array([v.co[:] for v in b0.verts]); c=(P.max(0)+P.min(0))/2; h=(P.max(0)-P.min(0))/2
    for i in range(len(at)):
        b=whole[i].copy() if i in whole else cell(b0,Q,use.index(i),gap,core,c,h); bmesh.ops.translate(b,verts=b.verts,vec=-Vector(at[i])); assert b.faces,(name,i,'is empty'); obj(b,f'{name}_{i+1}',at[i])
    b0.free()
# ==== 1 the plain snowball; growing on the tree (its stem point on top); the bowling one, rounder
c,z=U2B((.0006,.0320,.0056)),V(.5683,.5563,.4452); PL=ball(40,int(os.environ.get('P1',5)),c,z,'ice',sym=False); shade(PL,c[2]-z[2]/2,c[2]+z[2]/2)
g=PL.copy(); bmesh.ops.translate(g,verts=g.verts,vec=(0,0,-.2576)); obj(PL.copy(),'Snow_Plain'); obj(g,'Snow_Plain_Growing'); pieces(PL,'Snow_Plain_Piece',AT['plain'],.010,'deep')
c=U2B((.0004,.0268,-.0005)); b=ball(40,int(os.environ.get('P2',9)),c,V(.445,.445,.445),'ice',sym=False); obj(shade(b,c[2]-.2225,c[2]+.2225),'Snow_Round')
# ==== 2 the boulder on the tree: harder, bluer, with a cap of fresh snow
c,z=U2B((-.1836,-.0732,.0142)),V(2.4257,2.4714,2.3475); BO=ball(58,int(os.environ.get('P3',4)),c,z,'frost',sym=False); BO.normal_update(); paint(BO,[f for f in BO.faces if f.normal.z>.42],'ice'); shade(BO,c[2]-z[2]/2,c[2]+z[2]/2); obj(BO.copy(),'Snow_Boulder')
M=Matrix.Translation(Vector(U2B((.134,-.042,.010))))@Matrix.Rotation(np.radians(-270),4,'Z')@Matrix.Scale(2.492,4); pieces(BO,'Snow_Boulder_Piece',AT['boulder'],.020,'deep',M.inverted())
# ==== 3 the candle in a bowl of snow
BW=ball(34,int(os.environ.get('P4',7)),(0,-.0038,-.040),(.394,.396,.188),'ice',jit=.12,sym=False); RIM=-.030; fs=cut(BW,(0,0,RIM),(0,0,1),clear=True,fill=True); f=fs[0]; bmesh.ops.inset_individual(BW,faces=[f],thickness=.030,depth=0); r=bmesh.ops.inset_individual(BW,faces=[f],thickness=.035,depth=-.050); paint(BW,r['faces']+[f],'glow')
shade(BW,-.134,RIM); LIP=[x for x in BW.faces if x.normal.z>.9 and x.calc_center_median().z>RIM-.002]; uv=BW.loops.layers.uv.active
for x in LIP:
    for l in x.loops: l[uv].uv=ramp_uv('ice',.93)
CA=new(); R8=lambda z,r,**k:ring((0,0,z),(0,0,1),r,8,**k); wax=.044*(1+.10*np.array([0,1,0,.6,0,1,.2,.5])); loft(CA,[R8(-.082,.047),R8(-.030,.046),R8(.012,wax*1.04),R8(.026,.036)],'cream'); loft(CA,[R8(.020,.0052),R8(.044,.0040)],'coal'); shade(CA,-.082,.030)
BWL=BW.copy(); 
for f in list(CA.faces): pass
def joined(*bs):
    b=new(); b.loops.layers.uv.new('UVMap'); 
    for x in bs: m=bpy.data.meshes.new('t'); x.to_mesh(m); b.from_mesh(m); bpy.data.meshes.remove(m)
    return b
obj(joined(BW,CA),'Snow_Candle_Bowl')
T=Matrix.Translation(Vector(U2B((.121,-.058,0))))@Matrix.Rotation(np.radians(-47),4,'Y')@Matrix.Scale(.731,4)      # the drop's place on the candle (Unity: 47 deg about z)
old=AT['candle']; at=[U2B(p) for p in old['at']]; mid=[np.array(T@Vector(U2B(p))) for p in old['mid']]; cm=np.mean(mid,0); mid=[m-cm+V(0,0,-.07) for m in mid]; P=np.array([v.co[:] for v in BW.verts]); cc=(P.max(0)+P.min(0))/2; hh=(P.max(0)-P.min(0))/2
for i in range(3):
    b=cell(BW,mid,i,.006,'deep',cc,hh); bmesh.ops.transform(b,matrix=T.inverted(),verts=b.verts); at[i]=np.array(T.inverted()@Vector(mid[i])); bmesh.ops.translate(b,verts=b.verts,vec=-Vector(at[i])); obj(b,f'Snow_Candle_Piece_{i+1}',at[i]); print('## candle piece',i+1,'in Unity at',np.round([-at[i][0],at[i][2],-at[i][1]],4).tolist())      # (they move there: the old ones sat far from the bowl)
# ==== 4 the music player: a snowman's head with a golden horn; a drawn face
lo,hi=V(-.275,-.269,.024),V(.252,.255,.419); HD=stone(46,int(os.environ.get('P5',3)),lo,hi); paint(HD,HD.faces,'snow'); shade(HD,.024,.419)
HO=new(); ax=nz(V(0,-.93,.36)); BC=V(-.048,-.205,.690); N=10; rg=lambda c,a,r:ring(c,a,r,N)
loft(HO,[rg((-.04,.055,.385),(0,-.05,1),.050),rg((-.04,.055,.455),(0,-.18,1),.043),rg((-.041,.030,.520),(0,-.6,1),.062),rg((-.044,-.055,.610),(0,-.93,.62),.115),rg(BC,ax,.236),rg(BC+ax*.012,ax,.258),rg(BC+ax*.040,ax,.256),rg(BC+ax*.034,ax,.222),rg(V(-.046,-.105,.645),(0,-.93,.5),.110),rg(V(-.044,-.040,.612),(0,-.93,.62),.045)],['gold']*4+['crimson','crimson','crimson','horn','mouth'],(True,True))
HO.normal_update(); bmesh.ops.recalc_face_normals(HO,faces=HO.faces); shade(HO,.38,.95); pl=obj(joined(HD,HO),'Snow_Music_Player')
m=bpy.data.meshes.new('t'); HD.to_mesh(m); hd=bpy.data.objects.new('t',m); fc=patch(hd,'Snow_Music_Player_Face',(-.011,-.007,.216),(0,-1,.04),.49); fc.parent=pl; bpy.data.objects.remove(hd)
pieces(HD,'Snow_Music_Piece',AT['music'],.010,'core',whole={7:HO})
# ==== 5 Santa's sack
SK=ball(40,int(os.environ.get('P6',6)),(.0035,-.0025,-.590),(.789,.779,.720),'crimson',jit=.14,sym=False); shade(SK,-.95,-.23)
NK=new(); w8=1+.10*np.array([1,-.6,.8,-1,.5,-.8,1,-.4]); R9=lambda z,r,wv=0:ring((0,-.004,z),(0,0,1),r*(1+(w8-1)*wv),8); loft(NK,[R9(-.300,.190),R9(-.215,.135),R9(-.165,.112),R9(-.100,.140,.8),R9(-.005,.185,1),R9(-.012,.150,1),R9(-.085,.080)],['crimson']*4+['crimson','cloth'],(True,True)); bmesh.ops.recalc_face_normals(NK,faces=NK.faces); shade(NK,-.30,.02)
RP=new(); fs=spin(RP,(0,-.005,-.167),.122,.026,.024,'gold',9,4); bmesh.ops.recalc_face_normals(RP,faces=RP.faces); shade(RP,-.2,-.13)
PR=new(); x=bmesh.new(); bmesh.ops.create_cube(x,size=1); x.faces.layers.int.new('band'); paint(x,x.faces,'green'); W=.13
for d in((1,0,0),(0,1,0)):
    for sgn in(-1,1): cut(x,V(*d)*sgn*W,d)
for f in x.faces:
    q=f.calc_center_median(); (abs(q.x)<W or abs(q.y)<W) and paint(x,[f],'gold')
bmesh.ops.transform(x,matrix=Matrix.Translation((-.030,-.020,.050))@Euler((.18,-.30,.35)).to_matrix().to_4x4()@Matrix.Diagonal((.135,.135,.150,1)),verts=x.verts); PR=x; shade(PR,-.03,.14)
TOP=joined(NK,RP,PR); obj(joined(SK,NK,RP,PR),'Snow_Sack'); pieces(SK,'Snow_Sack_Piece',{'at':AT['sack']['at'],'mid':AT['sack']['mid']},.012,'cloth')      # (the top goes on the last piece: below)
o=bpy.data.objects['Snow_Sack_Piece_5']; b=bmesh.new(); b.from_mesh(o.data); m=bpy.data.meshes.new('t'); t=TOP.copy(); bmesh.ops.translate(t,verts=t.verts,vec=-Vector(o.location)); t.to_mesh(m); b.from_mesh(m); b.to_mesh(o.data)
[p.__setattr__('use_smooth',False) for p in o.data.polygons]; [o.data.attributes.remove(o.data.attributes[a]) for a in('band','core') if a in o.data.attributes]
# ==== 6 the rooftop giant's head (built facing -Y, saved facing +Y as his mesh does): crown, ice horns, an open grin full of icicles.
#      His jaw bone hinges low at the front, so the chin hangs open by itself (OPEN) and only moves a little with the bone (menu 34)
Z0,Z1=5.66,9.66; HG=stone(64,int(os.environ.get('P7',11)),(-2.72,-3.0,Z0),(2.72,2.15,Z1)); paint(HG,HG.faces,'snow'); MZ,MY=7.10,-.95       # the mouth's height; how far back the jaw goes
def part(b,planes_):
    b=b.copy()
    for co,no in planes_:
        r=cut(b,co,no,clear=True,fill=True); paint(b,r,'mouth')
    return b
JAW=part(HG,[((0,0,MZ-.05),(0,0,1)),((0,MY-.06,0),(0,1,0))]); 
def sunk(b,test,thick,deep):
    b.normal_update(); fs=[f for f in b.faces if KEY[f[b.faces.layers.int['band']]]=='mouth' and test(f)]
    if fs: bmesh.ops.inset_individual(b,faces=fs[:1],thickness=thick,depth=-deep)
sunk(JAW,lambda f:f.normal.z>.9,.42,.10); OPEN=Matrix.Translation((0,MY-.06,MZ-.05))@Matrix.Rotation(np.radians(float(os.environ.get('OPEN',17))),4,'X')@Matrix.Translation((0,-MY+.06,-MZ+.05))
HU=HG.copy(); up=part(HG,[((0,0,MZ),(0,0,-1))]); back=part(HG,[((0,0,MZ),(0,0,1)),((0,MY,0),(0,-1,0))])
HEAD=new()
for x in(up,back): x.normal_update()
for f in up.faces:       # the upper half's floor: only its front is the mouth's roof
    pass
sunk(up,lambda f:f.normal.z<-.9,.42,.14)
def teeth(b,z,dirz,n,seed):
    r=np.random.RandomState(seed); fr=[f for f in HG.faces]; pl=planes(HG)
    for i in range(n):
        a=np.radians(-60+120*(i+.5)/n); o_=V(np.sin(a),-np.cos(a),0); c0=V(0,-.4,z); hit=min((c-c0)@m/(o_@m) for c,m in pl if o_@m>1e-6); p=c0+o_*(hit-(.52 if dirz<0 else .38)); s=.30+.07*r.rand(); l=(.66+.24*r.rand())*(1.2 if i in(1,n-2) else .85)*(1 if dirz<0 else .78)
        t=[p+V(np.cos(q),np.sin(q),0)*s for q in np.arange(4)*np.pi/2+a+np.pi/4]; vs=[b.verts.new(Vector(q-V(0,0,dirz*.10))) for q in t]; tip=b.verts.new(Vector(p+V(0,0,dirz*l)+o_*.05)); g=[b.faces.new((vs[k],vs[(k+1)%4],tip)) for k in range(4)]+[b.faces.new(vs[::-1])]; paint(b,g,'tooth'); outward(b,g,p+V(0,0,dirz*l*.3))
HG.normal_update(); TU,TL=new(),new(); teeth(TU,MZ,-1,7,3); teeth(TL,MZ-.05,1,6,5)
CR=new(); k=10; q=np.arange(k)*2*np.pi/k; tall=np.where(np.arange(k)%2==0,1.55,.62); cz=9.02; cy=-.35
ro=[V(np.sin(a)*1.72,cy-np.cos(a)*1.72,cz) for a in q]; rm=[V(np.sin(a)*1.84,cy-np.cos(a)*1.84,cz+.62) for a in q]; rt=[V(np.sin(a)*(1.90+.10*(t>1)),cy-np.cos(a)*(1.90+.10*(t>1)),cz+.62+t) for a,t in zip(q,tall)]; ri=[V(np.sin(a)*1.72,cy-np.cos(a)*1.72,cz+.62+t*.9) for a,t in zip(q,tall)]; rb=[V(np.sin(a)*1.56,cy-np.cos(a)*1.56,cz+.35) for a in q]
loft(CR,[ro,rm,rt,ri,rb],['gold','gold','gold','gold'],(True,True)); bmesh.ops.recalc_face_normals(CR,faces=CR.faces)
g=ball(12,3,V(0,cy-1.86,cz+.42),V(.46,.30,.52),'crimson'); CRG=g; shade(CR,cz,cz+2.2); shade(CRG,cz+.1,cz+.7)
HN=new()
for sx in(-1,1):
    P=[V(sx*2.0,-.30,8.35),V(sx*2.62,-.30,8.95),V(sx*2.86,-.34,9.75),V(sx*2.72,-.40,10.75)]; r=[.52,.40,.24,.03]; ds=[P[1]-P[0],P[2]-P[0],P[3]-P[1],P[3]-P[2]]; fs=loft(HN,[ring(p,d,x,6) for p,d,x in zip(P,ds,r)],'deep')
bmesh.ops.recalc_face_normals(HN,faces=HN.faces); shade(HN,7.6,11.0,facet=.35)
for x in(up,back,JAW,TU,TL): shade(x,Z0,Z1)
m=bpy.data.meshes.new('t'); up.to_mesh(m); hd=bpy.data.objects.new('t',m); PZ=8.32; eyes=patch(hd,'Snow_Giant_Eyes',(0,-.4,PZ),(0,-1,.12),5.7,WIN,lift=.03); eyes.parent=None; bpy.data.objects.remove(hd)
R180=Matrix.Rotation(np.pi,4,'Z'); head=joined(up,back,TU,CR,CRG,HN); jaw=joined(JAW,TL); bmesh.ops.transform(jaw,matrix=OPEN,verts=jaw.verts)
for b,n in((head,'Snow_Giant_Head'),(jaw,'Snow_Giant_Jaw')): bmesh.ops.transform(b,matrix=R180,verts=b.verts); obj(b,n)
eyes.data.transform(R180); eyes['Face']=8
bpy.ops.wm.save_as_mainfile(filepath=OUT,compress=True); print('## saved',OUT)

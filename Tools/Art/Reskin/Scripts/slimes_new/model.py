"""The two slimes after the concept cards (user, 2026-12-25): the flying one, a jelly dome with a wavy skirt and white feathered
wings; the giant, a faceted crystal mound with two big fists and a gold crown. One look for every day and Christmas (the cards are
the same). Same part names, places and hinges as the user's Flying_Slime.fbx and Giant_Slime.fbx, so every slime in the game wears
them without a change of its own; no stem and no eye parts any more: the faces are drawn (faces.py), 8 for each, on the body itself.
One picture for both (1024: the 16 faces and a strip of colours). Its alpha says what takes the slime's paint colour (429/Slime Lit).
A second UV map, "Face": the size of a face cell on the corners that show the face (the shader moves those to the drawing it wants),
-1 on the crown's (the shader hides it on a slime that isn't a king), 0 elsewhere.
  python faces.py <job>/faces.png ; blender -b --factory-startup --python model.py      -> <job>/Slimes.blend, Slimes_Paint.png, Slimes_Glow.png"""
import os, sys
HERE=os.path.dirname(os.path.abspath(__file__)); JB=os.environ.get('JOBDIR') or 'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/slimes/'
BUGKIT=os.path.join(HERE,'..','bee_snow','bugkit.py'); exec(open(BUGKIT,encoding='utf-8').read())       # (kit.py, pebble, mir, nz, V, ...)
N=1024; CW,CH=.25,.1875; ROW=dict(giant=0,fly=2)      # a face cell; its first row from the top
bpy.ops.wm.read_factory_settings(use_empty=True)
class Part:
    """A mesh in the making: corners, faces with their UVs, what each face is, its facet's shade."""
    def __init__(s): s.v=[]; s.f=[]; s.u=[]; s.w=[]; s.sm=[]
    def add(s,vs,fs,us,face=0.,smooth=False):
        n=len(s.v); s.v+=[V(*p) for p in vs]
        for f,u in zip(fs,us): s.f.append([n+i for i in f]); s.u.append(u); s.w.append(face); s.sm.append(smooth)
    def make(s,name,origin):
        me=bpy.data.meshes.new(name); me.from_pydata([tuple(map(float,p-origin)) for p in s.v],[],s.f); a=me.uv_layers.new(name='UVMap'); b=me.uv_layers.new(name='Face')
        for p,u,w,sm_ in zip(me.polygons,s.u,s.w,s.sm):
            p.use_smooth=sm_
            for l,c in zip(p.loop_indices,u): a.data[l].uv=c; b.data[l].uv=(CW,CH) if w>0 else (w,0.)
        o=bpy.data.objects.new(name,me); o.location=[float(x) for x in origin]; bpy.context.scene.collection.objects.link(o); return o
px=lambda x,y:(x/N,y/N)
def cell_uv(kind,x,z,win): cx,cz,hw=win; hh=hw*.75; return (((x-cx)/hw*.5+.5)*CW,1-ROW[kind]*CH-CH+((z-cz)/hh*.5+.5)*CH)
# ------------------------------------------------------------------------------------------------------------------- the flying one
FWIN=(0.,.0155,.114); SEG=20
RING=[(.107,.030,0),(.096,.057,0),(.077,.081,0),(.049,.101,0),(.015,.112,0),(-.018,.119,0),(-.044,.127,.35),(-.064,.138,.8),(-.082,.144,1),(-.098,.137,1),(-.104,.110,.8)]
def fly_point(j,i): z,r,k=RING[j]; t=i*2*np.pi/SEG; w=np.cos(5*t)*k; r=r*(1+.05*w); return V(r*np.sin(t),-r*np.cos(t),z-.011*w)
def skirt_line(t): return -.049-.010*np.cos(5*t)+.012*np.cos(2*t)          # above it the body's own colour, under it lighter
def fly_paint(P):
    """The body's paint at these points: its shade (darker = less green, so it turns deeper, not greyer), and how much of the slime's
    colour it takes (less = paler)."""
    x,y,z=P[:,0],P[:,1],P[:,2]; t=np.arctan2(x,-y); n=len(x); ONE=np.ones(3,np.float32); BODY=np.array([.93,.80,.95],np.float32); g=np.repeat(BODY[None],n,0); a=np.ones(n)
    g=L(g,ONE,.45*S(-.01,.10,z)); k=S(.004,-.004,z-skirt_line(t)); g=L(g,ONE,k); a-=.13*k; k=S(-.090,-.103,z); g=L(g,np.array([.80,.62,.84],np.float32),k); a+=.13*k          # the pale skirt, darker right under it
    def blob(cx,cz,w,h,tilt,front=1): c,s=np.cos(tilt),np.sin(tilt); dx,dz=(x-cx),(z-cz); q=np.sqrt(((dx*c+dz*s)/w)**2+((-dx*s+dz*c)/h)**2); return np.where(y*front<.03,q,9.)
    for cx,cz,w,h,tl,al,fr in((-.036,.073,.027,.0135,.50,.03,1),(-.077,.040,.0115,.0095,.5,.50,1),(.036,.073,.022,.011,-.5,.35,-1)):      # its shines, in front and one behind
        q=blob(cx,cz,w,h,tl,fr); k=S(1.36,1.24,q); a=np.minimum(a,1-.22*k); g=L(g,ONE,k); k=S(1.05,.95,q); a=a*(1-k)+al*k
    q=np.sqrt(((t+1.02+(z+.040)*1.6)/.085)**2+((z+.040)/.021)**2); k=S(1.06,.94,q); a=a*(1-k)+np.minimum(a,.56)*k; g=L(g,ONE,k)          # and one on its cheek
    return np.clip(g,0,1),np.clip(a,0,1)
fly=Part(); PV=[fly_point(j,i) for j in range(len(RING)) for i in range(SEG)]; vs=PV+[V(0,0,.112),V(0,0,-.094)]; fs=[]; us=[]; wf=[]
FL=dict(x0=6,x1=506,y0=8,y1=248); lat=lambda j:FL['y1']-(j+1)/(len(RING)+1)*(FL['y1']-FL['y0'])
def side_uv(j,i): return px(FL['x0']+(i/SEG)*(FL['x1']-FL['x0']),lat(j))      # (i counts on from the back seam)
def fly_face(j,i): return 0<=j<len(RING)-1 and RING[j][0]<=.098 and RING[j+1][0]>=-.0665 and min(i%SEG,SEG-1-i%SEG)<=2
for i in range(SEG):
    i2=(i+1)%SEG; b=(i+SEG//2)%SEG
    fs.append([len(PV),i,i2]); us.append([px(FL['x0']+(b+.5)/SEG*(FL['x1']-FL['x0']),FL['y1']),side_uv(0,b),side_uv(0,b+1)]); wf.append(0.)
    for j in range(len(RING)-1):
        q=[j*SEG+i,(j+1)*SEG+i,(j+1)*SEG+i2,j*SEG+i2]; fs.append(q); on=fly_face(j,i); wf.append(float(on)); us.append([cell_uv('fly',vs[k][0],vs[k][2],FWIN) for k in q] if on else [side_uv(j,b),side_uv(j+1,b),side_uv(j+1,b+1),side_uv(j,b+1)])
    j=len(RING)-1; fs.append([len(PV)+1,j*SEG+i2,j*SEG+i]); us.append([px(FL['x0']+(b+.5)/SEG*(FL['x1']-FL['x0']),FL['y0']),side_uv(j,b+1),side_uv(j,b)]); wf.append(0.)
for f,u,w in zip(fs,us,wf): fly.f.append(list(f)); fly.u.append(u); fly.w.append(w); fly.sm.append(True)
fly.v=[V(*p) for p in vs]; body=fly.make('Slime_Body',V(0,0,0))
# --- the wings: three feathers each, in the plane that leans back a little; white on top, lilac under the ridge
WHITE_COL,LILAC_COL=(520,536),(544,560); WY=(144,248)
FEATHER=[((-.026,-.006),(.112,.118),(.0,.021,.031,.031,.0),(.0,.024,.034,.022,.0)),((-.022,-.010),(.116,.050),(.0,.015,.021,.020,.0),(.0,.015,.020,.013,.0)),((-.020,-.018),(.090,.004),(.0,.013,.018,.017,.0),(.0,.013,.016,.011,.0))]
def wing(side):
    w=Part(); piv=V(side*.1144,.0058,.0374); out=nz(V(side*1.,.36,0)); up=nz(V(0,.10,1)); fw=np.cross(out,up)*(1 if side<0 else -1); fw=fw if fw[1]<0 else -fw
    for n,(a,b,tw,bw) in enumerate(FEATHER):
        a,b=np.array(a),np.array(b); d=(b-a)/np.linalg.norm(b-a); nn=np.array([-d[1],d[0]]); st=np.array([0,.30,.58,.86,1.]); th=.0070*(1-.12*n); off=fw*(.0045*(1-n))          # (they overlap like shingles)
        P3=lambda q,h:piv+out*q[0]+up*q[1]+fw*h+off; c=[a+(b-a)*t for t in st]; T=[P3(q+nn*x,0) for q,x in zip(c,tw)]; B=[P3(q-nn*x,0) for q,x in zip(c,bw)]; F=[P3(q+nn*(x-y)*.10,th*np.sin(np.pi*min(1,t*.9+.12))) for q,x,y,t in zip(c,tw,bw,st)]; K=[P3(q+nn*(x-y)*.10,-th*np.sin(np.pi*min(1,t*.9+.12))) for q,x,y,t in zip(c,tw,bw,st)]
        for up_,(E,cc) in enumerate(((B,LILAC_COL),(T,WHITE_COL))):
            for bk,R in enumerate((F,K)):
                for i in range(4):
                    q=[E[i],E[i+1],R[i+1],R[i]]; v=[WY[0]+(WY[1]-WY[0])*t for t in(st[i],st[i+1],st[i+1],st[i])]; u=[px(cc[0]+2,v[0]),px(cc[0]+2,v[1]),px(cc[1]-2,v[2]),px(cc[1]-2,v[3])]
                    if i==0: q,u=[q[0],q[1],q[2]],[u[0],u[1],u[2]]          # root and tip are points
                    elif i==3: q,u=[q[0],q[1],q[3]],[u[0],u[1],u[3]]
                    if i==0: q=[R[0],E[1],R[1]]
                    nrm=np.cross(q[1]-q[0],q[2]-q[0])
                    if nrm@(fw*(-1 if bk else 1))<0: q,u=q[::-1],u[::-1]
                    w.add(q,[list(range(len(q)))],[u])
    o=w.make('Slime_Wing_'+('L' if side>0 else 'R'),piv); bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.to_mesh(o.data); bm.free(); return o
wings=[wing(1),wing(-1)]
# ----------------------------------------------------------------------------------------------------------------------- the giant
HINGE=V(-.0174,.412,.1062); CX,CY,Z0=-.0169,.0709,-.134; GWIN=(CX,Z0+.265,.22/.86); GX=(588,700); GY=(140,248); SEED=int(os.environ.get('SEED') or 7)
def shade(n,seed): return float(np.clip(.5+.52*(n@nz(V(-.38,-.40,.86)))+(np.sin(seed*78.233)*43758.5%1-.5)*.26,0,1))
def g_paint(k,h):
    """A facet's paint: shade k (0 turned away .. 1 turned to the light), h = how high up on the slime (0..1)."""
    k=np.clip(np.asarray(k,float)+(np.asarray(h,float)-.5)*.10,0,1); sh=k.shape; k=k.ravel()
    g=ramp(k,(0,V(.66,.52,.76)),(.30,V(.78,.66,.86)),(.55,V(.92,.84,.95)),(.72,V(1,1,1)),(1,V(1,1,1))); a=1-.16*S(.66,.82,k)-.26*S(.84,.96,k); return g.reshape(sh+(3,)),a.reshape(sh)
def g_uv(k,z): return px(GX[0]+4+(GX[1]-GX[0]-8)*k,GY[0]+4+(GY[1]-GY[0]-8)*float(np.clip((z-Z0)/.56,0,1)))
def bm_of(vv,ff):
    bm=bmesh.new(); X=[bm.verts.new(p) for p in vv]; fl=bm.faces.layers.int.new('facet'); kl=bm.faces.layers.float.new('k')
    for i,f in enumerate(ff):
        q=bm.faces.new([X[a] for a in f]); q[fl]=i
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); c=np.mean([v.co[:] for v in bm.verts],0)
    if sum(f.normal.dot(f.calc_center_median()-Vector(c)) for f in bm.faces)<0: bmesh.ops.reverse_faces(bm,faces=bm.faces)
    for f in bm.faces: f[kl]=shade(np.array(f.normal),f[fl]+SEED)
    return bm
def cut(bm,co,no,faces=None,clear=True):
    fs_=bm.faces[:] if faces is None else faces; ed={e for f in fs_ for e in f.edges}; ve={v for f in fs_ for v in f.verts}; bmesh.ops.bisect_plane(bm,geom=list(ve)+list(ed)+list(fs_),plane_co=co,plane_no=no,clear_outer=clear,dist=1e-5)
def rim(bm):
    """The open edge, corner after corner."""
    ed=[e for e in bm.edges if e.is_boundary]; nx={}
    for e in ed: a,b=e.verts; nx.setdefault(a,[]).append(b); nx.setdefault(b,[]).append(a)
    s=ed[0].verts[0]; L_=[s]; p=None; c=s
    while True:
        n=next((x for x in nx[c] if x is not p),None)
        if n is None or n is s: break
        L_.append(n); p,c=c,n
    assert len(L_)==len(ed),(len(L_),len(ed)); return L_
def emit(part,bm,win=False):
    fl=bm.faces.layers.int['facet']; kl=bm.faces.layers.float['k']; wl=bm.faces.layers.int.get('win'); bm.verts.index_update()
    for f in bm.faces:
        q=[np.array(v.co[:]) for v in f.verts]
        if win and wl and f[wl]: part.add(q,[list(range(len(q)))],[[cell_uv('giant',p[0],p[2],GWIN) for p in q]],face=1.)
        else: part.add(q,[list(range(len(q)))],[[g_uv(f[kl],p[2]) for p in q]])
SL=.185; plane_no=nz(V(0,-SL,1)); split=lambda y:HINGE[2]+(y-HINGE[1])*SL      # where the head tips off its jaw: high at the back, low in front
hv,hf=pebble(int(os.environ.get('FACETS') or 58),SEED,True,.16)
def mound(p): z=p[2]; k=1-.13*max(z,0)**2; return V(CX+p[0]*.392*k,CY+p[1]*.350*k,Z0+.095+z*.462)
hv=np.array([mound(p) for p in hv]); head=bm_of(hv,hf); jaw=bm_of(hv,hf)
cut(head,HINGE,-plane_no); cut(jaw,HINGE,plane_no); cut(jaw,V(0,0,Z0),V(0,0,-1))
# the face's window: the front facets are cut along it (each piece stays in its facet's plane and shade: nothing shows)
wl=head.faces.layers.int.new('win'); hw=GWIN[2]*.985; hh=hw*.75
front=lambda:[f for f in head.faces if f.normal.y<-.10]
for co,no in((V(GWIN[0]+hw,0,0),V(1,0,0)),(V(GWIN[0]-hw,0,0),V(-1,0,0)),(V(0,0,GWIN[1]+hh),V(0,0,1)),(V(0,0,GWIN[1]-hh),V(0,0,-1))): cut(head,co,no,front(),False)
for f in front():
    c=f.calc_center_median()
    if abs(c.x-GWIN[0])<hw and abs(c.z-GWIN[1])<hh: f[wl]=1
below,upper=Part(),Part(); emit(below,head,True)
MAW,TONGUE,TOOTH_C=(816,832),(836,852),(856,872); LIP=.80
def maw(part,bm,down):
    """The inside of the mouth: a lip of its own skin round a dark hollow."""
    L_=[np.array(v.co[:]) for v in rim(bm)]; c=np.mean(L_,0); fw=plane_no if down else -plane_no      # which way it opens
    inn=[c+(p-c)*LIP for p in L_]; deep=c-fw*(.055 if down else .075)+V(0,-.02,0); n=len(L_); k=.74 if down else .30
    for i in range(n):
        a,b=L_[i],L_[(i+1)%n]; a2,b2=inn[i],inn[(i+1)%n]; q=[a,b,b2,a2]; flip=np.cross(q[1]-q[0],q[2]-q[0])@fw<0; u=[g_uv(k,.2)]*4; part.add(q[::-1] if flip else q,[[0,1,2,3]],[u])
        q=[a2,b2,deep]; m=(a2+b2)/2; t=down and m[1]<c[1]+.02 and abs(m[0]-c[0])<.20; cc=TONGUE if t else MAW; u=[px(cc[0]+4,GY[1]-6),px(cc[1]-4,GY[1]-6),px((cc[0]+cc[1])/2,GY[0]+6)]
        part.add(q[::-1] if flip else q,[[0,1,2]],[u[1::-1]+[u[2]] if flip else u])
    return c,L_
def teeth(part,c,L_,up,spots,h,w):
    ang=[np.arctan2(p[0]-c[0],-(p[1]-c[1])) for p in L_]; o=sorted(zip(ang,range(len(L_)))); A=[a for a,_ in o]; P=[L_[i] for _,i in o]
    for a in spots:
        p=V(*[np.interp(a,A,[q[k] for q in P]) for k in range(3)]); b=c+(p-c)*(LIP-.03); t=nz(V(np.cos(a),np.sin(a),0)); i=nz(c-b); hgt=h*(1-.22*abs(a)); tip=b+up*hgt+i*.010; q=[b-t*w-i*.004,b+t*w-i*.004,b+i*w*1.1]
        for x,y in((0,1),(1,2),(2,0)):
            f=[q[x],q[y],tip]; m=(q[0]+q[1]+q[2])/3
            if np.cross(f[1]-f[0],f[2]-f[0])@((f[0]+f[1])/2-m)<0: f=f[::-1]; uu=[px(TOOTH_C[0]+8,GY[1]-6),px(TOOTH_C[0]+8,GY[0]+8),px(TOOTH_C[0]+8,GY[0]+8)]
            else: uu=[px(TOOTH_C[0]+8,GY[0]+8),px(TOOTH_C[0]+8,GY[0]+8),px(TOOTH_C[0]+8,GY[1]-6)]
            part.add(f,[[0,1,2]],[uu])
c,L_=maw(below,head,False); teeth(below,c,L_,-plane_no,(-.62,-.21,.21,.62),.080,.030)
# the jaw: its floor closed, then the hollow, then the fists on it
def floor_cap(part,bm):
    ring=[v for v in bm.verts if abs(v.co.z-Z0)<1e-4]; r=sorted(ring,key=lambda v:np.arctan2(v.co.x-np.mean([w.co.x for w in ring]),v.co.y-np.mean([w.co.y for w in ring]))); q=[np.array(v.co[:]) for v in r]
    if np.cross(q[1]-q[0],q[2]-q[1])[2]>0: q=q[::-1]
    part.add(q,[list(range(len(q)))],[[g_uv(.05,Z0)]*len(q)]); bm.faces.new([bm.verts[v.index] for v in (r if True else r)])
jaw.verts.index_update(); jaw.verts.ensure_lookup_table(); emit(upper,jaw); floor_cap(upper,jaw); c,L_=maw(upper,jaw,True); teeth(upper,c,L_,plane_no,(-.80,-.40,0.,.40,.80),.092,.031)
# the throat: a thin wall up from the jaw's back, inside the head while the mouth is shut, so an open mouth never comes off at the back
def throat(part,c,L_,most=88.,ring=.87):
    ang=lambda p:np.degrees(np.arctan2(p[0]-c[0],p[1]-c[1])); q=sorted([p for p in L_ if abs(ang(p))<most+18],key=ang); lo=[]; hi=[]
    for p in q:
        a=min(abs(ang(p))/most,1.); h=(.035+(HINGE[1]-p[1])*.62)*(1-a**5); b=c+(p-c)*ring; lo.append(b-plane_no*.004); hi.append(b+plane_no*max(h,0)+nz(c-b)*max(h,0)*.30)
    U=lambda y:px((MAW[0]+MAW[1])/2,y); skin=lambda k:g_uv(k,.2)
    for i in range(len(q)-1):
        f=[lo[i],lo[i+1],hi[i+1],hi[i]]; m=(f[0]+f[1])/2-c; out=np.cross(f[1]-f[0],f[2]-f[0])@m>0; u=[skin(.34),skin(.34),skin(.16),skin(.16)]; v=[U(GY[1]-6),U(GY[1]-6),U(GY[1]-60),U(GY[1]-60)]
        part.add(f if out else f[::-1],[[0,1,2,3]],[u if out else u[::-1]]); g=[x+nz(c-x)*.005 for x in f]; part.add(g[::-1] if out else g,[[0,1,2,3]],[v[::-1] if out else v])
throat(upper,c,L_)
fv,ff=pebble(22,SEED+4,False,.18)
for side in(1,-1):
    q=np.array([V(CX+side*(.288+p[0]*.152),CY-.222+p[1]*.145,Z0+.134+p[2]*.150) for p in fv]); f=ff if side>0 else [x[::-1] for x in ff]; b=bm_of(q,f); cut(b,V(0,0,Z0),V(0,0,-1)); b.verts.index_update(); b.verts.ensure_lookup_table(); emit(upper,b); floor_cap(upper,b); b.free()
# the crown: eight points, the front one tall with the gem on it
GOLD=[(716,728),(732,744),(748,760),(764,776)]; GEM=[(784,796),(800,812)]; CR=.158; CZ=Z0+.478; NC=16
def crown(i): t=i*2*np.pi/NC; return V(np.sin(t),-np.cos(t),0)
H=[.200 if i==0 else .152 if i in(2,14) else .128 if i%2==0 else .062 if i in(1,15) else .054 for i in range(NC)]; FR=[.050 if i%2==0 else .016 for i in range(NC)]
C0=V(CX,CY,CZ); ob=[C0+crown(i)*CR for i in range(NC)]; ot=[C0+crown(i)*(CR+FR[i])+V(0,0,H[i]) for i in range(NC)]; it=[C0+crown(i)*(CR+FR[i]-(.004 if i%2==0 else .015))+V(0,0,H[i]-(.004 if i%2==0 else 0)) for i in range(NC)]; ib=[C0+crown(i)*(CR-.018)+V(0,0,.030) for i in range(NC)]
def gold(col,top): return px(sum(GOLD[col])/2,GY[1]-8 if top else GY[0]+10)
for i in range(NC):
    j=(i+1)%NC; a=(i%2==0); col=(2 if a else 1) if i<NC/2 else (1 if a else 3); col=col if i not in(0,15) else (3 if i==15 else 2)
    below.add([ob[i],ob[j],ot[j],ot[i]],[[0,1,2,3]],[[gold(col,0),gold(col,0),gold(col,1),gold(col,1)]],face=-1.); below.add([ib[j],ib[i],it[i],it[j]],[[0,1,2,3]],[[gold(0,0),gold(0,0),gold(0,1),gold(0,1)]],face=-1.); below.add([ot[i],ot[j],it[j],it[i]],[[0,1,2,3]],[[gold(3,1)]*4],face=-1.)
g=C0+V(0,-(CR+.026),.090); X_=[g+V(0,-.004,.062),g+V(.040,.002,0),g+V(0,.012,-.062),g+V(-.040,.002,0),g+V(0,-.030,.004)]; lean=lambda p:p+V(0,-.10*(p[2]-g[2]),0); X_=[lean(p) for p in X_]
for n,(a,b) in enumerate(((0,3),(3,2),(2,1),(1,0))): m=GEM[0 if n in(0,3) else 1]; below.add([X_[a],X_[b],X_[4]],[[0,1,2]],[[px(sum(m)/2,GY[0]+14),px(sum(m)/2,GY[0]+30),px(sum(m)/2,GY[1]-10)]],face=-1.)
gb=below.make('Giant_Slime_Below',HINGE); gu=upper.make('Giant_Slime_Upper',HINGE)
for o in(gb,gu):      # one corner where facets meet (their UVs stay apart); then as triangles
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=2e-5); bm.to_mesh(o.data); bm.free()
ALL=[body]+wings+[gb,gu]
for o in ALL:
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm,faces=bm.faces[:],ngon_method='EAR_CLIP'); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges[:],dist=1e-5); bm.to_mesh(o.data); bm.free(); P=np.array([(o.matrix_basis@v.co)[:] for v in o.data.vertices]); P=P if len(P) else np.zeros((1,3)); print('## ',o.name,len(o.data.polygons),'tris',len(o.data.vertices),'v  lo',P.min(0).round(3),'hi',P.max(0).round(3))
nrm=[]; me=gb.data; fu=me.uv_layers['Face'].data      # the light runs smoothly over the face (or a facet's edge would cut through an eye), back to the flat facets at its border
for p in me.polygons:
    for l in p.loop_indices:
        n=np.array(p.normal); q=np.array(me.vertices[me.loops[l].vertex_index].co)+HINGE
        if fu[l].uv[0]>0: e=nz((q-V(CX,CY,Z0+.095))/V(.392,.350,.462)**2); d=min(hw-abs(q[0]-GWIN[0]),hh-abs(q[2]-GWIN[1])); n=nz(L(n,e,float(S(-.005,.05,d))))
        nrm.append(tuple(map(float,n)))
me.normals_split_custom_set(nrm)
# ----------------------------------------------------------------------------------------------------------------------- the picture
rgb=np.full((N,N,3),1.,np.float32); al=np.ones((N,N),np.float32); gl=np.zeros((N,N,3),np.float32)      # row 0 = the bottom
def box(x0,x1,y0,y1): return slice(int(y0),int(y1)),slice(int(x0),int(x1))
yy_,xx_=np.mgrid[0:N,0:N]; UX,UY=(xx_+.5),(yy_+.5)
# the flying one's back and sides: its shape again from the strip's place
b=box(0,512,0,256); th=(UX[b]-FL['x0'])/(FL['x1']-FL['x0'])*2*np.pi-np.pi; rj=(FL['y1']-UY[b])/(FL['y1']-FL['y0'])*(len(RING)+1); zz=np.interp(rj,range(len(RING)+2),[.112]+[r[0] for r in RING]+[-.094]); rr=np.interp(rj,range(len(RING)+2),[0]+[r[1] for r in RING]+[0]); kk=np.interp(rj,range(len(RING)+2),[0]+[r[2] for r in RING]+[0]); w=np.cos(5*th)*kk
P=np.stack([rr*(1+.05*w)*np.sin(th),-rr*(1+.05*w)*np.cos(th),zz-.011*w],-1).reshape(-1,3); g_,a_=fly_paint(P); rgb[b]=g_.reshape(256,512,3); al[b]=a_.reshape(256,512)
F_=np.load(JB+'faces.npz'); NAMES=('Calm','Attack','Alert','Hurt','Laugh','Dizzy','Special','Blink'); PINKL=C('FF12D4')
def faces(kind,g_,a_):
    """The 8 cells: this body behind each drawing."""
    for i,n in enumerate(NAMES):
        c_,A,gw,t=(F_[f'{kind}_{n}_{k}'][::-1] for k in 'cagt'); r,q=ROW[kind]+i//4,i%4; s_=(slice(N-(r+1)*192,N-r*192),slice(q*256,(q+1)*256)); B=g_; t=t*.62; B=L(B,PINKL,t); aa=a_*(1-t); rgb[s_]=B*(1-A[...,None])+c_*A[...,None]; al[s_]=aa*(1-A); gl[s_]=gw+PINKL*(t*.28*(1-A))[...,None]
cy_,cx_=np.mgrid[0:192,0:256]; wx=lambda W:W[0]+((cx_+.5)/256*2-1)*W[2]; wz=lambda W:W[1]+((cy_+.5)/192*2-1)*W[2]*.75
bm=bmesh.new(); bm.from_mesh(body.data); bv=BVHTree.FromBMesh(bm); x,z=wx(FWIN),wz(FWIN); Q=[]
for a,c in zip(x.ravel(),z.ravel()):
    h=bv.ray_cast(Vector((a,-3,c)),Vector((0,1,0))); Q.append(h[0][:] if h[0] else (a,-.01,c))
bm.free(); g_,a_=fly_paint(np.array(Q)); faces('fly',g_.reshape(192,256,3),a_.reshape(192,256))
# the giant: which facet is in front at this pixel
bvh=BVHTree.FromBMesh(head); fl=head.faces.layers.int['facet']; kl=head.faces.layers.float['k']; head.faces.ensure_lookup_table(); x,z=wx(GWIN),wz(GWIN); K=np.full((192,256),np.nan)
SUB=[(-.25,-.25),(.25,.25),(-.25,.25),(.25,-.25)]; acc=np.zeros((192,256)); cnt=np.zeros((192,256)); ps=GWIN[2]*2/256
for dx,dz in SUB:
    for i in range(192):
        for j in range(256):
            h=bvh.ray_cast(Vector((x[i,j]+dx*ps,-3,z[i,j]+dz*ps)),Vector((0,1,0)))
            if h[2] is not None: acc[i,j]+=head.faces[h[2]][kl]; cnt[i,j]+=1
K=np.where(cnt>0,acc/np.maximum(cnt,1),.5); dw=np.minimum(hw-np.abs(x-GWIN[0]),hh-np.abs(z-GWIN[1])); q=S(.0,.08,dw)*.88; K=K*(1-q)+.60*q; g_,a_=g_paint(K,(z-Z0)/.56); faces('giant',g_,a_)       # (behind the drawing the facets differ less)
b=box(GX[0]-6,GX[1]+6,GY[0]-6,GY[1]+6); g_,a_=g_paint((UX[b]-GX[0]-4)/(GX[1]-GX[0]-8),(UY[b]-GY[0]-4)/(GY[1]-GY[0]-8)); rgb[b]=g_; al[b]=a_
def column(xs,stops,glow=0.):
    b=box(xs[0]-2,xs[1]+2,GY[0]-8,GY[1]+8); t=np.clip((UY[b]-GY[0]-6)/(GY[1]-GY[0]-12),0,1); c_=ramp(t.ravel(),*[(k,C(h)) for k,h in stops]).reshape(t.shape+(3,)); rgb[b]=c_; al[b]=0; gl[b]=c_*glow
column(WHITE_COL,((0,'E9ECFF'),(.4,'FFFFFF'),(1,'FFFFFF')),.05); column(LILAC_COL,((0,'B9BFF2'),(.5,'D9DDFF'),(1,'EDEFFF')),.04)
for xs,st in zip(GOLD,(((0,'8A4A12'),(1,'C47A1E')),((0,'C9741A'),(1,'F2AE2A')),((0,'E08E1C'),(1,'FFC93A')),((0,'F0A524'),(1,'FFE26A')))): column(xs,st,.05)
column(GEM[0],((0,'D4149E'),(.5,'F02CC0'),(1,'FF8FE4')),.30); column(GEM[1],((0,'7E0A6E'),(.5,'B4128F'),(1,'E632BE')),.24)
column(MAW,((0,'2A0424'),(1,'6E0E50')),.05); column(TONGUE,((0,'5A0A3E'),(.45,'E0487E'),(1,'FF86B2')),.05); column(TOOTH_C,((0,'CFC8F4'),(1,'FFFFFF')),.12)
def keep(a4,path,data=False):
    im=bpy.data.images.new('t',N,N,alpha=a4.shape[2]==4); im.alpha_mode='CHANNEL_PACKED' if a4.shape[2]==4 else 'NONE'; f=np.ones((N,N,4),np.float32); f[...,:a4.shape[2]]=np.clip(a4,0,1); im.pixels.foreach_set(f.ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save(); bpy.data.images.remove(im); im=bpy.data.images.load(path); im.alpha_mode='CHANNEL_PACKED'; return im
# what's drawn glows as much as the painted body does (the shader's Paint Glow, 0.14; the glow picture is used x 1.15), or the white shine and the wings turn into dark holes in dark rooms
gl=np.maximum(gl,((np.clip(rgb,0,1)**2.2)*(1-np.clip(al,0,1))[...,None]*.14/1.15)**(1/2.2))
PAINT=keep(np.concatenate([rgb,al[...,None]],2),JB+'Slimes_Paint.png'); GLOW=keep(gl,JB+'Slimes_Glow.png')
def slime_material(name='New Slimes'):
    """Like the game's: the picture times the slime's own Paint colour where its alpha says so; "Face" (0-7) picks the drawing."""
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); A=lambda k,x,y:(lambda n:(setattr(n,'location',(x,y)),n)[1])(t.nodes.new(k)); K=t.links.new
    out=A('ShaderNodeOutputMaterial',1100,0); bs=A('ShaderNodeBsdfPrincipled',800,0); bs.inputs['Roughness'].default_value=.32; K(bs.outputs[0],out.inputs[0])
    u1=A('ShaderNodeUVMap',-900,200); u1.uv_map='UVMap'; u2=A('ShaderNodeUVMap',-900,0); u2.uv_map='Face'; fa=A('ShaderNodeAttribute',-1300,-200); fa.attribute_type='OBJECT'; fa.attribute_name='Face'; pc=A('ShaderNodeAttribute',100,-250); pc.attribute_type='OBJECT'; pc.attribute_name='Paint'
    def mt(op,x,y,a,b=None):
        n=A('ShaderNodeMath',x,y); n.operation=op; K(a,n.inputs[0])
        if b is not None: n.inputs[1].default_value=b
        return n.outputs[0]
    f=mt('ROUND',-1100,-200,fa.outputs['Fac']); col=mt('MODULO',-900,-150,f,4.); row=mt('MULTIPLY',-500,-300,mt('FLOOR',-700,-300,mt('DIVIDE',-900,-300,f,4.)),-1.)
    cb=A('ShaderNodeCombineXYZ',-300,-150); K(col,cb.inputs[0]); K(row,cb.inputs[1]); mx=A('ShaderNodeVectorMath',-600,0); mx.operation='MAXIMUM'; K(u2.outputs[0],mx.inputs[0]); mu=A('ShaderNodeVectorMath',-150,0); mu.operation='MULTIPLY'; K(mx.outputs[0],mu.inputs[0]); K(cb.outputs[0],mu.inputs[1]); ad=A('ShaderNodeVectorMath',0,150); ad.operation='ADD'; K(u1.outputs[0],ad.inputs[0]); K(mu.outputs[0],ad.inputs[1])
    ti=A('ShaderNodeTexImage',200,200); ti.image=PAINT; K(ad.outputs[0],ti.inputs[0]); tg=A('ShaderNodeTexImage',200,-450); tg.image=GLOW; K(ad.outputs[0],tg.inputs[0])
    def mix(kind,x,y,fac,a,b):
        n=A('ShaderNodeMix',x,y); n.data_type='RGBA'; n.blend_type=kind; S_=[s for s in n.inputs if s.enabled]
        for s,v in zip(S_,(fac,a,b)): (K(v,s) if hasattr(v,'is_output') else setattr(s,'default_value',v))
        return next(s for s in n.outputs if s.enabled)
    tint=mix('MIX',450,-100,ti.outputs['Alpha'],(1,1,1,1),pc.outputs['Color']); base=mix('MULTIPLY',620,100,1.,ti.outputs['Color'],tint); K(base,bs.inputs['Base Color']); ro=A('ShaderNodeMath',620,-300); ro.operation='MULTIPLY_ADD'; K(ti.outputs['Alpha'],ro.inputs[0]); ro.inputs[1].default_value=-.45; ro.inputs[2].default_value=.77; K(ro.outputs[0],bs.inputs['Roughness']); K(tg.outputs[0],bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value=1.6; t.nodes.active=ti; return m
MAT=slime_material()
CARD=dict(fly=(0.,.72,1.,1),giant=(.003,.36,1.,1))       # (linear)
root=bpy.data.objects.new('Flying_Slime',None); bpy.context.scene.collection.objects.link(root)
for o in ALL:
    o.data.materials.append(MAT); o['Face']=0; o.id_properties_ui('Face').update(min=0,max=7,description='0 Calm, 1 Attack, 2 Alert, 3 Hurt, 4 Laugh, 5 Dizzy, 6 Special, 7 Blink'); o['Paint']=CARD['giant' if 'Giant' in o.name else 'fly']; o.id_properties_ui('Paint').update(subtype='COLOR',min=0,max=1)
    if 'Giant' not in o.name: m_=o.matrix_world.copy(); o.parent=root
bpy.ops.wm.save_as_mainfile(filepath=JB+'Slimes.blend'); print('## saved')

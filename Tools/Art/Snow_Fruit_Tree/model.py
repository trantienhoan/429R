import os, sys, math, random
# Snow Fruit Tree, second model: a twisted trunk on fat roots, a high crown with stepped cloud pads, thick snow caps.
# Same bones, growth, reach, 16 fruit spots and 170 separate leaves as the first one.
# blender -b --factory-startup ref.blend --python model.py   (ref.blend = a copy of plan/art/Pumpkin-Tree/Snow-Fruit/Growth-Reference.blend)
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from lib import *
import bmesh, numpy as np
from mathutils import Vector as V, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
R=random.Random(4290); P=dict(SLOTS); up=V((0,0,1)); E=os.environ.get
CORE=(V((0,-.24,2.98)),V((.80,.78,.90)))
s=bpy.context.scene; s.frame_set(420)
old=bpy.data.objects['Pumpkin_Tree']; arm=bpy.data.objects['Pumpkin_Tree_Armature']; proxy=bpy.data.objects['Stone_Pumpkin']
def polar(deg,r,z=0): a=math.radians(deg); return V((r*math.cos(a),r*math.sin(a),z))
def smooth(a,b,x): t=max(0,min(1,(x-a)/(b-a))); return t*t*(3-2*t)

# ---------- the wood: thick strands from the toes, twisting up into the arms; joined, smoothed, cut down to big planes
def catmull(pts,step):
    out=[]; n=len(pts); m=len(pts[0])
    for i in range(n-1):
        a,b,c,d=pts[max(0,i-1)],pts[i],pts[i+1],pts[min(n-1,i+2)]
        L=(V(c[:3])-V(b[:3])).length; k=max(1,int(L/step))
        for j in range(k):
            t=j/k; out.append(tuple(.5*((2*b[q])+(-a[q]+c[q])*t+(2*a[q]-5*b[q]+4*c[q]-d[q])*t*t+(-a[q]+3*b[q]-3*c[q]+d[q])*t**3) for q in range(m)))
    out.append(tuple(pts[-1])); return out
def tube(bm,pts,sides=10,tall=1.0,turn=0):
    rings=[]; n=len(pts); side=None
    for i,p in enumerate(pts):
        d=(V(pts[min(n-1,i+1)][:3])-V(pts[max(0,i-1)][:3])).normalized()
        if side is None: side=d.cross(up) if abs(d.z)<.95 else d.cross(V((0,1,0)))
        side=(side-d*side.dot(d)).normalized(); o=side.cross(d).normalized()
        rings.append([bm.verts.new(V(p[:3])+side*p[3]*math.cos(a)+o*p[3]*tall*math.sin(a)) for a in (2*math.pi*(k+turn)/sides for k in range(sides))])
    fs=[bm.faces.new((a[k],a[(k+1)%sides],b[(k+1)%sides],b[k])) for a,b in zip(rings,rings[1:]) for k in range(sides)]
    fs.append(bm.faces.new(rings[0][::-1])); fs.append(bm.faces.new(rings[-1])); return fs
wood=bmesh.new()
def T(pts,step=.10,**k): return tube(wood,catmull(pts,step),**k)
T([(0,.06,-.27,.62),(0,.06,.4,.50),(0,.07,1.1,.36),(0,-.02,1.66,.38),(0,-.24,2.08,.42)],sides=14)
# each toe: direction, reach, thickness, the twist it makes going up, where it ends in the fork
TOES=[(-112,1.88,.45,30,(-.26,-.42,2.12)),(-66,1.92,.47,38,(.25,-.44,2.12)),(-163,2.26,.41,36,(-.44,.02,2.05)),(-14,2.24,.42,30,(.46,.06,2.05)),(38,2.12,.39,34,(.36,.26,2.0)),(92,1.90,.40,28,(-.02,.36,2.0)),(141,2.16,.39,30,(-.34,.26,2.0))]
STR=[]
for deg,reach,r,tw,end in TOES:
    q=lambda f,turn=0:polar(deg+turn,f)
    a=[(*q(reach*1.04,-4).xy,-.24,r*.26),(*q(reach*.92,-3).xy,-.14,r*.74),(*q(reach*.74,-2).xy,-.02,r*1.04),(*q(reach*.54).xy,.20,r*1.0),(*q(reach*.36,3).xy,.50,r*.88),(*q(.47,tw*.30).xy,.92,r*.76),(*q(.32,tw*.66).xy,1.34,r*.67),(*q(.31,tw).xy,1.70,r*.68),(*end,r*.72)]
    T(a,sides=6,tall=1.12,turn=.5); STR.append(a)
# the fork: left arm swings out and up, right arm bends back over the ball into the crown, back arm holds the rear
LA=[(-.14,-.10,1.70,.42),(-.64,-.06,2.02,.38),(-1.08,.08,2.45,.31),(-1.26,.10,2.95,.265),(-1.28,.06,3.45,.23),(-1.42,-.10,3.95,.18),(-1.62,-.25,4.4,.11)]
RA=[(.14,-.10,1.70,.44),(.66,-.04,2.02,.41),(1.10,.14,2.45,.34),(1.27,.22,2.95,.29),(1.20,.36,3.5,.26),(.92,.44,4.0,.21),(.50,.36,4.45,.13)]
BA=[(0,.24,1.65,.38),(-.10,.72,2.12,.31),(-.22,1.02,2.65,.26),(-.20,1.22,3.2,.22),(-.05,1.55,3.7,.18),(.05,1.9,4.1,.11)]
for a in (LA,RA,BA): T(a,sides=7)
T([(.02,-.44,1.70,.24),(.0,-.60,2.02,.20)])   # wood behind the sap's start
# limbs into the pads
HUB={'FL':(-1.52,-1.80,4.12),'FR':(1.42,-1.92,4.34),'LL':(-2.0,.42,3.50),'BL':(-1.22,1.84,3.92),'B':(.15,1.84,3.86),'BR':(1.5,1.28,4.02),'R':(1.95,-.40,4.04),'LF':(-1.20,-2.70,3.40)}
T([(-1.27,.05,3.05,.20),(-1.42,-.65,3.55,.17),(-1.5,-1.35,3.95,.14),(*HUB['FL'],.10)])
T([(1.24,.2,3.15,.21),(1.46,-.45,3.75,.17),(1.46,-1.25,4.15,.14),(*HUB['FR'],.10)])
T([(1.2,.18,2.75,.20),(1.62,.0,3.35,.17),(1.86,-.25,3.8,.13),(*HUB['R'],.10)])
T([(1.22,.26,3.05,.18),(1.38,.75,3.65,.15),(*HUB['BR'],.10)])
T([(-1.22,.10,2.85,.19),(-1.62,.28,3.2,.16),(*HUB['LL'],.10)])
T([(-.2,1.18,3.1,.17),(-.72,1.6,3.6,.14),(*HUB['BL'],.10)])
T([(-1.36,-.45,3.38,.15),(-1.38,-1.35,3.52,.13),(-1.32,-2.15,3.56,.12),(*HUB['LF'],.09)])
FROM={1:(-1.55,-.12,4.22),2:(-1.35,.55,4.12),16:(-1.85,-1.5,4.08),15:HUB['FL'],14:HUB['LF'],13:HUB['LF'],12:HUB['FR'],11:HUB['FR'],10:HUB['FR'],8:HUB['R'],9:HUB['R'],7:HUB['BR'],6:HUB['BR'],3:HUB['B'],4:HUB['B'],5:HUB['B']}
END={}
for i,p in P.items():
    j=V(FROM[i]); flat=V((p.x-j.x,p.y-j.y,0)).normalized(); e=p-flat*.13+up*.19; END[i]=(e,flat)
    m=j.lerp(e,.55)-up*(.02+.05*(e-j).length); T([(*j,.10),(*m,.085),(*e,.065)],sides=8)
def finish(name,bm,voxel,sm,cut=-.277):
    me=bpy.data.meshes.new(name); bmesh.ops.recalc_face_normals(bm,faces=bm.faces); bm.to_mesh(me); w=bpy.data.objects.new(name,me); s.collection.objects.link(w)
    for o in bpy.context.selected_objects: o.select_set(False)
    bpy.context.view_layer.objects.active=w; w.select_set(True)
    m=w.modifiers.new('r','REMESH'); m.mode='VOXEL'; m.voxel_size=voxel; m.adaptivity=0
    m=w.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=sm
    bpy.ops.object.convert(target='MESH'); b=bmesh.new(); b.from_mesh(w.data)
    bmesh.ops.bisect_plane(b,geom=b.verts[:]+b.edges[:]+b.faces[:],plane_co=(0,0,cut),plane_no=(0,0,-1),clear_outer=True); b.to_mesh(w.data); b.free(); return w
w=finish('wood',wood,.034,5)
# the sap's paths, laid in a shallow bed pressed into the wood
VAL=lambda deg,tw,top=1.75:[(*polar(deg+tw,.50).xy,top),(*polar(deg+tw*.75,.52).xy,1.35),(*polar(deg+tw*.45,.62).xy,.92),(*polar(deg+tw*.18,.82).xy,.55),(*polar(deg,1.12).xy,.22),(*polar(deg,1.45).xy,-.02)]
SAP=[([(.02,-.76,2.16),(.07,-.70,1.88),(.05,-.60,1.52),(-.08,-.64,1.20),(-.28,-.74,.90),(-.47,-.90,.62),(-.70,-1.16,.42),(-.90,-1.46,.24)],.085,.075),
     ([(.30,-.48,1.46),(.33,-.57,1.14),(.42,-.70,.84),(.62,-.94,.58),(.88,-1.22,.40),(1.10,-1.50,.24)],.045,.07),
     (VAL(116,30,1.40)[0:1]+VAL(116,30)[2:4],.045,.055),(VAL(65,30,1.40)[0:1]+VAL(65,30)[2:4],.045,.055)]
CREASE=[VAL(-89,36),VAL(168,32),VAL(12,32),VAL(-139,46,1.3),VAL(-40,36),VAL(116,30),VAL(65,30)]
def bvh(me): b=bmesh.new(); b.from_mesh(me); t=BVHTree.FromBMesh(b); b.free(); return t
fine=bvh(w.data); LINES=[]
for pts,w0,w1 in SAP:
    path=[V(p[:3]) for p in catmull([(*p,0) for p in pts],.05)]
    for _ in range(12):
        path=[fine.find_nearest(p)[0] for p in path]; path=[path[0]]+[(path[i-1]+path[i]*2+path[i+1])/4 for i in range(1,len(path)-1)]+[path[-1]]
    path=[fine.find_nearest(p) for p in path]; LINES.append(([p[0] for p in path],[p[1] for p in path],w0,w1))
CR=[]
for pts in CREASE:
    path=[V(p[:3]) for p in catmull([(*p,0) for p in pts],.05)]
    for _ in range(12):
        path=[fine.find_nearest(p)[0] for p in path]; path=[path[0]]+[(path[i-1]+path[i]*2+path[i+1])/4 for i in range(1,len(path)-1)]+[path[-1]]
    CR+= [(p,smooth(0,.25,i/(len(path)-1))) for i,p in enumerate(path)]
from mathutils import kdtree
kd=kdtree.KDTree(sum(len(l[0]) for l in LINES)); wid=[]; k=0
for path,nn,w0,w1 in LINES:
    for i,p in enumerate(path): t=i/(len(path)-1); kd.insert(p,k); wid.append((w0+(w1-w0)*t)*smooth(-.02,.10,t)*smooth(1.02,.88,t)); k+=1
kd.balance(); me=w.data; nor=[v.normal.copy() for v in me.vertices]; kc=kdtree.KDTree(len(CR)); [kc.insert(p,i) for i,(p,_) in enumerate(CR)]; kc.balance()
for v in me.vertices:
    q,i,d=kc.find(v.co); h=.20
    if d<h: v.co-=nor[v.index]*.095*CR[i][1]*(1-smooth(0,h,d))
for v in me.vertices:
    q,i,d=kd.find(v.co); h=wid[i]*1.5+.01
    if d<h: v.co-=nor[v.index]*.045*(1-smooth(h*.55,h,d))
WOOD=int(E('WOOD','1620')); tris=sum(len(p.vertices)-2 for p in me.polygons)
m=w.modifiers.new('d','DECIMATE'); m.ratio=WOOD/tris; m.use_collapse_triangulate=True
bpy.context.view_layer.objects.active=w; bpy.ops.object.convert(target='MESH'); me=w.data; print('WOOD from',tris,'to',len(me.polygons))

# ---------- the crown: big cloud pads (each one leaf: green body and its own thick snow cap in one piece)
#  name, foot of the pad, half width along/across, height, outward direction (deg), tilt, segments, snow line, drips, turn of the bumps
PADS=[('crown',(.02,.10,4.18),(1.28,1.16),1.15,None,0,16,.86,.12),
 ('FL',(-1.52,-1.88,3.92),(1.02,1.02),.82,-130,14,14,.86,.13),('FR',(1.44,-1.98,4.14),(1.08,.96),.74,-55,12,14,.86,.12),
 ('L',(-1.36,.0,4.10),(.72,.72),.66,184,12,11,.86,.10),('Rh',(1.32,.10,4.06),(.82,.78),.72,5,12,11,.86,.10),
 ('LL',(-2.08,.40,3.28),(.70,.54),.84,168,18,11,.84,.11),('BL',(-1.24,1.84,3.72),(.94,.80),.86,122,14,12,.86,.12),
 ('B',(.18,1.82,3.64),(1.06,.82),.90,86,13,13,.86,.12),('BR',(1.55,1.24,3.82),(1.0,.90),.84,40,14,13,.86,.12),
 ('R',(1.98,-.42,3.84),(.88,.80),.82,-10,16,12,.86,.11),('LF',(-1.20,-2.72,3.16),(.62,.62),.74,-114,12,10,.84,.10),('RF',(2.24,-1.72,3.28),(.54,.50),.78,-37,17,9,.84,.09)]
SLOTR=.30
def pad(bm,uvl,name,c,rr,h,deg,tilt,n,line,drip):
    c=V(c); rx,ry=rr; a0=math.radians(deg or 20); f=[R.uniform(0,6.28) for _ in range(5)]; big=name=='crown'
    wob=lambda a:1+.075*math.sin(2*a+f[0])+.065*math.sin(3*a+f[1])+.045*math.sin(5*a+f[2])
    s_=lambda a:min(1.0,line+(.05*math.cos(a) if deg is not None else .02)+drip*(.55*math.sin(3*a+f[3])+.45*math.sin(2*a+f[4]))+.02*math.sin(7*a+f[0]))   # how far the snow reaches down
    dome=lambda g:.13+.87*max(0,1-(min(g,1.05)/1.06)**2.5)**.58
    q=Quaternion(up.cross(polar(deg or 0,1)).normalized(),math.radians(tilt)) if tilt else Quaternion()
    def pt(fr,t,k,m,half=0,jr=.03,jz=.02):
        a=2*math.pi*(k+half)/m; g=fr*(wob(a) if fr>.3 else 1)*(1+R.uniform(-jr,jr)); x=rx*g*math.cos(a); y=ry*g*math.sin(a)
        v=V((x*math.cos(a0)-y*math.sin(a0),x*math.sin(a0)+y*math.cos(a0),h*t+R.uniform(-jz,jz))); return c+q@v,a
    m=max(5,n//2); dip=[R.uniform(-.045,.045) for _ in range(n)]; rows=[]   # (points, snow shade or None)
    A=lambda k,h_:2*math.pi*(k+h_)/n
    rows.append([pt(.36,dome(.36),k,m)[0] for k in range(m)])
    rows.append([pt(.70*s_(A(k,.25)),dome(.70*s_(A(k,.25)))+.02,k,n,.25)[0] for k in range(n)])
    rows.append([pt(.93*s_(A(k,.75)),dome(.93*s_(A(k,.75)))+.055/h,k,n,.75,.02,.01)[0] for k in range(n)])
    rows.append([pt(1.02*s_(A(k,.25))+dip[k],dome(1.0*s_(A(k,.25))+dip[k])-.045/h,k,n,.25,.01,.01)[0] for k in range(n)])
    rows.append([pt(.91*s_(A(k,.25))+dip[k],dome(.93*s_(A(k,.25))+dip[k])-.10/h,k,n,.25,.0,.0)[0] for k in range(n)])
    rows.append([pt(1.06+(.04 if k%2 else -.03),.13+(.05 if k%2 else -.05),k,n,.75)[0] for k in range(n)])
    rows.append([pt(.84+(.04 if k%2 else -.06),-.20+(.12 if k%2 else -.10)+R.uniform(-.04,.04),k,n,.25)[0] for k in range(n)])
    rows.append([pt(.44,-.18+R.uniform(-.05,.05),k,m)[0] for k in range(m)])
    for row in rows:
        for v in row:   # open pockets: nothing of the pad inside a fruit
            for b_ in P.values():
                o_=b_-up*.225; d_=v-o_
                if d_.length<SLOTR+.05: v+=(d_.normalized()*.4+up*.6).normalized()*(SLOTR+.07-d_.length)
    top=bm.verts.new(c+q@V((rx*.06*R.uniform(-1,1),ry*.06*R.uniform(-1,1),h*1.0))); bud=bm.verts.new(c+q@V((0,0,-h*.12)))
    if big: top.co.z=5.328
    r=[[bm.verts.new(p) for p in row] for row in rows]; out=[]
    def F(vv,kind): fc=bm.faces.new(vv); fc.material_index=1; out.append((fc,kind)); return fc
    for k in range(m): F((top,r[0][k],r[0][(k+1)%m]),'snow')
    def strip(A,B,kind,ha=0,hb=0):
        """joins two rings of any size, going round once by angle"""
        na,nb=len(A),len(B); i=j=0; fa=lambda i:(i+ha)/na; fb=lambda j:(j+hb)/nb
        while i<na or j<nb:
            if j>=nb or (i<na and fa(i+1)<=fb(j+1)): F((A[i%na],B[j%nb],A[(i+1)%na]),kind); i+=1
            else: F((A[i%na],B[j%nb],B[(j+1)%nb]),kind); j+=1
    strip(r[0],r[1],'snow',0,.25); strip(r[1],r[2],'snow',.25,.75); strip(r[2],r[3],'snow',.75,.25); strip(r[3],r[4],'lip',.25,.25); strip(r[4],r[5],'green',.25,.75); strip(r[5],r[6],'green',.75,.25); strip(r[6],r[7],'under',.25,0)
    for k in range(m): F((bud,r[7][(k+1)%m],r[7][k]),'under')
    PEGS.append(bud.co.copy()); lipset=set(r[3]); return out,lipset
leaf=bmesh.new(); uvl=leaf.loops.layers.uv.new('UVMap'); PEGS=[]; KIND={}; LIP=set(); PADV=[]
for a in PADS:
    out,l=pad(leaf,uvl,*a); LIP|=l; PADV.append(list({v for f,_ in out for v in f.verts}))
    for f,k in out: KIND[f]=(k,0)
# ---------- leaf tufts: chunky pointed clumps hanging round the pads' feet, and a few on the branches that hold fruit
def clear(p,r=.0):   # room for the fruit: how far a point is from the nearest ball
    return min((p-(b-up*.225)).length for b in P.values())-SLOTR-r
def tuft(c,out,tilt,sz,drop,shade,round_=True):
    """a rounded lump of leaves: five-sided, two rings when it can be seen, one when it only fills"""
    n=5; yaw=R.random()*6.28; q=Quaternion(up.cross(out).normalized(),math.radians(tilt)); w_=[R.uniform(.90,1.10) for _ in range(n)]
    ring=lambda g,z,h_,jz:[V((sz*g*w_[k]*math.cos(yaw+2*math.pi*(k+h_)/n),sz*g*w_[k]*math.sin(yaw+2*math.pi*(k+h_)/n),z*sz+R.uniform(-jz,jz)*sz)) for k in range(n)]
    if round_: pts=[V((0,0,sz*.55))]+ring(.92,.14,0,.05)+ring(.78,-.34,.5,.06)+[V((0,0,-drop))]
    else: pts=[V((0,0,sz*.42))]+ring(1,-.06,0,.08)+[V((sz*.10*R.uniform(-1,1),sz*.10*R.uniform(-1,1),-drop))]
    mean=sum(pts,V((0,0,0)))/len(pts); vs=[leaf.verts.new(c+q@(p-mean)) for p in pts]; A=vs[1:1+n]; B=vs[-1-n:-1]; tr=[]
    for k in range(n):
        j=(k+1)%n; tr+=[(vs[0],A[k],A[j]),(vs[-1],B[j],B[k])]
        if round_: tr+=[(A[k],B[k],A[j]),(A[j],B[k],B[j])]
    for vv in tr: f=leaf.faces.new(vv); f.material_index=1; KIND[f]=('tuft',shade)
MAPLES=[('LL',188,.95,.16,.54),('LF',-158,.98,.12,.40),('FL',-178,1.0,.16,.44),('crown',196,1.02,.60,.52),('FR',-92,1.0,.12,.40),('RF',-8,1.0,.15,.46),('R',28,1.0,.18,.52),('BR',12,1.0,.12,.42),('BR',88,1.0,.14,.42),('B',118,1.0,.10,.44),('B',52,1.02,.16,.48),('BL',165,1.0,.18,.50),('BL',85,1.0,.10,.38),('FR',-8,1.02,.16,.40)]
NT=170-len(PADS)-len(MAPLES); bypad={a[0]:a for a in PADS}; spots=[]
padtree=BVHTree.FromBMesh(leaf)
SHARE={'crown':16,'FL':15,'FR':15,'L':7,'Rh':7,'LL':10,'BL':12,'B':14,'BR':13,'R':12,'LF':10,'RF':8}
fr=[]   # over each fruit's branch end
for i,(e,flat) in END.items():
    fr.append((e+up*.02-flat*.24,flat,14,.27,.19,True))
left=NT-len(fr); tot=sum(SHARE.values()); take={k:round(v*left/tot) for k,v in SHARE.items()}; take['crown']+=left-sum(take.values())
# ---------- maple leaves: few, big, flat, five broad points
MV=[]
def maple(name,deg,g,t,sz):
    _,c,(rx,ry),h,pdeg,tilt,n,line,drip=bypad[name]; c=V(c); a0=math.radians(pdeg or 20); a=math.radians(deg)-a0
    k=1/math.hypot(math.cos(a)/rx,math.sin(a)/ry); o=polar(deg,1); mid=c+o*k*g+up*h*t+o*.06
    q0=Quaternion(up.cross(polar(pdeg or 0,1)).normalized(),math.radians(tilt)) if tilt else Quaternion(); mid=c+q0@(mid-c)
    # the leaf's own plane: x = along its middle point (pointing down and out), y = across, z = its face (out and up)
    face=(o*.80+up*.55+(V((0,-.62,0)) if o.y<.45 else V((0,0,0)))).normalized(); down=(-up-face*(-up).dot(face)).normalized(); down=Quaternion(face,R.uniform(-.7,.7))@down; side=face.cross(down)
    TIPS=[(0,1.0),(62,.92),(128,.66),(232,.66),(298,.92)]; pts=[]
    for i,(ang,L) in enumerate(TIPS):
        nx=TIPS[(i+1)%5]; na=nx[0]+(360 if nx[0]<=ang else 0); va=(ang+na)/2; vl=.50 if i!=2 else .20
        for da,l in ((-20,L*.70),(0,L),(20,L*.70)): pts.append((ang+da,l,-.10*l if da==0 else -.02))
        pts.append((va,vl,.02))
    sz*=1.12; vs=[leaf.verts.new(mid+face*sz*.16)]
    for ang,l,z in pts: a_=math.radians(ang); vs.append(leaf.verts.new(mid+(down*math.cos(a_)+side*math.sin(a_))*l*sz+face*z*sz*1.6))
    for i in range(len(pts)):
        f=leaf.faces.new((vs[0],vs[1+i],vs[1+(i+1)%len(pts)])); f.material_index=1; KIND[f]=('maple',.0 if i%2 else .05)
    return tuple(np.mean([v.co for v in vs],0))
def clear_maple(a):   # beside the fruit, never over it
    name,deg,g,tt,sz=a; _,c,(rx,ry),h,*_r=bypad[name]; best=None
    for up_ in (0,.18,.36):
        for da in (0,8,-8,16,-16,24,-24,32,-32,40,-40):
            o=polar(deg+da,1); a0=math.radians(_r[0] or 20); a_=math.radians(deg+da)-a0; k=1/math.hypot(math.cos(a_)/rx,math.sin(a_)/ry); p=V(c)+o*(k*g+.06)+up*h*(tt+up_)
            room=min((p-(b-up*.225)).length for b in P.values())
            if room>.66: return (name,deg+da,g,tt+up_,sz)
            if best is None or room>best[0]: best=(room,(name,deg+da,g,tt+up_,sz))
    return best[1]
for a in MAPLES: MV.append(maple(*clear_maple(a)))
def order(mid):
    mid=np.array(mid); crown=mid.mean(0); nxt=int(((mid-crown)**2).sum(1).argmin()); gap=np.full(len(mid),1e9); taken=np.zeros(len(mid),bool); od=[]
    for _ in range(len(mid)): od.append(nxt); taken[nxt]=True; gap=np.minimum(gap,((mid-mid[nxt])**2).sum(1)); nxt=int(np.where(taken,-1,gap).argmax())
    return od
mapm=MV
pm=[tuple(np.mean([v.co for v in q],0)) for q in PADV]; best_=None
for seed in range(80):
    R.seed(seed); spots=[]
    for name,k in take.items():
        _,c,(rx,ry),h,deg,tilt,n,line,drip=bypad[name]; c=V(c); a0=math.radians(deg or 20); q=Quaternion(up.cross(polar(deg or 0,1)).normalized(),math.radians(tilt)) if tilt else Quaternion()
        outer=round(k*.70)
        for j in range(k):
            rim=j<outer; m=outer if rim else k-outer; best=None
            for _ in range(14):
                a=2*math.pi*(j+R.uniform(.05,.95))/m; g=R.uniform(.84,1.0) if rim else R.uniform(.30,.62); x,y=rx*g*math.cos(a),ry*g*math.sin(a)
                p=c+q@V((x*math.cos(a0)-y*math.sin(a0),x*math.sin(a0)+y*math.cos(a0),h*(-.06 if rim else -.24))); sz=R.uniform(.33,.43) if rim else R.uniform(.34,.44)
                room=min(clear(p,sz*.75),0)
                if best is None or room>best[0]: best=(room,p,sz,V(((p-c).x,(p-c).y,0)).normalized())
            room,p,sz,o=best
            if room<-.02: sz=max(.20,sz+room*.9); p=p+up*.05
            spots.append((p,o,(12 if rim else 4)+R.uniform(-5,5),sz,sz*R.uniform(.62,.80) if rim else sz*.55,rim and j%3!=2))
    o=order(pm+mapm+[tuple(x[0]) for x in spots+fr]); worst=max(o.index(k) for k in range(len(pm)))
    if best_ is None or worst<best_[0]: best_=(worst,seed,spots)
print('TUFTS throw',best_[1],'last pad comes at',best_[0]); spots=best_[2]; R.seed(7)
for p,o,t,sz,d,r2 in spots+fr: tuft(p,o,t,sz,d,R.uniform(-.05,.05),r2)
leaf.normal_update()
for f in leaf.faces:   # maples show their faces outward
    if KIND[f][0]=='maple' and f.normal.z<-.05: f.normal_flip()
# where each kept leaf comes in SeedTreeLeaves' order (farthest first): the pads must be there from 4 pieces on
def islands(bm):
    seen=set(); isl=[]
    for f in bm.faces:
        if f in seen: continue
        st=[f]; seen.add(f); n=set()
        while st:
            x=st.pop(); n|=set(x.verts)
            for v in x.verts:
                for y in v.link_faces:
                    if y not in seen: seen.add(y); st.append(y)
        isl.append(n)
    return isl
isl=islands(leaf); mid=np.array([np.mean([v.co for v in q],0) for q in isl]); crown=mid.mean(0); nxt=int(((mid-crown)**2).sum(1).argmin()); gap=np.full(len(mid),1e9); taken=np.zeros(len(mid),bool); od=[]
for _ in range(len(mid)): od.append(nxt); taken[nxt]=True; gap=np.minimum(gap,((mid-mid[nxt])**2).sum(1)); nxt=int(np.where(taken,-1,gap).argmax())
print('LEAVES',len(isl),'pads come at',sorted(od.index(k) for k in range(len(isl)) if len(isl[k])>30)); assert len(isl)==170,len(isl)

# ---------- light baked into the colours: how much sky each corner sees (no shadows are drawn in the game)
allb=bmesh.new(); allb.from_mesh(me); lm=bpy.data.meshes.new('tmp'); leaf.to_mesh(lm); allb.from_mesh(lm); allb.normal_update(); occ=BVHTree.FromBMesh(allb)
DIR=[]; g=(1+5**.5)/2
for i in range(48): z=1-2*(i+.5)/48; r=math.sqrt(1-z*z); DIR.append(V((r*math.cos(2*math.pi*i/g),r*math.sin(2*math.pi*i/g),z)))
def sky(p,n,reach=1.5):
    o=p+n*.03; hit=tot_=0
    for d in DIR:
        c=d.dot(n)
        if c<=.05: continue
        w_=c*(.55+.45*max(0,d.z)); tot_+=w_; q=occ.ray_cast(o,d,reach)
        if q[0] is not None: hit+=w_*(1-.6*q[3]/reach)
    return 1-hit/max(tot_,1e-6)

# ---------- join: wood + sap + stems (first material), leaves (second)
ROW={'bark':.125,'leaf':.375,'snow':.625,'sap':.875}
tree=bmesh.new(); uvt=tree.loops.layers.uv.new('UVMap')
def uv(f,row,shade):
    for l,q in zip(f.loops,shade if isinstance(shade,(list,tuple)) else [shade]*len(f.loops)): l[uvt].uv=(max(.02,min(.98,q))*.98+.01,ROW[row])
def crease(p): q,i,d=kc.find(p); return CR[i][1]*(1-smooth(.03,.24,d))
wb=bmesh.new(); wb.from_mesh(me); wb.normal_update(); woodtree=BVHTree.FromBMesh(wb); ao={v:sky(v.co,v.normal) for v in wb.verts}; vm={v:tree.verts.new(v.co) for v in wb.verts}
seen_=set()
for f in wb.faces:
    key=frozenset(v.index for v in f.verts)
    if key in seen_: continue
    seen_.add(key); g=tree.faces.new([vm[v] for v in f.verts]); g.material_index=0; j=R.uniform(-.045,.045); nz=f.normal.z; front=max(0,-f.normal.y)*.06
    uv(g,'bark',[.06+.56*ao[v]**1.4+.27*nz+front*1.6+.10*smooth(.2,3.2,v.co.z)-.18*smooth(.05,-.25,v.co.z)-.40*crease(v.co)+j*1.4 for v in f.verts])
nwood=len(tree.faces)
def near(p): q,nn,_,_=woodtree.find_nearest(p); return q,nn
for path,nn,w0,w1 in LINES:
    if w0>.08: path=[V((-.01,-.76,2.24)),V((.0,-.74,2.18))]+path; nn=[V((0,-.8,.6)).normalized()]*2+nn
    idx=list(range(0,len(path),3)); idx[-1]=len(path)-1; prev=None
    for q_,i in enumerate(idx):
        t=i/(len(path)-1); p,n=path[i],nn[i]; d=(path[min(len(path)-1,i+3)]-path[max(0,i-3)]).normalized(); side=d.cross(n).normalized(); wd=(w0+(w1-w0)*t)*(max(.12,smooth(-.05,.16,t))*max(.25,smooth(1.06,.86,t)) if w0<.08 else max(.25,smooth(1.06,.86,t))*(1+1.1*smooth(.16,.0,t)))*(1+.10*math.sin(9*t+w0*40))
        hit=near(p); lift=max(0,(hit[0]-p).dot(n))+.012
        row=[tree.verts.new(p+side*wd*k+n*(lift+l)) for k,l in ((-1,-.03),(-.45,.012),(.45,.012),(1,-.03))]
        if prev:
            for k in (0,1,2):
                for tri in ((prev[k],prev[k+1],row[k+1]),(prev[k],row[k+1],row[k])):
                    f=tree.faces.new(tri); f.normal_update()
                    if f.normal.dot(n)<0: f.normal_flip()
                    uv(f,'sap',.10 if k==1 else .02); f.material_index=0
        prev=row
nsap=len(tree.faces)-nwood
# the sap gathers under the ball: a small bowl of light in the fork
def bowl():
    c,r=CORE; n=12; rows=[]
    for ang,g in ((58,1.035),(78,1.03)): rows.append([c+V((r.x*g*math.sin(math.radians(180-ang))*0,0,0)) for _ in ()])
    A=[]; 
    for ang in (138,154,170):
        a=math.radians(ang); ring=[]
        for k in range(n):
            b=2*math.pi*(k+(.5 if ang==154 else 0))/n; g=1.05; z=ang-(7*math.sin(3*b+1) if ang==138 else 0); z=math.radians(z)
            ring.append(tree.verts.new(c+V((r.x*g*math.sin(z)*math.cos(b),r.y*g*math.sin(z)*math.sin(b),r.z*g*math.cos(z)))))
        A.append(ring)
    for x,(a,b) in enumerate(zip(A,A[1:])):
        for k in range(n):
            tr=((a[k],b[k],a[(k+1)%n]),(a[(k+1)%n],b[k],b[(k+1)%n])) if x==0 else ((a[k],b[k],b[(k+1)%n]),(a[k],b[(k+1)%n],a[(k+1)%n]))
            for t in tr:
                f=tree.faces.new(t); f.normal_update()
                if f.normal.dot(f.calc_center_median()-c)<0: f.normal_flip()
                uv(f,'sap',[.17 if v in A[0] else .10 for v in f.verts]); f.material_index=0
bowl(); nbowl=len(tree.faces)-nwood-nsap
for i,p in P.items():
    e,flat=END[i]; a=e-up*.03-flat*.03; path=catmull([(*a,.052),(*(e+flat*.09+up*.03),.050),(*(p+up*.09+flat*.02),.044),(*(p-up*.03),.048)],.11)
    for f in tube(tree,path,sides=5): f.normal_update(); uv(f,'sap',[.52+.30*max(0,l.vert.normal.z)+.10*f.normal.z for l in f.loops])
nstem=len(tree.faces)-nwood-nsap-nbowl
for p in PEGS:   # a crumb of bark where each pad grows (SeedTreeLeaves looks for the bark nearest a leaf)
    a=[tree.verts.new(p+V(o)) for o in ((0,0,-.012),(.05,0,.10),(-.03,.045,.10),(-.03,-.045,.10))]
    for f in ((a[0],a[2],a[1]),(a[0],a[3],a[2]),(a[0],a[1],a[3]),(a[1],a[2],a[3])): uv(tree.faces.new(f),'bark',.3)
off=len(tree.verts); la={}; 
for ax,lo,hi,k0 in ((0,-2.95,3.03,2.3),(1,-3.484,2.883,2.2)):
    a_=min(v.co[ax] for v in leaf.verts); b_=max(v.co[ax] for v in leaf.verts); print('REACH before',ax,round(a_,2),round(b_,2))
    for v in leaf.verts:
        x=v.co[ax]
        if x>k0: v.co[ax]=k0+(x-k0)*(hi-k0)/(b_-k0)
        elif x<-k0: v.co[ax]=-k0+(x+k0)*(lo+k0)/(a_+k0)
lv={v:tree.verts.new(v.co) for v in leaf.verts}
for f in leaf.faces:
    g=tree.faces.new([lv[v] for v in f.verts]); g.material_index=1; k,sh=KIND[f]; n=f.normal; j=R.uniform(-.05,.05)
    fa=sky(f.calc_center_median(),n,1.1)
    if k=='snow': uv(g,'snow',[(.04 if v in LIP else .10+.84*max(0,n.z)**1.6+j*1.6)-.40*(1-fa) for v in f.verts])
    elif k=='lip': uv(g,'snow',[.06 if v in LIP else .02 for v in f.verts])
    elif k=='maple': uv(g,'leaf',[(.86 if q==0 else 1.0)+sh-.14*(1-fa) for q,v in enumerate(f.verts)])
    else:
        base=.05+.48*fa+.20*max(0,n.z)-.05*max(0,-n.z)+sh+j*1.3
        uv(g,'leaf',[base+(.05 if v.co.z<f.calc_center_median().z else -.03) for v in f.verts])
nleaf=len(leaf.faces)
bmesh.ops.triangulate(tree,faces=tree.faces); tree.verts.ensure_lookup_table(); tree.verts.index_update()
new=bpy.data.meshes.new('Pumpkin_Tree'); tree.to_mesh(new)
for f in new.polygons: f.use_smooth=False
cnt=[sum(1 for p in new.polygons if p.material_index==k) for k in (0,1)]
print('TRIS wood',cnt[0],'(sap',nsap,'bowl',nbowl,'stems',nstem,') leaves',cnt[1],'total',sum(cnt),'(old tree 4787, first snow tree 6742)')
bpy.data.objects.remove(w)

# ---------- the old tree's bones, weights by height as the old wood has them
def lerp(z,tab):
    for (a,x),(b,y) in zip(tab,tab[1:]):
        if z<=b: t=max(0,(z-a)/(b-a)); return [p+(q-p)*t for p,q in zip(x,y)]
    return tab[-1][1]
TAB=[(0.0,(1,0,0)),(.25,(.84,.16,0)),(.5,(.6,.4,0)),(.75,(.42,.58,0)),(1.0,(.33,.67,0)),(1.5,(.15,.85,0)),(1.85,(0,1,0)),(2.45,(0,1,0)),(3.3,(0,.10,.90)),(3.9,(0,0,1))]
ob=bpy.data.objects.new('Snow_Tree_New',new); s.collection.objects.link(ob); ob.parent=arm; ob.matrix_world=old.matrix_world.copy()
for n in ('Bone','Bone.001','Bone.002'): ob.vertex_groups.new(name=n)
for v in new.vertices:
    ws=(0,0,1) if v.index>=off else lerp(v.co.z,TAB)
    far=max(0,min(1,(math.hypot(v.co.x,v.co.y+.1)-1.42)/.35))        # branches reaching out fold away with the crown, however low they hang
    if v.index<off and v.co.z>2.3 and far>0: ws=[a+(b-a)*far for a,b in zip(ws,(0,0,1))]
    for g,x in enumerate(ws):
        if x>.001: ob.vertex_groups[g].add([v.index],x,'REPLACE')
md=ob.modifiers.new('Armature','ARMATURE'); md.object=arm

# ---------- colours: one small picture for both materials (rows: bark, leaves, snow, sap + stem)
def rgb(h): return [int(h[i:i+2],16)/255 for i in (0,2,4)]
def ramp(stops,x):
    for (a,c),(b,d) in zip(stops,stops[1:]):
        if x<=b: t=(x-a)/(b-a); return [p+(q-p)*t for p,q in zip(c,d)]
    return stops[-1][1]
RW=256; RH=64; px=np.zeros((RH,RW,4),np.float32); em=np.zeros((RH,RW,4),np.float32); px[...,3]=em[...,3]=1
rows=[[(0,rgb('58260F')),(.5,rgb('AE4F19')),(1,rgb('E8893A'))],[(0,rgb('04443C')),(.45,rgb('04836A')),(.74,rgb('0CA377')),(1,rgb('32DC80'))],[(0,rgb('B5C9ED')),(.45,rgb('DCE7FA')),(1,rgb('F2F9FF'))],
      [(0,rgb('A4F54A')),(.20,rgb('A4F54A')),(.30,rgb('DDF7CF')),(.36,rgb('3F7A1C')),(1,rgb('83C433'))]]
for r_,st in enumerate(rows):
    for x in range(RW): px[r_*16:(r_+1)*16,x,:3]=ramp(st,x/(RW-1))
for x in range(RW): em[48:64,x,:3]=ramp([(0,rgb('6FCB2A')),(.14,rgb('6FCB2A')),(.31,[q*.45 for q in rgb('DDF7CF')]),(.36,[q*.36 for q in rgb('3F7A1C')]),(1,[q*.36 for q in rgb('83C433')])],x/(RW-1))
for r_,k in enumerate((.34,.36,.45)): em[r_*16:(r_+1)*16,:,:3]=px[r_*16:(r_+1)*16,:,:3]*k   # a little light of its own, so nothing goes black on a dark roof
def img(name,a):
    i=bpy.data.images.new(name,RW,RH,alpha=False); i.colorspace_settings.name='sRGB'; i.pixels=a.reshape(-1).tolist(); i.filepath_raw=f'{W}/{name}.png'; i.file_format='PNG'; i.save(); return i
ip,ie=img('Snow_Fruit_Tree_Colours',px),img('Snow_Fruit_Tree_Glow',em)
for n in ('Pumpkin_Tree','Pumpkin_Leaves'):
    m=bpy.data.materials.new('Winter '+n); m.use_nodes=True; b=next(x for x in m.node_tree.nodes if x.type=='BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value=.92; b.inputs['Specular IOR Level'].default_value=.1
    a=m.node_tree.nodes.new('ShaderNodeTexImage'); a.image=ip; m.node_tree.links.new(a.outputs['Color'],b.inputs['Base Color'])
    e=m.node_tree.nodes.new('ShaderNodeTexImage'); e.image=ie; m.node_tree.links.new(e.outputs['Color'],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=1.4
    new.materials.append(m)
# the ball that stays in the fork: pale, with the sap's light on its foot (Snow_Core in the game; its own FBX)
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3,radius=1); core=bpy.context.object; core.name='Core_Preview'
for v in core.data.vertices: v.co=v.co.normalized()*(1+R.uniform(-.012,.012))
m=core.modifiers.new('d','DECIMATE'); m.ratio=.44; bpy.ops.object.convert(target='MESH'); cb=bmesh.new(); cb.from_mesh(core.data); cu=cb.loops.layers.uv.active or cb.loops.layers.uv.new('UVMap')
for q in (.12,.22,.32): bmesh.ops.bisect_plane(cb,geom=cb.verts[:]+cb.edges[:]+cb.faces[:],dist=.004,plane_co=(0,0,2*q-1),plane_no=(0,0,1))   # level rings: the light fades upward in one even band
bmesh.ops.triangulate(cb,faces=cb.faces[:]); cb.normal_update()
for f in cb.faces:
    low=(f.calc_center_median().z+1)/2; j=R.uniform(-.09,.09); f.smooth=False
    for l in f.loops:
        q=(l.vert.co.z+1)/2; l[cu].uv=((.10 if q<.13 else .10+min(1,(q-.12)/.20)*.21,ROW['sap']) if low<.32 else (max(.03,min(.97,.22+.62*max(0,f.normal.z)+.20*(q-.5)+j)),ROW['snow']))
cb.to_mesh(core.data); cb.free(); core.data.name='Snow_Fruit_Core'; core.data.materials.clear(); core.data.materials.append(new.materials[0]); print('CORE faces',len(core.data.polygons))
for o in bpy.context.selected_objects: o.select_set(False)
core.select_set(True); bpy.context.view_layer.objects.active=core; core.name='Snow_Fruit_Core'
bpy.ops.export_scene.fbx(filepath=W+'/Snow_Fruit_Core.fbx',use_selection=True,object_types={'MESH'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',axis_forward='-Z',axis_up='Y',bake_space_transform=False,mesh_smooth_type='OFF',bake_anim=False,path_mode='AUTO'); core.name='Core_Preview'
core.parent=arm; core.parent_type='BONE'; core.parent_bone='Stone_Pumpkin_Bone'
bpy.context.view_layer.update(); core.matrix_world=Matrix.Translation(CORE[0])@Matrix.Diagonal((*CORE[1],1))
old.hide_render=True; proxy.hide_render=True; old.hide_viewport=True; proxy.hide_viewport=True
old.name='Pumpkin_Tree_Old'; old.data.name='Pumpkin_Tree_Old'; ob.name='Pumpkin_Tree'; new.name='Pumpkin_Tree'
for m,n in zip(new.materials,('Pumpkin_Tree','Pumpkin_Leaves')):
    x=bpy.data.materials.get(n)
    if x and x is not m: x.name='Old '+n
    m.name=n
v=[ob.matrix_world@x.co for x in new.vertices]; print('SIZE',[(round(min(q[k] for q in v),3),round(max(q[k] for q in v),3)) for k in range(3)],'wanted x 5.980 y 6.367 z -0.277..5.328')
bpy.context.scene.frame_set(420); bpy.ops.wm.save_as_mainfile(filepath=W+'/work.blend',compress=True)

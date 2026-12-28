"""The boxing snowman after his card (plan/art/429-Art/Enemies/Boxer.png) in the new snowman boss's style (user, 2026-12-25:
"Boxing Snowman still uses old model, we need some upgrade here"): faceted snowballs, a Santa hat with a gold crown, a red scarf,
two coal buttons, a champion's belt. His gloves stay the game's own. No legs, like the boss.
The balls are in the old snowball's own space and exactly its size (the prefab scales them), so what can be hit stays as it is;
hat and scarf (with the buttons and the belt) are in the man's metres, each measured from the joint it hangs on (MIDDLE, HEAD). The face is a
thin patch of the head for the user's own drawings (Snow_Faces.png). Paint: the boss's Snowman_Boss.png.
  blender -b --factory-startup --python model.py -- <out .blend> <out .fbx>"""
import bpy, bmesh, sys, os, tempfile
import numpy as np
from mathutils import Vector, Matrix
HERE=os.path.dirname(os.path.abspath(__file__)); A=sys.argv[sys.argv.index('--')+1:]; BLEND,FBX=A[:2]; TEX=os.path.join(HERE,'..','..','Textures')
# the boss's tools: picture, stones, finish, loft, torus, slab, box, patch
src=open(os.path.join(HERE,'..','snowman_boss','model.py'),encoding='utf-8').read(); mine=sys.argv; sys.argv=mine[:mine.index('--')+1]+[BLEND,os.path.join(tempfile.gettempdir(),'boxer_paint.png'),os.path.join(TEX,'Snowman_Boss_Faces.png')]
g=globals(); g['__file__']=os.path.join(HERE,'..','snowman_boss','model.py'); exec(src[:src.index('# ---- the balls')]); exec(src[src.index('def patch('):src.index("patch(head,'Snowman_Face'")]); sys.argv=mine
C0=V(-.001,-.006,.032); H0=V(.284,.278,.223)       # the old ball (pumpkin_1): middle, half size
def ball(name,n,seed,**k): return finish(box(n,seed,C0,H0*2,**k),name)
ball('Boxer_Bottom',44,5); ball('Boxer_Middle',36,7); head=ball('Boxer_Head',42,int(os.environ.get('S',3))); ball('Boxer_Shoulder',24,9)
patch(head,'Boxer_Face',(C0[0],C0[1],C0[2]),(0,-1,0),H0[0]*1.8,1.,.006)
# ---- in metres, on the man: the middle ball .92 of the old one at z .682, the head .75 at 1.035
MIDDLE,HEAD=.4761577,.8672872; MC,MH=V(0,0,.6817),H0*.92; HC,HH=V(0,0,1.035),H0*.75
def front(c,h,x,z): return c[1]-h[1]*np.sqrt(max(.02,1-((x-c[0])/h[0])**2-((z-c[2])/h[2])**2))
def drop(o,z): [setattr(v,'co',v.co-Vector((0,0,z))) for v in o.data.vertices]; return o
b=new(); torus(b,(0,.004,.884),.140,.056,.046,'crimson',13,6,.004,4,1.06)
k=stone(16,5,(.052,-.232,.826),(.138,-.150,.912),sym=False); m={v:b.verts.new(v.co) for v in k.verts}; band(b,[b.faces.new([m[v] for v in f.verts]) for f in k.faces],'crimson'); k.free()
P=lambda x,z,d:(x,front(MC,MH,x,z)-d,z)
slab(b,[(.120,-.190,.866),P(.150,.800,.026),P(.170,.720,.022),P(.172,.640,.024)],[.062,.086,.096,.102],.026,'crimson',(.55,-1,0))
slab(b,[(.085,-.200,.862),P(.090,.790,.036),P(.092,.690,.034),P(.086,.575,.030)],[.062,.086,.098,.106],.026,'crimson',(.20,-1,.05))
for x,z in((-.040,.770),(-.046,.676)):       # two coal buttons
    y=front(MC,MH,x,z); d=nz(V(x/MH[0]**2,(y-MC[1])/MH[1]**2,(z-MC[2])/MH[2]**2)); r=nz(np.cross(V(0,0,1),d)); u=np.cross(d,r); ring=lambda s,t:[V(x,y,z)+(r*np.cos(q)+u*np.sin(q))*s+d*t for q in np.arange(6)*np.pi/3+.2]
    fs=loft(b,[ring(.031,-.02),ring(.032,.010),ring(.021,.024)],'coal'); bmesh.ops.recalc_face_normals(b,faces=fs)
# a champion's belt where the two balls meet: crimson with a gold buckle
torus(b,(0,.004,.494),.146,.046,.038,'crimson',13,5,.003,6)
ring=lambda s,y:[V(np.cos(q)*s*1.35,y,.496+np.sin(q)*s) for q in np.arange(8)*np.pi/4+np.pi/8]; fs=loft(b,[ring(.050,-.165),ring(.052,-.203),ring(.036,-.216)],'gold'); bmesh.ops.recalc_face_normals(b,faces=fs)
drop(finish(b,'Boxer_Scarf'),MIDDLE)
# ---- the hat: white brim, a gold crown on it, the tip over to his left; tipped back so the brows show
b=new(); Z=1.126; torus(b,(0,.006,Z),.158,.044,.036,'snow',13,6,.004,3); n=10
H=[((0,.008,Z+.012),.158),((.002,.012,Z+.080),.146),((.016,.018,Z+.142),.118),((.050,.024,Z+.186),.086),((.100,.028,Z+.198),.062),((.148,.032,Z+.176),.042),((.180,.034,Z+.134),.026)]; T=[0,0,.12,.55,1.05,1.6,2.1]
rg=[]
for (c,r),t in zip(H,T): a1=V(np.cos(t),0,-np.sin(t)); a2=V(0,1,0); rg.append([V(*c)+(a1*np.cos(q)+a2*np.sin(q))*r for q in np.arange(n)*2*np.pi/n+np.pi/n])
fs=loft(b,rg,'crimson'); bmesh.ops.recalc_face_normals(b,faces=fs)
def lump(c,r,name,n,seed):
    p=box(n,seed,c,V(1,1,1)*2*r,sym=False); m={v:b.verts.new(v.co) for v in p.verts}; band(b,[b.faces.new([m[v] for v in f.verts]) for f in p.faces],name); p.free()
lump((.192,.034,Z+.094),.050,'snow',18,9)
K=12; hi=lambda i:Z+(.128 if i%2==0 else .064); ring=lambda r,zf:[b.verts.new((np.cos(a)*r,.008+np.sin(a)*r,zf(i))) for i,a in enumerate(np.arange(K)*2*np.pi/K-np.pi/2)]
ro=ring(.168,lambda i:Z+.012); rt=ring(.178,hi); ri=ring(.162,lambda i:hi(i)-.004); rb=ring(.150,lambda i:Z+.014); fs=[]
for i in range(K):
    j=(i+1)%K
    for x,y in((ro,rt),(rt,ri),(ri,rb),(rb,ro)): fs.append(b.faces.new((x[i],x[j],y[j],y[i])))
band(b,fs,'gold'); bmesh.ops.recalc_face_normals(b,faces=fs)
for i in range(0,K,2): a=i*2*np.pi/K-np.pi/2; lump((np.cos(a)*.172,.008+np.sin(a)*.172,Z+.136),.0165,'gold',8,21+i)
bmesh.ops.rotate(b,verts=b.verts,cent=(0,.0,Z-.01),matrix=Matrix.Rotation(np.radians(-13),3,'X')); drop(finish(b,'Boxer_Hat'),HEAD)
tot=0
for o in list(bpy.data.objects):
    Q=np.array([v.co[:] for v in o.data.vertices]); o.data.name=o.name; o.data.calc_loop_triangles(); t=len(o.data.loop_triangles); tot+=t; bm=bmesh.new(); bm.from_mesh(o.data); vol=bm.calc_volume(signed=True); bm.free(); print('##',o.name,'tris',t,'min',Q.min(0).round(3),'max',Q.max(0).round(3),'vol',round(vol,4))
print('## all',tot); bpy.ops.wm.save_as_mainfile(filepath=BLEND)
for o in bpy.data.objects:      # as triangles: Unity throws away big many-sided faces
    bm=bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm,faces=bm.faces[:],ngon_method='EAR_CLIP'); bm.to_mesh(o.data); bm.free(); o.select_set(True)
bpy.ops.export_scene.fbx(filepath=FBX,use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,bake_anim=False,path_mode='STRIP',add_leaf_bones=False)
print('## wrote',FBX,os.path.getsize(FBX))

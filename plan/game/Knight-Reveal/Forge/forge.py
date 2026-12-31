import bpy as b,bmesh,math,random,sys
from math import pi,cos,sin,tau
from mathutils import Vector,Matrix
from pathlib import Path
p=Path(__file__).resolve().parent
root=p.parents[3]
test='draft' in sys.argv
b.ops.wm.read_factory_settings(use_empty=True)
b.context.preferences.filepaths.save_version=0
s=b.context.scene;s.name='01 | Clover armor'
def setup(sc,x,y):
 sc.render.engine='CYCLES';sc.cycles.samples=5 if test else 24
 sc.cycles.max_bounces=4;sc.cycles.use_denoising=True
 sc.render.resolution_x=x;sc.render.resolution_y=y;sc.render.resolution_percentage=40 if test else 100
 sc.world=b.data.worlds.new('Studio');sc.world.use_nodes=True
 sc.world.node_tree.nodes['Background'].inputs[0].default_value=(.19,.22,.24,1)
 sc.view_settings.view_transform='Khronos PBR Neutral'
 sc.render.image_settings.file_format='PNG'
 sc.render.fps=24
setup(s,1440,1600)
def obj(n,d=None):
 o=b.data.objects.new(n,d);s.collection.objects.link(o);return o
def mat(n,col,metal=0,r=.36,glow=0):
 m=b.data.materials.new(n);m.use_nodes=True
 m.diffuse_color=(*col,1)
 sh=m.node_tree.nodes.get('Principled BSDF')
 for key,val in [('Base Color',(*col,1)),('Metallic',metal),('Roughness',r),('Emission Color',(*col,1)),('Emission Strength',glow)]:sh.inputs[key].default_value=val
 return m
def base(m):return m.node_tree.nodes.get('Principled BSDF')
def node(m,typ):return m.node_tree.nodes.new('ShaderNode'+typ)
def wire(m,out,inp):m.node_tree.links.new(out,inp)
def paint():
 # Bake a new enamel finish via a UV-plane in Blender. Preserve the existing UV layout.
 source=b.data.images.load(str(root/'Assets/M_Textures/Knight/Knight_Sword_Shield_Armor/Knight_Armour_Set_Diffuse.png'))
 m=mat('Bake enamel',(0,0,0))
 tex=node(m,'TexImage');tex.image=source
 sep=node(m,'SeparateColor');sep.mode='HSV';wire(m,tex.outputs[0],sep.inputs[0])
 h,sat,v=sep.outputs[:3]
 def op(key,x,y):
  n=node(m,'Math');n.operation=key
  for i,a in enumerate([x,y]):
   if isinstance(a,(int,float)):n.inputs[i].default_value=a
   else:wire(m,a,n.inputs[i])
  return n.outputs[0]
 def mix(f,a,c):
  n=node(m,'MixRGB');wire(m,f,n.inputs[0])
  for j,k in enumerate([a,c]):
   if isinstance(k,tuple):n.inputs[j+1].default_value=(*k,1)
   else:wire(m,k,n.inputs[j+1])
  return n.outputs[0]
 def ramp(x,l,r):return op('DIVIDE',op('SUBTRACT',x,l),r-l)
 green=mix(ramp(v,0,.18),(.001,.048,.012),(.036,.535,.052))
 emerald=mix(ramp(v,.17,.44),green,(.25,.92,.095))
 gold=mix(ramp(v,.017,.33),(.52,.16,.009),(1,.68,.10))
 main=mix(ramp(h,.16,.21),gold,emerald)
 hueMask=op('MULTIPLY',op('GREATER_THAN',h,.068),op('LESS_THAN',h,.48))
 out=mix(op('MULTIPLY',hueMask,ramp(sat,.42,.68)),tex.outputs[0],main)
 em=node(m,'Emission');wire(m,out,em.inputs[0]);wire(m,em.outputs[0],m.node_tree.nodes.get('Material Output').inputs[0])
 target=node(m,'TexImage');target.image=b.data.images.new('Clover Enamel',2048,2048)
 m.node_tree.nodes.active=target
 b.ops.mesh.primitive_plane_add(size=2)
 plane=b.context.object;plane.data.materials.append(m)
 s.cycles.samples=1
 b.ops.object.bake(type='EMIT',margin=0)
 target.image.filepath_raw=str(p/'Knight-Enamel.png');target.image.file_format='PNG';target.image.save()
 b.data.objects.remove(plane,do_unlink=True);s.cycles.samples=5 if test else 24
if 'bake' in sys.argv or not (p/'Knight-Enamel.png').exists():paint()
with b.data.libraries.load(str(root/'Assets/Blender/Knight_429.blend')) as (src,dst):
 dst.objects=[k for k in src.objects if k.startswith('Pie_Knight')]
for o in dst.objects:
 s.collection.objects.link(o);o.hide_render=o.name.endswith(('Sword','Shield'));o.hide_set(o.hide_render)
a=b.data.objects['Pie_Knight_Armature'];a.data.pose_position='REST';a.rotation_mode='XYZ';a.rotation_euler=(pi/2,0,0);a.location=(0,0,0)
b.context.view_layer.update()
h=b.data.objects['Pie_Knight_Helmet'];body=b.data.objects['Pie_Knight']
armor=mat('Clover enamel | baked UV',(.04,.53,.04),.19,.39)
tex=node(armor,'TexImage');tex.image=b.data.images.load(str(p/'Knight-Enamel.png'));wire(armor,tex.outputs[0],base(armor).inputs[0])
for o in a.children:
 if o==body or o.hide_render:continue
 o.data.materials[0]=armor
 for f in o.data.polygons:f.use_smooth=False
 bev=o.modifiers.new('Light-catching edges','BEVEL');bev.width=.0023;bev.segments=2;bev.limit_method='ANGLE';bev.angle_limit=.62;bev.harden_normals=True
for v in h.data.vertices:
 z=(h.matrix_world@v.co).z
 if z>.431:
  v.co.z+=(z-.431)*.64/h.matrix_world.to_scale().z
  v.co.x*=1.045
def aim(o,c):o.rotation_euler=(Vector(c)-o.location).to_track_quat('-Z','Y').to_euler()
def studio(c,w):
 for i,(x,y,z,en,col) in enumerate([(-.64,-.86,.8,9,(1,.89,.72)),(.8,-.7,.21,6,(.77,.94,1)),(.48,.54,.63,10,(1,.84,.43)),(-.59,.51,.09,7,(.36,1,.74))]):
  d=b.data.lights.new('Softbox','AREA');d.shape='DISK';d.energy=.52*en*(w/.5)**2;d.size=w*.96;d.color=col
  o=obj('Softbox',d);o.location=Vector(c)+Vector((x,y,z))*w;aim(o,c)
def cam(n,c,w,side=0):
 d=b.data.cameras.new(n);d.type='ORTHO';d.ortho_scale=w;d.clip_start=.01
 o=obj(n,d);o.location=Vector(c)+Vector((sin(side),-cos(side),.04 if side else 0))*w*2;aim(o,c);s.camera=o;return o
def render(name):
 s.render.filepath=str(p/(name+'.png'));b.ops.render.render(write_still=True)
def save(n):
 for im in b.data.images:
  if im.source=='FILE' and not im.packed_file and im.size[0]:im.pack()
 for sc in b.data.screens:
  for ar in sc.areas:
   if ar.type=='VIEW_3D':
    ar.spaces.active.region_3d.view_perspective='CAMERA';ar.spaces.active.overlay.show_overlays=False
 s.render.filepath='//Renders/'
 b.ops.wm.save_as_mainfile(filepath=str(p/(n+'.blend')),compress=True)
studio((0,0,.25),.55)
front=cam('Front',(0,0,.23),.54)

if 'first' in sys.argv:render('Check');sys.exit(0)

def background(w,c):
 m=mat('Deep pine | vignette',(0,0,0));em=node(m,'Emission');tex=node(m,'TexCoord')
 dist=node(m,'VectorMath');dist.operation='DISTANCE';dist.inputs[1].default_value=(.46,.6,0)
 wire(m,tex.outputs['UV'],dist.inputs[0]);r=node(m,'ValToRGB');r.color_ramp.elements[0].color=(.016,.099,.082,1);r.color_ramp.elements[1].position=.68;r.color_ramp.elements[1].color=(.001,.009,.016,1)
 wire(m,dist.outputs['Value'],r.inputs[0]);wire(m,r.outputs[0],em.inputs[0]);wire(m,em.outputs[0],m.node_tree.nodes.get('Material Output').inputs[0])
 b.ops.mesh.primitive_plane_add(size=w*1.22,location=(0,w,c),rotation=(pi/2,0,0))
 o=b.context.object;o.data.materials.append(m);o.name='Pine backdrop';o.visible_shadow=False;o.visible_diffuse=False;o.visible_glossy=False
 return o
def geo(name,verts,faces,m):
 me=b.data.meshes.new(name);me.from_pydata(verts,[],faces);me.materials.append(m);me.update();return obj(name,me)
def clover(name,point,rad,m,fit=False):
 verts=[];faces=[]
 for j in range(4):
  i=len(verts);ang=j*pi/2
  for u,v in [(0,.018),(-.215,.24),(-.21,.39),(-.13,.475),(-.06,.47),(0,.415),(.06,.47),(.13,.475),(.21,.39),(.215,.24),(0,.287)]:
   x,y,z=point;x+=rad*(u*cos(ang)-v*sin(ang));z+=rad*(v*cos(ang)+u*sin(ang))
   if fit:
    inv=h.matrix_world.inverted();ok,pos,_,_=h.ray_cast(inv@Vector((x,-1,z)),inv.to_3x3()@Vector((0,1,0)))
    if ok:y=(h.matrix_world@pos).y-.001
   verts.append((x,y-(.057*rad if len(verts)==i+10 else 0),z))
  for k in range(10):faces.append((i+k,i+10,i+(k+1)%10))
 o=geo(name,verts,faces,m)
 sol=o.modifiers.new('Raised relief','SOLIDIFY');sol.thickness=.038*rad
 return o
lime=mat('Lime crest',(.41,.88,.065),.25,.35)
crest=clover('Brow | raised clover',(0,-.14,.352),.072,lime,True)
crest.parent=h;crest.matrix_parent_inverse=h.matrix_world.inverted()
bg=background(.62,.23)
if 'fast' not in sys.argv:render('Knight-Front')
bg.rotation_euler.z=.44;bg.location.x=-.26
three=cam('Three quarter',(0,0,.23),.56,.44)
if 'fast' not in sys.argv:render('Knight-Armor')
s.camera=front;bg.rotation_euler.z=0;bg.location.x=0
if not test:save('Knight-Clover')
if 'armor' in sys.argv:sys.exit(0)
char=s
s=b.data.scenes.new('02 | Title animation');b.context.window.scene=s
setup(s,1920,1080);cam('Locked title',(0,0,-.051),2.73);studio((0,0,.07),2.3);background(2.9,0)
folder=root/'Exports/Steam_Art/assets'
srcpath=folder/'logo_build.py'
tools={'__file__':str(srcpath)}
exec(srcpath.read_text(encoding='utf-8-sig').rsplit('\nmain()',1)[0],tools)
with b.data.libraries.load(str(folder/'Logo_429.blend')) as (src,dst):
 dst.objects=['Logo_429_Digit_4','Logo_429_Digit_2']
def normalize(o,x,width):
 lo=[min(v.co[i] for v in o.data.vertices) for i in range(3)]
 hi=[max(v.co[i] for v in o.data.vertices) for i in range(3)]
 for v in o.data.vertices:
  v.co.x=(v.co.x-(hi[0]+lo[0])/2)*width/(hi[0]-lo[0])+x
  v.co.z=(v.co.z-(hi[2]+lo[2])/2)*.86/(hi[2]-lo[2])+.038
  v.co.y-=lo[1]
for o,x,wid in zip(dst.objects,[-.78,-.083],[.79,.70]):
 o.parent=None;o.matrix_world=Matrix.Identity(4);s.collection.objects.link(o);normalize(o,x,wid)
bright=mat('Polished gold',(1,.545,.065),.67,.24,.12)
enamel=mat('Jade inlay',(.014,.5,.028),.23,.32)
r=node(enamel,'ValToRGB');r.color_ramp.elements[0].color=(.002,.077,.009,1);r.color_ramp.elements[1].color=(.064,.63,.029,1)
coord=node(enamel,'TexCoord');sep=node(enamel,'SeparateXYZ');wire(enamel,coord.outputs['Generated'],sep.inputs[0]);wire(enamel,sep.outputs[2],r.inputs[0]);wire(enamel,r.outputs[0],base(enamel).inputs['Base Color'])
mats=[bright,enamel,bright,mat('Bronze',(.64,.23,.016),.64)]
for ob in dst.objects:
 for i,m in enumerate(mats):ob.data.materials[i]=m
 for v in ob.data.vertices:v.co.z+=(v.co.x-(-.083 if ob==o else -.78))*(.073 if ob==o else -.036)
 normalize(ob,-.083 if ob==o else -.78,.70 if ob==o else .79)
loops=[[Vector((.384*cos(tau*i/96),.43*sin(tau*i/96))) for i in range(96)],[Vector((.184*cos(-tau*i/72),.247*sin(-tau*i/72))) for i in range(72)]]
zero=obj('0 | complete ring',tools['loft']('Zero',loops,tools['profile_for']('E'),inlay=tools['INLAY']['E'],corner_deg=11,cap_bottom=True))
for m in mats:zero.data.materials.append(m)
normalize(zero,0,.775);zero.location.x=.753
gold=mat('Crest gold',(.99,.54,.048),.63,.25,.16)
clover('Gold leaf',(.012,-.015,-.277),.082,gold)
d=b.data.curves.new('Four Twenty Knight','FONT');d.body='FOUR TWENTY KNIGHT'
d.align_x='CENTER';d.align_y='CENTER';d.space_character=1.45;d.size=.133;d.extrude=.006;d.bevel_depth=.0015;d.materials.append(gold)
title=obj('Title',d);title.rotation_euler.x=pi/2;title.location=(0,-.035,-.555)
b.context.view_layer.update()
title.scale.x=2.08/title.dimensions.x
if 'firstlogo' in sys.argv:render('01-420')
if 'digits' in sys.argv:sys.exit(0)

def key(o,path,frame,value):
 setattr(o,path,value);o.keyframe_insert(data_path=path,frame=frame)
def scales(o,values):
 for f,v in values:key(o,'scale',f,(v,)*3)
def hide(o,f,hidden):
 for attr in ['hide_render','hide_viewport']:key(o,attr,f,hidden)
s.frame_start=1;s.frame_end=84
# Head assembly built from the full-size rest meshes, leaving source rig and its expressions editable.
pivot=obj('Helmet | spring');pivot.location=(.768,-.31,.064)
b.context.window.scene=char;b.context.view_layer.update()
dg=b.context.evaluated_depsgraph_get()
for orig in [h,body,crest]:
 mesh=b.data.meshes.new_from_object(orig.evaluated_get(dg))
 mesh.transform(orig.matrix_world)
 bm=bmesh.new();bm.from_mesh(mesh)
 if orig==body:
  # Isolate the main skin island from the separate raised dot eyes and brows.
  start=min(bm.verts,key=lambda v:v.co.z);keep={start};q=[start]
  while q:
   v=q.pop()
   for e in v.link_edges:
    u=e.other_vert(v)
    if u not in keep:keep.add(u);q.append(u)
  bmesh.ops.delete(bm,geom=[v for v in bm.verts if v not in keep or v.co.z<.213],context='VERTS')
 elif orig==h:
  bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<.22 and v.co.y>-.06],context='VERTS')
 for v in bm.verts:v.co-=Vector((0,0,.306))
 bm.to_mesh(mesh);bm.free()
 ob=obj('Title | '+orig.name,mesh);ob.parent=pivot
b.context.window.scene=s
eye=mat('Smile | mint light',(.4,1,.065),0,.32,2.8)
def stroke(n,points,thick,m):
 d=b.data.curves.new(n,'CURVE');d.dimensions='3D';d.bevel_depth=thick;d.bevel_resolution=3;d.use_fill_caps=True
 sp=d.splines.new('POLY');sp.points.add(len(points)-1)
 for v,pt in zip(sp.points,points):v.co=(*pt,1)
 d.materials.append(m);return obj(n,d)
def sphere(n,pos,scale,m,parent=None):
 b.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12)
 ob=b.context.object;ob.name=n;ob.parent=parent;ob.location=pos;ob.scale=scale;ob.data.materials.append(m)
 for f in ob.data.polygons:f.use_smooth=True
 return ob
for sign in (-1,1):
 pts=[]
 for j in range(21):
  t=pi*j/20;x=sign*.054+.020*cos(t)
  pts.append((x,-.116+abs(x)*.26,-.017+.019*sin(t)))
 line=stroke('Smile',pts,.0056,eye);line.parent=pivot
 for pt in (pts[0],pts[-1]):sphere('Smile | cap',pt,(.0056,)*3,eye,pivot)
scales(pivot,[(1,0),(25,0),(27,.64),(33,2.83),(38,2.38),(44,2.54),(50,2.50),(84,2.50)])
for f,ang in [(24,-.12),(32,-.085),(40,.036),(48,0),(64,0),(71,-.052),(81,0)]:
 key(pivot,'rotation_euler',f,(0,ang,0))
# Fitted curled fists, in the original warm brown family.
leather=mat('Chestnut mitts',(.134,.049,.017),.02,.48)
for sign in (-1,1):
 wrist=obj('Grip');wrist.parent=pivot;wrist.location=(sign*.099,-.145,-.119);wrist.rotation_euler.y=sign*.33
 sphere('Cuff',(0,.012,.007),(.039,.031,.036),gold,wrist)
 sphere('Palm',(0,0,0),(.039,.031,.032),leather,wrist)
 for i in range(3):
  sphere('Knuckle',(sign*(i-1)*.018,-.016,-.011+(.004 if i==2 else 0)),(.014,.019,.022),leather,wrist)
 sphere('Thumb',(-sign*.028,-.018,.008),(.016,.015,.021),leather,wrist)
 scales(wrist,[(26,0),(32,.2),(37,1.08),(42,1)])
# Irregular folded paper petals. The entire ring tears away.
paper=mat('Warm parchment',(.93,.79,.49),0,.64)
back=mat('Pine paper',(.009,.205,.067),0,.52)
random.seed(429)
cx=.753;cz=.038
def flap(j,t0,t1,remain):
 verts=[];faces=[]
 for k in range(7):
  t=t0+(t1-t0)*k/6
  for l in range(4):
   radius=[.24,.32,.37,.406+random.uniform(-.035,.035)][l]
   if not remain:radius*=.77
   verts.append((cos(t)*radius,[.04,-.018,-.083,-.14][l]+.012*sin(k*2),sin(t)*radius))
  if k:
   for i in range(3):
    v=(k-1)*4+i;faces.append((v,v+1,v+5,v+4))
 ob=geo('Paper | fold',verts,faces,paper);ob.data.materials.append(back)
 sol=ob.modifiers.new('Green reverse','SOLIDIFY');sol.thickness=.004;sol.material_offset=1
 ob.location=(cx,-.43 if remain else -.21,cz)
 if remain:scales(ob,[(25,0),(34,1.03),(40,1)])
 else:
  scales(ob,[(24,0),(31,1),(44,0)])
  for f,dist in [(26,0),(43,.45)]:key(ob,'location',f,(cx+dist*cos(t0),-.17-dist,cz+dist*sin(t0)))
for i in range(12):
 ang=i*tau/12;flap(i,ang,ang+tau/12,i in [8,9])
hide(zero,1,False);hide(zero,27,True)
# Cut the actual numeral into sectors, then send them out of frame.
for j in range(10):
 t0=j*tau/10;t1=(j+1)*tau/10;ang=(t0+t1)/2
 mesh=zero.data.copy();bm=bmesh.new();bm.from_mesh(mesh)
 for angle,sign in [(t0,1),(t1,-1)]:
  bmesh.ops.bisect_plane(bm,geom=list(bm.verts)+list(bm.edges)+list(bm.faces),plane_co=(0,0,cz),plane_no=(-sin(angle)*sign,0,cos(angle)*sign),clear_inner=True)
 mid=Vector((.28*cos(ang),0,cz+.31*sin(ang)))
 for v in bm.verts:v.co-=mid
 bm.to_mesh(mesh);bm.free()
 bit=obj('0 | peel %02d'%j,mesh);origin=Vector((cx,0,0))+mid
 hide(bit,1,True);hide(bit,27,False);hide(bit,43,True)
 for f,dr in [(27,0),(34,.19),(43,.65)]:
  key(bit,'location',f,origin+Vector((dr*cos(ang),-dr*.46,dr*sin(ang))))
  key(bit,'rotation_euler',f,(dr*5*cos(ang),dr*4,dr*5*sin(ang)))
 scales(bit,[(27,1),(31,.96),(42,0)])
for f,n in [(1,'420'),(27,'Break'),(33,'Pop'),(49,'Smile'),(72,'Tilt')]:s.timeline_markers.new(n,frame=f)
exec((p/'seal.py').read_text())
render('01-420')
s.frame_set(49)
render('02-Knight')
if not test:
 s.frame_set(1);save('420-Reveal')




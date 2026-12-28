import bpy,sys,os,bmesh,math
from mathutils import Matrix,Vector
D=bpy.data.objects
sc=bpy.context.scene
s=D['Pie_Knight_Sword']
root=os.path.dirname(os.path.abspath(__file__))
p=bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX';p.get_devices()
for d in p.devices:d.use=d.type=='OPTIX'
with bpy.data.libraries.load(os.path.abspath('Steam_Images/Showdown-Cackle/Steam_Art_Showdown.blend')) as (src,dst):dst.objects=['Pie_Knight_Sword']
orig=dst.objects[0]
for v,o in zip(s.data.vertices,orig.data.vertices):v.co=o.co.copy()
bpy.data.objects.remove(orig,do_unlink=True)
bm=bmesh.new();bm.from_mesh(s.data);bm.verts.ensure_lookup_table()
def island(i):
 q=[bm.verts[i]];seen=set(q)
 for v in q:
  for e in v.link_edges:
   w=e.other_vert(v)
   if w not in seen:seen.add(w);q.append(w)
 return q
for v in island(50):
 v.co.z=.389+(v.co.z-.419)*.63
 v.co.y*=.64
 v.co.x=-.008+(v.co.x+.008)*.79
bmesh.ops.delete(bm,geom=island(34),context='VERTS')
bm.to_mesh(s.data);bm.free()
s.matrix_world=s.matrix_world@Matrix.Translation((.004,.001,0))
def band(n,z,l,r,col,metal):
 bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=r,depth=l)
 o=bpy.context.object;o.name=n;o.parent=s;o.location=(-.008,0,z)
 m=bpy.data.materials.new(n);m.use_nodes=True
 bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*col,1);bs.inputs['Metallic'].default_value=metal;bs.inputs['Roughness'].default_value=.39
 o.data.materials.append(m)
 b=o.modifiers.new('Edge','BEVEL');b.width=.0014;b.segments=2
band('Grip',.345,.115,.012,(.105,.035,.012),.08)
for z in [.309,.388]:band('Grip collar',z,.007,.016,(1,.51,.05),.6)
for z in [.318,.379]:band('Wrap',z,.004,.0136,(.26,.084,.025),.1)
bpy.context.view_layer.update()
exec(open(root+'/curl.py').read())
r=sc.render
sc.cycles.samples=7
r.use_border=True;r.use_crop_to_border=True
r.border_min_x=.441;r.border_max_x=.7;r.border_min_y=.29;r.border_max_y=.68
r.filepath=root+'/hand.png'
bpy.ops.render.render(write_still=True)
def review():
 r.use_border=False;r.resolution_x=r.resolution_y=320
 cam=sc.camera
 cam.data.type='ORTHO';cam.data.ortho_scale=.122
 target=s.matrix_world@Vector((-.008,0,.35))
 for ob in sc.objects:
  if ob.type=='MESH' and ob.name not in ('Pie_Knight','Grip','Pie_Knight_Bracer') and not ob.name.startswith(('Wrap','Grip collar')):ob.hide_render=True
 for i,axis in enumerate([(0,0,-1),(1,0,0),(0,-1,0)]):
  cam.location=target+s.matrix_world.to_3x3()@Vector(axis)*.4
  cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler()
  r.filepath=root+'/angle'+str(i)+'.png'
  bpy.ops.render.render(write_still=True)
if 'final' in sys.argv:
 r.use_border=False;r.use_crop_to_border=False
 sc.cycles.samples=36
 r.filepath=root+'/Clover-Fixed.png'
 bpy.ops.wm.save_as_mainfile(filepath=root+'/Clover-Fixed.blend',copy=True,relative_remap=True)
 bpy.ops.render.render(write_still=True)
if 'review' in sys.argv:review()



import bpy,sys,os
from mathutils import Matrix
D=bpy.data.objects
s=D['Pie_Knight_Sword']
sc=bpy.context.scene
root=os.path.abspath('Steam_Images/Knight-Study')
p=bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX';p.get_devices()
for d in p.devices:d.use=d.type=='OPTIX'
for v in s.data.vertices:
    z=v.co.z
    if z>.31:
        v.co.z=.31+(min(z,.42)-.31)*.455+max(z-.42,0)*.68
        if z>.42:v.co.y*=.84
s.data.update()
def mat(name,c,metal):
    m=bpy.data.materials.new(name);m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF');b.inputs['Base Color'].default_value=(*c,1);b.inputs['Metallic'].default_value=metal;b.inputs['Roughness'].default_value=.34
    return m
gold=mat('Honey gold',(.95,.465,.044),.67)
jade=mat('Jade',(.012,.26,.048),.5)
leather=mat('Leather',(.046,.019,.013),.04)
def block(n,loc,dims,m,bev,r=0):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o=bpy.context.object;o.name=n;o.parent=s;o.location=loc;o.rotation_euler.x=r
    o.data.transform(Matrix.Diagonal((*dims,1)));o.data.materials.append(m)
    mod=o.modifiers.new('Rounded','BEVEL');mod.width=bev;mod.segments=3
    o.modifiers.new('Weighted','WEIGHTED_NORMAL')
block('Glove',(-.008,.002,.348),(.064,.077,.078),leather,.022)
for j in range(3):
    z=.326+j*.023
    block('Finger',(.022,.01,z),(.044,.056,.022),leather,.009)
    block('Knuckle',(.04,.015,z),(.015,.035,.019),jade,.005)
block('Thumb',(.023,-.021,.338),(.042,.033,.058),leather,.014,-.6)
block('Thumb plate',(.041,-.022,.339),(.015,.028,.042),gold,.007,-.6)
s.matrix_world=s.matrix_world@Matrix.Translation((-.017,0,.002))
for obj in ['Pie_Knight_Helmet','Pie_Knight_Chest_Piece']:
    h=D[obj];m=h.data.materials[0].copy();h.data.materials[0]=m
    for k,v in [('Roughness',.41),('Metallic',.45),('Specular IOR Level',.3)]:
        sock=m.node_tree.nodes.get('Principled BSDF').inputs[k]
        for l in list(sock.links):m.node_tree.links.remove(l)
        sock.default_value=v
exec(open(root+'/arms.py').read())
sc.render.resolution_x=1920;sc.render.resolution_y=1080
sc.render.use_border=True;sc.render.use_crop_to_border=True
sc.render.border_min_x=.445;sc.render.border_max_x=.893;sc.render.border_min_y=.036;sc.render.border_max_y=.785
sc.cycles.samples=10
sc.render.filepath=root+'/test.png'
bpy.ops.render.render(write_still=True)


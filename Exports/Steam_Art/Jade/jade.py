import bmesh
D=bpy.data.objects
s=D['Pie_Knight_Sword']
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
arm=D['Pie_Knight_Armature']
def curl(n,angle):
 b=arm.pose.bones['mixamorig:RightHandIndex'+str(n)]
 world=arm.matrix_world@b.matrix
 t=Matrix.Translation(world.translation)
 axis=s.matrix_world.to_3x3()@Vector((0,0,1))
 b.matrix=arm.matrix_world.inverted()@t@Matrix.Rotation(math.radians(angle),4,axis)@t.inverted()@world
 bpy.context.view_layer.update()
curl(1,-21)
curl(2,-68)
curl(3,-41)


m=D['Pie_Knight_Helmet'].data.materials[0].copy()
m.name='Knight | clover green'
for name in ['Helmet','Chest_Piece','Bracer','Boots']:D['Pie_Knight_'+name].data.materials[0]=m
nt=m.node_tree
def node(n,x,y):
    o=nt.nodes.new('ShaderNode'+n);o.location=(x,y);return o
def wire(a,b):nt.links.new(a,b)
b=nt.nodes.get('Principled BSDF')
src=b.inputs['Base Color'].links[0].from_socket
x,y=b.location
sp=node('SeparateColor',x-950,y+640);wire(src,sp.inputs[0])
def mathnode(op,i,j,x,y):
    n=node('Math',x,y);n.operation=op
    for k,a in enumerate([i,j]):
        if type(a)==float:n.inputs[k].default_value=a
        else:wire(a,n.inputs[k])
    return n.outputs[0]
other=mathnode('MAXIMUM',sp.outputs[0],sp.outputs[2],x-750,y+680)
green=mathnode('SUBTRACT',sp.outputs[1],other,x-550,y+650)
mask=mathnode('MULTIPLY',green,24.,x-350,y+650);mask.node.use_clamp=True
light=node('MixRGB',x-350,y+320);light.blend_type='ADD'
wire(mask,light.inputs[0]);wire(src,light.inputs[1]);light.inputs[2].default_value=(.012,.12,.003,1)
boost=node('MixRGB',x-170,y+180);boost.blend_type='MULTIPLY'
wire(mask,boost.inputs[0]);wire(light.outputs[0],boost.inputs[1]);boost.inputs[2].default_value=(1.3,1.55,1.12,1)
wire(boost.outputs[0],b.inputs['Base Color'])
emit=node('MixRGB',x-120,y+400);emit.blend_type='ADD'
wire(mask,emit.inputs[0]);wire(src,emit.inputs[1]);emit.inputs[2].default_value=(.012,.12,.003,1)
wire(emit.outputs[0],b.inputs['Emission Color'])
amp=b.inputs['Emission Strength'].links[0].from_socket
wire(mathnode('ADD',amp,mathnode('MULTIPLY',mask,.105,x-120,y+740),x+90,y+680),b.inputs['Emission Strength'])



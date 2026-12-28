import bpy,sys,os
D=bpy.data.objects
s=D['Pie_Knight_Sword']
sc=bpy.context.scene
root=os.path.dirname(os.path.abspath(__file__))
p=bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX';p.get_devices()
for d in p.devices:d.use=d.type=='OPTIX'
for v in s.data.vertices:
    z=v.co.z
    if z>.3215:
        t=min(1,(z-.3215)/.014)
        v.co.z=.3215+(min(z,.42)-.3215)*.51+max(z-.42,0)*.71
        v.co.y*=1-.24*t
        v.co.x-=.025*t
s.data.update()
final='final' in sys.argv
sc.cycles.samples=32 if final else 6
sc.render.resolution_x,sc.render.resolution_y=(1920,1080) if final else (1152,648)
def shot(n):
    sc.render.filepath=os.path.join(root,n+'.png')
    if final:
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,n+'.blend'),copy=True,relative_remap=True)
    else:
        sc.render.use_border=True;sc.render.use_crop_to_border=True
        sc.render.border_min_x=.426;sc.render.border_max_x=.91;sc.render.border_min_y=.02;sc.render.border_max_y=.81
        sc.render.filepath=os.path.join(root,n+'-test.png')
    bpy.ops.render.render(write_still=True)
shot('Original-Green')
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
shot('Clover-Green')


import bpy,os
from mathutils import Matrix,Vector
sc=bpy.context.scene
p=bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX';p.get_devices()
for d in p.devices:d.use=d.type=='OPTIX'
ob=bpy.data.objects['429 | Clover title - camera layer']
ob.data.materials[0].node_tree.nodes.get('Principled BSDF').inputs['Emission Strength'].default_value=2.05
cam=sc.camera
tr,br,bl,tl=cam.data.view_frame(scene=sc)
v=tl+(tr-tl)*.2224+(bl-tl)*.7628
ob.matrix_world=cam.matrix_world@Matrix.Translation(v*.14/abs(v.z))@Matrix.Scale(.4075*.14*(tr-tl).length/abs(v.z),4)@Matrix.Diagonal((1,.5,1,1))
bpy.context.view_layer.update()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath('Steam_Images/Showdown-Cackle/Steam_Art_Showdown.blend'))
sc.render.resolution_x,sc.render.resolution_y=1920,1080
sc.cycles.samples=36
sc.render.filepath=os.path.abspath('Steam_Images/Showdown-Cackle/429-Showdown-HD.png')
bpy.ops.render.render(write_still=True)


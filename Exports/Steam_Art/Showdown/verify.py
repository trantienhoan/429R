import bpy,os
sc=bpy.context.scene
bad=[i.name for i in bpy.data.images if i.source=='FILE' and not i.packed_file]
print('UNPACKED',bad,flush=True)
print('CAMERA',sc.camera.name,flush=True)
for o in sc.objects:
    if o.name.startswith(('Snowman_Head','Pie_Knight_Chest','429 | Clover title','Spider_Snow','Cockroach_Snow','Bee_Snow','Pumpkin_Tree')):
        print('CAST',o.name,o.hide_render,flush=True)
sc.render.resolution_percentage=48
sc.cycles.samples=5
p=bpy.context.preferences.addons['cycles'].preferences
p.compute_device_type='OPTIX';p.get_devices()
for d in p.devices:d.use=d.type=='OPTIX'
sc.render.filepath=os.path.abspath('Exports/Steam_Art/Showdown/Reopen.png')
bpy.ops.render.render(write_still=True)

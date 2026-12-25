# the game's roach in key frames, to see what the lids and wings do
import bpy; from mathutils import Vector
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/bee1/'; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Bee_Enemy_NEW.blend'); s=bpy.context.scene; ar=bpy.data.objects['bee_smol_armature']
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!='bee_smol': o.hide_render=True
o=bpy.data.objects['bee_smol']; o.hide_render=False
stage(); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.lens=50; s.render.resolution_x=s.render.resolution_y=420; s.eevee.taa_render_samples=4
ad=ar.animation_data
try: ad.use_tweak_mode=False
except Exception: pass
for t in ad.nla_tracks: t.mute=True
for i,(a,f) in enumerate((('Bee_Idle',120),('Bee_Fly',40),('Bee_Attack',420),('Bee_Attack',432),('Bee_Alert',300),('Bee_Walk',230),('Bee_Hit',10),('Bee_Wings_Off',620),('Bee_Wings_Off',655),('Bee_Ground_Attack',575),('Bee_Ground_Alert',690),('Bee_Death',390))):
    ac=bpy.data.actions[a]; ad.action=ac
    try: ad.action_slot=ac.slots[0]
    except Exception: pass
    s.frame_set(f); c=Vector((0,.05,.2)); d=Vector((.8,-1,.45)).normalized(); cam.location=c+d*1.9; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); s.render.filepath=D+f'o_{i}.png'; bpy.ops.render.render(write_still=True)

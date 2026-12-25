# the game's roach in key frames, to see what the lids and wings do
import bpy; from mathutils import Vector
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/roach/'; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Cockroach_Enemy_NEW.blend'); s=bpy.context.scene; ar=bpy.data.objects['Cockroach_Smol_Armature']
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!='Cockroach_Smol': o.hide_render=True
o=bpy.data.objects['Cockroach_Smol']; o.hide_render=False
stage(); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.lens=50; s.render.resolution_x=s.render.resolution_y=420; s.eevee.taa_render_samples=4
ad=ar.animation_data
try: ad.use_tweak_mode=False
except Exception: pass
for t in ad.nla_tracks: t.mute=True
for i,(a,f) in enumerate((('Cockroach_Idle.001',30),('Cockroach_Alert.001',300),('Cockroach_Attack.001',430),('Cockroach_Attack_Leap',35),('Cockroach_Attack_2',30),('Cockroach_Run_2.001',10),('Cockroach_Hit.001',10),('Cockroach_Death.001',415))):
    ac=bpy.data.actions[a]; ad.action=ac
    try: ad.action_slot=ac.slots[0]
    except Exception: pass
    s.frame_set(f); c=ar.matrix_world@ar.pose.bones['Spine'].head+Vector((0,.08,0)); d=Vector((.8,-1,.45)).normalized(); cam.location=c+d*1.25; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); s.render.filepath=D+f'o_{i}.png'; bpy.ops.render.render(write_still=True)

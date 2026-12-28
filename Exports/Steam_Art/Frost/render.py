import os,sys,bpy
root=os.path.dirname(os.path.abspath(__file__))
v6=os.path.join(root,'..','v6','render_user_v6.py')

__file__=v6
exec(open(v6,encoding='utf8').read().split('OUT = os.path.join(HERE, "..", "renders_v6"')[0])
print('HEAD',_HD,_KN,'FACE',FACE_USER,'DIR',_d,flush=True)
print('MISSING',[i.name for i in bpy.data.images if i.source=='FILE' and not i.packed_file and not os.path.exists(bpy.path.abspath(i.filepath))],flush=True)

for im in bpy.data.images:
    if im.name.startswith('Xmas_Palette') and not im.packed_file:
        im.filepath=os.path.abspath(os.path.join(root,'../../../Assets/Themes/Christmas/Textures/Xmas_Palette.png'))
        im.reload()
shots={
'Header':(920,430,(-.22,.95,.135),(.04,0,.35),25,(.155,.26)),
'Main':(1232,706,(-.22,.98,.15),(.036,0,.35),26,(.171,.278)),
'Small':(462,174,(-.22,.95,.15),(.04,0,.28),27,None),
'Vertical':(748,896,(-.24,1.19,.125),(-.185,0,.382),35,(.455,.202)),
'Library':(600,900,(-.24,1.24,.125),(-.203,0,.362),36,(.445,.21)),
'Hero':(3840,1240,(-.22,1.12,.13),(.16,0,.352),20.5,(.238,.283)),
'Icon':(512,512,_HD+_d*.75+Vector((0,0,.06)),_HD+Vector((0,0,.072)),72,None)}
from bpy_extras.object_utils import world_to_camera_view as project_pt
for o in SC.objects:
    if o.name.startswith(HIDE_MAIN) or 'Logos' in [c.name for c in o.users_collection]:o.hide_render=True
for n in BOSS_PARTS:
    if bpy.data.objects[n].type=='LIGHT':bpy.data.objects[n].data.energy*=2.35
SC.view_settings.exposure+=.32
for name,(w,h,loc,tgt,lens,xy) in shots.items():
    if name not in ARGS and 'all' not in ARGS: continue
    cam=cam_look('CAM_Frost_'+name,loc,tgt,lens,w,h,fit='VERTICAL' if h>w else 'HORIZONTAL')
    upd()
    SC.camera=cam
    r=SC.render
    r.resolution_x,r.resolution_y,r.resolution_percentage=w,h,100
    restore_moon()
    BOSS.hide_render=name in ('Small','Icon')
    if xy:
        tr,br,bl,tl=cam.data.view_frame(scene=SC)
        d=cam.matrix_world.to_3x3() @ (tl+(tr-tl)*xy[0]+(bl-tl)*xy[1])
        face=cam.location+d*((FACE_USER.y-cam.location.y)/d.y)
        for n in BOSS_PARTS:
            bpy.data.objects[n].matrix_world=Matrix.Translation(face)@Matrix.Rotation(-.52 if h>w else 0,4,'Z')@Matrix.Translation(-FACE_USER)@BOSS_HOME[n]
        moon_to(d.normalized()+cam.matrix_world.col[0].xyz*(.24 if h>w else .14),scale=1.65,origin=cam.location)
    if name=='Icon':
        cam.data.dof.use_dof=True
        cam.data.dof.focus_distance=.66
        cam.data.dof.aperture_fstop=3.8
    upd()
    r.image_settings.file_format='PNG'
    r.image_settings.color_mode='RGB'
    r.film_transparent=False
    r.filepath=os.path.join(root,('raw' if 'final' in ARGS else 'preview'),name+'.png')
    SC.cycles.samples=(16 if name=='Hero' else 32) if 'final' in ARGS else 6
    if 'final' not in ARGS:r.resolution_percentage=min(100,int(90000/max(w,h)))
    if name=='Header' and 'final' in ARGS:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Frost.blend'),copy=True,relative_remap=True)
    bpy.ops.render.render(write_still=True)



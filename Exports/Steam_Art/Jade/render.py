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
pose=open(root+'/../Encore/pose.py').read()
exec(pose.split('def ball(')[0])
exec("rotw('LeftArm',Y,-39)"+pose.split("rotw('LeftArm',Y,-39)")[1].replace('move(2684,3148,Z*.125-R*.04)',''))
_HD=head_w('Head')
exec(open(root+'/cast.py').read())
exec(open(root+'/jade.py').read(),globals().copy())
shots={
'Header':(920,430,(-.22,.95,.135),(.05,0,.448),22,(.146,.275)),
'Main':(1232,706,(-.22,.98,.15),(.047,0,.45),24,(.155,.276)),
'Small':(462,174,(-.22,.95,.15),(.062,0,.445),25,None),
'Vertical':(748,896,(-.24,1.19,.125),(-.185,0,.474),33,(.34,.213)),
'Library':(600,900,(-.24,1.24,.125),(-.203,0,.47),35,(.34,.213)),
'Hero':(3840,1240,(-.22,1.12,.13),(.13,0,.435),16.5,(.19,.32)),
'Icon':(512,512,_HD+_d*.75+Vector((0,0,.06)),_HD+Vector((0,0,.072)),66,None)}
from bpy_extras.object_utils import world_to_camera_view as project_pt
for o in SC.objects:
    if o.name.startswith(HIDE_MAIN) or 'Logos' in [c.name for c in o.users_collection]:o.hide_render=True
for n in BOSS_PARTS:
    if bpy.data.objects[n].type=='LIGHT':bpy.data.objects[n].data.energy*=2.35
SC.view_settings.exposure+=.32
for name,(w,h,loc,tgt,lens,xy) in shots.items():
    if name not in ARGS and 'all' not in ARGS: continue
    cam=cam_look('CAM_Showdown_'+name,loc,tgt,lens,w,h,fit='VERTICAL' if h>w else 'HORIZONTAL')
    upd()
    SC.camera=cam
    r=SC.render
    r.resolution_x,r.resolution_y,r.resolution_percentage=w,h,100
    restore_moon()
    BOSS.hide_render=True
    for child in BOSS.children:child.hide_render=BOSS.hide_render
    if xy:
        tr,br,bl,tl=cam.data.view_frame(scene=SC)
        d=cam.matrix_world.to_3x3() @ (tl+(tr-tl)*xy[0]+(bl-tl)*xy[1])
        face=cam.location+d*((FACE_USER.y-cam.location.y)/d.y)
        for n in BOSS_PARTS:
            bpy.data.objects[n].matrix_world=Matrix.Translation(face)@Matrix.Rotation(-.48 if h>w else -.05,4,'Z')@Matrix.Translation(-FACE_USER)@BOSS_HOME[n]
        moon_to(d.normalized()+cam.matrix_world.col[0].xyz*(-.09 if h>w else -.077),scale=1.65,origin=cam.location)
    layout(cam,w,h,name)
    if name=='Icon':
        cam.data.dof.use_dof=True
        cam.data.dof.focus_distance=.66
        cam.data.dof.aperture_fstop=3.8
    upd()
    r.image_settings.file_format='PNG'
    r.image_settings.color_mode='RGB'
    r.film_transparent=False
    r.filepath=os.path.join(root,('raw' if 'final' in ARGS else 'preview'),name+'.png')
    SC.cycles.samples=(22 if name=='Hero' else 48) if 'final' in ARGS else 6
    if 'final' not in ARGS:r.resolution_percentage=min(100,int(90000/max(w,h)))
    if False:
        titleplane=title()
        upd()
        SC.render.filepath='//Main-Title.png'
        for im in list(D.images):
            if im.source=='FILE' and not im.packed_file and not os.path.isfile(bpy.path.abspath(im.filepath)):
                refs=[i for i in D.images if i!=im and os.path.basename(i.filepath)==os.path.basename(im.filepath) and (i.packed_file or os.path.isfile(bpy.path.abspath(i.filepath)))]
                if refs:im.user_remap(refs[0])
                D.images.remove(im)
        bpy.ops.file.pack_all()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(root,'Steam_Art_Showdown.blend'),copy=True,relative_remap=True)
        titleplane.hide_render=True
        r.filepath=os.path.join(root,'raw',name+'.png')
    bpy.ops.render.render(write_still=True)












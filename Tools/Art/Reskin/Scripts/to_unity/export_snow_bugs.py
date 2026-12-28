"""Christmas bugs -> Unity: reads the meshes from 429_Reskin.blend (saved!), puts each on the game's own skeleton and
writes <Bug>_Snow.fbx and the mini bosses <Bug>_Snow_Boss.fbx (red) and <Bug>_Snow_Boss_Green.fbx (one mesh, slot 0 = body, slot 1 = face; no clips) + copies the 512 px textures.
Never saves a .blend. Run green_bodies.py first if a body picture changed. Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 30 New Snow Bugs, then 31 New Snow Mini Bosses.
  blender -b --factory-startup --python export_snow_bugs.py -- [out folder of the FBX files] [out folder of the textures]
  NAMES="Spider_Snow,Bee_Snow_Boss": only these. SRC=<file>: take the meshes from another .blend, e.g. a copy the open Blender
  wrote with bpy.data.libraries.write (the user's unsaved edits, without saving their file for them)."""
import bpy, sys, os, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE); import roach_jaws
HERE=os.path.dirname(os.path.abspath(__file__)); ART=os.path.normpath(os.path.join(HERE,'..','..')); REPO=os.path.normpath(os.path.join(ART,'..','..','..'))
a=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
OUT=a[0] if a else os.path.join(REPO,'Assets/Themes/Christmas/Models/Bugs'); TEX=a[1] if len(a)>1 else os.path.join(REPO,'Assets/Themes/Christmas/Textures/Bugs')
os.makedirs(OUT,exist_ok=True); os.makedirs(TEX,exist_ok=True)
ALL=[b+k for b in('Spider','Cockroach','Bee') for k in('_Snow','_Snow_Boss','_Snow_Boss_Green')]; SRC=os.environ.get('SRC') or os.path.join(ART,'429_Reskin.blend')
for n in [x for x in os.environ.get('NAMES','').split(',') if x] or ALL:
    bug=n.split('_')[0]
    bpy.ops.wm.open_mainfile(filepath=os.path.join(REPO,'Assets','Blender',bug+'_Enemy_NEW.blend'))
    ar=next(o for o in bpy.data.objects if o.type=='ARMATURE')
    if ar.animation_data: ar.animation_data_clear()
    ar.data.pose_position='REST'
    with bpy.data.libraries.load(SRC) as(src,to):
        assert n in src.meshes,(n,'is not in',SRC,'(saved?)'); to.meshes=[n,bug+'_Snow_Face']
    body,face=to.meshes; sc=bpy.context.scene
    for o in list(bpy.data.objects):
        if o is not ar: bpy.data.objects.remove(o)
    obs=[]
    for me in(body,face): o=bpy.data.objects.new(me.name,me.copy()); sc.collection.objects.link(o); obs.append(o)
    if bug=='Cockroach': print('##',n,'jaws out of the eyes:',roach_jaws.fix(obs[0]))
    miss={g.name for o in obs for g in o.vertex_groups if g.name not in ar.data.bones}; none=[len(o.vertex_groups) for o in obs]
    assert not miss and all(none),(n,'groups',none,'without a bone',miss)
    for c in list(ar.users_collection): c.hide_viewport=False
    if ar.name not in sc.collection.objects: sc.collection.objects.link(ar)
    ar.hide_set(False); ar.hide_viewport=False
    vl=bpy.context.view_layer; vl.update(); [o.select_set(False) for o in vl.objects]
    for o in obs: o.select_set(True)
    vl.objects.active=obs[0]; bpy.ops.object.join(); o=obs[0]; o.name=n; o.data.name=n
    o.parent=ar; m=o.modifiers.new('Armature','ARMATURE'); m.object=ar; ar.select_set(True); vl.update()
    print('##',n,len(o.data.vertices),'verts',[(s.name if s else None) for s in o.data.materials],[sum(p.material_index==k for p in o.data.polygons) for k in range(len(o.data.materials))],'groups',len(o.vertex_groups),'arm scale',ar.scale[:])
    f=os.path.join(OUT,n+'.fbx')
    bpy.ops.export_scene.fbx(filepath=f,use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=False,mesh_smooth_type='OFF')
    for k in('Body',) if '_Boss' in n else('Body','Body_Green','Faces'): shutil.copyfile(os.path.join(ART,'Textures',f'{n}_{k}.png'),os.path.join(TEX,f'{n}_{k}.png'))
    print('## wrote',f,os.path.getsize(f))

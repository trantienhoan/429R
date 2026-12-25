"""Christmas pumpkins -> Unity: the meshes Snow_* from 429_Reskin.blend (saved!) -> Models/Snowballs/New_Snow_Pumpkins.fbx,
and their 64 px picture. Never saves a .blend. Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 32 New Snow Pumpkins.
  blender -b --factory-startup --python export_snow_pumpkins.py      SRC=<file>: take them from another .blend (or several: a;b)"""
import bpy, bmesh, os, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); ART=os.path.normpath(os.path.join(HERE,'..','..')); REPO=os.path.normpath(os.path.join(ART,'..','..','..'))
SRC=os.environ.get('SRC') or os.path.join(ART,'429_Reskin.blend'); OUT=os.path.join(REPO,'Assets/Themes/Christmas/Models/Snowballs'); TEX=os.path.join(REPO,'Assets/Themes/Christmas/Textures/Snowballs')
N=['Snow_Ball','Snow_Ball_Face','Snow_Bowling','Snow_Bowling_Face','Snow_Fat_Upper','Snow_Fat_Below','Snow_Fat_Face','Snow_Mob_Head','Snow_Mob_Mouth','Snow_Mob_Face']
N+=[f'Snow_{s}_Piece_{i}' for s in ('Evil','Ball') for i in range(1,8)]+['Snow_Evil_Crack_Face','Snow_Ball_Crack_Face']      # the broken one (pieces.py)
bpy.ops.wm.read_factory_settings(use_empty=True)
meshes=[]; left=list(N)
for f in SRC.split(';'):
    with bpy.data.libraries.load(f) as(src,to): to.meshes=[n for n in left if n in src.meshes]
    meshes+=to.meshes; left=[n for n in left if n not in [m.name for m in to.meshes]]
assert not left,(left,'not in',SRC,'(saved?)')
for me in meshes:      # as triangles: Unity throws away a big many-sided face (the fat one's mouth floor was gone)
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm,faces=bm.faces[:],ngon_method='EAR_CLIP'); bm.to_mesh(me); bm.free()
    o=bpy.data.objects.new(me.name,me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
os.makedirs(OUT,exist_ok=True); os.makedirs(TEX,exist_ok=True); f=os.path.join(OUT,'New_Snow_Pumpkins.fbx')
bpy.ops.export_scene.fbx(filepath=f,use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,bake_anim=False)
shutil.copyfile(os.path.join(ART,'Textures','Snow_Pumpkins.png'),os.path.join(TEX,'Snow_Pumpkins.png')); print('## wrote',f,os.path.getsize(f))

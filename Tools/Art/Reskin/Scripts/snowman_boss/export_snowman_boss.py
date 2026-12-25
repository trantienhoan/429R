"""The Christmas snowman boss -> Unity: the meshes New_Snowman_* and New_Boss_Arm_Ball from 429_Reskin.blend (saved!) ->
Models/New_Snowman_Boss_Parts.fbx (there without the New_), and his two pictures. Never saves a .blend. Then in Unity: Tools > 429 Game > Theme > Christmas
Setup > 33 New Snowman Boss.
  blender -b --factory-startup --python export_snowman_boss.py      SRC=<file>: take them from another .blend; OUT=<folder>: write the
  model there instead of in Assets, to look first"""
import bpy, bmesh, os, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); ART=os.path.normpath(os.path.join(HERE,'..','..')); REPO=os.path.normpath(os.path.join(ART,'..','..','..'))
SRC=os.environ.get('SRC') or os.path.join(ART,'429_Reskin.blend'); OUT=os.environ.get('OUT') or os.path.join(REPO,'Assets/Themes/Christmas/Models'); TEX=os.path.join(REPO,'Assets/Themes/Christmas/Textures/Snowman_Boss')
N=['Snowman_'+n for n in('Base','Chest','Buttons','Collars','Light_Wire','Light_Bulbs','Shoulder.L','Shoulder.R','Elbow.L','Elbow.R','Fist.L','Fist.R','Head','Nose','Hat','Scarf','Face')]+['Boss_Arm_Ball']
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(SRC) as(src,to): lost=['New_'+n for n in N if 'New_'+n not in src.meshes]; to.meshes=['New_'+n for n in N if 'New_'+n in src.meshes]
assert not lost,(lost,'not in',SRC,'(saved?)'); tot=0
for me in to.meshes:      # as triangles: Unity throws away big many-sided faces
    bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm,faces=bm.faces[:],ngon_method='EAR_CLIP'); print('## tris',me.name,len(bm.faces)); bm.to_mesh(me); bm.free(); me.name=me.name[4:]
    o=bpy.data.objects.new(me.name,me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
os.makedirs(TEX,exist_ok=True); f=os.path.join(OUT,'New_Snowman_Boss_Parts.fbx')
bpy.ops.export_scene.fbx(filepath=f,use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,bake_anim=False)
for p in('Snowman_Boss.png','Snowman_Boss_Faces.png'): shutil.copyfile(os.path.join(ART,'Textures',p),os.path.join(TEX,p))
print('## wrote',f,os.path.getsize(f))

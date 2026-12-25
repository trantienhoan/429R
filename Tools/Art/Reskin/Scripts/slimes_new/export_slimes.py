"""The new slimes -> Unity's files: New_Flying_Slime.fbx and New_Giant_Slime.fbx (parts, hinges and names as in the user's old ones, so
they can take their places) and the picture they share. Never saves a .blend.
Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 35 New Slimes.
  blender -b --factory-startup --python export_slimes.py       from 429_Reskin.blend (saved!), meshes New_Slime_... / New_Giant_Slime_...
  SRC=<file>: from another .blend (model.py's Slimes.blend); OUT=<folder>: write there, to look first"""
import bpy, bmesh, os, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); ART=os.path.normpath(os.path.join(HERE,'..','..')); REPO=os.path.normpath(os.path.join(ART,'..','..','..'))
SRC=os.environ.get('SRC') or os.path.join(ART,'429_Reskin.blend'); OUT=os.environ.get('OUT') or os.path.join(ART,'Unity','Slimes'); os.makedirs(OUT,exist_ok=True)
AT=dict(Slime_Body=(0,0,0),Slime_Wing_L=(.1144,.0058,.0374),Slime_Wing_R=(-.1144,.0058,.0374),Giant_Slime_Below=(-.0174,.412,.1062),Giant_Slime_Upper=(-.0174,.412,.1062))
def send(names,out,root,**how):
    bpy.ops.wm.read_factory_settings(use_empty=True); own=os.path.basename(SRC)!='429_Reskin.blend'
    with bpy.data.libraries.load(SRC) as(src,to): want=[n if own else 'New_'+n for n in names]; lost=[n for n in want if n not in src.meshes]; to.meshes=[n for n in want if n in src.meshes]
    assert not lost,(lost,'not in',SRC,'(saved?)'); mat=bpy.data.materials.new('Flying_Slime'); C=bpy.context.scene.collection; r=None
    if root: r=bpy.data.objects.new(root,None); C.objects.link(r); r.select_set(True)
    for n,me in zip(names,to.meshes):
        me.name=n; me.materials.clear(); me.materials.append(mat); assert len(me.uv_layers)==2 and all(len(p.vertices)==3 for p in me.polygons),(n,'needs its two UV maps, and triangles')
        o=bpy.data.objects.new(n,me); o.location=AT[n]; C.objects.link(o); o.select_set(True); o.parent=r; print('## ',n,len(me.polygons),'tris')
    f=os.path.join(OUT,out); bpy.ops.export_scene.fbx(filepath=f,use_selection=True,object_types={'EMPTY','MESH'},add_leaf_bones=False,bake_anim=False,use_mesh_modifiers=False,mesh_smooth_type='OFF',axis_forward='-Z',axis_up='Y',path_mode='AUTO',use_custom_props=False,**how); print('## wrote',f,os.path.getsize(f))
send(['Slime_Body','Slime_Wing_L','Slime_Wing_R'],'New_Flying_Slime.fbx','Flying_Slime',apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True)
send(['Giant_Slime_Below','Giant_Slime_Upper'],'New_Giant_Slime.fbx',None,apply_unit_scale=True,apply_scale_options='FBX_SCALE_NONE',bake_space_transform=True)
for t in('Slimes_Paint.png','Slimes_Glow.png'): s=os.path.join(ART,'Textures',t); (shutil.copyfile(s,os.path.join(OUT,t)) if os.path.exists(s) else print('## no',s))

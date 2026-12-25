"""The other Christmas props -> Unity: the meshes Snow_Plain, Snow_Round, Snow_Boulder, Snow_Candle, Snow_Music, Snow_Sack and Snow_Giant
(whole and in pieces) from 429_Reskin.blend (saved!) -> Models/Snowballs/New_Snow_Props.fbx, and their 64 px picture; the bridge's thin
snowman (THIN, from snowman_boss/model.py before he got chubby) -> Models/New_Bridge_Snowman_Parts.fbx, without feet (user, 2026-12-25:
"remove his legs"). Never saves a .blend.
Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 34 New Snow Props.
  blender -b --factory-startup --python export_snow_props.py      SRC=<file>: take the props from another .blend (SRC=no: leave them);
  THIN=<file>: him too; OUT=<folder>: write there instead of in Assets, to look first"""
import bpy, bmesh, os, shutil
HERE=os.path.dirname(os.path.abspath(__file__)); ART=os.path.normpath(os.path.join(HERE,'..','..')); REPO=os.path.normpath(os.path.join(ART,'..','..','..'))
SRC=os.environ.get('SRC') or os.path.join(ART,'429_Reskin.blend'); THIN=os.environ.get('THIN'); OUT=os.environ.get('OUT') or os.path.join(REPO,'Assets/Themes/Christmas/Models'); TEX=os.path.join(REPO,'Assets/Themes/Christmas/Textures/Snowballs')
N=['Snow_Plain','Snow_Plain_Growing','Snow_Round','Snow_Boulder','Snow_Candle_Bowl','Snow_Music_Player','Snow_Music_Player_Face','Snow_Sack','Snow_Giant_Head','Snow_Giant_Jaw','Snow_Giant_Eyes']
N+=[f'Snow_{p}_Piece_{i}' for p,k in(('Plain',7),('Boulder',7),('Candle',3),('Music',11),('Sack',5)) for i in range(1,k+1)]
B=['New_Snowman_'+n for n in('Base','Waist','Chest','Buttons','Collars','Light_Wire','Light_Bulbs','Shoulder.L','Shoulder.R','Elbow.L','Elbow.R','Fist.L','Fist.R','Head','Nose','Hat','Scarf','Face')]
def no_feet(bm):      # his base is one big snowball and two loose stones, the feet: only the ball stays
    left=set(bm.verts); parts=[]
    while left:
        todo=[left.pop()]; part=set(todo)
        while todo:
            for e in todo.pop().link_edges:
                for v in e.verts:
                    if v in left: left.remove(v); part.add(v); todo.append(v)
        parts.append(part)
    parts.sort(key=len); assert len(parts)==3 and len(parts[0])==len(parts[1])<len(parts[2]),('his base looks different:',[len(p) for p in parts])
    bmesh.ops.delete(bm,geom=[v for p in parts[:2] for v in p],context='VERTS'); assert all(e.is_manifold for e in bm.edges),'a hole in his base'
def send(blend,names,out,cut=''):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(blend) as(src,to): lost=[n for n in names if n not in src.meshes]; extra=[n for n in src.meshes if cut and n.startswith(cut) and n not in names]; to.meshes=[n for n in names if n in src.meshes]
    assert not lost,(lost,'not in',blend,'(saved?)'); extra and print('## not sent:',extra); tot=0
    for me in to.meshes:      # as triangles: Unity throws away big many-sided faces
        bm=bmesh.new(); bm.from_mesh(me)
        if me.name=='New_Snowman_Base' and out.startswith('New_Bridge'): no_feet(bm)
        bmesh.ops.triangulate(bm,faces=bm.faces[:],ngon_method='EAR_CLIP'); print('## tris',me.name,len(bm.faces)); bm.to_mesh(me); bm.free(); me.name=me.name[len(cut):] if cut else me.name
        o=bpy.data.objects.new(me.name,me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
    f=os.path.join(OUT,out); bpy.ops.export_scene.fbx(filepath=f,use_selection=True,object_types={'MESH'},apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',use_mesh_modifiers=False,bake_anim=False); print('## wrote',f,os.path.getsize(f))
if SRC!='no': os.makedirs(TEX,exist_ok=True); send(SRC,N,'Snowballs/New_Snow_Props.fbx'); shutil.copyfile(os.path.join(ART,'Textures','Snow_Props.png'),os.path.join(TEX,'Snow_Props.png'))
if THIN: send(THIN,B,'New_Bridge_Snowman_Parts.fbx','New_')

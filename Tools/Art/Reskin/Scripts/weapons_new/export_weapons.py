"""The new pan, bow and arrow -> Unity: the meshes New_Frying_Pan, New_Magic_Bow and New_Light_Arrow from 429_Reskin.blend (saved!) ->
Tools/Art/Reskin/Unity/Weapons/New_Weapons.fbx, with the pan snapped in two for its break (New_Frying_Pan_Break_0 = handle and ring,
_1 = the bowl; cut at .255, where the old one broke), and their small picture. Never saves a .blend.
Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 39 New Pan, Bow and Arrow.
  blender -b --factory-startup --python export_weapons.py          SRC=<file>: take the meshes from another .blend"""
import bpy, bmesh, math, os, shutil
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.normpath(os.path.join(HERE, '..', '..')); OUT = os.path.join(ART, 'Unity', 'Weapons'); SRC = os.environ.get('SRC') or os.path.join(ART, '429_Reskin.blend')
N = ['New_Frying_Pan', 'New_Magic_Bow', 'New_Light_Arrow']; os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(SRC) as (src, to): lost = [n for n in N if n not in src.meshes]; to.meshes = [n for n in N if n in src.meshes]
assert not lost, (lost, 'not in', SRC, '(saved?)')
def send(me):
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:], ngon_method='EAR_CLIP'); P = [v.co for v in b.verts]
    print('##', me.name, 'tris', len(b.faces), 'lo', [round(min(p[k] for p in P), 3) for k in range(3)], 'hi', [round(max(p[k] for p in P), 3) for k in range(3)]); b.to_mesh(me); b.free()
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
for i in (0, 1):      # a slanted snap through the handle; the break shows lighter metal
    me = bpy.data.meshes['New_Frying_Pan'].copy(); me.name = f'New_Frying_Pan_Break_{i}'; b = bmesh.new(); b.from_mesh(me); uv = b.loops.layers.uv.active
    cut = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], dist=1e-5, plane_co=(0, 0, .255), plane_no=(0, math.sin(.42), math.cos(.42)), clear_outer=i == 0, clear_inner=i == 1)
    rim = [e for e in cut['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]; caps = bmesh.ops.contextual_create(b, geom=rim)['faces']; assert len(caps) == 1, ('the cut', len(rim), len(caps))
    caps[0].normal_update(); s = 1 if i == 0 else -1
    if caps[0].normal.z * s < 0: caps[0].normal_flip()
    for l in caps[0].loops: l[uv].uv = (.90, (4 * 8 + 4) / 64)      # the light end of the pan's floor row
    assert all(e.is_manifold for e in b.edges); b.to_mesh(me); b.free(); send(me)
for n in N: send(bpy.data.meshes[n])
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'New_Weapons.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=True, use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
shutil.copyfile(os.path.join(ART, 'Textures', 'New_Weapons.png'), os.path.join(OUT, 'New_Weapons.png')); print('## out', os.listdir(OUT))

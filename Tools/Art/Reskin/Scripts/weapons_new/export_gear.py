"""The new wooden sword and shield -> Unity: the meshes New_Wooden_Sword and New_Wooden_Shield from 429_Reskin.blend (saved!) ->
Tools/Art/Reskin/Unity/Weapons/New_Wooden_Gear.fbx, each also snapped in two for its break (.._Break_0 and _1; wood shows where it broke),
and their small picture. Never saves a .blend.
Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 46 New Wooden Sword And Shield.
  blender -b --factory-startup --python export_gear.py          SRC=<file>: take the meshes from another .blend"""
import bpy, bmesh, math, os, shutil
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.normpath(os.path.join(HERE, '..', '..')); OUT = os.path.join(ART, 'Unity', 'Weapons'); SRC = os.environ.get('SRC') or os.path.join(ART, '429_Reskin.blend')
# Where each breaks: a point of the cut and its direction. The sword across the blade as the old one, the shield from top to bottom, a bit slanted.
CUTS = {'New_Wooden_Sword': ((0, 0, -.262), (0, .30, 1)), 'New_Wooden_Shield': ((0, 0, 0), (0, 1, .18))}
os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(SRC) as (src, to): lost = [n for n in CUTS if n not in src.meshes]; to.meshes = [n for n in CUTS if n in src.meshes]
assert not lost, (lost, 'not in', SRC, '(saved?)')
def send(me):
    b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:], ngon_method='EAR_CLIP'); P = [v.co for v in b.verts]
    print('##', me.name, 'tris', len(b.faces), 'lo', [round(min(p[k] for p in P), 3) for k in range(3)], 'hi', [round(max(p[k] for p in P), 3) for k in range(3)]); b.to_mesh(me); b.free()
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
def chains(edges):
    """The cut's edges as rows of points; a part that is open at a hidden side gives an open row, which the cap closes."""
    near = {}
    for e in edges:
        for v in e.verts: near.setdefault(v, []).append(e)
    left = set(edges); out = []
    while left:
        start = next((v for v, es in near.items() if sum(e in left for e in es) == 1), None) or next(iter(left)).verts[0]; row = [start]; v = start
        while True:
            e = next((e for e in near[v] if e in left), None)
            if e is None: break
            left.discard(e); v = e.other_vert(v)
            if v is start: break
            row.append(v)
        if len(row) > 2: out.append(row)
    return out
for n, (co, no) in CUTS.items():
    for i in (0, 1):
        me = bpy.data.meshes[n].copy(); me.name = f'{n}_Break_{i}'; b = bmesh.new(); b.from_mesh(me); uv = b.loops.layers.uv.active; d = Vector(no).normalized()
        if n.endswith('Sword'): d = -d                    # piece 0 = the hilt, as the old one
        cut = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], dist=1e-6, plane_co=co, plane_no=d, clear_outer=i == 0, clear_inner=i == 1); want = d if i == 0 else -d; caps = 0
        for row in chains([e for e in cut['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]):
            f = b.faces.new([b.verts.new(v.co) for v in row]); f.normal_update(); caps += 1; f.smooth = False
            if f.normal.dot(want) < 0: f.normal_flip()
            thick = (max(v.co.x for v in row) + min(v.co.x for v in row)) / 2
            for l in f.loops: l[uv].uv = (.80 - 3 * abs(l.vert.co.x - thick), (5 * 8 + 4) / 64)      # the wood row, its light end
        b.to_mesh(me); b.free(); print('##', me.name, 'caps', caps); send(me)
for n in CUTS: send(bpy.data.meshes[n])
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'New_Wooden_Gear.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=True, use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
shutil.copyfile(os.path.join(ART, 'Textures', 'New_Wooden_Gear.png'), os.path.join(OUT, 'New_Wooden_Gear.png')); print('## out', sorted(os.listdir(OUT)))
# LOOK=<png>: a picture of the pieces, pulled apart
if os.environ.get('LOOK'):
    from mathutils import Matrix
    sc = bpy.context.scene; ma = bpy.data.materials.new('L'); ma.use_nodes = True; t = ma.node_tree; p = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED'); im = t.nodes.new('ShaderNodeTexImage'); im.image = bpy.data.images.load(os.path.join(ART, 'Textures', 'New_Wooden_Gear.png')); t.links.new(im.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .88; ma.use_backface_culling = True
    for o in list(sc.collection.objects): sc.collection.objects.unlink(o)
    for k, (n, x) in enumerate((('New_Wooden_Sword_Break_0', -.75), ('New_Wooden_Sword_Break_1', -.75), ('New_Wooden_Shield_Break_0', 0), ('New_Wooden_Shield_Break_1', .32), ('New_Wooden_Shield_Break_0', .95), ('New_Wooden_Shield_Break_1', .70))):
        me = bpy.data.meshes[n]; me.materials.clear(); me.materials.append(ma); o = bpy.data.objects.new('L%d' % k, me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation((x, 0, (-.06 if k == 1 else .17 if k == 0 else 0))) @ Matrix.Rotation(math.radians(8), 4, 'X') @ Matrix.Rotation(math.radians(125 if k > 3 else (-55 if k % 2 == 0 else -125)), 4, 'Z')
    s = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); s.data.energy = 3.; s.rotation_euler = (math.radians(48), 0, math.radians(-28)); sc.collection.objects.link(s); w = bpy.data.worlds.new('W'); w.use_nodes = True; bg = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); bg.inputs[0].default_value = (.16, .17, .23, 1); sc.world = w
    c = bpy.data.objects.new('C', bpy.data.cameras.new('C')); c.data.type = 'ORTHO'; c.data.ortho_scale = 2.5; c.location = (.05, -10, 0); c.rotation_euler = (math.pi / 2, 0, 0); sc.collection.objects.link(c); sc.camera = c; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 1500, 560; sc.render.filepath = os.environ['LOOK']; bpy.ops.render.render(write_still=True)

"""The Knight's cup and candles -> Unity: Tools/Art/Reskin/Unity/Props/New_Cup_And_Candles.fbx (the four, and the cup in four pieces with the
wood showing where it broke) and their picture. Also saves the four beside each other as an editable New_Cup_And_Candles.blend, once: it is
never written over (delete it yourself to have it made again).
  blender -b --factory-startup --python export.py
Then in Unity: Tools > 429 Game > Items > Cup And Candles > 1 New Look On."""
import os, shutil
exec(open(os.path.dirname(os.path.abspath(__file__)) + '/model.py', encoding='utf-8').read())
OUT = ART + '/Unity/Props'; BLEND = ART + '/New_Cup_And_Candles.blend'; os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); M = build_all()
def rows(edges):
    """The cut's edges as rows of points."""
    near = {}; left = set(edges); out = []
    for e in edges:
        for v in e.verts: near.setdefault(v, []).append(e)
    while left:
        v0 = next((v for v, es in near.items() if sum(e in left for e in es) == 1), None) or next(iter(left)).verts[0]; r = [v0]; v = v0
        while True:
            e = next((e for e in near[v] if e in left), None)
            if e is None: break
            left.discard(e); v = e.other_vert(v)
            if v is v0: break
            r.append(v)
        if len(r) > 2: out.append(r)
    return out
def wedge(me, a0, a1, name):
    """The part of the cup between two directions from its middle (degrees, less than half a turn)."""
    q = me.copy(); q.name = name; b = bmesh.new(); b.from_mesh(q); uv = b.loops.layers.uv.active; caps = 0
    for a, s in ((a0, 1), (a1, -1)):
        d = Vector((-math.sin(math.radians(a)), math.cos(math.radians(a)), 0)) * s      # to the side that stays
        cut = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], dist=1e-6, plane_co=(0, 0, 0), plane_no=d, clear_inner=True)
        for r in rows([e for e in cut['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]):
            f = b.faces.new([b.verts.new(v.co) for v in r]); f.normal_update(); f.smooth = False; caps += 1
            if f.normal.dot(d) > 0: f.normal_flip()
            for l in f.loops: h = l.vert.co.z / CUP_H; l[uv].uv = (.66 + .22 * h, (NAMES.index('wood') * ROW + ROW / 2) / PX)
    bmesh.ops.triangulate(b, faces=b.faces[:], ngon_method='EAR_CLIP'); bmesh.ops.dissolve_degenerate(b, dist=1e-6, edges=b.edges[:])
    P = [v.co for v in b.verts]; mid = Vector([(min(p[k] for p in P) + max(p[k] for p in P)) / 2 for k in range(3)])
    b.to_mesh(q); b.free(); print('##', name, 'caps', caps, 'tris', len(q.polygons), 'middle', [round(x, 4) for x in mid]); return q
A = (144, 250, 334, 421, 504); pieces = [wedge(M['Wood_Cup'], A[i], A[i + 1], 'New_Wood_Cup_Break_%d' % i) for i in range(4)]
if not os.path.exists(BLEND):
    for i, (n, me) in enumerate(M.items()): o = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(o); o.location = (min(i, 3) * .4, 0, 0)
    bpy.ops.file.make_paths_relative() if bpy.data.filepath else None; bpy.ops.wm.save_as_mainfile(filepath=BLEND, check_existing=False, copy=True)
    for o in list(bpy.context.scene.collection.objects): bpy.data.objects.remove(o)
# A candle's light hangs right over its own foot, and nothing casts a shadow there: the navy foot turned pink. So the way those faces say
# they look (their normals, not their shape) is turned: what is under the flame looks outwards, the wax a little up, into its light.
FLAMES = {'New_Candle_Land': (0, 0, .23), 'New_Candle_Land_2': (0, 0, .352), 'New_Candle_Hang': (0, -.205, .152)}
def shade(me, flame):
    uv = me.uv_layers.active.data; wax = NAMES.index('wax'); out = [None] * len(me.loops); n = [0, 0]
    for p in me.polygons:
        row = int(uv[p.loop_start].uv.y * PX / ROW); q = p.normal.copy(); c = p.center - Vector(flame)
        if c.z < 0 and row == wax:
            if q.z < .5: q = (Vector((q.x, q.y, 0)).normalized() * .95 + Vector((0, 0, .32))).normalized() if q.xy.length > .1 else q; n[0] += 1
        elif c.z < 0 and q.z > -.05:
            side = Vector((q.x, q.y, 0)) if q.xy.length > .25 else Vector((c.x, c.y, 0))
            if side.length < 1e-4: side = Vector((0, -1, 0))
            q = (side.normalized() + Vector((0, 0, -.06))).normalized(); n[1] += 1
        for l in p.loop_indices: out[l] = q
    me.normals_split_custom_set(out); print('##', me.name, 'wax faces', n[0], 'faces out of the light', n[1])
for me in list(M.values()) + pieces:
    if me in M.values(): b = bmesh.new(); b.from_mesh(me); bmesh.ops.triangulate(b, faces=b.faces[:], ngon_method='EAR_CLIP'); b.to_mesh(me); b.free()
    if me.name in FLAMES: shade(me, FLAMES[me.name])
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT + '/New_Cup_And_Candles.fbx', use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=True, use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP', embed_textures=False)
shutil.copyfile(SET_PNG, OUT + '/New_Cup_And_Candles.png'); print('## out', sorted(os.listdir(OUT)))
if os.environ.get('LOOK'):      # a picture of the broken cup
    sc = bpy.context.scene
    for o in list(sc.collection.objects): sc.collection.objects.unlink(o)
    from mathutils import Matrix
    for i, q in enumerate(pieces): o = bpy.data.objects.new('L%d' % i, q); sc.collection.objects.link(o); a = math.radians((A[i] + A[i + 1]) / 2); o.location = (math.cos(a) * .09, math.sin(a) * .09, 0); o2 = bpy.data.objects.new('K%d' % i, q); sc.collection.objects.link(o2); o2.matrix_world = Matrix.Translation((.55 + i * .3, 0, 0)) @ Matrix.Rotation(-a + math.radians(90 + 20), 4, 'Z')
    s = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); s.data.energy = 3.; s.rotation_euler = (math.radians(48), 0, math.radians(-28)); sc.collection.objects.link(s); w = bpy.data.worlds.new('W'); w.use_nodes = True; bg = next(x for x in w.node_tree.nodes if x.type == 'BACKGROUND'); bg.inputs[0].default_value = (.22, .25, .34, 1); sc.world = w
    c = bpy.data.objects.new('C', bpy.data.cameras.new('C')); c.data.type = 'ORTHO'; c.data.ortho_scale = 2.2; c.location = (.65, -5, 3.0); c.rotation_euler = (math.radians(61), 0, 0); sc.collection.objects.link(c); sc.camera = c; sc.view_settings.view_transform = 'Standard'
    sc.render.resolution_x, sc.render.resolution_y = 1500, 420; sc.render.filepath = os.environ['LOOK']; bpy.ops.render.render(write_still=True)

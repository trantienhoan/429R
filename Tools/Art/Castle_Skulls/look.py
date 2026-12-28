"""Castle skulls: the pictures. blender -b --factory-startup -P look.py -- outdir unity_dump.json   then   python sheets.py outdir
Every group before (Unity's own old meshes, from the dump, with their old textures) and after, from the same cameras and at the same scale."""
import bpy, json, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); ROOT = os.path.normpath(os.path.join(HERE, '..', '..', '..'))
from mathutils import Vector, Matrix
import model
from kit import u2b
OUT, DUMP = sys.argv[sys.argv.index('--') + 1:][:2]; OUT = os.path.join(OUT, 'cells'); os.makedirs(OUT, exist_ok=True); PX = 420
OLD = {k.split('#')[-1]: m for k, m in json.load(open(DUMP, encoding='utf-8-sig'))['meshes'].items()}
def skin(name, png, glow=0):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(ROOT, 'Assets', 'M_Textures', png), check_existing=True)
    nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85
    if glow: nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow
    return m
bedroom = lambda: skin('old bedroom', 'BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png', .13)
wood = lambda: skin('old wood', 'Combos/Wood_Stylize_Set_2/wood_stylize_furniture_albedo.png'); slime = lambda: skin('old slime', 'Flying_Slime/Giant_Slime_Base.png', .6)
def link(o): bpy.context.scene.collection.objects.link(o); o.hide_render = True; return o
def old(name, mats=None):
    m = OLD[name]; v, uv, nn = m['v'], m['uv'], m['n']; n = len(v) // 3; me = bpy.data.meshes.new('OLD ' + name); fs, mi = [], []
    for s, t in enumerate(m['tris']):
        for i in range(0, len(t), 3): fs.append((t[i], t[i + 2], t[i + 1])); mi.append(s)
    me.from_pydata([u2b(*v[i * 3:i * 3 + 3]) for i in range(n)], [], fs); l = me.uv_layers.new(name='UVMap').data
    for p, s in zip(me.polygons, mi):
        p.use_smooth = True
        for li in p.loop_indices: k = me.loops[li].vertex_index; l[li].uv = (uv[2 * k], uv[2 * k + 1])
    me.normals_split_custom_set_from_vertices([u2b(*nn[i * 3:i * 3 + 3]).normalized() for i in range(n)])
    for x in (mats or [bedroom(), slime()][:len(m['tris'])]): me.materials.append(x)
    for p, s in zip(me.polygons, mi): p.material_index = s
    return link(bpy.data.objects.new('OLD ' + name, me))
def light():
    s = bpy.context.scene
    for e in ('BLENDER_EEVEE', 'BLENDER_EEVEE_NEXT'):
        try: s.render.engine = e; break
        except TypeError: pass
    s.view_settings.view_transform = 'Standard'; s.eevee.taa_render_samples = 16; s.render.film_transparent = True
    w = bpy.data.worlds.new('w'); s.world = w; w.use_nodes = True; b = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); b.inputs[0].default_value = (.62, .66, .8, 1); b.inputs[1].default_value = .42
    for d, e, c in (((.55, .75, -.9), 2.1, (1, .96, .88)), ((-.9, .35, -.15), .55, (.75, .85, 1))):
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = e; l.color = c; l.angle = .15; o = bpy.data.objects.new('sun', l); s.collection.objects.link(o); o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler()
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(c); s.camera = c; c.data.type = 'ORTHO'; c.location = (0, -30, 0); c.rotation_euler = (math.radians(90), 0, 0); c.data.clip_end = 90; return s
def shoot(name, rows, views, px=PX):
    """rows: (object, turn that makes it face the camera, the object whose size and middle count)."""
    s = bpy.context.scene; tmp = []; R, C = len(rows), len(views)
    for r, (o, turn, ref) in enumerate(rows):
        vs = [v.co for v in ref.data.vertices]; lo, hi = [Vector([q(v[i] for v in vs) for i in range(3)]) for q in (min, max)]; c = (lo + hi) / 2; k = .78 / max(hi - lo)
        for q, (yaw, pitch) in enumerate(views):
            x = o.copy(); s.collection.objects.link(x); x.hide_render = False; tmp.append(x)
            x.matrix_world = Matrix.Translation((q - (C - 1) / 2, -(q % 2) * 3 - (r % 2) * 6, -(r - (R - 1) / 2))) @ Matrix.Rotation(math.radians(pitch), 4, 'X') @ Matrix.Rotation(math.radians(turn + yaw), 4, 'Z') @ Matrix.Scale(k, 4) @ Matrix.Translation(-c)
    s.camera.data.ortho_scale = max(R, C); s.render.resolution_x, s.render.resolution_y = C * px, R * px; s.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)
    for x in tmp: bpy.data.objects.remove(x)
def joined(parts):
    c = []
    for o, m in parts: q = link(bpy.data.objects.new('q', o.data.copy())); q.data.transform(m); c.append(q)
    bpy.ops.object.select_all(action='DESELECT')
    for q in c: q.hide_set(False); q.select_set(True)
    bpy.context.view_layer.objects.active = c[0]; bpy.ops.object.join(); return c[0]

bpy.ops.wm.read_factory_settings(use_empty=True); light(); new = {o.name.replace('Castle_Skull_', ''): o for o in model.everything()}
for o in new.values(): o.hide_render = True
TURN = {n.replace('Castle_Skull_', ''): -m[3] for n, m in model.MESHES.items()}; FRONT, THREE, SIDE, BACK, LOW = (0, 4), (32, 8), (-78, 5), (180, 10), (28, -55); V = [FRONT, THREE, SIDE, BACK, LOW]
def pair(group, names, olds, views=V):
    b = [old(n) for n in olds]; shoot(group + '_before', [(o, TURN[n], o) for o, n in zip(b, names)], views); shoot(group + '_after', [(new[n], TURN[n], o) for o, n in zip(b, names)], views)
pair('1_hats', ('Stuffs', 'Chaos'), ('Skull_Blue', 'Skull')); pair('2_loose', ('Chip', 'Grump'), ('Skull_2', 'Skull_3')); pair('3_candles', ('Candle', 'Curse', 'Curse_Big'), ('Skull_and_Candle', 'Skull_and_Candle', 'Skull_and_Candle_2'))
pair('4_neutral', ('Neutral',), ('Skull',)); pair('5_playground', ('Giant', 'Mini'), ('Giant_Skull', 'Giant_Skull_Mini'))
violet = link(new['Giant'].copy()); violet.data = violet.data.copy(); violet.data.materials[1] = violet.data.materials[0]; shoot('5_playground_violet_eyes', [(violet, 0, new['Giant'])], V)
# the masks, alone and on the pumpkin (Pumpkin_6's own numbers)
b = [old(n, [wood()]) for n in ('Skull_Mask.001', 'Skull_Mask.002', 'Skull_Mask.003')]; M = ('Mask_000', 'Mask_002', 'Mask_003')
shoot('4_masks_before', [(o, 90, b[0]) for o in b], V); shoot('4_masks_after', [(new[n], 90, b[0]) for n in M], V)
have = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Models', 'Bedroom_Stuffs', 'pumpkin_evil.fbx')); p = next(o for o in bpy.data.objects if o not in have and o.type == 'MESH'); me = p.data.copy(); me.transform(p.matrix_world); p.hide_render = True; me.materials.clear(); me.materials.append(bedroom()); pumpkin = link(bpy.data.objects.new('pumpkin', me))
at = Matrix.Translation(u2b(0, .133, .179)) @ Matrix.Rotation(math.radians(-270), 4, 'Z') @ Matrix.Scale(1.0442, 4); W = [(0, 4), (32, 8), (-32, 8), (75, 5), (0, 40)]
shoot('4_worn_before', [(joined([(pumpkin, Matrix()), (o, at)]), 0, pumpkin) for o in b], W); shoot('4_worn_after', [(joined([(pumpkin, Matrix()), (new[n], at)]), 0, pumpkin) for n in M], W)
# the pieces, one by one and put together
D = ['Drop_%03d' % i for i in range(5)]; b = [old('Skull_drop.%03d' % i) for i in range(5)]; P = [(-90, 8), (0, 8), (90, 8), (180, 8), (0, -70)]
shoot('6_pieces_before', [(o, 0, o) for o in b], P, 300); shoot('6_pieces_after', [(new[n], 0, o) for n, o in zip(D, b)], P, 300)
put = lambda objs: joined([(o, Matrix.Translation(u2b(*q))) for o, q in zip(objs, model.PIVOTS)]); a = put(b); shoot('6_together_before', [(a, -90, a)], V); shoot('6_together_after', [(put([new[n] for n in D]), -90, a)], V)
# the family in the concept's own order and poses
for i, (n, y, pitch) in enumerate((('Chip', -28, 6), ('Grump', 0, 3), ('Candle', -14, 4), ('Curse', -14, 4), ('Stuffs', 0, 3), ('Chaos', -4, 3), ('Mask_000', -38, 8), ('Giant', -18, 6))): shoot('family_%d' % i, [(violet if n == 'Giant' else new[n], TURN[n], new[n])], [(y, pitch)], 480)

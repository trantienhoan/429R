"""The title comes late (owner, 31 December 2026: "after the Knight comes out then the text Four Twenty Knight comes one by one,
text by text slam into the screen"). Run on the film made by film.py; it saves the same file.

    blender -b 420-Knight-Reveal.blend --python title.py -- <the .blend to save>

FOUR, TWENTY and KNIGHT are three objects now (Title_Four, Title_Twenty, Title_Knight). Each rushes in from the viewer, hits its
place, is pressed in, springs back and glows for a moment; gold flecks fly off, the small clovers jump and the
picture gets a small jolt. The old one-piece title stays in the file, hidden, for the still of the whole 420.
Everything is ordinary keys: move a word's keys along the timeline to change when it lands."""
import bpy, bmesh, sys, math, random
from mathutils import Vector as V, Matrix, Quaternion
OUT = sys.argv[sys.argv.index('--') + 1]; sc = bpy.context.scene; D = bpy.data
LANDS = dict(Four=68, Twenty=76, Knight=84); END = 120
WIDE = dict(Four=2.7, Twenty=3.3, Knight=3.4)          # how wide the word is six frames before (the picture is 3.06 m wide)
X = dict(Four=(-1.30, -0.60), Twenty=(-0.60, 0.35), Knight=(0.35, 1.30))       # which letters are whose
# Frames from the hit: how far away still (1 = big, in the middle of the picture; 0 = in its place), then how big it is there.
RUSH = [(-7, 1.28), (-6, 1.0), (-5, 0.83), (-4, 0.64), (-3, 0.44), (-2, 0.25), (-1, 0.095)]
HIT = [(0, 0.90), (1, 0.95), (2, 1.07), (3, 1.035), (4, 0.985), (5, 0.995), (6, 1.0)]
JOLT = [(-1, 0), (0, -1.0), (1, 0.62), (2, -0.34), (3, 0.14), (4, 0)]        # of the whole picture, times 0.0034 of its width
GLOW = [(-6, 0.0), (-1, 0.0), (0, 1.0), (1, 0.8), (3, 0.35), (6, 0.08), (8, 0.0)]
old = D.objects['Title_Four_Twenty_Knight']; home = D.collections['Title']
for o in [o for o in D.objects if o.name in ['Title_' + w for w in LANDS] or o.name.startswith('Title_Fleck_')]: D.objects.remove(o)
old.hide_render = True; old.hide_viewport = True

def keys(o, linear=('location', 'scale', 'rotation_quaternion', '["glow"]')):
    for l in o.animation_data.action.layers:
        for s in l.strips:
            for b in s.channelbags:
                for c in b.fcurves:
                    for k in c.keyframe_points: k.interpolation = 'CONSTANT' if c.data_path == 'hide_render' else 'LINEAR'

# ---------------------------------------------------------------- the gold that can light up for a moment
base = D.materials['Title_Gold_Promo']; gold = D.materials.get('Title_Gold_Slam')
if gold: D.materials.remove(gold)
gold = base.copy(); gold.name = 'Title_Gold_Slam'; t = gold.node_tree; shade = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
glow = t.nodes.new('ShaderNodeAttribute'); glow.attribute_type = 'OBJECT'; glow.attribute_name = 'glow'; times = t.nodes.new('ShaderNodeMath'); times.operation = 'MULTIPLY'; times.inputs[1].default_value = 2.2
t.links.new(glow.outputs['Fac'], times.inputs[0]); shade.inputs['Emission Color'].default_value = (1.0, 0.62, 0.16, 1); t.links.new(times.outputs[0], shade.inputs['Emission Strength'])

# ---------------------------------------------------------------- the three words
for word, land in LANDS.items():
    me = old.data.copy(); me.name = 'Title_' + word; bm = bmesh.new(); bm.from_mesh(me); a, b = X[word]
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not a < (old.matrix_world @ v.co).x < b], context='VERTS')
    lo = [min(v.co[i] for v in bm.verts) for i in range(3)]; hi = [max(v.co[i] for v in bm.verts) for i in range(3)]; mid = V([(p + q) / 2 for p, q in zip(lo, hi)]); mid.y = hi[1]
    for v in bm.verts: v.co -= mid
    bm.to_mesh(me); bm.free(); me.materials.clear(); me.materials.append(gold)
    o = D.objects.new('Title_' + word, me); home.objects.link(o); place = old.matrix_world @ mid; o['glow'] = 0.0
    big = WIDE[word] / (hi[0] - lo[0])
    for f, k in RUSH + [(f, None) for f, _ in HIT]:
        size = dict(HIT)[f] if k is None else 1 + (big - 1) * k; k = k or 0; o.location = V((place.x * (1 - min(k, 1)), place.y - 1.0 * min(k, 1) ** 0.7, place.z + 0.10 * k)); o.scale = (size, size, size)
        o.keyframe_insert('location', frame=land + f); o.keyframe_insert('scale', frame=land + f)
    for f, g in GLOW: o['glow'] = g; o.keyframe_insert('["glow"]', frame=land + f)
    for f, h in ((1, True), (land - 6, False)): o.hide_render = h; o.keyframe_insert('hide_render', frame=f)
    keys(o); print('WORD', word, len(me.vertices), 'at', tuple(round(x, 3) for x in place))
    # The flecks: off along the wall from under its edges, soon slower, down and out of sight behind their own shrinking.
    r = random.Random(word); half = (hi[0] - lo[0]) / 2
    for i in range(12):
        n = f'Title_Fleck_{word}_{i + 1:02d}'; fm = D.meshes.new(n); long, wide = r.uniform(0.016, 0.034), r.uniform(0.005, 0.009)
        fm.from_pydata([(-long / 2, 0, 0), (0, 0, wide / 2), (long / 2, 0, 0), (0, 0, -wide / 2), (0, -wide / 2, 0), (0, wide / 2, 0)], [], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]); fm.materials.append(gold)
        p = D.objects.new(n, fm); home.objects.link(p); p.rotation_mode = 'QUATERNION'; p['glow'] = 0.5
        ang = math.radians((r.uniform(15, 165) if i % 2 else r.uniform(195, 345))); at = place + V((math.cos(ang) * half * r.uniform(0.7, 1.05), -0.03, math.sin(ang) * 0.05)); v = V((math.cos(ang) * r.uniform(0.03, 0.075), -r.uniform(0.004, 0.02), math.sin(ang) * r.uniform(0.028, 0.06)))
        q = Quaternion((0, 1, 0), -ang) ; spin = r.uniform(-0.5, 0.5); axis = V((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))).normalized(); life = r.randint(7, 11)
        for f in range(life + 1):
            k = (1 - f / life) ** 0.6; p.matrix_world = Matrix.Translation(at) @ q.to_matrix().to_4x4() @ Matrix.Scale(max(k, 0.001), 4)
            for path in ('location', 'rotation_quaternion', 'scale'): p.keyframe_insert(path, frame=land + f)
            at = at + v; v = V((v.x * 0.80, v.y * 0.8, v.z * 0.80 - 0.0022)); q = Quaternion(axis, spin) @ q
        for f, h in ((1, True), (land, False), (land + life, True)): p.hide_render = h; p.keyframe_insert('hide_render', frame=f)
        keys(p)

# ---------------------------------------------------------------- the small clovers jump at each hit
for i in range(1, 5):
    c = D.objects['Floating_Clover_%d' % i]; at = c.matrix_basis.translation.copy(); size = c.scale.copy(); assert not (c.animation_data and c.animation_data.action), 'has keys already: start from the file film.py makes'
    c.keyframe_insert('location', frame=1); c.keyframe_insert('scale', frame=1)
    for n, land in enumerate(LANDS.values()):
        for f, up, big in ((-1, 0, 1), (1, 0.018 + 0.006 * n, 1.16), (3, 0.006, 1.03), (5, -0.004, 0.97), (7, 0, 1)):
            c.location = at + V((0, 0, up)); c.scale = size * big; c.keyframe_insert('location', frame=land + f); c.keyframe_insert('scale', frame=land + f)
    c.location = at; c.scale = size; keys(c)
# ---------------------------------------------------------------- and the picture gets a small jolt (keys on the camera's Shift Y: delete them for none)
cam = sc.camera.data; still = cam.shift_y; cam.keyframe_insert('shift_y', frame=1)
for land, much in zip(LANDS.values(), (1.0, 1.0, 1.5)):
    for f, k in JOLT: cam.shift_y = still + 0.0034 * k * much; cam.keyframe_insert('shift_y', frame=land + f)
cam.shift_y = still; keys(cam)
sc.frame_end = END
txt = D.texts['READ ME']; txt.write('\n\nTHE TITLE (31 December 2026, later): Title_Four, Title_Twenty and Title_Knight slam in and land at frames 68, 76 and 84. The jolt at each hit is Shift Y of the camera. For the still of the whole 420 switch Title_Four_Twenty_Knight on again and go to frame 1.')
sc.frame_set(1); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True, copy=False); print('SAVED', OUT)

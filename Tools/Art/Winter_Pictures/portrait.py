"""Winter portrait, step 1: the renders.
  blender -b --factory-startup -P portrait.py           writes Portrait.blend and render/portrait_*.png (PX=512 for a quick look)
The crowned snowman (the game's last boss at Christmas, New_Snowman_Boss_Parts.fbx) holds the lair's jar (Lair_Glow_Jar.fbx) with the
Fairy (Fairy_Z.blend, her own Wait For Help and Call For Help poses) beside his grin. The shadow on the wall is not his: it is the
pumpkin's own crown (pumpkin_crown.fbx) on a pumpkin's head. New here: the coal face, the mitten, the castle wall."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from parts import *
import bmesh, random
OUT = os.path.join(HERE, 'render'); os.makedirs(OUT, exist_ok=True); PX = int(os.environ.get('PX', 1024))
bpy.ops.wm.read_factory_settings(use_empty=True); S = eevee(48, PX); S.render.film_transparent = True; link = S.collection.objects.link; V = lambda *a: Vector(a)
GROUP = {}                                                          # which render an object belongs to


def add(name, bm, mat, group='figure', smooth=False):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat); o = bpy.data.objects.new(name, me); link(o); GROUP[o] = group
    for p in me.polygons: p.use_smooth = smooth
    return o


def stone(b, at, size, seed, turn=None, sub=1, jit=.13):
    """A faceted lump into bmesh b: an icosphere, squashed and dented."""
    r = random.Random(seed); m = Matrix.Translation(at) @ (turn or Matrix()) @ Matrix.Diagonal((*size, 1)); v = bmesh.ops.create_icosphere(b, subdivisions=sub, radius=1)['verts']
    for x in v: x.co = m @ (x.co * r.uniform(1 - jit, 1 + jit))
    return v


# ---- the snowman: head, chest, scarf, carrot and shoulders as they are; his crown alone (without the Santa hat)
boss = fbx('Themes/Christmas/Models/New_Snowman_Boss_Parts.fbx'); SNOW = painted('Snowman (the game\'s)', PNG['snowman'], .8)
for k in list(boss):
    if k in ('Snowman_Face', 'Boss_Arm_Ball', 'Snowman_Base', 'Snowman_Collars', 'Snowman_Light_Bulbs', 'Snowman_Light_Wire') or 'Elbow' in k or 'Fist' in k or 'Buttons' in k: bpy.data.objects.remove(boss.pop(k)); continue
    wear(boss[k], SNOW); GROUP[boss[k]] = 'figure'
hat = boss['Snowman_Hat']; b = bmesh.new(); b.from_mesh(hat.data); uv = b.loops.layers.uv.active
bmesh.ops.delete(b, geom=[f for f in b.faces if int(sum(l[uv].uv.y for l in f.loops) / len(f.loops) * 8) != 2], context='FACES')      # band 2 of his picture is the gold
for v in b.verts:
    if v.co.z > 2.5: v.co.z += (v.co.z - 2.5) * .10                                                                                    # slightly sharper points
b.to_mesh(hat.data); b.free(); hat.name = 'Crown'
b = bmesh.new(); stone(b, V(0, .012, 2.44), (.37, .36, .20), 3, sub=2, jit=.03); velvet = add('Crown velvet', b, flat('Velvet', (.20, .012, .045), .9))
root = V(0, -.44, 2.15); boss['Snowman_Nose'].data.transform(Matrix.Translation(root) @ Matrix.Rotation(math.radians(26), 4, 'Z') @ Matrix.Rotation(math.radians(9), 4, 'X') @ Matrix.Diagonal((1, 1.02, 1, 1)) @ Matrix.Translation(-root))      # the carrot points at the jar
HEAD = [boss['Snowman_Head'], boss['Snowman_Nose'], hat, velvet]; head = boss['Snowman_Head']

# ---- the coal face, made on the head's own surface (x, z seen from the front)
COAL = flat('Coal', (.012, .010, .022), .55); EYE = flat('Eye', (.012, .10, .03), .4, (.30, .90, .25), .13)


def skin(x, z):
    ok, p, n, _ = head.ray_cast(V(x, -3, z), V(0, 1, 0)); return (p, n) if ok else (V(x, -.1, z), V(0, -1, 0))


def patch(name, pts, thick, mat, lift=0.):
    """A flat shape laid on the head, as a slab with a slanted rim."""
    b = bmesh.new(); c = sum((V(x, 0, z) for x, z in pts), V(0, 0, 0)) / len(pts); lo, hi = [], []
    for x, z in pts:
        p, n = skin(x, z); q, m = skin(c.x + (x - c.x) * .84, c.z + (z - c.z) * .84); lo.append(b.verts.new(p + n * (lift - .02))); hi.append(b.verts.new(q + (m + V(0, -1, 0)).normalized() * (lift + thick)))
    b.faces.new(hi); [b.faces.new((lo[i], lo[(i + 1) % len(pts)], hi[(i + 1) % len(pts)], hi[i])) for i in range(len(pts))]
    bmesh.ops.triangulate(b, faces=b.faces[:]); o = add(name, b, mat); HEAD.append(o); return o


for sx, rise in ((-1, 0.), (1, .030)):                              # sly: one brow lower than the other
    q = lambda *p: [(sx * x, z + rise * (x / .3)) for x, z in p]
    patch('Eye socket', q((.066, 2.172), (.105, 2.130), (.200, 2.132), (.285, 2.195), (.318, 2.290), (.190, 2.242)), .020, COAL)
    patch('Eye glint', [(x + .012, z) for x, z in q((.135, 2.166), (.190, 2.156), (.246, 2.200), (.252, 2.232), (.178, 2.208))], .030, EYE)
    patch('Brow', q((.022, 2.215), (.050, 2.172), (.200, 2.272), (.335, 2.335), (.350, 2.392), (.185, 2.345)), .055, COAL, .006)
# the grin: lumps of coal, a crooked zigzag that climbs to the jar's side
b = bmesh.new(); N = 13; mouth = lambda t: (-.300 + .630 * t, 2.000 - .125 * math.sin(math.pi * min(1, t * 1.06)) + .105 * max(0, (t - .42) / .58) ** 1.5)
line = [mouth(i / 200) for i in range(201)]; run = [0.]
for p, q in zip(line, line[1:]): run.append(run[-1] + math.dist(p, q))
spots = [line[min(range(201), key=lambda k: abs(run[k] - run[-1] * i / (N - 1)))] for i in range(N)]                                     # evenly along the curve
for i, (x, z) in enumerate(spots):
    t = i / (N - 1); (x1, z1), (x2, z2) = spots[max(0, i - 1)], spots[min(N - 1, i + 1)]; a = math.atan2(z2 - z1, x2 - x1); up = (.017 if i % 2 else -.017) * (0 < i < N - 1); p, n = skin(x - math.sin(a) * up, z + math.cos(a) * up); s = .036 + .015 * math.sin(math.pi * t) + (.004 if i % 3 == 0 else 0)
    stone(b, p + n * .010, (s * 1.12, s * .75, s * 1.25), 20 + i, Matrix.Rotation(-a + (.5 if i % 2 else -.3), 4, 'Y'), jit=.17)
for (x1, z1), (x2, z2) in zip(spots, spots[1:]): p, n = skin((x1 + x2) / 2, (z1 + z2) / 2); stone(b, p, (math.dist((x1, z1), (x2, z2)) * .62, .018, .020), 3, Matrix.Rotation(-math.atan2(z2 - z1, x2 - x1), 4, 'Y'))
HEAD.append(add('Grin', b, COAL))
at = V(0, 0, 2.02); pose = Matrix.Translation(at) @ Matrix.Translation(V(0, 0, .085)) @ Matrix.Rotation(math.radians(9), 4, 'Z') @ Matrix.Rotation(math.radians(4), 4, 'X') @ Matrix.Rotation(math.radians(-5), 4, 'Y') @ Matrix.Translation(-at)
for o in HEAD: o.data.transform(pose)
tilt = pose @ Matrix.Translation(V(0, 0, 2.42)) @ Matrix.Rotation(math.radians(-7), 4, 'Y') @ Matrix.Rotation(math.radians(-4), 4, 'X') @ Matrix.Diagonal((.80, .80, .90, 1)) @ Matrix.Translation(V(0, 0, -2.40)) @ pose.inverted()
for o in (hat, velvet): o.data.transform(tilt)
boss['Snowman_Scarf'].data.transform(Matrix.Translation(V(0, -.015, -.02)) @ Matrix.Diagonal((-1.03, 1.03, 1, 1))); boss['Snowman_Scarf'].data.flip_normals()      # its ends hang on the other side, clear of the jar
boss['Snowman_Chest'].data.transform(Matrix.Translation(V(0, 0, -.10)))

# ---- the jar, the Fairy in it, and the mitten that holds it
GLOW = flat('Glow in the jar', (0, .1, .02), 1, (.03, .46, .12), .22)
JAR, K = V(.725, -.62, 1.945), 2.10                                   # the middle of the glass, how much bigger than in the lair
jar = fbx('Models/Lair/Lair_Glow_Jar.fbx')['Lair_Glow_Jar']; lo, hi = box(jar); mid = (lo + hi) / 2; lean = Matrix.Translation(JAR) @ Matrix.Rotation(math.radians(7), 4, 'Y')
jar.data.transform(lean @ Matrix.Scale(K, 4) @ Matrix.Translation(-mid)); H = (hi.z - lo.z) * K; R = (hi.x - lo.x) / 2 * K


def glass():
    m = bpy.data.materials.new('Jar glass'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N_ = t.nodes.new; o = N_('ShaderNodeOutputMaterial'); mix = N_('ShaderNodeMixShader'); tr = N_('ShaderNodeBsdfTransparent'); em = N_('ShaderNodeEmission'); lw = N_('ShaderNodeLayerWeight'); r = N_('ShaderNodeValToRGB')
    lw.inputs[0].default_value = .38; e = r.color_ramp.elements; e[0].position = .10; e[0].color = (.10,) * 3 + (1,); e[1].position = .80; e[1].color = (.85,) * 3 + (1,); em.inputs[0].default_value = (.10, .95, .22, 1); em.inputs[1].default_value = .85
    t.links.new(lw.outputs['Facing'], r.inputs[0]); t.links.new(r.outputs[0], mix.inputs[0]); t.links.new(tr.outputs[0], mix.inputs[1]); t.links.new(em.outputs[0], mix.inputs[2]); t.links.new(mix.outputs[0], o.inputs[0])
    for k, v in (('surface_render_method', 'BLENDED'), ('use_transparency_overlap', False)):
        try: setattr(m, k, v)
        except Exception as x: print(k, x)
    return m


b = bmesh.new(); b.from_mesh(jar.data); inv = lean.inverted(); bmesh.ops.delete(b, geom=[f for f in b.faces if (inv @ f.calc_center_median()).z > H * .5 - H * .25], context='FACES')
for v in b.verts: q = inv @ v.co; v.co = lean @ V(q.x * .93, q.y * .93, q.z * .97)
bmesh.ops.delete(b, geom=[f for f in b.faces if f.calc_center_median().y < JAR.y + .02], context='FACES'); inner = add('Jar glow', b, GLOW); inner.visible_shadow = False
# the cork lid is the model's top part
b = bmesh.new(); b.from_mesh(jar.data); inv = lean.inverted(); lid_z = H * .5 - H * .215; b2 = b.copy(); top = lambda f: (inv @ f.calc_center_median()).z > lid_z
bmesh.ops.delete(b, geom=[f for f in b.faces if top(f)], context='FACES'); bmesh.ops.delete(b2, geom=[f for f in b2.faces if not top(f)], context='FACES')
bpy.data.objects.remove(jar); jar = add('Jar glass', b, glass()); lid = add('Jar lid', b2, flat('Cork', (.23, .12, .055), .9)); jar.visible_shadow = False

with bpy.data.libraries.load(os.path.join(A, 'Blender/Fairy_Z.blend')) as (src, dst): dst.objects = src.objects; dst.actions = ['Fairy_Girl_WaitForHelp', 'Fairy_Girl_CallForHelp']
arm, girl = bpy.data.objects['Fairy_Girl_Armature'], bpy.data.objects['Fairy_Girl']
for o in (arm, girl): link(o)
arm.animation_data_clear(); arm.animation_data_create()


def strike(name, frame):
    a = bpy.data.actions[name]; arm.animation_data.action = a; arm.animation_data.action_slot = a.slots[0]; S.frame_set(frame); return {p.name: p.matrix_basis.copy() for p in arm.pose.bones}


wait, call = strike('Fairy_Girl_WaitForHelp', 1), strike('Fairy_Girl_CallForHelp', 45); arm.animation_data_clear()
for p in arm.pose.bones: p.matrix_basis = call[p.name] if any(k in p.name for k in ('shoulder', 'arm.', 'palm', 'finger')) and 'armature' not in p.name else wait[p.name]
bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(girl.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.transform(girl.matrix_world)
for o in (arm, girl): bpy.data.objects.remove(o)
fairy = bpy.data.objects.new('Fairy', me); link(fairy); GROUP[fairy] = 'figure'
# her effect meshes (the call's lightning) hang far from her: only what is near the body stays
b = bmesh.new(); b.from_mesh(me); print('FAIRY', [round(min(v.co[i] for v in b.verts), 2) for i in range(3)], [round(max(v.co[i] for v in b.verts), 2) for i in range(3)])
bmesh.ops.delete(b, geom=[v for v in b.verts if abs(v.co.x) > .16 or v.co.z > .56 or v.co.z < .05], context='VERTS'); b.to_mesh(me); b.free()
lo, hi = box(fairy); fh = hi.z - lo.z; k = H * .66 / fh; me.transform(lean @ Matrix.Translation(V(0, 0, -H * .455)) @ Matrix.Scale(k, 4) @ Matrix.Rotation(math.radians(-14), 4, 'Z') @ Matrix.Translation(V(-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z)))
fm = painted('Fairy (the game\'s)', 'M_Textures/Fairy/X/Fairy_Girl_Diffuse.png', .7, 0, True); t, bs = nodes_of(fm); tex = next(n for n in t.nodes if n.type == 'TEX_IMAGE'); mixc = t.nodes.new('ShaderNodeMix'); mixc.data_type = 'RGBA'
ci = [s for s in mixc.inputs if s.type == 'RGBA']; mixc.inputs[0].default_value = .16; t.links.new(tex.outputs[0], ci[0]); ci[1].default_value = (.70, 1, .50, 1); co = next(s for s in mixc.outputs if s.type == 'RGBA'); t.links.new(co, bs.inputs['Emission Color']); bs.inputs['Emission Strength'].default_value = 1.6; wear(fairy, fm); fairy.visible_shadow = False

MIT = flat('Mitten wool', (.56, .58, .78), .95); CUFF = flat('Cuff', (.28, .02, .055), .9); FUR = flat('Cuff fur', (.70, .70, .90), .95); base = lean @ V(0, 0, -H * .5)
turn = lambda ax, d: Matrix.Rotation(math.radians(d), 4, ax)
b = bmesh.new(); stone(b, base + V(.02, .02, -.085), (.215, .205, .125), 5, sub=2, jit=.035); add('Mitten palm', b, MIT)                          # the palm, under the jar
b = bmesh.new(); stone(b, base + V(-.185, -.165, .045), (.060, .062, .140), 8, turn('Y', 20) @ turn('X', -6), 2, .04); add('Mitten thumb', b, MIT)   # the thumb, up his grin's side
b = bmesh.new(); stone(b, base + V(.175, -.120, .060), (.108, .135, .185), 12, turn('Y', -14), 2, .02); add('Mitten fingers', b, MIT)               # all the fingers in one, round the other side
arm_a, arm_b = base + V(.05, .10, -.20), V(.66, .10, 1.42)
b = bmesh.new(); stone(b, base + V(.040, .070, -.215), (.190, .195, .075), 14, sub=2, jit=.05); add('Mitten cuff', b, CUFF)
b = bmesh.new(); stone(b, base + V(.06, .14, -.345), (.215, .205, .085), 15, sub=2, jit=.05); add('Mitten fur', b, FUR)
b = bmesh.new(); stone(b, V(.74, -.16, 1.30), (.23, .23, .21), 16, sub=2, jit=.04); [stone(b, V(.62, .02, 1.50), (.23, .22, .22), 17, sub=2, jit=.04)]; arms = add('Arm balls', b, flat('Arm snow', (.52, .50, .78), .9))
for n in ('Snowman_Shoulder.L', 'Snowman_Shoulder.R'):
    if n in boss: boss[n].data.transform(Matrix.Translation(V(.36 if n.endswith('L') else -.36, -.06, -.17)))

# ---- the castle wall and, in front of it, the pumpkin king's shadow
STONE = flat('Castle stone', (.17, .19, .40), .95); b = bmesh.new(); r = random.Random(7); z = .6; row = 0
while z < 4.2:
    h = r.uniform(.30, .40); x = -2.4 + (row % 2) * .27 - r.random() * .2
    while x < 2.6:
        w = r.uniform(.46, .78); y = 1.5 - r.uniform(0, .07); g = .016; a = [(x + g, z + g), (x + w - g, z + g), (x + w - g, z + h - g), (x + g, z + h - g)]; e = .035
        o_ = [b.verts.new((p, y + .16, q)) for p, q in a]; i_ = [b.verts.new((p + (e if n in (0, 3) else -e) + r.uniform(-.012, .012), y, q + (e if n < 2 else -e) + r.uniform(-.012, .012))) for n, (p, q) in enumerate(a)]
        b.faces.new(i_); [b.faces.new((o_[n], o_[(n + 1) % 4], i_[(n + 1) % 4], i_[n])) for n in range(4)]; x += w
    z += h; row += 1
add('Castle wall', b, STONE, 'wall'); b = bmesh.new(); bmesh.ops.create_grid(b, x_segments=1, y_segments=1, size=4); bmesh.ops.transform(b, matrix=Matrix.Translation(V(0, 1.68, 2)) @ turn('X', 90), verts=b.verts); add('Mortar', b, flat('Mortar', (.02, .02, .06), 1), 'wall')
BLACK = flat('Shadow', (0, 0, 0), 1, (1, 1, 1), 1); SAT = V(-.12, 1.42, 2.36)      # where its lower rim sits
# the crown: five petals of cut rind like pumpkin_crown.fbx, drawn from the front so that every point is seen, ragged and uneven
TIPS = [(-1.04, .86), (-.53, .96), (.02, 1.04), (.50, .90), (1.03, .98)]; DIPS = [(-.76, .56), (-.27, .60), (.27, .58), (.73, .52)]; HALF, TALL = .87, 1.08; rim = [(-.66, -.05), (-.84, .10), (-.94, .34)]
for i, (x, z) in enumerate(TIPS):
    if i: q, w = DIPS[i - 1], (x, z); rim += [q, (q[0] + (w[0] - q[0]) * .45, q[1] + (w[1] - q[1]) * .38), (q[0] + (w[0] - q[0]) * .70, q[1] + (w[1] - q[1]) * .74)]
    rim.append((x, z))
    if i < 4: q, w = (x, z), DIPS[i]; rim += [(q[0] + (w[0] - q[0]) * .34, q[1] + (w[1] - q[1]) * .30), (q[0] + (w[0] - q[0]) * .62, q[1] + (w[1] - q[1]) * .66)]
rim += [(.94, .36), (.84, .10), (.64, -.05)]; b = bmesh.new(); b.faces.new([b.verts.new(SAT + turn('Y', 2) @ V(x * HALF, 0, z * TALL)) for x, z in rim]); bmesh.ops.triangulate(b, faces=b.faces[:]); add('Shadow: the pumpkin\'s crown', b, BLACK, 'shadow')
b = bmesh.new()                                                     # a pumpkin's head under it: fat ribs
for x, w, h in ((-.72, .30, .50), (-.42, .38, .58), (0, .46, .62), (.42, .38, .58), (.72, .30, .50)): stone(b, SAT + V(x * 1.02, .01, -.28), (w, .01, h), 1, sub=3, jit=0)
add('Shadow: the pumpkin\'s head', b, BLACK, 'shadow')

# ---- light and camera
G = (.22, 1, .30)
world((.10, .11, .30), .55)
lamp('AREA', 'Moon', (-2.6, -3.4, 4.6), (0, 0, 2.1), 120, (.72, .78, 1), 1.6)
lamp('POINT', 'Jar light', JAR + V(-.02, -.05, .02), JAR, 12, G, .10)
lamp('POINT', 'Jar light, low front', JAR + V(-.30, -.55, -.18), JAR, 3, G, .25)
lamp('AREA', 'Rim', (2.2, 1.0, 3.6), (0, 0, 2.2), 40, (.45, .50, 1), .8)
WALL = [lamp('SPOT', 'Wall glow', (.25, -2.2, 1.7), (-.02, 1.5, 2.55), 420, (.42, .60, 1), .6), lamp('SPOT', 'Wall green', (.9, -1.4, 1.3), (.35, 1.5, 2.2), 95, G, .6)]
for l in WALL: l.data.spot_size = math.radians(68); l.data.spot_blend = 1
W, CX, CZ = 2.27, .13, 2.335; dist = 9.0; cam = camera((CX, -dist, CZ), (CX, 0, CZ), 36 * dist / W); bpy.context.view_layer.update()
bpy.data.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Portrait.blend'))


def only(*groups):
    for o in S.objects:
        if o.type == 'MESH': o.hide_render = GROUP.get(o) not in groups
        if o.type == 'LIGHT': o.hide_render = (o in WALL) != (groups == ('wall',))


only('wall'); shoot(os.path.join(OUT, 'portrait_wall.png')); only('figure'); shoot(os.path.join(OUT, 'portrait_figure.png')); only('shadow'); shoot(os.path.join(OUT, 'portrait_shadow.png'))
only('figure')
for o in S.objects:
    if o.type == 'MESH' and o is not fairy and not o.name.startswith('Mitten'): o.hide_render = True
mats = {o: o.data.materials[0] for o in S.objects if o.name.startswith('Mitten')}; hold = flat('Hold-out', (0, 0, 0), 1, (0, 0, 1), 1)
for o in mats: wear(o, hold)
shoot(os.path.join(OUT, 'portrait_fairy.png'))
# every part in its own flat colour, for the ink lines and for telling the parts apart when painting
only('figure'); parts_ = [o for o in S.objects if GROUP.get(o) == 'figure']; S.eevee.taa_render_samples = 8; KEY = {'Jar glass': (1, 0, 0), 'Jar glow': (1, 0, 0), 'Jar lid': (1, 0, .5), 'Fairy': (1, .3, 0)}
for i, o in enumerate(parts_):
    q = random.Random(i + 3); c = KEY.get(o.name) or ((0, 1, q.random()) if o.name.startswith('Mitten') else (0, 0, 1) if o.name in ('Grin', 'Brow', 'Eye socket', 'Eye glint', 'Brow.001', 'Eye socket.001', 'Eye glint.001') else (0, q.uniform(.1, .6), q.uniform(.1, .5)))
    m = flat('id %d' % i, (0, 0, 0), 1, c, 1); nodes_of(m)[1].inputs['Specular IOR Level'].default_value = 0; wear(o, m)
fairy.hide_render = True; shoot(os.path.join(OUT, 'portrait_parts.png'))

"""420 Knight Reveal, second version (31 December 2026): new paper, shinier gold and armor. Opens ../Final/420-Knight-Reveal.blend
and saves a NEW file; the first one stays as it is.

    blender -b ../Final/420-Knight-Reveal.blend --python film.py -- <new .blend>

Paper: nine uneven strips instead of the even ring of twelve. They rip open from the two helmet tips (frame 34 to 36), roll up
one after the other, six leave with the pieces of the 0, three tear off and fly; thirty scraps flutter down until frame 84.
Each strip is one object (Torn_Strip_NN) with one shape key a frame and its way in ordinary keys, so all of it can be edited."""
import bpy, sys, math, random
import numpy as np
from mathutils import Vector as V, Matrix, Quaternion, noise
from mathutils.bvhtree import BVHTree
OUT = sys.argv[sys.argv.index('--') + 1]; sc = bpy.context.scene; D = bpy.data; rnd = random.Random(420)
CX, CZ, RX, RZ = 0.8138, 0.5110, 0.2030, 0.2780      # the 0's opening
T = V((0.8138, 0, 0.565))                            # between the two helmet tips
N = V((0, -1, 0))                                    # towards the camera
smooth = lambda x: (lambda t: t * t * (3 - 2 * t))(max(0.0, min(1.0, x)))

# ---------------------------------------------------------------- shinier gold and armor, as copies; the matte ones stay in the file
SHINE = dict(Gold_Side=(0.29, 0.25), Gold_Outer_Bevel=(0.11, 0.35), Gold_Flat_Band=(0.17, 0.35), Clover_Gold=(0.14, 0.3), Title_Gold=(0.17, 0.2), Knight_Clover_Armor=(0.27, 0.45))
for name, (rough, coat) in SHINE.items():
    old = D.materials[name]; old.use_fake_user = True; new = old.copy(); new.name = name + '_Promo'
    b = next(n for n in new.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = rough; b.inputs['Coat Weight'].default_value = coat; b.inputs['Coat Roughness'].default_value = 0.12
    if name == 'Knight_Clover_Armor':
        # The palette's gold (more red than green) is a metal here, the emerald a lacquer.
        t = new.node_tree; tex = next(n for n in t.nodes if n.type == 'TEX_IMAGE'); sep = t.nodes.new('ShaderNodeSeparateColor'); sub = t.nodes.new('ShaderNodeMath'); sub.operation = 'SUBTRACT'; rng = t.nodes.new('ShaderNodeMapRange'); rng.name = 'Gold is metal'
        rng.inputs['From Min'].default_value = 0.02; rng.inputs['From Max'].default_value = 0.12; rng.inputs['To Max'].default_value = 0.62
        t.links.new(tex.outputs['Color'], sep.inputs[0]); t.links.new(sep.outputs[0], sub.inputs[0]); t.links.new(sep.outputs[1], sub.inputs[1]); t.links.new(sub.outputs[0], rng.inputs['Value']); t.links.new(rng.outputs[0], b.inputs['Metallic'])
        b.inputs['Specular IOR Level'].default_value = 0.4
    for o in D.objects:
        for s in getattr(o, 'material_slots', []):
            if s.material == old: s.material = new

# ---------------------------------------------------------------- the helmet as it is in the Knight's own file now (the owner's edit)
import os
KNIGHT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'Final', 'Knight-Armor.blend')
with D.libraries.load(KNIGHT) as (src, dst): dst.objects = ['Cine_Helmet', 'Cine_Bracer']
for his in dst.objects:
    mine = D.objects[his.name.split('.')[0]].data; m = his.data; assert len(m.vertices) == len(mine.vertices) and len(m.loops) == len(mine.loops), 'the mesh was rebuilt: link it by hand'
    a = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', a); b = np.empty(len(a)); mine.vertices.foreach_get('co', b); print('TAKEN OVER', his.name, int((np.abs(a - b).reshape(-1, 3).max(1) > 1e-5).sum()), 'vertices'); mine.vertices.foreach_set('co', a)
    u = np.empty(len(m.loops) * 2); m.uv_layers.active.data.foreach_get('uv', u); mine.uv_layers.active.data.foreach_set('uv', u); mine.update()
for his in list(dst.objects):
    left = [his.data, his.parent]; D.objects.remove(his)
    if left[0].users == 0: D.meshes.remove(left[0])
    if left[1] and left[1].name not in sc.objects: arm = left[1].data; D.objects.remove(left[1]); arm.users == 0 and D.armatures.remove(arm)

# ---------------------------------------------------------------- the old paper goes
skin = D.objects['Seal_Skin']
def surface(f):
    o = skin if f < 35 else D.objects['Seal_Petals']; k = o.data.shape_keys.key_blocks['f%03d' % f]; t = BVHTree.FromPolygons([v.co.copy() for v in k.data], [tuple(p.vertices) for p in o.data.polygons])
    def y(p):
        q = p.copy(); hit = None
        for shrink, dx, dz in [(s, 0, 0) for s in (1, 0.99, 0.97, 0.94)] + [(1, 0.012 * math.cos(k), 0.012 * math.sin(k)) for k in range(6)]:
            c = V((CX, 0, CZ)); a = c + (V((p.x + dx, 0, p.z + dz)) - c) * shrink; hit = t.ray_cast(V((a.x, -3, a.z)), V((0, 1, 0)))[0]
            if hit: return hit.y
        return 0.05
    return y
SURF = {f: surface(f) for f in (34, 35)}
for o in [o for o in D.objects if o.name.startswith('Paper_Scrap_') or o.name == 'Seal_Petals']: D.objects.remove(o)
def rekey(o, path, keys):
    for a in ([o.animation_data.action] if o.animation_data and o.animation_data.action else []):
        for l in a.layers:
            for s in l.strips:
                for b in s.channelbags:
                    for c in [c for c in b.fcurves if c.data_path == path]: b.fcurves.remove(c)
    for f, v in keys: setattr(o, path, v); o.keyframe_insert(path, frame=f)
rekey(skin, 'hide_render', [(1, True), (12, False), (34, True)]); rekey(D.objects['Dark_Behind_Paper'], 'hide_render', [(1, True), (34, False), (42, True)])
paper = D.collections['Burst_Paper']; lit = D.collections['Seal_Light_Receivers']; bits = D.collections['Paper_Bits']
MATS = [D.materials[n] for n in ('Seal_Paper_Green', 'Torn_Paper_Ivory', 'Torn_Paper_Edge')]
sc.frame_set(1); shards = [D.objects['Digit_0_Shard_%02d' % i] for i in range(1, 12)]; WAY = {}
for f in range(36, 50):
    sc.frame_set(f)
    for s in shards: WAY[s.name, f] = s.matrix_world.copy()
def linear(o):
    for own in (o, o.data.shape_keys):
        if own and own.animation_data and own.animation_data.action:
            for l in own.animation_data.action.layers:
                for s in l.strips:
                    for b in s.channelbags:
                        for c in b.fcurves:
                            for k in c.keyframe_points: k.interpolation = 'CONSTANT' if c.data_path == 'hide_render' else 'LINEAR'
def key_pose(o, f, m):
    o.matrix_world = m; [o.keyframe_insert(p, frame=f) for p in ('location', 'rotation_quaternion', 'scale')]
def rim(a):
    """How far the opening's edge is from the tear's middle at this angle."""
    dx, dz = math.cos(a), math.sin(a); px, pz = T.x - CX, T.z - CZ; A = (dx / RX) ** 2 + (dz / RZ) ** 2; B = 2 * (px * dx / RX ** 2 + pz * dz / RZ ** 2); C = (px / RX) ** 2 + (pz / RZ) ** 2 - 1
    return (-B + math.sqrt(B * B - 4 * A * C)) / (2 * A)

# ---------------------------------------------------------------- the strips
WIDTH = [30, 52, 34, 58, 24, 50, 38, 28, 46]; LOOSE = {0, 4, 7}; COUNT = len(WIDTH); FRAMES = range(34, 44); NR = 30
edge, a = [], math.radians(74)
for w in WIDTH: edge.append(a); a += math.radians(w)
def jag(b, s):
    """The ragged line between two strips, in metres to the side; none at the middle and little at the rim."""
    q = V((b * 7.3, s * 5.0, 1.7)); return (0.016 * noise.noise(q) + 0.009 * noise.noise(q * 3.1) + 0.005 * noise.noise(q * 9.0)) * smooth(s / 0.18) * (1 - 0.75 * smooth((s - 0.8) / 0.2))
for i, w in enumerate(WIDTH):
    a0, a1 = edge[i], edge[i] + math.radians(w); mid = (a0 + a1) / 2; NT = max(6, int(w / 3.2)); r = random.Random(100 + i)
    ts = [0, 0.05 + 0.02 * (30 / w - 1)] + [0.08 + 0.84 * k / (NT - 1) for k in range(1, NT - 1)] + [0.95 - 0.02 * (30 / w - 1), 1]
    grid = []
    for j in range(NR + 1):
        s = 0.012 + 0.988 * j / NR
        for t in ts:
            ang = a0 + (a1 - a0) * t; d = s * rim(ang); side = jag(i, s) * (1 - t) + jag((i + 1) % COUNT, s) * t; p = T + V((math.cos(ang), 0, math.sin(ang))) * d + V((-math.sin(ang), 0, math.cos(ang))) * side; grid.append((p, s, t, d))
    NTt = len(ts); faces = [(j * NTt + k, j * NTt + k + 1, (j + 1) * NTt + k + 1, (j + 1) * NTt + k) for j in range(NR) for k in range(NTt - 1)]
    root = T + V((math.cos(mid), 0, math.sin(mid))) * rim(mid); inw = (T - root).normalized(); L = (T - root).length; across = V((-inw.z, 0, inw.x))
    # How it rolls: where the roll stops, how tight, how askew, how far the rest folds over, when it starts and how long it takes.
    stop = r.uniform(0.16, 0.34) if i not in LOOSE else r.uniform(0.05, 0.15); r0 = r.uniform(0.050, 0.072); tight = r.uniform(0.12, 0.19); skew = r.uniform(-0.45, 0.45); fold = math.radians(r.uniform(62, 118) if i not in LOOSE else r.uniform(30, 70)); late = r.uniform(0.0, 0.9); long = r.uniform(1.6, 2.7)
    roll = [(0.0, 0.0)]; th = x = y = 0.0; dq = 0.002
    for k in range(260):
        rho = max(0.013, r0 - tight * k * dq); th += dq / rho; x += math.cos(th) * dq; y += math.sin(th) * dq; roll.append((x + 0, y + 0))
    def shape(f):
        g = smooth((f - 34.5 - late) / long); g *= 1 + 0.10 * math.sin(min(1, max(0, (f - 34.5 - late - long) / 3)) * math.pi); h = smooth((f - 34.8 - late) / (long + 0.3)); h *= 1 + 0.09 * math.sin(min(1, max(0, (f - 35.1 - late - long) / 4)) * math.pi); crack = {34: 0.115, 35: 0.215}.get(f, 0.6); surf = SURF[min(f, 35)]; out = []
        for p, s, t, d in grid:
            # The rip runs outwards from the tips: closed beyond it.
            open_ = smooth((crack - d) / 0.07); pull = 0.0075 * open_ * (1 if t > 0.5 else -1) * abs(2 * t - 1) ** 3; ang = a0 + (a1 - a0) * t; q = p - V((-math.sin(ang), 0, math.cos(ang))) * pull
            # (The torn fibres show only where it's open.)
            if t in (ts[1], ts[-2]): q = q + V((-math.sin(ang), 0, math.cos(ang))) * ((ts[0] if t < 0.5 else ts[-1]) - t) * (a1 - a0) * d * 0.96 * (1 - open_)
            u, v = (q - root).dot(inw), (q - root).dot(across); front = L * (1 - g * (1 - stop)) + skew * v * g; bulge = surf(p) * (1 - 0.85 * g)
            if g > 0 and u > front: e = min(259.0, (u - front) / dq); k = int(e); X = roll[k][0] + (roll[k + 1][0] - roll[k][0]) * (e - k); Y = roll[k][1] + (roll[k + 1][1] - roll[k][1]) * (e - k); u, n = front + X, Y
            else: n = 0.0
            n += 1.6 * v * v * g * smooth(u / 0.05); bend = fold * h * smooth((u + 0.01) / 0.05); n -= bulge - 0.05
            out.append(root + across * v + inw * (u * math.cos(bend) - n * math.sin(bend) if u > 0 else u) + N * (u * math.sin(bend) + n * math.cos(bend) if u > 0 else n) + V((0, 0.05, 0)))
        return out
    first = shape(34); org = root + V((0, 0.05, 0)); me = D.meshes.new('Torn_Strip_%02d' % (i + 1)); me.from_pydata([q - org for q in first], [], faces); o = D.objects.new(me.name, me); paper.objects.link(o); lit.objects.link(o); o.rotation_mode = 'QUATERNION'
    for m in MATS: me.materials.append(m)
    me.update()
    if sum(p.normal.y * p.area for p in me.polygons) > 0: me.flip_normals()
    for k, p in enumerate(me.polygons):
        p.use_smooth = True; c = k % (NTt - 1)
        if c in (0, NTt - 2): p.material_index = 2            # the torn fibres along both sides
    so = o.modifiers.new('Two sides', 'SOLIDIFY'); so.thickness = 0.0028; so.offset = -1; so.material_offset = 1; so.material_offset_rim = 2
    o.cycles.use_deform_motion = False      # (crisp while it rolls; its way through the air still blurs)
    o.shape_key_add(name='Basis')
    for f in FRAMES:
        k = o.shape_key_add(name='f%03d' % f)
        for v, q in zip(k.data, shape(f)): v.co = q - org
        for g, val in ((f - 1, 0), (f, 1), (f + 1, 0)):
            if g < 34 or (f == FRAMES[-1] and g > f): continue
            k.value = val; k.keyframe_insert('value', frame=g)
        if f == 34: k.value = 1; k.keyframe_insert('value', frame=33)
    home = Matrix.Translation(org); key_pose(o, 36, home); gone = 49; near = min(shards, key=lambda s: (WAY[s.name, 36].translation - org).length); base = WAY[near.name, 36].inverted()
    if i not in LOOSE:
        for f in range(37, 50): key_pose(o, f, WAY[near.name, f] @ base @ home)
        gone = int(max(k.co.x for l in near.animation_data.action.layers for s in l.strips for b in s.channelbags for c in b.fcurves for k in c.keyframe_points))
    else:
        # Off on its own: thrown out with the burst, then the air has it.
        way = (org - V((CX, 0, CZ + 0.02))).normalized(); vel = V((way.x * 0.115, -0.035, way.z * 0.10 + 0.045)); pos = org.copy(); axis = V((r.uniform(-1, 1), r.uniform(-.4, .4), r.uniform(-1, 1))).normalized(); spin = r.uniform(0.28, 0.42) * r.choice((-1, 1)); turn = Quaternion(); center = sum(shape(40), V()) / len(grid) - org
        for f in range(37, 85):
            pos += vel; vel = V((vel.x * 0.90, vel.y * 0.80, vel.z * 0.90 - 0.0062)); turn = Quaternion(axis, spin) @ turn; spin *= 0.965; m = Matrix.Translation(pos + center) @ turn.to_matrix().to_4x4() @ Matrix.Translation(-center); key_pose(o, f, m)
            if gone == 49 and f > 44 and (pos.z < -0.62 or abs(pos.x) > 1.75 or pos.z > 1.5): gone = f
        gone = gone if gone != 49 else 84
    for f, h in ((1, True), (34, False), (gone, True)): o.hide_render = h; o.keyframe_insert('hide_render', frame=f)
    linear(o); print('STRIP', o.name, len(me.vertices), 'goes with' if i not in LOOSE else 'flies, not with', near.name, 'gone at', gone)

# ---------------------------------------------------------------- the scraps
SMALL = [(0.17, 0.042), (0.13, 0.050), (0.20, 0.034), (0.12, 0.058), (0.16, 0.036), (0.11, 0.046)] + [(rnd.uniform(0.050, 0.100), rnd.uniform(0.026, 0.050)) for _ in range(24)]
for i, (length, wide) in enumerate(SMALL):
    r = random.Random(900 + i); nl, nw = 14, 4; me = D.meshes.new('Scrap_%02d' % (i + 1)); bend = r.uniform(1.6, 4.4) if i < 6 else r.uniform(0.7, 2.4); turn = r.uniform(-0.5, 0.5); vs, fs = [], []
    for a in range(nl + 1):
        t = a / nl; full = (0.35 + 0.65 * smooth(min(t, 1 - t) / 0.22)) * wide / 2
        for b in range(nw + 1):
            k = 2 * b / nw - 1; e = full * k * (1 + (0.45 * noise.noise(V((i * 3.1, t * 9, k * 2))) if abs(k) == 1 else 0)); th = bend * (t - 0.5 + turn * e / wide * 0.6); rho = length / bend; vs.append(V((rho * math.sin(th), e, rho * (1 - math.cos(th)))))
    c = sum(vs, V()) / len(vs); fs = [(a * (nw + 1) + b, a * (nw + 1) + b + 1, (a + 1) * (nw + 1) + b + 1, (a + 1) * (nw + 1) + b) for a in range(nl) for b in range(nw)]
    me.from_pydata([v - c for v in vs], [], fs); [me.materials.append(D.materials[n]) for n in ('Torn_Paper_Ivory', 'Torn_Paper_Green', 'Torn_Paper_Edge')]
    for p in me.polygons: p.use_smooth = True
    o = D.objects.new(me.name, me); bits.objects.link(o); o.rotation_mode = 'QUATERNION'; so = o.modifiers.new('Two sides', 'SOLIDIFY'); so.thickness = 0.0026; so.offset = 0; so.material_offset = 1; so.material_offset_rim = 2
    # Half of them come at the camera and are soon past it; the rest sail up, slow down and drop behind the numbers.
    back = i % 2 == 0; ang = math.radians(r.uniform(-20, 200) if back else r.uniform(0, 360)); start = r.choice((35.6, 36, 36.5, 37, 38)); rad = r.uniform(0.05, 0.17); pos = T + V((math.cos(ang) * rad, -0.10, math.sin(ang) * rad)); speed = r.uniform(0.075, 0.125) if back else r.uniform(0.12, 0.19)
    vel = V((math.cos(ang) * speed, 0.022 if back else -0.05, math.sin(ang) * speed * 0.75 + 0.035)); q = Quaternion(V((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))).normalized(), r.uniform(0, 6)); axis = V((r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1))).normalized(); spin = r.uniform(0.35, 0.75); sway, ph = r.uniform(0.004, 0.011), r.uniform(0, 6); show = math.ceil(start); gone = 84
    for f in range(show, 85):
        key_pose(o, f, Matrix.Translation(pos) @ q.to_matrix().to_4x4()); fall = smooth((f - 44) / 10)
        pos = pos + vel + V((sway * math.sin(f * 0.42 + ph) * fall, 0, 0.004 * math.sin(f * 0.84 + ph) * fall)); vel = V((vel.x * 0.88, vel.y * 0.88, vel.z * 0.88 - 0.0062)); q = Quaternion(axis, spin) @ q; spin = max(0.16, spin * 0.95)
        if gone == 84 and f > show + 3 and (pos.z < -0.56 or abs(pos.x) > 1.72 or pos.z > 1.45): gone = f + 1
    for f, h in ((1, True), (show, False), (gone, True)): o.hide_render = h; o.keyframe_insert('hide_render', frame=f)
    linear(o); print('SCRAP', o.name, round(length, 3), 'from', show, 'to', gone, 'behind' if back else 'in front', 'at its end', tuple(round(x, 2) for x in pos))
txt = D.texts['READ ME']; txt.write('\n\nSECOND VERSION (31 December 2026): new paper (Torn_Strip_01 to 09, Scrap_01 to 30), from frame 34; the last scrap is gone at frame 84, then the still. Shinier copies of the gold and armor materials end in _Promo; the matte ones are kept in the file.')
sc.render.use_persistent_data = True; sc.frame_set(1); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True, copy=False); print('SAVED', OUT)

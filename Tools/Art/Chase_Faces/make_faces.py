"""The Halloween chase pumpkins' two faces for a hit: SURPRISED (wide round eyes, small pupils, a round mouth) and DIZZY
(crosses for eyes, a crooked mouth, a few cracks). Made out of the user's own pumpkin_evil.fbx: the same shell, the same atlas
picture and material (no new texture); only the eyes and the mouth are other shapes. pumpkin_evil.fbx itself is only read.

    blender -b --python make_faces.py -- <out.fbx> [<out.json for a quick picture>]"""
import bpy, bmesh, sys, os, json, math, numpy as np
from mathutils import Vector as V
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..', '..'); A = sys.argv[sys.argv.index('--') + 1:]
ATLAS = os.path.join(ROOT, 'Assets/M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png')
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets/Models/Bedroom_Stuffs/pumpkin_evil.fbx'))
src = next(o for o in bpy.data.objects if o.type == 'MESH'); im = bpy.data.images.load(ATLAS); W, H = im.size; px = np.array(im.pixels[:]).reshape(H, W, 4)[:, :, :3]


OUT = V((0, -1, 0))
def smooth(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)


def build(name, mood):
    bm = bmesh.new(); bm.from_mesh(src.data); bm.transform(src.matrix_world); uv = bm.loops.layers.uv[0]
    mid = lambda f: np.mean([l[uv].uv for l in f.loops], axis=0)
    def colour(f): u = mid(f); return px[int(u[1] * H) % H, int(u[0] * W) % W]
    # ---- what is what: the shell's orange, the holes' dark brown, the light inside ----
    front = [f for f in bm.faces if f.calc_center_median().y < -0.1]; kind = {}
    for f in front:
        c, p = colour(f), f.calc_center_median()
        if c.max() < 0.36: kind[f] = 'dark'
        elif c[1] > 0.55 and c[2] < 0.4 and p.z > 0.2: kind[f] = 'light'
    dark = next(mid(f) for f in kind if kind[f] == 'dark'); light = next(mid(f) for f in kind if kind[f] == 'light')
    # The old light shards go (loose parts of their own).
    gone = {v for f in kind if kind[f] == 'light' for v in f.verts}; grew = True
    while grew:
        more = {e.other_vert(v) for v in gone for e in v.link_edges} - gone; gone |= more; grew = bool(more)
    if len(gone) < 80: bmesh.ops.delete(bm, geom=list(gone), context='VERTS')
    # ---- the mouth: everything that shows inside it, up to its rim ----
    dk = [f for f in bm.faces if f in kind and kind[f] == 'dark' and f.calc_center_median().z < 0.158 and f.calc_center_median().y < -0.12]; inside = set(dk); st = list(dk)
    while st:
        for e in st.pop().edges:
            for g in e.link_faces:
                p = g.calc_center_median()
                if g not in inside and 0.03 < p.z < 0.16 and abs(p.x) < 0.18 and p.y > skin(p.x, p.z) + 0.012: inside.add(g); st.append(g)
    bmesh.ops.delete(bm, geom=list(inside), context='FACES')
    # (What was left of the mouth's back wall hangs on nothing now.)
    whole = {max(bm.verts, key=lambda v: v.co.z)}; st = list(whole)
    while st:
        for e in st.pop().link_edges:
            for v in e.verts:
                if v not in whole: whole.add(v); st.append(v)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v not in whole], context='VERTS')
    rim = [e for e in bm.edges if e.is_boundary and e.calc_length() > 0 and all(0.02 < v.co.z < 0.175 and v.co.y < -0.12 for v in e.verts)]
    loop = walk(rim); print('RIM', name, len(loop), 'of', len(rim), 'edges', len(inside), 'mouth faces out')
    # A round hole instead: its rim goes round evenly, starting at the right corner; the shell round it follows, less and less.
    cx, cz, rx, rz, tilt = (0.0, 0.103, 0.062, 0.056, 0) if mood == 'surprised' else (0.012, 0.103, 0.088, 0.034, 0.30)
    k = max(range(len(loop)), key=lambda i: loop[i].co.x); loop = loop[k:] + loop[:k]
    if loop[len(loop) // 4].co.z < loop[3 * len(loop) // 4].co.z: loop = [loop[0]] + loop[:0:-1]
    left = min(range(len(loop)), key=lambda i: loop[i].co.x); move = {}
    for i, v in enumerate(loop):
        a = math.pi * i / left if i <= left else math.pi + math.pi * (i - left) / (len(loop) - left)
        x, z = rx * math.cos(a), rz * math.sin(a); move[v] = (cx + x * math.cos(tilt) - z * math.sin(tilt), cz + x * math.sin(tilt) + z * math.cos(tilt))
    # ---- the eye holes: rounder and wider open ----
    eyes = {}
    for s in (1, -1):
        hole = {v for f in bm.faces if f in kind and kind[f] == 'dark' and f.calc_center_median().z > 0.17 and f.calc_center_median().x * s > 0.05 for v in f.verts}
        P = np.array([v.co for v in hole]); c = (P.min(0) + P.max(0)) / 2; edge = [v for v in hole if any(f not in kind for f in v.link_faces)]; R = 0.068 if mood == 'surprised' else 0.060; want = (0.120 * s, 0.236 if mood == 'surprised' else 0.234)
        for v in hole:
            d = np.array([v.co.x - c[0], v.co.z - c[2]]); r = np.linalg.norm(d); o = max((np.dot([e.co.x - c[0], e.co.z - c[2]], d / max(r, 1e-6)) for e in edge)) if r > 1e-5 else 1
            q = d / max(r, 1e-6) * min(1, r / o) * R; move[v] = (want[0] + q[0], want[1] + q[1] * 1.06)
        eyes[s] = (want, R, hole)
    # ---- the shell between: it follows softly; every moved point stays on the pumpkin's own round skin ----
    held = {v: (v.co.x, v.co.z) for v in bm.verts}; deep = {v: v.co.y - skin(v.co.x, v.co.z) for v in move}
    free = [v for v in bm.verts if v not in move and v.co.y < -0.10 and 0.0 < v.co.z < 0.40]; near = {v: smooth(0.40, 0.31, v.co.z) * smooth(0.005, 0.03, v.co.z) * smooth(-0.10, -0.17, v.co.y) for v in free}; at = dict(held); at.update(move)
    nose = {v for f in bm.faces if f in kind and kind[f] == 'dark' and abs(f.calc_center_median().x) < 0.05 and f.calc_center_median().z > 0.155 for v in f.verts}
    for v in nose: near[v] = 0
    for _ in range(300):
        for v in free:
            n = [e.other_vert(v) for e in v.link_edges]
            if near[v] <= 0 or not n: continue
            w = [1 / max(1e-4, e.calc_length()) for e in v.link_edges]; s = sum(w); dx = sum(q * (at[m][0] - held[m][0]) for q, m in zip(w, n)) / s; dz = sum(q * (at[m][1] - held[m][1]) for q, m in zip(w, n)) / s
            at[v] = (held[v][0] + dx * near[v], held[v][1] + dz * near[v])
    for v in bm.verts:
        x, z = at[v]
        if (x, z) == held[v]: continue
        y = v.co.y - skin(*held[v]) + skin(x, z); v.co = V((x, y, z))
    # ---- new: the mouth's wall and its dark end, the lights, the pupils ----
    def paint(f, u, way, smoothed=False):
        f.smooth = smoothed; f.normal_update()
        if f.normal.dot(way) < 0: f.normal_flip()
        for l in f.loops: l[uv].uv = u
    c = V((cx, sum(v.co.y for v in loop) / len(loop) + 0.05, cz)); back = [bm.verts.new(V((cx + (v.co.x - cx) * 0.72, v.co.y + 0.045, cz + (v.co.z - cz) * 0.72))) for v in loop]
    for i in range(len(loop)):
        j = (i + 1) % len(loop); f = bm.faces.new((loop[i], loop[j], back[j], back[i])); paint(f, dark, c - f.calc_center_median())
    m = bm.verts.new(sum((v.co for v in back), V()) / len(back))
    for i in range(len(back)): paint(bm.faces.new((back[i], back[(i + 1) % len(back)], m)), dark, OUT)
    def plate(x, z, pts, u, lift, bulge=0.006):
        """A little plate that lies on the hole's floor side of the skin, facing out; pts round it."""
        m = bm.verts.new((x, skin(x, z) + lift - bulge, z)); ring = [bm.verts.new((x + a, skin(x + a, z + b) + lift, z + b)) for a, b in pts]; rear = [bm.verts.new(v.co + V((0, 0.012, 0))) for v in ring]
        for i in range(len(ring)): j = (i + 1) % len(ring); paint(bm.faces.new((m, ring[j], ring[i])), u, OUT, True); g = bm.faces.new((ring[i], ring[j], rear[j], rear[i])); paint(g, u, g.calc_center_median() - m.co)
    circle = lambda r, n, q=1.0: [(r * math.cos(2 * math.pi * i / n), r * q * math.sin(2 * math.pi * i / n)) for i in range(n)]
    for s in (1, -1):
        (x, z), R, hole = eyes[s]
        for v in hole:          # the floor of the hole, deep enough for a light in front of it
            if np.hypot(v.co.x - x, v.co.z - z) < R * 0.8: v.co.y = max(v.co.y, skin(v.co.x, v.co.z) + 0.022)
        if mood == 'surprised': plate(x, z, circle(R * 0.80, 14, 1.06), light, 0.010); plate(x - 0.004 * s, z, circle(R * 0.27, 9), dark, 0.0005, 0.002)
        else:
            for turn in (45, -45):
                t = math.radians(turn); L, B = R * 0.78, R * 0.17; box = [(L, -B), (L, B), (0, B * 1.15), (-L, B), (-L, -B), (0, -B * 1.15)]; plate(x, z, [(a * math.cos(t) - b * math.sin(t), a * math.sin(t) + b * math.cos(t)) for a, b in box], light, 0.008 if turn > 0 else 0.006, 0.004)
    if mood == 'dizzy':          # cracks: thin dark zigzags over the brow and a cheek
        for line in ([(0.034, 0.372), (0.004, 0.348), (0.024, 0.322), (-0.004, 0.296), (0.006, 0.266)], [(0.004, 0.348), (-0.040, 0.338), (-0.058, 0.316)], [(0.205, 0.175), (0.176, 0.150), (0.190, 0.122), (0.160, 0.098)], [(-0.200, 0.168), (-0.178, 0.140), (-0.196, 0.112)]):
            P = [np.array(p) for p in line]; row = []
            for i, p in enumerate(P):
                d = P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]; d = d / np.linalg.norm(d); n = np.array([-d[1], d[0]]) * (0.0052 * (1 - i / (len(P) - 1)) + 0.0006 if i else 0.0035); row.append([bm.verts.new((*(q := p + n * w)[:1], skin(q[0], q[1]) - 0.0035, q[1])) for w in (1, -1)])
            for a, b in zip(row, row[1:]):
                f = bm.faces.new((a[0], b[0], b[1], a[1])); paint(f, dark, OUT)
    bm.normal_update()
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(src.data.materials[0]); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    me.validate(); print('MADE', name, len(me.vertices), 'v', len(me.polygons), 'f', [round(x, 3) for v in (min((q.co for q in me.vertices), key=lambda c: c.y), max((q.co for q in me.vertices), key=lambda c: c.z)) for x in v]); return o


def walk(edges):
    left = set(edges); best = []
    while left:
        e = left.pop(); chain = [e.verts[0], e.verts[1]]
        while True:
            n = next((q for q in chain[-1].link_edges if q in left), None)
            if n is None: break
            left.discard(n); w = n.other_vert(chain[-1])
            if w is chain[0]: break
            chain.append(w)
        if len(chain) > len(best): best = chain
    return best


# The pumpkin's round skin as y(x, z): a smooth sheet through its orange front (thin plates), so nothing moved leaves it.
pts = []
b0 = bmesh.new(); b0.from_mesh(src.data); b0.transform(src.matrix_world); u0 = b0.loops.layers.uv[0]
for v in b0.verts:
    if v.co.y > -0.08 or not v.link_faces: continue
    cs = [px[int(l[u0].uv.y * H) % H, int(l[u0].uv.x * W) % W] for l in v.link_loops]; ns = [f for f in v.link_faces if f.normal.y < -0.2 and np.mean([[*l[u0].uv] for l in f.loops], axis=0) is not None]
    fc = [px[int(np.mean([l[u0].uv.y for l in f.loops]) * H) % H, int(np.mean([l[u0].uv.x for l in f.loops]) * W) % W] for f in ns]
    if any(0.7 < c[0] and 0.33 < c[1] < 0.6 and c[2] < 0.35 for c in fc): pts.append((v.co.x, v.co.z, v.co.y))
b0.free(); pts = np.array(pts); cell = {}
for p in pts:          # the outermost point of each little cell: not the mouth's inside
    q = (round(p[0] / 0.022), round(p[1] / 0.022))
    if q not in cell or p[2] < cell[q][2]: cell[q] = p
pts = np.array(list(cell.values())); terms = [(i, j) for i in range(7) for j in range(5) if i + j <= 6]; mono = lambda x, z: np.stack([(np.asarray(x) / .28) ** i * ((np.asarray(z) - .2) / .2) ** j for i, j in terms], -1)
w = np.ones(len(pts))
for _ in range(25):          # (points behind the skin, in a rib or a hole, count less and less)
    Q = mono(pts[:, 0], pts[:, 1]); co = np.linalg.solve((Q * w[:, None]).T @ Q + np.eye(len(terms)) * 0.004, (Q * w[:, None]).T @ pts[:, 2]); behind = pts[:, 2] - Q @ co; w = np.where(behind > 0.006, (0.006 / np.maximum(behind, 1e-6)) ** 2, 1)
off = behind[behind < 0.012]; print('SKIN', len(pts), 'points, off by', abs(off).mean().round(4), 'at most', abs(off).max().round(4))
def skin(x, z): return float(mono(x, min(max(z, 0.01), 0.40)) @ co)


made = [build('pumpkin_evil_surprised', 'surprised'), build('pumpkin_evil_dizzy', 'dizzy')]
if len(A) > 1:
    for o in made:
        t = o.data; u = t.uv_layers[0].data; cs = []
        for f in t.polygons: q = np.mean([u[i].uv for i in f.loop_indices], axis=0); cs.append([float(x) for x in px[int(q[1] * H) % H, int(q[0] * W) % W]])
        json.dump({'v': [list(v.co) for v in t.vertices], 'f': [list(f.vertices) for f in t.polygons], 'c': cs, 'n': [f.normal.y for f in t.polygons]}, open(A[1].replace('.json', '_' + o.name + '.json'), 'w'))
bpy.data.objects.remove(src)
bpy.ops.object.select_all(action='DESELECT')
for o in made: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=A[0], use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)

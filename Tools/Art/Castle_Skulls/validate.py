"""Castle skulls: reads the exported FBX back and compares it with the old meshes. blender -b --factory-startup -P validate.py -- skulls.fbx unity_dump.json
The dump (Unity's own numbers for the old meshes) is the coordinator's unity_skulls.json; without it only the health checks run."""
import bpy, bmesh, sys, os, json
from mathutils import Vector
a = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=a[0])
old = {k.split('#')[-1]: m for k, m in json.load(open(a[1], encoding='utf-8-sig'))['meshes'].items()} if len(a) > 1 else {}
PAIR = {'Stuffs': 'Skull_Blue', 'Chaos': 'Skull', 'Chip': 'Skull_2', 'Grump': 'Skull_3', 'Candle': 'Skull_and_Candle', 'Curse': 'Skull_and_Candle', 'Curse_Big': 'Skull_and_Candle_2', 'Neutral': 'Skull', 'Mask_000': 'Skull_Mask.000', 'Mask_002': 'Skull_Mask.002', 'Mask_003': 'Skull_Mask.003', 'Giant': 'Giant_Skull', 'Mini': 'Giant_Skull_Mini', **{'Drop_%03d' % i: 'Skull_drop.%03d' % i for i in range(5)}}
f = lambda v: ' '.join('%7.4f' % c for c in v); total = [0, 0]; wrong = []
for n, o in ((n, next(o for o in bpy.data.objects if o.name == 'Castle_Skull_' + n)) for n in PAIR):
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); bm.transform(o.matrix_world); V = [Vector((-v.co.x, v.co.z, -v.co.y)) for v in bm.verts]
    lo, hi = [min(v[i] for v in V) for i in range(3)], [max(v[i] for v in V) for i in range(3)]; tris = sum(len(q.verts) - 2 for q in bm.faces); uv = [l.uv for l in me.uv_layers[0].data]
    # islands: every shell must be closed and face outward
    seen, shells = set(), []
    for q in bm.faces:
        if q in seen: continue
        st, isl = [q], []
        while st:
            g = st.pop()
            if g in seen: continue
            seen.add(g); isl.append(g); st += [h for e in g.edges for h in e.link_faces if h not in seen]
        shells.append(sum(g.calc_center_median().dot(g.normal) * g.calc_area() for g in isl) / 3)
    split = me.corner_normals; bad_n = sum(1 for p in me.polygons for i in p.loop_indices if split[i].vector.dot(p.normal) < .05)
    faults = {'open edges': sum(1 for e in bm.edges if len(e.link_faces) != 2), 'loose points': sum(1 for v in bm.verts if not v.link_faces), 'empty faces': sum(1 for q in bm.faces if q.calc_area() < 1e-10 * max(1, max(o.dimensions))), 'shells inside out': sum(1 for s in shells if s <= 0), 'normals against the face': bad_n, 'uv outside': sum(1 for u in uv if not (0 <= u.x <= 1 and 0 <= u.y <= 1))}
    faults = {k: v for k, v in faults.items() if v}; m = old.get(PAIR[n]); ot = sum(len(t) for t in m['tris']) // 3 if m else 0; total[0] += ot; total[1] += tris
    print('## %-10s tris %5s -> %4d  shells %d  slots %d  %s' % (n, ot or '?', tris, len(shells), len(me.materials), 'OK' if not faults else 'FAULTS %s' % faults)); print('     new   min', f(lo), ' max', f(hi))
    if m: print('     old   min', f(m['min']), ' max', f(m['max'])); print('     diff  min', f(x - y for x, y in zip(lo, m['min'])), ' max', f(x - y for x, y in zip(hi, m['max'])))
    if faults: wrong.append(n)
    bm.free()
print('## %d meshes, triangles %d -> %d, faults in: %s' % (len(PAIR), *total, wrong or 'none')); print('## objects in the file:', len(bpy.data.objects))

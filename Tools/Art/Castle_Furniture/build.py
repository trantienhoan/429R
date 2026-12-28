"""blender -b --factory-startup -P build.py -- <out folder> <width> <height> <group, or model model ...>
Paints a group of models (furniture.GROUPS) into one atlas, and its cloths into a second one, once per season.
<out>/Castle.blend + Castle_<group>.png, _Normal.png, Castle_<group>_Cloth(.png, _Xmas.png, _Normal.png) + layout.pickle
(every corner's new place in the atlas; match.py lays it on Unity's own meshes: the shapes themselves never change)."""
import sys, os, time, pickle; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
from castle import *; import castle, furniture
a = sys.argv[sys.argv.index('--') + 1:]; OUT, SIZE, NAMES = a[0], (int(a[1]), int(a[2])), a[3:]; os.makedirs(OUT, exist_ok=True); T0 = time.time(); PAD = 6
GROUP = NAMES[0] if NAMES[0] in furniture.GROUPS else 'Test'; NAMES = furniture.GROUPS.get(NAMES[0], NAMES)
bpy.ops.wm.read_factory_settings(use_empty=True); charts = []; objs = {}; kept = []; files = {}

def fit(dv, wv):
    """Where the broken pieces lie in the whole thing: the shift that lays the most of their edges on its edges."""
    out = np.zeros(3)
    for k in range(3):
        d, w = np.unique(np.round(dv[:, k], 3)), np.unique(np.round(wv[:, k], 3)); near = (wv[:, k].min() + wv[:, k].max() - dv[:, k].min() - dv[:, k].max()) / 2; best = (-1, 0, near)
        for t in {round(float(y - x), 3) for x in (d[0], d[-1], d[len(d) // 2]) for y in w}:
            if abs(t - near) > .12: continue
            hit = (np.abs(d[:, None] + t - w[None]).min(1) < .0025).sum(); best = max(best, (hit, -abs(t - near), t))
        out[k] = best[2]
    return out
def load(paths):
    obs = []
    for f in ([paths] if isinstance(paths, str) else paths):
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=R + f); new = [o for o in bpy.data.objects if o not in was and o.type == 'MESH' and o.name.split('.')[0] not in ('Magical_Seed', 'The_Seed')]; obs += new
        for o in new: files[o] = f
    bpy.context.view_layer.update(); return obs, np.concatenate([np.array([o.matrix_world @ v.co for v in o.data.vertices]) for o in obs])
for name in NAMES:
    cfg = furniture.MODELS[name]; tree = bare = None; label = cfg.get('name', name); keep = cfg.get('keep', furniture.KEEP); t1 = time.time()
    for kind in ('fbx', 'drop'):
        if not cfg.get(kind): continue
        obs, V = load(cfg[kind]); whole = kind == 'fbx'
        if whole: lo = V.min(0); H = V[:, 2].max() - lo[2]; shift = -lo; WV = V + shift
        else: shift = fit(V, WV)
        model = dict(z=(0., H), seed=sum(map(ord, label)), sock=cfg.get('sock'), whole=whole, name=name, look='steel' if name.endswith('_steel') else '')
        pcs = [Piece(o, shift, cfg.get('label') if whole else cfg.get('drop_label')) for o in obs]
        for s in pcs:
            objs.setdefault(name + ('' if whole else '_drop'), []).append(s.o); s.old = np.array([tuple(u.uv) for u in s.o.data.uv_layers[0].data]); s.where = ['keep'] * len(s.polys)
            for p in s.parts:
                p.H, p.name, p.piece = H, label, s
                if any(k in p.mat for k in keep): p.role = 'keep'; continue
                p.role = guess(p, None, model['z']); fn = cfg.get('roles') if whole else cfg.get('drop_roles', cfg.get('roles'))
                if fn: fn(p, whole)
        if whole:
            def solid(ok):
                vs, ps = [], []
                for s in pcs:
                    k = len(vs); vs += [Vector(x) for x in s.v]; soft = {i for p in s.parts if not ok(p) for i in p.polys}; ps += [[k + j for j in q] for i, q in enumerate(s.polys) if i not in soft]
                return BVHTree.FromPolygons(vs, ps)
            tree = solid(lambda p: True); bare = solid(lambda p: not p.opt.get('season') and p.role != 'keep')      # the cloth is gone when it breaks
        for s in pcs:
            own = None
            for p in s.parts:
                if p.role == 'keep': continue
                for c in charts_of(p, model):
                    c.up = c.U[2]; c.atlas = 'cloth' if p.opt.get('season') else 'main'; shade_grid(c, tree if whole or p.opt.get('season') else bare, step=.024 if H < 1.2 else .036)
                    if c.covered > .94 and whole: c.role = 'hidden'
                    elif c.covered > .80 and not whole:                    # a side the furniture hid until it broke: fresh wood
                        c.role = 'raw' if p.role in WOOD else p.role; own = own or BVHTree.FromPolygons([Vector(x) for x in s.v], s.polys); shade_grid(c, own, step=.05, floor=None)
                    charts.append(c)
    print('## %-14s %5.1f s' % (name, time.time() - t1), {r: sum(c.role == r for c in charts if c.model['name'] == name) for r in sorted({c.role for c in charts if c.model['name'] == name})})
print('## charts', len(charts), 'at %.0f s' % (time.time() - T0))
def weight(c, base):
    """Pixels per metre along and across: what is seen up close gets the most room."""
    if c.atlas == 'cloth': return base * .55, base * .55
    iso = c.role in CLOTH or c.end or c.role in METAL or c.role in ('frame', 'split'); du, dv = (base * .66,) * 2 if c.role in CLOTH else (base * .8,) * 2 if iso else (base * .6, base)
    if c.role in METAL and max(c.w, c.h) < .1: du = dv = base
    k = .45 if c.role == 'raw' else .42 if c.N[2] < -.9 else .8 if c.role in ('panel', 'steel_dark') and c.w * c.h > .35 else 1.; return du * k, dv * k
sys.path.insert(0, 'C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-26/furniture'); from rig import game_mat; mats = {}
for atlas in ('main', 'cloth'):
    mine = [c for c in charts if c.atlas == atlas]; keep = []
    if not mine: continue
    for c in mine:                                              # equal sides share one place in the painting
        c.src = None
        if c.role == 'hidden': continue
        for k in keep:
            f = same(k, c)
            if f is not None: c.src, c.flip = k, f; break
        else: keep.append(c)
    W, HT = SIZE if atlas == 'main' else (max(1024, SIZE[0] // (1 if GROUP == 'Bedroom' else 1)), max(1024, SIZE[1] // 2)); lo, hi = 20., 1400.
    def lay(base):
        for c in keep: du, dv = weight(c, base); c.pw, c.ph = max(4, int(math.ceil(c.w * du))) + 2 * PAD, max(4, int(math.ceil(c.h * dv))) + 2 * PAD
        if max(c.pw for c in keep) > W: return None, 9e9
        return pack([(c.pw, c.ph) for c in keep] + [(16, 16)], W)
    for _ in range(9):
        m = (lo + hi) / 2; lo, hi = (m, hi) if lay(m)[1] <= HT else (lo, m)
    at, top = lay(lo); print('##', atlas, 'unique', len(keep), '%.0f px/m' % lo, 'atlas', W, HT, 'used', top)
    looks = []; T1 = time.time(); x, y = at[-1]; hid = ((x + 8) / W, 1 - (y + 8) / HT)
    for season in ((0, 1) if atlas == 'cloth' else (0,)):
        castle.SEASON = season; col = np.broadcast_to(COCOA * .5, (HT, W, 3)).copy(); nor = np.broadcast_to(np.array([.5, .5, 1.]), (HT, W, 3)).copy()
        for c, (x, y) in zip(keep, at):
            c.at = (x, y); us = c.u0 + (np.arange(c.pw) + .5 - PAD) * c.w / (c.pw - 2 * PAD); vs = c.v0 + c.h - (np.arange(c.ph) + .5 - PAD) * c.h / (c.ph - 2 * PAD); U, V = np.meshgrid(us, vs)
            pos, nrm, ins = locate(c, U, V); ao = bilinear(c.grid, (U - c.u0) / max(c.w, 1e-6), (V - c.v0) / max(c.h, 1e-6)); rgb, bend = paint(c, pos, nrm, c.pid, ao, max(c.w / (c.pw - 2 * PAD), c.h / (c.ph - 2 * PAD)))
            n = nrm; Pu = c.U - ((c.U * n).sum(-1) / np.maximum((n @ c.N), .05))[..., None] * c.N; Tn = unit(Pu); Bn = np.cross(n, Tn); q = unit(n + bend); q = np.stack([(q * Tn).sum(-1), (q * Bn).sum(-1), np.maximum((q * n).sum(-1), .2)], -1)
            col[y:y + c.ph, x:x + c.pw] = rgb; nor[y:y + c.ph, x:x + c.pw] = unit(q) * .5 + .5
        stem = OUT + '/Castle_' + GROUP + ('_Cloth' if atlas == 'cloth' else ''); png(stem + ('_Xmas' if season else '') + '.png', col)
        if not season: png(stem + '_Normal.png', nor)
    print('## painted in %.0f s' % (time.time() - T1)); mats[atlas] = game_mat('CASTLE_' + atlas, stem + '.png', stem + '_Normal.png', .15, .22)
    for c in mine:                                              # the new layout
        uv = c.piece.o.data.uv_layers[0].data
        for i in c.polys: c.piece.where[i] = atlas
        for (u, v, loops) in outline(c):
            k = c.src or c
            if c.role == 'hidden':
                for li in loops: uv[li].uv = hid
                continue
            if c.src: u = c.w - u if c.flip[0] else u; v = c.h - v if c.flip[1] else v
            X = k.at[0] + PAD + u / max(k.w, 1e-6) * (k.pw - 2 * PAD); Y = k.at[1] + PAD + (1 - v / max(k.h, 1e-6)) * (k.ph - 2 * PAD)
            for li, p, q in zip(loops, X, Y): uv[li].uv = (p / W, 1 - q / HT)
# what match.py needs, and a file to look at
done = {}; out = []
for c in charts: done[c.piece.o] = c.piece
for n, obs in objs.items():
    cl = bpy.data.collections.new(n); bpy.context.scene.collection.children.link(cl)
    for o in obs:
        if o not in done: continue
        s = done[o]; m = o.data; mw = o.matrix_world
        co = np.array([mw @ v.co for v in m.vertices]); new = [tuple(u.uv) for u in m.uv_layers[0].data]
        out.append(dict(file=files[o], name=o.name, polys=[dict(at=co[list(p.vertices)], old=s.old[list(p.loop_indices)], new=np.array([new[l] for l in p.loop_indices]), where=s.where[p.index], slot=p.material_index) for p in m.polygons]))
        slots = [mats.get('main'), mats.get('cloth')] + [furniture_mat for furniture_mat in m.materials]; wh = [{'main': 0, 'cloth': 1}.get(s.where[p.index], 2 + p.material_index) for p in m.polygons]; m.materials.clear()
        for x in slots: m.materials.append(x)
        for p, w in zip(m.polygons, wh): p.material_index = w
        for x in m.materials:
            k = x.name.split('.')[0] if x else ''
        for i, x in enumerate(slots):
            from rig import TEX
            if i > 1 and x and x.name.split('.')[0] in TEX: m.materials[i] = game_mat(x.name.split('.')[0])
        for q in o.users_collection: q.objects.unlink(o)
        cl.objects.link(o)
pickle.dump(out, open(OUT + '/layout.pickle', 'wb')); bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Castle.blend'); print('## done in %.0f s' % (time.time() - T0))

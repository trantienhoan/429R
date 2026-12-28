"""The playroom's Jenga blocks. blender -b --factory-startup -P blocks.py -- <out folder>
Brass keeps its own layout (each end has its own spot there). Wood: every side of the old layout lies on the same spot, so
the marked ends need a copy of the block with its own layout (same 8 corners, same faces)."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); from castle import *; import castle
N = 1024
def canvas(): y, x = np.mgrid[0:N, 0:N].astype(float) + .5; return x, y
X, Y = canvas()
def rect(x0, y0, x1, y1): return (X >= x0 - 7) & (X < x1 + 7) & (Y >= y0 - 7) & (Y < y1 + 7)
def chevron(cx, cy, w, up=(0, -1), t=.085, one=True):
    """Distance picture of an ivory chevron, w wide."""
    ux, uy = up; a = (X - cx) * -uy + (Y - cy) * ux; b = -((X - cx) * ux + (Y - cy) * uy); arm = np.abs(a); q = (b - arm * .72) / math.hypot(1, .72)
    r = w * t / .085 * .082; end = np.hypot(np.maximum(arm - w / 2, 0), 0); return np.hypot(np.abs(q), end) - r
def wood_side(x0, y0, x1, y1, m, seed, base=hx('#BE6B2E'), top=HONEY, rim=(1, 1, 1, 1)):
    """One long side: u along the grain. m = pixels per metre along, across."""
    u, v = (X - x0) / m[0], (Y - y0) / m[1]; w, h = (x1 - x0) / m[0], (y1 - y0) / m[1]; wob = noise(u * 1.6, v * 5, seed) * .035; g = noise(u * .9, (v + wob) * 34, seed + 2) * .6 + noise(u * 1.7, (v + wob) * 95, seed + 3) * .45 + noise(u * .5, (v + wob) * 11, seed + 4) * .7
    c = np.broadcast_to(base, (N, N, 3)) * (1 + .125 * g)[..., None]; c = mix(c, top, .16 * (1 - ss(0, h * .8, v))); c = mix(c, CHESTNUT, .22 * ss(h * .5, h, v)); c = mix(c, CHESTNUT, .22 * ss(.22, .4, noise(u * .55, (v + wob) * 17, seed + 5)))
    d = np.minimum(np.minimum(np.where(rim[0], u, 9), np.where(rim[1], w - u, 9)), np.minimum(np.where(rim[2], v, 9), np.where(rim[3], h - v, 9))); d = np.maximum(d, 0)
    return mix(c, light_of(mix(base, HONEY, .5)), .85 * np.exp(-(d / .008) ** 2) + .28 * np.exp(-(d / .028) ** 2)), d
def bev(nor, x0, y0, x1, y1, m, r=.011):
    u, v = (X - x0) / m[0], (Y - y0) / m[1]; w, h = (x1 - x0) / m[0], (y1 - y0) / m[1]; f = lambda d: .5 * np.exp(-(np.maximum(d, 0) / r) ** 2)
    n = np.stack([f(w - u) - f(u), f(v) - f(h - v), np.ones((N, N))], -1); return unit(n)
def end_wood(x0, y0, x1, y1, m, mark=True, up=(0, -1)):
    u, v = (X - x0) / m, (Y - y0) / m; s = (x1 - x0) / m; r = np.hypot(u - s * .45, v - s * .62); ring = np.sin(r * 130 + noise(u * 14, v * 14, 3) * 3)
    c = np.broadcast_to(hx('#8A4524'), (N, N, 3)) * (1 + .045 * ring + .05 * noise(u * 6, v * 6, 4))[..., None]; d = np.maximum(np.minimum(np.minimum(u, s - u), np.minimum(v, s - v)), 0)
    c = mix(c, COCOA, .30 * ss(.10, 0, d)); c = mix(c, light_of(mix(CHESTNUT, HONEY, .45)), .85 * np.exp(-(d / .008) ** 2) + .22 * np.exp(-(d / .026) ** 2)); h = np.zeros((N, N))
    if mark:
        q = chevron((x0 + x1) / 2, (y0 + y1) / 2 - (y1 - y0) * .10, (x1 - x0) * .42, up); c = mix(c, c * .55, .8 * np.exp(-np.clip(q - .5, 0, 99) / 5)); c = mix(c, IVORY * [.98, .93, .86], ss(1, -1, q)); h = -3 * ss(2, -3, q)
    return c, h
def brass(x0, y0, x1, y1, m, seed):
    u, v = (X - x0) / m[0], (Y - y0) / m[1]; w, h = (x1 - x0) / m[0], (y1 - y0) / m[1]; c = np.broadcast_to(hx('#AE8233'), (N, N, 3)) * (1 + .07 * noise(u * .9, v * 60, seed) + .10 * noise(u * 2, v * 3, seed + 1))[..., None]
    c = mix(c, hx('#D9AE52'), .38 * np.exp(-((v / h - .30) / .16) ** 2)); c = mix(c, hx('#7E5A1E'), .42 * ss(.55, 1, v / h)); d = np.maximum(np.minimum(np.minimum(u, w - u), np.minimum(v, h - v)), 0)
    return mix(c, hx('#F6D27A'), .80 * np.exp(-(d / .012) ** 2) + .25 * np.exp(-(d / .035) ** 2))
def end_brass(x0, y0, x1, y1, up):
    u, v = (X - x0) / (x1 - x0), (Y - y0) / (y1 - y0); d = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)); s = min(x1 - x0, y1 - y0); c = np.broadcast_to(hx('#C6963A'), (N, N, 3)) * (1 + .08 * noise(u * 5, v * 5, 8))[..., None]
    c = mix(c, hx('#F6D27A'), .75 * np.exp(-((d - .012) / .022) ** 2) + .5 * np.exp(-((d - .088) / .014) ** 2)); t = np.broadcast_to(PETROL * .92, (N, N, 3)) * (1 + .10 * noise(u * 5, v * 5, 9))[..., None]; t = mix(t, hx('#0A3238'), .65 * ss(.17, .105, d)); inside = ss(.100, .108, d); c = mix(c, t, inside); h = 4 * (1 - inside)
    for k in (-.17, .15):
        cx, cy = (x0 + x1) / 2 - up[0] * k * (x1 - x0), (y0 + y1) / 2 - up[1] * k * (y1 - y0); cx += up[0] * .10 * s; cy += up[1] * .10 * s
        q = chevron(cx, cy, s * .40, up, .075); c = mix(c, c * .5, .8 * np.exp(-np.clip(q - .5, 0, 99) / 4) * inside); c = mix(c, IVORY * [.98, .93, .86], ss(1, -1, q)); h = np.minimum(h, -2.5 * ss(2, -3, q)) if k < -9 else h - 2.5 * ss(2, -3, q)
    return c, h
def grad(h): gy, gx = np.gradient(h); return np.stack([-gx, gy, np.ones((N, N))], -1)
def put(col, nor, box, c, n): m = rect(*box); col[m] = np.clip(c, 0, 1)[m]; nor[m] = unit(n)[m]
# ---- the wood block's own layout (pixels): two long sides, two ends, the inside of the broken ones
SIDES = [(8, 8, 1016, 338), (8, 354, 1016, 684)]; ENDS = [(8, 700, 322, 1014), (338, 700, 652, 1014)]; RAW = (668, 700, 1016, 1014); M = (1008 / 1.493, 660)
def paint_wood():
    col = np.broadcast_to(COCOA, (N, N, 3)).copy(); nor = np.zeros((N, N, 3)); nor[..., 2] = 1
    for k, b in enumerate(SIDES): c, _ = wood_side(*b, M, 11 + 40 * k); put(col, nor, b, c, bev(None, *b, M))
    for b in ENDS: c, h = end_wood(*b, 628); put(col, nor, b, c, bev(None, *b, (628, 628)) + grad(h) * [1, 1, 0])
    c, _ = wood_side(*RAW, (900, 640), 77, WOOD['raw'][0] * .95, hx('#E8BC80'), rim=(0, 0, 0, 0)); n0 = np.zeros((N, N, 3)); n0[..., 2] = 1; put(col, nor, RAW, c, n0); return col, nor * .5 + .5
def paint_brass(ups):
    col = np.broadcast_to(hx('#B8892F'), (N, N, 3)).copy(); nor = np.zeros((N, N, 3)); nor[..., 2] = 1; V = lambda v: (1 - v) * N
    for k, (a, b) in enumerate(((.004, .490), (.5025, .995))): r = (a * N, V(.5935), b * N, V(.3775)); m = ((b - a) * N / 1.493, .216 * N / .5); put(col, nor, r, brass(*r, m, 5 + k), bev(None, *r, m, .016))
    for (a, b, c0, d), up in ups.items(): r = (a * N, V(d), b * N, V(c0)); c, h = end_brass(*r, up); m = ((b - a) * N / .5, (d - c0) * N / .5); put(col, nor, r, c, bev(None, *r, m, .016) + grad(h) * [1, 1, 0])
    return col, nor * .5 + .5
def wood_layout(o):
    """Sides on the two long pictures, ends on the end pictures (the mark points up), a broken board's inside on fresh wood."""
    m = o.data; mw = o.matrix_world.to_3x3(); uv = m.uv_layers[0].data; P = np.array([o.matrix_world @ v.co for v in m.vertices]); drop = 'Drop' in o.name; C = np.array([0, 0, .2465]) if drop or o.location.z > .1 else np.zeros(3); C = C + [round(o.location.x * 2) / 2 if not drop else 0, 0, 0]
    k = 0
    for p in m.polygons:
        n = np.array((mw @ p.normal).normalized()); a = int(np.argmax(np.abs(n))); c = np.array(o.matrix_world @ p.center) - C; out = c @ n > (.70 if a == 1 else .2); big = p.area * 1e-4 > .2
        for li, vi in zip(p.loop_indices, p.vertices):
            x, y, z = P[vi] - C
            if a == 1 and out: b = ENDS[0 if n[1] < 0 else 1]; s = (x if n[1] < 0 else -x) / .4997 + .5; t = z / .4995 + .5; q = (b[0] + s * (b[2] - b[0]), b[3] - t * (b[3] - b[1]))
            elif out: b = SIDES[0 if a == 2 else 1]; w = z if a == 0 else x; q = (b[0] + (y / 1.4933 + .5) * (b[2] - b[0]), b[3] - (w / .4997 + .5) * (b[3] - b[1]))
            else: b = RAW; w = (z if a == 0 else x) if a != 1 else x; s = y if a != 1 else z; q = ((b[0] + b[2]) / 2 + s / 1.5 * (b[2] - b[0]) * .98, (b[1] + b[3]) / 2 + w / .5 * (b[3] - b[1]) * .98)
            uv[li].uv = (q[0] / N, 1 - q[1] / N)
def brass_ups(obs):
    """Each end's spot on the old layout and which way is up there."""
    out = {}
    for o in sorted(obs, key=lambda o: not o.name.endswith('2')):      # .002 stands upright most often in the towers
        m = o.data; mw = o.matrix_world
        for p in m.polygons:
            n = mw.to_3x3() @ p.normal; n.normalize()
            if abs(n.y) < .9: continue
            z = [(mw @ m.vertices[v].co).z for v in p.vertices]; q = [m.uv_layers[0].data[l].uv for l in p.loop_indices]; a = np.array([(u.x, u.y) for u in q]); z = np.array(z); d = a[z > z.mean()].mean(0) - a[z < z.mean()].mean(0); up = (float(np.sign(d[0])) if abs(d[0]) > abs(d[1]) else 0., -float(np.sign(d[1])) if abs(d[1]) >= abs(d[0]) else 0.)
            lo, hi = a.min(0), a.max(0); key = (lo[0], hi[0], lo[1], hi[1])
            for k in out:
                if max(abs(x - y) for x, y in zip(k, key)) < .02: print('## same spot', o.name, up, out[k]); break
            else: out[key] = up; print('##', o.name, np.round(key, 3), up)
    return out
if __name__ == '__main__':
    OUT = sys.argv[sys.argv.index('--') + 1]; os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); B = R + 'Assets/Models/Bedroom_Stuffs/'; sets = {}
    for n, f in (('wood', 'Jenga_Block_Wood.fbx'), ('brass', 'Jenga_Block.fbx'), ('drop', 'Furniture_Drops/Jenga_Block_Drop.fbx')):
        was = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=B + f); bpy.context.view_layer.update(); sets[n] = [o for o in bpy.data.objects if o not in was]
    c, n = paint_wood(); png(OUT + '/Castle_Block_Wood.png', c); png(OUT + '/Castle_Block_Wood_Normal.png', n); c, n = paint_brass(brass_ups(sets['brass'])); png(OUT + '/Castle_Block_Brass.png', c); png(OUT + '/Castle_Block_Brass_Normal.png', n)
    import pickle; out = []; files = {'wood': B + 'Jenga_Block_Wood.fbx', 'drop': B + 'Furniture_Drops/Jenga_Block_Drop.fbx'}
    for k, f in files.items():
        for o in sets[k]:
            old = np.array([tuple(u.uv) for u in o.data.uv_layers[0].data]); wood_layout(o); new = np.array([tuple(u.uv) for u in o.data.uv_layers[0].data]); co = np.array([o.matrix_world @ v.co for v in o.data.vertices])
            out.append(dict(file=f[len(R):], name=o.name, polys=[dict(at=co[list(p.vertices)], old=old[list(p.loop_indices)], new=new[list(p.loop_indices)], where='main', slot=p.material_index) for p in o.data.polygons]))
    pickle.dump(out, open(OUT + '/layout.pickle', 'wb'))
    sys.path.insert(0, 'C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-26/furniture'); from rig import game_mat
    w = game_mat('BLOCK_WOOD', OUT + '/Castle_Block_Wood.png', OUT + '/Castle_Block_Wood_Normal.png', .15, .3); b = game_mat('BLOCK_BRASS', OUT + '/Castle_Block_Brass.png', OUT + '/Castle_Block_Brass_Normal.png', .18, .45)
    for k, obs in sets.items():
        cl = bpy.data.collections.new(k); bpy.context.scene.collection.children.link(cl)
        for o in obs:
            o.data.materials.clear(); o.data.materials.append(b if k == 'brass' else w)
            for p in o.data.polygons: p.material_index = 0
            for q in o.users_collection: q.objects.unlink(o)
            cl.objects.link(o)
    bpy.ops.wm.save_as_mainfile(filepath=OUT + '/Blocks.blend'); print('## saved')

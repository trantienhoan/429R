"""Pumpkin enemies: Everyday x Calm / Attack. -- <name,..>"""
NO_RUN = 1
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/weapons.py').read()); exec(open(JOB + 'bugs.py').read().split("def put(")[0].split("bpy.ops.wm.read_factory")[1].split("\n", 1)[1])
def put(col, gl, sel, c, cover, g): col[sel] = L(col[sel], c, cover); gl[sel] = gl[sel] * (1 - cover[:, None]) + g
ATLAS = 'M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png'; Bd = 'Models/Bedroom_Stuffs/'
PK = {'Pumpkin': (Bd + 'pumpkin_0.fbx', {}), 'Pumpkin_Runner': (Bd + 'pumpkin_3.fbx', {}), 'Pumpkin_Evil': (Bd + 'pumpkin_evil.fbx', {}), 'Pumpkin_Fat': (Bd + 'pumpkin_fat.fbx', dict(cheek=1)), 'Pumpkin_Bowling': (Bd + 'pumpkin_bowling_enemy.fbx', dict(band=1)), 'Pumpkin_Mob': ('Models/Enemies/Pumpkin_Mob.fbx', dict(top=.55)), 'Pumpkin_Boss': ('Models/Enemies/Pumpkin_Boss_Z.fbx', dict(top=1.72, N=2048))}
_a = None
def atlas():
    global _a
    if _a is None: im = tex(ATLAS); _a = np.empty(2048 * 2048 * 4, np.float32); im.pixels.foreach_get(_a); _a = _a.reshape(2048, 2048, 4)[..., :3]
    return _a
def classes(o):
    A_ = atlas(); me = o.data; ul = me.uv_layers[0].data; out = []
    for p in me.polygons:
        m = np.mean([ul[l].uv for l in p.loop_indices], 0) % 1; c = A_[min(2047, int(m[1] * 2048)), min(2047, int(m[0] * 2048))]; mx, mn = c.max(), c.min()
        if 1275 < (m[0] * 2048) < 1562 and 1222 < (m[1] * 2048) < 1562 and mx > .5 and c[0] > c[1] * 1.08: out.append('skin'); continue
        out.append('green' if c[1] >= c[0] * .97 and c[0] < .6 and mx > .28 and c[2] < c[1] * .8 else 'dark' if mx < .33 else 'recess' if (c[0] > .6 and c[1] > .55 and c[2] < .5) or (mn > .42) else 'skin')
    return np.array(out)
def recesses(obs, cls, top):
    """The carved openings: connected faces that aren't skin or stem -> list of (object, faces, centre, size)."""
    R = []
    for k, o in enumerate(obs):
        me = o.data; cen = np.array([p.center for p in me.polygons]); ok = np.isin(cls[k], ['dark', 'recess']) & (cen[:, 2] > top); par = {}
        def f(a):
            while par.setdefault(a, a) != a: a = par[a]
            return a
        for i in np.where(ok)[0]:
            v = me.polygons[i].vertices
            for q in v[1:]: par[f(q)] = f(v[0])
        G_ = {}
        for i in np.where(ok)[0]: G_.setdefault(f(me.polygons[i].vertices[0]), []).append(i)
        for fs in G_.values():
            co = np.array([me.vertices[v].co for i in fs for v in me.polygons[i].vertices]); ar = sum(me.polygons[i].area for i in fs); R.append((k, fs, (co.min(0) + co.max(0)) / 2, np.ptp(co, 0), ar))
    return R
def pumpkin(name):
    fbx, opt = PK[name]; obs = load(fbx); cls = [classes(o) for o in obs]; top = opt.get('top', -9); R = recesses(obs, cls, top); N = opt.get('N', 1024)
    allv = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs]); hv = allv[allv[:, 2] > top]; ctr = (hv.min(0) + hv.max(0)) / 2; big = [r for r in R if r[4] > .0008]
    d = np.sum([(r[2] - ctr) * r[4] for r in big if r[3].max() < .75 * np.ptp(hv, 0).max()], 0); d[2] = 0; fw = d / np.linalg.norm(d); fw = np.array([0, -1, 0.]) if fw[1] < -.97 else fw; rt = np.cross(fw, [0, 0, 1.]) * -1
    info = [((r[2] - ctr) @ rt, r[2][2], abs(r[3] @ np.abs(rt)), r[3][2], r[4], len(r[1])) for r in big]; print('##', name, 'forward', np.round(fw, 2), 'centre', np.round(ctr, 2)); [print('     opening u %.3f z %.3f w %.3f h %.3f area %.4f faces %d' % i) for i in sorted(info, key=lambda t: -t[1])]
    second_uv(obs); b = Bake(obs, N, 'Reskin'); w = ctx(b, obs); c0 = np.empty(b.n, object)
    for k in range(len(obs)): q = b.ob == k; c0[q] = cls[k][b.fa[q]]
    hd = b.P[:, 2] > top; u = (b.P - ctr) @ rt; z = b.P[:, 2]; front = (b.P - ctr) @ fw
    eyes = opt.get('eyes'); return obs, b, w, c0, u, z, front, hd, ctr, fw, rt, info
EYE = {'Pumpkin': (.130, .243, .068, .165), 'Pumpkin_Runner': (.133, .290, .074, .205), 'Pumpkin_Evil': (.129, .240, .056, .158), 'Pumpkin_Fat': (.174, .073, .050, -9), 'Pumpkin_Bowling': (.058, .066, .047, .044), 'Pumpkin_Mob': (.121, .806, .062, .738), 'Pumpkin_Boss': (.117, 2.056, .074, 1.985)}   # eye out, eye up, radius, top of the mouth
NOSE = {'Pumpkin': .160, 'Pumpkin_Runner': .169, 'Pumpkin_Mob': .701, 'Pumpkin_Bowling': -.003, 'Pumpkin_Evil': .151}   # below this, the middle is mouth; above it, nose
STEM = ('3C4A1E', '6B7F34', 'A3B552')
def skin_paint(w, u, z, zr):
    k = np.clip(.62 * w.t + .38 * np.clip((z - zr[0]) / (zr[1] - zr[0]), 0, 1), 0, 1); rnd = np.sin(np.abs(w.nf[:, 0]) * 91 + w.nf[:, 1] * 57 + w.nf[:, 2] * 33) % 1 - .5; c = ramp(k + rnd * .06, (.05, C('Sienna')), (.45, C('Pumpkin')), (.95, C('FFA23A')))
    return L(c, C('8E3418'), S(.62, .25, w.ao) * .55)
def paint_pumpkin(name, data):
    obs, b, w, c0, u, z, front, hd, ctr, fw, rt, info = data; ex, ez, er, mt = EYE[name]; a = np.abs(u); looks = {}; fr = (front > 0) & hd; rec = np.isin(c0, ['dark', 'recess']) & fr; zh = z[hd]; zr = (z.min(), z.max()) if name != 'Pumpkin_Boss' else None
    for mo in ('Calm', 'Attack'):
        g = np.zeros((b.n, 3), np.float32); c = skin_paint(w, u, z, zr or (z.min(), z.max()))
        if name == 'Pumpkin_Boss':
            for lo, hi in ((-.17, .95), (.95, 1.42), (1.42, 1.80), (1.80, 2.35)): q = (z >= lo) & (z < hi); w2 = W(); w2.t, w2.nf, w2.ao = w.t[q], w.nf[q], w.ao[q]; c[q] = skin_paint(w2, u[q], z[q], (lo, hi))
        gz = z[c0 == 'green'].min() if (c0 == 'green').any() else 9
        if name in ('Pumpkin', 'Pumpkin_Runner', 'Pumpkin_Evil', 'Pumpkin_Mob', 'Pumpkin_Fat'): c0 = np.where((c0 == 'skin') & (np.hypot(b.P[:, 0], b.P[:, 1]) < .075) & (z > gz + .03), 'green', c0)
        c = np.where((c0 == 'green')[:, None], G(w, *STEM), c); bone = np.isin(c0, ['dark', 'recess']) & ~hd; c = np.where(bone[:, None], G(w, *BONE), c)
        if name == 'Pumpkin_Mob': neck = np.isin(c0, ['recess', 'dark']) & hd & (front < .11) & (((z < .72) & (a < .05)) | (z < .60)); c = np.where(neck[:, None], G(w, *BONE), c); rec = rec & ~neck
        if name == 'Pumpkin_Fat': ins = np.isin(c0, ['dark']) & (w.ao < .6) & (np.hypot(b.P[:, 0], b.P[:, 1]) < .29) & (a < .11); c = np.where((np.isin(c0, ['dark', 'recess']) & ~((np.abs(a - ex) < .075) & (front > .1)))[:, None], C('Socket')[None], c)
        # skin round the face
        ue, ve = a - ex, z - ez; sk = (c0 == 'skin') & fr
        if name == 'Pumpkin_Bowling':
            bd = np.maximum(S(.020, .016, np.abs(z - .150)), S(.020, .016, np.abs(z + .118))) * (c0 == 'skin'); c = L(c, G(w, 'D9A86A', 'FFF2CB', 'FFFFFF'), bd)
        if name == 'Pumpkin_Fat': c = L(c, ramp(w.t, (.1, C('E08A14')), (.9, C('Gold'))), S(.105, .085, np.hypot((a - .245) * .9, z + .035)) * (c0 == 'skin') * (front > -.05) * .85)
        if mo == 'Calm': c = L(c, C('FF6F7F'), S(er * .75, er * .3, np.hypot(ue - er * .55, ve + er * 1.75)) * sk * .75)
        elif name not in ('Pumpkin_Bowling', 'Pumpkin_Fat'): c = L(c, C('8A2F16'), S(er * .34, er * .12, np.abs(ve - er * 1.05 - .5 * ue)) * S(er * 1.7, er * 1.1, np.abs(ue)) * sk * .6)
        # carved openings: dark inside, eyes seen from the front, a lit mouth
        c = np.where(rec[:, None], C('Socket')[None], c); mouth = rec & (z < np.where(a < (.042 if name == 'Pumpkin_Bowling' else .036), NOSE.get(name, mt), mt)) & (front > .1); eyez = np.flatnonzero(rec & ~mouth & (a > ex * .35)); nose = rec & ~mouth & (a <= ex * .35)
        cc, cv, gg = cartoon_eye(ue[eyez], ve[eyez], er * .92, mo, 'Amber', slant=.55, open_=.12 if mo == 'Attack' else 0); put(c, g, eyez, cc, cv, gg)
        if mo == 'Calm':
            zm = z[mouth]; h = np.clip((zm - zm.min()) / max(1e-4, np.ptp(zm)), 0, 1) if mouth.any() else zm; mm = ramp(h, (0, C('FFB43A')), (.35, C('C4501C')), (.8, C('Socket'))); tg = S(1.05, .9, np.hypot(a[mouth] / (ex * .62), (zm - zm.min()) / max(1e-4, np.ptp(zm)) / .42)) if mouth.any() else zm; c[mouth] = L(mm, C('FF6F8E'), tg); g[mouth] = mm * (S(.5, .0, h) * .55)[:, None]
        else:
            k = np.clip(1 - a[mouth] / (ex * 1.7), 0, 1); mm = ramp(k, (0, C('B01A78')), (.4, C('Danger')), (1, C('FFC4E6'))); c[mouth] = mm; g[mouth] = mm
            if name == 'Pumpkin_Boss': q = (c0 == 'skin') & (front > .1) & (z > 1.40) & (z < 1.80); kk = S(.15, .02, np.hypot(u[q], z[q] - 1.60)); c[q] = L(c[q], ramp(kk, (0, C('Danger')), (1, C('FFD0EC'))), kk); g[q] = C('Danger') * kk[:, None]
        looks[mo] = (c, g); b.image(f'{name}_Everyday_{mo}', c, f'{OUT}{name}_Everyday_{mo}.png', grow=8); b.image(f'{name}_Everyday_{mo}_Glow', g, f'{OUT}{name}_Everyday_{mo}_Glow.png', grow=8, bg=(0, 0, 0))
    return obs
if __name__ == '__main__':
    A_ = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); stage()
    if len(A_) > 1 and A_[1] == 'facts':
        for n in A_[0].split(','): pumpkin(n)
    else:
        i = 0
        for n in A_[0].split(','):
            d = pumpkin(n); obs = paint_pumpkin(n, d); V = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs]); top = PK[n][1].get('top'); lo, hi = V.min(0), V.max(0); f = d[9]; az = math.degrees(math.atan2(f[0], -f[1]))
            for lo_, hi_ in ([(lo, hi)] if top is None else [(lo, hi), (np.array([lo[0] * .45, lo[1], top]), np.array([hi[0] * .45, hi[1], hi[2]]))]):
                for mo in ('Calm', 'Attack'):
                    m = material(f'{n}_{mo}', tex(f'{OUT}{n}_Everyday_{mo}.png'), tex(f'{OUT}{n}_Everyday_{mo}_Glow.png'), 1.4, layer='Reskin'); s = 1 / max((hi_ - lo_)[[0, 2]]); ce = Vector((lo_ + hi_) / 2)
                    if top is not None and lo_[2] == top: s *= .85
                    for o in obs: q = place(o, m, (0, 0, 0)); q.matrix_world = Matrix.Translation((i % 6 * 1.15, (i // 6) * 6, 0)) @ Matrix.Rotation(math.radians(6), 4, 'X') @ Matrix.Rotation(math.radians(-az + 14), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-ce)
                    i += 1
            for o in obs: o.hide_render = True
        shot(f'{JOB}shots/pk_{A_[1]}.jpg', ((i - 1) * .575, 0, 0), 1.15 * i, 0, 0, (330 * i, 330))

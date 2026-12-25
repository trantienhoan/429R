"""The snow family (Christmas) and the ghost balloons (same in both themes): Calm / Attack.  -- <name,..> <suffix>"""
NO_RUN = 1
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/pumpkins.py').read().split("if __name__ == '__main__':")[0])
XM = 'Themes/Christmas/Models/'; PG = 'Models/PlayGround/'
SN = {'Snowball': (['pumpkin_0'], 'pumpkin_0_Face_2'), 'Snowball_Evil': (['Faceless_Snowballs'], 'pumpkin_evil_Face_4'), 'Snowball_Fat': (['pumpkin_fat_below', 'pumpkin_fat_upper'], None), 'Snowball_Bowling': (['pumpkin_bowling_enemy'], 'pumpkin_bowling_enemy_Face_6'),
      'Snowball_Mob_Head': (XM + 'Snowball_Mob_Head.fbx', None), 'Snowman_Boss': (XM + 'Snowman_Boss_Parts.fbx', None), 'Ghost_1': (PG + 'Ghost_Balloon_1.fbx', None), 'Ghost_2': (PG + 'Ghost_Balloon_2.fbx', None), 'Ghost_3': (PG + 'Ghost_Balloon_3.fbx', None)}
_p = None
def pal():
    global _p
    if _p is None: im = tex('Themes/Christmas/Textures/Xmas_Palette.png'); w, h = im.size; _p = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(_p); _p = _p.reshape(h, w, 4)[..., :3]
    return _p
def grab(name):
    f = SN[name][0]
    if isinstance(f, str): return load(f)
    obs = sum([load_asset(XM + 'Faces/Faceless_Snowballs.asset', n) for n in f], []); [o.data.shade_smooth() for o in obs]; return obs
def paint_snowbody(name):
    """The snowballs that wear the user's own drawn faces: only the snow is painted (one picture for Calm and Attack). The face stays a separate patch with the user's picture."""
    obs = grab(name); second_uv(obs); b = Bake(obs, 1024, 'Reskin'); w = ctx(b, obs); z = b.P[:, 2]; c = ice(w, .55 * (z - z.min()) / np.ptp(z) + .45 * w.t)
    if name == 'Snowball_Bowling': c = np.where((np.abs(z + .125) < .018)[:, None], G(w, '2A1B45', 'Plum', '6E4C93'), c)
    b.image(f'{name}_Christmas', c, f'{OUT}{name}_Christmas.png', grow=8); return obs + load_asset(XM + 'Faces/Snow_Face_Patches.asset', SN[name][1])
def islands(b, obs):
    """Every loose piece: (object, part) -> centre, size, normal side."""
    out = {}
    for k in range(len(obs)):
        for p in np.unique(b.part[b.ob == k]):
            q = (b.ob == k) & (b.part == p); P = b.P[q]; out[(k, int(p))] = (q, (P.min(0) + P.max(0)) / 2, np.ptp(P, 0))
    return out
def snow(name, N=1024):
    obs = grab(name); ghost = name.startswith('Ghost'); boss = name == 'Snowman_Boss'; N = 2048 if boss else N
    old = np.empty(0); P_ = atlas() if ghost else pal(); h_, w_ = P_.shape[:2]; me_uv = []
    for o in obs:
        ul = o.data.uv_layers[0].data; me_uv.append(np.array([[*np.mean([ul[l].uv for l in p.loop_indices], 0)] for p in o.data.polygons]))
    second_uv(obs); b = Bake(obs, N, 'Reskin'); w = ctx(b, obs); uv = np.zeros((b.n, 2), np.float32)
    for k in range(len(obs)): q = b.ob == k; uv[q] = me_uv[k][b.fa[q]]
    old = P_[np.clip((uv[:, 1] % 1 * h_).astype(int), 0, h_ - 1), np.clip((uv[:, 0] % 1 * w_).astype(int), 0, w_ - 1)]; sw = np.floor(uv[:, 0] * 32).astype(int); z = b.P[:, 2]
    if ghost: body = old.min(1) > .5; coal = old.max(1) < .35
    else: body = np.isin(sw, [0, 1]); coal = sw == 2
    I = islands(b, obs); looks = {}; front = b.P[:, 1] < 0
    ty = lambda q: (old[q].mean(0))
    # facial pieces: coals on the head, sorted into eyes, brows, mouth
    hz0 = {'Snowman_Boss': 1.80}.get(name, -9); pcs = [(k, *v) for k, v in I.items() if coal[v[0]].mean() > .5 and v[1][2] > hz0]; kind = {}
    onames = [o.name for o in obs]
    for (k, p), q, c, s in pcs:
        kind[(k, p)] = (c, s, q)
    rows = sorted([(round(float(v[0][2]), 3), round(float(v[0][0]), 3), round(float(v[0][1]), 3), np.round(v[1], 3).tolist(), onames[k[0]], k[1]) for k, v in kind.items()], reverse=True)
    if os.environ.get('FACTS'): print('##', name, 'body z', np.round([z[body].min(), z[body].max()], 2), len(obs), [n for n in onames]); [print('    ', r) for r in rows[:40]]
    return obs, b, w, old, sw, body, coal, I, kind, onames
def olduv(obs, b, P_, uvl):
    """The user's own texture colour at each texel (affine fit face -> old UV)."""
    h_, w_ = P_.shape[:2]; uv = np.zeros((b.n, 2), np.float32)
    for k, o in enumerate(obs):
        q = np.flatnonzero(b.ob == k); fa = b.fa[q]; od = np.argsort(fa); fs, st = np.unique(fa[od], return_index=True); st = list(st) + [len(od)]; me = o.data
        for i, f in enumerate(fs):
            r = q[od[st[i]:st[i + 1]]]; pl = me.polygons[f]; V = np.array([[*me.vertices[v].co, 1] for v in pl.vertices]); U = uvl[k][list(pl.loop_indices)]; uv[r] = np.c_[b.P[r], np.ones(len(r))] @ (np.linalg.pinv(V, rcond=1e-5) @ U)
    f = np.floor(uv); uv = uv - f; return P_[np.clip((uv[:, 1] * h_).astype(int), 0, h_ - 1), np.clip((uv[:, 0] * w_).astype(int), 0, w_ - 1)]
MOUTHZ = {'Snowball': .20, 'Snowball_Evil': .15, 'Snowball_Fat': .10, 'Snowball_Bowling': .02, 'Snowball_Mob_Head': .80, 'Snowman_Boss': 2.0}
def ice(w, t): return ramp(np.clip(t, 0, 1), (.02, C('493362')), (.20, C('8585C4')), (.44, C('C0D7F4')), (.78, C('EDF5FF')))
def paint_snow(name):
    uvs = {}; obs = grab(name)
    for k, o in enumerate(obs): uvs[k] = np.array([d.uv for d in o.data.uv_layers[0].data])
    for o in obs: bpy.data.objects.remove(o)
    obs, b, w, _, sw, body, coal, I, kind, on = snow(name); old = olduv(obs, b, pal(), uvs); z = b.P[:, 2]; mz = MOUTHZ[name]
    fw = np.array([.80, -.59, 0]) if name == 'Snowball_Bowling' else np.array([0, -1., 0]); rt = np.array([-fw[1], fw[0], 0]); H = [v for v in kind.values()]; eyes = [v for v in H if v[0][2] > mz]
    zs = [v[0][2] for v in eyes]; brow = [v for v in eyes if name in ('Snowball_Fat', 'Snowball_Bowling', 'Snowball_Mob_Head', 'Snowman_Boss') and v[0][2] > (max(zs) + min(zs)) / 2]; eye = [v for v in eyes if not any(v is q for q in brow)]; mouth = [v for v in H if v[0][2] <= mz]
    cx = float(np.mean([v[0] @ rt for v in eye])); u = b.P @ rt - cx; ex = float(np.mean([abs(v[0] @ rt - cx) for v in eye])); ez = float(np.mean([v[0][2] for v in eye])); er = float(np.mean([v[1][2] for v in eye])) * .5; mw = max([abs(v[0] @ rt - cx) for v in mouth] + [.01]); front = b.P @ fw; fr = front > np.percentile(front[body], 60); out = {}
    for mo in ('Calm', 'Attack'):
        g = np.zeros((b.n, 3), np.float32); c = old.copy()
        for k in range(len(obs)):
            q = body & (b.ob == k)
            if q.any(): lo, hi = (z[body].min(), z[body].max()) if name != 'Snowman_Boss' else (z[q].min(), z[q].max()); w2 = W(); w2.ao = w.ao[q]; hh = (z[q] - lo) / (hi - lo); c[q] = ice(w2, (.55 * hh + .45 * w.t[q]) if on[k] != 'Snowman_Base' else (.75 * hh + .25 * w.t[q]) * .95)
        if name == 'Snowball_Bowling': c = np.where((body & (np.abs(z + .125) < .018))[:, None], G(w, '2A1B45', 'Plum', '6E4C93'), c)
        coal_ = G(w, 'Night', '232A52', '4B558F'); c = np.where(coal[:, None], coal_, c)
        if mo == 'Calm': c = L(c, C('FF8FB0'), S(ex * .42, ex * .12, np.hypot((np.abs(u) - ex * 1.35), (z - ez + ex * .72) * 1.25)) * body * fr * .8)
        for e, si, q in eye:
            pu, pv = (b.P[q] @ rt - e @ rt) * np.sign(e @ rt - cx), z[q] - e[2]; R_ = si[2] * .5
            if name == 'Snowball_Evil':
                if mo == 'Attack': k = S(1, .1, np.hypot(pu, pv) / R_); c[q] = L(ramp(k, (0, C('Danger')), (1, C('FFD6EE'))), C('Danger'), 0); g[q] = c[q]
                else: c[q] = L(c[q], C('FFFFFF'), S(.32, .2, np.hypot(pu + R_ * .25, pv - R_ * .35) / R_))
            else:
                R2 = max(si[2], abs(si @ np.abs(rt))) * .5; r = np.hypot(pu, pv) / R2; su = pu * np.sign(e @ rt - cx)
                if mo == 'Calm': c[q] = L(c[q], C('Violet'), S(.95, .75, r) * S(.05, -.25, pv / R2) * .95); c[q] = L(c[q], C('FFFFFF'), S(.36, .27, np.hypot(su + R2 * .30, pv - R2 * .34) / R2)); c[q] = L(c[q], C('FFFFFF'), S(.17, .11, np.hypot(su - R2 * .30, pv + R2 * .28) / R2))
                else: lid = S(-.05, .05, pv / R2 - .30 - .45 * pu / R2); gl = ramp(np.clip(1 - r, 0, 1), (0, C('Danger')), (.45, C('Danger')), (.95, C('FFC4E6'))); c[q] = L(gl, C('Night'), lid); g[q] = gl * (1 - lid[:, None])
        for e, si, q in mouth:
            if mo == 'Attack': kk = np.clip(1 - abs(e @ rt - cx) / (mw * 1.15), 0, 1); k = np.clip(w.t[q], 0, 1); gl = L(np.repeat(C('Danger')[None], q.sum(), 0), C('FFD6EE'), k * (.25 + .6 * kk)); c[q] = gl; g[q] = gl * (.5 + .5 * kk)
            else: c[q] = L(c[q], C('Violet'), S(.35, .9, w.t[q]) * .35)
        for e, si, q in brow: c[q] = G_sel(w, q, 'Night', '3A1F4F', '7A4A9A') if mo == 'Calm' else G_sel(w, q, 'Night', '2A1036', 'B01A78')
        if name == 'Snowman_Boss' and mo == 'Attack': q = body & (front > .05) & (z > 1.38) & (z < 1.80); kk = S(.17, .02, np.hypot(u[q], z[q] - 1.58)); c[q] = L(c[q], ramp(kk, (0, C('Danger')), (1, C('FFD0EC'))), kk); g[q] = C('Danger') * kk[:, None]
        out[mo] = (c, g); save(b, name, 'Christmas', mo, c, g)
    return obs
def G_sel(w, q, *h): w2 = W(); w2.t = w.t[q]; return G(w2, *h)
def save(b, name, th, mo, c, g): b.image(f'{name}_{th}_{mo}', c, f'{OUT}{name}_{th}_{mo}.png', grow=8); b.image(f'{name}_{th}_{mo}_Glow', g, f'{OUT}{name}_{th}_{mo}_Glow.png', grow=8, bg=(0, 0, 0))
def paint_ghost(name):
    obs, b, w, _, _, body, coal, *_r = snow(name); o = obs[0]; cls = [np.array(['x'] * len(o.data.polygons), object)]; ul = o.data.uv_layers[0].data; A_ = atlas()
    for p in o.data.polygons: m = np.mean([ul[l].uv for l in p.loop_indices], 0) % 1; cls[0][p.index] = 'dark' if A_[int(m[1] * 2048), int(m[0] * 2048)].max() < .4 else 'x'
    R = [r for r in recesses(obs, cls, 2.3) if r[2][1] < -.05]; print('##', name, [(np.round(r[2], 3).tolist(), np.round(r[3], 3).tolist()) for r in R]); z = b.P[:, 2]; x = b.P[:, 0]; k0, k1 = z[body].min(), z[body].max()
    eye = [r for r in R if abs(r[2][0]) > .05]; mth = [r for r in R if abs(r[2][0]) <= .05]; ex = np.mean([abs(r[2][0]) for r in eye]); ez = np.mean([r[2][2] for r in eye])
    for mo in ('Calm', 'Attack'):
        g = np.zeros((b.n, 3), np.float32); c = np.where(body[:, None], ramp(np.clip(.6 * (z - k0) / (k1 - k0) + .4 * w.t, 0, 1), (.05, C('7A6AC8')), (.35, C('B7A4EE')), (.65, C('E2D8FF')), (.95, C('FFFFFF'))), G(w, 'Night', 'Socket', '4B3A78'))
        c = np.where((body & (z < 2.30))[:, None], G(w, 'Plum', 'Violet', 'B99AF0'), c); fr = body & (b.P[:, 1] < -.08)
        if mo == 'Calm': c = L(c, C('FF8FB0'), S(.062, .02, np.hypot(np.abs(x) - ex * 1.35, (z - ez + .115) * 1.3)) * fr * .85)
        else: c = L(c, C('5A3C9A'), S(.016, .006, np.abs(z - ez - .095 - .5 * (np.abs(x) - ex))) * S(.10, .06, np.abs(np.abs(x) - ex)) * fr * .8)
        for r in eye:
            q = np.isin(b.fa, r[1]); R2 = r[3][2] * .5; su = x[q] - r[2][0]; pu = su * np.sign(r[2][0]); pv = z[q] - r[2][2]; rr = np.hypot(pu, pv) / R2
            if mo == 'Calm': cc = np.repeat(C('Socket')[None], q.sum(), 0); cc = L(cc, C('Violet'), S(.95, .75, rr) * S(.0, -.3, pv / R2)); cc = L(cc, C('FFFFFF'), S(.36, .28, np.hypot(su + R2 * .22, pv - R2 * .34) / R2)); c[q] = L(cc, C('FFFFFF'), S(.17, .11, np.hypot(su - R2 * .25, pv + R2 * .30) / R2))
            else: lid = S(-.05, .05, pv / R2 - .25 - .5 * pu / R2); gl = ramp(np.clip(1 - rr, 0, 1), (0, C('Danger')), (.45, C('Danger')), (.95, C('FFC4E6'))); c[q] = L(gl, C('Socket'), lid); g[q] = gl * (1 - lid[:, None])
        for r in mth:
            q = np.isin(b.fa, r[1]); h = np.clip((z[q] - r[2][2]) / r[3][2] + .5, 0, 1); k = np.clip(1 - np.abs(x[q]) / (r[3][0] * .55), 0, 1)
            if mo == 'Calm': c[q] = L(np.repeat(C('Socket')[None], q.sum(), 0), C('FF6F8E'), S(1.0, .75, np.hypot(x[q] / (r[3][0] * .30), h / .55)))
            else: c[q] = ramp(k, (0, C('B01A78')), (.4, C('Danger')), (1, C('FFD6EE'))); g[q] = c[q]
        save(b, name, 'Both', mo, c, g)
    return obs
if __name__ == '__main__' and not globals().get('NO_SHOW'):
    A_ = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); stage(); i = 0
    for n in A_[0].split(','):
        gh = n.startswith('Ghost'); obs = paint_ghost(n) if gh else paint_snow(n); V = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs]); lo, hi = V.min(0), V.max(0); az = 53 if n == 'Snowball_Bowling' else 0
        for lo_, hi_ in ([(lo, hi)] if n != 'Snowman_Boss' else [(lo, hi), (np.array([-.36, lo[1], 1.75]), np.array([.36, hi[1], 2.35]))]):
            for mo in ('Calm', 'Attack'):
                f = f'{OUT}{n}_{"Both" if gh else "Christmas"}_{mo}'; m = material(f'{n}_{mo}', tex(f + '.png'), tex(f + '_Glow.png'), 1.4, layer='Reskin'); s = 1 / max((hi_ - lo_)[[0, 2]]); ce = Vector((lo_ + hi_) / 2)
                for o in obs: q = place(o, m, (0, 0, 0)); q.matrix_world = Matrix.Translation((i * 1.15, 0, 0)) @ Matrix.Rotation(math.radians(6), 4, 'X') @ Matrix.Rotation(math.radians(-az + 14), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-ce)
                i += 1
        for o in obs: o.hide_render = True
    shot(f'{JOB}shots/pk_{A_[1]}.jpg', ((i - 1) * .575, 0, 0), 1.15 * i, 0, 0, (330 * i, 330))

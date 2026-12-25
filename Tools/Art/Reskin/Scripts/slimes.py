"""Slimes (same look in both themes, body colour kept) + the boss bugs' rear. -- <name,..> <suffix>"""
NO_SHOW = 1
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/snow.py').read().split("if __name__ == '__main__' and not globals().get('NO_SHOW')")[0])
SL = {'Flying_Slime': 'Models/Enemies/Flying_Slime.fbx', 'Giant_Slime': 'Models/Enemies/Giant_Slime.fbx'}
def arr(im): w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)[..., :3]
FT = 'M_Textures/Flying_Slime/'; TINT = {'Flying_Slime': (.89, .15, .18), 'Giant_Slime': (.52, .31, .17)}
def paint_slime(name, N=1024):
    """Body stays white-ish (the material's tint gives the gameplay colour); eyes and mouth are carried by the glow map, so no tint can spoil them."""
    obs = load(SL[name]); b = Bake(obs, N); w = ctx(b, obs); uv = b.uvpx; smp = lambda f: (lambda T: T[(uv[:, 1] * T.shape[0]).astype(int), (uv[:, 0] * T.shape[1]).astype(int)])(arr(tex(FT + f)))
    old, em, base = smp('Flying_Slime_Paint.png'), smp('Flying_Slime_Emission.png').max(1), smp('Flying_Slime_Base.png'); P = b.P; x, z = P[:, 0], P[:, 2]; on = [o.name for o in obs]
    pid = b.ob * 100 + b.part; eyes = []; 
    for k in np.unique(pid):
        q = pid == k; e = P[q]; s_ = np.ptp(e, 0)
        if em[q].mean() > .35 and s_.max() < .3 * np.ptp(P[:, 0]): eyes.append((q, (e.min(0) + e.max(0)) / 2, s_))
    print('##', name, on, 'eyes', [(np.round(e[1], 3).tolist(), np.round(e[2], 3).tolist()) for e in eyes]); eq = np.any([e[0] for e in eyes], 0); dark = (old.max(1) < .36) & ~eq; inner = (em > .3) & ~eq
    mz = z[dark & (np.abs(x) < .3 * np.mean([abs(e[1][0]) for e in eyes])) & (P[:, 1] < 0)]; ex = np.mean([abs(e[1][0]) for e in eyes]); ez = np.mean([e[1][2] for e in eyes]); hole = dark | inner; nr = np.min([np.hypot(x - e[1][0], z - e[1][2]) / e[2][2] for e in eyes], 0); mouth = hole & (nr > 1.12) & (z < ez) ; out = {}
    for mo in ('Calm', 'Attack'):
        c = (old if name == 'Flying_Slime' else smp('Giant_Slime_Base.png')).copy(); g = np.zeros((b.n, 3), np.float32); c = np.where(hole[:, None], C('Socket') * .6, c)
        for q, e, s_ in eyes:
            R_ = s_[2] * .5; sg = np.sign(e[0]); pu, pv = (x[q] - e[0]) * sg, z[q] - e[2]; rr = np.hypot(pu, pv) / R_; su = x[q] - e[0]; c[q] = C('Night') * .5
            if mo == 'Calm': cc = np.repeat(C('FFF6E0')[None], q.sum(), 0); cc = L(cc, C('Night') * .3, S(.74, .66, rr)); cc = L(cc, C('FFFFFF'), S(.30, .23, np.hypot(su + R_ * .20, pv - R_ * .26) / R_)); g[q] = dim(L(cc, C('FFFFFF'), S(.15, .10, np.hypot(su - R_ * .24, pv + R_ * .24) / R_)), 1.7)
            else: lid = S(-.05, .05, pv / R_ - .15 - .6 * pu / R_); gl = ramp(np.clip(1 - rr, 0, 1), (0, C('Danger')), (.4, C('Danger')), (.95, C('FFC4E6'))); g[q] = gl * (1 - lid[:, None]) * .8
        zz = np.clip((z[mouth] - z[mouth].min()) / max(1e-4, np.ptp(z[mouth])), 0, 1); k = np.clip(1 - np.abs(x[mouth]) / (ex * 1.7), 0, 1)
        if mo == 'Calm': g[mouth] = L(np.repeat(C('5A1230')[None], mouth.sum(), 0), C('FF6F8E'), S(.7, .2, zz) * S(.15, .6, k)) * .62
        else: g[mouth] = ramp(k, (0, C('B01A78')), (.4, C('Danger')), (1, C('FFC4E6'))) * .8
        save(b, name, 'Both', mo, c, g)
    return obs
def dim(c, k):
    """Picture value that shows as colour c once the game multiplies the glow by k."""
    c = np.clip(c, 0, 1); l = np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92) / k; return np.where(l > .0031308, 1.055 * l ** (1 / 2.4) - .055, l * 12.92).astype(np.float32)
def tinted(m, col):
    """Puts a Tint colour between the picture and the shader, like the game's material."""
    nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = p.inputs['Base Color'].links[0].from_node; x = nt.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.label = x.name = 'Tint (B)'; x.location = (-90, 220); x.inputs[0].default_value = 1
    A_, B_ = [i for i in x.inputs if i.type == 'RGBA'][:2]; nt.links.new(t.outputs[0], A_); B_.default_value = (*[((v + .055) / 1.055) ** 2.4 if v > .04045 else v / 12.92 for v in col], 1); nt.links.new([o for o in x.outputs if o.type == 'RGBA'][0], p.inputs['Base Color']); t.location = (-400, 100); return m
def paint_butt(name):
    """The big rear the boss bugs carry: pumpkin (Everyday) or snow (Christmas). No face, so Calm = Attack."""
    if name == 'Boss_Rear_Pumpkin': obs = load(Bd + 'pumpkin_4.fbx'); cls = [classes(o) for o in obs]; second_uv(obs); b = Bake(obs, 1024, 'Reskin'); w = ctx(b, obs); c0 = cls[0][b.fa]; z = b.P[:, 2]; g_ = (c0 == 'green') | ((np.hypot(b.P[:, 0], b.P[:, 1]) < .075) & (z > .20)); c = skin_paint(w, b.P[:, 0], z, (z.min(), .22)); c = np.where(((c0 == 'dark') | (c0 == 'recess'))[:, None], G(w, 'C98A3E', 'FFD08A', 'FFE9C2'), c); c = np.where(g_[:, None], G(w, *STEM), c); th = 'Everyday'
    else: obs = load(XM + 'Snow_Butt.fbx'); second_uv(obs); b = Bake(obs, 1024, 'Reskin'); w = ctx(b, obs); z = b.P[:, 2]; c = ice(w, .55 * (z - z.min()) / np.ptp(z) + .45 * w.t); th = 'Christmas'
    b.image(f'{name}_{th}', c, f'{OUT}{name}_{th}.png', grow=8); return obs
if __name__ == '__main__' and not globals().get('NO_SHOW2'):
    A_ = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); stage(); i = 0
    for n in A_[0].split(','):
        rear = n.startswith('Boss_Rear'); obs = paint_butt(n) if rear else paint_slime(n); V = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs]); lo, hi = V.min(0), V.max(0); s = 1 / max((hi - lo)[[0, 2]]); ce = Vector((lo + hi) / 2)
        for mo in ('Calm', 'Attack'):
            if rear: m = material(n, tex(f'{OUT}{n}_{"Everyday" if "Pump" in n else "Christmas"}.png'), layer='Reskin')
            else: f = f'{OUT}{n}_Both_{mo}'; m = tinted(material(f'{n}_{mo}', tex(f + '.png'), tex(f + '_Glow.png'), 1.6), TINT[n])
            for o in obs: q = place(o, m, (0, 0, 0)); q.matrix_world = Matrix.Translation((i * 1.15, 0, 0)) @ Matrix.Rotation(math.radians(6), 4, 'X') @ Matrix.Rotation(math.radians(14 + (150 if rear and mo == 'Attack' else 0)), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-ce)
            i += 1
        for o in obs: o.hide_render = True
    shot(f'{JOB}shots/pk_{A_[1]}.jpg', ((i - 1) * .575, 0, 0), 1.15 * i, 0, 0, (330 * i, 330))

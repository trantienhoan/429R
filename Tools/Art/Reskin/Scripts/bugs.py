"""Paints the bugs: Everyday / Christmas x Calm / Attack, on the UVs the game already uses. python: bugs.py -- spider|spider3|roach|bee"""
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
WHO = sys.argv[sys.argv.index('--') + 1]; OUT = JOB + 'out/Textures/'; N = int(os.environ.get('N', 1024))
bpy.ops.wm.read_factory_settings(use_empty=True); stage(); En = 'Models/Enemies/'
def cartoon_eye(u, v, r, mood, iris, slant=.55, open_=.12):
    """Eye in its own flat space (centre 0,0, radius r; u grows AWAY from the nose). Returns colour, cover 0..1, glow colour."""
    u, v = u / r, v / r; d = np.sqrt(u * u + v * v); aa = .05; n = len(u); col = np.repeat(C('Socket')[None], n, 0); gl = np.zeros((n, 3), np.float32)
    if mood == 'Calm':
        cover = S(1.16 + aa, 1.16 - aa, d); col = L(col, C('Night'), S(1.0 + aa, 1.0 - aa, d) * .8)
        ir = S(.86 + aa, .86 - aa, d); icol = ramp((v + 1) / 2, (0, L(C(iris), C('Core'), .45)), (.45, C(iris)), (1, L(C(iris), C('Night'), .55)))
        col = L(col, icol, ir); col = L(col, C('Night'), S(.50 + aa, .50 - aa, np.sqrt(u * u + (v - .06) ** 2)))
        hi = np.maximum(S(.30 + aa, .30 - aa, np.sqrt((u + .24) ** 2 + (v - .36) ** 2)), S(.13 + aa, .13 - aa, np.sqrt((u - .30) ** 2 + (v + .34) ** 2)))
        col = L(col, C('FFFFFF'), hi)
    else:
        lid = slant * u + open_ - v                                    # > 0 below the slanted lid: low at the nose, high outside
        cover = S(1.16 + aa, 1.16 - aa, d) * S(-.42 - aa, -.42 + aa, lid)
        inn = S(.98 + aa, .98 - aa, d) * S(0, .08, lid); col = L(col, C('Night'), .5)
        g = ramp(np.clip(1 - d, 0, 1), (0, C('Danger')), (.45, C('Danger')), (.8, L(C('Danger'), C('FFFFFF'), .75))); col = L(col, g, inn); gl = g * inn[:, None]
    return col, cover, gl
def smile(u, v, w, drop, thick, mood, teeth=5, inside='Night', flat=1.0):
    """Mouth, centre 0,0, half width w. Calm = a small open grin with a tongue; Attack = a wide jagged lit grin."""
    x = np.clip(np.abs(u) / w, 0, 2); n = len(u); aa = thick * .18; col = np.repeat(C(inside)[None], n, 0); gl = np.zeros((n, 3), np.float32)
    if mood == 'Calm':
        top = drop * x * x * .55; bot = -drop * (1 - x * x) ; ins = S(-aa, aa, top - v) * S(-aa, aa, v - bot) * S(1 + .05, 1 - .05, x)
        t = S(aa, -aa, np.sqrt((u / (w * .55)) ** 2 + ((v + drop * .95) / (drop * .7)) ** 2) * drop - drop); col = L(col, C('FF6F8E'), t); return col, ins, gl
    zz = np.abs(((u / w * teeth) % 2) - 1); top = drop * (x ** 2 * .9 * flat + .25) - zz * thick * .8; bot = -drop * (1 - x * x) * .9 - thick * .3 + (1 - zz) * thick * .8 + x * x * drop * .7 * flat
    ins = S(-aa, aa, top - v) * S(-aa, aa, v - bot) * S(1.05, .98, x)
    rim = S(-aa, aa, top + thick * .35 - v) * S(-aa, aa, v - bot + thick * .35) * S(1.14, 1.08, x); g = L(C('Danger'), C('FFC4E6'), S(1, .1, x)); col = L(col, g, ins); return col, rim, g * ins[:, None]
def put(col, gl, sel, c, cover, g): col[sel] = L(col[sel], c, cover); gl[sel] = gl[sel] * (1 - cover[:, None]) + g
def tip(b, names, chain):
    return np.isin(b, names)
THEME = {'Everyday': dict(shell=('Sienna', 'Pumpkin', 'FFA23A'), groove='A9481A', leg=('4A2A2E', '7A463C', 'Chestnut'), foot=('E08A14', 'Gold'), iris='Violet', mask='4A2430', rim='5A2C22'),
         'Christmas': dict(shell=('Periwinkle', 'Ice', 'Frost'), groove='8F9BD6', leg=('4A2A2E', '7A463C', 'Chestnut'), foot=('E08A14', 'Gold'), iris='Violet', mask='Plum', rim='Plum')}
def shell(b, m, T, ribs=None, axis=None, zr=None):
    """Low-poly shell with a soft light from above: dark belly, bright top, each flat face a touch different."""
    t = b.tone()[m]; z0, z1 = zr or (b.P[m, 2].min(), b.P[m, 2].max()); h = (b.P[m, 2] - z0) / (z1 - z0); k = np.clip(.62 * t + .38 * h, 0, 1)
    rnd = (np.sin((b.nf[m] * [0, 1, 1]) @ np.array([12.9, 78.2, 37.7]) * 43.7 + np.abs(b.nf[m][:, 0]) * 91.3) % 1 - .5)
    c = ramp(k + rnd * .07, (0.05, C(T['shell'][0])), (.45, C(T['shell'][1])), (.95, C(T['shell'][2])))
    if ribs is not None: c = L(c, C(T['groove']), ribs * .62)
    return c
def leg_paint(b, m, T, joints):
    """Cocoa legs, a lighter knee, amber claws. joints: per texel 0 (hip) .. 1 (claw tip)."""
    t = b.tone(.6)[m]; j = joints[m]; c = ramp(t, (.1, C(T['leg'][0])), (.55, C(T['leg'][1])), (.95, C(T['leg'][2])))
    f = ramp(t, (.1, C(T['foot'][0])), (.9, C(T['foot'][1]))); return L(c, f, S(.46, .50, j))
def seg_fraction(b, obs, tips):
    """Along each claw bone: 0 where the bone starts, 1 at its far end."""
    out = np.zeros(b.n, np.float32)
    for k in range(len(obs)):
        for g in tips:
            q = (b.ob == k) & (b.bone == g)
            if not q.any(): continue
            P = b.P[q]; z = P[:, 2]; out[q] = np.clip((z.max() - z) / max(1e-5, np.ptp(z)), 0, 1)
    return out
def finish(name, b, looks):
    for (th, mo), (c, g) in looks.items():
        b.image(f'{name}_{th}_{mo}', c, f'{OUT}{name}_{th}_{mo}.png')
    g = looks[('Everyday', 'Attack')][1]; b.image(f'{name}_Attack_Glow', g, f'{OUT}{name}_Attack_Glow.png', bg=(0, 0, 0))
# ---------------------------------------------------------------------------------------------------- spider
def stem_angle(b, obs):
    """Angle from straight up, seen from each model's own body; where two models share a texel the larger one wins, so no half-painted stem."""
    U = np.zeros((b.N, b.N), np.float32)
    for o in obs:
        q = Bake([o], b.N) if len(obs) > 1 else b; bn = q.bone; m = ~((q.part > 0) | np.array(['_Up_0' in x or 'IK' in x or x.startswith('Jaw') or x == 'Head' for x in bn])); ce = (q.P[m].min(0) + q.P[m].max(0)) / 2; D = q.P - ce
        a = np.arccos(np.clip(D[:, 2] / np.maximum(np.linalg.norm(D, axis=1), 1e-6), -1, 1)); g = np.zeros((b.N, b.N), np.float32); g[q.mask] = np.where(m, a, 9); U = np.maximum(U, g)
    return U[b.mask]
def spider(models, name):
    obs = load(En + 'Spider_Smol_&_Anims.fbx', models); obs.sort(key=lambda o: models.index(o.name)); b = Bake(obs, N); looks = {}
    info = []
    for k, o in enumerate(obs):
        lp = loose_parts(o.data)
        for i in range(1, lp.max() + 1):
            v = np.array([o.data.vertices[q].co for f in np.where(lp == i)[0] for q in o.data.polygons[f].vertices]); info.append((k, i, (v.min(0) + v.max(0)) / 2, np.ptp(v, 0).max() / 2))
    eye = b.part > 0; bn = b.bone; legb = np.array(['_Up_0' in x or 'IK' in x for x in bn]); jaw = np.array([x.startswith('Jaw') for x in bn]); head = (bn == 'Head') & ~eye; body = ~(eye | legb | jaw | head)
    tips = [x for x in set(bn) if x.endswith('_04.L') or x.endswith('_04.R') or 'IK' in x]; jf = seg_fraction(b, obs, tips)
    print('texels body', body.sum(), 'head', head.sum(), 'eyes', eye.sum(), 'legs', legb.sum(), 'jaw', jaw.sum(), 'clash', int(b.clash.sum()), sorted(set(bn[jaw])), tips[:6])
    print({x:(int((bn==x).sum()), float((jf[bn==x]>.7).mean())) for x in tips})
    P = b.P; bodyc = (P[body].min(0) + P[body].max(0)) / 2
    for th, T in THEME.items():
        for mo in ('Calm', 'Attack'):
            c = np.zeros((b.n, 3), np.float32); g = np.zeros((b.n, 3), np.float32)
            D = P[body] - bodyc; phi = np.arctan2(np.abs(D[:, 0]), -D[:, 1]); rib = (.5 - .5 * np.cos(10 * phi)) ** 6 * S(.02, .10, np.hypot(D[:, 0], D[:, 1]))
            zr = (P[body, 2].min(), P[body, 2].max()); c[body] = shell(b, body, T, rib, zr=zr); up = stem_angle(b, obs)[body]
            c[body] = L(c[body], C('Pine') if th == 'Everyday' else C('Petrol'), S(.17, .13, up)); spike = P[body, 1] > bodyc[1] + 1e9
            c[legb] = leg_paint(b, legb, T, np.where(np.array([x.startswith('F_') for x in bn]), np.maximum(jf, S(.075, .065, P[:, 2])), S(.075, .065, P[:, 2])))
            c[jaw] = ramp(b.tone(.6)[jaw], (.1, C('7A463C')), (.6, C('Chestnut')), (.95, C('D98A4E')))
            fang = np.array(['Fang' in x for x in bn]); c[fang] = ramp(b.tone(.6)[fang], (.1, C('E08A14')), (.9, C('Gold')))
            H = P[head]; c[head] = shell(b, head, T, zr=zr); mk = np.zeros(len(H), np.float32)
            for (k, i, ce, r) in info:
                if r < .008 and False: continue
                q = np.abs(H - ce * [1, 1, 1]); d = np.linalg.norm(np.stack([np.abs(H[:, 0]) - abs(ce[0]), H[:, 1] - ce[1], H[:, 2] - ce[2]], 1), axis=1) * np.where(b.ob[head] == k, 1, 1); mk = np.maximum(mk, S(r * 1.75 + .003, r * 1.55 + .002, d))
            c[head] = L(c[head], C(T['mask']) if mo == 'Attack' else C('8585C4'), mk * (1 if mo == 'Attack' else 0 if th == 'Everyday' else .55))
            # mouth: the dark hollow between the fangs, and the two fangs at its sides
            hol = (H[:, 2] < .1885) & (np.abs(H[:, 0]) < .0225 + np.clip(.1885 - H[:, 2], 0, .1) * -.15) & (H[:, 1] < -.03)
            mouth = L(C('Socket')[None].repeat(len(H), 0), C('Berry'), S(.17, .15, H[:, 2]) * .8) if mo == 'Calm' else ramp(np.abs(H[:, 0]) / .022, (0, C('FFC4E6')), (1, C('Danger')))
            c[head] = np.where(hol[:, None], mouth, c[head]);
            if mo == 'Attack': g[head] = np.where(hol[:, None], mouth, 0)
            tooth = (H[:, 2] < .172) & ~hol & (H[:, 1] < -.07); c[head] = np.where(tooth[:, None], ramp((.172 - H[:, 2]) / .026, (0, C('Core')), (1, C('FFFFFF') if th == 'Everyday' else C('Sky') * .4 + C('FFFFFF') * .6)), c[head])
            # all eight eyes share one round patch of the texture (seen from the front, outward = +u): paint one eye there
            q = eye; u = (b.uvpx[q, 0] * 2048 - 1884) / 60; v = (b.uvpx[q, 1] * 2048 - 524) / 60
            cc, cv, gg = cartoon_eye(u, v, .98, mo, T['iris'], slant=.45, open_=.18); c[q] = L(np.repeat(C(T['mask'] if mo == 'Attack' else 'Night')[None], q.sum(), 0), cc, cv); g[q] = gg
            if mo == 'Calm':
                ch = S(.024, .010, np.linalg.norm(np.abs(H) * [1, .7, 1] - np.array([.054, .080 * .7, .186]), axis=1)); c[head] = L(c[head], C('FF7F9A'), ch * .75)
            looks[(th, mo)] = (c, g)
    finish(name, b, looks); return obs
def middle(b, obs):
    """Positions halfway between the look-alike models that share this texture (their facets differ by a few mm)."""
    G = np.zeros((b.N, b.N, 3), np.float32); W = np.zeros((b.N, b.N, 1), np.float32); own = np.zeros((b.N, b.N, 3), np.float32); own[b.mask] = b.P * [np.nan, 1, 1]; own[b.mask, 0] = np.abs(b.P[:, 0])
    for o in obs:
        q = Bake([o], b.N); p = q.P.copy(); p[:, 0] = np.abs(p[:, 0]); g = np.zeros((b.N, b.N, 3), np.float32); g[q.mask] = p; near = q.mask & (np.linalg.norm(g - own, axis=2) < .03); G[near] += g[near]; W[near] += 1
    out = np.where(W > 0, G / np.maximum(W, 1), own)[b.mask]; return out
def frame(b, m, c, n):
    """Flat eye space on the surface: u outward, v up, for the point c (right side) with normal n; texels m, mirrored to the right."""
    H = getattr(b, 'M', b.P)[m].copy(); H[:, 0] = np.abs(H[:, 0]); n = np.array(n, np.float32); n /= np.linalg.norm(n); ux = np.array([1, 0, 0]) - n * n[0]; ux /= np.linalg.norm(ux); vx = np.cross(n, ux); vx *= np.sign(vx[2]) or 1
    d = H - np.array(c, np.float32); nn = b.ns[m].copy(); nn[:, 0] = np.abs(nn[:, 0]); return d @ ux, d @ vx, (nn @ n), np.abs(d @ n)
def brow(u, v, r, slant=.55, off=.62, th=.16):
    u, v = u / r, v / r; l = v - (slant * u + off); return S(th + .04, th - .04, np.abs(l)) * S(1.05, .85, np.abs(u))
# ------------------------------------------------------------------------------------------------- cockroach
def roach():
    names = ['Cockroach_Smol_3', 'Cockroach_Smol_2', 'Cockroach_Smol']; obs = load(En + 'Cockroach_Smol_&_Anims.fbx', names); obs.sort(key=lambda o: names.index(o.name)); b = Bake(obs, N); b.M = middle(b, obs); looks = {}; bn = b.bone; P = b.P
    has = lambda *k: np.array([any(q in x for q in k) for x in bn])
    ant = has('Anten'); lid = has('wing_lid'); wing = has('wing') & ~lid; jaw = has('Jaw'); legb = has('_Up_0'); head = bn == 'Head'; body = ~(ant | lid | wing | jaw | legb | head); ax = np.abs(P[:, 0])
    H = P[head]; nh = b.ns[head]
    for th, T in THEME.items():
        plate = (C('Sienna'), C('Pumpkin'), C('FFA23A')) if th == 'Everyday' else (C('6F6FB4'), C('B9C4EE'), C('Frost')); rim = C('5A2418') if th == 'Everyday' else C('Violet') * .55 + C('Plum') * .45; face = C('3A1E28') if th == 'Everyday' else C('Plum'); dark = [C(x) for x in T['leg']]
        def plates(m): return ramp(np.clip(.7 * b.tone(.6)[m] + .3 * S(.10, .34, P[m, 2]), 0, 1) + (np.sin(b.nf[m][:, 1] * 91 + b.nf[m][:, 2] * 57) % 1 - .5) * .06, (.1, plate[0]), (.5, plate[1]), (.95, plate[2]))
        for mo in ('Calm', 'Attack'):
            c = np.zeros((b.n, 3), np.float32); g = np.zeros((b.n, 3), np.float32)
            y = (P[lid, 1] - P[lid, 1].min()) / np.ptp(P[lid, 1]); wid = np.interp(y, [0, .15, .45, .75, 1], [.105, .135, .150, .115, .02]); a = ax[lid] / np.maximum(wid, .02)
            k = plates(lid); under = b.nf[lid][:, 2] < -.05; k = L(k, plate[2], S(.10, .03, np.abs(a - .42)) * .35); k = L(k, rim, np.maximum(S(.012, .006, ax[lid]), S(.05, .02, y))); k[under] = ramp(b.tone()[lid][under], (0, dark[0]), (1, dark[1])); c[lid] = k
            c[wing] = ramp(b.tone()[wing], (.1, C('D98A4E')), (.9, C('Core'))) if th == 'Everyday' else ramp(b.tone()[wing], (.1, C('Periwinkle')), (.9, C('Frost')))
            seg = .5 + .5 * np.cos(P[body, 1] * 2 * math.pi / .055); c[body] = L(ramp(b.tone(.6)[body], (.05, dark[0]), (.6, dark[1]), (1, dark[2])), dark[0], (seg ** 6) * .7); tp = np.flatnonzero(body & (P[:, 2] > .17) & (P[:, 1] < .12) & (b.nf[:, 2] > .05)); c[tp] = plates(tp)
            c[legb] = L(ramp(b.tone(.6)[legb], (.1, dark[0]), (.55, dark[1]), (.95, dark[2])), ramp(b.tone(.6)[legb], (.1, C('E08A14')), (.9, C('Gold'))), S(.045, .036, P[legb, 2]))
            at = np.linalg.norm(P[ant] * [0, 1, 1] - [0, -.10, .22], axis=1); c[ant] = L(ramp(b.tone()[ant], (0, dark[0]), (1, dark[1])), C('Gold'), S(.80, .84, at / at.max()))
            c[jaw] = ramp(b.tone()[jaw], (0, C('E08A14')), (1, C('Core')))
            # head: the neck shield in the plate colour, a dark friendly face in front
            c[head] = plates(head); fm = S(-.052, -.060, H[:, 1] + .35 * (H[:, 2] - .19)) * S(.232, .222, H[:, 2]); c[head] = L(c[head], face, fm); c[head] = L(c[head], rim, S(.006, .003, np.abs(H[:, 1] + .35 * (H[:, 2] - .19) + .054)) * .9)
            u, v, fn, dn = frame(b, head, (.046, -.098, .181), (.10, -.76, .55)); cc, cv, gg = cartoon_eye(u, v, .0215, mo, 'Amber' if th == 'Everyday' else 'Violet', slant=.5, open_=.15); on = (fn > .05) & (dn < .03); put(c, g, np.flatnonzero(head)[on], cc[on], cv[on], gg[on])
            u2, v2, f2, d2 = frame(b, head, (0, -.119, .158), (0, -.95, .3)); cc, cv, gg = smile(u2, v2, .020, .011 if mo == 'Calm' else .006, .0075, mo, 4, inside='7A1830', flat=.4); on = (f2 > .1) & (d2 < .03); put(c, g, np.flatnonzero(head)[on], cc[on], cv[on], gg[on])
            if mo == 'Calm':
                ch = S(.016, .007, np.linalg.norm(np.abs(H) - [.074, -.082, .150], axis=1)); c[head] = L(c[head], C('FF7F9A'), ch * .8)
            else: br = brow(u, v, .0215, .5, .42, .2) * (fn > .05); c[head] = L(c[head], C('1A0E18'), br)
            looks[(th, mo)] = (c, g)
    finish('Cockroach', b, looks); return obs, b
# ------------------------------------------------------------------------------------------------------- bee
def bee():
    names = ['bee_smol_3', 'bee_smol_2', 'bee_smol']; obs = load(En + 'Bee_Smol_&_Anims.fbx', names); obs.sort(key=lambda o: names.index(o.name)); b = Bake(obs, N); b.M = middle(b, obs); looks = {}; bn = b.bone; P = b.P
    has = lambda *k: np.array([any(q in x for q in k) for x in bn])
    wing = has('Wing'); ant = has('Anten'); jaw = has('Jaw'); legb = has('_Up_0') & ~wing; head = (bn == 'Head') | has('Eye'); ab = has('Butt'); thx = ~(wing | ant | jaw | legb | head | ab); H = P[head]
    A0 = P[ab]; far = A0[A0[:, 1].argmax()]; near = A0[A0[:, 1] < A0[:, 1].min() + .03].mean(0); ax = far - near; Ln = np.linalg.norm(ax); ax /= Ln; ax[0] = 0; t = ((P - near) @ ax) / Ln; print('abdomen', near, far, Ln)
    for th, T in THEME.items():
        ev = th == 'Everyday'; base = ((C('C4600F'), C('Amber'), C('FFD673')) if ev else (C('Periwinkle'), C('Ice'), C('Frost'))); band = (C('3A1E22'), C('Cocoa')) if ev else (C('7E1230'), C('Berry')); dark = [C(x) for x in T['leg']]
        def soft(m, zr): return ramp(np.clip(.65 * b.tone(.55)[m] + .35 * (P[m, 2] - zr[0]) / (zr[1] - zr[0]), 0, 1), (.08, base[0]), (.5, base[1]), (.95, base[2]))
        for mo in ('Calm', 'Attack'):
            c = np.zeros((b.n, 3), np.float32); g = np.zeros((b.n, 3), np.float32); tt = t[ab]
            c[ab] = soft(ab, (.08, .30)); st = np.zeros(len(tt), np.float32)
            for m0 in (.13, .36, .59): st = np.maximum(st, S(.062, .054, np.abs(tt - m0)))
            c[ab] = L(c[ab], ramp(b.tone()[ab], (.1, band[0]), (.9, band[1])), st); sting = S(.735, .745, tt); hot = ramp(np.clip((tt - .74) / .26, 0, 1), (0, C('Sky')), (1, C('FFFFFF'))) if mo == 'Calm' else ramp(np.clip((tt - .74) / .26, 0, 1), (0, C('Danger')), (1, C('FFD0EC')))
            c[ab] = L(c[ab], hot, sting); g[ab] = hot * sting[:, None] * (1 if mo == 'Attack' else 0)
            c[thx] = ramp(b.tone(.6)[thx], (.05, dark[0]), (.6, dark[1]), (1, dark[2])) if ev else ramp(b.tone(.6)[thx], (.05, dark[0]), (.6, dark[1]), (1, dark[2])); fur = S(.06, .02, np.abs(P[thx, 2] - .30)) * 0
            c[legb] = L(ramp(b.tone(.6)[legb], (.1, dark[0]), (.55, dark[1]), (.95, dark[2])), ramp(b.tone(.6)[legb], (.1, C('E08A14')), (.9, C('Gold'))), S(.055, .045, P[legb, 2]))
            az = P[ant, 2]; c[ant] = L(ramp(b.tone()[ant], (0, dark[0]), (1, dark[1])), C('Gold'), S(.0, .012, az - (az.max() - .035)))
            c[jaw] = ramp(b.tone()[jaw], (0, C('D9A86A')), (1, C('Core')))
            w0 = b.uvpx[wing] * 2048; uu = (w0[:, 0] - 189) / 825; vv = (w0[:, 1] - 427) / 262; root = np.corrcoef(uu, np.abs(P[wing, 0]))[0, 1] > 0; uu = uu if root else 1 - uu
            wc = ramp(uu, (0, C('B9A6EA')), (.5, C('DCD6FA')), (1, C('FFFFFF'))) if not ev else ramp(uu, (0, C('E9C58A')), (.5, C('FFF0CF')), (1, C('FFFFFF')))
            vein = np.maximum(S(.030, .016, np.abs(vv - .5 - .10 * np.sin(uu * 3))), np.maximum(S(.022, .010, np.abs(vv - .5 - .42 * (uu - .25))), S(.022, .010, np.abs(vv - .5 + .42 * (uu - .25)))) * S(.22, .28, uu)); c[wing] = L(wc, C('FFC56A') if ev else C('C9A8F2'), vein * .8)
            c[head] = soft(head, (.19, .35)); 
            u, v, fn, dn = frame(b, head, (.053, -.167, .254), (.36, -.80, .42)); cc, cv, gg = cartoon_eye(u, v, .032, mo, 'Violet', slant=.5, open_=.18); on = (fn > .15) & (dn < .05); ih = np.flatnonzero(head); put(c, g, ih[on], cc[on], cv[on], gg[on])
            u2, v2, f2, d2 = frame(b, head, (0, -.205, .226 if mo == 'Calm' else .219), (0, -.93, -.2)); cc, cv, gg = smile(u2, v2, .024 if mo == 'Calm' else .030, .012 if mo == 'Calm' else .008, .0085, mo, 4, flat=.5); on = (f2 > .15) & (d2 < .06); put(c, g, ih[on], cc[on], cv[on], gg[on])
            if mo == 'Calm': ch = S(.018, .008, np.linalg.norm(np.abs(H) - [.066, .172, .214], axis=1)); c[head] = L(c[head], C('FF7F9A'), ch * .75)
            looks[(th, mo)] = (c, g)
    finish('Bee', b, looks); return obs, b
W_PX = 2000
def show(obs, name, views, w, h, gap, extra=1):
    for o in obs: o.hide_render = True
    i = 0
    for r, (az, el, z, foc) in enumerate(views):
        for j, (th, mo) in enumerate((a, m) for a in ('Everyday', 'Christmas') for m in ('Calm', 'Attack')):
            m = material(f'{name}_{th}_{mo}', tex(f'{OUT}{name}_{th}_{mo}.png'), tex(f'{OUT}{name}_Attack_Glow.png') if mo == 'Attack' else None, 1.6)
            for k, o in enumerate(obs):
                R = Matrix.Rotation(math.radians(el), 4, 'X') @ Matrix.Rotation(math.radians(az), 4, 'Z'); n = place(o, m, (0, 0, 0)); n.matrix_world = Matrix.Translation(((j * len(obs) + k) * gap, 0, -r * gap * .9)) @ R @ Matrix.Scale(z, 4) @ Matrix.Translation(-Vector(foc))
    cols = 4 * len(obs); rows = len(views); W = cols * gap; Hh = rows * gap * .9
    shot(f'{JOB}shots/{name}.jpg', (W / 2 - gap / 2, 0, -Hh / 2 + gap * .45), W, 0, 0, (W_PX, int(W_PX * Hh / W)))

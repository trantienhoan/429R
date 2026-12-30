"""The wooden sword and the wooden shield, new low-poly models after the GPT cards' CALM look (user 2026-12-30, "help me remodel and
re-paint this"). Same length, axes and hand as the old ones: sword = blade down -z, crossguard along y at the pivot, hilt up to z .198,
handle z .045 to .150, thin enough for the fist (at most 5 cm); shield = front +x, stands in y/z, a bar behind it at x -.078, z -.008:
where the fist is since the grips were moved (2026-12-30), so the hand holds something.
One small picture for both (New_Wooden_Gear.png, 64 px: a row of soft colour per material, faces only pick their shade).
Uses the helpers of model.py. build_gear() returns the two meshes."""
exec(open('K:/Repository/429R/Tools/Art/Reskin/Scripts/weapons_new/model.py', encoding='utf-8').read())
from mathutils import Vector
GEAR_PNG = ART + '/Textures/New_Wooden_Gear.png'
GEAR = {'gold': ('9E5405', 'EFA012', 'FFD24A'), 'plate': ('083A0C', '1D6817', '3F9A26'), 'lime': ('5C9C03', '9BD615', 'D2F54C'), 'edge': ('4E8A2C', '86BC48', 'CDEB92'),
        'grip': ('07240C', '1E5C1A', '438F2E'), 'wood': ('5B3118', '955C31', 'C89258'), 'dark': ('1B0F08', '3A2212', '5B3118'), 'spare': ('808080', 'A0A0A0', 'C0C0C0')}
def gear_picture():
    a = np.ones((64, 64, 4), np.float32)
    for i, k in enumerate(GEAR):
        c = np.array([[int(h[j:j + 2], 16) / 255 for j in (0, 2, 4)] for h in GEAR[k]]); t = np.linspace(0, 1, 64)
        a[i * 8:i * 8 + 8, :, :3] = np.stack([np.interp(t, (.05, .5, .95), c[:, j]) for j in range(3)], 1)[None]
    im = bpy.data.images.get('New_Wooden_Gear') or bpy.data.images.new('New_Wooden_Gear', 64, 64); im.pixels.foreach_set(a.ravel()); im.filepath_raw = GEAR_PNG; im.file_format = 'PNG'; im.save(); return im
class Gear(Mesh):
    """Faces marked '-' only close a part while its sides are found; they lie inside another part and are taken out at the end."""
    def strip(s, A, B, keys, ta, tb):
        for i in range(len(A)):
            j = (i + 1) % len(A); k = keys[i] if isinstance(keys, (list, tuple)) else keys; a = ta[i] if isinstance(ta, (list, tuple)) else ta; b = tb[i] if isinstance(tb, (list, tuple)) else tb
            s.face((A[i], A[j], B[j], B[i]), k, [a, a, b, b])
    def done(s, name, light=(.45, -.35, .82), lit=.15, noise=.035):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); b = bmesh.new(); b.from_mesh(me); tag = b.faces.layers.int.new('row'); b.faces.ensure_lookup_table()
        for i, f in enumerate(b.faces): f[tag] = i
        bmesh.ops.recalc_face_normals(b, faces=b.faces); uv = b.loops.layers.uv.new('UVMap'); rng = np.random.default_rng(4); L = Vector(light).normalized(); J = rng.uniform(-1, 1, len(s.f)) * noise; K = list(GEAR)
        s.open = sum(1 for e in b.edges if not e.is_manifold)
        for f in b.faces:
            i = f[tag]; f.smooth = False
            if s.k[i] == '-': continue
            tone = dict(zip(s.f[i], s.t[i])); e = f.normal.dot(L) * lit + J[i]
            for l in f.loops: l[uv].uv = (min(.97, max(.03, tone[l.vert.index] + e)), (K.index(s.k[i]) * 8 + 4) / 64)
        bmesh.ops.delete(b, geom=[f for f in b.faces if s.k[f[tag]] == '-'], context='FACES'); b.faces.layers.int.remove(tag)
        bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4]); b.to_mesh(me); b.free(); return me
def inset(P, d):
    """A ring of (y, z) points moved in by d (one number, or one per edge i -> i+1)."""
    n = len(P); d = d if isinstance(d, (list, tuple)) else [d] * n; area = sum(P[i][0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * P[i][1] for i in range(n)); sg = 1 if area > 0 else -1; L = []
    for i in range(n):
        a, b = Vector(P[i]), Vector(P[(i + 1) % n]); u = (b - a).normalized(); L.append((a + Vector((-u.y, u.x)) * sg * d[i], u))
    out = []
    for i in range(n):
        (p, u), (q, w) = L[i - 1], L[i]; c = u.x * w.y - u.y * w.x; t = ((q - p).x * w.y - (q - p).y * w.x) / c if abs(c) > 1e-6 else 0; r = p + u * t if abs(c) > 1e-6 else q; out.append((r.x, r.y))
    return out
HEART = [(.0, .0), (.15, .12), (.42, .38), (.56, .62), (.55, .82), (.41, .97), (.22, 1.02), (.07, .97), (0, .86)]; HEART_S = [(.0, .0), (.46, .40), (.57, .74), (.32, 1.02), (0, .84)]
def clover(m, q, mid, R, x0, x1, x2, small=False, up=1):
    """A raised clover on the +x (q 1) or -x side: three hearts with a fold and a bent stem. x0 = its foot, inside the plate; x1, x2 = under and over the bevel."""
    H = HEART_S if small else HEART; h = len(H) - 1; full = H + [(-w, l) for w, l in H[h - 1:0:-1]]
    for ang, t in ((84, .62), (-20, .34), (200, .52)):
        d = Vector((math.cos(math.radians(ang)) * q * up, math.sin(math.radians(ang)) * up)); s = Vector((-d.y, d.x)); at = lambda w, l: Vector(mid) + (s * w + d * (l + .035)) * R
        O = [at(w, l) for w, l in full]; I = [at(w * .84, .5 + (l - .5) * (.88 if l > .3 else .96)) for w, l in full]; ring3 = lambda x, P: m.pts([(x * q, p.x, p.y) for p in P])
        a, c = ring3(x0, O), ring3(x2, I); n = len(full); m.cap(a, '-'); b = None if small else ring3(x1, O)
        if small: m.strip(a, c, 'lime', t - .28, t - .10)
        else: m.strip(a, b, 'lime', t - .30, t - .22); m.strip(b, c, 'lime', t - .02, t + .14)
        right, left = [c[i] for i in range(0, h + 1)], [c[0]] + [c[i] for i in range(n - 1, h - 1, -1)]
        for side, e in ((right, .09), (left, -.07)): m.face(side, 'lime', [t + e * q - .16 if i in (c[0],) else t + e * q for i in side])
    C = [(.0, .04, .050), (-.12, -.95, .15)] if small else [(.0, .05, .055), (-.01, -.34, .080), (-.08, -.70, .110), (-.23, -1.02, .140)]; W = [Vector(mid) + Vector((y * q * up, z * up)) * R for y, z, _ in C]; ra = []; e_ = len(C) - 1
    for i, p in enumerate(W):
        u = (W[min(i + 1, e_)] - W[max(i - 1, 0)]).normalized(); s = Vector((-u.y, u.x)) * C[i][2] * R; ra.append(m.pts([(x * q, (p + s * e).x, (p + s * e).y) for x, e in ((x0, 1), (x1, 1), (x2 - .0004, .55), (x2 - .0004, -.55), (x1, -1), (x0, -1))]))
    for i in range(e_):
        for j, (k, t) in enumerate((('lime', .20), ('lime', .55), ('lime', .44), ('lime', .30), ('lime', .16), ('-', 0))): m.face((ra[i][j], ra[i][(j + 1) % 6], ra[i + 1][(j + 1) % 6], ra[i + 1][j]), k, t)
    m.cap(ra[0], '-'); m.cap(ra[-1], 'lime', .30)
def sword():
    m = Gear()
    # the blade: gold sides, a pale green bevel, a dark green plate; the tip is pale green all over
    P = [(-.065, -.020), (-.075, -.434), (0, -.541), (.075, -.434), (.065, -.020)]; side = ['gold', 'edge', 'edge', 'gold', '-']; at = lambda x, Q: m.pts([(x, y, z) for y, z in Q])
    O = {q: at(.0045 * q, P) for q in (1, -1)}; m.strip(O[1], O[-1], side, [.42, .80, .62, .30, 0], [.42, .80, .62, .30, 0])
    for q in (1, -1):
        G = at(.0115 * q, inset(P, [.0075, .0075, .0075, .0075, 0])); E = at(.0150 * q, inset(P, [.0190, .0210, .0210, .0190, 0]))
        m.strip(O[q], G, side, [.60, .86, .70, .46, 0], [.66, .90, .74, .50, 0]); m.strip(G, E, ['edge', 'edge', 'edge', 'edge', '-'], [.56, .70, .50, .40, 0], [.42, .58, .38, .28, 0])
        a, b, c, d, e = E; r = m.pts([(.0150 * q, 0, -.020), (.0165 * q, 0, m.v[b][2])])
        m.face((a, b, r[1], r[0]), 'plate', [.20, .62, .66, .26]); m.face((b, c, r[1]), 'plate', [.62, .74, .66]); m.face((e, d, r[1], r[0]), 'plate', [.12, .46, .52, .16]); m.face((d, c, r[1]), 'plate', [.44, .60, .50])
        # the vine: a thin raised line
        V = [(-.008, -.086, .0065), (-.003, -.122, .0088), (.010, -.154, .0096), (.0165, -.184, .0098), (.005, -.212, .0098), (-.0110, -.240, .0098), (-.0120, -.272, .0098), (.005, -.304, .0098), (.0170, -.336, .0094), (.0135, -.380, .0068)]; N = len(V) - 1; W = [Vector((y * q, z)) for y, z, _ in V]; S = []
        for i, p in enumerate(W):
            u, w = (W[max(i, 1)] - W[max(i, 1) - 1]).normalized(), (W[min(i + 1, N)] - W[min(i, N - 1)]).normalized(); n = Vector((-(u + w).y, (u + w).x)).normalized(); n *= V[i][2] / max(.6, n.dot(Vector((-w.y, w.x))))
            S.append(m.pts([(x * q, (p + n * f).x, (p + n * f).y) for x, f in ((.0140, 1), (.0182, .86), (.0182, -.86), (.0140, -1))]))
        for i in range(N):
            for j, (k, t) in enumerate((('lime', .46), ('lime', .78), ('lime', .30), ('-', 0))): m.face((S[i][j], S[i][(j + 1) % 4], S[i + 1][(j + 1) % 4], S[i + 1][j]), k, t + .06 * (i % 2) * (j == 1))
        m.cap(S[0], 'lime', .35); m.cap(S[N], 'lime', .55)
    # the crossguard's arms: wide at the ends, a little back towards the hand
    for s_ in (1, -1):
        cut = lambda y, slant, lo, hi, h, c: m.pts([(x, s_ * (y - slant * (z - lo) / (hi - lo)), z) for x, z in ((h - c, lo), (h, lo + c), (h, hi - c), (h - c, hi), (-h + c, hi), (-h, hi - c), (-h, lo + c), (-h + c, lo))])
        S = [cut(.030, 0, -.031, .030, .0230, .008), cut(.082, 0, -.030, .033, .0225, .008), cut(.126, .010, -.039, .045, .0230, .010), cut(.134, .012, -.031, .037, .0165, .008)]; F = [.62, .56, .46, .30, .24, .30, .46, .56]
        m.cap(S[0], '-'); m.strip(S[0], S[1], 'gold', [f - .10 for f in F], F); m.strip(S[1], S[2], 'gold', F, [f + .10 for f in F]); m.strip(S[2], S[3], 'gold', [f + .16 for f in F], [f + .10 for f in F]); m.cap(S[3], 'gold', .44)
    # the eight-sided middle with its clover, the same on both sides
    R8 = lambda x, r: m.pts([(x, a, -.004 + b) for a, b in ring(8, r, .5)])
    D = [R8(x, r) for x, r in ((-.0245, .0425), (-.0310, .0445), (-.0310, .0545), (-.0240, .0610), (.0240, .0610), (.0310, .0545), (.0310, .0445), (.0245, .0425))]
    for i, (a, b) in enumerate(((.16, .30), (.74, .62), (.62, .44), (.36, .36), (.44, .62), (.62, .74), (.30, .16))): m.strip(D[i], D[i + 1], 'gold', a, b)
    m.cap(D[0], 'plate', .26); m.cap(D[-1], 'plate', .26)
    for q in (1, -1): clover(m, q, (0, -.0060), .0355, .0235, 0, .0295, True, -1)
    # the handle: four bands of wrapping
    H = lambda z, f: m.pts([(a * .0235 * f, b * .0270 * f, z) for a, b in ring(8, 1, .5)]); Z = (.044, .080, .116, .152); prev = H(Z[0], 1.); m.cap(prev, '-'); sh = [.62, .74, .60, .42, .36, .48, .56, .60]
    for i in range(3):
        c = H(Z[i + 1] - .0035, 1.); m.strip(prev, c, 'grip', sh, [s - .22 for s in sh]); prev = c
        if i < 2: d, e = H(Z[i + 1] - .0012, .90), H(Z[i + 1] + .0018, 1.); m.strip(prev, d, 'grip', .10, .03); m.strip(d, e, 'grip', .03, .30); prev = e
    m.cap(prev, '-')
    # the pommel
    Q = [m.pts([(a * r * .88, b * r, z) for a, b in ring(8, 1, .5)]) for z, r in ((.146, .0350), (.154, .0455), (.177, .0465), (.198, .0310))]
    m.cap(Q[0], 'gold', .22); m.strip(Q[0], Q[1], 'gold', .30, .46); m.strip(Q[1], Q[2], 'gold', [.52, .62, .54, .40, .36, .40, .48, .52], [.62, .72, .64, .50, .44, .50, .58, .62]); m.strip(Q[2], Q[3], 'gold', .74, .60); m.cap(Q[3], 'gold', .66)
    return m
RIM = [(0, .240), (.200, .143), (.197, -.086), (.112, -.170), (0, -.240), (-.112, -.170), (-.197, -.086), (-.200, .143)]
def cut_at(P, a, sign):
    """The part of a ring of (y, z) points with sign * (y - a) >= 0."""
    out = []
    for i in range(len(P)):
        p, q = P[i], P[(i + 1) % len(P)]; dp, dq = sign * (p[0] - a), sign * (q[0] - a)
        if dp >= 0: out.append(p)
        if dp * dq < 0: t = dp / (dp - dq); out.append((p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t))
    return out
def shield():
    m = Gear(); at = lambda x, d: m.pts([(x, y, z) for y, z in inset(RIM, d)]) if d else m.pts([(x, y, z) for y, z in RIM])
    # the thick gold rim, from the plate's front round to its back. Edges: 0 top right, 1 right, 2 + 3 low right, 4 + 5 low left, 6 left, 7 top left
    S = [at(.0080, .0480), at(.0260, .0420), at(.0260, .0130), at(.0130, 0), at(-.0160, 0), at(-.0200, .0060), at(-.0200, .0360), at(-.0070, .0390)]
    lit = [.10, -.02, -.12, -.14, -.08, -.02, .08, .16]; T = [(.40, .50), (.56, .64), (.80, .58), (.42, .34), (.34, .30), (.42, .46), (.30, .16)]
    for i, (a, b) in enumerate(T): e = [-l for l in lit] if i == 0 else lit; m.strip(S[i], S[i + 1], 'gold', [a + l for l in e], [b + l for l in e])
    # the plate, folded down its middle
    p = S[0]; r = m.pts([(.0125, 0, m.v[p[1]][2]), (.0140, 0, m.v[p[2]][2]), (.0115, 0, m.v[p[3]][2])]); m.v[p[0]] = (.0085,) + m.v[p[0]][1:]
    for A, dt in (((p[0], p[1], p[2], p[3], p[4]), .0), ((p[0], p[7], p[6], p[5], p[4]), -.13)):
        m.face((A[0], A[1], r[0]), 'plate', [.62 + dt, .52 + dt, .66 + dt]); m.face((A[1], A[2], r[1], r[0]), 'plate', [.52 + dt, .24 + dt, .44 + dt, .66 + dt]); m.face((A[2], A[3], r[2], r[1]), 'plate', [.24 + dt, .16 + dt, .26 + dt, .44 + dt]); m.face((A[3], A[4], r[2]), 'plate', [.16 + dt, .12 + dt, .26 + dt])
    m.cap(S[-1], '-')
    clover(m, 1, (0, .014), .1080, .0060, .0200, .0265)
    # a stud on each side, through the rim
    for q in (1, -1):
        K = [m.pts([(x, q * .190 + a, .020 + b) for a, b in ring(10, r, .5)]) for x, r in ((-.0240, .0260), (-.0190, .0310), (.0300, .0310), (.0370, .0240))]
        m.cap(K[0], 'gold', .40); m.strip(K[0], K[1], 'gold', .34, .30); m.strip(K[1], K[2], 'gold', .26, .36); m.strip(K[2], K[3], 'gold', .76, .84); m.cap(K[3], 'gold', .56)
    # the back: planks, with dark gaps between them
    B = inset(RIM, .0360); E = (-.17, -.102, -.034, .034, .102, .17); g = .0018
    for i in range(5):
        P = cut_at(cut_at(B, E[i] + g, 1), E[i + 1] - g, -1); w = m.pts([(-.0085, y, z) for y, z in P]); t = (.34, .56, .42, .62, .40)[i]; m.flat = getattr(m, 'flat', []) + [len(m.f)]; m.face(w, 'wood', [t + .5 * z + .04 for _, z in P])
    m.flat.append(len(m.f)); m.face(m.pts([(-.0072, y, z) for y, z in B]), 'dark', .30)
    # the bar for the hand, on two feet
    for q in (1, -1):
        F = [m.pts([(x, q * (.080 + dy * w), -.008 + dz * h) for dy, dz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]) for x, w, h in ((-.0070, .0150, .0300), (-.0200, .0110, .0230), (-.0620, .0110, .0190), (-.0960, .0110, .0190), (-.1010, .0080, .0140))]
        m.cap(F[0], '-')
        for i in range(4): m.strip(F[i], F[i + 1], 'gold', [(.22, .46, .58, .40)[j] - .06 * (i == 0) for j in range(4)], [(.30, .54, .66, .48)[j] for j in range(4)])
        m.cap(F[4], 'gold', .72)
    Y = (-.072, -.036, 0, .036, .072); H = lambda y, r: m.pts([(-.078 + a * r, y, -.008 + b * r) for a, b in ring(8, 1, .5)])
    prev = H(Y[0], .0152); m.cap(prev, '-')
    for i in range(4):
        b, c = H(Y[i] + .020, .0180), H(Y[i + 1], .0152); sh = [.42, .62, .72, .62, .46, .36, .30, .32]
        m.strip(prev, b, 'grip', .10, sh); m.strip(b, c, 'grip', sh, .08); prev = c
    m.cap(prev, '-')
    return m
def gear_material():
    im = gear_picture(); ma = bpy.data.materials.get('New Wooden Gear') or bpy.data.materials.new('New Wooden Gear'); ma.use_nodes = True; t = ma.node_tree
    p = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = next((n for n in t.nodes if n.type == 'TEX_IMAGE'), None) or t.nodes.new('ShaderNodeTexImage'); i.image = im; i.location = (-400, 200)
    t.links.new(i.outputs[0], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .88; p.inputs['Metallic'].default_value = 0; return ma
def build_gear():
    ma = gear_material(); out = {}
    for n, f in (('Wooden_Sword', sword), ('Wooden_Shield', shield)):
        old = bpy.data.meshes.get('New_' + n)
        if old: old.name = '_old ' + n
        g = f(); me = g.done('New_' + n); me.name = 'New_' + n; out[n] = me
        # (A single sheet has no inside to tell its sides by: the planks look to the back.)
        me.materials.append(ma)
        for p in me.polygons:
            if all(abs(me.vertices[v].co.x + .0085) < 1e-5 or abs(me.vertices[v].co.x + .0072) < 1e-5 for v in p.vertices) and p.normal.x > 0: p.flip()
        me.update()
        if old: old.user_remap(me); bpy.data.meshes.remove(old)
    return out

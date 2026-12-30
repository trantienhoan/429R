"""The five bottles: cut glass with eight sides (the two big ones ten), a cork, a label over three of the sides; and their shards, cut along the old breaks."""
import bmesh
from kit import *

FLAT = .5                        # a side looks at +x (where the label is)
GLASS = .0055                    # how thick the shards are

# glass, label, rings from the foot (radius, height, turned half a step), the body's label band (from, to: heights), the neck's foot, cork (foot radius, top radius, foot, top)
# The last three rings are the neck's foot, the neck's top and the lip.
KINDS = {
    1: dict(n=8, glass='emerald', label='skull', rings=[(.0560, 0, 0), (.0688, .013, 0), (.0688, .188, 0), (.0540, .216, 1), (.0325, .228, 1)], band=(.050, .148), neck=.0325, lip=(.0470, .256, .285), cork=(.0215, .0283, .2687, .3112)),
    2: dict(n=8, glass='blue', label='label', rings=[(.0600, 0, 0), (.0690, .010, 0), (.0880, .118, 0), (.0850, .138, 1), (.0560, .156, 0), (.0325, .162, 0)], band=(.038, .094), neck=.0325, lip=(.0470, .192, .222), cork=(.0205, .0275, .2042, .2479)),
    3: dict(n=8, glass='amber', label='label', rings=[(.0760, 0, 0), (.0898, .015, 0), (.0898, .142, 0), (.0690, .186, 1), (.0325, .199, 1)], band=(.046, .106), neck=.0325, lip=(.0470, .223, .256), cork=(.0215, .0285, .2416, .2830)),
    4: dict(n=10, glass='emerald', label='label', rings=[(.0880, 0, 0), (.1010, .015, 0), (.1010, .125, 0), (.0890, .170, 1), (.0400, .222, 0)], band=(.036, .100), neck=.0400, lip=(.0525, .268, .296), cork=(.0290, .0402, .2793, .3343)),
    5: dict(n=10, glass='blue', label='label', rings=[(.0620, 0, 0), (.0980, .034, 1), (.1132, .072, 0), (.1132, .126, 0), (.0860, .168, 1), (.0400, .201, 0)], band=(.072, .126), neck=.0400, lip=(.0525, .248, .275), cork=(.0290, .0402, .2632, .3145)),
}
# Where the old pieces broke apart: each piece keeps what lies under all of its planes (n . p <= d).
CUTS = {
    1: {0: [((.735, 0, .678), .0069), ((.291, .945, .147), .1002)], 2: [((.354, -.928, -.112), -.1980)],
        3: [((-.289, -.945, -.150), -.1010), ((.009, -.991, .132), -.1025), ((-.356, .928, .110), .1970)], 4: [((-.007, .991, -.132), .1019), ((-.735, 0, -.678), -.0075)]},
    2: {1: [((.109, -.876, -.469), -.0843)], 2: [((-.176, .878, .445), .0829), ((-.949, .145, -.281), .0098)], 3: [((-.052, .871, .489), .0826), ((.949, -.136, .284), -.0108)]},
    3: {1: [((.572, -.816, .089), -.0780), ((.622, -.219, -.752), -.0277)], 2: [((.357, -.818, .450), -.0754), ((-.619, .212, .756), .0263)], 3: [((-.567, .818, -.094), .0762), ((-.356, .819, -.450), .0737)]},
    4: {1: [((.152, -.840, -.521), -.1558), ((.460, -.838, .293), -.1541)], 2: [((-.354, 0, -.935), -.0008), ((-.458, .839, -.296), .1518)], 3: [((.354, 0, .935), -.0006), ((-.149, .839, .523), .1526)]},
    5: {1: [((.037, -.797, -.603), -.1035), ((-.381, -.885, .269), -.1239)], 2: [((-.355, .190, .915), .0163), ((-.039, .795, .606), .1012)], 3: [((.380, .884, -.273), .1224), ((.355, -.191, -.915), -.0180)]},
}
CORK_PART = {1: 1, 2: 0, 3: 0, 4: 0, 5: 0}


def turn(half): return FLAT if not half else 0.


def band(m, N, low, high, cell, key, top, flip=1, tone=1.0):
    """The glass between two rings ((r, y, half) each): flat sides if they stand alike, else a zigzag of facets."""
    (r0, y0, h0), (r1, y1, h1) = low, high; a, b = ring(r0, y0, N, turn(h0)), ring(r1, y1, N, turn(h1))
    mid = V(0, (y0 + y1) / 2, 0)
    def out(*p): c = sum(p, V(0, 0, 0)) / len(p) - mid; return c * flip
    kw = dict(foot=0, top=top, base=tone)
    if h0 == h1:
        for i in range(N): j = (i + 1) % N; facet(m, [a[i], a[j], b[j], b[i]], cell, out(a[i], a[j], b[j], b[i]), key=(key, i), **kw)
        return
    # A corner of the turned ring stands over the middle of the other's side.
    s = 0 if h1 else 1
    for i in range(N):
        j = (i + 1) % N
        if h1:  # a has corners at i + .5, b at i: over side a[i]-a[i+1] stands b[i+1]
            facet(m, [a[i], a[j], b[j]], cell, out(a[i], a[j], b[j]), key=(key, i, 0), **kw); facet(m, [b[i], b[j], a[i]], cell, out(b[i], b[j], a[i]), key=(key, i, 1), **kw)
        else:
            facet(m, [b[i], b[j], a[j]], cell, out(b[i], b[j], a[j]), key=(key, i, 0), **kw); facet(m, [a[i], a[j], b[i]], cell, out(a[i], a[j], b[i]), key=(key, i, 1), **kw)


def labelled(m, N, low, high, cell, label, y0, y1, top):
    """The body's sides, with the label over the three that look at +x."""
    (r0, h0, _), (r1, h1, _) = low, high; at = lambda y: r0 + (r1 - r0) * (y - h0) / (h1 - h0)
    rows = [h0] + ([y0] if y0 > h0 + 1e-4 else []) + ([y1] if y1 < h1 - 1e-4 else []) + [h1]; rings = [ring(at(y), y, N, FLAT) for y in rows]
    kw = dict(foot=0, top=top)
    for i in range(N):
        j = (i + 1) % N; look = V(math.cos(2 * math.pi * (i + 1) / N), 0, math.sin(2 * math.pi * (i + 1) / N)); k = {N - 2: 0, N - 1: 1, 0: 2}.get(i)
        if k is None:
            # (Next to the label the side has the label's corners too, so no gap can show between them.)
            first = [q[i] for q in rings[1:-1]] if i == 1 else []; last = [q[j] for q in rings[1:-1]] if j == N - 2 else []
            facet(m, [rings[0][i], rings[0][j]] + last + [rings[-1][j], rings[-1][i]] + first[::-1], cell, look, key=('body', i), **kw); continue
        for q in range(len(rows) - 1):
            p = [rings[q][i], rings[q][j], rings[q + 1][j], rings[q + 1][i]]
            if abs(rows[q] - y0) < 1e-4:
                # Seen from outside +z is to the right.
                m.face(p, [layout.uv(label, k / 3, 0), layout.uv(label, (k + 1) / 3, 0), layout.uv(label, (k + 1) / 3, 1), layout.uv(label, k / 3, 1)], look)
            else: facet(m, p, cell, look, key=('body', i), **kw)


def outside(m, k, top):
    c, rings, N = k['glass'], k['rings'], k['n']
    foot = ring(rings[0][0], rings[0][1], N, turn(rings[0][2])); facet(m, foot, c, (0, -1, 0), foot=0, top=top, noise=0)
    done = False
    for i, (a, b) in enumerate(zip(rings, rings[1:])):
        if not done and a[1] <= k['band'][0] + 1e-6 and b[1] >= k['band'][1] - 1e-6: labelled(m, N, a, b, c, k['label'], *k['band'], top); done = True
        else: band(m, N, a, b, c, i, top)
    h = rings[-1][2]; r, y0, y1 = k['lip']; t = .004
    n = (k['neck'], rings[-1][1], h); u = (k['neck'], y0, h)
    band(m, N, n, u, c, 'neck', top, tone=1.06); band(m, N, u, (r, y0 + t, h), c, 'lip0', top); band(m, N, (r, y0 + t, h), (r, y1 - t, h), c, 'lip1', top, tone=1.16); band(m, N, (r, y1 - t, h), (r - t, y1, h), c, 'lip2', top, tone=1.16)


def cork(m, k):
    N = k['n']; r0, r1, y0, y1 = k['cork']; h = turn(k['rings'][-1][2]); a, c = ring(r0, y0, N, h), ring(r1 - .004, y1, N, h)
    b = ring(r1 * 1.035, y1 - .004, N, h)
    for i in range(N):
        j = (i + 1) % N
        for p, q, tone in ((a, b, .92), (b, c, 1.12)): facet(m, [p[i], p[j], q[j], q[i]], 'cork', p[i] + p[j] - V(0, p[i].y * 2, 0), base=tone, foot=y0, top=y1, rise=-.10, key=('cork', i))
    facet(m, c, 'cork', (0, 1, 0), base=1.10, rise=0, noise=0); facet(m, a, 'cork', (0, -1, 0), base=.8, rise=0, noise=0)


def whole(k):
    m = Model(); N = k['n']; top = k['cork'][3]; outside(m, k, top)
    # The top of the lip goes in to the cork.
    h = k['rings'][-1][2]; r, y0, y1 = k['lip']; r0, r1, c0, c1 = k['cork']; inner = r0 + (r1 - r0) * (y1 - c0) / (c1 - c0) - .0005
    a, b = ring(r - .004, y1, N, turn(h)), ring(inner, y1, N, turn(h))
    for i in range(N): j = (i + 1) % N; facet(m, [a[i], a[j], b[j], b[i]], k['glass'], (0, 1, 0), base=1.05, foot=0, top=top, key=('mouth', i))
    c = Model(); cork(c, k); m.faces += [f for f in c.faces if max(p.y for p in f[0]) > c0 + 1e-4]        # (not its foot: it's inside)
    return m


def shell(k):
    """The empty glass with an inside: closed all round, so a cut shows its thickness."""
    m = Model(); N = k['n']; top = k['cork'][3]; outside(m, k, top); c, t = k['glass'], GLASS; rings = k['rings']
    r, y0, y1 = k['lip']; h = rings[-1][2]
    inner = [(max(q[0] - t * 1.15, .012), q[1] + (t if i == 0 else 0), q[2]) for i, q in enumerate(rings)] + [(k['neck'] - t * 1.15, y1, h)]
    if inner[1][1] <= inner[0][1] + .003: inner[1] = (inner[1][0], inner[0][1] + .006, inner[1][2])
    for i, (a, b) in enumerate(zip(inner, inner[1:])): band(m, N, a, b, c, ('in', i), top, flip=-1, tone=.74)
    facet(m, ring(inner[0][0], inner[0][1], N, turn(inner[0][2])), c, (0, 1, 0), base=.8, foot=0, top=top, noise=0)
    a, b = ring(r - .004, y1, N, turn(h)), ring(inner[-1][0], y1, N, turn(h))
    for i in range(N): j = (i + 1) % N; facet(m, [a[i], a[j], b[j], b[i]], c, (0, 1, 0), base=1.05, foot=0, top=top, key=('mouth', i))
    return m


def cut(m, planes, cell):
    """What of a closed model lies under every plane; the cut faces are bright, like the edge of broken glass."""
    bm = bmesh.new(); layer = bm.loops.layers.uv.new('UVMap'); index = {}
    for q, u in m.faces:
        vs = []
        for p in q:
            k = (round(p.x, 6), round(p.y, 6), round(p.z, 6))
            if k not in index: index[k] = bm.verts.new(p)
            vs.append(index[k])
        if len(set(vs)) < 3: continue
        try: f = bm.faces.new(vs)
        except ValueError: continue
        for l, w in zip(f.loops, u): l[layer].uv = w
    bad = [e for e in bm.edges if len(e.link_faces) != 2]
    if bad: print('## open shell', cell, len(bad))
    for n, d in planes:
        n = Vector(n).normalized(); geom = bm.verts[:] + bm.edges[:] + bm.faces[:]
        got = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=n * d, plane_no=n, clear_outer=True)
        edges = [e for e in got['geom_cut'] if isinstance(e, bmesh.types.BMEdge) and len(e.link_faces) == 1]
        new = bmesh.ops.triangle_fill(bm, use_beauty=True, use_dissolve=False, edges=edges, normal=n)['geom']
        for f in new:
            if isinstance(f, bmesh.types.BMFace):
                f.normal_update()
                if f.normal.dot(n) < 0: f.normal_flip()
                for l in f.loops: l[layer].uv = layout.shade(cell, 1.34 - .10 * (l.vert.co.y * 7 % 1))
    out = Model()
    for f in bm.faces: out.faces.append(([l.vert.co.copy() for l in f.loops], [tuple(l[layer].uv) for l in f.loops]))
    bm.free(); return out


def build(old):
    made = {}
    for n, k in KINDS.items():
        name = 'Empty_Bottle_%d' % n; made[name] = (whole(k), name, name); drop = name + '_Drop'; s = shell(k)
        for i, p in enumerate(old[drop]):
            if i == CORK_PART[n]: m = Model(); cork(m, k)
            else: m = cut(s, CUTS[n][i], k['glass'])
            made['%s_Drop_%d' % (name, i)] = (m.moved(-Vector(p['pos'])), drop, p['part'])
    return made

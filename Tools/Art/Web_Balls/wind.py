"""Web balls, the winding: bands of silk wound round a ball, some over others, with a dark pit in every gap between them.
A band is a ring of flat facets. solve() pushes each band just under the ones that lie over it, wound() joins them all into
one closed skin (nothing hidden is left inside) and closes every gap with a pit.
Ball space: the front looks to -Y, X = the viewer's right, Z up, 1 = the ball's radius."""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector
DEEP = .42                     # how far in the bands' solids reach while they're joined
TOP, WALL, UNDER, HOLE, FLOOR, EYE, TAIL = 0, 20, 40, 41, 42, 43, 44   # + the band's number: which part a face is, kept as its material


def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)


class Band:
    """axis: the way its axis points (x, y, z). off: how far it lies towards that axis, w: half its width (degrees). n: steps
    round it, turn: where the first corner is, skew: how far the next row's corners are ahead. rows: 2 = flat across, 3 = with a
    ridge. tone: its paint."""
    def __init__(s, name, axis, off=0, w=22, n=10, turn=0, tone='main', skew=.5, rows=2):
        s.name, s.axis, s.n, s.tone, s.off, s.half, s.rows = name, unit(axis), n, tone, off, w, rows
        front = np.array([0, -1., 0]) if abs(s.axis[1]) < .95 else np.array([0, 0, -1.])
        s.e1 = unit(front - front @ s.axis * s.axis); s.e2 = np.cross(s.axis, s.e1); r, i = np.mgrid[0:rows, 0:n]
        s.phi = turn + 360 / n * (i + skew * (r % 2)); s.lat = off + w * (2 * r / (rows - 1) - 1.); s.v = s.at(s.phi, s.lat); s.r = np.ones((rows, n))

    def at(s, phi, lat):
        p, l = np.radians(phi)[..., None], np.radians(lat)[..., None]
        return np.sin(l) * s.axis + np.cos(l) * (np.cos(p) * s.e1 + np.sin(p) * s.e2)

    def tris(s):
        """Corner numbers (row, i): two facets a step, leaning to and fro."""
        out = []
        for i in range(s.n):
            j = (i + 1) % s.n
            for r in range(s.rows - 1):
                q = r + 1
                out += [((r, i), (r, j), (q, i)), ((q, i), (r, j), (q, j))] if r % 2 == 0 else [((r, i), (r, j), (q, j)), ((r, i), (q, j), (q, i))]
        return out

    def place(s, p):
        """Where a point lies on it: degrees round from the front, and 0..1 across from its lower edge to its upper one."""
        d = unit(p); lat = math.degrees(math.asin(np.clip(d @ s.axis, -1, 1)))
        return math.degrees(math.atan2(d @ s.e2, d @ s.e1)), float(np.clip((lat - s.off) / s.half * .5 + .5, 0, 1))

    def point(s, phi, v):
        """The direction degrees round, 0..1 across."""
        return s.at(np.array(float(phi)), np.array(s.off + s.half * (2 * v - 1)))

    def corners(s): return np.array([[s.v[c] * s.r[c] for c in t] for t in s.tris()])


def hit(tri, d):
    """Where the rays d (m, 3) from the centre meet the facets tri (k, 3, 3): the distance (nan = missed) and the three weights."""
    a = np.linalg.inv(np.transpose(tri, (0, 2, 1)))            # d * r = tri . weights
    w = np.einsum('kij,mj->mki', a, d); s = w.sum(-1); ok = (w > -1e-9).all(-1) & (s > 1e-9)
    s = np.where(ok, s, np.nan); return 1 / s, w / s[..., None]


def over(bands, rules, a, b, d):
    """Whether band a lies over band b in the directions d (m, 3). The later band in the list lies over the earlier one, but for
    the rules: (upper, lower, side) turns it round on the side the arrow points to."""
    up = np.full(len(d), a > b)
    for hi, lo, side in rules:
        if {bands[a].name, bands[b].name} == {hi, lo}: up = np.where(d @ np.asarray(side, float) > 0, bands[a].name == hi, up)
    return up


GRID = np.array([(a, b, 6 - a - b) for a in range(7) for b in range(7 - a)]) / 6


def solve(bands, rules=(), step=.035, rounds=200):
    """The lower band gives way until it's a step under the upper one."""
    for _ in range(rounds):
        worst = 0
        for a, A in enumerate(bands):
            d = np.einsum('gk,tkc->tgc', GRID, A.corners()).reshape(-1, 3); ra = np.linalg.norm(d, axis=1); d = d / ra[:, None]
            for b, B in enumerate(bands):
                if a == b: continue
                up = over(bands, rules, a, b, d); rb, w = hit(B.corners(), d[up]); gap = rb + step - ra[up][:, None]
                gap = np.where(np.isnan(gap), 0, gap); m, q = np.nonzero(gap > 1e-4)
                if not len(m): continue
                worst = max(worst, gap.max()); ww = w[m, q]; ww = ww / (ww * ww).sum(1)[:, None] * gap[m, q][:, None]
                push = np.zeros_like(B.r); t = np.array(B.tris())[q]; np.maximum.at(push, (t[..., 0], t[..., 1]), ww); B.r = np.maximum(B.r - push * .6, .6)
        if worst < 4e-3: break
    return worst


def slots():
    """One empty material a part: the joining keeps a face's material, that's how a part is known afterwards."""
    return [bpy.data.materials.get('part %d' % i) or bpy.data.materials.new('part %d' % i) for i in range(TAIL + 1)]


def solid(band, k):
    bm = bmesh.new()
    hi = {c: bm.verts.new(band.v[c] * band.r[c]) for c in np.ndindex(band.rows, band.n)}
    lo = {c: bm.verts.new(band.v[c] * DEEP) for c in hi}
    def face(vs, part): bm.faces.new(vs).material_index = part
    for t in band.tris(): face([hi[c] for c in t], TOP + k); face([lo[c] for c in reversed(t)], UNDER)
    for i in range(band.n):
        j = (i + 1) % band.n; last = band.rows - 1
        for e, p, q in ((0, j, i), (last, i, j)): face([hi[e, p], hi[e, q], lo[e, q], lo[e, p]], WALL + k)
    me = bpy.data.meshes.new('b'); bm.normal_update(); bm.to_mesh(me); bm.free()
    for m in slots(): me.materials.append(m)
    o = bpy.data.objects.new('b', me); bpy.context.scene.collection.objects.link(o); return o


def join(objs):
    a = objs[0]
    for b in objs[1:]:
        m = a.modifiers.new('u', 'BOOLEAN'); m.operation = 'UNION'; m.object = b; m.solver = 'EXACT'; m.material_mode = 'INDEX'
        me = bpy.data.meshes.new_from_object(a.evaluated_get(bpy.context.evaluated_depsgraph_get())); a.modifiers.clear(); a.data = me
        bpy.data.objects.remove(b)
    return a


def tuck(bm):
    """At one end of every step the lower band comes up to touch the upper one, like cloth: two triangles less a step."""
    seen = set()
    for f in [f for f in bm.faces if WALL <= f.material_index < UNDER]:
        if f in seen: continue
        strip, todo = [], [f]; seen.add(f)
        while todo:
            q = todo.pop(); strip.append(q)
            for e in q.edges:
                for g in e.link_faces:
                    if g not in seen and g.material_index == f.material_index: seen.add(g); todo.append(g)
        ends = [e for e in {e for q in strip for e in q.edges} if e.is_boundary and e.verts[0].co.angle(e.verts[1].co) < .01]
        if len(ends) < 2: continue
        e = min(ends, key=lambda e: e.calc_length()); a, b = sorted(e.verts, key=lambda v: v.co.length)
        yield a, b


def wound(bands, close=.03, pit=.70, hole=None, tucked=False):
    """The joined skin as a bmesh: tops keep their band's number, steps WALL + number, pits UNDER; the gap in the direction
    hole (if any) is HOLE."""
    o = join([solid(b, k) for k, b in enumerate(bands)]); bm = bmesh.new(); bm.from_mesh(o.data); bpy.data.objects.remove(o)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index >= UNDER], context='FACES')
    # A wall can stand partly on another band, partly over a gap: cut it there, then drop what's over a gap.
    for f in [f for f in bm.faces if f.material_index >= WALL]:
        n = f.normal.copy(); ds = [v.co.normalized() for v in f.verts]; mid = sum(ds, Vector()).normalized(); side = n.cross(mid)
        ang = sorted({round(math.degrees(math.atan2(d.dot(side), d.dot(mid))), 3) for d in ds})
        def low(a):
            d = mid * math.cos(math.radians(a)) + side * math.sin(math.radians(a)); r = []
            for e in f.edges:
                p, q = e.verts[0].co, e.verts[1].co; c = n.cross(d); den = c.dot(q - p)
                if abs(den) > 1e-9:
                    t = -c.dot(p) / den
                    if -1e-6 <= t <= 1 + 1e-6: r.append((p + (q - p) * t).dot(d))
            return min(r) if r else 9
        deep = [low((a + b) / 2) < DEEP + .05 for a, b in zip(ang, ang[1:]) ]
        cuts = [ang[i + 1] for i in range(len(deep) - 1) if deep[i] != deep[i + 1]]; parts = [f]
        for a in cuts:
            d = mid * math.cos(math.radians(a)) + side * math.sin(math.radians(a)); new = []
            for q in parts:
                r = bmesh.ops.bisect_plane(bm, geom=[q] + list(q.edges) + list(q.verts), dist=1e-5, plane_co=(0, 0, 0), plane_no=n.cross(d))
                new += [x for x in r['geom'] if isinstance(x, bmesh.types.BMFace)]
            parts = list(set(new))
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index >= WALL and min(v.co.length for v in f.verts) < DEEP + .05], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.delete(bm, geom=[e for e in bm.edges if not e.link_faces], context='EDGES')
    # Corners almost on top of each other, and corners in the middle of a straight edge, cost triangles for nothing.
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=close)
    bmesh.ops.dissolve_degenerate(bm, dist=1e-3, edges=bm.edges)
    if tucked:
        for a, b in list(tuck(bm)):
            if a.is_valid and b.is_valid: bmesh.ops.pointmerge(bm, verts=[a, b], merge_co=b.co)
    for v in list(bm.verts):
        if len(v.link_edges) == 2:
            a, b = (e.other_vert(v).co - v.co for e in v.link_edges)
            if a.angle(b) > math.radians(176): bmesh.utils.vert_dissolve(v)
    # the gaps
    left = {e for e in bm.edges if e.is_boundary}; pits = []
    while left:
        e = next(iter(left)); l = e.link_loops[0]; first = l.vert; loop = [l.link_loop_next.vert, first]; left.discard(e); at = first
        # walk the rim the way a face on its other side would run
        while True:
            nxt = [x for x in at.link_edges if x in left]
            if not nxt: break
            x = nxt[0]
            if len(nxt) > 1: x = min(nxt, key=lambda q: (q.other_vert(at).co - at.co).normalized().dot((loop[-2].co - at.co).normalized()) * -1)
            left.discard(x); at = x.other_vert(at)
            if at is loop[0]: break
            loop.append(at)
        pits.append(loop)
    mine = max(pits, key=lambda q: sum((v.co for v in q), Vector()).normalized().dot(Vector(hole).normalized())) if hole else None
    for loop in pits:
        mid = sum((v.co for v in loop), Vector()) / len(loop); d = mid.normalized()
        c = bm.verts.new(d * pit)
        for i, v in enumerate(loop):
            f = bm.faces.new((v, loop[(i + 1) % len(loop)], c)); f.material_index = HOLE if loop is mine else UNDER
    bm.normal_update(); return bm, pits


def thin_out(bm, target, limit=9):
    """Takes corners away one at a time, the one that changes the shape least first, until there are target triangles. The
    borders between the parts stay borders: a corner on one only slides along it, one where three parts meet stays."""
    bmesh.ops.triangulate(bm, faces=bm.faces, quad_method='BEAUTY', ngon_method='BEAUTY')
    def cost(u, v, e):
        kinds = {f.material_index for f in u.link_faces}
        if (len(kinds) == 1 and min(kinds) >= UNDER) or len(kinds) > 2 or (len(kinds) == 2 and {f.material_index for f in e.link_faces} != kinds): return None
        near = {x.other_vert(u) for x in u.link_edges} & {x.other_vert(v) for x in v.link_edges}
        if len(near) != 2: return None
        swept, worst = 0, 0
        for f in u.link_faces:
            if v in f.verts: continue
            a, b = (q for q in f.verts if q is not u); old = f.normal; ab = b.co - a.co
            if (u.co - a.co).cross(ab).dot((v.co - a.co).cross(ab)) <= 0: return None
            n = (v.co - a.co).cross(ab); c = n.length
            if c < 1e-4: return None
            worst = max(worst, max((p - q).length_squared for p, q in ((v.co, a.co), (v.co, b.co), (a.co, b.co))) / c)
            swept += abs((v.co - u.co).dot((a.co - u.co).cross(b.co - u.co)))
        bend = 0
        if len(kinds) == 2:
            for x in u.link_edges:
                w = x.other_vert(u)
                if w is not v and len({f.material_index for f in x.link_faces}) == 2:
                    l = w.co - v.co; bend = ((u.co - v.co).cross(l)).length / max(l.length, 1e-6)
        return swept * 3 + bend * bend * 14 + max(0, worst - 5) * .012
    spent = 0
    while len(bm.faces) > target:
        bm.normal_update(); best = None
        for e in bm.edges:
            for u, v in (e.verts, reversed(e.verts)):
                c = cost(u, v, e)
                if c is not None and (best is None or c < best[0]): best = (c, u, v)
        if best is None or best[0] > limit: break
        spent += best[0]
        _, u, v = best; bmesh.ops.pointmerge(bm, verts=[u, v], merge_co=v.co)
    bm.normal_update(); return spent


def report(bm, name=''):
    n = sum(len(f.verts) - 2 for f in bm.faces); k = {}
    for f in bm.faces:
        q = {UNDER: 'pit', HOLE: 'hole', FLOOR: 'floor', EYE: 'eyes', TAIL: 'tail'}[f.material_index] if f.material_index >= UNDER else 'step' if f.material_index >= WALL else 'top%d' % f.material_index
        k[q] = k.get(q, 0) + len(f.verts) - 2
    print('##', name, 'triangles', n, k, 'open edges', sum(1 for e in bm.edges if len(e.link_faces) != 2)); return n

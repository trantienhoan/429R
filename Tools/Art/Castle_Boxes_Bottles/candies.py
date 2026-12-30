"""A broken candy: its wrapper torn in two and three splinters of the sweet, in the candy's own colours (the wrapped candies' own picture)."""
import csv, os, types
import bmesh
from kit import *

IDS = (1, 2, 4, 5, 7, 8)


def generator(root):
    """Tools/CandyArt/build_candies.py's own shapes, without running it."""
    path = os.path.join(root, 'Tools', 'CandyArt', 'build_candies.py'); src = open(path, encoding='utf-8').read().rstrip()
    assert src.endswith('main()'); g = types.ModuleType('candies_src'); g.__file__ = path; exec(compile(src[:-len('main()')], path, 'exec'), g.__dict__); return g


def wrapper(g, column):
    """The half of the wrapper on the right (+u), torn in a zigzag, with an inside. In candy heights, as the generator works."""
    s = g.Shape(); g.sweet(s); s.with_back(); right = [t for t in s.tris]
    end = g.Shape(); g.wrapper_end(end)
    bm = bmesh.new(); layer = bm.loops.layers.uv.new('UVMap'); index = {}
    def put(tris):
        for pts, col, shades in tris:
            vs = []
            for p in pts:
                k = (round(p.x, 5), round(p.y, 5), round(p.z, 5))
                if k not in index: index[k] = bm.verts.new(p)
                vs.append(index[k])
            if len(set(vs)) < 3: continue
            try: f = bm.faces.new(vs)
            except ValueError: continue
            for l, sh in zip(f.loops, shades): l[layer].uv = g.uv_of(column, sh)
    put(right)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=(.04, 0, 0), plane_no=(-1, 0, 0), clear_outer=True)
    rim = sorted((v for v in bm.verts if abs(v.co.x - .04) < 1e-4), key=lambda v: math.atan2(v.co.z, v.co.y))
    for i, v in enumerate(rim): v.co.x += (.0, .11, .03, .14)[i % 4]
    ball = [([l.vert.co.copy() for l in f.loops], [tuple(l[layer].uv) for l in f.loops]) for f in bm.faces]
    bm.free(); faces = []
    for q, u in ball:
        faces.append((q, u, sum(q, Vector()) / len(q) - Vector((.25, 0, 0))))
        # The inside: the same facets, a little smaller, darker.
        inner = [Vector((p.x + .012, p.y * .955, p.z * .955)) for p in q]; faces.append((inner, [g.uv_of(column, .70)] * len(q), -(sum(q, Vector()) / len(q) - Vector((.25, 0, 0)))))
    for pts, col, shades in end.tris:
        n = (pts[1] - pts[0]).cross(pts[2] - pts[0]); faces.append((list(pts), [g.uv_of(column, sh) for sh in shades], n))
    return faces


def fitted(faces, lo, hi, axes, flip=(1, 1, 1)):
    """Lays a shape into a box of the room: AXES says which of its own axes becomes x, y and z."""
    m = Model(); ps = [p for q, _, _ in faces for p in q]; a = [min(p[i] for p in ps) for i in range(3)]; b = [max(p[i] for p in ps) for i in range(3)]
    def at(p):
        out = []
        for k in range(3):
            i = axes[k]; t = (p[i] - a[i]) / (b[i] - a[i]); t = t if flip[k] > 0 else 1 - t; out.append(lo[k] + (hi[k] - lo[k]) * t)
        return Vector(out)
    def way(n): return Vector([n[axes[k]] * flip[k] for k in range(3)])
    for q, u, n in faces: m.face([at(p) for p in q], u, way(n))
    return m


# Splinters of the sweet: corners in shares of the piece's box (each touches all six of its sides, so it never seems to float), and
# its sides: o = the sweet's old outside, i = where it broke.
SPLINTERS = {
    2: ([(.42, 0, .55), (0, .34, .30), (.30, .52, 1), (.86, .42, .82), (1, .60, .18), (.52, .46, 0), (.60, 1, .50), (.28, .84, .42)],
        [((0, 1, 2), 'o'), ((0, 2, 3), 'o'), ((0, 3, 4), 'i'), ((0, 4, 5), 'i'), ((0, 5, 1), 'o'), ((1, 7, 2), 'o'), ((2, 7, 6), 'i'), ((2, 6, 3), 'i'), ((3, 6, 4), 'i'), ((4, 6, 5), 'o'), ((5, 6, 7), 'o'), ((5, 7, 1), 'o')]),
    3: ([(.10, .30, 0), (0, .55, .42), (.36, .10, .62), (.72, 0, .40), (1, .46, .55), (.62, .60, 1), (.44, 1, .52), (.55, .72, .16)],
        [((0, 1, 2), 'o'), ((0, 2, 3), 'o'), ((0, 3, 7), 'i'), ((3, 4, 7), 'i'), ((2, 5, 3), 'o'), ((3, 5, 4), 'o'), ((1, 5, 2), 'o'), ((1, 6, 5), 'i'), ((5, 6, 4), 'i'), ((4, 6, 7), 'i'), ((0, 7, 6), 'i'), ((0, 6, 1), 'i')]),
    4: ([(.50, 0, .30), (0, .30, .46), (.40, .38, .72), (1, .36, .40), (.46, .30, 0), (.24, .72, .70), (.62, 1, .86), (.70, .66, 1), (.76, .74, .52)],
        [((0, 1, 2), 'o'), ((0, 2, 3), 'o'), ((0, 3, 4), 'i'), ((0, 4, 1), 'i'), ((1, 5, 2), 'o'), ((2, 5, 7), 'o'), ((2, 7, 3), 'o'), ((3, 7, 8), 'i'), ((5, 6, 7), 'o'), ((7, 6, 8), 'i'), ((5, 8, 6), 'i'), ((1, 8, 5), 'i'), ((1, 4, 8), 'i'), ((4, 3, 8), 'i')]),
}


def splinter(g, column, part, lo, hi):
    m = Model(); pts, sides_ = SPLINTERS[part]; q = [Vector([lo[k] + (hi[k] - lo[k]) * p[k] for k in range(3)]) for p in pts]; mid = sum(q, Vector()) / len(q)
    for n, (t, kind) in enumerate(sides_):
        p = [q[i] for i in t]; c = sum(p, Vector()) / 3; way = (p[1] - p[0]).cross(p[2] - p[0]).normalized()
        if way.dot(c - mid) < 0: way = -way
        tone = (.98 if kind == 'o' else 1.17) + .13 * (way.dot(LIGHT_FROM) - .2) + .03 * jitter(part, n)
        m.face(p, [g.uv_of(column, tone)] * 3, c - mid)
    return m


def build(old, root):
    g = generator(root); rows = [r['id'] for r in csv.DictReader(open(g.CSV, encoding='utf-8-sig'))]; made = {}
    for i in IDS:
        column = rows.index(str(i)); faces = wrapper(g, column)
        for part, p in enumerate(old['Candy_Drop']):
            lo, hi = Vector(p['lo']), Vector(p['hi'])
            if part == 0: m = fitted(faces, lo, hi, (0, 1, 2))
            elif part == 1: m = fitted(faces, lo, hi, (0, 1, 2), (-1, 1, -1))
            else: m = splinter(g, column, part, lo, hi)
            made['Candy_%d_Drop_%d' % (i, part)] = (m, 'Candy_Drop', p['part'])
    return made

"""The tools model.py builds with. Everything here is in Unity's own axes (x right, y up, z forward, metres), in the place
of the old mesh it takes over from; Blender = (-x, -z, y) of that."""
import bpy, bmesh, math, os
from mathutils import Vector
from mathutils.geometry import tessellate_polygon
import layout


def to_blender(p): return Vector((-p[0], -p[2], p[1]))
def V(*p): return Vector(p)


class Model:
    """Loose flat faces: points, a picture place for each, and which way they look."""
    def __init__(s): s.faces = []

    def face(s, pts, uvs, out):
        """OUT: any vector on the side it is seen from."""
        a, b, c = pts[0], pts[1], pts[2]
        n = Vector((0, 0, 0))
        for i in range(len(pts)): n += Vector(pts[i]).cross(Vector(pts[(i + 1) % len(pts)]))
        if n.length < 1e-9: return
        if n.dot(Vector(out)) < 0: pts, uvs = pts[::-1], uvs[::-1]
        s.faces.append(([Vector(p) for p in pts], list(uvs)))

    def moved(s, by):
        m = Model(); m.faces = [([p + Vector(by) for p in q], u) for q, u in s.faces]; return m

    def add(s, other): s.faces += other.faces; return s

    def bounds(s):
        ps = [p for q, _ in s.faces for p in q]
        return Vector([min(p[i] for p in ps) for i in range(3)]), Vector([max(p[i] for p in ps) for i in range(3)])

    def tris(s): return sum(len(q) - 2 for q, _ in s.faces)

    def make(s, name, material):
        pts, index, polys, uvs = [], {}, [], []
        for q, u in s.faces:
            ids = []
            for p in q:
                k = (round(p.x, 6), round(p.y, 6), round(p.z, 6))
                if k not in index: index[k] = len(pts); pts.append(to_blender(p))
                ids.append(index[k])
            # (Unity's axes are the mirror image of Blender's: the order turns round.)
            if len(set(ids)) < 3 or len(set(ids)) != len(ids): continue
            polys.append(ids[::-1]); uvs.append(u[::-1])
        me = bpy.data.meshes.new(name); me.from_pydata(pts, [], polys)
        layer = me.uv_layers.new(name='UVMap')
        for poly, u in zip(me.polygons, uvs):
            poly.use_smooth = False
            for li, w in zip(poly.loop_indices, u): layer.data[li].uv = w
        me.materials.append(material)
        o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
        return o


# ---------------------------------------------------------------------------------------------- a flat side of card
def clip(poly, axis, at, keep_more):
    """The part of a 2D outline on one side of a line."""
    out = []
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]
        ia, ib = (a[axis] >= at - 1e-9) == keep_more or abs(a[axis] - at) < 1e-9, (b[axis] >= at - 1e-9) == keep_more or abs(b[axis] - at) < 1e-9
        if ia: out.append(a)
        if ia != ib and abs(b[axis] - a[axis]) > 1e-12:
            t = (at - a[axis]) / (b[axis] - a[axis]); q = [a[k] + (b[k] - a[k]) * t for k in (0, 1)]; q[axis] = at; out.append(tuple(q))
    clean = []
    for p in out:
        if not clean or max(abs(p[0] - clean[-1][0]), abs(p[1] - clean[-1][1])) > 1e-7: clean.append(p)
    if len(clean) > 1 and max(abs(clean[0][0] - clean[-1][0]), abs(clean[0][1] - clean[-1][1])) < 1e-7: clean.pop()
    return clean if len(clean) > 2 and abs(area(clean)) > 1e-8 else []


def area(p): return sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p))) / 2


def convex(p):
    s = 0
    for i in range(len(p)):
        a, b, c = p[i], p[(i + 1) % len(p)], p[(i + 2) % len(p)]
        k = (b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0])
        if abs(k) < 1e-10: continue
        if s and (k > 0) != (s > 0): return False
        s = k
    return True


RECT = [(0, 0), (1, 0), (1, 1), (0, 1)]


def side(m, O, U, W, cell, poly=RECT, marks=(), out=None, span=(0, 0, 1, 1)):
    """A flat side: corner O, along U, up W; POLY in shares of them. MARKS: (u0, v0, u1, v1, cell, turned) laid into it.
    SPAN: which part of its cell this side shows."""
    O, U, W = Vector(O), Vector(U), Vector(W)
    out = Vector(out) if out is not None else U.cross(W)
    cuts = [sorted({x for k in marks for x in (k[a], k[a + 2]) if 0 < x < 1}) for a in (0, 1)]
    parts = [list(poly)]
    for axis in (0, 1):
        for at in cuts[axis]:
            parts = [q for p in parts for q in (clip(p, axis, at, False), clip(p, axis, at, True)) if q]
    for p in parts:
        cu, cv = sum(x[0] for x in p) / len(p), sum(x[1] for x in p) / len(p)
        mark = next((k for k in reversed(marks) if k[0] < cu < k[2] and k[1] < cv < k[3]), None)
        def place(q):
            if mark is None: return layout.uv(cell, span[0] + q[0] * (span[2] - span[0]), span[1] + q[1] * (span[3] - span[1]))
            a, b = (q[0] - mark[0]) / (mark[2] - mark[0]), (q[1] - mark[1]) / (mark[3] - mark[1])
            if mark[5]: a, b = b, a
            return layout.uv(mark[4], a, b)
        solid = [O + U * q[0] + W * q[1] for q in p]
        if len(p) <= 4 and convex(p): m.face(solid, [place(q) for q in p], out)
        else:
            for t in tessellate_polygon([[Vector((q[0], q[1], 0)) for q in p]]): m.face([solid[i] for i in t], [place(p[i]) for i in t], out)


def board(m, O, U, W, cell, inside, thick, out, poly=RECT, marks=(), raw=lambda a, b: True, span=(0, 0, 1, 1)):
    """A side with a back and torn edges: card you can see from both sides. RAW(a, b): whether the edge a-b is drawn."""
    O, U, W, out = Vector(O), Vector(U), Vector(W), Vector(out).normalized()
    side(m, O, U, W, cell, poly, marks, out, span)
    side(m, O - out * thick, U, W, inside, poly, (), -out)
    mid = O + U * .5 + W * .5
    turn = 1 if area(poly) > 0 else -1
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]
        if not raw(a, b): continue
        p, q = O + U * a[0] + W * a[1], O + U * b[0] + W * b[1]
        away = (U * (b[1] - a[1]) / max(U.length, 1e-6) * W.length - W * (b[0] - a[0]) / max(W.length, 1e-6) * U.length) * turn
        m.face([p, q, q - out * thick, p - out * thick], [layout.shade('raw', 1.1), layout.shade('raw', 1.1), layout.shade('raw', .9), layout.shade('raw', .9)], away)


# ---------------------------------------------------------------------------------------------- glass
LIGHT_FROM = Vector((-.35, .80, .48)).normalized()


def jitter(*key):
    import hashlib
    return int.from_bytes(hashlib.md5(repr(key).encode()).digest()[:4], 'big') / 0xFFFFFFFF * 2 - 1


def facet(m, pts, cell, out, base=1.0, spread=.20, key=(), rise=.10, foot=0, top=1, noise=.05):
    """One facet: the light from above painted in, brighter towards the foot, as light gathers in glass."""
    n = Vector((0, 0, 0))
    for i in range(len(pts)): n += Vector(pts[i]).cross(Vector(pts[(i + 1) % len(pts)]))
    if n.length < 1e-10: return
    if n.dot(Vector(out)) < 0: n = -n
    n.normalize()
    tone = base + spread * (n.dot(LIGHT_FROM) - .2) + noise * jitter(*key)
    m.face(pts, [layout.shade(cell, tone + rise * (.5 - (p[1] - foot) / max(top - foot, 1e-6)) * 2) for p in pts], out)


def ring(r, y, n, turn): return [Vector((r * math.cos(2 * math.pi * (i + turn) / n), y, r * math.sin(2 * math.pi * (i + turn) / n))) for i in range(n)]

"""Castle skulls, the tools: a faceted head is the room left between flat planes (so every facet is truly flat), its edges get
one bevel, then the sockets, nose and tooth gaps are cut out of it. Every face carries its kind (KINDS); paint() turns the kinds
into places on the one painted texture (layout.py), and finish() sets size, place and normals: facets flat, bevels round.
Head space: the face looks to -Y, X = the viewer's right, Z up, 1 = the head's width, teeth on Z 0."""
import bpy, bmesh, math
from mathutils import Vector, Matrix
import layout as L
KINDS = ['bone', 'edge', 'rim', 'wall', 'cap', 'raw', 'raw_edge', 'gem', 'frame', 'inlay', 'crack', 'wax', 'wax_edge', 'wick', 'eye', 'inside', 'notch', 'nose', 'drip']
K = {k: i for i, k in enumerate(KINDS)}
def mats():
    for k in KINDS:
        if k not in bpy.data.materials: bpy.data.materials.new(k)
    return [bpy.data.materials[k] for k in KINDS]
def direction(az, el): a, e = math.radians(az), math.radians(el); return Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
def obj(bm, name='part'):
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    for m in mats(): me.materials.append(m)
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o
def drop(o): m = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(m)
def copy(o): c = o.copy(); c.data = o.data.copy(); bpy.context.scene.collection.objects.link(c); return c

# ---------------------------------------------------------------- solids
def cut_gem(planes, size=6, kind='bone'):
    """What's left of a big cube behind every plane: (normal, point[, kind])."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=size)
    for q in planes:
        n, p = Vector(q[0]).normalized(), Vector(q[1]); k = K[q[2] if len(q) > 2 else kind]
        r = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-6, plane_co=p, plane_no=n, clear_outer=True)
        rim = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]
        if rim:
            for f in bmesh.ops.edgeloop_fill(bm, edges=rim)['faces']: f.material_index = k
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return bm
def mirrored(planes):
    out = []
    for az, el, p in planes:
        out.append((direction(az, el), p))
        if az not in (0, 180): out.append((direction(-az, el), (-p[0], p[1], p[2])))
    return out
def bevel(bm, width, which=lambda e: True, kind='edge'):
    es = [e for e in bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(8) and which(e)]
    bmesh.ops.bevel(bm, geom=es, offset=width, offset_type='WIDTH', segments=1, profile=.5, affect='EDGES', clamp_overlap=True, material=K[kind]); return bm
def volume(me): bm = bmesh.new(); bm.from_mesh(me); v = bm.calc_volume(signed=True); bad = sum(1 for e in bm.edges if len(e.link_faces) != 2); bm.free(); return v, bad
def boolean(o, other, how='DIFFERENCE', keep=False):
    """Checked by its volume: now and then one of Blender's two solvers loses a whole part; then the other one does it."""
    va, vb = volume(o.data)[0], volume(other.data)[0]; tries = []
    for solver, selfish in (('EXACT', False), ('MANIFOLD', False), ('EXACT', True)):
        m = o.modifiers.new('b', 'BOOLEAN'); m.operation = how; m.object = other; m.solver = solver; m.material_mode = 'INDEX'
        if selfish: m.use_self = True
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); v, bad = volume(me)
        ok = {'UNION': max(va, vb) * .999 < v < (va + vb) * 1.001, 'DIFFERENCE': va - vb * 1.001 < v < va * 1.0001 and v > 0, 'INTERSECT': 0 < v < min(va, vb) * 1.001}[how]
        if ok and not bad: old = o.data; o.data = me; bpy.data.meshes.remove(old); break
        tries.append((solver, round(v, 5), bad)); bpy.data.meshes.remove(me)
    else: raise RuntimeError('%s failed: %s of %.5f and %.5f' % (how, tries, va, vb))
    if tries: print('    (%s took another solver: %s)' % (how, tries))
    if not keep: drop(other)
    return o
def prism(outline, y0, y1, kind, back=None):
    """An outline (x, z) pushed from y0 to y1."""
    bm = bmesh.new(); a = [bm.verts.new((x, y0, z)) for x, z in outline]; b = [bm.verts.new((x, y1, z)) for x, z in outline]; N = len(a)
    for i in range(N): bm.faces.new((a[i], b[i], b[(i + 1) % N], a[(i + 1) % N]))
    bm.faces.new(a); q = bm.faces.new(b[::-1])
    for f in bm.faces: f.material_index = K[kind]
    if back: q.material_index = K[back]
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(bm, 'prism')
def hollow(outline, n, at, rings, kinds, cap='cap', apex=None):
    """A hole's shape: outline (x, y) seen from the front, rings (depth, shape), depth > 0 goes in; or it ends in a gem (apex)."""
    n = Vector(n).normalized(); x = Vector((0, 0, 1)).cross(n).normalized(); y = n.cross(x); bm = bmesh.new()
    loops = [[bm.verts.new(Vector(at) - n * d + x * p[0] + y * p[1]) for p in shape(outline)] for d, shape in rings]; N = len(outline)
    for a, b, k in zip(loops, loops[1:], kinds):
        for i in range(N): bm.faces.new((a[i], b[i], b[(i + 1) % N], a[(i + 1) % N])).material_index = K[k]
    bm.faces.new(loops[0]).material_index = K['rim']; e = loops[-1]
    if apex is None: bm.faces.new(e[::-1]).material_index = K[cap]
    else:
        t = bm.verts.new(Vector(at) - n * apex)
        for i in range(N): bm.faces.new((e[i], t, e[(i + 1) % N])).material_index = K['gem']
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(bm, 'hollow')
def grow(d):
    """The outline moved outward by d (each corner along its own bisector)."""
    def f(o):
        out = []; n = len(o)
        for i in range(n):
            a, b, c = Vector(o[i - 1]), Vector(o[i]), Vector(o[(i + 1) % n]); e, g = (b - a).normalized(), (c - b).normalized()
            m = Vector((e.y, -e.x)) + Vector((g.y, -g.x)); m.normalize(); out.append(b + m * d / max(.45, m.dot(Vector((e.y, -e.x)))))
        return out
    return f
def scaled(s, move=(0, 0)): return lambda o: [(p[0] * s + move[0], p[1] * s + move[1]) for p in o]
same = lambda o: o

# ---------------------------------------------------------------- outlines (counter-clockwise, seen from the front)
def ring(rx, ry, n=12, flat=None):
    """A round one; flat = everything above this height is cut off straight (a sleepy half moon)."""
    o = [(rx * math.cos(2 * math.pi * (i + .5) / n), ry * math.sin(2 * math.pi * (i + .5) / n)) for i in range(n)]
    if flat is None: return o
    w = rx * math.sqrt(max(0, 1 - (flat / ry) ** 2)); return [(w, flat), (-w, flat)] + [p for p in sorted(o, key=lambda p: (math.atan2(p[1], p[0]) - math.pi / 2) % (2 * math.pi)) if p[1] < flat - ry * .12]
def rounded(w, h, r, steps=1):
    out = []
    for cx, cy, a0 in ((w - r, h - r, 0), (r - w, h - r, 90), (r - w, r - h, 180), (w - r, r - h, 270)):
        for i in range(steps + 1): a = math.radians(a0 + 90 * i / steps); out.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return out
def heart(w, h):
    """The nose: a little heart on its head, point up."""
    half = [(0, 1.0), (-.36, .45), (-.84, -.36), (-.80, -.80), (-.46, -1.0), (0, -.55)]
    return [(x * w, y * h) for x, y in half] + [(-x * w, y * h) for x, y in reversed(half[1:-1])]

# ---------------------------------------------------------------- the head
TILT = 4                                                                      # how far the face leans back
PLANES = [(0, TILT, (0, -.46, .40)), (47, -12, (.425, -.46, .47)), (97, -17, (.5, 0, .48)), (180, -20, (0, .465, .46)),                       # cheeks, sides, back
          (50, 13, (.425, -.46, .47)), (93, 12, (.5, 0, .48)), (137, 13, (.41, .28, .47)), (180, 18, (0, .465, .46)),                          # round the temples
          (0, 48, (0, -.43, .790)), (58, 47, (.375, -.30, .750)), (96, 52, (.415, .02, .750)), (140, 48, (.29, .30, .750)), (180, 88, (0, 0, .922)),    # the crown
          (62, -45, (.400, -.26, .200)), (95, -44, (.425, 0, .200)), (180, -42, (0, .40, .17)), (0, -52, (0, -.478, .125)), (0, -90, (0, 0, 0))]       # underneath
class Skull:
    """One head being made: deep and tall stretch the round part before anything is cut into it. Above hidden nobody sees the edges;
    carve = a shape taken out before the edges are bevelled."""
    def __init__(s, deep=1, tall=1, width=.027, planes=PLANES, hidden=9, carve=None):
        k = lambda p: Vector((p[0], p[1] * deep, p[2] * tall)); q = lambda n: Vector((n[0], n[1] / deep, n[2] / tall)).normalized()
        s.planes = [(q(n), k(p)) for n, p in mirrored(planes)]; s.n, s.p = s.planes[0]; s.deep, s.tall, s.width = deep, tall, width
        low = lambda e: any(f.normal.z < -.97 for f in e.link_faces) or all(f.normal.z < -.25 for f in e.link_faces) or min(f.normal.z for f in e.link_faces) < -.6 and all(v.co.y > -.38 * deep for v in e.verts)      # (nobody sees those)
        bm = cut_gem(s.planes)
        if carve: o = obj(bm); boolean(o, carve(s)); bm = bmesh.new(); bm.from_mesh(tidy(o).data); drop(o)
        s.o = obj(bevel(bm, width, lambda e: not low(e) and not all(v.co.z > hidden for v in e.verts)), 'head')
    def at(s, x, z): return Vector((x, s.p.y + (s.n.x * (x - s.p.x) + s.n.z * (z - s.p.z)) / -s.n.y, z))        # on the face's plane
    def jaw(s, half=.228, top=.24, back=-.22, width=.034, lean=.02):
        n = s.n; bm = cut_gem([(n, s.p), ((1, 0, lean), (half, 0, 0)), ((-1, 0, lean), (-half, 0, 0)), ((0, 1, 0), (0, back * s.deep, 0)), ((0, 0, -1), (0, 0, 0)), ((0, 0, 1), (0, 0, top))])
        def visible(e):
            a = [f.normal for f in e.link_faces]; front = any(q.dot(n) > .99 for q in a)
            return not any(q.z > .9 or q.y > .9 for q in a) and (front or any(q.z < -.9 for q in a))
        boolean(s.o, obj(bevel(bm, width, visible), 'jaw'), 'UNION'); return s.tidy()
    def eye(s, outline, x, z, deep=.15, rim=.016, narrow=.88, lip=.012, move=(0, 0), wall='wall', cap='cap'):
        """A socket: a chamfer round its mouth, walls closing in a little, a dark end."""
        o = .05; boolean(s.o, hollow(outline, s.n, s.at(x, z), [(-o, grow(rim + o * rim / lip)), (lip, same), (deep, scaled(narrow, move))], ['rim', wall], cap)); return s
    def nose(s, x=0, z=.262, w=.060, h=.068, deep=.08): boolean(s.o, hollow(heart(w, h), s.n, s.at(x, z), [(-.03, scaled(1.06)), (deep, scaled(.84))], ['nose'], 'cap')); return s
    def gap(s, x, w=.016, h=.125, deep=.11, flare=.012):
        """The gap between two teeth: round at the top, a little wider at the foot, so the teeth get round corners."""
        o = [(x - w - flare, -.05), (x + w + flare, -.05), (x + w + flare, 0), (x + w, flare * 1.6), (x + w, h - w), (x, h), (x - w, h - w), (x - w, flare * 1.6), (x - w - flare, 0)] if flare else [(x - w, -.05), (x + w, -.05), (x + w, h - w), (x, h), (x - w, h - w)]
        boolean(s.o, prism(o, s.at(0, 0).y - .06, s.at(0, 0).y + deep, 'notch')); return s
    def teeth(s, at=.077, **k): return s.gap(-at, **k).gap(at, **k)
    def bite(s):
        """A corner broken off a tooth."""
        y = s.at(0, 0).y; boolean(s.o, prism([(-.186, -.05), (-.186, 0), (-.150, .046), (-.118, .092), (-.052, .098), (-.052, -.05)], y - .1, y + .17, 'raw', back='notch')); return s
    def lid(s, side, x0=.022, x1=.408, z0=.335, z1=.500, thick=.045, sink=.06, turn=3):
        """A heavy eyelid: one bevelled slab lying on the face."""
        n = s.n; o = s.at(0, z0); r = Matrix.Rotation(math.radians(turn * side), 3, 'Y'); c = s.at((x0 + x1) / 2 * side, (z0 + z1) / 2); up = Vector((0, 0, 1)); up = (up - n * up.dot(n)).normalized(); a = up.cross(n) * -1; w, h = (x1 - x0) / 2, (z1 - z0) / 2
        a, up = r @ a, r @ up; bm = cut_gem([(n, c + n * thick), (-n, c - n * sink), (a, c + a * w), (-a, c - a * w), (up + n * .12, c + up * h), (-up, c - up * h)])
        boolean(s.o, obj(bevel(bm, s.width * 1.15, lambda e: not any(f.normal.dot(n) < -.9 for f in e.link_faces)), 'lid'), 'UNION'); return s
    def tidy(s): tidy(s.o); return s
def tidy(o, angle=.6):
    """Joins what lies in one plane, drops points on straight lines, leaves no loose or empty bits."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=3e-4)
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(angle), verts=bm.verts, edges=bm.edges, delimit={'MATERIAL'}); bmesh.ops.dissolve_degenerate(bm, dist=2e-4, edges=bm.edges)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS'); bm.to_mesh(o.data); bm.free(); return o

# ---------------------------------------------------------------- the paint: every kind to its place
def ramp(name, u, t): x, y, w, h = L.RAMPS[name]; return ((x + 2 + min(1, max(0, u)) * (w - 4)) / L.N, 1 - (y + 1 + min(1, max(0, t)) * (h - 2)) / L.N)
def patch(r, u, v): x, y, w, h = r; return ((x + 1 + min(1, max(0, u)) * (w - 2)) / L.N, 1 - (y + 1 + (1 - min(1, max(0, v))) * (h - 2)) / L.N)
def paint(o, names=None, zlo=0, zhi=.922, face=Vector((0, -1, 0)), violet=False, up=Vector((0, 0, 1))):
    """names: other ramps for some kinds, e.g. {'bone': 'blue'}. Light falls from up."""
    me = o.data; names = names or {}; uv = me.uv_layers.new(name='UVMap').data; V = [v.co for v in me.vertices]; side = up.cross(face) * -1; H = zhi - zlo
    tall = lambda p: (p.dot(up) - zlo) / H                                     # 0 at the teeth, 1 at the crown
    waxy = {i for f in me.polygons if KINDS[f.material_index] == 'wax' for i in f.vertices}
    for f in me.polygons:
        k = KINDS[f.material_index]; n = f.normal; P = [V[i] for i in f.vertices]; nz = n.dot(up); name = names.get(k, k)
        if k in ('bone', 'inside', 'raw'):
            # one straight slope of colour over the whole facet (any triangulation shows the same)
            c = .40 - (.24 * nz if nz > 0 else .34 * nz); t = [c + .52 * (.5 - tall(p)) for p in P]; lo, hi = min(t), max(t); s = max(0, .02 - lo) - max(0, hi - .98); t = [q + s for q in t]
            q = up.cross(n); q = q.normalized() if q.length > .2 else side; m = f.center.dot(q); base = .5 + .22 * math.sin(f.index * 2.4); us = [base + (p.dot(q) - m) * .5 for p in P]
            r = [ramp(name, a, b) for a, b in zip(us, t)]
        elif k in ('edge', 'wax_edge', 'raw_edge'): r = [ramp(name, .5, .34 - .20 * nz + .50 * (.5 - tall(p))) for p in P]
        elif k == 'drip': r = [ramp(names.get(k, 'wax_edge'), .5, .30 if i in waxy else 1) for i in f.vertices]
        elif k == 'rim': r = [ramp(name, .5, .46 - .42 * nz) for p in P]
        elif k in ('wall', 'notch', 'nose', 'crack'):
            d = [-p.dot(face) for p in P] if k != 'crack' else [-p.dot(n) for p in P]; a, b = min(d), max(d); name = names.get(k, {'nose': 'wall'}.get(k, k))
            r = [ramp(name, .5, (.03 if k == 'wall' else .20) + .92 * (q - a) / max(1e-6, b - a) - .10 * nz * (k == 'wall')) for q in d]
        elif k == 'cap':
            xs, zs = [p.dot(side) for p in P], [p.dot(up) for p in P]; a, b, c, e = min(xs), max(xs), min(zs), max(zs)
            r = [patch(L.PATCHES['cap_violet' if violet and b - a > .2 else 'cap'], (x - a) / (b - a), (z - c) / (e - c)) for x, z in zip(xs, zs)]
        elif k == 'gem':
            j = (0 if n.dot(side) < 0 else 1) + (0 if nz > face.dot(up) + .001 else 2); zs = [p.dot(up) for p in P]; xs = [p.dot(side) for p in P]
            r = [patch(L.GEM[j], (x - min(xs)) / (max(xs) - min(xs)), (z - min(zs)) / (max(zs) - min(zs))) for x, z in zip(xs, zs)]
        elif k == 'eye':
            # the giant's eyes: the same place on this texture and on the Slime one (measured on the old eyes)
            q = [V[i] for g in me.polygons if g.material_index == f.material_index and (g.center.x < 0) == (f.center.x < 0) for i in g.vertices]; a, b, c, e = min(v.x for v in q), max(v.x for v in q), min(v.z for v in q), max(v.z for v in q)
            r = [(.4527 + .096 * (p.x - a) / (b - a), .7737 + .096 * (p.z - c) / (e - c)) for p in P]
        elif k == 'frame': r = [patch(L.PATCHES['frame'], .5, .75 - .6 * nz) for p in P]
        else: r = [ramp(name, .5, .45 - .25 * nz + .4 * (.5 - tall(p))) for p in P]
        for li, q in zip(f.loop_indices, r): uv[li].uv = q
    return o

# ---------------------------------------------------------------- size, place, normals
FLAT, ROUND = {'bone', 'raw', 'cap', 'gem', 'inlay', 'frame', 'inside', 'crack', 'notch'}, {'edge', 'rim', 'raw_edge', 'wax_edge'}
def normals(o):
    """Facets keep one flat normal; a bevel takes over its neighbours' normals, so it rounds the edge; sockets are round inside."""
    me = o.data; near = [[] for _ in me.vertices]
    for f in me.polygons:
        for i in f.vertices: near[i].append(f)
    out = []
    for f in me.polygons:
        k = KINDS[f.material_index]
        for i in f.vertices:
            n = f.normal
            if k == 'drip':
                n = sum((g.normal for g in near[i] if KINDS[g.material_index] == 'wax'), Vector()); n = (n.normalized() if n.length else n) + sum((g.normal * g.area for g in near[i] if KINDS[g.material_index] == 'drip' and g.normal.dot(f.normal) > .3), Vector()).normalized()
            elif k == 'wax': n = sum((g.normal * g.area for g in near[i] if KINDS[g.material_index] == 'wax' and g.normal.dot(f.normal) > .55), Vector())
            elif k not in FLAT:
                big = [g for g in near[i] if KINDS[g.material_index] in FLAT and g.normal.dot(f.normal) > .3] if k in ROUND else []
                if k in ROUND and big: n = sum((g.normal * g.area for g in big), Vector())
                else: n = sum((g.normal * g.area for g in near[i] if KINDS[g.material_index] not in FLAT and g.normal.dot(f.normal) > (.5 if k in ROUND else .7)), Vector())
            out.append(n.normalized() if n.length > 1e-9 else f.normal)
    for p in me.polygons: p.use_smooth = True
    me.normals_split_custom_set(out)
def place(o, size, yaw, spot, there):
    """Turns, scales evenly, and puts one spot of the head space on a point of Unity's mesh space."""
    me = o.data; r = Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(size, 4); me.transform(Matrix.Translation(u2b(*there) - r @ Vector(spot)) @ r); me.update(); return o
def box(o): vs = [v.co for v in o.data.vertices]; return Vector([min(v[i] for v in vs) for i in range(3)]), Vector([max(v[i] for v in vs) for i in range(3)])
def fit(o, lo, hi, yaw):
    """Turns the face from -Y (yaw degrees), then fills exactly this box (Blender axes)."""
    me = o.data; me.transform(Matrix.Rotation(math.radians(yaw), 4, 'Z')); a, b = box(o); lo, hi = Vector(lo), Vector(hi)
    s = Vector([(hi[i] - lo[i]) / (b[i] - a[i]) for i in range(3)]); me.transform(Matrix.Translation(lo) @ Matrix.Diagonal((*s, 1)) @ Matrix.Translation(-a)); me.update(); return o
def u2b(x, y, z): return Vector((-x, -z, y))                                  # Unity's mesh space (what the FBX comes in as) to Blender, and back
def b2u(v): return Vector((-v.x, v.z, -v.y))
def unity_box(lo, hi): a, b = u2b(*lo), u2b(*hi); return [min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)]
def count(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)
def state(o):
    bm = bmesh.new(); bm.from_mesh(o.data); r = (count(o), sum(1 for e in bm.edges if len(e.link_faces) == 1), sum(1 for e in bm.edges if len(e.link_faces) > 2), bm.calc_volume(signed=True), sum(1 for f in bm.faces if f.calc_area() < 1e-9)); bm.free(); return 'tris %d open %d bad %d vol %.5f empty %d' % r

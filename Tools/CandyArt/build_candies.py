"""Wrapped candies for 429R: builds the twelve models of docs/candy-art/candy-models.csv, their palette texture and FBXs.

Run (nothing of the user's is opened or saved):
  blender.exe -b --factory-startup --python Tools/CandyArt/build_candies.py -- [--only Wrapped_01,Magic_Freeze]
              [--render <folder>] [--icons <folder>] [--no-export] [--force]

Writes  Tools/CandyArt/Wrapped_Candies.blend            the editable source (all twelve, side by side)
        Assets/Models/Candies/Wrapped/<model>.fbx       only when that model's shape changed (or --force)
        Assets/Models/Candies/Wrapped/Wrapped_Candy_Palette.png
        Tools/CandyArt/build_log.json                   sizes, triangle counts, shape hashes

A candy is built in its own view space: u to the viewer's right, v up, w towards the viewer, in candy heights, then the
back is the front turned half round, so an emblem reads the right way from both sides. In Unity: X = the long side, Y up,
the pivot in the middle of the sweet. HEIGHT is the only size.
"""
import bpy, csv, hashlib, json, math, os, struct, sys, zlib
from mathutils import Vector
from mathutils.geometry import tessellate_polygon

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CSV = os.path.join(REPO, "docs", "candy-art", "candy-models.csv")
OUT = os.path.join(REPO, "Assets", "Models", "Candies", "Wrapped")
HERE = os.path.join(REPO, "Tools", "CandyArt")
PALETTE = "Wrapped_Candy_Palette.png"

HEIGHT = 0.17            # metres: the height of the sweet (the whole candy is 2.26 times as long)
SIDES = 10               # of the sweet's outline
IVORY = "#FFF3D6"

# ---------------------------------------------------------------------------------------------- palette
# One column per candy and one of ivory. A column is one colour from dark (bottom) to light (top): the exact colour of the
# table is at shade 1. Eight texels a column, sampled in the middle, so neighbours never bleed.
COLUMN, COLUMNS, ROWS = 8, 16, 128
DARK, LIGHT = 0.55, 1.25


def rgb(h):
    h = h.strip().lstrip("#")
    return tuple(int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))


def shaded(c, s):
    if s <= 1:
        return tuple(x * s for x in c)
    k = (s - 1) * 1.2
    return tuple(x + (1 - x) * k for x in c)


def write_palette(path, colours):
    rows = []
    for y in range(ROWS):                                   # PNG rows run from the top
        s = LIGHT + (DARK - LIGHT) * y / (ROWS - 1)
        row = b"\0"
        for x in range(COLUMNS * COLUMN):
            c = shaded(colours[min(x // COLUMN, len(colours) - 1)], s)
            row += bytes(max(0, min(255, round(v * 255))) for v in c)
        rows.append(row)
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    png = (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", COLUMNS * COLUMN, ROWS, 8, 2, 0, 0, 0))
           + chunk(b"sRGB", b"\0") + chunk(b"IDAT", zlib.compress(b"".join(rows), 9)) + chunk(b"IEND", b""))
    if not os.path.exists(path) or open(path, "rb").read() != png:
        open(path, "wb").write(png)


def uv_of(column, shade):
    t = (max(DARK, min(LIGHT, shade)) - DARK) / (LIGHT - DARK)
    return ((column + 0.5) / COLUMNS, (0.5 + t * (ROWS - 1)) / ROWS)


# ---------------------------------------------------------------------------------------------- shape builder
class Shape:
    """Triangles in view space (u, v, w), each corner with a shade; Column = its colour."""

    def __init__(self):
        self.tris = []                                      # (points, column, shades)

    def tri(self, a, b, c, column, shades):
        self.tris.append(((Vector(a), Vector(b), Vector(c)), column, shades))

    def with_back(self):
        """Adds the same turned half round (about v)."""
        for pts, column, shades in list(self.tris):
            self.tris.append((tuple(Vector((-p.x, p.y, -p.z)) for p in pts), column, shades))


def jitter(*key):
    """-1..1, always the same for the same key."""
    h = hashlib.md5(repr(key).encode()).digest()
    return int.from_bytes(h[:4], "big") / 0xFFFFFFFF * 2 - 1


LIGHT_FROM = Vector((-0.30, 0.80, 0.52)).normalized()


def facet(s, a, b, c, outward, base, spread=0.13, key=(), edge=0.03):
    """One flat facet of the wrapper: light from above baked in, a touch of its own tone, slightly lighter up."""
    a, b, c = Vector(a), Vector(b), Vector(c)
    n = (b - a).cross(c - a)
    if n.dot(outward) < 0:
        b, c, n = c, b, -n
    n.normalize()
    tone = base + spread * (n.dot(LIGHT_FROM) - 0.35) + 0.028 * jitter(*key)
    mid = (a.y + b.y + c.y) / 3
    s.tri(a, b, c, 0, [tone + edge * (p.y - mid) * 4 for p in (a, b, c)])


def sweet(s):
    """The sweet itself: half of it (the front); with_back makes the rest."""
    def ring(r, w, turn, wobble=0.0, key=""):
        pts = []
        for i in range(SIDES):
            a = 2 * math.pi * (i + turn) / SIDES
            k = r * (1 + wobble * jitter("ring", key, i))
            pts.append(Vector((0.60 * k * math.cos(a), 0.50 * k * math.sin(a), w + 0.4 * wobble * jitter("w", key, i))))
        return pts
    # The rim is its own half-turned copy, so both halves meet: opposite corners mirror in u.
    rim = ring(1.0, 0.0, 0.5)
    mid = ring(0.92, 0.215, 0.0, 0.03, "mid")
    face = ring(0.745, 0.355, 0.5, 0.0)
    n = SIDES
    for i in range(n):
        j = (i + 1) % n
        out = lambda *p: sum((Vector(q) for q in p), Vector()) / len(p)
        a, b, c = rim[i], rim[j], mid[j]                    # rim[i..j] looks at mid[j] (half a step on)
        facet(s, a, b, c, out(a, b, c), 0.97, key=("a", i))
        a, b, c = mid[i], mid[j], rim[i]
        facet(s, a, b, c, out(a, b, c), 0.97, key=("b", i))
        a, b, c = mid[i], mid[j], face[i]
        facet(s, a, b, c, out(a, b, c) + Vector((0, 0, .1)), 1.0, key=("c", i))
        a, b, c = face[i], face[j], mid[j]
        facet(s, a, b, c, out(a, b, c) + Vector((0, 0, .1)), 1.0, key=("d", i))
    # The flat face, where the emblem stands.
    for k in range(1, n - 1):
        pts = (face[0], face[k], face[k + 1])
        s.tri(*pts, 0, [1.0 + 0.10 * p.y for p in pts])


def wrapper_end(s):
    """The right-hand twisted end (whole, not half): a neck, then a fan of three pleats a side."""
    def loop(u, half, ridge, valley, lean, turn, scallop=0.0):
        # Round the fan: the top corner, 5 folds down the front, the bottom corner, 5 up the back.
        pts = []
        for i in range(12):
            down = i if i <= 6 else 12 - i                  # 0 = top .. 6 = bottom
            v = half * math.cos(math.pi * down / 6) if ridge == valley else half * (1 - down / 3)
            fold = 0 if down in (0, 6) else (ridge if down % 2 else valley)
            w = fold if i < 6 else -fold
            out = scallop * (1 - (v / max(half, 1e-6)) ** 2) + (0.035 if scallop and down % 2 else 0)
            # A modest twist: the fan leans, and turns a little round the candy's long axis.
            c, d = math.cos(turn), math.sin(turn)
            pts.append(Vector((u + out + lean * v, v * c - w * d, v * d + w * c)))
        return pts
    root = loop(0.47, 0.19, 0.12, 0.12, 0.0, 0.0)[::2]
    neck = loop(0.635, 0.085, 0.075, 0.075, 0.0, math.radians(10))[::2]
    fan = loop(1.02, 0.425, 0.135, 0.030, 0.10, math.radians(20), 0.075)
    axis = lambda *p: Vector((0, sum(q.y for q in p), sum(q.z for q in p)))
    for i in range(6):
        j = (i + 1) % 6
        facet(s, root[i], root[j], neck[i], axis(root[i], root[j], neck[i]), 0.90, key=("r", i))
        facet(s, neck[i], neck[j], root[j], axis(neck[i], neck[j], root[j]), 0.86, key=("s", i))
        # Each corner of the neck opens into two folds of the fan.
        a, b, c = fan[2 * i], fan[(2 * i + 1) % 12], fan[(2 * i + 2) % 12]
        for x, y, key in ((a, b, "t"), (b, c, "u")):
            tone = 1.0 if key == "t" else 0.93
            corner = neck[i] if key == "t" else neck[j]
            facet_out(s, corner, x, y, tone, (key, i))
        facet_out(s, neck[i], b, neck[j], 0.96, ("v", i))
    # Its open mouth: a shallow cup, darker inside.
    mid = Vector((0.93, 0.0, 0.0))
    for i in range(12):
        a, b = fan[i], fan[(i + 1) % 12]
        n = (b - a).cross(mid - a)
        if n.x < 0:
            a, b = b, a
        s.tri(a, b, mid, 0, [0.88, 0.88, 0.68])


def facet_out(s, a, b, c, tone, key):
    """A facet of the fan: outward = away from the candy's long axis."""
    m = (Vector(a) + Vector(b) + Vector(c)) / 3
    n = (Vector(b) - Vector(a)).cross(Vector(c) - Vector(a))
    out = Vector((-0.2, m.y * 0.35, m.z * 3))
    if n.dot(out) < 0:
        b, c = c, b
    n = (Vector(b) - Vector(a)).cross(Vector(c) - Vector(a)).normalized()
    # Light from above for both sheets: the back's own light comes from its front.
    l = LIGHT_FROM if n.z >= 0 else Vector((-LIGHT_FROM.x, LIGHT_FROM.y, -LIGHT_FROM.z))
    t = tone + 0.16 * (n.dot(l) - 0.40) + 0.02 * jitter(*key)
    s.tri(a, b, c, 0, [t - 0.05, t + 0.02, t + 0.02])


# ---------------------------------------------------------------------------------------------- emblems
FACE_W = 0.355
THICK = 0.062            # how far an emblem stands out


def area2(p):
    return sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p)))


def inset(poly, d):
    """The outline moved in by D (mitred; sharp corners are held back)."""
    out, n = [], len(poly)
    for i in range(n):
        p, q, r = (Vector(poly[(i + k) % n]) for k in (-1, 0, 1))
        e, f = (q - p).normalized(), (r - q).normalized()
        a, b = Vector((-e.y, e.x)), Vector((-f.y, f.x))     # inward for a counter-clockwise outline
        m = a + b
        k = m.dot(a)
        m = m / k if k > 0.35 else m.normalized() * 1.7
        out.append(q + m * d)
    return out


def plate(s, poly, low=None, high=THICK, slope=0.012, bevel=0.016, top=1.0, wall=0.72, holes=(), open_edge=None):
    """A raised plate with this outline: walls that lean in a little, then a small bevel round the top (bevel 0: none). Open edge: the
    side that is inside another plate, left without a wall."""
    low = -0.012 if low is None else low
    loops = [list(p) for p in (poly, *holes)]
    for k, p in enumerate(loops):
        if (area2(p) < 0) == (k == 0):
            p.reverse()                                     # the outline counter-clockwise, holes clockwise
    rings = []
    for p in loops:
        r = [[Vector((x, y, FACE_W + low)) for x, y in p]]
        shoulder = high - bevel * 0.8
        r.append([Vector((q.x, q.y, FACE_W + shoulder)) for q in inset(p, slope)])
        if bevel > 0:
            r.append([Vector((q.x, q.y, FACE_W + high)) for q in inset(p, slope + bevel)])
        rings.append(r)
    for r in rings:
        n = len(r[0])
        for step in range(len(r) - 1):
            a, b = r[step], r[step + 1]
            bev = step == 1
            for i in range(n):
                j = (i + 1) % n
                if i == open_edge:
                    continue
                e = (a[j] - a[i])
                nrm = Vector((e.y, -e.x, 0)).normalized() if e.length > 0 else Vector((0, 0, 1))
                lit = nrm.dot(Vector((-0.35, 0.94, 0)))
                t = (0.97 + 0.12 * lit) if bev else (wall + 0.10 * lit)
                lo = t if bev else t - 0.06
                s.tri(a[i], a[j], b[j], 1, [lo, lo, t])
                s.tri(a[i], b[j], b[i], 1, [lo, t, t])
    tops = [r[-1] for r in rings]
    flat = [p for t in tops for p in t]
    for t in tessellate_polygon([[(p.x, p.y, 0) for p in ring] for ring in tops]):
        a, b, c = (flat[i] for i in t)
        if (b - a).cross(c - a).z < 0:
            b, c = c, b
        s.tri(a, b, c, 1, [top + 0.06 * p.y for p in (a, b, c)])


def rot(poly, deg, at=(0, 0)):
    c, d = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return [(x * c - y * d + at[0], x * d + y * c + at[1]) for x, y in poly]


def arc(r, a0, a1, n, at=(0, 0), ry=None):
    ry = r if ry is None else ry
    return [(at[0] + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), at[1] + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]


def box(x0, y0, x1, y1):
    return [(x0, y0), (x1, y0), (x1, y1), (x0, y1)]


def plus(s):
    a, b = 0.30, 0.098
    plate(s, [(-b, -a), (b, -a), (b, -b), (a, -b), (a, b), (b, b), (b, a), (-b, a), (-b, b), (-a, b), (-a, -b), (-b, -b)])


def sword(s):
    # Drawn standing up, then leaned to the right.
    half = [(0.0, 0.43), (0.084, 0.315), (0.076, -0.080), (0.190, -0.080), (0.190, -0.172), (0.054, -0.172), (0.054, -0.262), (0.092, -0.318), (0.0, -0.392)]
    outline = half + [(-x, y) for x, y in reversed(half[1:-1])]
    plate(s, rot(outline, -45, (-0.01, -0.01)), slope=0.010, bevel=0.012)


def chevrons(s):
    t, h, r = 0.135, 0.275, 0.165
    one = [(-t - r / 2, -h), (-r / 2 + 0.02, -h), (r / 2 + 0.02, 0), (-r / 2 + 0.02, h), (-t - r / 2, h), (r / 2 - t, 0)]
    for dx in (-0.085, 0.165):
        plate(s, [(x + dx, y) for x, y in one])


def shield(s):
    half = [(0.0, 0.315), (0.13, 0.262), (0.258, 0.262), (0.250, 0.03), (0.165, -0.165), (0.0, -0.325)]
    outline = half + [(-x, y) for x, y in reversed(half[1:-1])]
    plate(s, outline, high=0.045, bevel=0.012)
    # A raised middle with a ridge down it.
    k = 0.66
    inner = [(x * k, y * k) for x, y in half]
    top, foot = Vector((*inner[0], FACE_W + 0.082)), Vector((*inner[-1], FACE_W + 0.074))
    for side in (1, -1):
        pts = [Vector((x * side, y, FACE_W + 0.058)) for x, y in inner[1:-1]]
        low = [Vector((p.x * 1.10, p.y * 1.10 + 0.0, FACE_W + 0.040)) for p in pts]
        ends = [Vector((0, inner[0][1] * 1.10, FACE_W + 0.040)), Vector((0, inner[-1][1] * 1.10, FACE_W + 0.040))]
        tone = 1.04 if side < 0 else 0.90
        chain, lowc = [top, *pts, foot], [ends[0], *low, ends[1]]
        for i in range(1, len(chain) - 1):
            tri_front(s, chain[0], chain[i], chain[i + 1], 1, tone)
        for i in range(len(chain) - 1):
            tri_front(s, lowc[i], lowc[i + 1], chain[i], 1, 0.74)
            tri_front(s, lowc[i + 1], chain[i + 1], chain[i], 1, 0.74)


def tri_front(s, a, b, c, column, tone):
    if (b - a).cross(c - a).z < 0:
        b, c = c, b
    s.tri(a, b, c, column, [tone] * 3)


def ball(s):
    at = (0.135, 0.0)
    plate(s, arc(0.185, 0, 330, 11, at), high=0.072, slope=0.014, bevel=0.034)
    # Three strokes behind it, flying to the right.
    for y, x0, x1 in ((0.165, -0.24, -0.01), (0.0, -0.36, -0.085), (-0.165, -0.24, -0.01)):
        t = 0.047
        plate(s, [(x0, y - 0.026), (x1, y - t), (x1, y + t), (x0, y + 0.026)], high=0.050, slope=0.008, bevel=0.010)


def fist(s):
    # One silhouette: the wrist, the hand and four knuckles; then the curled fingers and the thumb across them.
    tops, wide, x = (0.262, 0.302, 0.302, 0.268), 0.122, 0.244
    knuckles = []
    for i in range(4):
        r, l, y = x - wide * i, x - wide * (i + 1), tops[i]
        knuckles += [(r - 0.003, y - 0.035), (r - 0.030, y), (l + 0.030, y), (l + 0.003, y - 0.035)]
    outline = [(-0.150, -0.330), (0.140, -0.330), (0.140, -0.215), (0.241, -0.090)] + knuckles + [(-0.262, 0.03), (-0.241, -0.120), (-0.150, -0.225)]
    plate(s, outline, high=0.036, slope=0.010, bevel=0.0, wall=0.72, top=0.93)
    for i in range(4):
        r, y = x - wide * i, tops[i] - 0.022
        plate(s, box(r - wide + 0.009, 0.045, r - 0.009, y), low=0.03, high=0.080, slope=0.013, bevel=0.0, wall=0.78)
    plate(s, [(-0.250, -0.090), (0.060, -0.090), (0.125, -0.030), (0.085, 0.052), (-0.250, 0.052)], low=0.03, high=0.098, slope=0.014, bevel=0.0, wall=0.76)


def bolt(s):
    plate(s, [(0.100, 0.345), (-0.240, -0.050), (-0.040, -0.050), (-0.120, -0.345), (0.240, 0.095), (0.040, 0.095)])


def snowflake(s):
    # Three bars across and twelve barbs. Their tops step down half a millimetre at a time, so none lie in one plane.
    for i in range(3):
        plate(s, rot(box(-0.040, -0.345, 0.040, 0.345), 60 * i), high=0.064 - 0.003 * i, slope=0.010, bevel=0.0, wall=0.74)
    for i in range(6):
        for side in (1, -1):
            barb = rot(box(-0.028, 0.0, 0.028, 0.135), -60 * side)
            plate(s, rot([(x, y + 0.180) for x, y in barb], 60 * i), high=0.052, slope=0.008, bevel=0.0, wall=0.74, open_edge=0)


def arrows(s):
    one = [(0.045, -0.075), (0.180, -0.075), (0.180, -0.225), (0.405, 0.0), (0.180, 0.225), (0.180, 0.075), (0.045, 0.075)]
    plate(s, one)
    plate(s, [(-x, y) for x, y in one])


def bubble(s):
    n = 12
    out = arc(0.305, 15, 345, n - 1)
    hole = arc(0.205, 15, 345, n - 1)
    plate(s, out, holes=(hole,), high=0.060, slope=0.012, bevel=0.0, wall=0.76)
    # The light on it: a short curved stroke up on the left.
    hi = arc(0.158, 98, 178, 3) + arc(0.078, 178, 98, 3)
    plate(s, hi, high=0.050, slope=0.008, bevel=0.0, wall=0.78)


def magnet(s):
    n = 7
    ro, ri, legs, c = 0.265, 0.115, -0.035, 0.035
    bow = arc(ro, 0, 180, n, (0, c)) + [(-ro, legs - 0.085), (-ri, legs - 0.085)] + list(reversed(arc(ri, 0, 180, n - 2, (0, c)))) + [(ri, legs - 0.085), (ro, legs - 0.085)]
    plate(s, bow, slope=0.011, bevel=0.0, wall=0.74)
    for x0, x1 in ((-ro - 0.004, -ri + 0.004), (ri - 0.004, ro + 0.004)):
        plate(s, box(x0, legs - 0.255, x1, legs - 0.125), slope=0.011, bevel=0.014, wall=0.74)


def heart(s):
    half = [(0.0, 0.165), (0.075, 0.250), (0.170, 0.268), (0.262, 0.205), (0.285, 0.095), (0.225, -0.055), (0.0, -0.300)]
    plate(s, half[::-1] + [(-x, y) for x, y in half[1:-1]])


EMBLEMS = {"plus": plus, "diagonal sword": sword, "two forward chevrons": chevrons, "kite shield": shield,
           "ball with three trailing strokes": ball, "raised fist": fist, "lightning bolt": bolt, "six-arm snowflake": snowflake,
           "outward arrows": arrows, "bubble ring and highlight": bubble, "horseshoe magnet": magnet, "heart": heart}


# ---------------------------------------------------------------------------------------------- Blender
def build(row, column, ivory):
    half = Shape()
    sweet(half)
    EMBLEMS[row["emblem"]](half)
    half.with_back()
    end = Shape()
    wrapper_end(end)
    end.with_back()
    tris = half.tris + end.tris

    me = bpy.data.meshes.new(row["model"])
    points, index, faces = [], {}, []
    def vert(p):
        key = (round(p.x, 5), round(p.y, 5), round(p.z, 5))
        if key not in index:
            index[key] = len(points)
            points.append((p.x * HEIGHT, -p.z * HEIGHT, p.y * HEIGHT))   # Blender: X right, front to -Y, Z up
        return index[key]
    kept = []
    for pts, col, shades in tris:
        ids = [vert(p) for p in pts]
        if len(set(ids)) == 3 and (pts[1] - pts[0]).cross(pts[2] - pts[0]).length > 1e-7:
            faces.append(ids)
            kept.append((col, shades))
    me.from_pydata(points, [], faces)
    uv = me.uv_layers.new(name="UVMap")
    for poly, (col, shades) in zip(me.polygons, kept):
        poly.use_smooth = False
        for li, sh in zip(poly.loop_indices, shades):
            uv.data[li].uv = uv_of(column if col == 0 else ivory, sh)
    me.validate()
    ob = bpy.data.objects.new(row["model"], me)
    digest = hashlib.sha256()
    for p in points:
        digest.update(struct.pack("<3f", *(round(v, 6) for v in p)))
    for f in faces:
        digest.update(struct.pack("<3i", *f))
    for l in uv.data:
        digest.update(struct.pack("<2f", *(round(v, 5) for v in l.uv)))
    emblem = sum(1 for col, _ in kept if col == 1)
    xs, ys, zs = zip(*points)
    log = {"triangles": len(faces), "emblem_triangles": emblem, "size_m": [round(max(a) - min(a), 4) for a in (xs, zs, ys)], "shape": digest.hexdigest()[:16]}
    return ob, log


def material():
    mat = bpy.data.materials.new("Wrapped_Candy_Mat")
    mat.use_nodes = True
    nodes, links = mat.node_tree.nodes, mat.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(OUT, PALETTE))
    tex.interpolation = "Linear"
    links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.62
    return mat


def export(ob):
    bpy.ops.object.select_all(action="DESELECT")
    was = ob.location.copy()
    ob.location = (0, 0, 0)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, ob.name + ".fbx"), use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="FACE", use_mesh_modifiers=False,
                             add_leaf_bones=False, bake_anim=False, path_mode="STRIP")
    ob.location = was


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    render = args[args.index("--render") + 1] if "--render" in args else None
    icons = args[args.index("--icons") + 1] if "--icons" in args else None
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    rows = list(csv.DictReader(open(CSV, encoding="utf-8-sig")))
    write_palette(os.path.join(OUT, PALETTE), [rgb(r["wrapper_hex"]) for r in rows] + [rgb(IVORY)])
    mat = material()
    log_path = os.path.join(HERE, "build_log.json")
    log = json.load(open(log_path)) if os.path.exists(log_path) else {}
    objects = []
    for i, row in enumerate(rows):
        if only and row["model"] not in only:
            continue
        ob, info = build(row, i, len(rows))
        ob.data.materials.append(mat)
        bpy.context.scene.collection.objects.link(ob)
        k = len(objects)
        ob.location = ((k % 6) * 0.42, 0, -(k // 6) * 0.24)
        objects.append(ob)
        fbx = os.path.join(OUT, ob.name + ".fbx")
        same = os.path.exists(fbx) and log.get(ob.name, {}).get("shape") == info["shape"]
        if "--no-export" not in args and (not same or "--force" in args):
            export(ob)
            print("CANDY exported", ob.name)
        if "--no-export" not in args:
            log[ob.name] = info
        print("CANDY", ob.name, info)
    if "--no-export" not in args:
        json.dump(log, open(log_path, "w", newline="\n"), indent=1)
        if not only:
            bpy.context.preferences.filepaths.save_version = 0
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Wrapped_Candies.blend"), relative_remap=True)
    if render or icons:
        import importlib.util
        sys.dont_write_bytecode = True
        spec = importlib.util.spec_from_file_location("preview", os.path.join(HERE, "preview.py"))
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
        if icons:
            mod.icons(objects, icons)
        if render:
            mod.shots(objects, render)


main()

"""The Pumpkin Man's faces (Pumpkin Sparring; user 2026-12-05: "a few more expressions, like when he's taunting or
when he's getting hurt or when he's tired or feeling crazy or even scared").

Writes Assets/Models/Bonus/Sparring/Pumpkin_Man_Faces.json: the flat drawings that Tools > 429 Game > Bonus > Set Up
Pumpkin Sparring wraps onto the man's head (one shows at a time), and faces_preview.png next to this file.
- Fight and Taunt: the user's pumpkin_bleh drawing (Fight cut as the first face was; Taunt with its whole tongue out).
- Hurt: the user's pumpkin_get_hit drawing (its squeezed eyes, open mouth and tongue).
- Tired, Crazy, Scared, Dizzy: drawn here in the same ink style.
The user's drawings are read from drawings/*.json (their meshes, dumped from Assets/Models/Bedroom_Stuffs/*.fbx).

Everything is in pumpkin_bleh's drawing units (metres, x to the right and y up as seen from the front). "frame" is
pumpkin_bleh's outline box: the menu fits that box to the head's front as it did for the first face. Each face has three
layers: ink (the pumpkin's own material, on its dark ink spot), fill (the tongue: Pumpkin_Man_Tongue_Mat) and glow (lit:
Pumpkin_Man_Face_Glow_Mat).

Run from the repo root:
  uv run --python 3.12 --no-project --with shapely --with mapbox-earcut --with numpy --with pillow python -I Exports/Sparring/make_faces.py
"""
import json
import math
from pathlib import Path

import mapbox_earcut as earcut
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from shapely import affinity
from shapely.geometry import GeometryCollection, MultiPolygon, Point, Polygon, box
from shapely.ops import unary_union

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
OUT = REPO / "Assets/Models/Bonus/Sparring/Pumpkin_Man_Faces.json"
PREVIEW = HERE / "faces_preview.png"

# The pumpkin (Pumpkin_On_Tree's pumpkin_1 mesh) and how the menu fits the frame onto it: FaceFit of its front.
PUMPKIN_EXTENTS = (0.309, 0.253)
FACE_FIT = 0.85

INK = (0.17, 0.16, 0.14)
TONGUE = (0.86, 0.3, 0.36)
GLOW = (1.0, 0.78, 0.25)
SKIN = (0.93, 0.5, 0.16)


# ---------- The user's drawings ----------

def load(name):
    d = json.loads((HERE / "drawings" / f"{name}.json").read_text())
    return np.array(d["v"]), d["t"]


def islands(v, t):
    """Each vertex's island: the corners of a triangle, and vertices at one spot, go together."""
    parent = list(range(len(v)))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i

    def join(a, b):
        a, b = find(a), find(b)
        if a != b:
            parent[a] = b

    for k in range(0, len(t), 3):
        join(t[k], t[k + 1])
        join(t[k], t[k + 2])
    spots = {}
    for i, p in enumerate(v):
        key = tuple(np.round(p * 100000).astype(int))
        if key in spots:
            join(i, spots[key])
        else:
            spots[key] = i
    return [find(i) for i in range(len(v))]


def island_boxes(v, roots):
    boxes = {}
    for i, r in enumerate(roots):
        x, y = v[i][0], v[i][1]
        b = boxes.get(r)
        boxes[r] = (x, y, x, y) if b is None else (min(b[0], x), min(b[1], y), max(b[2], x), max(b[3], y))
    return boxes


def union_of(v, t, keep):
    """The drawing's triangles that keep(a, b, c) takes, as one clean 2D shape."""
    parts = []
    for k in range(0, len(t), 3):
        a, b, c = t[k], t[k + 1], t[k + 2]
        if not keep(a, b, c):
            continue
        p = Polygon([v[a][:2], v[b][:2], v[c][:2]])
        if p.area > 1e-10:
            parts.append(p)
    # A hair out and back in closes the cracks between the triangles.
    return unary_union(parts).buffer(0.0004).buffer(-0.0004)


def holes_in(shape, where, smallest=0.0008):
    """The holes of a shape (the skin inside a closed stroke) whose middle is where(point)."""
    found = []
    for poly in polygons(shape):
        for ring in poly.interiors:
            hole = Polygon(ring)
            if hole.area >= smallest and where(hole.representative_point()):
                found.append(hole)
    return unary_union(found) if found else Polygon()


def polygons(shape):
    if shape.is_empty:
        return []
    if isinstance(shape, Polygon):
        return [shape]
    if isinstance(shape, (MultiPolygon, GeometryCollection)):
        return [g for g in shape.geoms if isinstance(g, Polygon) and not g.is_empty]
    return []


bleh_v, bleh_t = load("pumpkin_bleh")
bleh_roots = islands(bleh_v, bleh_t)
bleh_boxes = island_boxes(bleh_v, bleh_roots)
# The biggest island is the outline with the grin and tongue in it; its box is the frame (as the menu had it).
OUTLINE = max(bleh_boxes, key=lambda r: (bleh_boxes[r][2] - bleh_boxes[r][0]) * (bleh_boxes[r][3] - bleh_boxes[r][1]))
ob = bleh_boxes[OUTLINE]
FRAME = ((ob[0] + ob[2]) / 2, (ob[1] + ob[3]) / 2, (ob[2] - ob[0]) / 2, (ob[3] - ob[1]) / 2)

# The first face's cut (SparringSetupMenu before 2026-12-05 evening): the grin inside this ellipse, the eyes in this box.
CROP_RADII = (0.44, 0.36)
CROP_MIDDLE_Y = -0.08
KEEP_BOX = (-0.42, -0.45, 0.42, 0.3)
# Taunt: the whole tongue too (it hangs to the outline's bottom).
TONGUE_CUT = Polygon([(-0.238, -0.17), (-0.238, -0.445), (-0.205, -0.505), (-0.1, -0.548), (0.0, -0.52),
                      (0.058, -0.475), (0.085, -0.42), (0.085, -0.17)])


def in_crop(p):
    x, y = p[0] / CROP_RADII[0], (p[1] - CROP_MIDDLE_Y) / CROP_RADII[1]
    return x * x + y * y < 1.0


def kept_island(r):
    b = bleh_boxes[r]
    return b[0] > KEEP_BOX[0] and b[2] < KEEP_BOX[2] and b[1] > KEEP_BOX[1] and b[3] < KEEP_BOX[3]


def bleh_face(with_tongue):
    def keep(a, b, c):
        r = bleh_roots[a]
        if r != OUTLINE:
            return kept_island(r)
        if all(in_crop(bleh_v[i]) for i in (a, b, c)):
            return True
        return with_tongue and all(TONGUE_CUT.contains(Point(bleh_v[i][0], bleh_v[i][1])) for i in (a, b, c))

    ink = union_of(bleh_v, bleh_t, keep)
    fill = holes_in(ink, lambda p: TONGUE_CUT.contains(p) and p.y < -0.25) if with_tongue else Polygon()
    return {"ink": ink, "fill": fill}


def hurt_face():
    v, t = load("pumpkin_get_hit")
    roots = islands(v, t)
    boxes = island_boxes(v, roots)
    keep_box = (-0.1, -0.46, 0.5, 0.1)

    def keep(a, b, c):
        bx = boxes[roots[a]]
        return bx[0] > keep_box[0] and bx[2] < keep_box[2] and bx[1] > keep_box[1] and bx[3] < keep_box[3]

    ink = union_of(v, t, keep)
    tongue = holes_in(ink, lambda p: p.y < -0.28)
    # Its pumpkin is drawn smaller (body about 0.87 m wide to the bleh's 1.09) and turned: centred on its features and
    # grown to the bleh's size, its eyes about where the bleh's are.
    centre = (0.235, -0.09)
    grow = 1.42

    def fit(g):
        g = affinity.translate(g, -centre[0], -centre[1])
        g = affinity.scale(g, grow, grow, origin=(0, 0))
        return affinity.translate(g, FRAME[0], FRAME[1] - 0.06)

    return {"ink": fit(ink), "fill": fit(tongue)}


# ---------- Drawing in the same ink style ----------

def curve(points, n=40):
    """A smooth line through the points (Catmull-Rom)."""
    p = [np.array(q, float) for q in points]
    p = [p[0] * 2 - p[1]] + p + [p[-1] * 2 - p[-2]]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = p[i - 1], p[i], p[i + 1], p[i + 2]
        for k in range(n):
            s = k / n
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * s + (2 * p0 - 5 * p1 + 4 * p2 - p3) * s * s +
                              (-p0 + 3 * p1 - 3 * p2 + p3) * s * s * s))
    out.append(p[-2])
    return np.array(out)


def stroke(points, w_start, w_mid, w_end):
    """A brush stroke along the points: as wide as w_start at its start, w_mid at its middle, w_end at its end, round ends."""
    pts = np.asarray(points, float)
    seg = np.diff(pts, axis=0)
    length = np.concatenate([[0], np.cumsum(np.hypot(seg[:, 0], seg[:, 1]))])
    s = length / max(length[-1], 1e-9)
    w = np.where(s < 0.5, w_start + (w_mid - w_start) * (s / 0.5), w_mid + (w_end - w_mid) * ((s - 0.5) / 0.5))
    d = np.gradient(pts, axis=0)
    d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
    nrm = np.stack([-d[:, 1], d[:, 0]], axis=1)
    left = pts + nrm * (w / 2)[:, None]
    right = pts - nrm * (w / 2)[:, None]
    body = Polygon(np.vstack([left, right[::-1]])).buffer(0)
    caps = [Point(pts[0]).buffer(w[0] / 2, 12), Point(pts[-1]).buffer(w[-1] / 2, 12)]
    return unary_union([body] + caps)


def ellipse(cx, cy, rx, ry, turn=0.0, n=96, wobble=None):
    a = np.linspace(0, 2 * math.pi, n, endpoint=False)
    r = np.ones_like(a)
    if wobble:
        waves, amount = wobble
        r = 1 + amount * np.sin(a * waves)
    pts = np.stack([np.cos(a) * rx * r, np.sin(a) * ry * r], axis=1)
    poly = Polygon(pts)
    return affinity.translate(affinity.rotate(poly, turn, origin=(0, 0)), cx, cy)


def ring(cx, cy, rx, ry, width, turn=0.0):
    return ellipse(cx, cy, rx + width / 2, ry + width / 2, turn).difference(
        ellipse(cx, cy, rx - width / 2, ry - width / 2, turn))


def spiral(cx, cy, r_out, turns, width, clockwise):
    """A spiral in to its middle, thick outside and thin inside."""
    n = int(turns * 64)
    t = np.linspace(0, 1, n)
    a = t * turns * 2 * math.pi * (-1 if clockwise else 1) + math.pi / 2
    r = r_out * (1 - t) + 0.008
    pts = np.stack([cx + np.cos(a) * r, cy + np.sin(a) * r], axis=1)
    return stroke(pts, width, width * 0.85, width * 0.45)


def teardrop(cx, cy, size, turn, width):
    """A drop of sweat (pointing up, turned by turn degrees): its ink outline."""
    a = np.linspace(0, 2 * math.pi, 64, endpoint=False)
    # A circle pulled up into a point.
    x = np.sin(a) * (0.55 - 0.45 * np.cos(a)) * 0.62
    y = -np.cos(a)
    pts = np.stack([x * size, y * size * 0.62], axis=1)
    outer = affinity.translate(affinity.rotate(Polygon(pts), turn, origin=(0, 0)), cx, cy)
    return outer.difference(outer.buffer(-width))


def tongue_shape(cx, top, width, length, turn):
    """A tongue hanging from (cx, top): its shape, its outline and its groove."""
    r = width / 2
    shape = unary_union([box(cx - r, top - length + r, cx + r, top), Point(cx, top - length + r).buffer(r, 32)])
    shape = affinity.rotate(shape, turn, origin=(cx, top))
    groove = affinity.rotate(stroke(curve([(cx, top - 0.03), (cx + 0.002, top - length * 0.45), (cx, top - length * 0.62)]),
                                    0.006, 0.012, 0.005), turn, origin=(cx, top))
    outline = shape.boundary.buffer(0.009)
    return shape, outline, groove


def mirror(g):
    return affinity.scale(g, -1, 1, origin=(0, 0))


def scared_face():
    ink = []
    for side in (-1, 1):
        cx = 0.2 * side
        ink.append(ring(cx, 0.05, 0.118, 0.138, 0.034))
        # Tiny pupils.
        ink.append(ellipse(cx - 0.02 * side, 0.074, 0.035, 0.038))
        # Worried brows: their inner ends up.
        ink.append(stroke(curve([(cx + 0.175 * side, 0.205), (cx + 0.04 * side, 0.26), (cx - 0.09 * side, 0.33)]),
                          0.018, 0.044, 0.018))
    # An open, shaking "oh!".
    ink.append(ellipse(0, -0.25, 0.1, 0.125, wobble=(6, 0.035)))
    ink.append(teardrop(0.415, 0.2, 0.13, -20, 0.022))
    ink.append(teardrop(0.475, 0.025, 0.095, -12, 0.019))
    return {"ink": unary_union(ink)}


def tired_face():
    ink = []
    for side in (-1, 1):
        cx = 0.2 * side
        outer, inner = cx + 0.135 * side, cx - 0.125 * side
        # A heavy lid, drooping at its outer end; the lower half of the eye under it; the pupil hanging from the lid.
        ink.append(stroke(curve([(outer, 0.05), (cx, 0.09), (inner, 0.072)]), 0.024, 0.05, 0.022))
        ink.append(stroke(curve([(outer + 0.01 * -side, 0.06), (cx + 0.045 * side, -0.018), (cx - 0.05 * side, -0.022),
                                 (inner + 0.01 * side, 0.068)]), 0.014, 0.028, 0.014))
        ink.append(ellipse(cx - 0.01 * side, 0.046, 0.052, 0.052).intersection(box(-1, -1, 1, 0.075)))
        # Bags under the eyes, flat sad brows.
        ink.append(stroke(curve([(outer - 0.02 * side, -0.075), (cx, -0.108), (inner + 0.02 * side, -0.08)]), 0.008, 0.018, 0.008))
        ink.append(stroke(curve([(outer + 0.01 * side, 0.16), (cx + 0.01 * side, 0.2), (inner, 0.21)]), 0.016, 0.032, 0.016))
    # Panting: a wide-open mouth, the tongue hanging out.
    mouth = Polygon([(0.165 * math.cos(a), -0.14 - 0.2 * math.sin(a)) for a in np.linspace(0, math.pi, 48)])
    mouth = mouth.buffer(-0.018).buffer(0.018)
    tongue, outline, groove = tongue_shape(0.06, -0.235, 0.145, 0.25, 10)
    ink.append(mouth.difference(tongue))
    ink += [outline, groove]
    ink.append(teardrop(0.42, 0.19, 0.13, -20, 0.022))
    ink.append(teardrop(0.48, 0.015, 0.095, -12, 0.019))
    return {"ink": unary_union(ink), "fill": tongue}


def crazy_face(glow_mouth):
    ink, glow = [], []
    # Wild eyes: one big, one small, lit from inside, tiny pupils.
    for cx, cy, r, w, px, py, pr in ((-0.21, 0.065, 0.138, 0.034, -0.168, 0.105, 0.027),
                                     (0.215, 0.035, 0.085, 0.032, 0.218, 0.03, 0.032)):
        ink.append(ring(cx, cy, r, r, w))
        pupil = ellipse(px, py, pr, pr)
        ink.append(pupil)
        glow.append(ellipse(cx, cy, r - 0.004, r - 0.004).difference(pupil))
    # One brow up in an arch, the other down, angry.
    ink.append(stroke(curve([(-0.39, 0.21), (-0.24, 0.32), (-0.08, 0.245)]), 0.018, 0.044, 0.018))
    ink.append(stroke(curve([(0.35, 0.215), (0.22, 0.17), (0.09, 0.11)]), 0.018, 0.046, 0.026))
    # A cross vein on the brow (the cartoon "mad" mark).
    vx, vy, s = 0.355, 0.31, 0.06
    for qx in (-1, 1):
        for qy in (-1, 1):
            ink.append(stroke(curve([(vx + qx * s * 0.22, vy + qy * s), (vx + qx * s * 0.3, vy + qy * s * 0.3),
                                     (vx + qx * s, vy + qy * s * 0.22)], 12), 0.016, 0.024, 0.016))
    # An ear-to-ear grin full of sharp teeth.
    top = curve([(-0.42, -0.02), (-0.2, -0.08), (0.0, -0.1), (0.2, -0.085), (0.42, -0.035)])
    bottom = curve([(0.42, -0.035), (0.26, -0.25), (0.0, -0.36), (-0.26, -0.27), (-0.42, -0.02)])
    mouth = Polygon(np.vstack([top, bottom])).buffer(0)

    def y_on(line, x):
        order = np.argsort(line[:, 0])
        return float(np.interp(x, line[order, 0], line[order, 1]))

    teeth = []
    for x in (-0.29, -0.175, -0.06, 0.06, 0.175, 0.29):
        y = y_on(top, x)
        teeth.append(Polygon([(x - 0.038, y + 0.02), (x + 0.038, y + 0.02), (x, y - 0.075)]))
    for x in (-0.215, -0.1, 0.015, 0.13, 0.24):
        y = y_on(bottom, x)
        teeth.append(Polygon([(x - 0.036, y - 0.02), (x + 0.036, y - 0.02), (x, y + 0.072)]))
    teeth = unary_union(teeth).intersection(mouth)
    if glow_mouth:
        edge = mouth.boundary.buffer(0.012).intersection(mouth.buffer(0.012))
        ink.append(edge)
        ink.append(teeth.boundary.buffer(0.006).intersection(mouth))
        glow.append(mouth.difference(teeth).difference(edge))
    else:
        ink.append(mouth.difference(teeth))
    return {"ink": unary_union(ink), "glow": unary_union(glow)}


def dizzy_face():
    ink = [spiral(-0.205, 0.05, 0.135, 2.3, 0.03, True), spiral(0.205, 0.05, 0.135, 2.3, 0.03, False)]
    for side in (-1, 1):
        cx = 0.2 * side
        ink.append(stroke(curve([(cx + 0.12 * side, 0.225), (cx, 0.27), (cx - 0.11 * side, 0.235)]), 0.014, 0.03, 0.014))
    xs = np.linspace(-0.2, 0.2, 80)
    wave = np.stack([xs, -0.21 + 0.032 * np.sin((xs + 0.2) / 0.4 * 3 * math.pi)], axis=1)
    tongue, outline, groove = tongue_shape(0.1, -0.215, 0.13, 0.2, -14)
    ink.append(stroke(wave, 0.016, 0.036, 0.016))
    ink += [outline, groove]
    return {"ink": unary_union(ink).difference(tongue.buffer(-0.009)), "fill": tongue}


# ---------- Out ----------

def triangulate(shape):
    """Points (x, y, ...) and triangles of a shape, each triangle turned the same way (clockwise from the front)."""
    points, triangles = [], []
    for poly in polygons(shape.buffer(0)):
        poly = poly.simplify(0.0006)
        if poly.is_empty or not isinstance(poly, Polygon):
            continue
        rings = [np.array(poly.exterior.coords)[:-1]] + [np.array(r.coords)[:-1] for r in poly.interiors]
        rings = [r for r in rings if len(r) >= 3]
        verts = np.vstack(rings)
        ends = np.cumsum([len(r) for r in rings]).astype(np.uint32)
        idx = earcut.triangulate_float64(verts, ends)
        base = len(points) // 2
        points += verts.reshape(-1).tolist()
        for k in range(0, len(idx), 3):
            a, b, c = int(idx[k]), int(idx[k + 1]), int(idx[k + 2])
            pa, pb, pc = verts[a], verts[b], verts[c]
            area = (pb[0] - pa[0]) * (pc[1] - pa[1]) - (pc[0] - pa[0]) * (pb[1] - pa[1])
            if area > 0:
                b, c = c, b
            triangles += [base + a, base + b, base + c]
    return [round(p, 5) for p in points], triangles


def layer(face, name):
    g = face.get(name)
    if g is None or g.is_empty:
        return {"points": [], "triangles": []}
    pts, tris = triangulate(g)
    return {"points": pts, "triangles": tris}


faces = {
    "Fight": bleh_face(False),
    "Taunt": bleh_face(True),
    "Hurt": hurt_face(),
    "Tired": tired_face(),
    "Crazy": crazy_face(glow_mouth=False),
    "Scared": scared_face(),
    "Dizzy": dizzy_face(),
}

data = {"frame": [round(f, 6) for f in FRAME], "faces": []}
for name, face in faces.items():
    entry = {"name": name, "ink": layer(face, "ink"), "fill": layer(face, "fill"), "glow": layer(face, "glow")}
    data["faces"].append(entry)
    counts = ", ".join(f"{k} {len(entry[k]['points']) // 2}/{len(entry[k]['triangles']) // 3}" for k in ("ink", "fill", "glow"))
    print(f"{name}: {counts}")
OUT.write_text(json.dumps(data, separators=(",", ":")))
print("wrote", OUT, f"{OUT.stat().st_size // 1024} KB; frame", data["frame"])


# ---------- Preview: each face on the head's front, as the menu fits it ----------

def to_head(x, y):
    """Drawing units to the head's front as seen from in front of the man (metres at size 1), as the menu maps them."""
    u = (x - FRAME[0]) / FRAME[2]
    w = (y - FRAME[1]) / FRAME[3]
    return u * FACE_FIT * PUMPKIN_EXTENTS[0], w * FACE_FIT * PUMPKIN_EXTENTS[1]


tile, margin = 420, 30
cols = 4
rows = math.ceil(len(faces) / cols)
img = Image.new("RGB", (cols * tile, rows * tile), (52, 56, 68))
dr = ImageDraw.Draw(img)
font = ImageFont.load_default(size=26)
px_per_m = (tile - 2 * margin) / (2 * PUMPKIN_EXTENTS[0])


def col(c):
    return tuple(int(255 * v) for v in c)


for i, (name, face) in enumerate(faces.items()):
    ox, oy = (i % cols) * tile + tile / 2, (i // cols) * tile + tile / 2 + 10

    def p(x, y):
        hx, hy = to_head(x, y)
        return ox + hx * px_per_m, oy - hy * px_per_m

    rx, ry = PUMPKIN_EXTENTS[0] * px_per_m, PUMPKIN_EXTENTS[1] * px_per_m
    dr.ellipse([ox - rx, oy - ry, ox + rx, oy + ry], fill=col(SKIN))
    # Fill and glow under the ink, as the menu lays them; each layer through a mask so its holes stay open.
    for key, colour in (("fill", TONGUE), ("glow", GLOW), ("ink", INK)):
        g = face.get(key)
        if g is None or g.is_empty:
            continue
        mask = Image.new("L", img.size, 0)
        md = ImageDraw.Draw(mask)
        for poly in polygons(g.buffer(0)):
            md.polygon([p(x, y) for x, y in poly.exterior.coords], fill=255)
            for hole in poly.interiors:
                md.polygon([p(x, y) for x, y in hole.coords], fill=0)
        img.paste(Image.new("RGB", img.size, col(colour)), (0, 0), mask)
    dr.text((ox - tile / 2 + 14, oy - tile / 2 - 4), name, fill=(240, 240, 240), font=font)
img.save(PREVIEW)
print("preview", PREVIEW)

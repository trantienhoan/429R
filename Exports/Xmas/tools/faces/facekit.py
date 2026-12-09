"""Tiny vector kit for the snowball faces: shapely shapes, drawn 4x and scaled down (smooth ink)."""
import math
from PIL import Image, ImageDraw
from shapely.geometry import Point, Polygon, LineString
from shapely.ops import unary_union
from shapely import affinity

S = 4096
INK = (22, 20, 28, 255)
WHITE = (255, 255, 255, 255)
TONGUE = (228, 80, 106, 255)
TONGUE_DARK = (150, 30, 58, 255)
MOUTH = (70, 12, 22, 255)
TEETH = (255, 252, 242, 255)
LIP = (236, 104, 126, 255)
BLUSH = (255, 104, 128, 110)
TEAR = (150, 210, 255, 235)

LINE = 0.030
THIN = 0.016


def circle(x, y, r):
    return Point(x, y).buffer(r, resolution=64)


def ellipse(x, y, rx, ry, rot=0.0):
    e = affinity.scale(Point(0, 0).buffer(1.0, resolution=96), rx, ry, origin=(0, 0))
    if rot:
        e = affinity.rotate(e, rot, origin=(0, 0))
    return affinity.translate(e, x, y)


def bez(p0, p1, p2, p3, n=90):
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u ** 3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t ** 3 * p3[0],
                    u ** 3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t ** 3 * p3[1]))
    return out


def qbez(p0, p1, p2, n=70):
    out = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        out.append((u * u * p0[0] + 2 * u * t * p1[0] + t * t * p2[0], u * u * p0[1] + 2 * u * t * p1[1] + t * t * p2[1]))
    return out


def stroke(pts, w=LINE):
    return LineString(pts).buffer(w / 2, cap_style=1, join_style=1, resolution=32)


def taper(pts, w0, wmid, w1):
    """A brush stroke: width w0 at the start, wmid in the middle, w1 at the end, round ends."""
    n = len(pts)
    left, right = [], []
    for i, (x, y) in enumerate(pts):
        t = i / (n - 1)
        w = w0 * (1 - t) + w1 * t + (wmid - (w0 + w1) / 2) * 4 * t * (1 - t)
        a = pts[max(i - 1, 0)]
        b = pts[min(i + 1, n - 1)]
        dx, dy = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dy) or 1.0
        nx, ny = -dy / ln, dx / ln
        left.append((x + nx * w / 2, y + ny * w / 2))
        right.append((x - nx * w / 2, y - ny * w / 2))
    shape = Polygon(left + right[::-1]).buffer(0)
    caps = [circle(pts[0][0], pts[0][1], max(w0, 1e-4) / 2), circle(pts[-1][0], pts[-1][1], max(w1, 1e-4) / 2)]
    return unary_union([shape] + caps)


def outline(shape, w=LINE):
    return shape.boundary.buffer(w / 2, cap_style=1, join_style=1, resolution=32)


def above(points, top=-1.0):
    """The region above a left-to-right curve."""
    return Polygon(list(points) + [(points[-1][0], top), (points[0][0], top)]).buffer(0)


def below(points, bottom=2.0):
    return Polygon(list(points) + [(points[-1][0], bottom), (points[0][0], bottom)]).buffer(0)


class Face:
    def __init__(self):
        self.layers = []

    def add(self, geom, color):
        if geom is not None and not geom.is_empty:
            self.layers.append((geom, color))

    def eye(self, cx, cy, rx, ry, lid=None, lower=None, pupil=0.46, look=(0.0, 0.0), rot=0.0, lid_w=1.35,
            lashes=0, shine=True):
        """An open eye looking straight out. lid = (left y, middle y, right y) in eye units from the centre
        (negative = up): the upper lid covers what is above it. lower likewise from below."""
        e = ellipse(cx, cy, rx, ry, rot)
        vis = e
        lid_line = None
        if lid:
            pts = qbez((cx - rx * 1.25, cy + lid[0] * ry), (cx, cy + lid[1] * ry * 2 - (lid[0] + lid[2]) * ry / 2),
                       (cx + rx * 1.25, cy + lid[2] * ry))
            vis = vis.difference(above(pts))
            lid_line = LineString(pts).intersection(e.buffer(rx * 0.10))
        if lower:
            pts2 = qbez((cx - rx * 1.25, cy + lower[0] * ry), (cx, cy + lower[1] * ry * 2 - (lower[0] + lower[2]) * ry / 2),
                        (cx + rx * 1.25, cy + lower[2] * ry))
            vis = vis.difference(below(pts2))
        pr = min(rx, ry) * pupil
        px, py = cx + look[0] * rx, cy + look[1] * ry
        pup = circle(px, py, pr).intersection(vis)
        self.add(vis, WHITE)
        self.add(pup, INK)
        if shine:
            self.add(circle(px - pr * 0.32, py - pr * 0.30, pr * 0.30).intersection(vis), WHITE)
        self.add(outline(vis), INK)
        if lid_line is not None and not lid_line.is_empty:
            self.add(lid_line.buffer(LINE * lid_w / 2, cap_style=1, join_style=1), INK)
        for i in range(lashes):
            side = 1 if cx > 0.5 else -1
            bx = cx + side * rx * (0.55 + 0.22 * i)
            by = cy + (lid[2 if side > 0 else 0] if lid else -1.0) * ry * (0.85 - 0.1 * i) - ry * 0.05
            self.add(taper([(bx, by), (bx + side * rx * 0.28, by - ry * 0.42)], LINE * 0.9, LINE * 0.7, LINE * 0.25), INK)
        return vis

    def brow(self, pts, w0=0.050, wmid=0.060, w1=0.020):
        self.add(taper(pts, w0, wmid, w1), INK)

    def render(self, out=1024):
        img = Image.new('RGBA', (S, S), (0, 0, 0, 0))
        for geom, color in self.layers:
            mask = raster(geom)
            if color[3] < 255:
                mask = mask.point(lambda v, a=color[3]: v * a // 255)
            layer = Image.new('RGBA', (S, S), color[:3] + (0,))
            layer.putalpha(mask)
            img = Image.alpha_composite(img, layer)
        small = img.convert('RGBa').resize((out, out), Image.LANCZOS).convert('RGBA')
        # Ink colour under the clear parts too, so filtering and mipmaps fade to ink, not to a halo.
        bg = Image.new('RGBA', small.size, INK[:3] + (0,))
        r, g, b, a = small.split()
        solid = Image.merge('RGB', (r, g, b))
        base = Image.new('RGB', small.size, INK[:3])
        base.paste(solid, mask=a.point(lambda v: 255 if v > 0 else 0))
        res = base.convert('RGBA')
        res.putalpha(a)
        return res


def raster(geom):
    m = Image.new('L', (S, S), 0)
    d = ImageDraw.Draw(m)
    polys = []
    if geom.geom_type == 'Polygon':
        polys = [geom]
    elif hasattr(geom, 'geoms'):
        for g in geom.geoms:
            if g.geom_type == 'Polygon':
                polys.append(g)
            elif g.geom_type == 'MultiPolygon':
                polys.extend(g.geoms)
    for p in polys:
        d.polygon([(x * S, y * S) for x, y in p.exterior.coords], fill=255)
        for ring in p.interiors:
            d.polygon([(x * S, y * S) for x, y in ring.coords], fill=0)
    return m

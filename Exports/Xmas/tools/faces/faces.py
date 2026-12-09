"""The annoying snowball faces (user 2026-12-09: "make them punchable, make them so people get annoyed just by looking
at it, make at least 6 of them"). All look straight at the player. Writes face_XX_<name>.png (1024, alpha) and a
preview sheet on snow discs. Run: uv run --python 3.12 --with shapely --with pillow python -I faces.py [out_dir]"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from shapely.geometry import Polygon
from shapely.ops import unary_union
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from facekit import (Face, ellipse, circle, bez, qbez, stroke, taper, outline, above, below, LINE, THIN, INK, WHITE,
                     TONGUE, TONGUE_DARK, MOUTH, TEETH, LIP, BLUSH, TEAR)


def closed(top, bottom):
    """A closed shape from a top curve (left to right) and a bottom curve (right to left)."""
    return Polygon(list(top) + list(bottom)).buffer(0)


def smug():
    f = Face()
    f.eye(0.355, 0.435, 0.088, 0.070, lid=(0.10, -0.05, -0.18), look=(0.05, 0.22))
    f.eye(0.645, 0.435, 0.088, 0.070, lid=(-0.18, -0.05, 0.10), look=(-0.05, 0.22))
    f.brow(bez((0.255, 0.335), (0.29, 0.255), (0.39, 0.235), (0.445, 0.285)), 0.040, 0.058, 0.020)
    f.brow(bez((0.555, 0.355), (0.60, 0.338), (0.68, 0.338), (0.745, 0.352)), 0.024, 0.052, 0.036)
    f.add(taper(bez((0.395, 0.680), (0.47, 0.705), (0.57, 0.695), (0.632, 0.632)), 0.020, 0.036, 0.024), INK)
    f.add(taper(qbez((0.652, 0.600), (0.675, 0.622), (0.660, 0.652)), 0.012, 0.020, 0.010), INK)
    return f


def nyah():
    f = Face()
    f.eye(0.355, 0.430, 0.090, 0.085, lower=(0.62, 0.42, 0.62), look=(0.06, 0.0))
    f.eye(0.645, 0.430, 0.090, 0.085, lower=(0.62, 0.42, 0.62), look=(-0.06, 0.0))
    f.brow(bez((0.250, 0.300), (0.30, 0.240), (0.39, 0.240), (0.440, 0.290)), 0.036, 0.056, 0.020)
    f.brow(bez((0.560, 0.290), (0.61, 0.240), (0.70, 0.240), (0.750, 0.300)), 0.020, 0.056, 0.036)
    mouth = ellipse(0.50, 0.660, 0.100, 0.050, -4)
    f.add(mouth, MOUTH)
    f.add(outline(mouth, LINE * 1.05), INK)
    left = bez((0.448, 0.655), (0.425, 0.720), (0.432, 0.800), (0.500, 0.840))
    right = bez((0.500, 0.840), (0.572, 0.800), (0.578, 0.720), (0.555, 0.655))
    tongue = closed(left, right).difference(above([(0.30, 0.662), (0.70, 0.652)]))
    f.add(tongue, TONGUE)
    f.add(stroke(qbez((0.500, 0.690), (0.497, 0.740), (0.503, 0.785)), THIN), TONGUE_DARK)
    f.add(outline(tongue, LINE * 0.95), INK)
    return f


def grin():
    f = Face()
    f.eye(0.355, 0.415, 0.082, 0.078, lower=(0.30, -0.05, 0.30), look=(0.05, -0.18))
    f.eye(0.645, 0.415, 0.082, 0.078, lower=(0.30, -0.05, 0.30), look=(-0.05, -0.18))
    f.brow(bez((0.255, 0.300), (0.29, 0.240), (0.39, 0.235), (0.440, 0.275)), 0.034, 0.054, 0.020)
    f.brow(bez((0.560, 0.275), (0.61, 0.235), (0.71, 0.240), (0.745, 0.300)), 0.020, 0.054, 0.034)
    top = bez((0.255, 0.575), (0.38, 0.640), (0.62, 0.640), (0.745, 0.575))
    bot = bez((0.745, 0.575), (0.680, 0.810), (0.320, 0.810), (0.255, 0.575))
    mouth = closed(top, bot)
    f.add(mouth, TEETH)
    gaps = [stroke([(x, 0.58), (x + 0.004, 0.84)], THIN * 0.9) for x in (0.335, 0.400, 0.465, 0.535, 0.600, 0.665)]
    gaps.append(stroke(bez((0.27, 0.610), (0.40, 0.715), (0.60, 0.715), (0.73, 0.610)), THIN * 1.15))
    f.add(unary_union(gaps).intersection(mouth), INK)
    f.add(outline(mouth, LINE * 1.1), INK)
    f.add(taper(qbez((0.250, 0.545), (0.228, 0.578), (0.240, 0.612)), 0.010, 0.020, 0.010), INK)
    f.add(taper(qbez((0.750, 0.545), (0.772, 0.578), (0.760, 0.612)), 0.010, 0.020, 0.010), INK)
    return f


def duck():
    f = Face()
    f.add(ellipse(0.285, 0.575, 0.062, 0.030), BLUSH)
    f.add(ellipse(0.715, 0.575, 0.062, 0.030), BLUSH)
    f.eye(0.355, 0.440, 0.088, 0.070, lid=(0.10, 0.12, 0.02), look=(0.04, 0.42), lashes=3)
    f.eye(0.645, 0.440, 0.088, 0.070, lid=(0.02, 0.12, 0.10), look=(-0.04, 0.42), lashes=3)
    f.brow(bez((0.265, 0.320), (0.300, 0.265), (0.390, 0.255), (0.440, 0.300)), 0.024, 0.034, 0.010)
    f.brow(bez((0.560, 0.300), (0.610, 0.255), (0.700, 0.265), (0.735, 0.320)), 0.010, 0.034, 0.024)
    upper = closed(
        bez((0.452, 0.668), (0.470, 0.625), (0.505, 0.615), (0.528, 0.640))
        + bez((0.528, 0.640), (0.552, 0.612), (0.592, 0.622), (0.610, 0.668))[1:],
        [(0.530, 0.676)])
    lower = closed(bez((0.452, 0.668), (0.470, 0.668), (0.590, 0.668), (0.610, 0.668)),
                   bez((0.610, 0.668), (0.600, 0.745), (0.465, 0.745), (0.452, 0.668)))
    lips = unary_union([upper, lower])
    f.add(lips, LIP)
    f.add(ellipse(0.545, 0.705, 0.022, 0.009, -8), (255, 210, 220, 200))
    f.add(stroke(qbez((0.458, 0.668), (0.530, 0.684), (0.604, 0.668)), THIN), INK)
    f.add(outline(lips, LINE * 0.9), INK)
    return f


def laugh():
    f = Face()
    f.add(taper([(0.285, 0.385), (0.395, 0.430), (0.285, 0.478)], 0.026, 0.044, 0.026), INK)
    f.add(taper([(0.715, 0.385), (0.605, 0.430), (0.715, 0.478)], 0.026, 0.044, 0.026), INK)
    for x, side in ((0.262, -1), (0.738, 1)):
        drop = unary_union([circle(x, 0.535, 0.020), Polygon([(x - 0.019, 0.530), (x + 0.019, 0.530), (x, 0.488)])])
        f.add(drop, TEAR)
        f.add(outline(drop, THIN * 0.8), INK)
    f.brow(bez((0.255, 0.330), (0.295, 0.270), (0.380, 0.262), (0.430, 0.300)), 0.034, 0.050, 0.018)
    f.brow(bez((0.570, 0.300), (0.620, 0.262), (0.705, 0.270), (0.745, 0.330)), 0.018, 0.050, 0.034)
    top = bez((0.310, 0.575), (0.420, 0.555), (0.580, 0.555), (0.690, 0.575))
    bot = bez((0.690, 0.575), (0.690, 0.835), (0.310, 0.835), (0.310, 0.575))
    mouth = closed(top, bot)
    f.add(mouth, MOUTH)
    teeth = mouth.difference(below(bez((0.30, 0.618), (0.42, 0.632), (0.58, 0.632), (0.70, 0.618))))
    f.add(teeth, TEETH)
    f.add(unary_union([stroke([(x, 0.55), (x, 0.635)], THIN * 0.9) for x in (0.400, 0.465, 0.535, 0.600)]).intersection(teeth), INK)
    f.add(stroke(bez((0.30, 0.618), (0.42, 0.632), (0.58, 0.632), (0.70, 0.618)), THIN * 1.1).intersection(mouth), INK)
    tongue = ellipse(0.500, 0.765, 0.120, 0.058).intersection(mouth)
    f.add(tongue, TONGUE)
    f.add(stroke(qbez((0.500, 0.722), (0.497, 0.738), (0.500, 0.752)), THIN).intersection(tongue.buffer(-0.006)), TONGUE_DARK)
    f.add(outline(mouth, LINE * 1.1), INK)
    return f


def meh():
    f = Face()
    f.eye(0.355, 0.440, 0.090, 0.082, lid=(-0.20, -0.20, -0.20), lower=(0.78, 0.70, 0.78), look=(0.04, 0.22),
          lid_w=1.6)
    f.eye(0.645, 0.440, 0.090, 0.082, lid=(-0.20, -0.20, -0.20), lower=(0.78, 0.70, 0.78), look=(-0.04, 0.22),
          lid_w=1.6)
    f.brow([(0.262, 0.352), (0.350, 0.346), (0.440, 0.350)], 0.046, 0.054, 0.040)
    f.brow(bez((0.560, 0.335), (0.600, 0.250), (0.690, 0.235), (0.745, 0.300)), 0.030, 0.058, 0.022)
    f.add(taper(bez((0.470, 0.678), (0.520, 0.672), (0.580, 0.670), (0.625, 0.686)), 0.024, 0.030, 0.020), INK)
    f.add(taper(qbez((0.640, 0.655), (0.652, 0.672), (0.646, 0.692)), 0.008, 0.016, 0.008), INK)
    return f


def derp():
    f = Face()
    f.eye(0.350, 0.430, 0.100, 0.104, pupil=0.24, look=(0.10, 0.04))
    f.eye(0.650, 0.440, 0.088, 0.090, pupil=0.26, look=(-0.10, 0.02))
    f.brow(bez((0.250, 0.290), (0.290, 0.235), (0.380, 0.225), (0.430, 0.262)), 0.030, 0.048, 0.018)
    f.brow(bez((0.575, 0.312), (0.620, 0.285), (0.700, 0.282), (0.745, 0.318)), 0.018, 0.048, 0.030)
    top = bez((0.360, 0.615), (0.450, 0.640), (0.550, 0.640), (0.640, 0.615))
    bot = bez((0.640, 0.615), (0.620, 0.760), (0.380, 0.760), (0.360, 0.615))
    mouth = closed(top, bot)
    f.add(mouth, MOUTH)
    f.add(ellipse(0.500, 0.740, 0.070, 0.035).intersection(mouth), TONGUE)
    teeth = []
    for x0, x1 in ((0.448, 0.497), (0.503, 0.552)):
        t = unary_union([Polygon([(x0, 0.600), (x1, 0.600), (x1, 0.690), (x0, 0.690)]),
                         ellipse((x0 + x1) / 2, 0.690, (x1 - x0) / 2, 0.016)])
        teeth.append(t)
    tt = unary_union(teeth).difference(above(bez((0.30, 0.618), (0.45, 0.642), (0.55, 0.642), (0.70, 0.618))))
    f.add(outline(mouth, LINE * 1.05), INK)
    f.add(tt, TEETH)
    for t in teeth:
        f.add(outline(t.difference(above(bez((0.30, 0.618), (0.45, 0.642), (0.55, 0.642), (0.70, 0.618)))), THIN * 1.2), INK)
    for x, y in ((0.255, 0.575), (0.285, 0.592), (0.268, 0.612), (0.745, 0.575), (0.715, 0.592), (0.732, 0.612)):
        f.add(circle(x, y, 0.0085), INK)
    return f


def wink():
    f = Face()
    f.add(taper(bez((0.275, 0.430), (0.310, 0.478), (0.395, 0.478), (0.430, 0.430)), 0.020, 0.040, 0.020), INK)
    f.add(taper([(0.272, 0.440), (0.250, 0.425)], 0.016, 0.014, 0.010), INK)
    f.eye(0.645, 0.425, 0.090, 0.086, look=(-0.06, 0.02))
    f.brow([(0.262, 0.372), (0.350, 0.362), (0.435, 0.378)], 0.036, 0.050, 0.032)
    f.brow(bez((0.560, 0.300), (0.600, 0.225), (0.690, 0.215), (0.745, 0.270)), 0.024, 0.056, 0.030)
    smile = bez((0.380, 0.640), (0.460, 0.700), (0.560, 0.700), (0.640, 0.630))
    left = bez((0.548, 0.676), (0.556, 0.740), (0.585, 0.790), (0.620, 0.776))
    right = bez((0.620, 0.776), (0.648, 0.760), (0.636, 0.700), (0.610, 0.660))
    tongue = closed(left, right)
    f.add(tongue, TONGUE)
    f.add(stroke(qbez((0.578, 0.690), (0.590, 0.725), (0.604, 0.752)), THIN * 0.9), TONGUE_DARK)
    f.add(outline(tongue, LINE * 0.9), INK)
    f.add(taper(smile, 0.022, 0.036, 0.026), INK)
    f.add(taper(qbez((0.360, 0.622), (0.368, 0.645), (0.385, 0.660)), 0.010, 0.018, 0.010), INK)
    return f



def spiral(cx, cy, r, turns=2.6, n=220):
    import math
    pts = []
    for i in range(n + 1):
        t = i / n
        a = t * turns * 2 * math.pi
        rr = r * (0.08 + 0.92 * t)
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return pts


def fight():
    """HARD: angry, both eyes straight at the player, a clenched toothy grin (no tongue)."""
    f = Face()
    f.eye(0.355, 0.445, 0.086, 0.074, lid=(-0.55, -0.05, 0.25), look=(0.0, 0.10))
    f.eye(0.645, 0.445, 0.086, 0.074, lid=(0.25, -0.05, -0.55), look=(0.0, 0.10))
    f.brow(bez((0.250, 0.318), (0.310, 0.322), (0.390, 0.352), (0.462, 0.392)), 0.040, 0.066, 0.034)
    f.brow(bez((0.750, 0.318), (0.690, 0.322), (0.610, 0.352), (0.538, 0.392)), 0.040, 0.066, 0.034)
    top = bez((0.300, 0.610), (0.420, 0.648), (0.580, 0.648), (0.700, 0.610))
    bot = bez((0.700, 0.610), (0.660, 0.770), (0.340, 0.770), (0.300, 0.610))
    mouth = closed(top, bot)
    f.add(mouth, TEETH)
    gaps = [stroke([(x, 0.60), (x, 0.79)], THIN * 0.9) for x in (0.370, 0.435, 0.500, 0.565, 0.630)]
    gaps.append(stroke(bez((0.300, 0.668), (0.420, 0.700), (0.580, 0.700), (0.700, 0.668)), THIN * 1.15))
    f.add(unary_union(gaps).intersection(mouth), INK)
    f.add(outline(mouth, LINE * 1.15), INK)
    return f


def hurt():
    """Hurt: eyes squeezed shut, brows up in the middle, an open OW mouth."""
    f = Face()
    f.add(taper([(0.280, 0.400), (0.400, 0.448), (0.290, 0.490)], 0.024, 0.046, 0.024), INK)
    f.add(taper([(0.720, 0.400), (0.600, 0.448), (0.710, 0.490)], 0.024, 0.046, 0.024), INK)
    f.brow(bez((0.260, 0.372), (0.300, 0.350), (0.380, 0.318), (0.440, 0.270)), 0.030, 0.052, 0.024)
    f.brow(bez((0.740, 0.372), (0.700, 0.350), (0.620, 0.318), (0.560, 0.270)), 0.030, 0.052, 0.024)
    mouth = ellipse(0.500, 0.680, 0.085, 0.100)
    f.add(mouth, MOUTH)
    f.add(ellipse(0.500, 0.742, 0.060, 0.034).intersection(mouth), TONGUE)
    f.add(outline(mouth, LINE * 1.1), INK)
    drop = unary_union([circle(0.770, 0.300, 0.022), Polygon([(0.749, 0.294), (0.791, 0.294), (0.770, 0.246)])])
    f.add(drop, TEAR)
    f.add(outline(drop, THIN * 0.8), INK)
    return f


def tired():
    """Tired: droopy half-shut eyes, panting open mouth with the tongue out, sweat."""
    f = Face()
    f.eye(0.355, 0.450, 0.086, 0.076, lid=(0.05, 0.05, 0.05), look=(0.0, 0.40), lid_w=1.5)
    f.eye(0.645, 0.450, 0.086, 0.076, lid=(0.05, 0.05, 0.05), look=(0.0, 0.40), lid_w=1.5)
    f.brow(bez((0.270, 0.372), (0.310, 0.352), (0.380, 0.348), (0.440, 0.360)), 0.022, 0.044, 0.030)
    f.brow(bez((0.730, 0.372), (0.690, 0.352), (0.620, 0.348), (0.560, 0.360)), 0.022, 0.044, 0.030)
    top = bez((0.390, 0.640), (0.450, 0.615), (0.550, 0.615), (0.610, 0.640))
    bot = bez((0.610, 0.640), (0.600, 0.735), (0.400, 0.735), (0.390, 0.640))
    mouth = closed(top, bot)
    f.add(mouth, MOUTH)
    left = bez((0.452, 0.690), (0.440, 0.760), (0.455, 0.815), (0.500, 0.825))
    right = bez((0.500, 0.825), (0.545, 0.815), (0.560, 0.760), (0.548, 0.690))
    tongue = closed(left, right)
    f.add(tongue, TONGUE)
    f.add(stroke(qbez((0.500, 0.712), (0.498, 0.760), (0.500, 0.800)), THIN), TONGUE_DARK)
    f.add(outline(tongue, LINE * 0.9), INK)
    f.add(outline(mouth, LINE * 1.05).difference(tongue), INK)
    for x, y, r in ((0.240, 0.330, 0.020), (0.215, 0.405, 0.015), (0.765, 0.340, 0.018)):
        drop = unary_union([circle(x, y, r), Polygon([(x - r * 0.95, y - r * 0.3), (x + r * 0.95, y - r * 0.3), (x, y - r * 2.3)])])
        f.add(drop, TEAR)
        f.add(outline(drop, THIN * 0.7), INK)
    return f


def crazy():
    """EXPERT: mad wide eyes (one bigger), tiny pupils straight ahead, a huge toothy grin, the tongue out to the side."""
    f = Face()
    f.eye(0.345, 0.420, 0.112, 0.112, pupil=0.20, look=(0.0, 0.0))
    f.eye(0.655, 0.435, 0.084, 0.084, pupil=0.24, look=(0.0, 0.0))
    f.brow(bez((0.215, 0.300), (0.260, 0.235), (0.350, 0.205), (0.430, 0.228)), 0.030, 0.058, 0.020)
    f.brow(bez((0.570, 0.355), (0.610, 0.330), (0.690, 0.318), (0.755, 0.345)), 0.020, 0.054, 0.036)
    top = bez((0.230, 0.580), (0.380, 0.655), (0.620, 0.655), (0.770, 0.580))
    bot = bez((0.770, 0.580), (0.700, 0.835), (0.300, 0.835), (0.230, 0.580))
    mouth = closed(top, bot)
    f.add(mouth, MOUTH)
    up_line = bez((0.22, 0.615), (0.40, 0.700), (0.60, 0.700), (0.78, 0.615))
    low_line = bez((0.24, 0.675), (0.40, 0.755), (0.60, 0.755), (0.76, 0.675))
    upper = mouth.difference(below(up_line))
    lower = mouth.difference(above(low_line))
    f.add(upper, TEETH)
    f.add(lower, TEETH)
    gaps = [stroke([(x, 0.56), (x + 0.006, 0.86)], THIN * 0.9) for x in (0.300, 0.360, 0.420, 0.480, 0.540, 0.600, 0.660, 0.715)]
    f.add(unary_union(gaps).intersection(unary_union([upper, lower])), INK)
    f.add(stroke(up_line, THIN).intersection(mouth), INK)
    f.add(stroke(low_line, THIN).intersection(mouth), INK)
    f.add(outline(mouth, LINE * 1.15), INK)
    left = bez((0.585, 0.745), (0.610, 0.830), (0.660, 0.880), (0.705, 0.862))
    right = bez((0.705, 0.862), (0.742, 0.842), (0.712, 0.770), (0.660, 0.735))
    tongue = closed(left, right)
    f.add(tongue, TONGUE)
    f.add(stroke(qbez((0.632, 0.770), (0.660, 0.815), (0.690, 0.840)), THIN * 0.9).intersection(tongue.buffer(-0.004)), TONGUE_DARK)
    f.add(outline(tongue, LINE * 0.9), INK)
    return f


def scared():
    """Scared: brows up and worried, wide eyes with small pupils straight ahead, a wobbly clenched mouth, sweat."""
    f = Face()
    f.eye(0.355, 0.440, 0.090, 0.098, pupil=0.26, look=(0.0, 0.0))
    f.eye(0.645, 0.440, 0.090, 0.098, pupil=0.26, look=(0.0, 0.0))
    f.brow(bez((0.262, 0.318), (0.300, 0.300), (0.370, 0.272), (0.430, 0.240)), 0.026, 0.050, 0.020)
    f.brow(bez((0.738, 0.318), (0.700, 0.300), (0.630, 0.272), (0.570, 0.240)), 0.026, 0.050, 0.020)
    box = Polygon([(0.385, 0.655), (0.615, 0.655), (0.615, 0.745), (0.385, 0.745)]).buffer(0.028, resolution=32)
    mouth = box
    f.add(mouth, TEETH)
    gaps = [stroke([(x, 0.60), (x, 0.80)], THIN * 0.9) for x in (0.405, 0.455, 0.500, 0.545, 0.595)]
    gaps.append(stroke([(0.33, 0.700), (0.67, 0.700)], THIN * 1.1))
    f.add(unary_union(gaps).intersection(mouth), INK)
    f.add(outline(mouth, LINE * 1.05), INK)
    for x, y, r in ((0.760, 0.300, 0.024), (0.230, 0.340, 0.017)):
        drop = unary_union([circle(x, y, r), Polygon([(x - r * 0.95, y - r * 0.3), (x + r * 0.95, y - r * 0.3), (x, y - r * 2.3)])])
        f.add(drop, TEAR)
        f.add(outline(drop, THIN * 0.7), INK)
    return f


def dizzy():
    """Dizzy: spiral eyes, a wobbly mouth with the tongue out."""
    f = Face()
    for cx, flip in ((0.355, 1), (0.645, -1)):
        e = ellipse(cx, 0.440, 0.090, 0.090)
        f.add(e, WHITE)
        pts = spiral(cx, 0.440, 0.074)
        if flip < 0:
            pts = [(2 * cx - x, y) for x, y in pts]
        f.add(stroke(pts, THIN * 1.25).intersection(e), INK)
        f.add(outline(e), INK)
    f.brow(bez((0.262, 0.320), (0.300, 0.290), (0.380, 0.282), (0.440, 0.300)), 0.024, 0.044, 0.018)
    f.brow(bez((0.560, 0.300), (0.620, 0.282), (0.700, 0.290), (0.738, 0.320)), 0.018, 0.044, 0.024)
    import math
    wave = [(0.370 + 0.26 * i / 80, 0.668 + 0.022 * math.sin(i / 80 * 4 * math.pi)) for i in range(81)]
    left = bez((0.528, 0.672), (0.522, 0.735), (0.540, 0.778), (0.572, 0.776))
    right = bez((0.572, 0.776), (0.604, 0.772), (0.606, 0.720), (0.590, 0.668))
    tongue = closed(left, right)
    f.add(tongue, TONGUE)
    f.add(outline(tongue, LINE * 0.85), INK)
    f.add(taper(wave, 0.022, 0.032, 0.022), INK)
    return f


MAN_FACES = [("fight", fight), ("hurt", hurt), ("tired", tired), ("crazy", crazy), ("scared", scared), ("dizzy", dizzy)]

FACES = [("smug", smug), ("nyah", nyah), ("grin", grin), ("duck", duck), ("laugh", laugh), ("meh", meh),
         ("derp", derp), ("wink", wink)]


def snow_disc(size):
    img = Image.new('RGBA', (size, size), (24, 28, 44, 255))
    disc = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(disc)
    for i in range(60):
        t = i / 59
        r = int(size * 0.47 * (1 - t))
        c = int(200 + 48 * t)
        d.ellipse([size / 2 - r - size * 0.04 * t, size / 2 - r - size * 0.05 * t,
                   size / 2 + r - size * 0.04 * t, size / 2 + r - size * 0.05 * t], fill=(c - 12, c - 6, min(255, c + 6), 255))
    return Image.alpha_composite(img, disc)


def main():
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))
    os.makedirs(out, exist_ok=True)
    cell = 420
    allf = [(n, m, '') for n, m in FACES] + [(n, m, 'man_') for n, m in MAN_FACES]
    rows = (len(allf) + 3) // 4
    sheet = Image.new('RGBA', (cell * 4, cell * rows + 30), (16, 18, 28, 255))
    dr = ImageDraw.Draw(sheet)
    for i, (name, make, pre) in enumerate(allf):
        img = make().render(1024)
        path = os.path.join(out, f"face_{i + 1:02d}_{pre}{name}.png")
        img.save(path)
        disc = snow_disc(cell)
        face = img.resize((int(cell * 0.86), int(cell * 0.86)), Image.LANCZOS)
        disc.alpha_composite(face, (int(cell * 0.07), int(cell * 0.07)))
        x, y = (i % 4) * cell, (i // 4) * cell
        sheet.alpha_composite(disc, (x, y))
        dr.text((x + 8, y + 6), f"{i + 1}. {pre}{name}", fill=(255, 230, 120, 255))
        print(path)
    sheet.convert('RGB').save(os.path.join(out, "faces_sheet.png"))


if __name__ == "__main__":
    main()

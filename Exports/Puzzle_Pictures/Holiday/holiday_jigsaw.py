# Two holiday pictures for the small jigsaw (user 2026-12-16: "help me create 2 new image for jigsaw puzzle, holiday
# theme, fun vibe. Let me see them first"). Same way as the Christmas prints (Exports/Xmas/tools/xmas_paintings.py):
# the game's snowball parts built with xmas_models.py's helpers, rendered with a transparent background;
# holiday_compose.py paints the backgrounds.
#   1 "Surprise!": a laughing snowman in a Santa hat bursts out of a present, arms up, the lid and its bow flying off,
#     candy canes, confetti and snow.
#   2 "Tangled": a cross-eyed snowman wrapped up in a string of Christmas lights, his Santa hat slipped over one eye,
#     tongue out, the plug dangling.
#   3 "Snowball Fight" and 4 "Sled Ride": wide pictures for the big jigsaw (Picture_Hang_8_Broken).
#   blender -b --factory-startup --python Exports/Puzzle_Pictures/Holiday/holiday_jigsaw.py [-- --shots 1,2,3,4]
# Writes Exports/Puzzle_Pictures/Holiday/subject_<n>.png + .json. Opens an empty scene; saves no .blend.
import json
import math
import os
import random
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

REPO = "C:/Github_Repository/429R"
TOOLS = REPO + "/Exports/Xmas/tools"
OUT = REPO + "/Exports/Puzzle_Pictures/Holiday"
ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SHOTS = [int(s) for s in (ARGS[ARGS.index("--shots") + 1] if "--shots" in ARGS else "1,2").split(",")]

_argv = sys.argv[:]
_src = open(TOOLS + "/xmas_paintings.py", encoding="utf-8").read()
_src = _src[: _src.rindex("\nmain()")]  # the helpers only
P = {"__name__": "xmas_paintings_helpers", "__file__": TOOLS + "/xmas_paintings.py"}
exec(compile(_src, "xmas_paintings.py", "exec"), P)
sys.argv = _argv
NS = P["NS"]
for k in ("Body", "new_bm", "add_body", "add_box", "add_tube", "add_torus", "add_pebble", "coal", "carrot",
          "merge_into", "surface_dir", "frame_at", "to_object", "collection", "cut_keep", "face_laugh", "cone_hat"):
    globals()[k] = NS[k]
for k in ("place", "centroid", "on_surface", "oval", "chunks", "ground_chunks", "render_subject", "to_image",
          "recolour", "EXTRA"):
    globals()[k] = P[k]
I3 = Matrix.Identity(3)
UP = Vector((0, 0, 1))


def rot(deg):
    return P["rot_xyz"](deg).to_3x3()


def twig_arm(bm, start, end, seed, fingers=3, r=0.016, flen=1.0):
    """A twig arm with a bend in the middle and small twig fingers at the end. Returns (start, bend, end)."""
    rnd = random.Random(seed)
    start, end = Vector(start), Vector(end)
    mid = (start + end) / 2 + Vector((rnd.uniform(-0.03, 0.03), rnd.uniform(-0.02, 0.02), rnd.uniform(0.0, 0.05)))
    add_tube(bm, [start, mid, end], [r, r * 0.85, r * 0.7], "BARK", sides=6)
    d = (end - start).normalized()
    side = d.cross(Vector((0, -1, 0))).normalized()
    for k in range(fingers):
        a = (k - (fingers - 1) / 2) * 0.7
        f = (d * math.cos(a) + side * math.sin(a)).normalized()
        add_tube(bm, [end, end + f * rnd.uniform(0.07, 0.1) * flen], [r * 0.6, r * 0.35], "BARK", sides=5)
    return start, mid, end


def candy_cane(bm, base, height, hook, turn, r=0.022, stripes=0.045):
    """A candy cane: a straight stick and a hook, red and white stripes; built standing, then turned and moved."""
    pts = []
    n = 14
    lean = height * 0.02  # a dead-upright stick flips add_tube's ring frame against the hook's: a pinch at the bend
    for i in range(n + 1):
        pts.append(Vector((lean * i / n, 0, height * i / n)))
    for i in range(1, 25):  # fine steps: a stripe joint on the hook bends under 8 degrees, so no cracks
        a = math.pi * i / 24
        pts.append(Vector((lean + hook - hook * math.cos(a), 0, height + hook * math.sin(a))))
    pts.append(pts[-1] + Vector((0, 0, -hook * 0.5)))
    tmp = new_bm()
    add_tube(tmp, pts, [r * 0.97] * len(pts), "WHITE", sides=24)  # a core under the stripes: no cracks at the bends
    # split into stripes by length
    acc, seg, cur = 0.0, 0, [pts[0]]
    for i in range(1, len(pts)):
        cur.append(pts[i])
        acc += (pts[i] - pts[i - 1]).length
        if acc >= stripes or i == len(pts) - 1:
            if len(cur) >= 2:
                add_tube(tmp, cur, [r] * len(cur), "RED" if seg % 2 == 0 else "WHITE", sides=24,
                         cap_start=seg == 0, cap_end=i == len(pts) - 1)
            seg += 1
            acc = 0.0
            cur = [pts[i]]
    place(tmp, turn, base)
    merge_into(bm, tmp)
    tmp.free()


def bow(bm, center, size=1.0, sw="GOLD"):
    """A ribbon bow on top of a box: two loops leaning out, two tails and a knot (built at the origin, moved)."""
    c = Vector(center)
    for side in (-1, 1):
        t = new_bm()
        add_torus(t, Vector((0, 0, 0)), 0.055 * size, 0.017 * size, sw, segs=14, sides=6, axis=Vector((0, 1, 0)))
        bmesh.ops.scale(t, vec=Vector((1.0, 1.0, 0.62)), verts=t.verts[:])
        place(t, (0, side * -28, 0), (side * 0.06 * size, 0, 0.035 * size))
        bmesh.ops.translate(t, vec=c, verts=t.verts[:])
        merge_into(bm, t)
        t.free()
        add_tube(bm, [c + Vector((side * 0.01, -0.01, 0.0)) * size, c + Vector((side * 0.06, -0.05, -0.02)) * size,
                      c + Vector((side * 0.09, -0.09, -0.03)) * size], [0.016 * size, 0.014 * size, 0.012 * size],
                 sw, sides=5)
    add_body(bm, Body(c + Vector((0, 0, 0.02 * size)), Vector((0.028, 0.026, 0.024)) * size, lump=0.05, seed=9),
             cuts=2, sw=sw)


def confetti(bm, centre, n, spread, seed, up=0.6):
    rnd = random.Random(seed)
    cols = ["RED", "GOLD", "GREEN", "BLUE", "WHITE", "BULB_RED", "BULB_GOLD"]
    for i in range(n):
        d = Vector((rnd.uniform(-1, 1), rnd.uniform(-0.6, 0.2), rnd.uniform(-0.1, 1) + up)).normalized()
        p = Vector(centre) + d * spread * rnd.uniform(0.35, 1.0)
        s = rnd.uniform(0.03, 0.05)
        add_box(bm, p, rot((rnd.uniform(0, 360), rnd.uniform(0, 360), rnd.uniform(0, 360))), (s, s * 0.6, 0.006),
                cols[i % len(cols)])


# ------------------------------------------------------------------------------------------------ 1 "Surprise!"
def build_1(coll):
    rnd = random.Random(101)
    bm = new_bm()
    half, h, top = 0.27, 0.34, 0.0
    # the present: red paper, a gold ribbon round it, dark inside
    add_box(bm, Vector((0, 0, top - h / 2)), I3, (2 * half, 2 * half, h), "RED")
    w, t = 0.075, 0.012
    add_box(bm, Vector((0, -half - t / 2 + 0.003, top - h / 2)), I3, (w, t, h + 0.002), "GOLD")
    add_box(bm, Vector((half + t / 2 - 0.003, 0, top - h / 2)), I3, (t, w, h + 0.002), "GOLD")
    add_box(bm, Vector((-half - t / 2 + 0.003, 0, top - h / 2)), I3, (t, w, h + 0.002), "GOLD")
    add_box(bm, Vector((0, 0, top + 0.001)), I3, (2 * half - 0.035, 2 * half - 0.035, 0.006), "MOUTH")
    for x in (-half + 0.012, half - 0.012):  # the rim's paper edges
        add_box(bm, Vector((x, 0, top + 0.004)), I3, (0.024, 2 * half, 0.012), "RED")
    for y in (-half + 0.012, half - 0.012):
        add_box(bm, Vector((0, y, top + 0.004)), I3, (2 * half, 0.024, 0.012), "RED")
    # the snowman head popping out, laughing, in a Santa hat leaning back
    body = Body(Vector((0, 0.01, 0.2)), Vector((0.25, 0.235, 0.225)), lump=0.03, seed=57)
    add_body(bm, body, cuts=6)
    face_laugh(bm, body, s=0.92, base=(0, 4), seed=31)
    tip, tdir = cone_hat(bm, body, "RED", "WHITE", tilt=10, side=-14, height=0.27, flop=0.17,
                         flop_dir=(0.9, 0.35, -0.1), droop=0.05, band_r=0.032, fluff=0.18, seed=3)
    add_body(bm, Body(tip + tdir * 0.03, Vector((0.045, 0.045, 0.045)), lump=0.1, seed=88), cuts=2, sw="WHITE")
    # arms up: "ta-da!"
    twig_arm(bm, (-0.2, -0.02, 0.09), (-0.5, -0.06, 0.42), seed=4)
    twig_arm(bm, (0.2, -0.02, 0.09), (0.5, -0.05, 0.47), seed=5)
    # the lid flying off up and to the left, its bow on top
    lid = new_bm()
    add_box(lid, Vector((0, 0, 0)), I3, (2 * half + 0.03, 2 * half + 0.03, 0.07), "RED")
    add_box(lid, Vector((0, 0, 0.0)), I3, (w, 2 * half + 0.034, 0.074), "GOLD")
    add_box(lid, Vector((0, 0, 0.0)), I3, (2 * half + 0.034, w, 0.074), "GOLD")
    bow(lid, (0, 0, 0.035), size=1.25)
    place(lid, (24, -26, 12), (-0.4, 0.12, 0.66))
    merge_into(bm, lid)
    lid.free()
    # candy canes flying out
    candy_cane(bm, (0.46, -0.02, 0.12), 0.26, 0.07, (0, 38, -10))
    candy_cane(bm, (0.2, -0.12, 0.66), 0.2, 0.06, (0, 55, 25))
    confetti(bm, (0, -0.05, 0.3), 46, 0.7, seed=7)
    chunks(bm, (0, -0.04, 0.12), 12, 0.48, 0.034, seed=17, up=0.6)
    # a few presents' snow on the floor round the box
    for i in range(9):
        a = math.radians(rnd.uniform(-170, -10))
        rr = rnd.uniform(0.36, 0.55)
        r = 0.03 * rnd.uniform(0.6, 1.2)
        add_body(bm, Body(Vector((math.cos(a) * rr * 1.2, math.sin(a) * rr, top - h + r * 0.5)),
                          Vector((r * 1.2, r, r * 0.7)), lump=0.3, seed=200 + i), cuts=1)
    marks = dict(pop=[(0, 0.05, 0.25)], base=[(0, 0, top - h), (-half, 0, top - h), (half, 0, top - h),
                                            (0, -half, top - h), (0, 0, body.zmax)])
    return [to_object(bm, "HJ_Surprise", coll, zrange=(-0.6, 0.9))], marks


# ------------------------------------------------------------------------------------------------ 2 "Tangled"
BULBS = ["BULB_RED", "BULB_GREEN", "BULB_BLUE", "BULB_GOLD"]
BULB_RGB = {"BULB_RED": (1.0, 0.25, 0.18), "BULB_GREEN": (0.25, 1.0, 0.4), "BULB_BLUE": (0.3, 0.55, 1.0),
            "BULB_GOLD": (1.0, 0.8, 0.25)}


def around(b, a, z, out=0.025):
    """A point at angle a (rad, 0 = the viewer's right, -pi/2 = the front) and height z on body b, out from it."""
    k = (z - b.c.z) / b.r.z
    k = max(-0.97, min(0.97, k))
    d = Vector((math.cos(a) * math.sqrt(1 - k * k), math.sin(a) * math.sqrt(1 - k * k), k)).normalized()
    p = b.shape(d)
    return p + b.normal(d) * out, b.normal(d)


def build_2(coll):
    rnd = random.Random(202)
    bm = new_bm()
    low = Body(Vector((0, 0, 0.0)), Vector((0.31, 0.29, 0.27)), lump=0.03, seed=61, flat=0.84)
    head = Body(Vector((0, -0.01, 0.42)), Vector((0.2, 0.19, 0.18)), lump=0.03, seed=62)
    add_body(bm, low, cuts=6)
    add_body(bm, head, cuts=6)
    # cross-eyed: white eyes, the coal pupils turned in to the carrot
    for side in (-1, 1):
        on_surface(bm, head, side * 17, 16, oval((0, 0, 0), (0.042, 0.048, 0.02), "WHITE", seed=side + 3), lift=0.004)
        on_surface(bm, head, side * 17 - side * 7.5, 15, oval((0, 0, 0), (0.017, 0.019, 0.012), "COAL"), lift=0.02)
        coal(bm, head, side * 19, 33, (0.07, 0.017, 0.025), twist=side * -22, rnd=rnd)  # worried brows
    carrot(bm, head, 0, 4, 0.12, 0.026, droop=0.02)
    on_surface(bm, head, 2, -22, oval((0, 0, 0), (0.05, 0.042, 0.02), "MOUTH"), lift=0.004)
    on_surface(bm, head, 8, -30, oval((0.0, -0.04, 0.01), (0.03, 0.045, 0.012), "TONGUE", seed=4), lift=0.012,
               rot=(-25, 0, 28))
    for k in range(3):  # coal buttons
        coal(bm, low, 0, 22 - k * 20, (0.04, 0.04, 0.035), twist=rnd.uniform(-30, 30), rnd=rnd)
    # the Santa hat slipped down over his right eye
    tip, tdir = cone_hat(bm, head, "RED", "WHITE", tilt=-6, side=-30, height=0.2, flop=0.16,
                         flop_dir=(-0.9, -0.3, -0.6), droop=0.09, band_r=0.026, fluff=0.18, seed=5, alpha=62)
    add_body(bm, Body(tip + tdir * 0.025, Vector((0.036, 0.036, 0.036)), lump=0.1, seed=89), cuts=2, sw="WHITE")
    # arms: one flailing up, one caught in the wire
    _, arm_bend, _ = twig_arm(bm, (-0.27, -0.02, 0.1), (-0.52, -0.08, 0.36), seed=6)
    cardinal(bm, arm_bend + Vector((0.0, 0.0, 0.011)), yaw=-28, s=1.3)  # a cardinal on his raised arm, watching him
    twig_arm(bm, (0.27, -0.02, 0.08), (0.52, -0.1, -0.04), seed=7)
    # the string of lights: round and round both balls, a loop round the raised arm, then to the floor and the plug
    wire = []
    turns = [(low, -0.17, 0.2, 2.2, 0.03), (head, 0.3, 0.52, 1.6, 0.03)]
    a = -0.4
    for b, z0, z1, n_turns, out in turns:
        steps = int(36 * n_turns)
        for i in range(steps + 1):
            s = i / steps
            a += 2 * math.pi * n_turns / steps
            z = z0 + (z1 - z0) * s + 0.025 * math.sin(s * 23 + b.c.z * 9)
            p, _ = around(b, a, z, out)
            wire.append(p)
    # down from the head, round the right arm, to the floor
    arm_a, arm_b = Vector((0.27, -0.02, 0.08)), Vector((0.52, -0.1, -0.04))
    for i in range(1, 7):
        s = i / 6
        c = arm_a + (arm_b - arm_a) * (0.3 + 0.55 * s)
        ang = s * 2 * math.pi * 2
        wire.append(c + Vector((0, math.cos(ang) * 0.035, math.sin(ang) * 0.035)))
    floor = low.zmin
    for i in range(1, 9):
        s = i / 8
        wire.append(Vector((0.55 + 0.12 * math.sin(s * 3), -0.18 - 0.16 * s, floor + 0.12 * (1 - s) ** 2 + 0.012)))
    add_tube(bm, wire, [0.0065] * len(wire), "PINE_DARK", sides=5)
    plug_at = wire[-1] + Vector((0.035, -0.02, 0.0))
    add_box(bm, plug_at, rot((0, 0, -30)), (0.06, 0.04, 0.03), "GREEN")
    for dx in (-0.01, 0.01):
        add_box(bm, plug_at + Vector((0.035, -0.02, 0.0)) + Vector((dx, dx * 0.5, 0)), rot((0, 0, -30)),
                (0.03, 0.005, 0.012), "SILVER")
    # bulbs along it, pointing out
    glows = []
    acc, nb = 0.0, 0
    for i in range(1, len(wire)):
        acc += (wire[i] - wire[i - 1]).length
        if acc < 0.085:
            continue
        acc = 0.0
        p = wire[i]
        b = head if p.z > 0.27 else low
        n = (p - b.c).normalized()
        if p.z < floor + 0.15 and p.x > 0.4:
            n = Vector((rnd.uniform(-0.4, 0.4), -0.5, 1)).normalized()
        sw = BULBS[nb % 4]
        nb += 1
        R = frame_at(p, n, rnd.uniform(-40, 40))
        add_box(bm, p + n * 0.008, R, (0.018, 0.018, 0.016), "PINE_DARK")
        bulb = new_bm()  # an egg along n
        add_body(bulb, Body(Vector((0, 0, 0)), Vector((0.016, 0.016, 0.026)), lump=0.0, seed=nb), cuts=2, sw=sw)
        bmesh.ops.transform(bulb, matrix=Matrix.Translation(p + n * 0.032) @ R.to_4x4(), verts=bulb.verts[:])
        merge_into(bm, bulb)
        bulb.free()
        if n.y < 0.15:  # faces the camera (the front is -Y): a glow in the painting
            glows.append((tuple(p + n * 0.032), 0.05, BULB_RGB[sw]))
    # presents at his feet; the snow lumps are their own light object (low down, the palette would make them grey)
    present(bm, (-0.5, -0.16, floor + 0.068), 0.17, (0, 0, 28), "RED", "GOLD")
    present(bm, (-0.33, -0.37, floor + 0.048), 0.12, (0, 0, -12), "GREEN", "RED")
    snow = new_bm()
    ground_puffs(snow, low, 7, seed=24)
    marks = dict(glows=glows, shadows=[((-0.5, -0.16, floor), 0.13), ((-0.33, -0.37, floor), 0.095)], base=[(0, 0, floor), (-low.r.x, 0, floor), (low.r.x, 0, floor), (0, -low.r.y, floor),
                                    (0, 0, head.zmax + 0.12)])
    return [to_object(bm, "HJ_Tangled", coll, zrange=(-0.4, 0.9)),
            to_object(snow, "HJ_Tangled_Snow", coll, zrange=(-1.4, -0.1))], marks


# ------------------------------------------------------------------------------------------------ the big jigsaw (wide)
# Picture_Hang_8_Broken: 2.75 x 1.55 m, 28 pieces. user 2026-12-16: "do the big jigsaw image".
WIDE = (2048, 1154)


def eyes(bm, head, s=1.0, yaw0=0.0, pitch0=0.0, look=(0.0, 0.0), cross=0.0, big=1.0):
    """Big white eyes with coal pupils; look moves both pupils (deg), cross turns them in."""
    for side in (-1, 1):
        on_surface(bm, head, yaw0 + side * 17, pitch0 + 16,
                   oval((0, 0, 0), (0.042 * s * big, 0.05 * s * big, 0.02 * s), "WHITE", seed=side + 3), lift=0.004)
        on_surface(bm, head, yaw0 + side * 17 + look[0] - side * cross, pitch0 + 15 + look[1],
                   oval((0, 0, 0), (0.017 * s, 0.019 * s, 0.012 * s), "COAL"), lift=0.02 * s)


def x_eyes(bm, head, s, yaw0, pitch0, rnd):
    for side in (-1, 1):
        for tw in (42, -42):
            coal(bm, head, side * 17, 17, (0.08 * s, 0.018 * s, 0.024 * s), twist=tw, rnd=rnd, base=(yaw0, pitch0))


def mouth_o(bm, head, s, yaw0, pitch0, w=0.04, h=0.05):
    on_surface(bm, head, yaw0, pitch0 - 24, oval((0, 0, 0), (w * s, h * s, 0.02 * s), "MOUTH"), lift=0.004)


def santa_hat(bm, head, tilt, side, flop_dir, seed, cone="RED", band="WHITE", k=1.0, alpha=58.0):
    r = head.r.x
    tip, tdir = cone_hat(bm, head, cone, band, tilt=tilt, side=side, height=1.15 * r * k, flop=0.75 * r * k,
                         flop_dir=flop_dir, droop=0.25 * r * k, band_r=0.14 * r, fluff=0.18, seed=seed, alpha=alpha)
    add_body(bm, Body(tip + tdir * 0.13 * r, Vector((0.2 * r,) * 3), lump=0.1, seed=seed + 80), cuts=2, sw="WHITE")


def flying_hat(bm, centre, r, tilt, side, flop_dir, seed, cone="RED", band="WHITE"):
    """A hat on its own in the air (built on a head that isn't drawn)."""
    santa_hat(bm, Body(Vector(centre), Vector((r, r * 0.95, r * 0.9)), lump=0.0, seed=seed), tilt, side, flop_dir,
              seed, cone, band)


def snowman(bm, at, low_r, head_r, seed, head_off=(0.0, 0.0), squat=0.92):
    """A two-ball snowman standing (or sitting) on z = at[2]; returns (low, head)."""
    x, y, z = at
    low = Body(Vector((x, y, 0)), Vector((low_r * 1.05, low_r, low_r * squat)), lump=0.03, seed=seed, flat=0.84)
    low.c.z = z - (low.zmin - low.c.z)
    head = Body(Vector((x + head_off[0], y + head_off[1], low.zmax + head_r * 0.7)),
                Vector((head_r, head_r * 0.95, head_r * 0.92)), lump=0.03, seed=seed + 1)
    add_body(bm, low, cuts=6)
    add_body(bm, head, cuts=6)
    return low, head


def present(bm, centre, size, turn, paper, ribbon):
    tmp = new_bm()
    add_box(tmp, Vector((0, 0, 0)), I3, (size, size, size * 0.8), paper)
    w = size * 0.16
    add_box(tmp, Vector((0, 0, 0)), I3, (w, size + 0.006, size * 0.8 + 0.006), ribbon)
    add_box(tmp, Vector((0, 0, 0)), I3, (size + 0.006, w, size * 0.8 + 0.006), ribbon)
    bow(tmp, (0, 0, size * 0.4), size=size * 3.2, sw=ribbon)
    place(tmp, turn, centre)
    merge_into(bm, tmp)
    tmp.free()


def floor_clumps(bm, x0, x1, n, seed, y=(-0.45, -0.05), z=0.0):
    rnd = random.Random(seed)
    for i in range(n):
        r = 0.035 * rnd.uniform(0.5, 1.2)
        add_body(bm, Body(Vector((rnd.uniform(x0, x1), rnd.uniform(*y), z + r * 0.5)), Vector((r * 1.3, r, r * 0.7)),
                          lump=0.22, seed=seed * 13 + i), cuts=2)


def puffs(bm, centre, n, spread, size, seed, up=0.4, back=0.3, side=1.0):
    """Like chunks(), but round snow puffs (one more subdivision, less lumpy): powder, not ice."""
    rnd = random.Random(seed)
    for i in range(n):
        d = Vector((rnd.uniform(-1, 1) * side, rnd.uniform(-0.7, back), rnd.uniform(-0.35, 1) + up)).normalized()
        t = 0.35 + 0.65 * rnd.random()
        r = size * (1.25 - 0.7 * t) * rnd.uniform(0.7, 1.15)
        c = Vector(centre) + d * spread * t
        add_body(bm, Body(c, Vector((r, r * rnd.uniform(0.75, 1.0), r * rnd.uniform(0.7, 0.95))), lump=0.2,
                          seed=seed * 31 + i), cuts=2)


def ground_puffs(bm, body, n, seed, ring=(0.30, 0.52), size=0.04):
    """Like ground_chunks(), round: snow kicked up round a body's foot."""
    rnd = random.Random(seed)
    for i in range(n):
        a = math.radians(rnd.uniform(-170, -10))
        rr = rnd.uniform(*ring)
        r = size * rnd.uniform(0.5, 1.2)
        c = Vector((math.cos(a) * rr * 1.25, math.sin(a) * rr, body.zmin + r * 0.45))
        add_body(bm, Body(c, Vector((r * 1.25, r, r * 0.65)), lump=0.2, seed=seed * 17 + i), cuts=2)


def cardinal(bm, at, yaw=-25.0, s=1.0):
    """A little red cardinal perched at At (its feet), facing +X turned by yaw (deg): crest, black mask, orange beak."""
    t = new_bm()
    add_body(t, Body(Vector((0, 0, 0.04)), Vector((0.042, 0.03, 0.033)), lump=0.0, seed=3), cuts=3, sw="RED")
    add_body(t, Body(Vector((0.036, 0, 0.074)), Vector((0.027, 0.025, 0.027)), lump=0.0, seed=4), cuts=3, sw="RED")
    add_tube(t, [Vector((0.03, 0, 0.094)), Vector((0.02, 0, 0.108)), Vector((0.006, 0, 0.122))], [0.014, 0.009, 0.002],
             "RED", sides=6)
    add_body(t, Body(Vector((0.054, 0, 0.069)), Vector((0.012, 0.021, 0.016)), lump=0.0, seed=5), cuts=2, sw="COAL")
    add_tube(t, [Vector((0.058, 0, 0.07)), Vector((0.084, 0, 0.066))], [0.0095, 0.0015], "CARROT", sides=6)
    for sy in (-1, 1):
        add_body(t, Body(Vector((0.047, sy * 0.021, 0.081)), Vector((0.0068,) * 3), lump=0.0, seed=6), cuts=2, sw="WHITE")
        add_body(t, Body(Vector((0.05, sy * 0.0255, 0.081)), Vector((0.0042,) * 3), lump=0.0, seed=7), cuts=2, sw="COAL")
        w = new_bm()
        add_body(w, Body(Vector((0, 0, 0)), Vector((0.036, 0.008, 0.02)), lump=0.0, seed=8), cuts=2, sw="BERRY")
        place(w, (0, -12, 0), (-0.006, sy * 0.027, 0.045))
        merge_into(t, w)
        w.free()
        add_tube(t, [Vector((0.004, sy * 0.011, 0.012)), Vector((0.008, sy * 0.011, -0.002))], [0.0032, 0.0028], "CONE",
                 sides=4)
    add_box(t, Vector((-0.064, 0, 0.034)), rot((0, -28, 0)), (0.056, 0.03, 0.009), "RED")  # the tail, tipped down
    place(t, (0, 0, yaw), at, scale=s)
    merge_into(bm, t)
    t.free()


def small_pine(bm, snow, base, h, r):
    """A small snowy pine: three green tiers, snow on the top half of each, a short trunk."""
    b = Vector(base)
    add_tube(bm, [b + Vector((0, 0, -0.02)), b + Vector((0, 0, h * 0.22))], [r * 0.13, r * 0.11], "BARK", sides=6)
    for z0, z1, k in ((0.14, 0.58, 1.0), (0.4, 0.8, 0.76), (0.62, 1.0, 0.52)):
        R = r * k
        add_tube(bm, [b + Vector((0, 0, h * z0)), b + Vector((0, 0, h * z1))], [R, R * 0.06], "PINE", sides=20)
        zs = z0 + (z1 - z0) * 0.5  # snow on the top half, standing a little proud of the needles
        add_tube(snow, [b + Vector((0, 0, h * zs - 0.004)), b + Vector((0, 0, h * z1 + 0.008))], [R * 0.62, R * 0.1],
                 "SNOW", sides=20)
        rnd = random.Random(int(z0 * 100))
        for k in range(7):  # flat, uneven clumps on its lower edge
            a = 2 * math.pi * k / 7 + rnd.uniform(-0.3, 0.3)
            rr = R * rnd.uniform(0.52, 0.6)
            add_body(snow, Body(b + Vector((math.cos(a) * rr, math.sin(a) * rr, h * zs + rnd.uniform(-0.012, 0.002))),
                              Vector((R * 0.3, R * 0.3, R * 0.07)), lump=0.3, seed=k + int(z0 * 50)), cuts=2, sw="SNOW")


def buried_present(bm, snow, at, size, turn, paper, ribbon, seed=1):
    """A present lost on an earlier ride: half in the snow (cut at the ground, the cut filled with snow), snow heaped
    round it (into snow)."""
    t = new_bm()
    present(t, (0, 0, 0), size, turn, paper, ribbon)
    bmesh.ops.translate(t, vec=Vector(at), verts=t.verts[:])
    cut_keep(t, Vector((0, 0, 0)), Vector((0, 0, -1)), cap_sw="SNOW")
    merge_into(bm, t)
    t.free()
    rnd = random.Random(seed)
    for k in range(13):
        a = 2 * math.pi * k / 13 + rnd.uniform(-0.15, 0.15)
        rr = size * rnd.uniform(0.5, 0.66)
        r = size * rnd.uniform(0.19, 0.27)
        add_body(snow, Body(Vector((at[0] + math.cos(a) * rr, at[1] + math.sin(a) * rr * 0.85, r * 0.2)),
                            Vector((r * 1.5, r * 1.2, r * 0.5)), lump=0.2, seed=seed * 11 + k), cuts=2)


def pennant(bm, top, length, height, sw, thick=0.006):
    """A little triangular flag (no writing) hanging from Top, pointing +X."""
    t = bmesh.new()
    T = Vector(top)
    pts = [T, T + Vector((0, 0, -height)), T + Vector((length, 0, -height * 0.5 - 0.01))]
    front = [t.verts.new(p + Vector((0, -thick / 2, 0))) for p in pts]
    back = [t.verts.new(p + Vector((0, thick / 2, 0))) for p in pts]
    t.faces.new(front)
    t.faces.new(back[::-1])
    for i in range(3):
        j = (i + 1) % 3
        t.faces.new((front[i], back[i], back[j], front[j]))
    t.normal_update()
    bmesh.ops.recalc_face_normals(t, faces=t.faces[:])
    merge_into(bm, t, sw, smooth=False)
    t.free()


def scarf(bm, low, head, sw):
    """A scarf where the head meets the body, its end hanging down the front."""
    c = Vector((head.c.x, head.c.y, low.zmax - 0.005))
    add_torus(bm, c, head.r.x * 0.78, head.r.x * 0.2, sw, segs=14, sides=6)
    add_box(bm, c + Vector((head.r.x * 0.45, -head.r.y * 0.72, -head.r.x * 0.45)), rot((8, 0, 12)),
            (head.r.x * 0.4, head.r.x * 0.15, head.r.x * 0.9), sw)


def build_3(coll):
    """Snowball Fight: a fort on the left (a laughing thrower, an elf peeking over the wall), snowballs flying right,
    a snowman on the right hit in the face (X eyes, hat and carrot flying off)."""
    rnd = random.Random(303)
    bm = new_bm()
    # the fort: two rows of packed snow blocks
    for row, (n, z, x0) in enumerate(((6, 0.07, -1.22), (5, 0.205, -1.15))):
        for i in range(n):
            c = Vector((x0 + i * 0.145 + rnd.uniform(-0.01, 0.01), -0.12 + rnd.uniform(-0.012, 0.012), z))
            add_body(bm, Body(c, Vector((0.078, 0.07, 0.07)), lump=0.07, seed=400 + row * 10 + i, flat=0.78,
                              flat_top=0.78), cuts=2)
    # the thrower behind it, laughing, the snowball raised behind him
    low, head = snowman(bm, (-0.86, 0.14, 0.0), 0.26, 0.19, seed=71, head_off=(0.02, 0))
    face_laugh(bm, head, s=0.7, base=(30, 2), seed=31)
    santa_hat(bm, head, tilt=10, side=-14, flop_dir=(-0.9, 0.3, -0.2), seed=11)
    twig_arm(bm, (-1.06, 0.14, 0.38), (-1.27, 0.2, 0.8), seed=8)
    add_body(bm, Body(Vector((-1.3, 0.19, 0.87)), Vector((0.068, 0.066, 0.064)), lump=0.06, seed=12), cuts=3)
    twig_arm(bm, (-0.66, 0.06, 0.4), (-0.6, -0.14, 0.31), seed=9)
    # a pile of snowballs, a little snowman in an elf's hat peeking over it
    kid_low, kid = snowman(bm, (-0.3, -0.06, 0.0), 0.145, 0.11, seed=73)
    eyes(bm, kid, s=0.55, yaw0=14, pitch0=4, look=(9, 0))
    santa_hat(bm, kid, tilt=4, side=18, flop_dir=(0.9, 0.2, -0.3), seed=13, cone="GREEN", band="RED", k=1.3)
    for row, n in enumerate((4, 3, 2)):
        for i in range(n):
            x = -0.3 + (i - (n - 1) / 2) * 0.108
            add_body(bm, Body(Vector((x, -0.3 + row * 0.02, 0.05 + row * 0.088)), Vector((0.056, 0.054, 0.052)),
                              lump=0.06, seed=100 + row * 10 + i), cuts=3)
    # snowballs on their way
    streaks = []
    for x, z in ((-0.08, 0.8), (0.33, 0.74)):
        c = Vector((x, -0.08, z))
        add_body(bm, Body(c, Vector((0.062, 0.06, 0.058)), lump=0.06, seed=int(x * 100)), cuts=3)
        streaks.append((tuple(c), 0.062, (1.0, 0.0, -0.12)))
    # the one who got hit: leaning back, X eyes, mouth open, a splat on his face
    low2, head2 = snowman(bm, (0.9, 0.06, 0.0), 0.28, 0.19, seed=81, head_off=(0.05, 0.0))
    x_eyes(bm, head2, 0.7, -24, 2, rnd)
    mouth_o(bm, head2, 0.7, -24, 4, w=0.045, h=0.055)
    on_surface(bm, head2, -66, -6, oval((0, 0, 0), (0.08, 0.07, 0.03), "SNOW", lump=0.3, seed=5), lift=0.012)
    hit = head2.shape(surface_dir(-68, -4))
    chunks(bm, tuple(hit + Vector((-0.04, -0.04, 0.0))), 16, 0.36, 0.032, seed=19, up=0.35, back=0.1, side=1.0)
    carrot_at = Vector((1.2, -0.1, 0.84))
    add_tube(bm, [carrot_at, carrot_at + Vector((0.06, 0, 0.05)), carrot_at + Vector((0.13, 0, 0.1))],
             [0.024, 0.016, 0.004], "CARROT", sides=6)
    flying_hat(bm, (1.08, 0.08, 1.0), 0.16, tilt=-32, side=40, flop_dir=(0.8, 0.2, -0.5), seed=15)
    twig_arm(bm, (0.67, 0.04, 0.4), (0.46, -0.04, 0.72), seed=10)
    twig_arm(bm, (1.14, 0.04, 0.4), (1.42, -0.02, 0.6), seed=14)
    floor_clumps(bm, -1.35, 1.45, 16, seed=31)
    candy_cane(bm, (0.2, -0.3, 0.0), 0.3, 0.07, (0, 12, 160))  # stuck in the snow
    marks = dict(floor=[(-1.6, 0, 0), (1.6, 0, 0)],
                 shadows=[((-0.86, 0.14, 0), 0.3), ((0.9, 0.06, 0), 0.33), ((-0.3, -0.25, 0), 0.24),
                          ((-0.86, -0.12, 0), 0.75)],
                 streaks=streaks, top=[(0, 0, 1.35)])
    return [to_object(bm, "HJ_Snowball_Fight", coll, zrange=(-0.2, 1.4))], marks


SLOPE = 12.0  # deg: the sled scene goes downhill to the right


def build_4(coll):
    """Sled Ride: three snowmen on a red sled racing downhill (scared, laughing, losing his hat), presents tumbling
    off the back, snow spraying at the front."""
    bm = new_bm()
    # the sled: red runners curling up at the front, wooden slats
    for y in (-0.2, 0.2):
        pts = [Vector((x, y, 0.02)) for x in (-0.8, -0.4, 0.0, 0.35, 0.62)]
        for k in range(1, 9):
            a = math.radians(200 * k / 8)
            pts.append(Vector((0.62 + 0.1 * math.sin(a), y, 0.12 - 0.1 * math.cos(a))))
        add_tube(bm, pts, [0.018] * len(pts), "RED", sides=6)
        for x in (-0.62, -0.22, 0.18, 0.5):
            add_box(bm, Vector((x, y, 0.065)), I3, (0.03, 0.03, 0.08), "RED")
    for k in range(7):
        x = -0.72 + k * 0.205
        add_box(bm, Vector((x, 0, 0.115)), rot((0, 0, 1.5 * (k % 2 - 0.5))), (0.17, 0.52, 0.026), "WOOD")
    seat = 0.128
    # front: scared stiff, holding the rope
    l1, h1 = snowman(bm, (0.33, 0.0, seat), 0.19, 0.15, seed=91, head_off=(-0.01, 0), squat=0.85)
    eyes(bm, h1, s=0.58, yaw0=28, pitch0=4, look=(6, 3), big=1.2)
    mouth_o(bm, h1, 0.58, 28, 2, w=0.05, h=0.065)
    carrot(bm, h1, 0, 4, 0.1, 0.02, droop=0.006, base=(28, 4))
    santa_hat(bm, h1, tilt=38, side=-10, flop_dir=(-1, 0.2, -0.1), seed=17, k=1.1)
    for y in (-0.08, 0.08):
        twig_arm(bm, (0.46, y, 0.36), (0.66, y * 0.6 - 0.05, 0.3), seed=20 + int(y * 100))
    hand = Vector((0.68, -0.06, 0.3))
    add_tube(bm, [Vector((0.72, -0.2, 0.2)), (Vector((0.72, -0.2, 0.2)) + hand) / 2 + Vector((0, -0.02, -0.04)), hand,
                  (hand + Vector((0.72, 0.2, 0.2))) / 2 + Vector((0, 0, -0.04)), Vector((0.72, 0.2, 0.2))],
             [0.009] * 5, "CREAM", sides=5)
    # middle: laughing, arms up
    l2, h2 = snowman(bm, (-0.08, 0.0, seat), 0.2, 0.16, seed=93, squat=0.85)
    face_laugh(bm, h2, s=0.6, base=(22, 4), seed=33)
    santa_hat(bm, h2, tilt=26, side=8, flop_dir=(-1, 0.3, 0.1), seed=19, cone="GREEN", band="RED", k=1.2)
    twig_arm(bm, (-0.25, 0.0, 0.4), (-0.42, -0.06, 0.82), seed=24)
    twig_arm(bm, (0.09, 0.0, 0.4), (0.24, -0.06, 0.84), seed=25)
    # back: happy, his hat flying off behind, one arm reaching for it
    l3, h3 = snowman(bm, (-0.5, 0.02, seat), 0.21, 0.16, seed=95, squat=0.85)
    for side in (-1, 1):  # eyes shut tight (^ ^) as he laughs
        for dy in (-9.0, -4.5, 0.0, 4.5, 9.0):
            coal(bm, h3, side * 18 + dy, 17 + 6 * (1 - (dy / 9.0) ** 2), (0.025, 0.023, 0.025), base=(16, 2))
    carrot(bm, h3, 0, 4, 0.1, 0.02, droop=0.006, base=(16, 4))
    mouth_o(bm, h3, 0.58, 16, 4, w=0.055, h=0.035)
    flying_hat(bm, (-0.94, 0.06, 0.66), 0.15, tilt=-25, side=-35, flop_dir=(-0.8, 0.2, -0.4), seed=21)
    twig_arm(bm, (-0.68, 0.02, 0.42), (-0.8, -0.03, 0.58), seed=26)
    twig_arm(bm, (-0.33, 0.02, 0.38), (-0.2, -0.08, 0.3), seed=27)
    # presents tumbling off the back, snow spraying at the front
    present(bm, (-1.2, 0.05, 0.4), 0.2, (20, 35, 15), "RED", "GOLD")
    present(bm, (-1.45, 0.0, 0.14), 0.16, (-15, -20, 30), "GREEN", "RED")
    present(bm, (-0.98, -0.05, 0.14), 0.12, (10, 60, -20), "BLUE", "WHITE")
    snow = new_bm()  # the snow lumps: their own light object (spray all thrown forward, lumps in front of the sled)
    puffs(snow, (0.8, -0.12, 0.06), 22, 0.42, 0.03, seed=41, up=0.45, back=-0.05, side=1.0)
    floor_clumps(snow, -1.5, 1.3, 8, seed=43, y=(-0.6, -0.3), z=-0.005)
    # the bottom-left (user 2026-12-16: "add some detail to the snow at the bottom left"): a snowy pine, a little
    # snowman cheering them on with a flag, a present lost on an earlier ride, a candy cane in the snow
    small_pine(bm, snow, (-0.85, -1.7, 0.0), 0.34, 0.13)
    kid_low, kid = snowman(bm, (-0.75, -1.35, 0.0), 0.085, 0.066, seed=97)
    eyes(bm, kid, s=0.33, yaw0=30, pitch0=4, look=(8, 4))
    mouth_o(bm, kid, 0.33, 30, 2, w=0.05, h=0.055)
    carrot(bm, kid, 0, 4, 0.05, 0.011, droop=0.003, base=(30, 4))
    scarf(bm, kid_low, kid, "RED")
    santa_hat(bm, kid, tilt=8, side=-6, flop_dir=(-0.9, 0.2, -0.3), seed=23, cone="BLUE", band="WHITE", k=1.2)
    sh_y, sh_z = kid_low.c.y, kid_low.c.z + kid_low.r.z * 0.4
    twig_arm(bm, (kid_low.c.x - kid_low.r.x * 0.8, sh_y, sh_z), (kid_low.c.x - kid_low.r.x * 0.8 - 0.08, sh_y - 0.02, sh_z + 0.13),
             seed=28, r=0.009, flen=0.55)
    twig_arm(bm, (kid_low.c.x + kid_low.r.x * 0.8, sh_y, sh_z), (kid_low.c.x + kid_low.r.x * 0.8 + 0.07, sh_y - 0.02, sh_z + 0.14),
             seed=29, r=0.009, flen=0.55)
    buried_present(bm, snow, (-0.35, -1.6, 0.03), 0.16, (14, -20, 32), "GOLD", "RED", seed=3)
    candy_cane(bm, (-0.08, -1.52, 0.0), 0.17, 0.05, (0, 10, 160))
    for k, (dx, dy, r) in enumerate(((-0.03, -0.012, 0.022), (0.028, -0.02, 0.018), (0.004, 0.025, 0.02), (-0.006, -0.03, 0.016))):
        add_body(snow, Body(Vector((-0.08 + dx, -1.52 + dy, r * 0.2)), Vector((r * 1.4, r * 1.2, r * 0.6)), lump=0.2,
                            seed=70 + k), cuts=2)
    place(bm, (0, SLOPE, 0))
    place(snow, (0, SLOPE, 0))
    R = rot((0, SLOPE, 0))
    pr = lambda p: tuple(R @ Vector(p))
    vel = tuple(R @ Vector((1, 0, 0)))
    marks = dict(floor=[pr((-1.8, 0, 0)), pr((1.8, 0, 0))],
                 shadows=[(pr((-0.08, 0, 0)), 0.85), (pr((-0.75, -1.35, 0)), 0.11), (pr((-0.85, -1.7, 0)), 0.15),
                          (pr((-0.35, -1.6, 0)), 0.14), (pr((-0.08, -1.52, 0)), 0.05)],
                 runners=[(pr((-0.8, -0.2, 0)), pr((0.6, -0.2, 0))), (pr((-0.8, 0.2, 0)), pr((0.6, 0.2, 0)))],
                 front=[pr((0.74, -0.15, 0.05))],
                 speed=[(pr((-0.72, 0.0, 0.55)), vel), (pr((-0.8, 0.0, 0.3)), vel), (pr((-0.3, 0.0, 0.92)), vel),
                        (pr((-1.36, 0.05, 0.36)), vel), (pr((-1.1, 0.06, 0.62)), vel), (pr((-0.62, 0.0, 0.1)), vel)],
                 top=[pr((0, 0, 1.2))])
    return [to_object(bm, "HJ_Sled_Ride", coll, zrange=(-0.5, 1.4)),
            to_object(snow, "HJ_Sled_Ride_Snow", coll, zrange=(-1.5, 0.2))], marks


def render_wide(objs, path, target, yaw, pitch, dist, size=WIDE, lens=50):
    cam = render_subject(objs, path, target, yaw=yaw, pitch=pitch, dist=dist, lens=lens, res=size[1])  # sets things up
    scene = bpy.context.scene
    scene.render.resolution_x, scene.render.resolution_y = size
    bpy.ops.render.render(write_still=True)
    return cam


def to_wide(scene, cam, co, size=WIDE):
    from bpy_extras.object_utils import world_to_camera_view
    v = world_to_camera_view(scene, cam, Vector(co))
    return [round(v.x * size[0], 1), round((1 - v.y) * size[1], 1)]


def wide_marks(scene, cam, marks):
    P = lambda co: to_wide(scene, cam, co)
    out = {"floor": [P(p) for p in marks["floor"]], "top": [P(p) for p in marks["top"]], "shadows": [], "streaks": [],
           "speed": []}
    for p, hw in marks.get("shadows", []):
        a, b = P(p), P(Vector(p) + Vector((hw, 0, 0)))
        out["shadows"].append(a + [round(abs(b[0] - a[0]), 1)])
    for p, r, v in marks.get("streaks", []):
        a, b, c = P(p), P(Vector(p) + Vector((r, 0, 0))), P(Vector(p) + Vector(v) * 0.1)
        d = Vector((c[0] - a[0], c[1] - a[1])).normalized()
        out["streaks"].append(a + [round(abs(b[0] - a[0]), 1), round(d.x, 3), round(d.y, 3)])
    for p, v in marks.get("speed", []):
        a, c = P(p), P(Vector(p) + Vector(v) * 0.1)
        d = Vector((c[0] - a[0], c[1] - a[1])).normalized()
        out["speed"].append(a + [round(d.x, 3), round(d.y, 3)])
    out["runners"] = [P(a) + P(b) for a, b in marks.get("runners", [])]
    out["front"] = [P(p) for p in marks.get("front", [])]
    return out


def render_snow_mask(objs, path):
    """The snow objects in red, the rest black (flat, same camera): the painting knows which pixels are snow lumps."""
    scene = bpy.context.scene
    sh = scene.display.shading
    keep = (sh.light, sh.color_type, sh.show_shadows, sh.show_cavity)
    sh.light, sh.color_type, sh.show_shadows, sh.show_cavity = "FLAT", "OBJECT", False, False
    for o in objs:
        o.color = (1, 0, 0, 1) if o.name.endswith("_Snow") else (0, 0, 0, 1)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    sh.light, sh.color_type, sh.show_shadows, sh.show_cavity = keep
    print("RENDER", path)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    coll = collection("Holiday_Jigsaw")
    shots = {1: (build_1, (0.0, 0, 0.22), 10, 2.4), 2: (build_2, (0.08, 0, 0.26), 12, 2.2),
             3: (build_3, (0.05, 0, 0.5), 4, 4.15), 4: (build_4, (-0.22, 0, 0.3), 6, 4.0)}
    for i in SHOTS:
        build, tgt, yaw, dist = shots[i]
        objs, marks = build(coll)
        recolour(objs)
        scene = bpy.context.scene
        if i >= 3:
            cam = render_wide(objs, f"{OUT}/subject_{i}.png", tgt, yaw=yaw, pitch=7, dist=dist)
            out = wide_marks(scene, cam, marks)
        else:
            res = 1024
            cam = render_subject(objs, f"{OUT}/subject_{i}.png", tgt, yaw=yaw, pitch=9, dist=dist, res=res)
            out = {}
            for key, pts in marks.items():
                if key == "shadows":
                    out[key] = []
                    for co, hw in pts:
                        a = to_image(scene, cam, co, res)
                        b = to_image(scene, cam, Vector(co) + Vector((hw, 0, 0)), res)
                        out[key].append(a + [round(abs(b[0] - a[0]), 1)])
                elif key == "glows":
                    out[key] = []
                    for co, r, col in pts:
                        a = to_image(scene, cam, co, res)
                        b = to_image(scene, cam, Vector(co) + Vector((r, 0, 0)), res)
                        out[key].append(a + [round(abs(b[0] - a[0]), 1)] + list(col))
                else:
                    out[key] = [to_image(scene, cam, co, res) for co in pts]
        if any(o.name.endswith("_Snow") for o in objs):
            render_snow_mask(objs, f"{OUT}/subject_{i}_snow.png")
        with open(f"{OUT}/subject_{i}.json", "w", encoding="utf-8") as f:
            json.dump(out, f, indent=1)
        for o in objs:
            o.hide_render = True
    print("DONE")


main()

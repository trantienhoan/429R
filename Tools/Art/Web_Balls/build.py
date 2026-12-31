"""Web balls: the spiders' web shot and the cocoon, made from nothing (brief: plan/game/429-Web-Ball-Concept.png).

    blender --background --factory-startup --python Tools/Art/Web_Balls/build.py [-- <folder for the FBX and PNG files>]

It writes Web_Balls.blend and Textures/ here, and into the folder: Web_Shot.fbx, Web_Cocoon.fbx, Web_Cocoon_Eyes.fbx,
Web_Silk.png, Web_Silk_Poison.png. wind.py winds the bands, silk.py paints the picture. It overwrites the .blend: change the
scripts, or save hand edits under another name.
Blender's front (-Y) is +Z in Unity; X is turned round there. The sizes below are the old balls' own (main ball, without their
loose threads), so a prefab only needs the new mesh."""
import sys, os, math
import bpy, bmesh
import numpy as np
from mathutils import Vector
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import wind as W, silk as S
OUT = sys.argv[sys.argv.index('--') + 1] if '--' in sys.argv else os.path.join(HERE, 'Export')

# Half the main ball, metres, in Blender's axes: x, y (= Unity z), z (= Unity y).
SHOT_SIZE = (.0940, .0910, .0980)      # old New_Web_Ball: .0903, .0888, .1019
COCOON_SIZE = (.0832, .0832, .0868)    # old Web_Ball:     .0804, .0804, .0900
SHOT_TRIS, COCOON_TRIS = 148, 216          # without the loose end, the opening's walls and the eyes


def slope(tilt, lean=0):
    """The axis of a band that climbs tilt degrees to the right, seen from the front; lean tips its top towards the viewer."""
    t, l = math.radians(tilt), math.radians(lean); return (-math.sin(t) * math.cos(l), -math.sin(l), math.cos(t) * math.cos(l))


# ---------------------------------------------------------------- the two windings (a later band lies over an earlier one)
# The turns are picked out of a few hundred tries: they keep the corners of a crossing together, which saves triangles.
def shot():
    return ([W.Band('under', (0.89, -0.083, -0.294), off=1.0, w=18.3, n=10, turn=15.8, skew=0, tone='turned'),
             W.Band('low', (-0.172, -0.916, 0.349), off=-0.1, w=23.1, n=9, turn=39.3, skew=0.5, rows=3),
             W.Band('front', slope(17.9, -1.6), off=0.3, w=24.9, n=9, turn=4.8, skew=0, rows=3)], [('low', 'front', (1, 0, 0))])


def cocoon():
    return ([W.Band('right', (0.483, 0.757, 0.109), off=-0.2, w=18.8, n=11, turn=30.0, skew=0.5, tone='turned'),
             W.Band('mid', slope(-21.3, 13.5), off=-12.4, w=16.1, n=10, turn=33.6, skew=0, tone='turned'),
             W.Band('brow', slope(24.6, -14.5), off=15.9, w=18.1, n=10, turn=5.1, skew=0.5, rows=3),
             W.Band('low', (-0.236, -0.903, 0.477), off=-1.4, w=21.8, n=11, turn=23.7, skew=0.5, rows=3)], [])


# ---------------------------------------------------------------- places on the picture
def covered(bands, rules, k, d):
    for j, b in enumerate(bands):
        if j != k and W.over(bands, rules, j, k, d[None])[0]:
            phi, v = b.place(d)
            if .001 < v < .999: return True
    return False


def run(bands, rules, k, phi, v):
    """How far it is along the band to the wraps that lie over it, back and on, in degrees (None: nothing does)."""
    b = bands[k]; out = []
    for way in (-1, 1):
        for a in np.arange(.75, 360, 1.5):
            if covered(bands, rules, k, b.point(phi + way * a, min(max(v, .02), .98))): out.append(a - .75); break
        else: return None
    return out


def lay_out(bm, bands, rules, emblem=None):
    """Every facet's place on the picture. emblem: the number of the band that wears it, and where round it (degrees)."""
    uv = bm.loops.layers.uv.new('UVMap'); bm.normal_update(); panel = None; own = set(); LONG = 130
    if emblem:
        k, turn = emblem; b = bands[k]; mid = b.at(np.array(float(turn)), np.array(b.off)); Y = b.axis - b.axis @ mid * mid; Y /= np.linalg.norm(Y); X = np.cross(Y, mid)
        x0, y0, w, h = S.PANEL; tops = [f for f in bm.faces if f.material_index == k]
        flat = lambda p: np.array([np.asarray(p) @ X, np.asarray(p) @ Y])
        def meets(f):
            q = [flat(v.co) for v in f.verts]
            if np.asarray(f.calc_center_median()) @ mid < .2: return False
            return min(np.linalg.norm(q[i] + (q[(i + 1) % 3] - q[i]) * t) for i in range(3) for t in np.linspace(0, 1, 9)) < .40
        own = {f for f in tops if meets(f)}; pts = np.array([flat(v.co) for f in own for v in f.verts]); lo, hi = pts.min(0), pts.max(0)
        scale = min(w / (hi[0] - lo[0]), h / (hi[1] - lo[1])); o = np.array([x0 + w / 2, y0 + h / 2]); c = (lo + hi) / 2
        px = lambda p: o + (flat(p) - c) * scale * np.array([1, -1]); panel = dict(middle=o - c * scale * np.array([1, -1]), turn=0, edges=[], under=[])
        half = math.sin(math.radians(b.half)); panel['radius'] = scale * half * .93
        for f in own:
            for e in f.edges:
                g = next(q for q in e.link_faces if q is not f).material_index; ab = [px(v.co) for v in e.verts]
                if W.WALL <= g < W.UNDER and g != W.WALL + k: panel['under'].append(ab)
                elif g >= W.UNDER or g == W.WALL + k: panel['edges'].append(ab)
    known = {}
    for f in bm.faces:
        m = f.material_index
        if f in own:
            for l in f.loops: q = px(l.vert.co); l[uv].uv = (q[0] / S.SIZE, 1 - q[1] / S.SIZE)
        elif m < W.WALL:
            b = bands[m]; phi, _ = b.place(f.calc_center_median()); cell = S.SILK[b.tone][int((phi % 360) // (180 / b.n)) % 2]
            for l in f.loops:
                p, v = b.place(l.vert.co)
                if (m, l.vert) not in known: known[m, l.vert] = run(bands, rules, m, p, v)
                far = known[m, l.vert]; u = .5
                if far:
                    a, z = far; long = min(a + z, LONG) or 1; u = a / long if a < long / 2 else 1 - z / long if z < long / 2 else .5
                l[uv].uv = S.uv(cell, u, 1 - v)
        elif m < W.UNDER:
            for l in f.loops:
                up = any(g.material_index == m - W.WALL for g in l.vert.link_faces); l[uv].uv = S.uv(S.STEP, .5 + .3 * l.vert.co.normalized().dot(f.edges[0].verts[0].co), 0 if up else 1)
        elif m in (W.UNDER, W.HOLE):
            x = (f.index * .37) % .8
            for i, l in enumerate(f.loops):
                mid_ = all(g.material_index == m for g in l.vert.link_faces); l[uv].uv = S.uv(S.PIT if m == W.UNDER else S.DEEP, x + .1 * i, 1 if mid_ else 0)
    return uv, panel


# ---------------------------------------------------------------- what's added to the windings
def tail(bm, uv, path, side, wide):
    """The loose end: a small bent wedge, three-sided. path: root, bend, tip; side: which way it's broad; wide: at root and bend."""
    P = [Vector(p) for p in path]; rings = []
    for i in (0, 1):
        d = (P[i + 1] - P[i]).normalized(); s = (Vector(side) - Vector(side).dot(d) * d).normalized(); up = d.cross(s).normalized()
        if up.dot(P[i]) < 0: up = -up
        w = wide[i]; rings.append([bm.verts.new(P[i] + q) for q in (s * w - up * w * .22, up * w * .38, -s * w - up * w * .22)])
    tip = bm.verts.new(P[2]); new = []
    for i in range(3):
        j = (i + 1) % 3; a, b, c, d = rings[0][i], rings[0][j], rings[1][j], rings[1][i]
        new += [((a, b, c), (0, 0, .55)), ((a, c, d), (0, .55, .55)), ((d, c, tip), (.55, .55, 1))]
    new.append((tuple(reversed(rings[0])), (0, 0, 0))); mid = sum(P, Vector()) / 3; made = []
    for vs, u in new:
        f = bm.faces.new(vs); f.material_index = W.TAIL; made.append(f)
        for i, l in enumerate(f.loops): l[uv].uv = S.uv(S.TAIL, u[i], (.1, .5, .9)[i])
    bmesh.ops.recalc_face_normals(bm, faces=made)


def deepen(bm, uv, floor=.70, shrink=.80):
    """The opening: its fan gives way to walls down to a flat floor. Returns the floor's middle and the way it faces."""
    fan = [f for f in bm.faces if f.material_index == W.HOLE]; c = next(v for v in fan[0].verts if all(f.material_index == W.HOLE for f in v.link_faces))
    rim = []; f = fan[0]; v = next(l.vert for l in f.loops if l.link_loop_prev.vert is c); first = v
    while True:
        rim.append(v); f = next(g for g in v.link_faces if g.material_index == W.HOLE and next(l for l in g.loops if l.vert is v).link_loop_prev.vert is c)
        v = next(l for l in f.loops if l.vert is v).link_loop_next.vert
        if v is first: break
    n = sum(((a.co - Vector()).cross(b.co) for a, b in zip(rim, rim[1:] + rim[:1])), Vector()).normalized()
    if n.dot(rim[0].co) < 0: n = -n
    mid = sum((v.co for v in rim), Vector()) / len(rim); bmesh.ops.delete(bm, geom=[c], context='VERTS')
    low = []
    for v in rim: q = mid + (v.co - mid) * shrink; low.append(bm.verts.new(q + n * (floor - q.dot(n))))
    for i, v in enumerate(rim):
        j = (i + 1) % len(rim); f = bm.faces.new((v, rim[j], low[j], low[i])); f.material_index = W.HOLE
        for l, q in zip(f.loops, ((i / len(rim), 0), ((i + 1) / len(rim), 0), ((i + 1) / len(rim), .5), (i / len(rim), .5))): l[uv].uv = S.uv(S.DEEP, *q)
    f = bm.faces.new(low); f.material_index = W.FLOOR
    for l, a in zip(f.loops, range(99)): l[uv].uv = S.uv(S.DEEP, .1 + .8 * (a % 2), .7 + .2 * (a % 3) / 2)
    return mid + n * (floor - mid.dot(n)), n


def eyes(bm, uv, at, n, places, size, high, sides=8):
    """Two faceted beads on the floor."""
    X = Vector((1, 0, 0)); X = (X - X.dot(n) * n).normalized(); Y = n.cross(X)
    if Y.z < 0: Y = -Y
    for x, y in places:
        c = at + X * x + Y * y; ring = [bm.verts.new(c - n * .02 + (X * math.cos(a) + Y * math.sin(a)) * size) for a in [math.tau * (i + .5) / sides for i in range(sides)]]; top = bm.verts.new(c + n * high)
        for i in range(sides):
            j = (i + 1) % sides; f = bm.faces.new((ring[i], ring[j], top)); f.material_index = W.EYE
            if (ring[j].co - ring[i].co).cross(top.co - ring[i].co).dot(n) < 0: f.normal_flip()
            for l in f.loops:
                k = ring.index(l.vert) if l.vert is not top else None
                l[uv].uv = S.uv(S.EYE, .5, .5) if k is None else S.uv(S.EYE, .5 + .5 * math.cos(math.tau * k / sides), .5 + .5 * math.sin(math.tau * k / sides))


# ---------------------------------------------------------------- finished objects
def fit(bm, size):
    """The main ball (all but the loose end) exactly this big round the pivot."""
    co = np.array([v.co for v in bm.verts if not any(f.material_index == W.TAIL for f in v.link_faces)]); lo, hi = co.min(0), co.max(0)
    for v in bm.verts: v.co = Vector((np.array(v.co) - (lo + hi) / 2) * np.array(size) * 2 / (hi - lo))


def finish(bm, name, mat, size):
    fit(bm, size); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    for f in bm.faces: f.smooth = False; f.material_index = 0
    bm.normal_update(); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(mat); me.validate()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); v = np.array([q.co for q in me.vertices])
    print('##', name, 'triangles', len(me.polygons), 'corners', len(me.vertices), 'from', v.min(0).round(4), 'to', v.max(0).round(4)); return o


def export(o, path):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=False, use_triangles=True, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)


def make_shot(mat):
    bands, rules = shot(); print('left to give', round(W.solve(bands, rules), 4)); bm, _ = W.wound(bands, close=.05); W.report(bm, 'shot, wound')
    print('changed', round(W.thin_out(bm, SHOT_TRIS), 3)); W.report(bm, 'shot'); uv, panel = lay_out(bm, bands, rules, (2, 0))
    tail(bm, uv, [(.46, -.36, -.66), (.60, -.36, -.84), (.86, -.40, -.80)], (.75, 0, .66), (.115, .10)); return finish(bm, 'Web_Shot', mat, SHOT_SIZE), panel


def make_cocoon(mat, looking):
    bands, rules = cocoon(); print('left to give', round(W.solve(bands, rules, step=.03), 4)); bm, _ = W.wound(bands, close=.05, hole=(.25, -1, .03)); W.report(bm, 'cocoon, wound')
    print('changed', round(W.thin_out(bm, COCOON_TRIS), 3)); W.report(bm, 'cocoon'); uv, _ = lay_out(bm, bands, rules); at, n = deepen(bm, uv)
    if looking: eyes(bm, uv, at, n, [(-.17, 0), (.12, 0)], .118, .05)
    return finish(bm, 'Web_Cocoon_Eyes' if looking else 'Web_Cocoon', mat, COCOON_SIZE)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True); os.makedirs(OUT, exist_ok=True); os.makedirs(os.path.join(HERE, 'Textures'), exist_ok=True)
    mat = bpy.data.materials.new('Web_Silk'); made = []
    o, panel = make_shot(mat); made.append(o); made += [make_cocoon(mat, e) for e in (False, True)]
    for file, colours in (('Web_Silk', S.WHITE), ('Web_Silk_Poison', S.POISON)):
        img = S.paint(colours, panel)
        for folder in (os.path.join(HERE, 'Textures'), OUT): S.save(img, os.path.join(folder, file + '.png'))
    for o in made: export(o, os.path.join(OUT, o.name + '.fbx'))
    t = mat.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.join(HERE, 'Textures', 'Web_Silk.png'))
    t.links.new(i.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .9; t.nodes.active = i; i.image.filepath = '//Textures/Web_Silk.png'
    for k, o in enumerate(made): o.location = (k * .26, 0, 0)          # side by side in the .blend; the FBX files are at the pivot
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Web_Balls.blend'), compress=True)


if __name__ == '__main__': main()

"""Castle barrels: the whole barrel and its 12 broken pieces (8 staves, 2 lids, 2 hoops), one material, one atlas (paint.py).
blender -b --factory-startup -P model.py -- [write the .blend] ; writes Castle_Barrels.blend and the game's FBX.
Sizes, lid openings, seams and piece pivots are the old barrel's (Wood_Barrel.fbx, Wood_Barrel_Drop.fbx).
Front (the diamond) = Blender -Y = Unity +Z. Metres."""
import bpy, bmesh, math, os, sys
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); R = os.path.abspath(os.path.join(HERE, '..', '..', '..')); OUT = os.path.join(R, 'Assets', 'Models', 'Castle_Barrels')
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
N = 1024; TOP = .732; BEVEL = 1.75; GROOVE = .011; LIP_IN, LID_TOP, LID_FOOT = .2687, .702, .030
PROFILE = [(0, .318), (.079, .344), (.171, .372), (.366, .3885), (.561, .372), (.653, .344), (.732, .318)]
def rad(z):
    for (a, ra), (b, rb) in zip(PROFILE, PROFILE[1:]):
        if a <= z <= b: return ra + (rb - ra) * (z - a) / (b - a)
def at(phi, r, z): a = math.radians(phi); return Vector((r * math.sin(a), -r * math.cos(a), z))
def uv(x, y): return (x / N, 1 - y / N)
def zy(z): return 4 + (TOP - z) / TOP * 504
def ang(phi): return (phi + 90) / 180 * N
STRIP = lambda row, t: 768 + row * 42 + 3 + t * 36          # t 0-1 down a strip

class Piece:
    def __init__(s): s.v = []; s.idx = {}; s.f = []
    def vert(s, p, tag=''):
        k = (round(p.x, 6), round(p.y, 6), round(p.z, 6), tag)
        if k not in s.idx: s.idx[k] = len(s.v); s.v.append(p)
        return s.idx[k]
    def quad(s, pts, uvs, tag=''): s.f.append(([s.vert(p, tag) for p in pts], uvs))
    def make(s, name, pivot=Vector((0, 0, 0)), smooth=35):
        m = bpy.data.meshes.new(name); m.from_pydata([p - pivot for p in s.v], [], [f for f, _ in s.f]); m.update()
        l = m.uv_layers.new(name='UVMap')
        for p, (_, us) in zip(m.polygons, s.f):
            for i, li in enumerate(p.loop_indices): l.data[li].uv = us[i]
            p.use_smooth = True
        m.materials.append(MAT); m.set_sharp_from_angle(angle=math.radians(smooth)); m.validate()
        o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); o.location = pivot
        return o

def stave_columns(c):     # angle, how deep
    return [(c - 22.5, GROOVE), (c - 22.5 + BEVEL, 0), (c, 0), (c + 22.5 - BEVEL, 0), (c + 22.5, GROOVE)]
def outer(p, c, zs, tag='s'):
    cols = stave_columns(c)
    # (the middle column keeps the 16-sided round: its radius is a hair more, as the old one's facets)
    for z0, z1 in zip(zs, zs[1:]):
        for i in range(4):
            (a, da), (b, db) = cols[i], cols[i + 1]
            t = tag + str(int(c)) + ('b' if i in (0, 3) else 'f') + (str(i) if i in (0, 3) else '')
            p.quad([at(a, rad(z0) - da, z0), at(b, rad(z0) - db, z0), at(b, rad(z1) - db, z1), at(a, rad(z1) - da, z1)],
                   [uv(ang(a), zy(z0)), uv(ang(b), zy(z0)), uv(ang(b), zy(z1)), uv(ang(a), zy(z1))], t)

HOOP = {'up': [(.655, .341), (.659, .360), (.654, .367), (.562, .3888), (.557, .372)], 'low': [(.171, .372), (.176, .3835), (.169, .3888), (.077, .363), (.073, .342)]}
ROWS = [0, 12, 20, 108, 124]
def hoop(p, which, closed=False):
    prof = HOOP[which]
    if which == 'low': rows = ROWS
    else: rows = ROWS
    for k in range(16):
        a, b = -90 + 22.5 * k, -90 + 22.5 * (k + 1); front = k < 8
        y0 = 512 if which == 'up' and front else 640
        # (the back half shows the front half's strip again)
        ua, ub = (ang(a), ang(b)) if front else (ang(a - 180), ang(b - 180))
        for i, ((z0, r0), (z1, r1)) in enumerate(zip(prof, prof[1:])):
            p.quad([at(a, r1, z1), at(b, r1, z1), at(b, r0, z0), at(a, r0, z0)],
                   [uv(ua, y0 + rows[i + 1]), uv(ub, y0 + rows[i + 1]), uv(ub, y0 + rows[i]), uv(ua, y0 + rows[i])], which + str(i))
        if closed:
            (z0, r0), (z1, r1) = prof[-1], prof[0]
            x = 516 + (k % 8) * 60
            p.quad([at(a, r1, z1), at(b, r1, z1), at(b, r0, z0), at(a, r0, z0)], [uv(x, STRIP(5, 1)), uv(x + 56, STRIP(5, 1)), uv(x + 56, STRIP(5, 0)), uv(x, STRIP(5, 0))], which + 'in')

def lip(p, foot):
    """The ring on the end of the staves, its small outer bevel, and the wall down to the lid."""
    z = 0 if foot else TOP; e = .006 if foot else -.006; row = 1 if foot else 0; d = LID_FOOT if foot else LID_TOP
    for k in range(16):
        a, b = 22.5 * k, 22.5 * (k + 1); s = 2 if False else 1
        u0 = 512 + ((k * 22.5) % 90) / 90 * 512 ; u1 = u0 + 128
        ring = [(rad(z), z, 0), (LIP_IN, z, .72), (LIP_IN, d, 1)]
        for i, ((r0, z0, t0), (r1, z1, t1)) in enumerate(zip(ring, ring[1:])):
            q = [at(a, r0, z0), at(b, r0, z0), at(b, r1, z1), at(a, r1, z1)]; us = [uv(u0, STRIP(row, t0)), uv(u1, STRIP(row, t0)), uv(u1, STRIP(row, t1)), uv(u0, STRIP(row, t1))]
            if foot: q.reverse(); us.reverse()
            p.quad(q, us, 'lip%d%d' % (foot, i))

def disc(p, z, foot, up, tag):
    x0 = 256 if foot else 0; pts = [at(22.5 * k, LIP_IN, z) for k in range(16)]; k = 122 / LIP_IN
    us = [uv(x0 + 128 + q.x * k, 896 - q.y * k) for q in pts]
    # a strip of quads across, no fan
    order = [(0, 1, 15), None]
    faces = [(0, 1, 15)] + [(i, i + 1, 15 - i, 16 - i) for i in range(1, 7)] + [(7, 8, 9)]
    for f in faces:
        f = list(f) if up else list(reversed(f)); p.quad([pts[i] for i in f], [us[i] for i in f], tag)

def well(p, z):
    """An open top (barrels 1 to 9: things come out of them): the wall going down into the dark, and its bottom."""
    U, V = lambda i: 260 + (i % 2) * 24, (770, 798); r = LIP_IN - .02
    for k in range(16):
        a, b = 22.5 * k, 22.5 * (k + 1)
        p.quad([at(a, LIP_IN, LID_TOP), at(b, LIP_IN, LID_TOP), at(b, r, z), at(a, r, z)], [uv(U(k), V[0]), uv(U(k + 1), V[0]), uv(U(k + 1), V[1]), uv(U(k), V[1])], 'well')
    pts = [at(22.5 * k, r, z) for k in range(16)]
    for f in [(0, 1, 15)] + [(i, i + 1, 15 - i, 16 - i) for i in range(1, 7)] + [(7, 8, 9)]:
        p.quad([pts[i] for i in f], [uv(262 + 6 * i, V[1]) for i in range(len(f))], 'deep')

MAT = bpy.data.materials.new('Castle_Barrel_Mat'); MAT.use_nodes = True
def dress(img):
    nt = MAT.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(HERE, 'Textures', img)); nt.links.new(t.outputs[0], b.inputs['Base Color'])
    n = nt.nodes.new('ShaderNodeTexImage'); n.image = bpy.data.images.load(os.path.join(HERE, 'Textures', 'Castle_Barrel_Normal.png')); n.image.colorspace_settings.name = 'Non-Color'
    m = nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(n.outputs[0], m.inputs['Color']); nt.links.new(m.outputs[0], b.inputs['Normal']); b.inputs['Roughness'].default_value = .75
dress('Castle_Barrel_Oak.png')

# ---- the whole barrel (what a hoop hides isn't there)
w = Piece()
for k in range(8):
    c = 45 * k if k <= 4 else 45 * k - 360
    outer(w, c, [.653, .732]); outer(w, c, [.171, .366, .561]); outer(w, c, [0, .079])
import copy
hoop(w, 'up'); hoop(w, 'low'); lip(w, False); lip(w, True); disc(w, LID_FOOT, True, False, 'foot')
o = copy.deepcopy(w); well(o, .43); open_top = o.make('Castle_Barrel_Open')
disc(w, LID_TOP, False, True, 'top'); whole = w.make('Castle_Barrel')

# ---- the pieces, each round the old piece's own pivot
pieces = []
IN = .050
def stave(c, name, pivot):
    p = Piece(); zs = [0, .125, .366, .607, .732]; outer(p, c, zs, 'o')
    cols = stave_columns(c); a, b = cols[0][0], cols[-1][0]
    rin = lambda z: rad(z) - IN if 0 < z < TOP else LIP_IN
    for z0, z1 in zip(zs, zs[1:]):
        x = 520; 
        p.quad([at(b, rin(z0), z0), at(a, rin(z0), z0), at(a, rin(z1), z1), at(b, rin(z1), z1)],
               [uv(520 + z0 / TOP * 480, STRIP(3, 0)), uv(520 + z0 / TOP * 480, STRIP(3, 1)), uv(520 + z1 / TOP * 480, STRIP(3, 1)), uv(520 + z1 / TOP * 480, STRIP(3, 0))], 'i')
        for side, (ph, flip) in enumerate(((a, False), (b, True))):
            q = [at(ph, rin(z0), z0), at(ph, rad(z0) - GROOVE, z0), at(ph, rad(z1) - GROOVE, z1), at(ph, rin(z1), z1)]
            us = [uv(520 + z0 / TOP * 480, STRIP(2, 1)), uv(520 + z0 / TOP * 480, STRIP(2, 0)), uv(520 + z1 / TOP * 480, STRIP(2, 0)), uv(520 + z1 / TOP * 480, STRIP(2, 1))]
            if flip: q.reverse(); us.reverse()
            p.quad(q, us, 'e%d' % side)
    for z, foot in ((0, True), (TOP, False)):
        o = [at(ph, rad(z) - d, z) for ph, d in cols]; i0, i1 = at(a, LIP_IN, z), at(b, LIP_IN, z); row = 1 if foot else 0
        X = [uv(516 + 60 * i, STRIP(row, 0)) for i in range(5)]
        quads = [([o[0], o[1], i0], [X[0], X[1], uv(516, STRIP(row, .7))]), ([o[1], o[2], i0], [X[1], X[2], uv(516, STRIP(row, .7))]),
                 ([o[2], i1, i0], [X[2], uv(756, STRIP(row, .7)), uv(516, STRIP(row, .7))]), ([o[2], o[3], i1], [X[2], X[3], uv(756, STRIP(row, .7))]), ([o[3], o[4], i1], [X[3], X[4], uv(756, STRIP(row, .7))])]
        for q, us in quads:
            if foot: q.reverse(); us.reverse()
            p.quad(q, us, 'cap%d' % foot)
    pieces.append(p.make(name, pivot))
# names, centres and pivots as Wood_Barrel_Drop.fbx (Blender space)
for n, c, pv in ((5, 0, (0, -.3087, .366)), (0, 45, (.2195, -.2195, .366)), (11, 90, (.3113, 0, .366)), (10, 135, (.2183, .2183, .366)), (9, 180, (0, .3081, .366)),
                 (8, -135, (-.2171, .2171, .3668)), (7, -90, (-.3106, 0, .366)), (6, -45, (-.2199, -.2199, .366))): stave(c, 'Castle_Barrel_Drop_%02d' % n, Vector(pv))
for n, which, z in ((2, 'up', .6071), (3, 'low', .1249)):
    p = Piece(); hoop(p, which, True); pieces.append(p.make('Castle_Barrel_Drop_%02d' % n, Vector((0, 0, z))))
for n, z0, z1, pv in ((1, .670, .702, .6864), (4, .030, .050, .0403)):
    p = Piece(); foot = n == 4; disc(p, z1, foot, True, 'u'); disc(p, z0, foot, False, 'd')
    for k in range(16):
        a, b = 22.5 * k, 22.5 * (k + 1); u0 = 516 + (k % 8) * 60
        p.quad([at(a, LIP_IN, z0), at(b, LIP_IN, z0), at(b, LIP_IN, z1), at(a, LIP_IN, z1)], [uv(u0, STRIP(4, 1)), uv(u0 + 58, STRIP(4, 1)), uv(u0 + 58, STRIP(4, 0)), uv(u0, STRIP(4, 0))], 'r')
    pieces.append(p.make('Castle_Barrel_Drop_%02d' % n, Vector((0, 0, pv))))

total = 0
for o in [whole, open_top] + pieces:
    bm = bmesh.new(); bm.from_mesh(o.data); t = sum(len(f.verts) - 2 for f in bm.faces)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    open_ = sum(1 for e in bm.edges if len(e.link_faces) == 1); bad = sum(1 for e in bm.edges if len(e.link_faces) > 2); vol = bm.calc_volume(signed=True)
    vs = [o.matrix_world @ v.co for v in o.data.vertices]; lo = [round(min((o.location + v.co)[i] for v in o.data.vertices), 3) for i in range(3)]; hi = [round(max((o.location + v.co)[i] for v in o.data.vertices), 3) for i in range(3)]
    print('##', o.name, 'v', len(o.data.vertices), 'tris', t, 'open', open_, 'bad', bad, 'vol %.4f' % vol, lo, hi); total += t if o in pieces else 0
    bm.free()
print('## pieces tris', total)
bpy.ops.object.select_all(action='DESELECT')
for o in [whole, open_top] + pieces: o.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'Castle_Barrels.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)
# in the .blend the pieces stand beside the whole one
for o in pieces: o.location.x += 1.2
open_top.location.x -= 1.2
import shutil
for i in bpy.data.images:
    if i.filepath: i.filepath = '//Textures/' + os.path.basename(i.filepath)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Castle_Barrels.blend'), compress=True, relative_remap=False)

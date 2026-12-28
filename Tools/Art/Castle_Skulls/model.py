"""Castle skulls: every head, mask, candle and broken piece. blender -b --factory-startup -P model.py [-- names...]
Writes Castle_Skulls.blend and Castle_Skulls.fbx (into Export/). Budgets, order and swatches: plan/art/Skulls/README.md.
Sizes, faces' directions, bases and the wicks' tops are the old models' (fit = Unity's mesh space)."""
import bpy, bmesh, math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from mathutils import Vector, Matrix
import kit, layout as L
from kit import *
BLUE = {'bone': 'blue', 'edge': 'blue_edge', 'rim': 'blue_rim', 'wall': 'blue_wall', 'nose': 'blue_wall', 'notch': 'blue_notch'}
CURSE = {'wax': 'purple', 'wax_edge': 'purple_edge', 'drip': 'purple_edge'}
PLUS_X, MINUS_X, PLUS_Z = -90, 90, 0                                          # which way it looks in Unity: how far to turn it here

def stuffs():
    """The furniture room's hat: blue, two square eyes, a diamond set flush in the brow."""
    s = Skull(deep=1.10); s.jaw()
    for x in (-1, 1): s.eye(rounded(.134, .122, .040, 2), .230 * x, .395)
    s.nose(z=.252, w=.056, h=.062).teeth()
    g = .140; boolean(s.o, hollow([(0, g), (-g, 0), (0, -g), (g, 0)], s.n, s.at(0, .672), [(-.05, grow(.055)), (.026, grow(-.002)), (.026, scaled(.84))], ['frame', 'frame'], apex=.0015)); return s.tidy()
def chaos():
    """The upside-down room's hat: one big round eye, one small angry one, one jagged purple crack."""
    s = Skull(deep=1.10); s.jaw()
    s.eye(ring(.165, .165, 14), -.190, .430); s.eye([(.128, .088), (-.098, -.020), (-.098, -.062), (-.045, -.108), (.050, -.108), (.112, -.055)], .238, .392, rim=.014)
    s.nose(x=.030, z=.250).teeth()
    small = obj(cut_gem([(n, p - n * .026) for n, p in s.planes], kind='inlay'))
    bolt = [(.105, 1.2), (.050, .745), (.135, .665), (.045, .475), (.295, .725), (.190, .790), (.220, 1.2)]
    c = prism(bolt, -.8, -.02, 'crack'); boolean(c, small); boolean(s.o, c); return s.tidy()
def chip(bite=True, deep=1.275, tall=1.035, hidden=9, n=12, flare=.012):
    """The loose one: round eyes and a bite out of one tooth."""
    s = Skull(deep=deep, tall=tall, hidden=hidden); s.jaw()
    for x in (-1, 1): s.eye(ring(.150, .152 * tall, n), .208 * x, .425 * tall)
    s.nose(z=.250 * tall).teeth(flare=flare)
    if bite: s.bite()
    return s.tidy()
def neutral(): return chip(False, 1.30, 1.0)
def grump():
    """The other loose one: two heavy lids over half-moon eyes."""
    s = Skull(deep=1.19, tall=.93); s.jaw()
    for x in (-1, 1): s.eye(ring(.150, .152, 12, flat=.030), .218 * x, .322)
    s.nose(z=.226, w=.056, h=.060).teeth(h=.115, flare=0)
    for x in (-1, 1): s.lid(x, z0=.343, z1=.512)
    return s.tidy()

SIZE = .270; top_at = lambda y: (y + .0454) / SIZE                              # metres a head; a Unity height in head space
CANDLE = (0, -.02)                                                            # where the candle stands on the crown
def candle(top=top_at(.38465), rim=top_at(.38465) - .082, radius=.250):
    """Chip's head under the old wick: a stout candle, its wax run over the crown in three broad drips."""
    s = Skull(deep=1.10, tall=1.02, hidden=.80); s.jaw()
    for x in (-1, 1): s.eye(ring(.150, .152, 12), .208 * x, .425)
    s.nose(z=.250).teeth(flare=0)
    # the skin of wax: the crown's own facets a little further out, inside the drips' outline
    cx, cy = CANDLE; pool = [(.02, -.35), (.33, -.07), (.33, .12), (0, .29), (-.33, .13), (-.33, -.01), (-.15, -.35)]      # (its corners lie under the drips)
    bm = bmesh.new(); lo, hi = [bm.verts.new((x, y, .62)) for x, y in pool], [bm.verts.new((x, y, 1.1)) for x, y in pool]; n = len(pool)
    for i in range(n): bm.faces.new((lo[i], lo[(i + 1) % n], hi[(i + 1) % n], hi[i]))
    bm.faces.new(lo[::-1]); bm.faces.new(hi)
    for f in bm.faces: f.material_index = K['wax']
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); wax = obj(bm, 'pool')
    for az, mid, w, end in ((0, -.085, .088, .655), (90, .03, .100, .690), (-90, -.06, .105, .640)):
        t = prism([(mid - w * 1.2, 1.1), (mid - w, end + w * .85), (mid - w * .62, end + w * .2), (mid, end), (mid + w * .62, end + w * .2), (mid + w, end + w * .85), (mid + w * 1.2, 1.1)], -.8, -.12, 'wax')
        t.data.transform(Matrix.Rotation(math.radians(az), 4, 'Z')); boolean(wax, t, 'UNION')
    boolean(wax, obj(cut_gem([(n_, p + n_ * .034) for n_, p in s.planes], kind='wax')), 'INTERSECT'); tidy(wax)
    out = [n_ for n_, _ in s.planes]                                          # (the drips' sides are one strip, shaded round)
    for f in wax.data.polygons: f.material_index = K['wax' if any((f.normal - q).length < .02 for q in out) else 'drip']
    # the candle: eight flat sides, a rolled rim, a shallow dish and the wick
    bm = bmesh.new(); N = 8; loops = []
    for z, r in ((.80, radius * 1.06), (rim - .024, radius * .97), (rim, radius * .86), (rim - .022, radius * .70)):
        loops.append([bm.verts.new((cx + r * math.sin(2 * math.pi * (i + .5) / N), cy - r * math.cos(2 * math.pi * (i + .5) / N), z + (0 if z < .9 else .010 * math.sin(i * 1.9)))) for i in range(N)])
    for (a, b), k in zip(zip(loops, loops[1:]), ('wax', 'wax_edge', 'wax_edge')):
        for i in range(N): bm.faces.new((a[i], a[(i + 1) % N], b[(i + 1) % N], b[i])).material_index = K[k]
    bm.faces.new(loops[0][::-1]).material_index = K['wax']; c = bm.verts.new((cx, cy, rim - .030)); e = loops[-1]
    for i in range(N): bm.faces.new((e[i], e[(i + 1) % N], c)).material_index = K['wax']
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); stick = obj(bm, 'stick')
    boolean(s.o, wax, 'UNION'); boolean(s.o, stick, 'UNION')
    r = .013; boolean(s.o, obj(cut_gem([((1, 0, .04), (cx + r, cy, top)), ((-1, 0, .04), (cx - r, cy, top)), ((0, 1, .04), (cx, cy + r, top)), ((0, -1, .04), (cx, cy - r, top)), ((0, 0, 1), (0, 0, top)), ((0, 0, -1), (0, 0, rim - .06))], kind='wick')), 'UNION')
    return s.tidy()

# the enemies' masks: metres, measured on the old ones (X = Unity's Z, -Y = its X, Z = its Y), so the pivot, the curve that lies on the
# head and the two eye openings are the old mask's own
MASK = [(0, 14, (0, -.1335, .10)), (30, 13, (.110, -.0965, .10)), (47, 9, (.200, -.033, .10)), (0, 44, (0, -.1115, .178)), (31, 42, (.110, -.079, .186)), (47, 40, (.200, -.021, .176))]
RIM = [(0, .183), (.045, .190), (.080, .211), (.118, .2171), (.165, .209), (.208, .183), (.240, .142), (.2525, .098), (.243, .050), (.212, .012), (.170, -.012), (.118, -.018), (.082, -.004), (.074, -.034)]
class Mask:
    def __init__(s, broken=None, thick=.0135):
        planes = [(direction(az, el), Vector(p)) for az, el, p in MASK] + [(direction(-az, el), Vector((-p[0], p[1], p[2]))) for az, el, p in MASK if az]; s.planes = planes
        rim = RIM + [(-x, z) for x, z in reversed(RIM[1:])]
        o = obj(cut_gem(planes + [((0, 1, 0), (0, .06, 0))])); boolean(o, prism(rim, -.4, .3, 'bone'), 'INTERSECT')
        if broken: boolean(o, prism(broken, -.4, .3, 'raw'), 'INTERSECT')
        tidy(o); bm = bmesh.new(); bm.from_mesh(o.data)
        front = lambda f: any((f.normal - n).length < .02 for n, _ in planes); raw = lambda e: any(f.material_index == K['raw'] for f in e.link_faces)
        bevel(bm, .0075, lambda e: any(front(f) for f in e.link_faces) and not raw(e)); bm.to_mesh(o.data); bm.free()
        boolean(o, obj(cut_gem([(n, p - n * thick) for n, p in planes] + [((0, 1, 0), (0, .3, 0))], kind='inside'))); s.o = o
    def on(s, i, x, z): n, p = s.planes[i]; return Vector((x, p.y + (n.x * (x - p.x) + n.z * (z - p.z)) / -n.y, z))
    def cut(s, sides=(1, -1), nose=True, gaps=(-.0245, .0245)):
        n = len(MASK)
        for side in sides:
            i = 1 if side > 0 else n; o = ring(.0715, .0465, 14)
            boolean(s.o, hollow(o, s.planes[i][0], s.on(i, .1135 * side, .1075), [(-.02, grow(.005 + .02 * 1.2)), (.0045, same), (.07, same)], ['rim', 'wall'], 'wall'))
        if nose: boolean(s.o, hollow(heart(.0215, .0235), s.planes[0][0], s.on(0, 0, .043), [(-.03, same), (.05, same)], ['wall'], 'wall'))
        for x in gaps:
            w, h, f = .0052, .008, .0035; boolean(s.o, prism([(x - w - f, -.06), (x + w + f, -.06), (x + w + f, -.034), (x + w, -.029), (x + w, h - w), (x, h), (x - w, h - w), (x - w, -.029), (x - w - f, -.034)], -.4, .1, 'wall'))
        s.tidy = tidy(s.o, .4); return s
def mask(): return Mask().cut()
# the two broken ones: each half ends where the old one's did
def mask_left(): return Mask([(-.4, -.2), (.006, -.2), (.006, -.006), (-.016, .030), (-.008, .062), (-.026, .104), (-.019, .138), (-.050, .176), (-.060, .3), (-.4, .3)]).cut((-1,), False, (-.0245,))
def mask_right(): return Mask([(.4, -.2), (.4, .3), (-.046, .3), (-.044, .187), (-.030, .152), (-.036, .118), (-.012, .084), (-.016, .056), (.010, .022), (.004, -.002), (.030, -.034), (.030, -.2)]).cut((1,), False, ())

# ---- the playground's two: a broad head on two crossed bones, violet light in the sockets, and the two eyes (their own material slot)
GIANT = [(0, 5, (0, -.46, .40)), (45, -13, (.420, -.46, .44)), (92, -19, (.5, 0, .45)), (142, -16, (.41, .28, .44)), (180, -20, (0, .465, .44)),
         (49, 13, (.420, -.46, .44)), (91, 13, (.5, 0, .45)), (138, 14, (.41, .28, .44)), (180, 18, (0, .465, .44)),
         (0, 46, (0, -.43, .775)), (55, 46, (.375, -.30, .735)), (96, 50, (.410, .02, .735)), (142, 48, (.29, .28, .735)), (180, 50, (0, .385, .750)), (90, 80, (.17, 0, .905)),
         (62, -45, (.400, -.26, .185)), (95, -44, (.430, 0, .185)), (180, -42, (0, .40, .16)), (0, -52, (0, -.478, .125)), (0, -90, (0, 0, 0))]
def cleft(s):
    """The shallow valley over the crown."""
    top = max(p.z for n, p in s.planes if n.z > .9) + .03; return prism([(0, top - .095), (.16, top + .012), (.16, top + .3), (-.16, top + .3), (-.16, top + .012)], -1, 1, 'bone')
def bone(yaw, lift=0, detail=True):
    """One big bone, a flat cartoon one: its outline and a chamfer round the top. Metres, measured on the old giant's."""
    end = [(.74, .085), (.86, .205), (1.00, .195), (1.075, .080), (1.00, 0), (1.075, -.080), (1.00, -.195), (.86, -.205), (.74, -.085)] if detail else [(.72, .095), (.98, .215), (1.00, 0), (.98, -.215), (.72, -.095)]
    o = [(x, y) for x, y in end] + [(-x, -y) for x, y in end]; o = o[::-1] if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(o, o[1:] + o[:1])) < 0 else o
    bm = bmesh.new(); r = math.radians(yaw); m = lambda p, z: bm.verts.new((p[0] * math.cos(r) - p[1] * math.sin(r), .108 + p[0] * math.sin(r) + p[1] * math.cos(r), z + lift))
    rings = [[m(p, -.05) for p in o], [m(p, .155 if detail else .19) for p in o]] + ([[m(p, .205) for p in grow(-.045)(o)]] if detail else []); n = len(o)
    for a, b, kind in zip(rings, rings[1:], ('bone', 'edge')):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])).material_index = K[kind]
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(bm, 'bone')
def eyeball(s, x, z, r, inside, n=12, steps=(1, .72, .34)):
    """A glowing eye: half a flattened ball deep in the socket."""
    c = s.at(x, z) - s.n * inside; u = Vector((0, 0, 1)).cross(s.n).normalized(); v = s.n.cross(u); bm = bmesh.new()
    rings = [[bm.verts.new(c + s.n * (r * .62 * math.sqrt(1 - q * q)) + (u * math.cos(2 * math.pi * i / n) + v * math.sin(2 * math.pi * i / n)) * r * q) for i in range(n)] for q in steps]; t = bm.verts.new(c + s.n * r * .62)
    for a, b in zip(rings, rings[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    for i in range(n): bm.faces.new((rings[-1][i], rings[-1][(i + 1) % n], t))
    bm.faces.new(rings[0][::-1])
    for f in bm.faces: f.material_index = K['eye']
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return obj(bm, 'eye')
def join(o, others):
    bpy.ops.object.select_all(action='DESELECT')
    for x in [o] + others: x.select_set(True)
    bpy.context.view_layer.objects.active = o; bpy.ops.object.join(); return o
WIDE, HIGH, DEEP = 1.40, 1.1965, .775                                         # the old one's height and depth; broader than it was (1.16)
def giant():
    s = Skull(deep=1.17, tall=.94, width=.024, planes=GIANT, carve=cleft); s.jaw(half=.235, top=.24, back=-.10)
    for x in (-1, 1): s.eye(ring(.158, .150, 16), .212 * x, .388, deep=.20, rim=.020, lip=.014, narrow=.90)
    s.nose(z=.222, w=.062, h=.066, deep=.10).teeth(at=.080, h=.112).tidy(); join(s.o, [eyeball(s, x * .212, .398, .078, .205) for x in (-1, 1)])
    fit(s.o, (-WIDE / 2, -DEEP, 0), (WIDE / 2, DEEP, HIGH), 0); join(s.o, [bone(45), bone(135, .012)]); return s
def mini():
    s = Skull(deep=1.17, tall=.94, width=.030, planes=MINI, hidden=.20); s.jaw(half=.235, top=.24, back=-.10, width=.030)
    for x in (-1, 1): s.eye(ring(.158, .150, 8), .212 * x, .388, deep=.17, rim=.022, lip=.016)
    boolean(s.o, hollow([(0, .066), (-.054, -.056), (0, -.030), (.054, -.056)], s.n, s.at(0, .222), [(-.03, same), (.08, same)], ['nose'], 'cap'))
    for x in (-.080, .080): boolean(s.o, prism([(x - .018, -.05), (x + .018, -.05), (x + .018, .105), (x - .018, .105)], s.at(0, 0).y - .06, s.at(0, 0).y + .10, 'notch'))
    s.tidy(); join(s.o, [eyeball(s, x * .212, .396, .080, .172, 6, (1,)) for x in (-1, 1)])
    fit(s.o, (-WIDE / 2, -DEEP, 0), (WIDE / 2, DEEP, HIGH), 0); join(s.o, [bone(45, detail=False), bone(135, .012, False)]); return s
MINI = [q for q in GIANT if q[:2] not in ((180, 50), (142, -16), (90, 80))] + [(180, 88, (0, 0, .915))]
VIOLET = {'wall': 'violet_wall'}

# ---- the five pieces it breaks into: Chip cut by flat planes, each piece as big as the old one and around the old pivot
PIVOTS = [(.0757, .0624, .0286), (-.08009, .1051, .08766), (-.07376, .02104, -.04008), (-.06216, .17072, -.07072), (-.1841, .02197, .02664)]
CELLS = [((0.1189, 0.095, -0.0104), -0.00028), ((-0.1233, 0.1192, 0.1166), 0.00191), ((-0.0953, 0.0096, -0.0134), -0.00071), ((-0.0342, 0.1932, -0.1036), 0.00402), ((-0.1831, 0.009, 0.0594), -0.00223)]      # middle and pull
CHIP_BOX = ((-.21125, -.0618, -.170), (.17375, .2502, .170))
whole = None
def piece(i):
    """In metres and turned already: head, then the room nearer to this middle than to the others."""
    global whole
    if whole is None: whole = chip(hidden=.30, n=10, flare=0).o; whole.name = 'whole'; whole.hide_render = True; fit(whole, *unity_box(*CHIP_BOX), MINUS_X)
    class Piece: pass
    s = Piece(); s.o = copy(whole); a, wa = u2b(*CELLS[i][0]), CELLS[i][1]; planes = []
    for j, (c, wc) in enumerate(CELLS):
        if j != i: b = u2b(*c); d = b - a; planes.append((d, a + d * (.5 + (wa - wc) / (2 * d.length_squared))))
    boolean(s.o, obj(cut_gem(planes, size=2, kind='raw')), 'INTERSECT'); return s
def drops(i): return lambda: piece(i)

# name: builder, the colours it wears, how it is fitted (a box in Unity's mesh space, or a spot put on a point), which way it looks
def curse(): return candle()
def curse_big(): return candle(top=top_at(.37286), rim=top_at(.37286) - .128, radius=.205)
HAT = ((-.1175, -.0454, -.134), (.1450, .2066, .134))
MASKED = {'wall': 'inside'}; AS_IS = ('spot', 1, (0, 0, 0), (0, 0, 0))
WICK = ('spot', SIZE, (*CANDLE, 0), (.0155, -.0454, .0006))
MESHES = {
    'Castle_Skull_Stuffs': (stuffs, BLUE, HAT, PLUS_X), 'Castle_Skull_Chaos': (chaos, None, HAT, PLUS_X),
    'Castle_Skull_Chip': (chip, None, CHIP_BOX, MINUS_X), 'Castle_Skull_Grump': (grump, None, ((-.2123, -.0659, -.2125), (.2377, .2841, .2125)), MINUS_X),
    'Castle_Skull_Candle': (candle, None, WICK, PLUS_X), 'Castle_Skull_Curse': (curse, CURSE, WICK, PLUS_X), 'Castle_Skull_Curse_Big': (curse_big, CURSE, WICK, PLUS_X),
    'Castle_Skull_Giant': (giant, VIOLET, AS_IS, PLUS_Z), 'Castle_Skull_Mini': (mini, VIOLET, ('spot', .3549, (0, 0, 0), (0, 0, 0)), PLUS_Z),
    'Castle_Skull_Mask_000': (mask, MASKED, AS_IS, PLUS_X), 'Castle_Skull_Mask_002': (mask_left, MASKED, AS_IS, PLUS_X), 'Castle_Skull_Mask_003': (mask_right, MASKED, AS_IS, PLUS_X),
    'Castle_Skull_Neutral': (neutral, None, ((-.1335, -.0454, -.131), (.1610, .2006, .131)), PLUS_X),
    **{'Castle_Skull_Drop_%03d' % i: (drops(i), None, ('piece', i), MINUS_X) for i in range(5)}}

def dress():
    m = bpy.data.materials.get('Castle_Skulls_Mat')
    if m: return m
    m = bpy.data.materials.new('Castle_Skulls_Mat'); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Roughness'].default_value = .78
    for f, i in (('Castle_Skulls.png', 'Base Color'), ('Castle_Skulls_Glow.png', 'Emission Color')):
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(HERE, 'Textures', f)); nt.links.new(t.outputs[0], b.inputs[i])
    b.inputs['Emission Strength'].default_value = 1.2; return m
SLIME = os.path.join(HERE, '..', '..', '..', 'Assets', 'M_Textures', 'Flying_Slime', 'Giant_Slime_Base.png')
def eyes_dress():
    m = bpy.data.materials.get('Giant_Slime_Mat')
    if m: return m
    m = bpy.data.materials.new('Giant_Slime_Mat'); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.normpath(SLIME))
    nt.links.new(t.outputs[0], b.inputs['Base Color']); nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .6; return m
def one_material(o):
    eye = [KINDS[p.material_index] == 'eye' for p in o.data.polygons]
    o.data.materials.clear(); o.data.materials.append(dress())
    if any(eye): o.data.materials.append(eyes_dress())
    for p, e in zip(o.data.polygons, eye): p.material_index = int(e)
def make(name):
    build, colours, where, yaw = MESHES[name]; s = build(); o = s.o; o.name = o.data.name = name; a, b = box(o)
    if where[0] == 'piece':
        tidy(o, .3); lo, hi = unity_box(*CHIP_BOX); paint(o, colours, zlo=lo[2], zhi=lo[2] + (hi[2] - lo[2]) * .95 / .954, face=Vector((1, 0, 0))); o.data.transform(Matrix.Translation(-u2b(*PIVOTS[where[1]]))); o.data.update()
    else: paint(o, colours, violet=colours is VIOLET, zlo=a.z if colours is MASKED else 0, zhi=b.z if colours in (MASKED, VIOLET) else .95)
    if where[0] == 'piece': pass
    elif where[0] == 'spot': place(o, where[1], yaw, where[2], where[3])
    else: fit(o, *unity_box(*where), yaw)
    normals(o); one_material(o); a, b = box(o); a, b = b2u(a), b2u(b); lo, hi = [min(a[i], b[i]) for i in range(3)], [max(a[i], b[i]) for i in range(3)]
    print('##', name, state(o), 'unity min', [round(c, 4) for c in lo], 'max', [round(c, 4) for c in hi]); return o
def export(objs, path):
    os.makedirs(os.path.dirname(path), exist_ok=True); bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', use_mesh_modifiers=False, use_triangles=True, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)

def everything(only=()):
    made = [make(n) for n in MESHES if not only or n in only]
    if whole is not None: drop(whole)
    return made
if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); made = everything(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    if len(made) < len(MESHES): export(made, os.path.join(HERE, 'Export', 'Castle_Skulls_part.fbx')); sys.exit()
    export(made, os.path.join(HERE, 'Export', 'Castle_Skulls.fbx'))
    # the file to edit by hand: one row a group, every mesh around its own pivot
    rows = [('Stuffs', 'Chaos'), ('Chip', 'Grump', 'Neutral'), ('Candle', 'Curse', 'Curse_Big'), ('Mask_000', 'Mask_002', 'Mask_003'), ('Giant', 'Mini'), tuple('Drop_%03d' % i for i in range(5))]; y = 0
    for r in rows:
        step = 2.4 if 'Giant' in r else .7
        for i, n in enumerate(r): bpy.data.objects['Castle_Skull_' + n].location = (i * step, y, 0)
        y += 1.6 if 'Mask_000' in r or 'Giant' in r else .7
    bpy.context.preferences.filepaths.save_version = 0; path = os.path.join(HERE, 'Castle_Skulls.blend'); bpy.ops.wm.save_as_mainfile(filepath=path); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile()
    print('## saved', len(made), 'meshes, triangles', sum(count(o) for o in made))

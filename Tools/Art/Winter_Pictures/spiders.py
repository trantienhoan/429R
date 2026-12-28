"""Winter specimen card, step 1: the four spiders from above, on nothing.
  blender -b --factory-startup -P spiders.py            writes Spiders.blend and render/Spider_1..4.png (1024, see-through)
I and the bodies of II and III are the game's own spider (Spider_Smol, Blender/Spider_Enemy_NEW.blend, read only), IV is the game's own
Christmas spider (Models/Bugs/Spider_Snow.fbx) with its holly. Only the snow plates and the ice of II and III are made here: the
spider's own back, puffed up a little, cut into plates round the points of PLATES."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from parts import *
import bmesh, random
OUT = os.path.join(HERE, 'render'); os.makedirs(OUT, exist_ok=True); PX = int(os.environ.get('PX', 1024))
bpy.ops.wm.read_factory_settings(use_empty=True); S = eevee(32, PX); S.render.film_transparent = True

# ---- the models
with bpy.data.libraries.load(os.path.join(A, 'Blender/Spider_Enemy_NEW.blend')) as (src, dst): dst.objects = ['Spider_Smol']
old = bpy.data.objects['Spider_Smol']; S.collection.objects.link(old); old.parent = None
for m in list(old.modifiers): old.modifiers.remove(m)
old.matrix_world = Matrix(); old.name = 'Spider I'; wear(old, painted('Spider (the game\'s)', 'M_Textures/Spider_Smol/Spider_Enemy_Base_Color.png', .75, .28))
new = fbx('Themes/Christmas/Models/Bugs/Spider_Snow.fbx')['Spider_Snow']; new.name = 'Spider IV'
wear(new, painted('Christmas spider (the game\'s)', PNG['spider'], .8, .12), painted('Christmas spider\'s face', PNG['spider_faces'], .8, .5, True, (float(os.environ.get('FACE', .5)), 0)))
if True:                                                               # the drawing upside down on his bent head: his glare then faces whoever looks at the card
    u = new.data.uv_layers[0].data
    for p in new.data.polygons:
        if p.material_index == 1:
            for l in p.loop_indices: u[l].uv.y = 1.75 - u[l].uv.y
# pinned flat: his head is bent up, so that the drawn face is seen from above (as the old spiders' eyes are)
gi = {g.index: g.name for g in new.vertex_groups}; at = Vector((0, -.045, .215)); turn = Matrix.Translation(at + Vector((0, -.012, .02))) @ Matrix.Rotation(math.radians(-58), 4, 'X') @ Matrix.Translation(-at)
for v in new.data.vertices:
    if v.groups and gi[max(v.groups, key=lambda g: g.weight).group].split('.')[0].split('_0')[0] in ('Head', 'Jaw', 'Jaw_Fang', 'Eye') and v.co.y < .06: v.co = turn @ v.co


def snow_mat(name, dark, mid, light, glow):
    """Flat facets: the colour comes from the way a facet looks, as on the game's own snow bugs."""
    m = bpy.data.materials.new(name); t, b = nodes_of(m); g = t.nodes.new('ShaderNodeNewGeometry'); d = t.nodes.new('ShaderNodeVectorMath'); d.operation = 'DOT_PRODUCT'
    d.inputs[1].default_value = Vector((.26, -.22, .94)).normalized(); r = t.nodes.new('ShaderNodeValToRGB'); e = r.color_ramp.elements
    e[0].position = .30; e[0].color = (*dark, 1); e[1].position = .98; e[1].color = (*light, 1); k = e.new(.72); k.color = (*mid, 1)
    t.links.new(g.outputs['True Normal'], d.inputs[0]); t.links.new(d.outputs['Value'], r.inputs[0]); t.links.new(r.outputs[0], b.inputs['Base Color']); t.links.new(r.outputs[0], b.inputs['Emission Color'])
    b.inputs['Emission Strength'].default_value = glow; b.inputs['Roughness'].default_value = .8; return m


SNOW = snow_mat('Snow plate', (.22, .23, .58), (.62, .68, .97), (.93, .96, 1), .14)
ICE = snow_mat('Ice', (.08, .32, .62), (.27, .64, .90), (.78, .96, 1), .22)

# ---- the back: only the abdomen's own upper faces, a little puffed up
back = bmesh.new(); back.from_mesh(old.data); back.normal_update()
seen = {}; parts = []                                                  # the loose part with the most volume is the abdomen
for f in back.faces:
    if f in seen: continue
    st, part = [f], []; seen[f] = 1
    while st:
        x = st.pop(); part.append(x)
        for e in x.edges:
            for y in e.link_faces:
                if y not in seen: seen[y] = 1; st.append(y)
    parts.append(part)
def reach(p): v = [q.co for f in p for q in f.verts]; return max(a.y for a in v) - min(a.y for a in v)
belly = max(parts, key=reach); keep = set(belly)
bmesh.ops.delete(back, geom=[f for f in back.faces if f not in keep], context='FACES')
bmesh.ops.remove_doubles(back, verts=back.verts, dist=1e-4); bmesh.ops.triangulate(back, faces=back.faces)
print('BACK', len(back.faces), [round(min(v.co[i] for v in back.verts), 3) for i in range(3)], [round(max(v.co[i] for v in back.verts), 3) for i in range(3)])


def plates(name, seeds, use, gap=.006, up=.022, grow=.004, seed=1, mat=None):
    """The back cut into the cells round seeds (x, y seen from above); only the cells in use become plates: a slab with a slanted rim."""
    rnd = random.Random(seed); out = bmesh.new()
    for i in use:
        c = Vector((*seeds[i], 0)); b = back.copy()
        for j, q in enumerate(seeds):
            if j == i: continue
            q = Vector((*q, 0)); n = (q - c).normalized(); p = (c + q) / 2 - n * gap
            bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=p, plane_no=n, clear_outer=True)
        bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], plane_co=(0, 0, .24), plane_no=(0, 0, -1), clear_outer=True)
        b.normal_update(); bmesh.ops.delete(b, geom=[f for f in b.faces if f.normal.z < .02], context='FACES')
        if not b.faces: b.free(); continue
        # one flat-ish stone instead of the spider's own small faces: the rim and a raised, smaller top
        bmesh.ops.remove_doubles(b, verts=b.verts, dist=.004); b.normal_update()
        rim = [e for e in b.edges if e.is_boundary]; loops = {}
        for e in rim:
            for v in e.verts: loops.setdefault(v, []).append(e)
        start = max(loops, key=lambda v: v.co.y); ring = [start]; e = loops[start][0]
        while True:
            v = e.other_vert(ring[-1])
            if v is start or len(ring) > 200: break
            ring.append(v); nx = [q for q in loops[v] if q is not e]
            if not nx: break
            e = nx[0]
        pts = [v.co.copy() for v in ring]; nrm = sum((f.normal * f.calc_area() for f in b.faces), Vector()).normalized(); mid = sum(pts, Vector()) / len(pts)
        # drop points that lie on a straight run
        pts = [p for k, p in enumerate(pts) if (p - pts[k - 1]).length > .012 and abs((p - pts[k - 1]).normalized().dot((pts[(k + 1) % len(pts)] - p).normalized())) < .985] or pts
        if len(pts) < 3: b.free(); continue
        tall = up * rnd.uniform(.8, 1.35)
        lo = [out.verts.new(p + nrm * grow - nrm * .012) for p in pts]
        m1 = [out.verts.new(p + (p - mid) * .02 + nrm * (grow + tall * .55)) for p in pts]
        tp = [out.verts.new(mid + (p - mid) * rnd.uniform(.62, .74) + nrm * (grow + tall + max(0, (mid - p).dot(nrm)) * .3)) for p in pts]
        peak = out.verts.new(mid + nrm * (grow + tall * 1.25 + max((p - mid).dot(nrm) for p in pts) * .8) + Vector((rnd.uniform(-.012, .012), rnd.uniform(-.012, .012), 0)))
        n = len(pts)
        for k in range(n):
            q = (k + 1) % n
            for a, d in ((lo, m1), (m1, tp)): out.faces.new((a[k], a[q], d[q], d[k]))
            out.faces.new((tp[k], tp[q], peak))
        b.free()
    bmesh.ops.recalc_face_normals(out, faces=out.faces); me = bpy.data.meshes.new(name); out.to_mesh(me); out.free(); me.materials.append(mat or SNOW)
    o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o


def lumps(name, spots, mat, seed=3, sides=6):
    """Small faceted lumps: (x, y, z, radius, height)."""
    rnd = random.Random(seed); b = bmesh.new()
    for x, y, z, r, h in spots:
        ring = [Vector((x + math.cos(a) * r * rnd.uniform(.85, 1.12), y + math.sin(a) * r * rnd.uniform(.85, 1.12), z)) for a in [k * 2 * math.pi / sides + rnd.random() * .5 for k in range(sides)]]
        lo = [b.verts.new(p) for p in ring]; hi = [b.verts.new(Vector((x, y, z)) + (p - Vector((x, y, z))) * .62 + Vector((0, 0, h * rnd.uniform(.75, 1)))) for p in ring]; t = b.verts.new((x, y, z + h * 1.15))
        for k in range(sides): q = (k + 1) % sides; b.faces.new((lo[k], lo[q], hi[q], hi[k])); b.faces.new((hi[k], hi[q], t))
    bmesh.ops.recalc_face_normals(b, faces=b.faces); me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); me.materials.append(mat); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o


def shards(name, spots, seed=5):
    """Ice needles lying on the back: (x, y, z, length, width, angle seen from above, lift)."""
    b = bmesh.new()
    for x, y, z, l, w, a, up in spots:
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), up)).normalized(); s = d.cross(Vector((0, 0, 1))).normalized(); u = s.cross(d); c = Vector((x, y, z))
        r0 = [b.verts.new(c + (s * math.cos(t) + u * math.sin(t)) * w * .6) for t in [k * 2 * math.pi / 5 for k in range(5)]]; r1 = [b.verts.new(c + d * l * .45 + (s * math.cos(t) + u * math.sin(t)) * w) for t in [k * 2 * math.pi / 5 for k in range(5)]]; t = b.verts.new(c + d * l)
        for k in range(5): q = (k + 1) % 5; b.faces.new((r0[k], r0[q], r1[q], r1[k])); b.faces.new((r1[k], r1[q], t))
        b.faces.new(r0[::-1])
    bmesh.ops.recalc_face_normals(b, faces=b.faces); me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); me.materials.append(ICE); o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o


# ---- where the plates sit: from above, x to the spider's left, y to its rear. The first two only keep the others off his head
PLATES = [(0, -.05), (0, .045), (-.075, .115), (.075, .11), (0, .155), (-.15, .18), (.15, .175), (-.075, .215), (.08, .205), (.005, .25), (-.185, .275), (.185, .265), (-.105, .30), (.105, .29), (0, .335), (-.17, .37), (.17, .36), (-.075, .385), (.08, .38),
          (-.135, .45), (.135, .445), (0, .425), (-.065, .485), (.065, .485), (0, .54)]
p2 = plates('Snow II', PLATES, (3, 6, 8, 11, 12, 19), up=.017, seed=4); q2 = plates('Ice II', PLATES, (13, 15), up=.010, seed=6, mat=ICE)
p3 = plates('Snow III', PLATES, [i for i in range(2, len(PLATES)) if i not in (17, 20, 10, 23)], up=.020, seed=9); q3 = plates('Ice III', PLATES, (20, 10), up=.012, seed=2, mat=ICE)
top = lambda x, y: (lambda h: h[1].z if h[0] else .3)(old.ray_cast(Vector((x, y, 2)), Vector((0, 0, -1))))
i2 = shards('Needles II', [(x, y, top(x, y) + .002, l, w, a, .12) for x, y, l, w, a in ((-.115, .325, .085, .016, 108), (-.09, .33, .062, .013, 78), (.17, .30, .080, .015, 95), (.145, .31, .055, .012, 120), (.055, .235, .055, .012, 105))])
spot = lambda pts, r, h: [(x, y, top(x, y) - .003, r * k, h * k) for x, y, k in pts]
f2 = lumps('Flakes II', spot([(.10, .47, 1), (-.02, .02, 1.0), (.14, .40, .8), (-.03, .53, .9), (-.17, .20, 1)], .018, .012), SNOW)
s3 = lumps('Head snow III', spot([(-.040, -.008, .95), (.040, -.012, .9), (.002, -.030, .9), (-.024, .026, 1), (.027, .024, 1.05), (.001, .060, 1.1)], .030, .018), SNOW, 8, 7)


def sleeves(name, spans, fat=.007):
    """Snow frozen round the legs: the legs' own faces, a little fatter, between two distances from the middle."""
    b = bmesh.new(); b.from_mesh(old.data); b.normal_update()
    bmesh.ops.delete(b, geom=[f for f in b.faces if not any(lo < abs(f.calc_center_median().x) < hi and y0 < f.calc_center_median().y < y1 and f.calc_center_median().z > .05 for lo, hi, y0, y1 in spans)], context='FACES')
    bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-4); b.normal_update()
    for v in b.verts: v.co += v.normal * fat
    me = bpy.data.meshes.new(name); b.to_mesh(me); b.free(); me.materials.append(SNOW)
    for p in me.polygons: p.use_smooth = False
    o = bpy.data.objects.new(name, me); S.collection.objects.link(o); return o
k3 = sleeves('Leg snow III', ((.205, .30, -.13, .02 - .045), (.10, .155, -.13, .02 - .045), (.215, .30, -.025, .05), (.11, .17, -.025, .05), (.235, .32, .05, .2)))
i3 = shards('Needles III', [(x, y, top(x, y), l, w, a, .06) for x, y, l, w, a in ((-.165, .475, .075, .016, 128), (.165, .47, .075, .016, 52), (-.225, .30, .055, .015, 172), (.225, .30, .055, .015, 8))])

# ---- the Christmas spider's holly (Xmas look: two leaves and three berries on top of the snowball)
LEAF = flat('Holly leaf', (.07, .30, .045), .7); BERRY = flat('Holly berry', (.62, .02, .03), .45)
def holly(at, k=1.):
    b = bmesh.new()
    for a in (-32, 212):
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0)); s = Vector((-d.y, d.x, 0)); L, W = .125 * k, .040 * k
        out = [(0, 0), (.18, .55), (.30, .95), (.42, .62), (.58, 1.0), (.70, .58), (.84, .72), (1, 0)]; q = lambda t, w, z: b.verts.new(Vector(at) + d * t * L + s * w * W + Vector((0, 0, z)))
        mid = [q(t, 0, .012 + .02 * math.sin(t * 3)) for t, w in out]
        for sg in (1, -1):
            e = [mid[0]] + [q(t, w * sg, .002 + .016 * math.sin(t * 3)) for t, w in out[1:-1]] + [mid[-1]]
            for i in range(len(out) - 1): v = list(dict.fromkeys((mid[i], mid[i + 1], e[i + 1], e[i]))); len(v) > 2 and b.faces.new(v)
    me = bpy.data.meshes.new('Holly'); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(me); b.free(); me.materials.append(LEAF); o = bpy.data.objects.new('Holly IV', me); S.collection.objects.link(o); B = [o]
    for x, y in ((-.021, .006), (.021, .006), (0, -.026)):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=.0215 * k, location=Vector(at) + Vector((x * k, y * k, .024))); o = bpy.context.object; o.name = 'Berry IV'; wear(o, BERRY); B.append(o)
    return B
hz = max(v.co.z for v in new.data.vertices); hv = holly((0, .315, hz + .003))

# ---- light and camera: straight from above, head up, as the old card's
world((.55, .60, .85), .55); lamp('SUN', 'Key', (1.0, -.8, 1), (0, 0, 0), 2.1, (1, .97, .9), .12); lamp('SUN', 'Fill', (-1, .4, .5), (0, 0, 0), .4, (.7, .8, 1), .3)
cam = camera((0, .2076, 6), (0, .2076, 0), ortho=.86); cam.rotation_euler = (0, 0, math.pi)
STAGE = {1: [old], 2: [old, p2, q2, i2, f2], 3: [old, p3, q3, s3, i3], 4: [new] + hv}
bpy.data.orphans_purge(do_recursive=True); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Spiders.blend'))
every = [o for o in S.objects if o.type == 'MESH']
for n, show in STAGE.items():
    if os.environ.get('ONLY') and str(n) not in os.environ['ONLY']: continue
    for o in every: o.hide_render = o not in show
    shoot(os.path.join(OUT, f'Spider_{n}.png'))

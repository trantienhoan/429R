"""Shared helpers of the 429 re-skin: load a game FBX as clean meshes, rasterise its UVs, colour ramps, render."""
import bpy, bmesh, math, os, sys
import numpy as np
from mathutils import Vector, Matrix
A = 'K:/Repository/429R/Assets/'
JOB = 'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/'
exec(open(r"K:/Repository/429R/.claude/skills/blender-429r/scripts/uvpaint.py", encoding="utf-8").read(), globals())
PAL = dict(Night='11162F', Socket='261936', Plum='493362', Cocoa='613839', Chestnut='A65A33', Amber='FFAE25', Pumpkin='F47819',
           Sienna='A63D20', Frost='EDF5FF', Ice='C0D7F4', Periwinkle='8585C4', Berry='C52847', Petrol='125357', Pine='126349',
           Gold='FFCA4E', Violet='8754D6', Danger='FF40AE', Core='FFF2CB', Sky='44C7F7', Slate='55688F', Lime='9AD93D')
def C(h):
    h = PAL.get(h, h).lstrip('#'); return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
def L(a, b, k): return a + (b - a) * np.asarray(k, np.float32)[..., None]
def S(e0, e1, x): k = np.clip((np.asarray(x) - e0) / (e1 - e0), 0, 1); return k * k * (3 - 2 * k)
def ramp(t, *stops):
    """Soft gradient through colours: ramp(t, (0, dark), (.5, mid), (1, light))."""
    t = np.asarray(t, np.float32); out = np.repeat(stops[0][1][None], len(t), 0)
    for (a, ca), (b, cb) in zip(stops, stops[1:]): out = np.where((t >= a)[:, None], L(ca, cb, S(a, b, t)), out)
    return out
def load(fbx, names=None, one=False):
    """The FBX's meshes as clean, unrigged copies in world space (rest pose). Vertex groups, UVs, slots and names stay."""
    b = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=A + fbx, use_anim=False)
    new = [o for o in bpy.data.objects if o not in b]; out = []
    for o in new:
        if o.type != 'MESH': continue
        n = o.name.split('.0')[0] if o.name[-4:-3] == '.' and o.name[-3:].isdigit() and names and o.name not in names else o.name
        if names and n not in names: continue
        me = o.data.copy(); me.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        c = bpy.data.objects.new(n, me); [c.vertex_groups.new(name=g.name) for g in o.vertex_groups]; c['src'] = n; c['fbx'] = fbx; out.append(c)
    for o in new: bpy.data.objects.remove(o)
    for c in out: c.name = c.data.name = c['src']; bpy.context.scene.collection.objects.link(c)
    return out
def load_asset(path, only=None):
    """A mesh Unity saved as a .asset (built in the Editor): same axes as the FBX files."""
    import re, struct
    t = open(A + path, encoding='utf-8').read()
    if only: t = next(d for d in t.split('\n--- !u!') if '\n  m_Name: ' + only + '\n' in d)
    subs = [(int(a), int(b)) for a, b in re.findall(r"firstByte: (\d+)\s+indexCount: (\d+)", t)]; ib = bytes.fromhex(re.search(r"m_IndexBuffer: ([0-9a-f]+)", t).group(1)); n = int(re.search(r"m_VertexCount: (\d+)", t).group(1)); vb = bytes.fromhex(re.search(r"_typelessdata: ([0-9a-f]+)", t).group(1)); st = len(vb) // n
    ch = re.findall(r"- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)", t.split('m_Channels:')[1]); uo = int(ch[4][1]); V = []; U = []; seen = {}; rem = []
    for i in range(n):
        x, y, z = struct.unpack_from('<3f', vb, i * st); k = (round(x, 5), round(y, 5), round(z, 5))
        if k not in seen: seen[k] = len(V); V.append((-x, -z, y))
        rem.append(seen[k]); U.append(struct.unpack_from('<2f' if ch[4][2] == '0' else '<2e', vb, i * st + uo))
    F = []; M = []; UL = []
    for m, (a, c) in enumerate(subs):
        ix = struct.unpack_from('<%dH' % c, ib, a)
        for i in range(0, c, 3):
            f = (ix[i], ix[i + 2], ix[i + 1])
            if len({rem[q] for q in f}) == 3: F.append([rem[q] for q in f]); M.append(m); UL += [U[q] for q in f]
    nm = only or os.path.basename(path)[:-6]; me = bpy.data.meshes.new(nm); me.from_pydata(V, [], F); ul = me.uv_layers.new(name='UVMap'); me.validate(); [setattr(d, 'uv', u) for d, u in zip(ul.data, UL)]
    for i in range(len(subs)): me.materials.append(bpy.data.materials.new(f'{nm}_{i}'))
    for p, m in zip(me.polygons, M): p.material_index = m
    me.update(); o = bpy.data.objects.new(nm, me); o['src'] = nm; o['fbx'] = path + ('#' + only if only else ''); bpy.context.scene.collection.objects.link(o); return [o]
def loose_parts(me):
    par = list(range(len(me.vertices)))
    def f(a):
        while par[a] != a: par[a] = par[par[a]]; a = par[a]
        return a
    for e in me.edges:
        a, b = f(e.vertices[0]), f(e.vertices[1])
        if a != b: par[a] = b
    r = {}; ids = np.array([r.setdefault(f(p.vertices[0]), len(r)) for p in me.polygons]); return ids
def face_bone(ob):
    gn = {g.index: g.name for g in ob.vertex_groups}; out = []
    for p in ob.data.polygons:
        a = {}
        for v in p.vertices:
            for g in ob.data.vertices[v].groups: a[g.group] = a.get(g.group, 0) + g.weight
        out.append(gn[max(a, key=a.get)] if a else '')
    return np.array(out)
class Bake:
    """What each texel of the UV layout shows: pos, ns (smooth normal), nf (face normal), face, obj. Flat arrays of the used texels."""
    def __init__(s, obs, N, layer=None):
        import hashlib
        key = JOB + 'cache/' + hashlib.md5(repr([(o['fbx'], o['src'], len(o.data.vertices), layer, N, [round(x, 4) for x in np.array([v.co for v in o.data.vertices]).sum(0)], [round(float(x), 4) for x in np.array([d.uv for d in (o.data.uv_layers[layer] if layer else o.data.uv_layers[0]).data]).sum(0)]) for o in obs]).encode()).hexdigest() + '.npz'
        s.N = N; s.obs = obs
        if os.path.exists(key):
            d = np.load(key); s.mask = d['mask']; s.clash = d['clash']; s.P, s.ns, s.nf, s.ob, s.fa = (d[k] for k in ('P', 'ns', 'nf', 'ob', 'fa')); s.src = d['src']; s.dst = d['dst']; s.names(); return
        z = lambda *k, t=np.float32: np.zeros((N, N) + k, t)
        s.mask = z(t=bool); s.OB = z(t=np.int16) - 1; s.FA = z(t=np.int32) - 1; s.P3 = z(3); s.NS = z(3); s.NF = z(3); s.clash = z(t=bool)
        for k, o in enumerate(obs):
            me = o.data; ul = me.uv_layers[layer] if layer else me.uv_layers[0]; me.calc_loop_triangles()
            uv = np.array([d.uv for d in ul.data], np.float32); co = np.array([v.co for v in me.vertices], np.float32); vn = np.array([v.normal for v in me.vertices], np.float32)
            for t in me.loop_triangles:
                u = uv[list(t.loops)]; f = np.floor(u.min(0) + 1e-4); f = f * (np.abs(f) > 0); h = raster(u - f, N, N)
                if h is None: continue
                r, c, w = h; v = list(t.vertices); p = w @ co[v]
                old = s.mask[r, c] & (s.OB[r, c] == k); q = s.P3[r, c].copy(); q[:, 0] = np.abs(q[:, 0]); qq = p.copy(); qq[:, 0] = np.abs(qq[:, 0])
                s.clash[r[old], c[old]] |= np.linalg.norm(q - qq, axis=1)[old] > .01
                s.mask[r, c] = True; s.OB[r, c] = k; s.FA[r, c] = t.polygon_index; s.P3[r, c] = p
                n = w @ vn[v]; s.NS[r, c] = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6); s.NF[r, c] = me.polygons[t.polygon_index].normal
        m = s.mask; s.P = s.P3[m]; s.ns = s.NS[m]; s.nf = s.NF[m]; s.ob = s.OB[m]; s.fa = s.FA[m]; s.n = len(s.P)
        idx = np.full((N, N), -1, np.int64); idx[m] = np.arange(s.n); have = m.copy()
        for _ in range(10):
            for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)):
                r = np.roll(idx, st, ax); q = (~have) & (r >= 0); idx[q] = r[q]; have |= q
        g = have & ~m; s.dst = np.flatnonzero(g); s.src = idx[g]
        np.savez(key, mask=m, clash=s.clash, P=s.P, ns=s.ns, nf=s.nf, ob=s.ob, fa=s.fa, src=s.src, dst=s.dst); s.names()
    def names(s):
        obs = s.obs; s.n = len(s.P); yy, xx = np.nonzero(s.mask); s.uvpx = np.stack([xx + .5, yy + .5], 1).astype(np.float32) / s.N
        s.bone = np.full(s.n, '', object); s.part = np.zeros(s.n, int)
        s.partinfo = []
        for k, o in enumerate(obs):
            q = s.ob == k
            if o.vertex_groups: s.bone[q] = face_bone(o)[s.fa[q]]
            lp = loose_parts(o.data); s.part[q] = lp[s.fa[q]]
    def tone(s, facet=.55, up=(0, -.30, .95)):
        """0 (turned down) .. 1 (turned up): soft shape light, partly per flat face, so the low-poly shape reads."""
        u = np.array(up, np.float32); u /= np.linalg.norm(u); return .5 + .5 * ((s.nf * facet + s.ns * (1 - facet)) @ u)
    def image(s, name, cols, path, grow=10, bg=None, data=False):
        """Writes the texel colours to a PNG and returns the Blender image (reads that file)."""
        a = np.zeros((s.N, s.N, 4), np.float32); a[..., 3] = 1
        if bg is not None: a[..., :3] = bg
        cols = np.clip(cols, 0, 1); a[s.mask, :3] = cols; a.reshape(-1, 4)[s.dst, :3] = cols[s.src]
        old = bpy.data.images.get(name)
        if old: bpy.data.images.remove(old)
        im = bpy.data.images.new(name, s.N, s.N, alpha=False); im.pixels.foreach_set(a.ravel()); im.filepath_raw = path; im.file_format = 'PNG'; im.save()
        bpy.data.images.remove(im); im = bpy.data.images.load(path); im.name = name; return im
def material(name, img=None, glow=None, strength=1.0, rough=.6, color=None, layer=None):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    o = nt.nodes.new('ShaderNodeOutputMaterial'); o.location = (400, 0); b = nt.nodes.new('ShaderNodeBsdfPrincipled'); b.location = (100, 0); nt.links.new(b.outputs[0], o.inputs[0])
    b.inputs['Roughness'].default_value = rough; uvn = None
    if layer: uvn = nt.nodes.new('ShaderNodeUVMap'); uvn.uv_map = layer; uvn.location = (-600, 0)
    if color is not None: b.inputs['Base Color'].default_value = tuple(float(x) for x in color[:3]) + (1,)
    for im, sock, y in ((img, 'Base Color', 100), (glow, 'Emission Color', -250)):
        if im is None: continue
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; t.location = (-300, y); nt.links.new(t.outputs[0], b.inputs[sock])
        if uvn: nt.links.new(uvn.outputs[0], t.inputs[0])
        if sock[0] == 'E': b.inputs['Emission Strength'].default_value = strength
        else: t.select = True; nt.nodes.active = t
    return m
def tex(path, name=None):
    p = path if ':' in path else A + path; im = bpy.data.images.load(p, check_existing=True)
    if name: im.name = name
    return im
def stage(night=True):
    sc = bpy.context.scene; r = sc.render
    try: r.engine = 'BLENDER_EEVEE'
    except TypeError: r.engine = 'BLENDER_EEVEE_NEXT'
    sc.view_settings.view_transform = 'Standard'; w = bpy.data.worlds.get('Night') or bpy.data.worlds.new('Night'); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.32, .34, .5, 1); bg.inputs[1].default_value = .7
    try: sc.eevee.taa_render_samples = 24
    except Exception: pass
    for n, e, rot, col in (('Sun key', 2.3, (48, 0, 28), (1, .95, .88)), ('Sun rim', 1.2, (-60, 0, -150), (.7, .75, 1))):
        l = bpy.data.lights.new(n, 'SUN'); l.energy = e; l.color = col; o = bpy.data.objects.new(n, l); o.rotation_euler = [math.radians(a) for a in rot]; sc.collection.objects.link(o)
def shot(path, center, width, az=0, el=8, res=(1600, 900), film=True, scale=None):
    sc = bpy.context.scene; c = bpy.data.objects.get('ShotCam')
    if not c: c = bpy.data.objects.new('ShotCam', bpy.data.cameras.new('ShotCam')); sc.collection.objects.link(c)
    c.data.type = 'ORTHO'; c.data.ortho_scale = width; a, e = math.radians(az), math.radians(el); d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    c.location = Vector(center) + d * 30; c.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); c.data.clip_end = 100; sc.camera = c
    r = sc.render; r.resolution_x, r.resolution_y = res; r.image_settings.file_format = 'JPEG' if path.endswith('jpg') else 'PNG'; r.filepath = path; bpy.ops.render.render(write_still=True)
def place(ob, mat, loc, scale=1, rot=0, name=None, coll=None):
    """A copy that shares the mesh (edit one, all change) and wears its own material."""
    n = bpy.data.objects.new(name or ob.name, ob.data); (coll or bpy.context.scene.collection).objects.link(n)
    for g in ob.vertex_groups: n.vertex_groups.new(name=g.name) if g.name not in n.vertex_groups else None
    ms = mat if isinstance(mat, (list, tuple)) else [mat] * max(1, len(ob.data.materials))
    if not ob.data.materials: ob.data.materials.append(None)
    for i, s in enumerate(n.material_slots): s.link = 'OBJECT'; s.material = ms[min(i, len(ms) - 1)]
    n.location = loc; n.scale = (scale,) * 3; n.rotation_euler = (0, 0, math.radians(rot)); return n

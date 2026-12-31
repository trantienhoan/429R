"""The hanging silk sacs (headboards, room corners, nests) and the bits that fly off a swatted web shot, 31 December 2026.
Made out of the finished Web_Cocoon.fbx: the same wound bands and the same picture (Web_Silk.png), pulled into the old grey
sacs' drop. The old Lair_Egg_Sac*.fbx are only read, for their places and sizes.

    blender -b --python Tools/Art/Web_Balls/sacs.py -- <folder for the FBX files>

Web_Sac.fbx          the sac alone, in the place of Lair_Egg_Sac
Web_Sac_Cluster.fbx  three of them on their few threads, in the place of Lair_Egg_Sac_Cluster
Web_Shred.fbx        one short curled strip of a band (the particles of Silk_Shreds)"""
import bpy, bmesh, sys, os, math, numpy as np
from mathutils import Vector as V, Matrix
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..', '..'); OUT = sys.argv[sys.argv.index('--') + 1]
LIGHT = (0.33, 0.205)          # a plain light spot of the picture, for the threads


def load(path):
    had = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, path)); o = next(o for o in bpy.data.objects if o not in had and o.type == 'MESH')
    bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); bpy.data.objects.remove(o); return bm


def parts(bm):
    seen, out = set(), []
    for v in bm.verts:
        if v in seen: continue
        st = [v]; seen.add(v); c = []
        while st:
            q = st.pop(); c.append(q)
            for e in q.link_edges:
                w = e.other_vert(q)
                if w not in seen: seen.add(w); st.append(w)
        out.append(c)
    return out


def box(vs): P = np.array([v.co for v in vs]); return P.min(0), P.max(0)


def drop(turn, lo, hi):
    """The cocoon as a drop that fills this box, its opening turned this way (degrees, about the thread)."""
    bm = load('Assets/Models/Web_Balls/Web_Cocoon.fbx'); a, b = box(bm.verts); mid, half = (a + b) / 2, (b - a) / 2; want, size = (lo + hi) / 2, (hi - lo) / 2; r = Matrix.Rotation(math.radians(turn), 3, 'Z')
    for v in bm.verts:
        p = r @ V((np.array(v.co) - mid) / half.max()); z = max(-1.0, min(1.0, p.z * half.max() / half[2]))
        # Round and heavy below, drawn to a point where it hangs.
        slim = 1.0 if z < -0.1 else 1 - 0.86 * ((z + 0.1) / 1.1) ** 1.55
        up = z if z < 0 else z ** 1.12
        v.co = V((want[0] + p.x * slim * size[0], want[1] + p.y * slim * size[1], want[2] - size[2] * 0.02 + up * size[2] * 0.98))
    return bm


def put(bm, name):
    bm.normal_update(); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def save(o, name):
    o.name = o.data.name = name
    m = bpy.data.materials.get('Web_Silk') or bpy.data.materials.new('Web_Silk'); o.data.materials.clear(); o.data.materials.append(m)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; a, b = box(o.data.vertices)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, object_types={'MESH'}, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
    o.data.calc_loop_triangles(); print('MADE', name, len(o.data.loop_triangles), 'triangles', a.round(3), b.round(3))


bpy.ops.wm.read_factory_settings(use_empty=True)
old = load('Assets/Models/Lair/Lair_Egg_Sac.fbx'); lo, hi = box(old.verts); old.free(); print('OLD SAC', lo.round(3), hi.round(3)); save(put(drop(0, lo, hi), 'Web_Sac'), 'Web_Sac')

# ---- the cluster: its big parts are the sacs, the rest its threads ----
old = load('Assets/Models/Lair/Lair_Egg_Sac_Cluster.fbx'); uv = old.loops.layers.uv[0]; sacs, thread = [], []
for c in parts(old):
    a, b = box(c); d = b - a; (sacs if d.min() > 0.06 and d.max() < 0.3 else thread).append((c, a, b))
print('CLUSTER', len(sacs), 'sacs', len(thread), 'thread parts', [(x[1].round(3), x[2].round(3)) for x in sacs])
gone = [v for c, _, _ in sacs for v in c]; bmesh.ops.delete(old, geom=gone, context='VERTS')
for f in old.faces:
    f.smooth = False
    for l in f.loops: l[uv].uv = LIGHT
made = [put(old, 'Threads')] + [put(drop(t, a, b), 'Sac_%d' % i) for i, (t, (c, a, b)) in enumerate(zip((0, 35, -40), sacs))]
for o in made:
    o.data.materials.clear(); [o.data.uv_layers.remove(u) for u in list(o.data.uv_layers)[1:]]; o.data.uv_layers[0].name = 'UVMap'
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in made]; bpy.context.view_layer.objects.active = made[0]; bpy.ops.object.join(); save(bpy.context.view_layer.objects.active, 'Web_Sac_Cluster')

# ---- a shred: a strip of silk half unwound, 6 cm long, seen from both sides ----
bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap'); N = 6; rows = []
for i in range(N + 1):
    t = i / N; a = t * 4.2; r = 0.013 + 0.011 * t; w = 0.0085 * math.sin(math.pi * (0.16 + 0.74 * t)) + 0.0016; lean = 0.35 * t
    c = V((r * math.cos(a) - 0.010, (t - 0.5) * 0.018, r * math.sin(a))); s = V((math.sin(lean) * 0.6, 1, math.cos(a) * 0.35)).normalized() * w; rows.append((bm.verts.new(c - s), bm.verts.new(c + s), t))
for (a, b, t), (c, d, u) in zip(rows, rows[1:]):
    for q, back in (((a, b, d, c), False), ((c, d, b, a), True)):
        f = bm.faces.new(q) if not back else bm.faces.new([bm.verts.new(v.co) for v in q]); f.smooth = False
        for l in f.loops: v = l.vert.co; l[uv].uv = ((0.30, 0.16) if back else (0.40, 0.205))
save(put(bm, 'Web_Shred'), 'Web_Shred')

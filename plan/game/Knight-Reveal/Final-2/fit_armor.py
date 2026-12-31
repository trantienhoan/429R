"""The Knight's clover armor, second version: it no longer cuts through him when he runs, attacks or lifts his arms.
Reads Final/Knight-Armor.blend and the game's own clips (Assets/Models/Enemies/Knight_Opening.fbx), writes a NEW file.
Changed: only how the skirt and the toes of the boots follow the bones, the soles (0.45 cm thicker under the toes) and the lower
rim of the game helmet. The body, its
weights, the skeleton, the clips, the UVs, the colours and the film's own pieces stay as they are.

    blender -b plan/game/Knight-Reveal/Final/Knight-Armor.blend --python fit_armor.py -- <out.blend>"""
import bpy, sys, math, bmesh, mathutils, numpy as np
from mathutils.bvhtree import BVHTree
OUT = sys.argv[sys.argv.index('--') + 1]
ROOT = 'K:/Repository/429R/'
V = mathutils.Vector
A = bpy.data.objects['Pie_Knight_Armature']
GAME = ['Pie_Knight_Boots_Clover', 'Pie_Knight_Bracer_Clover', 'Pie_Knight_Chest_Piece_Clover', 'Pie_Knight_Helmet_Clover']
MARGIN = 0.8


def open_all(lc):
    was.append((lc, lc.exclude, lc.hide_viewport)); lc.exclude = False; lc.hide_viewport = False
    for c in lc.children: open_all(c)


class Skin:
    """An object's vertices in the armature's own space (cm), moved by its bones as Unity does it."""
    def __init__(s, o):
        s.o = o; me = o.data; s.n = len(me.vertices); co = np.empty(s.n * 3); me.vertices.foreach_get('co', co)
        M = np.array(A.matrix_world.inverted() @ o.matrix_world); s.rest = np.c_[co.reshape(-1, 3), np.ones(s.n)] @ M.T; s.back = np.linalg.inv(M)
        s.bones = [b.name for b in A.data.bones]; ix = {n: i for i, n in enumerate(s.bones)}; s.W = np.zeros((s.n, len(s.bones)))
        for v in me.vertices:
            for g in v.groups:
                n = o.vertex_groups[g.group].name
                if n in ix: s.W[v.index, ix[n]] += g.weight
        s.W /= np.maximum(s.W.sum(1, keepdims=True), 1e-9); s.faces = [tuple(p.vertices) for p in me.polygons]; s.dom = [s.bones[i].split(':')[-1] for i in s.W.argmax(1)]
    def at(s, P):
        out = np.zeros((s.n, 3))
        for i, n in enumerate(s.bones):
            w = s.W[:, i]
            if w.max() > 0: out += w[:, None] * (s.rest @ (np.array(P[n]) @ INV[n]).T)[:, :3]
        return out
    def write(s):
        """The weights back into the object's vertex groups: the four strongest."""
        for i in range(s.n):
            w = s.W[i].copy(); keep = np.argsort(w)[-4:]; w = np.where(np.isin(np.arange(len(w)), keep), w, 0); w[w < 0.004] = 0; w /= w.sum(); s.W[i] = w
        for j, n in enumerate(s.bones):
            g = s.o.vertex_groups.get(n)
            if g is None:
                if s.W[:, j].max() <= 0: continue
                g = s.o.vertex_groups.new(name=n)
            g.remove(range(s.n))
            for i in np.nonzero(s.W[:, j])[0]: g.add([int(i)], float(s.W[i, j]), 'REPLACE')


def hull(p):
    bm = bmesh.new(); [bm.verts.new(q) for q in p]; r = bmesh.ops.convex_hull(bm, input=bm.verts); bm.normal_update()
    pl = np.array([[*f.normal, f.normal.dot(f.verts[0].co)] for f in bm.faces if f.calc_area() > 1e-6]); c = p.mean(0); s = np.sign(pl[:, 3] - pl[:, :3] @ c); bm.free()
    return pl * np.where(s == 0, 1, s)[:, None]


def simplex(w):
    u = -np.sort(-w, axis=1); c = np.cumsum(u, 1) - 1; k = np.arange(1, w.shape[1] + 1); r = (u - c / k > 0).sum(1); return np.maximum(w - (c[np.arange(len(w)), r - 1] / r)[:, None], 0)


was = []; open_all(bpy.context.view_layer.layer_collection); bpy.context.view_layer.update()
INV = {b.name: np.array(b.matrix_local.inverted()) for b in A.data.bones}
stand = {b.name: A.pose.bones[b.name].matrix.copy() for b in A.data.bones}

# ---- the clips, read once ----
before, acts = set(bpy.data.objects), set(bpy.data.actions); keep = {k: set(getattr(bpy.data, k)) for k in ('meshes', 'armatures', 'materials', 'images', 'actions')}
fps, f0, f1, fc = bpy.context.scene.render.fps, bpy.context.scene.frame_start, bpy.context.scene.frame_end, bpy.context.scene.frame_current
bpy.ops.import_scene.fbx(filepath=ROOT + 'Assets/Models/Enemies/Knight_Opening.fbx'); new = [o for o in bpy.data.objects if o not in before]; B = next(o for o in new if o.type == 'ARMATURE')
FIT = {'Pie_Slow_Run': (1, 3), 'Pie_Atk_2': (3, 2), 'Pie_Jump': (2, 2), 'Pie_Fall_Back': (6, 1), 'Pie_Victory': (14, 1), 'Pie_Idle': (60, 1), 'Pie_Get_Up_L': (30, 1), 'Pie_Get_Up_R': (30, 1), 'Pie_Grab_And_Throw': (12, 1)}
frames = [(stand, 6.0)]
for a in bpy.data.actions:
    n = a.name.split('|')[-1]
    if a in acts or n not in FIT: continue
    B.animation_data.action = a; B.animation_data.action_slot = a.slots[0]
    for f in range(1, int(a.frame_range[1]) + 1, FIT[n][0]):
        bpy.context.scene.frame_set(f); bpy.context.view_layer.update(); frames.append(({b.name: B.pose.bones[b.name].matrix.copy() for b in A.data.bones}, FIT[n][1]))
for o in new: bpy.data.objects.remove(o)
for k, had in keep.items():
    for d in list(getattr(bpy.data, k)):
        if d not in had: getattr(bpy.data, k).remove(d)
sc = bpy.context.scene; sc.render.fps, sc.frame_start, sc.frame_end = fps, f0, f1; sc.frame_set(fc); bpy.context.view_layer.update()
print('FRAMES', len(frames))

body = Skin(bpy.data.objects['Pie_Knight']); boots, chest, helmet = (Skin(bpy.data.objects[GAME[i]]) for i in (0, 2, 3))

# ---- 1. the boots' toes bend with his toes, a bit more than half as much as the skin under them (all of it lets the toes out through the sole) ----
BEND = 0.6
toe = {s: body.bones.index('mixamorig:%sToeBase' % s) for s in ('Left', 'Right')}; tree = mathutils.kdtree.KDTree(body.n); ix = [i for i in range(body.n) if body.rest[i, 1] < 9]
for i in ix: tree.insert(V(body.rest[i, :3]), i)
tree.balance(); before_w = boots.W.copy()
for i in range(boots.n):
    s = 'Left' if boots.rest[i, 0] > 0 else 'Right'; near = tree.find_n(V(boots.rest[i, :3]), 6); k = np.array([1 / (d + .2) for _, _, d in near]); t = sum(q * body.W[j, toe[s]] for q, (_, j, _) in zip(k, near)) / k.sum() * BEND
    fade = min(1, max(0, (boots.rest[i, 2] - 3) / 5)); boots.W[i] *= 1 - t * fade; boots.W[i, toe[s]] += t * fade
# (Both sides of a wall go together: vertices in one place get one weight.)
for i in range(boots.n):
    same = np.linalg.norm(boots.rest[:, :3] - boots.rest[i, :3], axis=1) < 0.9; boots.W[i] = boots.W[same].mean(0)
# (The sole is a little thicker under the toes: down only, 0.45 of his 102 cm.)
SOLE = 0.45
boots.rest[:, 1] -= SOLE * (boots.rest[:, 1] < 1.2) * np.clip((boots.rest[:, 2] - 2) / 3, 0, 1); boots.o.data.vertices.foreach_set('co', (boots.rest @ boots.back.T)[:, :3].ravel()); boots.o.data.update()
boots.write(); print('BOOTS toe weight up to', boots.W[:, list(toe.values())].max().round(2))

# ---- 2. the skirt gives way to thighs, shins and boots ----
seen = {}; bm = bmesh.new(); bm.from_mesh(chest.o.data); bm.verts.ensure_lookup_table(); part = -np.ones(chest.n, int); k = 0
for v in bm.verts:
    if part[v.index] >= 0: continue
    st = [v]; part[v.index] = k
    while st:
        for e in st.pop().link_edges:
            for w in e.verts:
                if part[w.index] < 0: part[w.index] = k; st.append(w)
    k += 1
bm.free()
skirt = np.concatenate([np.nonzero(part == q)[0] for q in range(k) if chest.rest[part == q, 1].min() < 13 and chest.rest[part == q, 1].max() < 22]); R = chest.rest[skirt]; print('SKIRT', len(skirt), 'vertices')
use = [body.bones.index('mixamorig:' + n) for n in ('Hips', 'Spine', 'LeftUpLeg', 'RightUpLeg', 'LeftLeg', 'RightLeg')]
W0 = chest.W[skirt][:, use]; W0 /= W0.sum(1, keepdims=True); top = np.clip((R[:, 1] - 17.0) / 3.5, 0, 1)          # at the belt it stays as it was
T = np.stack([np.stack([(R @ (np.array(P[body.bones[b]]) @ INV[body.bones[b]]).T)[:, :3] for b in use], 1) for P, _ in frames])          # frame, vertex, bone, xyz
sets = []
bd = np.array([d.replace('Left', 'L.').replace('Right', 'R.') for d in body.dom])
for P, _ in frames:
    bp, bo = body.at(P), boots.at(P); hulls = []
    for s, sign in (('L.', 1), ('R.', -1)):
        hulls += [hull(bo[boots.rest[:, 0] * sign > 0]), hull(bp[np.isin(bd, [s + 'UpLeg'])]), hull(bp[np.isin(bd, [s + 'Leg'])])]
    sets.append((hulls, np.array(P['mixamorig:Hips'])))
near = np.linalg.norm(R[:, None, :3] - R[None, :, :3], axis=2); link = np.exp(-(near / 1.3) ** 2) * (near < 3.5); np.fill_diagonal(link, 0); link /= np.maximum(link.sum(1, keepdims=True), 1e-9)
hipx = np.array([0, 17.5, 1.9])
W = W0.copy(); fw = np.array([w for _, w in frames])
def places(W): return np.einsum('fvbx,vb->fvx', T, W)
def pushed(p):
    q = p.copy(); hits = 0
    for f, (hulls, H) in enumerate(sets):
        M = H @ INV['mixamorig:Hips']; c = (M @ np.append(hipx, 1))[:3]; up = M[:3, 1]; up = up / np.linalg.norm(up)
        for _ in range(3):
            o = q[f] - c; o -= (o @ up)[:, None] * up; o /= np.maximum(np.linalg.norm(o, axis=1, keepdims=True), 1e-6)
            for h in hulls:
                d = q[f] @ h[:, :3].T - h[:, 3]; worst = d.max(1); bad = worst < MARGIN
                if not bad.any(): continue
                away = h[:, :3] @ (o[bad] + 0.45 * up).T; e = np.where(away.T > 0.35, d[bad], -99); j = e.argmax(1); ok = e[np.arange(len(j)), j] > -50; i = np.nonzero(bad)[0][ok]; j = j[ok]
                q[f, i] += h[j, :3] * (MARGIN - d[i, j])[:, None]; hits += (worst < 0).sum()
    return q, hits
first = pushed(places(W0))[1]
for outer in range(26):
    goal, hits = pushed(places(W)); 
    G = np.einsum('f,fvbx,fvcx->vbc', fw, T, T); g = np.einsum('f,fvbx,fvx->vb', fw, T, goal); size = np.trace(G, axis1=1, axis2=2)[:, None, None]
    for _ in range(40):
        grad = np.einsum('vbc,vc->vb', G, W) - g; step = grad / size[:, 0] * 6; W = simplex(W - step - 0.012 * (W - W0) - 0.10 * (W - link @ W)); W = W * (1 - top[:, None]) + W0 * top[:, None]
print('SKIRT vertices inside a leg or boot, all frames: before', int(first), 'after', int(pushed(places(W))[1]), '| moved in the stand by', np.abs(places(W)[0] - places(W0)[0]).max().round(2), 'cm')
full = np.zeros((len(skirt), len(body.bones))); full[:, use] = W; chest.W[skirt] = full; chest.write()

# ---- 3. the helmet's lower rim, tucked in where a lifted fist and bracer pass (head space, cm) ----
co = helmet.rest[:, :3].copy(); was_box = (co.min(0), co.max(0))
side = np.clip((48.5 - co[:, 1]) / 5, 0, 1) * np.clip((24 - co[:, 2]) / 6, 0, 1)                       # the sides and the back: up
co[:, 1] += 1.7 * side * np.clip((np.abs(co[:, 0]) - 6) / 8, 0, 1)
chin = np.clip((47 - co[:, 1]) / 9, 0, 1) * np.clip((co[:, 2] - 15) / 5, 0, 1)                        # the chin: shorter, a little further out
co[:, 1] += 2.6 * chin; co[:, 2] += 0.5 * chin
moved = np.linalg.norm(co - helmet.rest[:, :3], axis=1); flat = (np.c_[co, np.ones(len(co))] @ helmet.back.T)[:, :3]; helmet.o.data.vertices.foreach_set('co', flat.ravel()); helmet.o.data.update()
print('HELMET vertices moved', int((moved > .01).sum()), 'most', moved.max().round(2), 'cm; lowest point', was_box[0][1].round(1), '->', co[:, 1].min().round(1), 'of', was_box[1][1].round(1))

for lc, ex, hv in was: lc.exclude = ex; lc.hide_viewport = hv
t = bpy.data.texts.get('CHANGED IN VERSION 2') or bpy.data.texts.new('CHANGED IN VERSION 2'); t.clear()
t.write('Made by Final-2/fit_armor.py from Final/Knight-Armor.blend (which is unchanged).\nThe skirt follows thighs and shins, the boots\' toes bend, the game helmet\'s lower rim is tucked in.\nBody, skeleton, clips, UVs, colours and the Cine_ pieces for pictures: as they were.\n')
bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True)

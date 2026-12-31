"""The Knight's clover armor for the game, from plan/game/Knight-Reveal/Final-2/Knight-Armor.blend (which stays as it is).

    blender -b plan/game/Knight-Reveal/Final-2/Knight-Armor.blend --python Tools/Art/Knight_Clover/to_unity.py -- <repository>

Writes  Assets/Models/Knight_Clover/Knight_Clover.fbx         the whole Knight on his skeleton: his brown body + the armor, two materials
        Assets/Models/Knight_Clover/Knight_Clover_Pieces.fbx  helmet, chest piece, bracers and boots on their own, for the pickups
        Assets/Models/Knight_Clover/Knight_Clover_Worn.fbx    the same four on the skeleton, one by one, for the My Knight page
        Assets/M_Textures/Knight/Knight_Clover/*.png          the colour strip in green, red, blue and purple
Then in Unity: Tools > 429 Game > Items > Knight's Clover Armor > Put On.
The bevels of the film, the smile and the old armor are not exported. His eyes move from the body's texture to the strip, so
every Knight's eyes have his own colour."""
import bpy, sys, os, colorsys
import numpy as np
from mathutils import Matrix
ROOT = sys.argv[sys.argv.index('--') + 1]; D = bpy.data; sc = bpy.context.scene
A = D.objects['Pie_Knight_Armature']; BODY = 'Pie_Knight'
PIECES = {'Helmet': 'Pie_Knight_Helmet_Clover', 'Chest_Piece': 'Pie_Knight_Chest_Piece_Clover', 'Bracer': 'Pie_Knight_Bracer_Clover', 'Boots': 'Pie_Knight_Boots_Clover'}


def opened(lc):
    lc.exclude = False; lc.hide_viewport = False
    for c in lc.children: opened(c)


opened(bpy.context.view_layer.layer_collection); bpy.context.view_layer.update()
strip = D.images['Knight-Armor-Palette']; W, H = strip.size; pal = np.empty(W * H * 4, np.float32); strip.pixels.foreach_get(pal); pal = pal.reshape(H, W, 4)
skin = next(n.image for n in D.objects[BODY].data.materials[0].node_tree.nodes if n.type == 'TEX_IMAGE' and 'Diffuse' in n.image.name); sw, sh = skin.size; tex = np.empty(sw * sh * 4, np.float32); skin.pixels.foreach_get(tex); tex = tex.reshape(sh, sw, 4)
sample = lambda u, v: tex[int(v % 1 * (sh - 1)), int(u % 1 * (sw - 1)), :3]


def copy(name):
    """The object's plain mesh in the skeleton's own space (cm), with its weights."""
    o = D.objects[name]; me = o.data.copy(); n = D.objects.new('_' + name, me); sc.collection.objects.link(n)
    if len(n.vertex_groups) == 0: [n.vertex_groups.new(name=g.name) for g in o.vertex_groups]
    if me.shape_keys: n.shape_key_clear()
    me.transform(A.matrix_world.inverted() @ o.matrix_world); me.update(); return n


# ---- the armor's UVs go to the strip's upper half; the lower half is for the eyes ----
def upper(me):
    uv = me.uv_layers.active.data
    for l in uv: l.uv = (l.uv[0], 0.5 + l.uv[1] / 2)


body = copy(BODY); me = body.data; uv = me.uv_layers.active.data; eyes = []
for p in me.polygons:
    c = np.mean([sample(*uv[i].uv) for i in p.loop_indices], 0)
    if c[1] > 0.45 and c[1] > c[0] * 1.15 and c[1] > c[2] * 1.4: eyes.append(p.index)
ev = sorted({v for i in eyes for v in me.polygons[i].vertices}); y = np.array([me.vertices[v].co.y for v in ev]); lo, hi = y.min(), y.max(); print('EYES', len(eyes), 'faces, y', lo.round(1), hi.round(1))
bins = [[] for _ in range(8)]
for i in eyes:
    for l in me.polygons[i].loop_indices: bins[min(7, int((me.vertices[me.loops[l].vertex_index].co.y - lo) / (hi - lo) * 8))].append(sample(*uv[l].uv))
ramp = np.array([np.mean(b, 0) if b else [np.nan] * 3 for b in bins]); ok = ~np.isnan(ramp[:, 0]); ramp = np.stack([np.interp(np.linspace(0, 7, H), np.nonzero(ok)[0], ramp[ok, k]) for k in range(3)], 1); print('EYE colours', ramp[0].round(2), ramp[-1].round(2))

helmet = {k: copy(n) for k, n in PIECES.items()}
for o in helmet.values(): upper(o.data)
armor_mat = helmet['Helmet'].data.materials[0]; me.materials.append(armor_mat)
for i in eyes:
    p = me.polygons[i]; p.material_index = 1
    for l in p.loop_indices: uv[l].uv = (0.25, 0.02 + 0.46 * (me.vertices[me.loops[l].vertex_index].co.y - lo) / (hi - lo))

# ---- the strip, and the other Knights' colours: only the greens turn ----
full = np.zeros((H * 2, W, 4), np.float32); full[..., 3] = 1; full[H:] = pal; full[:H, :, :3] = ramp[:, None]
def turned(a, hue, sat, val):
    out = a.copy(); done = {}
    for iy in range(a.shape[0]):
        for ix in range(0, a.shape[1]):
            c = tuple(a[iy, ix, :3].tolist())
            if c not in done:
                h, s, v = colorsys.rgb_to_hsv(*c); done[c] = colorsys.hsv_to_rgb((hue + (h - 0.36) * 0.35) % 1, min(1, s * sat), min(1, v * val)) if 0.17 < h < 0.5 and s > 0.15 else c
            out[iy, ix, :3] = done[c]
    return out
folder = os.path.join(ROOT, 'Assets/M_Textures/Knight/Knight_Clover')
for name, a in (('Green', full), ('Red', turned(full, 0.995, 0.98, 1.12)), ('Blue', turned(full, 0.605, 0.9, 1.25)), ('Purple', turned(full, 0.775, 0.85, 1.15))):
    im = D.images.new('Knight_Clover_' + name, W, H * 2, alpha=False); im.pixels.foreach_set(np.ascontiguousarray(a, np.float32).ravel()); im.filepath_raw = os.path.join(folder, im.name + '.png'); im.file_format = 'PNG'; im.save(); print('STRIP', im.name)

OPT = dict(use_selection=True, object_types={'MESH', 'ARMATURE'}, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False, use_armature_deform_only=False, path_mode='STRIP', use_mesh_modifiers=False, axis_forward='-Z', axis_up='Y')
def export(objs, active, name, **more):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.hide_viewport = False; o.hide_set(False); o.select_set(True)
    bpy.context.view_layer.objects.active = active; p = os.path.join(ROOT, 'Assets/Models/Knight_Clover', name); bpy.ops.export_scene.fbx(filepath=p, **OPT, **more); print('FBX', name, os.path.getsize(p) // 1024, 'KB')

# ---- the loose pieces, in metres, upright, facing the way the old ones do ----
loose = []
for k, o in helmet.items():
    n = D.objects.new('Knight_Clover_' + k, o.data.copy()); sc.collection.objects.link(n); n.data.name = n.name; n.data.transform(Matrix.Rotation(1.5707963, 4, 'X') @ Matrix.Scale(0.01, 4)); n.data.update(); loose.append(n)
# (The bracers sit on his arms 55 cm apart: closer together, so that they aren't tiny as a pickup.)
near = next(o for o in loose if o.name.endswith('Bracer')).data; x = [v.co.x for v in near.vertices]; move = (max(x) - min(x)) / 2 - 0.147
for v in near.vertices: v.co.x += -move if v.co.x > 0 else move
near.update()
export(loose, loose[0], 'Knight_Clover_Pieces.fbx', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL')

# ---- the four pieces on the skeleton, one by one ----
rig = A.copy(); rig.data = A.data.copy(); rig.animation_data_clear(); rig.data.pose_position = 'REST'; sc.collection.objects.link(rig); A.name = '_old'; rig.name = 'Pie_Knight_Armature'
rig.matrix_world = Matrix.Rotation(1.5707963, 4, 'X') @ Matrix.Scale(0.01, 4); worn = []
def on_rig(o):
    o.parent = rig; o.matrix_parent_inverse = Matrix(); o.matrix_basis = Matrix()
    for g in [g for g in o.vertex_groups if g.name not in rig.data.bones]: o.vertex_groups.remove(g)
    m = o.modifiers.new('Armature', 'ARMATURE'); m.object = rig
for k, o in helmet.items():
    n = o.copy(); n.data = o.data.copy(); sc.collection.objects.link(n); n.name = n.data.name = 'Knight_Clover_Worn_' + k; on_rig(n); worn.append(n)
bpy.context.view_layer.update(); export([*worn, rig], rig, 'Knight_Clover_Worn.fbx')

# ---- the whole Knight ----
bpy.ops.object.select_all(action='DESELECT')
for o in [*helmet.values(), body]: o.select_set(True)
bpy.context.view_layer.objects.active = body; bpy.ops.object.join(); body.name = body.data.name = 'Knight_Clover'
while len(body.data.materials) > 2: body.data.materials.pop(index=2)
# (The body's faces first: Unity numbers the materials in the order the faces use them.)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.reveal(); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.sort_elements(type='MATERIAL', elements={'FACE'}); bpy.ops.object.mode_set(mode='OBJECT')
ids = [p.material_index for p in body.data.polygons]; assert ids == sorted(ids), 'faces not in material order'; print('MATERIALS', [(m.name, ids.count(i)) for i, m in enumerate(body.data.materials)])
on_rig(body)
bare = [v.index for v in body.data.vertices if sum(g.weight for g in v.groups) < 0.01]; most = max(len([g for g in v.groups if g.weight > 0.001]) for v in body.data.vertices); print('WHOLE', len(body.data.vertices), 'vertices,', sum(len(p.vertices) - 2 for p in body.data.polygons), 'triangles, without weight', len(bare), ', most bones', most, [m.name for m in body.data.materials])
bpy.context.view_layer.update(); export([body, rig], rig, 'Knight_Clover.fbx')

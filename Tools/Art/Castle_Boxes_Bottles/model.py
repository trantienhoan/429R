"""Castle boxes and bottles: seven boxes, five bottles, their broken pieces, and the broken candies.
blender -b --factory-startup -P model.py [-- <old_meshes.json>]
Writes Castle_Boxes_Bottles.blend here, and Castle_Boxes_Bottles.fbx and Castle_Candy_Broken.fbx in Assets/Models/Castle_Boxes_Bottles.
Every mesh stands in the place of an old one: same middle, same size, same origin (old_parts.json: Unity's own numbers for the old ones)."""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.dont_write_bytecode = True
import bpy
from kit import *
import boxes, bottles, candies

ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..')); OUT = os.path.join(ROOT, 'Assets', 'Models', 'Castle_Boxes_Bottles')
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
OLD = json.load(open(os.path.join(HERE, 'old_parts.json')))


def material(name, picture):
    mat = bpy.data.materials.new(name); mat.use_nodes = True; nt = mat.node_tree
    b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(picture); t.image.alpha_mode = 'CHANNEL_PACKED'      # (its alpha is the shine)
    nt.links.new(t.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .7
    return mat


card = material('Castle_Boxes_Bottles_Mat', os.path.join(HERE, 'Textures', 'Castle_Boxes_Bottles.png'))
sweet = material('Wrapped_Candy_Mat', os.path.join(ROOT, 'Assets', 'Models', 'Candies', 'Wrapped', 'Wrapped_Candy_Palette.png'))


def pivot(prefab, part): return Vector(next(p['pos'] for p in OLD[prefab] if p['part'] == part))
def room(prefab, part):
    p = next(p for p in OLD[prefab] if p['part'] == part); return Vector(p['lo']), Vector(p['hi'])


made = {}                                                       # name -> (model, prefab, part)
lidded, carton = boxes.all_boxes()
for b in lidded:
    made[b.name] = (b.whole(), b.name, b.name)
    drop = b.name + '_Drop'; parts = [p['part'] for p in OLD[drop]]
    for torn, end in ((True, 'Drop'), (False, 'Open')):
        if not torn and b.name in ('Paper_Box_0', 'Candy_Box'): continue            # (never a Spitter Box)
        made[f'{b.name}_{end}_Lid'] = (b.lid(torn).moved(-pivot(drop, parts[0])), drop, parts[0])
        made[f'{b.name}_{end}_Body'] = (b.body(torn).moved(-pivot(drop, parts[1])), drop, parts[1])
made['Paper_Box_2'] = (carton.whole(), 'Paper_Box_2', 'Paper_Box_2')
for torn, end in ((True, 'Drop'), (False, 'Open')):
    for i, (sign, where) in enumerate(((-1, 'Left'), (1, 'Right'))):
        part = 'Paper_Box_2_Drop.00%d' % i; made[f'Paper_Box_2_{end}_{where}'] = (carton.half(sign, *room('Paper_Box_2_Drop', part), torn), 'Paper_Box_2_Drop', part)
made.update(bottles.build(OLD))
sweets = candies.build(OLD, ROOT)

bad = 0
def report(name, m, prefab, part):
    global bad
    lo, hi = m.bounds(); a, b = room(prefab, part); off = max(max(abs(lo[i] - a[i]), abs(hi[i] - b[i])) for i in range(3))
    old = next(p['tris'] for p in OLD[prefab] if p['part'] == part); bad += off > .006
    print('## %-28s tris %4d (was %4d)  furthest off %.1f mm%s' % (name, m.tris(), old, off * 1000, '  <<<' if off > .006 else ''))


objects = {}
for group, mat in ((made, card), (sweets, sweet)):
    for name, (m, prefab, part) in group.items(): report(name, m, prefab, part); objects[name] = m.make('Castle_' + name, mat)
print('## all', sum(m.tris() for m, _, _ in made.values()), 'candies', sum(m.tris() for m, _, _ in sweets.values()), 'too far off:', bad)


def export(names, file):
    bpy.ops.object.select_all(action='DESELECT')
    for n in names: objects[n].select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, file), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y',
                             mesh_smooth_type='FACE', use_mesh_modifiers=False, bake_anim=False, path_mode='STRIP', add_leaf_bones=False)


export(made, 'Castle_Boxes_Bottles.fbx'); export(sweets, 'Castle_Candy_Broken.fbx')
# In the .blend they stand in rows.
for i, n in enumerate(objects): objects[n].location = ((i % 12) * .6, -(i // 12) * .7, 0)
bpy.context.preferences.filepaths.save_version = 0
for im in bpy.data.images:
    if im.filepath: im.filepath = bpy.path.relpath(im.filepath, start=HERE)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, 'Castle_Boxes_Bottles.blend'), compress=True, relative_remap=False)

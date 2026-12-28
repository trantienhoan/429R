# Made Snow_Fruit_Tree.blend, then Snow_Fruit_Tree_2.blend, ready for the user to edit (2026-12-25): pictures read from the game's own textures, the 16
# fruit spots shown as guides that can't be selected or exported, the skeleton out of sight. Already run: don't run it again.
# blender -b --factory-startup <a new copy>.blend --python prepare_edit.py
import bpy, sys
sys.path.insert(0, bpy.path.abspath('//'))
from lib import SLOTS
R = 'C:/Github_Repository/429R/Assets/Themes/Christmas/Textures/Rooftop/'
s = bpy.context.scene; s.frame_set(420)
tree, arm = bpy.data.objects['Pumpkin_Tree'], bpy.data.objects['Pumpkin_Tree_Armature']
e = tree.evaluated_get(bpy.context.evaluated_depsgraph_get()); m = e.to_mesh()
off = max((e.matrix_world @ a.co - tree.matrix_world @ b.co).length for a, b in zip(m.vertices, tree.data.vertices))
print('CHECK grown pose against the mesh as edited:', round(off, 5), 'm; points', len(m.vertices))
for n in ('Snow_Fruit_Tree_Colours', 'Snow_Fruit_Tree_Glow'):
    i = bpy.data.images[n]; i.filepath = R + n + '.png'; i.reload(); print('CHECK picture', n, i.size[:], i.has_data or i.pixels[0] >= 0)
g = bpy.data.collections.new('Fruit spots (guide only)'); s.collection.children.link(g)
bm = bpy.data.materials.new('Fruit guide'); bm.use_nodes = True; bm.diffuse_color = (.86, .84, .97, 1)
next(n for n in bm.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value = (.86, .84, .97, 1)
bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=.21); first = bpy.context.object; ball = first.data; ball.name = 'Fruit_Guide'; ball.materials.append(bm)
bpy.data.objects.remove(first)
for i, p in SLOTS:
    o = bpy.data.objects.new('Fruit_Spot_%02d' % i, ball); o.location = p; o.hide_select = True; g.objects.link(o)
arm.hide_set(True); bpy.data.objects['Core_Preview'].hide_select = True   # hidden, not locked: a locked one can't be exported
for k in ('lock_location', 'lock_rotation', 'lock_scale'): setattr(tree, k, (True, True, True))
for md in tree.modifiers:
    if md.type == 'ARMATURE': md.show_in_editmode = True; md.show_on_cage = True
for o in bpy.context.view_layer.objects: o.select_set(False)
tree.select_set(True); bpy.context.view_layer.objects.active = tree
for sc in bpy.data.screens:
    for a in sc.areas:
        if a.type == 'VIEW_3D':
            for sp in a.spaces:
                if sp.type == 'VIEW_3D': sp.shading.type = 'SOLID'; sp.shading.color_type = 'TEXTURE'; sp.overlay.show_bones = False
bpy.ops.wm.save_as_mainfile(filepath=bpy.data.filepath, compress=True, relative_remap=True)
bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile(compress=True)
print('CHECK paths', [i.filepath for i in bpy.data.images if i.name.startswith('Snow')])

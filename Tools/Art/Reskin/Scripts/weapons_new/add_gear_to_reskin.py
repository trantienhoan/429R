"""Puts the new wooden sword and shield (wooden_gear.py) in the NEW column of the weapons' wall. Run inside the user's open
429_Reskin.blend (exec), never headless on the real file; it takes an undo step first and never saves. The painted ones (the user's own paint
on the sword's picture included) go to '7 Not used' > 'Painted weapons'. Run it again after a change in wooden_gear.py: it only replaces
the two meshes New_Wooden_*. (Then the user's own edits on them are gone: ask first.)"""
import bpy, math, os
from mathutils import Matrix, Vector
assert os.path.basename(bpy.data.filepath) == '429_Reskin.blend' and bpy.context.mode == 'OBJECT', (bpy.data.filepath, bpy.context.mode)
bpy.ops.ed.undo_push(message='Before the new wooden sword and shield')
exec(open('K:/Repository/429R/Tools/Art/Reskin/Scripts/weapons_new/wooden_gear.py', encoding='utf-8').read())
D = bpy.data; M = build_gear(); R = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax); face = R(-90, 'Z')
SHOW = {'Wooden_Sword': ('Card Sword', R(28, 'Y') @ R(180, 'Y') @ R(12, 'Z') @ face, 1.55, (0, 0, -.17)), 'Wooden_Shield': ('Card Shield', R(8, 'Y') @ R(16, 'Z') @ face, 2.2, (0, 0, 0))}
top = next(c for c in D.collections if c.name.startswith('7 Not used')); off = D.collections.get('Painted weapons')
if not off: off = D.collections.new('Painted weapons'); top.children.link(off)
for n, me in M.items():
    k = D.collections[n]; e = D.objects[n + ' - New']; o = D.objects[n + ' - New mesh']; card, rot, size, mid = SHOW[n]; x = D.objects[card].location
    if o.data != me:                                    # the painted one steps aside, a new object takes its place
        old = o; old.name = n + ' - painted (not used)'; w = old.matrix_world.copy(); old.parent = None; old.matrix_world = w; k.objects.unlink(old); off.objects.link(old); old.hide_viewport = old.hide_render = True
        o = D.objects.new(n + ' - New mesh', me); k.objects.link(o); o.parent = e
    e.matrix_world = Matrix.Translation((x.x - 1.30, 0, x.z)) @ rot @ Matrix.Scale(size, 4); o.matrix_basis = Matrix.Translation(-Vector(mid))
bpy.context.view_layer.update()
for n, me in M.items(): o = D.objects[n + ' - New mesh']; print(n, o.data.name, 'tris', sum(len(p.vertices) - 2 for p in me.polygons), 'on the wall', [round(v, 2) for v in o.matrix_world.translation], [m.name for m in me.materials])

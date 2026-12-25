"""Puts the new pan, bow and arrow (model.py) in the NEW column of the weapons' wall. Run inside the user's open 429_Reskin.blend (exec),
never headless; it takes an undo step first and never saves. The first painted ones go to '7 Not used' > 'Painted weapons'.
Run it again after a change in model.py: it only replaces the three meshes named New_*."""
import bpy, math, os
from mathutils import Matrix, Vector
assert os.path.basename(bpy.data.filepath) == '429_Reskin.blend' and bpy.context.mode == 'OBJECT', (bpy.data.filepath, bpy.context.mode)
bpy.ops.ed.undo_push(message='Before the new pan, bow and arrow')
exec(open('K:/Repository/429R/Tools/Art/Reskin/Scripts/weapons_new/model.py', encoding='utf-8').read())
D = bpy.data; M = build(); R = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax); face = R(-90, 'Z')
SHOW = {'Frying_Pan': (R(-40, 'X') @ R(40, 'Y') @ face, 2.05, (0, 0, .34)), 'Magic_Bow': (R(10, 'Y') @ R(-4, 'Z') @ face, .84, (0, .045, 0)), 'Light_Arrow': (R(-45, 'Y') @ R(90, 'Z') @ R(45, 'Y'), 1.45, (0, -.385, 0))}
top = next(c for c in D.collections if c.name.startswith('7 Not used')); off = D.collections.get('Painted weapons')
if not off: off = D.collections.new('Painted weapons'); top.children.link(off)
for n, me in M.items():
    k = D.collections[n]; e = D.objects[n + ' - New']; o = D.objects[n + ' - New mesh']
    x = D.objects['Card ' + {'Frying_Pan': 'Pan', 'Magic_Bow': 'Bow', 'Light_Arrow': 'Arrow'}[n]].location; rot, size, mid = SHOW[n]
    if o.data != me:                                    # the first painted one steps aside, a new object takes its place
        old = o; old.name = n + ' - painted (not used)'; w = old.matrix_world.copy(); old.parent = None; old.matrix_world = w; k.objects.unlink(old); off.objects.link(old); old.hide_viewport = old.hide_render = True
        o = D.objects.new(n + ' - New mesh', me); k.objects.link(o); o.parent = e
    e.matrix_world = Matrix.Translation((x.x - 1.30, 0, x.z)) @ rot @ Matrix.Scale(size, 4); o.matrix_basis = Matrix.Translation(-Vector(mid))
bpy.context.view_layer.update()
for n, me in M.items(): o = D.objects[n + ' - New mesh']; print(n, o.data.name, 'tris', sum(len(p.vertices) - 2 for p in me.polygons), 'on the wall', [round(v, 2) for v in o.matrix_world.translation], [m.name for m in me.materials])

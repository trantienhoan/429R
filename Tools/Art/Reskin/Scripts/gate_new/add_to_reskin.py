"""Puts the new rooftop gate (model.py) on the wall, under the weapons: closed, open, and the metal part alone. Run inside the user's open
429_Reskin.blend (exec), never headless; it takes an undo step first and never saves. Real size meshes, shown smaller. Run it again after a
change in model.py: it only replaces the meshes named New_Gate*."""
import bpy, math, os
from mathutils import Matrix
if not bpy.app.background: assert os.path.basename(bpy.data.filepath) == '429_Reskin.blend' and bpy.context.mode == 'OBJECT', (bpy.data.filepath, bpy.context.mode); bpy.ops.ed.undo_push(message='Before the new rooftop gate')
D = bpy.data; old = {n: D.meshes.get(n) for n in ('New_Gate', 'New_Gate_Metal', 'New_Gate_Snow')}
for n, me in old.items():
    if me: me.name = n + ' (old)'
exec(open('K:/Repository/429R/Tools/Art/Reskin/Scripts/gate_new/model.py', encoding='utf-8').read()); M = build()
for n, me in old.items():
    if me: me.user_remap(M[n]); D.meshes.remove(me)
top = D.collections.get('6 Rooftop gate')
if not top:
    top = D.collections.new('6 Rooftop gate'); bpy.context.scene.collection.children.link(top); labels = D.collections['8 Labels and cards']
    def show(name, parts, x, z, s=.42):
        for n in parts: o = D.objects.new(name + ' - ' + n, M[n]); top.objects.link(o); o.matrix_world = Matrix.Translation((x, 0, z)) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Scale(s, 4)
    show('Gate closed', ('New_Gate', 'New_Gate_Metal', 'New_Gate_Snow'), 34.8, .3); show('Gate open', ('New_Gate', 'New_Gate_Snow'), 37.5, .3); show('Metal part', ('New_Gate_Metal',), 39.6, .3)
    def label(text, like, x, z): o = D.objects[like].copy(); o.data = o.data.copy(); o.data.body = text; o.name = 'Label gate ' + text[:40]; o.location = (x, 0, z); labels.objects.link(o)
    label('ROOFTOP GATE', 'Label WEAPONS', 33.5, 2.55); label('Closed', 'Label NEW', 34.6, 2.15); label('Open', 'Label NEW', 37.35, 2.15); label('Metal part (breaks)', 'Label NEW', 39.1, 2.15)
bpy.context.view_layer.update()
for o in top.objects: print('##', o.name, 'tris', sum(len(p.vertices) - 2 for p in o.data.polygons), [round(v, 2) for v in o.location], [m.name for m in o.data.materials])

"""Headless look at the four: blender -b --factory-startup --python view.py -- <out folder>     (its picture goes there too, not into Textures)"""
import bpy, sys, math, os
from mathutils import Matrix, Vector
exec(open(os.path.dirname(os.path.abspath(__file__)) + '/model.py', encoding='utf-8').read())
out = sys.argv[sys.argv.index('--') + 1]; os.makedirs(out, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); M = build_all(out + '/set.png'); sc = bpy.context.scene
s = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); s.data.energy = 3.0; sc.collection.objects.link(s); s.rotation_euler = (math.radians(48), 0, math.radians(-28))
w = bpy.data.worlds.new('W'); w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (.22, .25, .34, 1); sc.world = w
c = bpy.data.objects.new('C', bpy.data.cameras.new('C')); c.data.type = 'ORTHO'; sc.collection.objects.link(c); sc.camera = c; sc.view_settings.view_transform = 'Standard'
def shot(name, wide, W, H, pitch, turn, only=None, mid=.14, gap=.36, flame=True):
    obs = []; k = 0
    for n, me in M.items():
        if only and n not in only: continue
        if n.endswith('_Mount'): k -= 1      # with its lantern
        o = bpy.data.objects.new(n, me); sc.collection.objects.link(o); o.matrix_world = Matrix.Translation((k * gap, 0, .10 if 'Hang' in n else 0)) @ Matrix.Rotation(math.radians(turn), 4, 'Z') @ Matrix.Translation((0, REACH if 'Hang' in n else 0, 0)); obs.append(o); k += 1
    a = math.radians(pitch); x = (k - 1) * gap / 2; c.location = (x, -6 * math.cos(a), mid + 6 * math.sin(a)); c.rotation_euler = (math.pi / 2 - a, 0, 0); c.data.ortho_scale = wide
    sc.render.resolution_x, sc.render.resolution_y = W, H; sc.render.filepath = f'{out}/{name}.png'; bpy.ops.render.render(write_still=True)
    for o in obs: bpy.data.objects.remove(o)
shot('front', 1.55, 1600, 640, 14, 0, mid=.24); shot('side', 1.55, 1600, 640, 14, 90, mid=.24); shot('top', 1.55, 1600, 640, 50, 30, mid=.20); shot('back', 1.55, 1600, 640, -18, 200, mid=.24)

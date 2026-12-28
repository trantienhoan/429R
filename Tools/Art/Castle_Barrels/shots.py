"""Pictures for a look: blender -b Castle_Barrels.blend -P shots.py -- <out folder>"""
import bpy, sys, os, math
from mathutils import Vector
OUT = sys.argv[sys.argv.index('--') + 1]; HERE = os.path.dirname(os.path.abspath(__file__)); D = bpy.data; sc = bpy.context.scene
sc.render.engine = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items if 'EEVEE' in e.identifier][0] if any('EEVEE' in e.identifier for e in bpy.types.RenderSettings.bl_rna.properties['engine'].enum_items) else 'BLENDER_EEVEE'
sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = 520; sc.render.resolution_y = 520
w = sc.world or D.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (1, .96, .9, 1); bg.inputs[1].default_value = .55
def light(d, e, col): 
    l = D.lights.new('s', 'SUN'); l.energy = e; l.color = col; l.angle = .2; o = D.objects.new('s', l); sc.collection.objects.link(o); o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler()
light((.5, .8, -1), 2.6, (1, .97, .9)); light((-.8, .3, -.3), .6, (.8, .9, 1))
cam = D.objects.new('c', D.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70
oak = D.materials['Castle_Barrel_Mat']; cur = oak.copy(); nt = cur.node_tree; t = [n for n in nt.nodes if n.type == 'TEX_IMAGE' and 'Oak' in n.image.name][0]; t.image = D.images.load(HERE + '/Textures/Castle_Barrel_Cursed.png')
b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); g = nt.nodes.new('ShaderNodeTexImage'); g.image = D.images.load(HERE + '/Textures/Castle_Barrel_Cursed_Glow.png'); nt.links.new(g.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.6
W = D.objects['Castle_Barrel']; P = [o for o in D.objects if 'Drop' in o.name]
def shot(name, d, c=(0, 0, .366), dist=2.6):
    c = Vector(c); cam.location = c + Vector(d).normalized() * dist; cam.rotation_euler = (c - cam.location).to_track_quat('-Z', 'Y').to_euler(); sc.render.filepath = os.path.join(OUT, name + '.png'); bpy.ops.render.render(write_still=True)
for o in P: o.location.x -= 1.2; o.hide_render = True
for m, n in ((oak, 'oak'), (cur, 'cursed')):
    W.data.materials[0] = m; shot(n + '_a', (0, -1, .42)); 
    if n == 'oak': shot('oak_front', (0, -1, .02)); shot('oak_top', (0, -.02, 1)); shot('oak_under', (0, -.02, -1)); shot('oak_side', (.9, -.5, .35))
W.hide_render = True
for m, n in ((oak, 'oak'), (cur, 'cursed')):
    for o in P: o.hide_render = False; o.data.materials[0] = m
    if n == 'oak':
        base = {o: o.location.copy() for o in P}
        for o in P: v = base[o] - Vector((0, 0, .366)); o.location = base[o] + Vector((v.x * .9, v.y * .9, v.z * 1.15))
    shot(n + '_pieces', (0, -1, .42), dist=4.2)

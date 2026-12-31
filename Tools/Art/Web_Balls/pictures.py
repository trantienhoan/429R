"""Web balls, the pictures: every ball from its FBX with the picture on, from five sides, in the dark and on snow, then sheets
next to the concept. Two steps (Blender has no Pillow):

    blender --background --factory-startup --python pictures.py -- <folder with the FBX and PNG files> <folder for the pictures>
    uv run --python 3.12 --with pillow python pictures.py <folder for the pictures>"""
import sys, os
HERE = os.path.dirname(os.path.abspath(__file__)); CONCEPT = os.path.join(HERE, '..', '..', '..', 'plan', 'game', '429-Web-Ball-Concept.png')
BALLS = {'Web_Shot': 'Web_Silk', 'Web_Shot_Poison': 'Web_Silk_Poison', 'Web_Cocoon': 'Web_Silk', 'Web_Cocoon_Eyes': 'Web_Silk'}
SIDES = {'front': (0, -1, 0), 'side': (1, 0, 0), 'back': (0, 1, 0), 'top': (0, -.02, 1), 'bottom': (0, -.02, -1), 'left': (-1, 0, 0), 'turned': (.55, -.8, .3)}
GROUND = {'dark': (20, 21, 40), 'snow': (240, 245, 252)}


def render(folder, out):
    import bpy
    from mathutils import Vector
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; os.makedirs(out, exist_ok=True)
    sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 16; sc.view_settings.view_transform = 'Standard'; sc.render.resolution_x = sc.render.resolution_y = 512; sc.render.film_transparent = True
    w = bpy.data.worlds.new('w'); sc.world = w; sky = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND')
    def lamp(e, c): l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.color = c; l.angle = .1; l.shadow_maximum_resolution = .0002; o = bpy.data.objects.new('l', l); sc.collection.objects.link(o); return o
    key, fill = lamp(1, (1, .98, .95)), lamp(1, (.85, .9, 1)); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 70; cam.data.clip_start = .01
    for name, picture in BALLS.items():
        bpy.ops.import_scene.fbx(filepath=os.path.join(folder, name.replace('_Poison', '') + '.fbx')); o = bpy.context.selected_objects[0]
        m = bpy.data.materials.new('m'); m.use_backface_culling = True; t = m.node_tree; i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.join(folder, picture + '.png'), check_existing=True)
        b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); t.links.new(i.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .9; b.inputs['Specular IOR Level'].default_value = .2; o.data.materials.clear(); o.data.materials.append(m)
        for ground in GROUND:
            sky.inputs[0].default_value, sky.inputs[1].default_value, key.data.energy, fill.data.energy = ((.5, .53, .62, 1), .6, 2.9, .6) if ground == 'dark' else ((.9, .93, 1, 1), .72, 1.5, .3)
            for side, d in SIDES.items():
                d = Vector(d).normalized(); cam.location = d * .5; q = (-cam.location).to_track_quat('-Z', 'Y'); cam.rotation_euler = q.to_euler()
                for l, way in ((key, (.45, -.75, -1)), (fill, (-1, .3, -.3))): l.rotation_euler = (q @ Vector(way)).to_track_quat('-Z', 'Y').to_euler()
                sc.render.filepath = os.path.join(out, '_%s_%s_%s.png' % (name, side, ground)); bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(o)


def sheets(out):
    from PIL import Image, ImageDraw
    pic = lambda n, s, g: Image.open(os.path.join(out, '_%s_%s_%s.png' % (n, s, g))).convert('RGBA')
    def on(g, size, items):
        im = Image.new('RGB', size, GROUND[g])
        for p, at in items: im.paste(p, at, p)
        return im
    for n in BALLS:
        for g in GROUND:
            for s in ('front', 'side', 'back', 'top', 'bottom'): p = pic(n, s, g); on(g, p.size, [(p, (0, 0))]).save(os.path.join(out, '%s_%s_%s.png' % (n, s, g)))
    concept = Image.open(CONCEPT).convert('RGB'); S = 250; rows = [(n, g) for n in BALLS for g in GROUND]; order = ('front', 'turned', 'side', 'back', 'left', 'top', 'bottom')
    big, small = concept.crop((300, 0, 1290, 510)), concept.crop((1290, 60, 1664, 490)); T = 72; head = 530 + 2 * T
    im = Image.new('RGB', (S * len(order), head + S * len(rows)), GROUND['dark']); im.paste(big, (10, 10)); im.paste(small, (1190, 50)); d = ImageDraw.Draw(im); d.text((1190, 12), 'ABOVE: the concept.  BELOW: the new balls, first 60 pixels wide', fill='white')
    for k, g in enumerate(GROUND):
        d.rectangle((0, 530 + k * T, S * len(order), 530 + k * T + T), fill=GROUND[g]); x = 8
        for n in BALLS:
            for s in ('front', 'turned', 'side', 'back', 'left', 'top'): q = pic(n, s, g).resize((78, 78), Image.LANCZOS); im.paste(q, (x, 527 + k * T), q); x += T          # the ball fills about 0.77 of a picture
    for r, (n, g) in enumerate(rows):
        d.rectangle((0, head + r * S, S * len(order), head + r * S + S), fill=GROUND[g])
        for c, s in enumerate(order): q = pic(n, s, g).resize((S, S), Image.LANCZOS); im.paste(q, (c * S, head + r * S), q); d.text((c * S + 6, head + r * S + 4), '%s %s' % (n, s), fill='white' if g == 'dark' else 'black')
    im.save(os.path.join(out, 'Contact_Sheet.png'))
    for f in os.listdir(out):
        if f.startswith('_'): os.remove(os.path.join(out, f))


if '--' in sys.argv: a = sys.argv[sys.argv.index('--') + 1:]; render(a[0], a[1])
else: sheets(sys.argv[1])

import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]; sc = bpy.context.scene; c = next(o for o in bpy.data.objects if o.type == 'CAMERA' and o.name.startswith('Cam ' + a[0])); sc.camera = c; k = float(a[2]) if len(a) > 2 else 1
if len(a) > 3: c.location.z = float(a[3]); c.location.x += float(a[5]) if len(a) > 5 else 0; c.data.ortho_scale = float(a[4]); r = (1900, int(float(a[6])) if len(a) > 6 else 1000)
else: r = [int(v * k) for v in c['res']]
sc.render.resolution_x, sc.render.resolution_y = r; sc.render.image_settings.file_format = 'JPEG'; sc.render.filepath = f'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/shots/wall_{a[1]}.jpg'; bpy.ops.render.render(write_still=True)

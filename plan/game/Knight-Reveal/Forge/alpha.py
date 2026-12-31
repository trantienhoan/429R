import bpy as b
from pathlib import Path
p=Path(__file__).resolve().parent
s=b.context.scene
s.render.film_transparent=True
s.render.image_settings.color_mode='RGBA'
for ob in s.objects:
 if ob.name.startswith(('Pine backdrop','Clover dust')):ob.hide_render=True
for f,name in [(1,'420-Transparent'),(49,'Knight-Transparent')]:
 s.frame_set(f);s.render.filepath=str(p/(name+'.png'));b.ops.render.render(write_still=True)


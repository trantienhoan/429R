import bpy as b
from pathlib import Path
p=Path(__file__).resolve().parent
s=b.context.scene
print('Active',s.name,'scenes',list(b.data.scenes.keys()),'missing',[(im.name,im.filepath) for im in b.data.images if im.source=='FILE' and not im.packed_file],flush=True)
assert s.name.startswith('02')
s.render.resolution_percentage=50
s.cycles.samples=6
s.render.image_settings.file_format='PNG'
s.render.filepath=str(p/'work'/'f')
s.frame_start=1;s.frame_end=84
b.ops.render.render(animation=True)

import bpy
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Bee_Enemy_NEW.blend'); m=bpy.data.objects['bee_smol'].data; print('## game bee tris',sum(len(p.vertices)-2 for p in m.polygons))

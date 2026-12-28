import bpy
from mathutils import Vector
s=bpy.data.objects['Pie_Knight_Sword']
h=bpy.data.objects['Pie_Knight'].evaluated_get(bpy.context.evaluated_depsgraph_get())
A=s.matrix_world.inverted()
print('Camera',A@bpy.context.scene.camera.location)
for v in h.data.vertices:
 p=A@h.matrix_world@v.co
 if (p-Vector((0,0,.355))).length<.067:
  print(v.index,*(round(i*1000) for i in p))

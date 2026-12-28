arm=D['Pie_Knight_Armature']
def curl(n,angle):
 b=arm.pose.bones['mixamorig:RightHandIndex'+str(n)]
 world=arm.matrix_world@b.matrix
 t=Matrix.Translation(world.translation)
 axis=s.matrix_world.to_3x3()@Vector((0,0,1))
 b.matrix=arm.matrix_world.inverted()@t@Matrix.Rotation(math.radians(angle),4,axis)@t.inverted()@world
 bpy.context.view_layer.update()
curl(1,-21)
curl(2,-68)
curl(3,-41)


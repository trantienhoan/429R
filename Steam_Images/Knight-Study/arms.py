from mathutils import Vector
arm=D['Pie_Knight_Armature']
bone=arm.pose.bones['mixamorig:RightArm']
shift=Vector((.029,0,-.005))
bone.matrix=arm.matrix_world.inverted()@Matrix.Translation(shift)@arm.matrix_world@bone.matrix
bpy.context.view_layer.update()
for o in sc.objects:
    if o.name.startswith(('V6_Spark','V6_Sword_Glow')):o.location+=shift
    if o.name in ('Crescent','White hot edge','Blade echo','Trailing glint'):
        for v in o.data.vertices:v.co+=shift*max(0,min(1,(v.co.x+.1)/.4))
sword=s
s=bpy.data.objects.new('Left gauntlet',None)
sc.collection.objects.link(s)
s.parent=arm;s.parent_type='BONE';s.parent_bone='mixamorig:LeftHand'
bpy.context.view_layer.update()
s.matrix_world=Matrix.Translation((-.422,.15,.319))@Matrix.Rotation(.32,4,'Y')@Matrix.Rotation(.25,4,'Z')@Matrix.Scale(.75,4)
block('Mitten',(0,0,0),(.079,.069,.086),leather,.022)
for j in range(3):
    z=.024-j*.024
    block('Left Finger',(-.007,.026,z),(.062,.045,.0235),leather,.01)
    block('Left Knuckle',(-.012,.046,z),(.037,.012,.018),jade,.005)
block('Left Thumb',(.024,.035,.01),(.033,.036,.053),leather,.012,-.24)
block('Left thumb plate',(.026,.052,.013),(.022,.012,.033),gold,.005,-.24)
s=sword

s=bpy.data.objects.new('Sword shoulder',None);sc.collection.objects.link(s)
s.parent=arm;s.parent_type='BONE';s.parent_bone='mixamorig:RightArm'
bpy.context.view_layer.update()
s.matrix_world=Matrix.Translation((-.214,.143,.254))@Matrix.Rotation(-.40,4,'Y')
block('Shoulder trim',(.001,0,-.007),(.058,.063,.031),gold,.011)
block('Shoulder plate',(.001,0,.002),(.061,.065,.039),jade,.015)
s=sword

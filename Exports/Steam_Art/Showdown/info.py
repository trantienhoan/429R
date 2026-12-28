import bpy,os
from mathutils import Vector
D=bpy.data
for f in ['New_Snowman_Boss_Parts','Bugs/Bee_Snow','Bugs/Cockroach_Snow','Bugs/Spider_Snow','Snow_Fruit_Tree/Snow_Fruit_Tree','Snowballs/New_Snow_Pumpkins','Snowballs/New_Snow_Props','../../../Models/Candies/Wrapped/Wrapped_01','../../../Models/Castle_Barrels/Castle_Barrels']:
    file=os.path.abspath('Assets/Themes/Christmas/Models/'+f+'.fbx')
    bpy.ops.import_scene.fbx(filepath=file,use_anim=False)
    obs=[o for o in bpy.context.selected_objects if o.type=='MESH']
    print('DATA',f,len(obs), ' '.join(o.name for o in obs)[:680],set(m.name for o in obs for m in o.data.materials if m))
    for o in sorted(obs,key=lambda o:-o.dimensions.length)[:2]: print('BIG',o.name,tuple(round(k,3) for k in o.dimensions),[m.name for m in o.data.materials if m])
    for o in obs:
        if o.name.startswith(('Snowman','Boss_Arm','Spider','Bee','Cock','Pumpkin_Tree','Wrapped','Castle_Barrel','Snow_Ball_Face')) and 'Drop' not in o.name:
            print('OB',o.name,*(tuple(round(k,2) for k in v) for v in [o.matrix_world@(sum(map(Vector,o.bound_box),Vector())/8),o.rotation_euler,o.dimensions]))
            for j,m in enumerate(o.data.materials):
                if 'face' in m.name.lower():
                    ps=[p for p in o.data.polygons if p.material_index==j]
                    uv=[o.data.uv_layers.active.data[i].uv for p in ps for i in p.loop_indices]
                    print('UV',tuple(round(k,2) for k in o.matrix_world@(sum([p.center for p in ps],Vector())/len(ps))),[(round(min(a),3),round(max(a),3)) for a in zip(*uv)])

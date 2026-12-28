import csv
fruit=list(imp(mod+'Snowballs/New_Snow_Pumpkins',['Snow_Ball'],[mat(tex+'Snowballs/Snow_Pumpkins.png',.48)],c).values())[0]
mid=sum(map(Vector,fruit.bound_box),Vector())/8
fruit.data.transform(T(-mid))
fruits=[]
for row in csv.DictReader(open('plan/art/Pumpkin-Tree/Snow-Fruit/Unity-Slots.csv',encoding='utf-8-sig')):
    o=fruit if not fruits else fruit.copy()
    if o!=fruit:c.objects.link(o)
    o.parent=tree;o.location=(-float(row['X']),-float(row['Z']),float(row['Y'])-.225)
    o.scale=(1.25,1.25,1.04);fruits.append(o)
def title():
    bpy.ops.mesh.primitive_plane_add(size=1)
    plane=bpy.context.object;plane.name='429 | Clover title - camera layer';link(plane,c)
    plane.matrix_world=badge.matrix_world@Matrix.Diagonal((1,.5,1,1))
    m=mat(os.path.abspath('Steam_Images/Clover/429-Clover.png'),.9,True)
    bs=m.node_tree.nodes.get('Principled BSDF')
    m.node_tree.links.remove(bs.inputs['Base Color'].links[0]);bs.inputs['Base Color'].default_value=(0,0,0,1)
    bs.inputs['Specular IOR Level'].default_value=0
    plane.data.materials.append(m)
    for k in ['shadow','diffuse','glossy','transmission','volume_scatter']:setattr(plane,'visible_'+k,False)
    plane.parent=SC.camera;plane.matrix_parent_inverse=SC.camera.matrix_world.inverted()
    badge.hide_viewport=True
    for screen in D.screens:
        for a in screen.areas:
            if a.type=='VIEW_3D':
                a.spaces.active.region_3d.view_perspective='CAMERA'
                a.spaces.active.overlay.show_overlays=False
                a.spaces.active.shading.color_type='TEXTURE'
    return plane

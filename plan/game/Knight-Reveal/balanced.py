import bpy as b, math, os
from pathlib import Path
from mathutils import Vector
p=Path(__file__).resolve().parent
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.name='420 | Knight studio'
with b.data.libraries.load(str(p.parents[2]/'Exports/Steam_Art/Encore/Encore.blend'),link=False) as (src,dst):
    dst.objects=[x for x in src.objects if x.startswith('Pie_Knight')]
for o in dst.objects:
    s.collection.objects.link(o)
    o.hide_render=o.name.endswith(('Sword','Shield'))
    o.hide_set(o.hide_render)
a=b.data.objects['Pie_Knight_Armature']
a.data.pose_position='REST'
a.rotation_mode='XYZ'
a.rotation_euler=(math.pi/2,0,0)
a.location=(0,0,0)
b.context.view_layer.update()
h=b.data.objects['Pie_Knight_Helmet']
v=[h.matrix_world@Vector(x) for x in h.bound_box]
c=sum(v,Vector())/8
w=max(x.x for x in v)-min(x.x for x in v)
print('center',c,w,flush=True)
def aim(o,t):
    o.rotation_euler=(t-o.location).to_track_quat('-Z','Y').to_euler()
def cam(name,side):
    d=b.data.cameras.new(name)
    d.type='ORTHO'
    d.ortho_scale=w*1.58
    o=b.data.objects.new(name,d)
    s.collection.objects.link(o)
    o.location=c+Vector((0,side,0))
    aim(o,c)
    return o
front=cam('01 | Front',-1)
back=cam('02 | Rear',1)
for i,xyz in enumerate([(-.42,-.52,.55),(.44,-.36,.16),(.25,.36,.46),(-.36,.52,.05)]):
    d=b.data.lights.new('Softbox','AREA')
    d.energy=[9,4,12,5][i]
    d.shape='DISK'; d.size=.65
    o=b.data.objects.new('Softbox',d)
    s.collection.objects.link(o)
    o.location=c+Vector(xyz)
    aim(o,c)
s.world=b.data.worlds.new('Evergreen')
s.world.color=(.025,.06,.055)
s.render.engine='CYCLES'
s.cycles.samples=5
s.render.resolution_x=640
s.render.resolution_y=520
s.render.resolution_percentage=100
for name in ('42-Knight-Balanced',):
    im=b.data.images.load(str(p/(name+'.png')))
    im.use_fake_user=True
    im.pack()
for im in b.data.images:
    if im.source=='FILE' and not im.packed_file: im.pack()
for sc in b.data.screens:
    for ar in sc.areas:
        if ar.type=='VIEW_3D':
            ar.spaces.active.region_3d.view_perspective='CAMERA'
            ar.spaces.active.overlay.show_overlays=False
s.camera=front
s.render.filepath='//Preview.png'
b.context.preferences.filepaths.save_version=0
b.ops.wm.save_as_mainfile(filepath=str(p/'420-Knight-Balanced.blend'))
for camera in ():
    s.camera=camera
    s.render.filepath=str(p/('Model-'+camera.name.split()[-1]+'.png'))
    b.ops.render.render(write_still=True)

# Separate 3D timing study. The original character stays editable in the studio.
import bmesh
t=b.data.scenes.new('01 | 420 burst timing')
t.world=b.data.worlds.new('Teal')
t.world.use_nodes=True; t.world.node_tree.nodes.get('Background').inputs[0].default_value=(.006,.036,.028,1)
t.render.engine='CYCLES'
t.cycles.samples=8
t.render.resolution_x=960
t.render.resolution_y=540
t.render.resolution_percentage=100
t.render.fps=24
t.frame_end=72
def link(name,data):
    ob=b.data.objects.new(name,data)
    t.collection.objects.link(ob)
    return ob
for light in [x for x in s.objects if x.type=='LIGHT']:
    t.collection.objects.link(light)
camera=link('Burst camera',front.data.copy())
camera.matrix_world=front.matrix_world
camera.location=(-.17,-1,c.z-.02)
aim(camera,Vector((-.17,0,c.z-.02)))
camera.data.ortho_scale=.79
t.camera=camera
def material(name,color,metal):
    m=b.data.materials.new(name)
    m.use_nodes=True; node=m.node_tree.nodes.get('Principled BSDF'); node.inputs['Base Color'].default_value=(*color,1); node.inputs['Metallic'].default_value=metal; node.inputs['Roughness'].default_value=.3
    m.metallic=metal
    m.roughness=.28
    return m
gold=material('Warm gold',(.98,.51,.055),.48)
green=material('Enamel',(.013,.46,.042),.24)
cream=material('Paper',(.93,.78,.44),0)
def text3(word,x,z,size,mat,y,bevel):
    d=b.data.curves.new(word,'FONT')
    d.body=word
    d.align_x='CENTER'
    d.align_y='CENTER'
    d.size=size
    d.extrude=.006
    d.bevel_depth=bevel
    d.materials.append(mat)
    ob=link(word,d)
    ob.location=(x,y,z)
    ob.rotation_euler.x=math.pi/2
    return ob
def keys(ob,values):
    for f,k in values:
        ob.scale=(k,)*3
        ob.keyframe_insert(data_path='scale',frame=f)
for word,x in [('4',-.408),('2',-.228),('0',.006)]:
    for mat,y,r in [(gold,.01,.012),(green,-.002,.005)]:
        ob=text3(word,x,c.z,.281,mat,y,r)
        if word=='0':keys(ob,[(1,1),(23,1),(26,1.08),(29,0),(72,0)])
keys(text3('F O U R   T W E N T Y   K N I G H T',-.17,c.z-.169,.031,gold,0,.00055),[(1,0),(36,0),(44,1),(72,1)])
ctrl=link('Burst | head scale',None)
ctrl.location=c+Vector((.006,0,-.002))
dg=b.context.evaluated_depsgraph_get()
for orig in [h,b.data.objects['Pie_Knight']]:
    mesh=b.data.meshes.new_from_object(orig.evaluated_get(dg))
    mesh.transform(orig.matrix_world)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.co.z<c.z-.102 or (orig==h and v.co.z<c.z-.079 and v.co.y>-.058)],context='VERTS')
    for v in bm.verts:v.co-=c
    bm.to_mesh(mesh)
    bm.free()
    link('Study | '+orig.name,mesh).parent=ctrl
keys(ctrl,[(1,0),(23,0),(26,.45),(31,1.01),(36,.84),(41,.89),(72,.89)])
for i in range(11):
    ang=i*math.tau/11
    mesh=b.data.meshes.new('Torn edge')
    mesh.from_pydata([(0,0,0),(.021,0,.009),(.011,.005,-.009),(.006,0,-.004)],[],[(0,1,2,3)])
    mesh.materials.append(cream)
    ob=link('Rip fragment',mesh)
    for frame,rad in [(24,.045),(36,.18),(49,.22)]:
        ob.location=(rad*math.cos(ang),-.135,c.z+rad*.77*math.sin(ang))
        ob.rotation_euler.y=ang+frame*.14
        ob.keyframe_insert(data_path='location',frame=frame)
        ob.keyframe_insert(data_path='rotation_euler',frame=frame)
    keys(ob,[(1,0),(24,0),(29,1),(37,.85),(49,0),(72,0)])
for frame,name in [(1,'420'),(24,'Rip'),(31,'Overshoot'),(48,'Smile')]:
    t.timeline_markers.new(name,frame=frame)
b.context.window.scene=t
for f in (1,48):
    t.frame_set(f)
    t.render.filepath=str(p/('Balanced-%d.png'%f))
    b.ops.render.render(write_still=True)
t.render.filepath='//Timing/'
b.ops.wm.save_as_mainfile(filepath=str(p/'420-Knight-Balanced.blend'))



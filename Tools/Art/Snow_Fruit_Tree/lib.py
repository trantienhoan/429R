import bpy, math, csv, os
from mathutils import Vector
W=os.path.dirname(os.path.abspath(__file__))
SLOTS=[(int(r['Slot']),Vector((-float(r['X']),-float(r['Z']),float(r['Y'])))) for r in csv.DictReader(open('C:/Github_Repository/429R/plan/art/Pumpkin-Tree/Snow-Fruit/Unity-Slots.csv'))]
def mat(name,c,emit=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=.9
    if emit: b.inputs['Emission Color'].default_value=(*c,1); b.inputs['Emission Strength'].default_value=emit
    return m
def setup(res=(700,560)):
    s=bpy.context.scene
    try: s.render.engine='BLENDER_EEVEE'
    except TypeError: s.render.engine='BLENDER_EEVEE_NEXT'
    s.render.resolution_x,s.render.resolution_y=res; s.render.resolution_percentage=100
    s.view_settings.view_transform='Standard'
    w=s.world or bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True
    bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.05,.085,.11,1); bg.inputs[1].default_value=1.0
    for o in list(bpy.data.objects):
        if o.type=='LIGHT': bpy.data.objects.remove(o)
    for n,rot,e,c in (('key',(math.radians(38),math.radians(-18),math.radians(-25)),2.3,(1,.98,.95)),('fill',(math.radians(62),0,math.radians(150)),1.1,(.6,.75,1))):
        l=bpy.data.lights.new(n,'SUN'); l.energy=e; l.color=c; l.use_shadow=False; o=bpy.data.objects.new(n,l); o.rotation_euler=rot; s.collection.objects.link(o)
def balls(r=.21,color=(.86,.84,.97)):
    m=mat('ball',color); out=[]
    for i,p in SLOTS:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=r,location=p); o=bpy.context.object; o.name='slotball_%d'%i; o.data.materials.append(m); out.append(o)
    return out
def look(cam,at,frm,lens=None,ortho=None):
    cam.location=frm; d=Vector(at)-Vector(frm); cam.rotation_euler=d.to_track_quat('-Z','Y').to_euler()
    if ortho: cam.data.type='ORTHO'; cam.data.ortho_scale=ortho
    else:
        cam.data.type='PERSP'; cam.data.lens=lens or 40
VIEWS={'front':((0,0,2.6),(0,-14,2.6),7.6),'right':((0,0,2.6),(14,0,2.6),7.6),'back':((0,0,2.6),(0,14,2.6),7.6),'left':((0,0,2.6),(-14,0,2.6),7.6),'top':((0,0,0),(0,-.01,16),7.6)}
def shots(tag,names=None,extra=True):
    s=bpy.context.scene; c=bpy.data.cameras.new('shot'); cam=bpy.data.objects.new('shot',c); s.collection.objects.link(cam); s.camera=cam; fs=[]
    for n in names or VIEWS:
        if n in VIEWS: at,fr,o=VIEWS[n]; look(cam,at,fr,ortho=o)
        elif n=='eye': look(cam,(0,0,2.9),(1.2,-5.6,1.6),lens=24)
        elif n=='under': look(cam,(0,0,4),(2.2,-2.6,1.2),lens=20)
        elif n=='rear3': look(cam,(0,0,2.6),(8,10,5),lens=50)
        elif n=='low': look(cam,(0,0,2.75),(0,-8.4,1.0),lens=42)
        elif n=='front3': look(cam,(0,0,2.6),(8,-12,5),lens=55)
        s.render.filepath=f'{W}/r_{tag}_{n}.png'; bpy.ops.render.render(write_still=True); fs.append(s.render.filepath)
    return fs

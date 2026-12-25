"""Pictures of the pieces: whole ball, cracked, bursting, lying about.  blender -b --factory-startup --python view_pieces.py -- <out folder> [pieces .blend] [ball .blend]"""
import bpy, sys, numpy as np, os
from mathutils import Vector, Euler
J='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/snowballs/'; a=sys.argv[sys.argv.index('--')+1:]; OUT=a[0]; P=a[1] if len(a)>1 else J+'Snow_Pieces.blend'; B=a[2] if len(a)>2 else J+'Snow_Pumpkins.blend'
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
with bpy.data.libraries.load(P) as (s,t): t.objects=list(s.objects)
with bpy.data.libraries.load(B) as (s,u): u.objects=['Snow_Ball','Snow_Ball_Face']
E=bpy.data.objects.new('E',None); 
def put(o,at,turn=(0,0,0),pivot=(0,0,.2)):
    c=o.copy(); sc.collection.objects.link(c); c.parent=None; R=Euler(turn).to_matrix().to_4x4(); from mathutils import Matrix
    c.matrix_world=Matrix.Translation(at)@R@Matrix.Translation(-Vector(pivot))@Matrix.Translation(o.location); return c
rs=np.random.RandomState(4); Y=(0,0,.35)
for row,S in enumerate(('Evil','Ball')):
    y=row*1.15; ps=[o for o in t.objects if o.name.startswith(f'Snow_{S}_Piece')]; f=[o for o in t.objects if o.name==f'Snow_{S}_Crack_Face'][0]
    for o in u.objects: put(o,(0,y,.2),Y)
    for k,face in enumerate((11,9)):
        for o in ps: put(o,(.75+.7*k,y,.2),Y)
        c=put(f,(.75+.7*k,y,.2),Y); c['Face']=face
    for o in ps:
        d=Vector(o.location)-Vector((0,0,.2)); put(o,Vector((2.3,y,.32))+d*.8,Y)
    x=3.0
    for i,o in enumerate(ps):
        c=o.copy(); sc.collection.objects.link(c); c.rotation_euler=rs.uniform(-3,3,3); c.location=(x+(i%4)*.36,y+(i//4)*.42-.2,0); bpy.context.view_layer.update(); z=min((c.matrix_world@Vector(v.co)).z for v in c.data.vertices); c.location.z-=z
bpy.ops.mesh.primitive_plane_add(size=30); g=bpy.context.object; m=bpy.data.materials.new('g'); m.use_nodes=True; next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=(.10,.11,.15,1); g.data.materials.append(m)
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.45,.5,.62,1); w.node_tree.nodes['Background'].inputs[1].default_value=.7
s=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); s.data.energy=2.6; s.rotation_euler=(.75,-.25,.5); sc.collection.objects.link(s)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera=c; c.data.lens=50; sc.render.engine='BLENDER_EEVEE'; sc.view_settings.view_transform='Standard'
def shot(n,at,look,W,H,lens=50): c.data.lens=lens; c.location=at; c.rotation_euler=(Vector(look)-Vector(at)).to_track_quat('-Z','Y').to_euler(); sc.render.resolution_x=W; sc.render.resolution_y=H; sc.render.filepath=OUT+n; bpy.ops.render.render(write_still=True)
shot('all.png',(2.0,-5.2,3.0),(2.0,.55,.15),1800,900,45); shot('crack.png',(1.1,-2.2,.75),(1.1,0,.2),1200,600,50); shot('lie.png',(3.5,-1.7,1.2),(3.5,0,.08),1200,700,45)

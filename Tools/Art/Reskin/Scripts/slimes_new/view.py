"""Pictures of the slimes.   blender -b <job>/Slimes.blend --python view.py -- <out folder>"""
import bpy, sys, math, numpy as np
from mathutils import Vector, Matrix
D=sys.argv[-1]; S=bpy.context.scene; S.render.engine=[e for e in('BLENDER_EEVEE','BLENDER_EEVEE_NEXT') if e in [i.identifier for i in S.render.bl_rna.properties['engine'].enum_items]][0]; S.view_settings.view_transform='Standard'; S.render.image_settings.file_format='JPEG'
try: S.eevee.taa_render_samples=16
except Exception: pass
w=bpy.data.worlds.new('w'); S.world=w; w.use_nodes=True; bg=next(n for n in w.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs[0].default_value=(.004,.006,.045,1); bg.inputs[1].default_value=1
def lamp(e,r,c): l=bpy.data.lights.new('l','SUN'); l.energy=e; l.color=c; o=bpy.data.objects.new('l',l); o.rotation_euler=r; S.collection.objects.link(o)
lamp(2.7,(.75,-.35,0),(1,1,1)); lamp(1.3,(1.2,.9,0),(.85,.85,1)); lamp(.8,(-1.2,0,3.1),(.7,.7,1)); lamp(.8,(3.0,0,0),(.8,.8,1))
O=bpy.data.objects; FLY=[O[n] for n in('Slime_Body','Slime_Wing_L','Slime_Wing_R')]; BIG=[O['Giant_Slime_Below'],O['Giant_Slime_Upper']]
for o in FLY+BIG: o.hide_render=True
cam=O.new('cam',bpy.data.cameras.new('cam')); S.collection.objects.link(cam); S.camera=cam; cam.data.lens=70
def put(parts,at,scale,turn=0,face=0,paint=None,open_=0.):
    M=Matrix.Translation(at)@Matrix.Rotation(math.radians(turn),4,'Z')@Matrix.Scale(scale,4)
    for o in parts:
        n=o.copy(); n.parent=None; S.collection.objects.link(n); n.hide_render=False; B=Matrix.Translation(o.matrix_basis.translation); B=B@Matrix.Rotation(-math.radians(open_),4,'X') if 'Below' in o.name else B; n.matrix_world=M@B; n['Face']=face
        if paint: n['Paint']=paint
def shot(name,W,H,at,frm,lens=70):
    cam.data.lens=lens; cam.location=frm; cam.rotation_euler=(Vector(at)-Vector(frm)).to_track_quat('-Z','Y').to_euler(); S.render.resolution_x=W; S.render.resolution_y=H; S.render.filepath=D+'/'+name+'.jpg'; bpy.ops.render.render(write_still=True)
def clear():
    for o in [o for o in S.collection.objects if o.type=='MESH' and o not in FLY+BIG]: O.remove(o)
# like the cards: calm and attack
put(FLY,(-1.05,0,.6),3.6); put(FLY,(1.05,0,.6),3.6,face=1); put(BIG,(-1.05,0,-1.15),1.95); put(BIG,(1.05,0,-1.15),1.95,face=1); shot('cards',1100,1100,(0,0,-.12),(0,-9,.15)); clear()
for k,(t) in enumerate((-35,90,180)): put(FLY,(-2.1+k*2.1,0,.75),3.4,t); put(BIG,(-2.1+k*2.1,0,-1.1),1.85,t)
shot('around',1300,900,(0,0,0),(0,-10,2.4)); clear()
for i in range(8): put(FLY,(-3.3+(i%4)*2.2,0,2.6-(i//4)*1.45),3.6,face=i); put(BIG,(-3.3+(i%4)*2.2,0,-.75-(i//4)*1.75),1.85,face=i)
shot('faces',1400,1100,(0,0,.25),(0,-16.5,.6)); clear()
P=[(.79,.02,.027,1),(1,.69,.013,1),(.033,.17,1,1),(.87,.35,.03,1),(.05,.37,.32,1),(1,1,1,1)]
for i,p in enumerate(P): put(FLY,(-2.75+i*1.1,0,.55),2.2,-12,face=i%2,paint=p); put(BIG,(-2.75+i*1.1,0,-.62),1.05,12,face=(i+1)%2,paint=p)
shot('colours',1500,620,(0,0,.0),(0,-13,.9)); clear()
for x,t,o in((-3.0,0,42),(-1.0,-60,42),(1.0,110,42),(3.0,-30,14)): put(BIG,(x,0,-.3),1.6,t,face=6,open_=o)
shot('maw',1700,520,(0,0,.12),(0,-17,1.6)); clear()

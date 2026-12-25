"""Pictures of the props (Snow_Props.blend): whole ones and broken ones.  blender -b --factory-startup <Snow_Props.blend> --python view.py -- <folder>"""
import bpy, sys, math
from mathutils import Vector, Matrix
OUT=sys.argv[-1]; S=bpy.context.scene; ob={o.name:o for o in bpy.data.objects}; T=Matrix.Translation
S.world=bpy.data.worlds.new('w'); S.world.use_nodes=True; next(n for n in S.world.node_tree.nodes if n.type=='BACKGROUND').inputs[0].default_value=(.16,.17,.27,1)
def sun(e,r,c=(1,1,1)): L=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); L.data.energy=e; L.data.color=c; L.rotation_euler=r; S.collection.objects.link(L)
sun(3.6,(.75,.15,-.5)); sun(1.0,(1.2,0,2.4),(.7,.75,1))
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); S.collection.objects.link(c); S.camera=c; c.data.type='ORTHO'; S.view_settings.view_transform='Standard'
for e in('BLENDER_EEVEE','BLENDER_EEVEE_NEXT'):
    try: S.render.engine=e; break
    except TypeError: pass
SETS=[['Snow_Plain'],['Snow_Round'],['Snow_Boulder'],['Snow_Candle_Bowl'],['Snow_Music_Player','Snow_Music_Player_Face'],['Snow_Sack'],['Snow_Giant_Head','Snow_Giant_Jaw','Snow_Giant_Eyes']]
BROKEN=[[n for n in ob if n.startswith(p)] for p in('Snow_Plain_Piece','Snow_Boulder_Piece','Snow_Candle_Piece','Snow_Music_Piece','Snow_Sack_Piece')]
home={n:o.matrix_world.copy() for n,o in ob.items()}
for o in ob.values():
    if o.parent: o.parent=None
def shoot(sets,name,turn,tilt,spread=0.):
    for o in ob.values(): o.hide_render=True
    for j,g in enumerate(sets):
        P=[home[n]@v.co for n in g for v in ob[n].data.vertices]; lo=Vector([min(p[i] for p in P) for i in range(3)]); hi=Vector([max(p[i] for p in P) for i in range(3)]); m=(lo+hi)/2; s=1/max(hi-lo); g0='Giant' in g[0]
        for n in g:
            H=home[n]; d=(H.translation-m)*spread if spread else Vector((0,0,0)); ob[n].hide_render=False
            ob[n].matrix_world=T((j*1.3,0,0))@Matrix.Rotation(turn+(math.pi if g0 else 0),4,'Z')@Matrix.Scale(s*(1/(1+spread) if spread else 1),4)@T(d-m)@H
    k=len(sets); c.data.ortho_scale=k*1.3; S.render.resolution_x=k*330; S.render.resolution_y=350; c.location=((k-1)*.65,-10*math.cos(tilt),10*math.sin(tilt)); c.rotation_euler=(math.pi/2-tilt,0,0); S.render.filepath=f'{OUT}/{name}.png'; bpy.ops.render.render(write_still=True)
shoot(SETS,'n_front',0,.2); shoot(SETS,'n_three',.7,.35); shoot(SETS,'n_side',math.pi/2,.1); shoot(SETS,'n_back',math.pi,.2); shoot(BROKEN,'n_pieces',.4,.35,.55); shoot(BROKEN,'n_whole',.4,.35)
# the giant's jaw, 0 and 29 degrees (his own bone's place and swing)
for o in ob.values(): o.hide_render=True
J=ob['Snow_Giant_Jaw']; G=[ob[n] for n in('Snow_Giant_Head','Snow_Giant_Jaw','Snow_Giant_Eyes')]; PV=Vector((-.087,2.052,5.766)); W0=.25; rest=[v.co.copy() for v in J.data.vertices]; c.data.ortho_scale=7.5; S.render.resolution_x=S.render.resolution_y=560
for i,(deg,turn,tilt) in enumerate(((0,0,.05),(29,0,.05),(0,.8,.1),(29,.8,-.1),(29,1.57,-.1),(29,.5,-.45))):
    A=T((0,0,-8.4)); R=Matrix.Rotation(math.pi+turn,4,'Z')
    for o in G: o.hide_render=False; o.matrix_world=R@A
    X=T(PV)@Matrix.Rotation(math.radians(-deg),4,'X')@T(-PV)
    for v,q in zip(J.data.vertices,rest): v.co=q*(1-W0)+(X@q)*W0        # (part of the bone's swing, as the skin does it)
    c.location=(0,-20*math.cos(tilt),20*math.sin(tilt)); c.rotation_euler=(math.pi/2-tilt,0,0); S.render.filepath=f'{OUT}/g{i}.png'; bpy.ops.render.render(write_still=True)

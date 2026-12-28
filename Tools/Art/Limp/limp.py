"""The limp of the spider and cockroach mini bosses under 30% health (user, 2026-12-25: "create and add limping (a move animation
when their health drop below 30%) animation for them (spider, cockroach)"). Made from the user's own walk: the two hurt legs on
its left (a front one curled up and shaking, where the player sees it, the back one dragged behind, stretched), the body hanging towards them, a quick
heave forward and a slow, sagging drag, once per clip. In place, like every clip: Spider Brain moves the bug, and its speed goes
up and down with the same Pace (Unity: SpiderBrain.Limp.cs has the same three numbers).
Never saves the user's .blend: in the open file, run it from the Text editor to get the action there too (it only adds one).
  blender -b <Spider_Enemy_NEW.blend | Cockroach_Enemy_NEW.blend> --python limp.py -- <out .fbx> [<folder for pictures>]"""
import bpy, sys, math
from mathutils import Vector, Matrix, Euler
A=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); sc=bpy.context.scene; P=arm.pose.bones; spider='Spider' in arm.name
TAU=2*math.pi; FRAMES=60; PACE,PACE_AT=.62,.20       # how uneven (0 = steady), when in the clip it is fastest
if spider: BASE,NAME,BODY,STEPS,TUCK,DRAG='Spider_Walk','Spider_Limp','Butt',2,'M_IK.L','B_IK.L'
else: BASE,NAME,BODY,STEPS,TUCK,DRAG='Cockroach_Run.001','Cockroach_Limp','Spine',3,'M_IK.L','M2_IK.L.001'
STRETCH=1.6 if spider else 1.                       # the walk's steps, as long as the run's
wave=lambda t,at:math.cos(TAU*(t-at)); phase=lambda t:t+PACE/TAU*(math.sin(TAU*(t-PACE_AT))+math.sin(TAU*PACE_AT))
bump=lambda t,at,w:max(0.,1-abs((t-at+.5)%1-.5)/w)**2*(3-2*max(0.,1-abs((t-at+.5)%1-.5)/w))        # a soft push of half width w
ad=arm.animation_data or arm.animation_data_create(); was=(ad.use_nla,ad.action); ad.use_nla=False
def wear(a): ad.action=a; setattr(ad,'action_slot',a.slots[0]) if a.slots else None
base=bpy.data.actions[BASE]; wear(base); f0,f1=base.frame_range; ch=lambda b:(b.location.copy(),b.rotation_quaternion.copy(),b.rotation_euler.copy(),b.scale.copy())
rest=lambda b:b.bone.matrix_local; feet=[b.name for b in P if 'IK' in b.name]
def base_pose(p): f=f0+(p%1)*(f1-f0); sc.frame_set(int(f),subframe=f-int(f)); return {b.name:ch(b) for b in P},{n:P[n].matrix.translation.copy() for n in feet}
mean={n:sum((base_pose(i/12)[1][n] for i in range(12)),Vector())/12 for n in feet}
def pose(t):
    """Every bone's own values at t (0..1), from the walk at the limp's uneven pace."""
    ph=phase(t)*STEPS; now,at=base_pose(ph); wear(new)
    for b in P: b.location,b.rotation_quaternion,b.rotation_euler,b.scale=[x.copy() for x in now[b.name]]
    heave=bump(t,.16,.26); sag=bump(t,.62,.34); shake=math.sin(TAU*7*t)*.5+math.sin(TAU*11*t+1)*.5
    foot={n:Vector((v.x,mean[n].y+(v.y-mean[n].y)*STRETCH-(.045 if spider and n.startswith('B_') else 0),v.z)) for n,v in at.items()}
    m=mean[TUCK]; foot[TUCK]=Vector((m.x*(.74 if spider else .80),m.y+(-.035 if spider else -.045)+.014*wave(t,.2),(.115 if spider else .075)+.022*heave-.018*sag+.008*shake))        # curled up, shaking
    m=mean[DRAG]; back=(.075 if spider else .070); foot[DRAG]=Vector((m.x*(1.12 if spider else 1.10),m.y+back+(.045 if spider else .035)*(heave-.6*sag),m.z+.012*bump(t,.40,.10)))   # dragged, pulled after the heave
    for n,v in foot.items(): b=P[n]; b.location=rest(b).to_3x3().inverted()@(v-rest(b).translation)
    bpy.context.view_layer.update(); b=P[BODY]; h=b.matrix.translation.copy(); k=1. if spider else .85
    dz=k*(-.010+.034*heave-.042*sag); dy=k*(-.040*heave+.018*sag); dx=k*(.014+.020*sag-.016*heave)
    roll=math.radians(k*(8+15*sag-10*heave)); pitch=math.radians(k*(-9*heave+8*sag)); yaw=math.radians(k*(3+7*wave(t,.62)))
    b.matrix=Matrix.Translation(h+Vector((dx,dy,dz)))@Euler((pitch,roll,yaw)).to_matrix().to_4x4()@Matrix.Translation(-h)@b.matrix
    bpy.context.view_layer.update(); b=P['Head']; h=b.matrix.translation.copy()
    b.matrix=Matrix.Translation(h)@Euler((math.radians(k*(10*sag-10*heave+2)),math.radians(-k*(6*sag)),math.radians(k*(-8*wave(t,.62)+2.5*shake*sag)))).to_matrix().to_4x4()@Matrix.Translation(-h)@b.matrix
    return {b.name:ch(b) for b in P},{n:foot[n] for n in feet}
old=bpy.data.actions.get(NAME); old and bpy.data.actions.remove(old); new=bpy.data.actions.new(NAME); new.use_fake_user=True; new.slots.new('OBJECT',arm.name) if hasattr(new,'slots') else None
keys=[]
for f in range(0,FRAMES,2): wear(base); keys.append((f,pose(f/FRAMES)[0]))
keys.append((FRAMES,keys[0][1])); wear(new); last={}
for f,v in keys:
    for b in P:
        loc,q,e,s=v[b.name]; b.location=loc; b.scale=s
        if b.rotation_mode=='QUATERNION':
            q=q.copy(); q.negate() if b.name in last and last[b.name].dot(q)<0 else None; last[b.name]=q; b.rotation_quaternion=q; b.keyframe_insert('rotation_quaternion',frame=f)
        else: b.rotation_euler=e; b.keyframe_insert('rotation_euler',frame=f)
        b.keyframe_insert('location',frame=f); b.keyframe_insert('scale',frame=f)
new.use_frame_range=True; new.frame_start,new.frame_end=0,FRAMES; new.use_cyclic=True
# ---- check: feet reached, nothing under the floor
worst={}; body=next(o for o in arm.children if o.name.endswith('_Smol')); floor=[]
for f in range(FRAMES+1):
    sc.frame_set(f)
    for n in feet:
        tip=next((b for b in P if any(c.type=='IK' and c.subtarget==n for c in b.constraints)),None)
        if tip: worst[n]=max(worst.get(n,0),(tip.tail-P[n].head).length)
    if f%5==0: e=body.evaluated_get(bpy.context.evaluated_depsgraph_get()); M=e.matrix_world; floor.append(round(min((M@v.co).z for v in e.data.vertices),3))
    low=min(b.tail.z for b in P if 'Up_04' in b.name); worst['low']=min(worst.get('low',9),low)
print('##',NAME,'feet missed by (m):',{k:round(v,3) for k,v in worst.items()},'lowest skin',min(floor),floor,'stride per clip at size 1:',.546*2 if spider else .38*3)
def pictures(D):
    """12 moments seen from its hurt side in front, one under the other from above."""
    import os
    for o in bpy.data.objects: o.hide_render=o.type=='MESH' and not o.name.endswith('_Smol')
    S=sc; S.render.engine='BLENDER_WORKBENCH'; S.display.shading.light='STUDIO'; S.display.shading.color_type='TEXTURE'; S.display.shading.show_cavity=True; S.render.film_transparent=False
    cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); S.collection.objects.link(cam); S.camera=cam; cam.data.lens=50; S.render.resolution_x,S.render.resolution_y=420,300
    bpy.ops.mesh.primitive_plane_add(size=3,location=(0,0,-.005)); bpy.context.object.hide_render=False
    for v,frm in(('a',(1.05,-1.25,.62)),('b',(.15,-1.55,.45)),('c',(1.2,1.1,.7))):
        cam.location=frm; cam.rotation_euler=(Vector((0,.06,.12))-Vector(frm)).to_track_quat('-Z','Y').to_euler()
        for i in range(12): sc.frame_set(i*5); S.render.filepath=os.path.join(D,f'{v}{i:02d}.png'); bpy.ops.render.render(write_still=True)
if A:
    # only the skeleton with this clip and the walk it came from (to prove the export against the game's own clip)
    for t in list(ad.nla_tracks): ad.nla_tracks.remove(t)
    ad.action=None; ad.use_nla=True
    for a in(new,base):
        t=ad.nla_tracks.new(); s=t.strips.new(a.name,int(a.frame_range[0])+(0 if a==new else 200),a); a.slots and setattr(s,'action_slot',a.slots[0]); s.name=a.name; t.name=a.name
    bpy.ops.object.select_all(action='DESELECT') if bpy.context.object is None or bpy.context.object.mode=='OBJECT' else None
    arm.hide_set(False); arm.select_set(True); bpy.context.view_layer.objects.active=arm
    bpy.ops.export_scene.fbx(filepath=A[0],use_selection=True,object_types={'ARMATURE'},apply_scale_options='FBX_SCALE_NONE',bake_space_transform=False,add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,bake_anim_force_startend_keying=True)
    print('## wrote',A[0]); wear(new); ad.use_nla=False
    if len(A)>1: pictures(A[1])
else: ad.use_nla,ad.action=was

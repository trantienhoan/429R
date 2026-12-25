import bpy, sys, numpy as np; from mathutils import Vector; from mathutils.bvhtree import BVHTree
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/spider1/'; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Spider_Enemy_NEW.blend'); s=bpy.context.scene
ar=next(o for o in bpy.data.objects if o.type=='ARMATURE'); old=bpy.data.objects['Spider_Smol']
for o in list(bpy.data.objects):
    if o.type in('MESH','LIGHT','CAMERA') and o is not old: o.hide_render=True
with bpy.data.libraries.load(D+'Spider_Snow.blend') as (a,b): b.objects=['Spider_Snow','Spider_Snow_Face']
bo,fa=b.objects; miss=[g.name for o in(bo,fa) for g in o.vertex_groups if g.name not in ar.data.bones]; print('## groups without a bone',miss)
for o in(bo,fa): s.collection.objects.link(o); o.parent=ar; m=o.modifiers.new('Armature','ARMATURE'); m.object=ar
stage(); cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.lens=50; s.render.resolution_x=s.render.resolution_y=420; s.eevee.taa_render_samples=8
ad=ar.animation_data; ad.use_tweak_mode=False if hasattr(ad,'use_tweak_mode') else None
for t in ad.nla_tracks: t.mute=True
old.hide_render=True
pal=[pb for pb in ar.pose.bones]
def setf(act,f):
    ac=bpy.data.actions[act]; ad.action=ac
    try: ad.action_slot=ac.slots[0]
    except Exception: pass
    s.frame_set(f); bpy.context.view_layer.update()
if 'pics' in sys.argv:
    L_=[('Spider_Idle',30,0),('Spider_Run',8,0),('Spider_Run',22,0),('Spider_Alert',20,2),('Spider_Attack',14,1),('Spider_Attack',28,1),('Spider_Attack',45,1),('Spider_Attack_2',36,1),('Spider_Hit',6,3),('Spider_Shoot_Web_Ball',55,1),('Spider_Death',40,5),('Spider_Death',88,6)]
    for i,(a,f,k) in enumerate(L_):
        setf(a,f); fa['Face']=k; fa.update_tag(); c=ar.matrix_world@ar.pose.bones['Head'].head; c=Vector((c.x,c.y+.08,c.z)); d=Vector((.7,-1,.3)).normalized(); cam.location=c+d*1.35; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); s.render.filepath=D+f'a_{i}.png'; bpy.ops.render.render(write_still=True)
else:                                   # numbers on every 2nd frame of every clip: lowest point old/new, parts through the ball
    part=[x.value for x in bo.data.attributes['part'].data]; NM=['ball','berry','fang','head','leafF','leg','thorax']
    for ac in bpy.data.actions:
        r=ac.frame_range; lo=[];ov=[];wf=[]
        for f in range(int(r[0]),int(r[1])+1,3):
            setf(ac.name,f); dg=bpy.context.evaluated_depsgraph_get(); z={}
            for o in(old,bo): e=o.evaluated_get(dg); me=e.to_mesh(); P=np.array([v.co[:] for v in me.vertices]); z[o.name]=P[:,2].min(); W=P if o is bo else None; e.to_mesh_clear()
            lo.append((z['Spider_Smol'],z['Spider_Snow'])); T={n:BVHTree.FromPolygons([Vector(v) for v in W],[list(p.vertices) for p,k in zip(bo.data.polygons,part) if NM[k]==n]) for n in('ball','head','leg')}
            ov.append((len(T['ball'].overlap(T['head'])),len(T['ball'].overlap(T['leg'])),len(T['head'].overlap(T['leg']))))
        lo=np.array(lo); ov=np.array(ov); print('##',ac.name.ljust(24),'lowest old/new',lo.min(0).round(3),' new lower than old by',round(float((lo[:,0]-lo[:,1]).max()),3),' ball-head',ov[:,0].max(),' ball-leg',ov[:,1].max(),' head-leg',ov[:,2].max())

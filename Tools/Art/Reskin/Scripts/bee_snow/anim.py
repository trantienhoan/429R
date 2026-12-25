import bpy, sys, numpy as np; from mathutils import Vector; from mathutils.bvhtree import BVHTree
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/bee1/'; exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
bpy.ops.wm.open_mainfile(filepath='K:/Repository/429R/Assets/Blender/Bee_Enemy_NEW.blend'); s=bpy.context.scene
ar=next(o for o in bpy.data.objects if o.type=='ARMATURE'); old=bpy.data.objects['bee_smol']
for o in list(bpy.data.objects):
    if o.type in('MESH','LIGHT','CAMERA') and o is not old: o.hide_render=True
with bpy.data.libraries.load(D+'Bee_Snow.blend') as (a,b): b.objects=['Bee_Snow','Bee_Snow_Face']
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
    L_=[('Bee_Fly',36,0),('Bee_Fly',48,0),('Bee_Fly_2',76,4),('Bee_Alert',300,2),('Bee_Attack',420,1),('Bee_Attack',432,1),('Bee_Hit',10,3),('Bee_Dodge_Left',472,2),('Bee_Idle',120,7),('Bee_Walk',230,0),('Bee_Wings_Off',620,3),('Bee_Ground_Attack',575,1),('Bee_Ground_Alert',690,2),('Bee_Ground_Hit',742,3),('Bee_Death',350,5),('Bee_Death',395,6),('Bee_Death_Ground_v1',390,6),('Bee_Death_Original',390,6),('Bee_Ground_Attack_v1',570,1),('Bee_Attack',410,1)]
    for i,(a,f,k) in enumerate(L_):
        setf(a,f); fa['Face']=k; fa.update_tag(); c=ar.matrix_world@ar.pose.bones['Spine'].head; c=Vector((c.x,c.y+.06,c.z)); d=Vector((.7,-1,.4)).normalized(); cam.location=c+d*1.75; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); s.render.filepath=D+f'a_{i}.png'; bpy.ops.render.render(write_still=True)
else:                                   # numbers on every 2nd frame of every clip: lowest point old/new, parts through the ball
    part=[x.value for x in bo.data.attributes['part'].data]; NM=['belly','fang','feeler','gold','head','leg','nose','thorax','wing']; W0=len(bo.data.vertices)
    PR=(('belly','head'),('belly','leg'),('wing','head'),('wing','belly'),('wing','gold'),('head','leg'),('gold','head'))
    pv=np.zeros(W0,int); [pv.__setitem__(list(p.vertices),k) for p,k in zip(bo.data.polygons,part)]
    for ac in sorted(bpy.data.actions,key=lambda a:a.name):
        low={}
        r=ac.frame_range; lo=[];ov=[]
        for f in range(int(r[0]),int(r[1])+1,4):
            setf(ac.name,f); dg=bpy.context.evaluated_depsgraph_get(); z={}
            for o in(old,bo): e=o.evaluated_get(dg); me=e.to_mesh(); P=np.array([v.co[:] for v in me.vertices]); z[o.name]=P[:,2].min(); W=P; e.to_mesh_clear()
            [low.__setitem__(NM[k],min(low.get(NM[k],9),round(float(W[pv==k,2].min()),3))) for k in range(len(NM))]
            lo.append((z[old.name],z[bo.name])); T={n:BVHTree.FromPolygons([Vector(v) for v in W],[list(p.vertices) for p,k in zip(bo.data.polygons,part) if NM[k]==n]) for n in('belly','head','gold','wing','leg')}
            ov.append([len(T[a].overlap(T[b])) for a,b in PR])
        lo=np.array(lo); ov=np.array(ov); print('##',ac.name.ljust(24),'lowest old/new',lo.min(0).round(3),' new lower by',round(float((lo[:,0]-lo[:,1]).max()),3),' '.join(f'{a}-{b} {x}' for (a,b),x in zip(PR,ov.max(0))),' under floor:',{k:v for k,v in low.items() if v<-.012})

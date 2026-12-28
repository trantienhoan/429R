old=SW.matrix_world.copy()
X,Y,Z=Vector((1,0,0)),Vector((0,1,0)),Vector((0,0,1))
rotw('Hips',Y,32)
ARM.location+=Vector((-.05,0,.14));upd()
rotw('Head',Y,-15)
rotw('LeftArm',Y,43)
rotw('LeftUpLeg',X,-64)
rotw('RightUpLeg',X,64)
rotw('RightLeg',X,-80)
rotw('RightArm',Y,-32)
rotw('RightHand',Y,22)
rotw('RightHand',Z,-19)
upd()
delta=SW.matrix_world@old.inverted()
for ob in SC.objects:
    if ob.name.startswith(('V6_Spark','V6_Sword_Glow')):ob.matrix_world=delta@ob.matrix_world
print('TIP',SW.matrix_world@Vector((0,0,-.32)),head_w('RightHand'),head_w('Head'),flush=True)
def color(n,c,p):
    m=bpy.data.materials.new(n);m.use_nodes=True
    b=m.node_tree.nodes.get('Principled BSDF')
    b.inputs['Base Color'].default_value=(*c,1)
    b.inputs['Emission Color'].default_value=(*c,1)
    b.inputs['Emission Strength'].default_value=p
    return m
white=color('Ice white',(.94,.99,1),.85)
coal=color('Coal',(.003,.005,.012),0)
gold=color('Surprise',(1,.45,.015),3)
mint=color('Flash',(.44,1,.19),4)
green=color('Emerald',(.01,.65,.11),1.4)
N=Vector((-.67,.742,0)); R=Vector((-.742,-.67,0))
def ball(n,p,r,m):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,radius=r,location=p)
    ob=bpy.context.object;ob.data.materials.append(m);ob.parent=BOSS;ob.matrix_parent_inverse=BOSS.matrix_world.inverted()
    for f in ob.data.polygons:f.use_smooth=True
M=BOSS.matrix_world.copy()
def move(a,b,off,scale=1):
    vs=[BOSS.data.vertices[i] for i in range(a,b)]
    c=sum((M@v.co for v in vs),Vector())/len(vs)
    for v in vs:v.co=M.inverted()@(c+off+scale*(M@v.co-c))
    return c
for i,sg in enumerate([-1,1]):
    c=move(2292+i*26,2318+i*26,-N*.4)+N*.065
    ball('Boing',c,.236 if i else .265,white)
    p=c+N*(.211 if i else .237)+R*(.09 if i else .105)-Z*.043
    ball('Pupil',p,.092,coal)
    ball('Glint',p+N*.073+Z*.046,.029,white)
    move(2344+i*26,2370+i*26,Z*.168+N*.06)
move(2396,2450,R*.89+N*.26+Z*.025,1.19)
move(2450,2684,-N*.48)
ball('Gasp',Vector((3.94,-5,3.78))+N*.031,.169,coal)
move(2684,3148,Z*.18-R*.15)
BOSS.data.update()
_HD=head_w('Head')
# Tilt the carrot in the picture plane to show its profile.
vs=[BOSS.data.vertices[i] for i in range(2396,2450)]
c=sum((M@v.co for v in vs),Vector())/len(vs)
for v in vs:v.co=M.inverted()@(c+Z*.11+N*.35+R*.16+1.24*(Matrix.Rotation(1.17,3,Z)@(M@v.co-c)))
move(2684,3148,Z*.09-R*.09)
rotw('LeftArm',Y,-39)
rotw('LeftArm',Z,33)
# Tapered ribbons with a bright leading edge.
def trail(n,points,width,mat):
    me=bpy.data.meshes.new(n);obj=bpy.data.objects.new(n,me);SC.collection.objects.link(obj)
    verts=[];faces=[]
    for i in range(65):
        t=i/64;s=1-t;a,b,c,d=[Vector(p) for p in points]
        p=a*s**3+3*b*t*s*s+3*c*t*t*s+d*t**3
        tangent=(b-a)*s*s+2*(c-b)*s*t+(d-c)*t*t
        side=tangent.cross(Y).normalized()*width*math.sin(t*math.pi)**.72*(1.55-t)
        verts.extend([p-side,p+side])
        j=i*2
        if i:faces.append((j-2,j-1,j+1,j))
    me.from_pydata(verts,[],faces);me.materials.append(mat);obj.visible_shadow=False
trail('Crescent',[(.313,.28,.467),(.222,.23,.698),(-.4,-.05,.685),(-.64,.04,.35)],.029,green)
trail('White hot edge',[(.313,.287,.467),(.222,.237,.68),(-.4,-.043,.666),(-.64,.047,.35)],.009,mint)
trail('Blade echo',[(.276,.26,.458),(.216,.25,.633),(-.15,.04,.612),(-.36,0,.52)],.005,mint)
trail('Trailing glint',[(.2,.19,.625),(-.02,.18,.74),(-.48,-.08,.611),(-.585,.04,.46)],.004,mint)
move(2684,3148,Z*.125-R*.04)
for n in ['Crescent','White hot edge','Blade echo','Trailing glint']:
    for v in bpy.data.objects[n].data.vertices:
        v.co.z+=.061*max(0,1-((v.co.x+.227)/.54)**2)

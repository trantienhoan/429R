import mathutils
D=bpy.data
base=os.path.abspath('Assets')
snow=base+'/Themes/Christmas/'
with D.libraries.load(base+'/Blender/Knight_429.blend') as (src,dst):dst.objects=[n for n in src.objects if n.startswith('Pie_Knight')]
for ob in dst.objects:
    if ob.type!='MESH':continue
    orig=D.objects[ob.name.split('.')[0]]
    assert len(orig.data.vertices)==len(ob.data.vertices)
    if orig.name=='Pie_Knight_Chest_Piece' and [g.name for g in ob.vertex_groups]==[g.name for g in orig.vertex_groups]:
        mat=orig.data.materials[0];orig.data=ob.data.copy();orig.data.materials[0]=mat
    else:
        for a,b in zip(orig.data.vertices,ob.data.vertices):a.co=b.co
    orig.data.update()
for ob in SC.objects:
    if ob.name.startswith(('ST_Pumpkin','V6_Tree','XS_Art_Tree','XS_Art_Snowball','XS_Snowball','V6_Boss','ST_Boss','XS_Art_Present')):ob.hide_render=True
def group(n):
    c=D.collections.new(n);SC.collection.children.link(c);return c
def link(o,c):
    for k in list(o.users_collection):k.objects.unlink(o)
    c.objects.link(o)
def empty(n,c):
    o=D.objects.new(n,None);c.objects.link(o);o.empty_display_size=.1;return o
def mat(path,gain=.26,cut=False):
    m=D.materials.new('429 | '+os.path.basename(path));m.use_nodes=True
    nt=m.node_tree;b=nt.nodes.get('Principled BSDF');img=nt.nodes.new('ShaderNodeTexImage')
    img.image=D.images.load(path,check_existing=True);img.location=(-420,200)
    for nm in ['Base Color','Emission Color']:nt.links.new(img.outputs[0],b.inputs[nm])
    b.inputs['Emission Strength'].default_value=gain
    b.inputs['Roughness'].default_value=.48
    if cut:nt.links.new(img.outputs[1],b.inputs['Alpha'])
    return m
def imp(path,keep,mats,c,uv=None):
    bpy.ops.import_scene.fbx(filepath=path+'.fbx',use_anim=False,use_image_search=False)
    obs=list(bpy.context.selected_objects);out={}
    for o in obs:
        if o.type!='MESH' or (keep and o.name.split('.')[0] not in keep):continue
        me=o.data
        mw=o.matrix_world.copy();o.parent=None;o.modifiers.clear();o.matrix_world=Matrix.Identity(4);me.transform(mw)
        for i in range(len(me.materials)):me.materials[i]=mats[min(i,len(mats)-1)]
        if uv:
            for p in me.polygons:
                if len(mats)==1 or p.material_index==1:
                    for j in p.loop_indices:
                        a=me.uv_layers.active.data[j];a.uv=(a.uv.x*uv[0]+uv[2],a.uv.y*uv[1]+uv[3])
        link(o,c);out[o.name]=o
    for o in obs:
        if o not in out.values():D.objects.remove(o,do_unlink=True)
    return out
def T(v):return Matrix.Translation(Vector(v))
def rot(i,d):return Matrix.Rotation(math.radians(d),4,i)
def size(k):return Matrix.Scale(k,4)
c=group('01 | Snowman Boss - winter edition')
giant=empty('Snowman | recoil',c)
tex=snow+'Textures/'
mod=snow+'Models/'
bossmat=mat(tex+'Snowman_Boss/Snowman_Boss.png',.36)
face=mat(tex+'Snowman_Boss/Snowman_Boss_Faces.png',.42,True)
parts=imp(mod+'New_Snowman_Boss_Parts',None,[bossmat],c)
for n,o in parts.items():
    o.parent=giant
    if n=='Snowman_Face':
        o.data.materials[0]=face
        for a in o.data.uv_layers.active.data:a.uv=(.75+.25*a.uv.x,.5*a.uv.y)
    if n=='Snowman_Nose':o.matrix_world=T((.716,-.65,2.385))@rot('Z',76)@rot('X',-17)@size(1.38)@T((0,.58,-2.15))
    if n=='Snowman_Hat':o.matrix_world=T((-.1,0,2.79))@rot('Y',-15)@T((0,0,-2.7))
seed=parts['Boss_Arm_Ball']
for sign,side in [(-1,'R'),(1,'L')]:
    start=Vector((sign*.55,0,1.64));end=Vector((sign*(.91 if sign<0 else 1.17),-.06,2.18 if sign<0 else 1.215))
    for j,k in enumerate(['Shoulder','Elbow','Fist']):
        ob=parts['Snowman_'+k+'.'+side]
        mid=Vector([(min(v.co[i] for v in ob.data.vertices)+max(v.co[i] for v in ob.data.vertices))/2 for i in range(3)])
        ob.matrix_world=T(start.lerp(end,j*.5))@T(-mid)
    for j in [1,3,5,7]:
        b=seed.copy();c.objects.link(b);b.matrix_world=T(start.lerp(end,j/8))@size(1.22)
seed.hide_render=True
c=group('02 | Winter minions')
bugs=[]
for nm,ix,iy in [('Bee',1,0),('Spider',0,1),('Cockroach',1,2)]:
    f=nm+'_Snow'
    o=list(imp(mod+'Bugs/'+f,None,[mat(tex+'Bugs/'+f+'_Body.png',.35),mat(tex+'Bugs/'+f+'_Faces.png',.7,True)],c,(1,1,.5*ix,-.25*iy)).values())[0]
    bugs.append(o)
c=group('03 | Snow fruit and sweets')
tree=list(imp(mod+'Snow_Fruit_Tree/Snow_Fruit_Tree',None,[mat(tex+'Rooftop/Snow_Fruit_Tree_Colours.png',.32)],c).values())[0]
barrel=list(imp(base+'/Models/Castle_Barrels/Castle_Barrels',['Castle_Barrel'],[mat(base+'/M_Textures/Castle_Barrels/Castle_Barrel_Oak.png')],c).values())[0]
candy=mat(base+'/Models/Candies/Wrapped/Wrapped_Candy_Palette.png',.42)
sweets=[list(imp(base+'/Models/Candies/Wrapped/Wrapped_0'+str(i),None,[candy],c).values())[0] for i in [1,4,7]]
exec(open(root+'/fruit.py').read())
c=group('04 | Clover title')
badge=empty('429 | Clover - overlay guide',c);badge.empty_display_type='IMAGE';badge.data=D.images.load(os.path.abspath('Steam_Images/Clover/429-Clover.png'));badge.empty_display_size=1;badge.empty_image_depth='FRONT'
def layout(cam,w,h,name):
    tall=h>w;wide=name=='Hero';tiny=name in ['Small','Icon']
    tr,br,bl,tl=cam.data.view_frame(scene=SC)
    def put(o,x,y,wid,z,pivot,roll=0,yaw=0,pitch=0):
        o.hide_render=tiny
        v=(tl+(tr-tl)*x+(bl-tl)*y)
        p=cam.matrix_world@(v*(-z/v.z))
        q=(cam.location-p).to_track_quat('Y','Z').to_matrix().to_4x4()@rot('Z',180)
        o.matrix_world=T(p)@q@rot('Y',roll)@rot('Z',yaw)@rot('X',pitch)@size(wid*z*(tr-tl).length/abs(v.z))@T(-Vector(pivot))
    put(giant,.306 if tall else .163,.223 if tall else .29,.204 if tall else (.066 if wide else (.116 if name=="Main" else .106)),5,(0,0,2.13),-9,12,2)
    for child in giant.children:child.hide_render=tiny or child==seed
    put(tree,.958,.33 if tall else .33,.091 if tall else .047,5.7,(0,0,3.3),4,15)
    for f in fruits:f.hide_render=tiny
    bee,spider,roach=bugs
    put(bee,.816 if tall else .855,.14 if tall else (.19 if wide else .158),.32 if tall else .165,1.65,(0,.03,.265),15,-19,-5)
    put(spider,.14 if tall else .514,.644 if tall else (.807 if wide else .845),.34 if tall else (.156 if wide else .195),1.36,(0,.1,.21),-9,10,5)
    put(roach,.887 if tall else .924,.605 if tall else .715,.366 if tall else .21,1.32,(0,.05,.204),22,-23,6)
    put(barrel,.078 if tall else .939,.733 if tall else .936,.32 if tall else .183,1.48,(0,0,.38),-16,18,17)
    for o,k in zip(sweets,[(.445,.339,25),(.63,.868,-24),(.952,.477,42)] if not tall else [(.104,.38,-23),(.88,.745,25),(.615,.075,40)]):
        put(o,k[0],k[1],.255 if tall else .137,1.32,(0,0,0),k[2],0,5)
    badge.hide_viewport=tiny or wide
    v=tl+(tr-tl)*(.5 if tall else .228)+(bl-tl)*(.835 if tall else .77)
    badge.matrix_world=cam.matrix_world@T(v*.14/abs(v.z))@size((.72 if tall else .42)*.14*(tr-tl).length/abs(v.z))
    upd()



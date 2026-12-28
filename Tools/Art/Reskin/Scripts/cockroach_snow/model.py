"""Christmas cockroach (one look for all): round head with a snow hood, sleek snow shell halves that still open, wings under them,
brown body, thick legs, ice jaws, gold-tipped feelers + a separate swap-face patch. Same skeleton, same bone names."""
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/bugkit.py').read())
D=JOB+'roach/'; B=bones('K:/Repository/429R/Assets/Blender/Cockroach_Enemy_NEW.blend')
HEAD_C,HEAD_R=V(0,-.088,.170),V(.106,.100,.102); ip=lambda s,x,y:float(np.interp(s,x,y))
# ---- head
hv,hf=pebble(44,11,True,.16); add(hv*HEAD_R+HEAD_C,hf,disc(hv,hf,(0,-1,.12),(0,0,1),(382,386),120,1.9,(422,70),50),'head',[{'Head':1}]*len(hv))
# ---- brown body: rings along the back, the front moves with the Spine, the rest with the Butt
ST=[(-.055,.132,.055,.045,.045),(0,.150,.095,.066,.072),(.062,.158,.117,.076,.088),(.13,.162,.126,.082,.094),(.21,.164,.119,.079,.092),(.285,.167,.094,.064,.074),(.34,.171,.055,.038,.044)]; NA=10; vs,ws,fs,us=[],[],[],[]
for j,(y,zc,rx,rt,rb) in enumerate(ST):
    for i in range(NA): a=(i+.5)*2*np.pi/NA; vs.append(V(rx*np.sin(a),y,zc+(rt if np.cos(a)>0 else rb)*np.cos(a))); ws.append({'Spine':1} if j<2 else {'Spine':.5,'Butt':.5} if j==2 else {'Butt':1})
bu=lambda a:8+92*(1-abs((a%(2*np.pi))/np.pi-1)); bv_=lambda y:215+290*(y+.055)/.43
for j in range(len(ST)-1):
    for i in range(NA):
        i2=(i+1)%NA; a0,a1=(i+.5)*2*np.pi/NA,(i+1.5)*2*np.pi/NA; fs.append([j*NA+i,j*NA+i2,(j+1)*NA+i2,(j+1)*NA+i]); us.append([(bu(a0),bv_(ST[j][0])),(bu(a1),bv_(ST[j][0])),(bu(a1),bv_(ST[j+1][0])),(bu(a0),bv_(ST[j+1][0]))])
for y,j,z in ((.372,len(ST)-1,.174),(-.07,0,.135)):
    vs.append(V(0,y,z)); ws.append({'Butt':1} if j else {'Spine':1}); t=len(vs)-1
    for i in range(NA): i2=(i+1)%NA; a0,a1=(i+.5)*2*np.pi/NA,(i+1.5)*2*np.pi/NA; fs.append([j*NA+i,j*NA+i2,t]); us.append([(bu(a0),bv_(ST[j][0])),(bu(a1),bv_(ST[j][0])),((bu(a0)+bu(a1))/2,bv_(.343) if j else bv_(-.052))])
add(vs,fs,us,'body',ws)
# ---- shell halves (right = x<0) and the wings under them
SX_=[0,.08,.2,.4,.6,.8,.93,1]; WF=[.70,.86,.97,1,.89,.60,.29,.03]; HF=[.62,.80,.95,1,.93,.70,.44,.20]
def shell_pt(s,ph,sc=1.,dn=0.):
    W=.160*ip(s,SX_,WF); H=.118*ip(s,SX_,HF); W,H=max(.004,W*sc-dn),max(.012,H*sc-dn); a=np.radians(ph); return V(-(.0035+W*np.sin(a)),.014+.408*s,.161+.044*s*s+H*np.cos(a))
PH=[0,30,58,82,99]; nS,nP=len(SX_),len(PH)
for Z in (0,1):
    sfx='.L' if Z else '.R'; top=[mir(shell_pt(s,p),Z) for s in SX_ for p in PH]; low=[mir(shell_pt(s,min(p,96),1,.013)+(V(-.001,0,0) if p==0 else 0),Z) for s in SX_ for p in PH]; n=len(top); ix=lambda i,j:i*nP+j; fs,us=[],[]
    U=lambda i,j:(108+140*PH[j]/PH[-1],270+230*SX_[i]); UL=lambda i,j:(262+68*PH[j]/PH[-1],20+220*SX_[i]); R=lambda i,k:(342+9*k,20+220*SX_[i])
    for i in range(nS-1):
        for j in range(nP-1): q=[(i,j),(i,j+1),(i+1,j+1),(i+1,j)]; fs.append([ix(*a) for a in q]); us.append([U(*a) for a in q]); fs.append([n+ix(*a) for a in q][::-1]); us.append([UL(*a) for a in q][::-1])
        for j in (0,nP-1): fs.append([ix(i,j),ix(i+1,j),n+ix(i+1,j),n+ix(i,j)]); us.append([R(i,0),R(i+1,0),R(i+1,1),R(i,1)])
    for i in (0,nS-1):
        for j in range(nP-1): fs.append([ix(i,j),ix(i,j+1),n+ix(i,j+1),n+ix(i,j)]); us.append([R(3,0),R(4,0),R(4,1),R(3,1)])
    add(top+low,fs,us,'lid',[{'wing_lid'+sfx:1}]*(2*n))
    WS=[.08,.3,.52,.74,.93]; WP=[14,46,80]; vs=[mir(shell_pt(s,14+(p-14)*ip(s,[.08,.3,.74,.93],[.55,1,.95,.5]),.97,.021),Z) for s in WS for p in WP]; n=len(vs); nrm=mir(V(.0014,0,-.0018),Z); vs=vs+[v+nrm for v in vs]; fs,us=[],[]
    UW=lambda i,j:(160+45*j,20+220*(WS[i]-.08)/.85)
    for i in range(len(WS)-1):
        for j in range(2): q=[(i,j),(i,j+1),(i+1,j+1),(i+1,j)]; q=q if Z else q[::-1]; fs.append([a*3+c for a,c in q]); us.append([UW(*a) for a in q]); fs.append([n+a*3+c for a,c in q][::-1]); us.append([UW(*a) for a in q][::-1])
    add(vs,fs,us,'wing',[{'wing'+sfx:1}]*(2*n))
# ---- legs, feelers, jaws
    for g,q in (('F_Up_0',''),('M_Up_0',''),('M2_Up_0',''),('M2_Up_0','.001')):
        P=[mir(B[g+'1.R'+q][0],Z)]+[mir(B[g+f'{i}.R'+q][1],Z) for i in (1,2,3,4)]; b=[g+f'{i}{sfx}{q}' for i in (1,2,3,4)]; t=[nz(P[i+1]-P[i]) for i in range(4)]; w=nz(np.cross(t[0],t[1])); K=.0215 if g!='F_Up_0' else .0195; side=nz(t[0]-t[1])
        K*=.66; kn=P[1]+(side*.016 if g[:2]!='M2' else mir(V(-.015,0,-.013),Z))                                                     # thin legs: a high sharp knee, a knobbly ankle, a needle foot
        a0,a1=nz(kn-P[0]),nz(P[2]-kn); m2=P[2]+side*.004
        rings=[(P[0]-a0*.012,a0,K*.95,K*.95,{b[0]:1},20),(P[0]+(kn-P[0])*.55,a0,K*.74,K*.80,{b[0]:1},60),(kn-a0*K*.7,a0+a1*.35,K*1.12,K*1.12,{b[0]:.8,b[1]:.2},84),(kn+a1*K*.7,a0*.35+a1,K*1.12,K*1.12,{b[0]:.2,b[1]:.8},96),
               (kn+(m2-kn)*.55,a1,K*.70,K*.78,{b[1]:1},118),(m2,a1+t[2],K*.86,K*.90,{b[1]:.5,b[2]:.5},138),(P[3],t[2]+t[3],K*.52,K*.52,{b[2]:.5,b[3]:.5},172)]
        tube(rings,side,'leg',tip=(P[4]+t[3]*.001,{b[3]:1},204),w=w)
        for c,d,wt in ((kn+(m2-kn)*.42,a1,{b[1]:1}),(m2+(P[3]-m2)*.35,t[2],{b[2]:1})):      # two thorns down the outside of the shin
            o=nz(np.cross(w,d)); o=o if o@side>0 else -o; r=K*.52; base=c+o*K*.50; tri=[base+d*r*1.3,base-d*r*.7+w*r,base-d*r*.7-w*r]; top=base+o*.022+d*.012
            add(tri+[top],[[0,1,3],[1,2,3],[2,0,3]],[[(SX+SW*k,176),(SX+SW*(k+1),176),(SX+SW*(k+.5),202)] for k in (0,1,2)],'leg',[wt]*4)
    sh=mir(V(-.016,-.012,0),Z); P=[mir(B['Anten_01.R'][0],Z)+sh]+[mir(B[f'Anten_0{i}.R'][1],Z)+sh for i in range(1,6)]; b=[f'Anten_0{i}{sfx}' for i in range(1,6)]; t=[nz(P[i+1]-P[i]) for i in range(5)]
    PENT=[(np.sin(a),np.cos(a)) for a in np.arange(5)*2*np.pi/5]; CP=[(0,1),(1,2),(2,3),(2,1),(1,0)]; w=V(1,0,0); r=[.0145,.0132,.0120,.0110,.0102,.0095]; vv=[82,86,90,82,86,90]
    rings=[(P[i],t[max(0,i-1)]+t[min(4,i)],r[i],r[i],({b[0]:1} if i==0 else {b[4]:1} if i==5 else {b[i-1]:.5,b[i]:.5}),20+i*22) for i in range(6)]; tube(rings,V(0,-.4,1),'feeler',tip=(P[5]+t[4]*.004,{b[4]:1},140),hexa=PENT,col=CP,w=w)
    kv,kf=pebble(12,5,False,.2); add(kv*.0205+P[5]+t[4]*.010,kf,[[(420+20*kv[i][0],190+20*kv[i][2]) for i in f] for f in kf],'gold',[{b[4]:1}]*len(kv))
    P=[mir(V(*p),Z) for p in ((-.036,-.140,.102),(-.045,-.158,.078),(-.034,-.162,.054))]; J,JF='Jaw'+sfx,'Jaw_Fang'+sfx
    tube([(P[0],P[1]-P[0],.0165,.0165,{J:1},20),(P[1],P[2]-P[0],.0135,.0135,{J:.4,JF:.6},50)],V(0,-1,0),'fang',x0=104,sw=14,tip=(P[2],{JF:1},84),hexa=PENT,col=CP,w=V(1,0,0))
    wts[-11:]=[dict({k:x*(1-h) for k,x in w_.items()},Head=h) for w_,h in zip(wts[-11:],[.5]*10+[.35])]      # half on the head: the clips tip the jaws up 45 degrees, over the eyes (to_unity/roach_jaws.py)
body=make('Cockroach_Snow',verts,faces,uvs,smooth,wts); at=body.data.attributes.new('part','INT','FACE'); NM=sorted(set(part)); at.data.foreach_set('value',[NM.index(p) for p in part])
bm=bmesh.new(); bm.from_mesh(body.data); pl=bm.faces.layers.int['part']; bmesh.ops.recalc_face_normals(bm,faces=[f for f in bm.faces if NM[f[pl]]!='wing']); bm.to_mesh(body.data); bm.free()
face=face_patch('Cockroach_Snow_Face',hv,hf,HEAD_C,HEAD_R); body['fbx']='roach/model.py'; body['src']='Cockroach_Snow'; face['src']='Cockroach_Snow_Face'
for o in (body,face): print('## ',o.name,len(o.data.vertices),'v',sum(len(p.vertices)-2 for p in o.data.polygons),'tris',{n:sum(len(p.vertices)-2 for p,a in zip(o.data.polygons,part) if a==n) for n in NM} if o is body else '')
# ---- paint
b=Bake([body],1024); b.names(); fp=np.array([NM.index(p) for p in part])[b.fa]; col=np.zeros((b.n,3),np.float32); q=lambda n:fp==NM.index(n); px=b.uvpx*512; BR=('A3564A','86413D','662E33','47202B')
def strip(m,x0,sw,cols): u=(px[m,0]-x0)/sw; v=px[m,1]; i=np.clip(np.floor(u).astype(int),0,len(cols)-1); f=u-i; return u,v,i,np.stack([C(h) for h in cols])[i],np.minimum(f,1-f)
fcn=np.array([p.center[:] for p in body.data.polygons])
# head: brown face, snow hood with a purple rim that arches over the eyes and dips between them
m=q('head'); p=(b.P[m]-HEAD_C); az=np.degrees(np.abs(np.arctan2(p[:,0]/HEAD_R[0],-p[:,1]/HEAD_R[1]))); z=p[:,2]; zb=np.interp(az,[0,4,12,27,40,49,66,90,180],[-.017,-.016,-.011,.001,.007,.005,-.004,-.012,-.012]); up=b.nf[m]@nz(V(0,-.25,.95)); r=(np.sin(b.fa[m]*12.9898)*43758.5)%1-.5
sn=ramp(np.clip(.5+.5*(z/HEAD_R[2]*.5+up*.5)+r*.08,0,1),(0,C('A08CE2')),(.4,C('CFC2F6')),(.65,C('EEE8FF')),(1,C('FDFCFF'))); sn=L(sn,C('FFFFFF'),S(.0045,.001,rim_dist(b,body.data,m))*.28)
br=ramp(np.clip(.5+.5*(z/HEAD_R[2]*.4+up*.6)+r*.10,0,1),(0,C('3A1720')),(.45,C('5E2A30')),(.8,C('7C3B38')),(1,C('8E4840'))); br=L(br,C('A05A4C'),S(.0045,.001,rim_dist(b,body.data,m))*.25)
c=L(br,C('5B2AB4'),S(-.0145,-.0125,z-zb)); c=L(c,C('8455DE'),S(-.0060,-.0045,z-zb)*S(.001,-.001,z-zb)*.6); col[m]=L(c,sn,S(-.0008,.0008,z-zb))
# body: dark brown, a groove every segment
m=q('body'); a=(px[m,0]-8)/92; y=(px[m,1]-215)/290; c=ramp(1-a,(0,C('44202A')),(.40,C('6E363A')),(1,C('8A4642'))); g=((y*8.2)%1); c=L(c,C('220B14'),S(.10,.04,np.minimum(g,1-g))*.8); c=L(c,C('9A5548'),S(.10,.13,g)*S(.22,.15,g)*.5); col[m]=c
# shell: four long strips, purple lower rim
m=q('lid'); x,yy=px[m,0],px[m,1]; c=np.zeros((m.sum(),3),np.float32); t=x<255; ph=(x-108)/140*PH[-1]; s=(yy-270)/230; i=np.clip(np.searchsorted(PH,ph)-1,0,3); base=np.stack([C(h) for h in ('FDFBFF','F0EAFF','DED4FB','C4B4F4')])[i]; f=np.min([np.abs(ph-k) for k in (30,58,82)],0)
base=L(base,C('B7A4EE'),S(.80,1.0,s)*.45); base=L(base,C('B7A4EE'),S(.10,0,s)*.45); base=L(base,C('A58FE8'),S(1.8,.7,f)*.75); base=L(base,C('FFFFFF'),np.max([S(1.2,2.0,ph-k)*S(4.5,2.6,ph-k) for k in (30,58)],0)*.6)
base=L(base,C('6A35C8'),S(87.6,88.4,ph)); base=L(base,C('8D5BE6'),S(88.0,88.8,ph)*S(91.4,90.2,ph)*.8); base=L(base,C('8566D8'),S(3.0,1.5,ph)); c[t]=base[t]
u=(x>255)&(x<336); k=(yy-20)/220; w_=(x-262)/68; und=ramp(k,(0,C('5B2AB4')),(.5,C('7C50D6')),(1,C('9A78E6'))); und=L(und,C('4A1F9A'),S(.05,.02,np.abs(((w_*3)%1)-.5))*.6); c[u]=und[u]; c[x>336]=C('5B2AB4'); col[m]=c
# wings: ice, violet veins
m=q('wing'); a=(px[m,0]-160)/90; s=(px[m,1]-20)/220; c=ramp(s,(0,C('8FA6F0')),(.45,C('BFD3FC')),(1,C('EAF4FF'))); th=(a-.08)/(s+.10); v=np.abs(((th*2.6)%1)-.5)*(s+.10)/2.6; c=L(c,C('7A5BD8'),S(.012,.005,v)*S(1.0,.75,s)); c=L(c,C('FFFFFF'),np.maximum(S(.04,.015,1-a),S(.03,.012,1-s))*.8); col[m]=c
m=q('leg'); u,v,i,c,rim=strip(m,SX,SW,BR); c=L(c,C('2E1220'),S(60,20,v)*.6); c=L(c,C('C67A63'),S(.12,.03,rim)*.45); c=L(c,C('C67A63'),(S(82,86,v)*S(98,94,v))*(i<2)*.45); c=L(c,C('1E0A18'),S(128,186,v)*.85); col[m]=c
m=q('feeler'); u,v,i,c,rim=strip(m,SX,SW,BR); col[m]=L(c,C('C67A63'),S(.12,.03,rim)*.35)
m=q('gold'); k=np.clip(.5+.5*b.nf[m]@nz(V(0,-.4,.9)),0,1); a_=(px[m]-[420,190])/20; col[m]=L(ramp(np.clip(.5+.5*a_[:,1],0,1),(0,C('D98508')),(.5,C('FFBE22')),(1,C('FFE272'))),C('FFF3B0'),S(.0035,.001,rim_dist(b,body.data,m))*.4)
m=q('fang'); u,v,i,c,rim=strip(m,104,14,('EAF6FF','C3DEFB','93B9EF')); c=L(c,C('7FA6E8'),S(46,20,v)*.6); col[m]=L(c,C('FFFFFF'),np.maximum(S(66,84,v),S(.14,.03,rim)*.7))
# feelers share the legs' strip: where both land on a texel the leg paint wins
save_half(b,col,D+'tex/Cockroach_Snow_Body.png','CFC2F6'); print('## used',round(float(b.mask.mean()),2))
body.data.materials.append(material('Cockroach Snow body',tex(D+'tex/Cockroach_Snow_Body.png','Cockroach_Snow_Body'),rough=.75)); face.data.materials.append(face_material('Cockroach Snow faces',tex(D+'tex/Cockroach_Snow_Faces.png','Cockroach_Snow_Faces'))); face_prop(face,0); face.parent=body
bpy.ops.wm.save_as_mainfile(filepath=D+'Cockroach_Snow.blend'); print('## saved')

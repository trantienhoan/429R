"""Christmas bee (one look for all): big snow head with a carrot nose, brown collar, red and white striped belly, ice sting,
violet leaf wings, thin needle legs, gold feeler balls, ice fangs + a separate swap-face patch. Same skeleton, same bone names."""
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/bugkit.py').read())
D=JOB+'bee1/'; B=bones('K:/Repository/429R/Assets/Blender/Bee_Enemy_NEW.blend')
HEAD_C,HEAD_R=V(0,-.147,.268),V(.116,.106,.110)
hv,hf=pebble(44,11,True,.16); add(hv*HEAD_R+HEAD_C,hf,disc(hv,hf,(0,-1,.12),(0,0,1),(382,386),120,1.9,(440,60),50),'head',[{'Head':1}]*len(hv))
tv,tf=pebble(22,5,True,.12); add(tv*V(.098,.084,.096)+V(0,-.004,.244),tf,disc(tv,tf,(0,-.2,1),(0,1,0),(320,200),52,1.57,(320,200),52),'thorax',[{'Spine':1}]*len(tv))
# ---- belly: rings along the three Butt bones so it can curl under to sting; every colour band starts on a ring
RG=[(.046,.240,.064,{'Spine':.6,'Butt':.4},215),(.088,.226,.104,{'Spine':.15,'Butt':.85},260),(.140,.205,.127,{'Butt':1},325),(.198,.178,.125,{'Butt':1},385),(.252,.149,.105,{'Butt':.5,'Butt1':.5},440),(.297,.122,.076,{'Butt1':1},480),(.334,.099,.044,{'Butt1':.5,'Butt2':.5},505)]
NA=10; vs,ws,fs,us=[],[],[],[]; cs=[V(0,y,z) for y,z,*_ in RG]
for j,(y,z,r,wt,v) in enumerate(RG):
    d=nz(cs[min(j+1,len(cs)-1)]-cs[max(j-1,0)]); up=nz(np.cross(d,V(-1,0,0))); up=up if up[2]>0 else -up
    for i in range(NA): a=(i+.5)*2*np.pi/NA; vs.append(cs[j]+V(1,0,0)*r*np.sin(a)+up*r*.97*np.cos(a)); ws.append(wt)
bu=lambda a:8+96*(1-abs((a%(2*np.pi))/np.pi-1))
for j in range(len(RG)-1):
    for i in range(NA): i2=(i+1)%NA; a0,a1=(i+.5)*2*np.pi/NA,(i+1.5)*2*np.pi/NA; fs.append([j*NA+i,j*NA+i2,(j+1)*NA+i2,(j+1)*NA+i]); us.append([(bu(a0),RG[j][4]),(bu(a1),RG[j][4]),(bu(a1),RG[j+1][4]),(bu(a0),RG[j+1][4])])
fs.append([(len(RG)-1)*NA+i for i in range(NA)]); us.append([(bu((i+.5)*2*np.pi/NA),503) for i in range(NA)])      # closed behind the sting
add(vs,fs,us,'belly',ws)
PENT=[(np.sin(a),np.cos(a)) for a in np.arange(5)*2*np.pi/5]; CP=[(0,1),(1,2),(2,3),(2,1),(1,0)]
s0,s1=B['Butt2'][0],B['Butt2'][1]; sd=nz(s1-s0); tube([(s0-sd*.012,sd,.036,.036,{'Butt1':.5,'Butt2':.5},20),(s0+sd*.045,sd,.027,.027,{'Butt2':1},60)],V(0,0,1),'fang',x0=262,sw=18,tip=(s1+sd*.012,{'Butt2':1},130),hexa=PENT,col=CP,w=V(1,0,0))
nd=nz(V(0,-1,-.04)); n0=HEAD_C+V(0,-.092,-.036); tube([(n0,nd,.023,.023,{'Head':1},140),(n0+nd*.040,nd,.0145,.0145,{'Head':1},200)],V(0,0,1),'fang',x0=470,sw=11,tip=(n0+nd*.082,{'Head':1},250),hexa=PENT,col=CP,w=V(1,0,0)); part[-10:]=['nose']*10
# ---- wings: flat leaves on the wing bones, two sides; the pictures are in true proportion (550 px per metre)
WG={'Up':([.006,.026,.046,.050,.044,.012],[.008,.068,.128,.156,.160,.104],(150,275)),'D':([.006,.022,.036,.040,.034,.008],[.008,.056,.102,.122,.122,.078],(150,30))}; PPM=550; OUTL={}
for Z in (0,1):
    sfx='.L' if Z else '.R'
    for k,(ld,tr,(ox,oy)) in WG.items():
        P=[B[f'{k}_Wing_01.R'][0]]+[B[f'{k}_Wing_0{i}.R'][1] for i in range(1,6)]; sp=nz(P[5]-P[0]); P[5]=P[5]+sp*.02; ch=V(0,1,-.38); ch=nz(ch-sp*(ch@sp)); nr=nz(np.cross(sp,ch))*.0016; T=[(p-P[0])@sp for p in P]; vs,ws,uv=[],[],[]
        for sgn in (1,-1):
            for i,p in enumerate(P):
                wt={f'{k}_Wing_01{sfx}':1} if i==0 else {f'{k}_Wing_05{sfx}':1} if i==5 else {f'{k}_Wing_0{i}{sfx}':.5,f'{k}_Wing_0{i+1}{sfx}':.5}
                for o in (-ld[i],tr[i]): t=T[i]+(.018 if (i==5 and o<0) else 0); vs.append(mir(p+ch*o+sp*(t-T[i])+nr*sgn,Z)); ws.append(wt); uv.append((ox+o*PPM,oy+t*PPM))
        fs,us=[],[]
        for sd_ in (0,12):
            for i in range(5): q=[sd_+2*i,sd_+2*i+1,sd_+2*i+3,sd_+2*i+2]; q=q if (sd_==0)!=(Z==0) else q[::-1]; [(fs.append(t),us.append([uv[a] for a in t])) for t in ([a for a in q if a!=sd_+2*i+1],[a for a in q if a!=sd_+2*i+2])]      # both sides split along the same line
        add(vs,fs,us,'wing',ws); OUTL[k]=[uv[2*i] for i in range(6)]+[uv[2*i+1] for i in range(5,-1,-1)]
# ---- legs, feelers, jaws
    for g in ('F_Up_0','M_Up_0','M2_Up_0'):
        P=[mir(B[g+'1.R'][0],Z)]+[mir(B[g+f'{i}.R'][1],Z) for i in (1,2,3,4)]; b=[g+f'{i}{sfx}' for i in (1,2,3,4)]; t=[nz(P[i+1]-P[i]) for i in range(4)]; w=nz(np.cross(t[0],t[1])); K=.0148 if g[0]=='M' else .0138; side=nz(t[0]-t[1])
        kn=P[1]+side*.013; a0,a1=nz(kn-P[0]),nz(P[2]-kn); m2=P[2]+side*.003
        rings=[(P[0]-a0*.012,a0,K*.95,K*.95,{b[0]:1},20),(kn-a0*K*.7,a0+a1*.35,K*1.12,K*1.12,{b[0]:.8,b[1]:.2},84),(kn+a1*K*.7,a0*.35+a1,K*1.12,K*1.12,{b[0]:.2,b[1]:.8},96),
               (kn+(m2-kn)*.55,a1,K*.70,K*.78,{b[1]:1},118),(m2,a1+t[2],K*.88,K*.92,{b[1]:.5,b[2]:.5},138),(P[3],t[2]+t[3],K*.55,K*.55,{b[2]:.5,b[3]:.5},172)]
        tube(rings,side,'leg',tip=(P[4]+t[3]*.001,{b[3]:1},204),w=w)
    A=[f'Anten_0{i}{sfx}' for i in (1,2,3,4)]; P=[mir(V(*p),Z) for p in ((-.034,-.128,.350),(-.044,-.122,.398),(-.060,-.138,.436),(-.068,-.174,.452))]; t=[nz(P[i+1]-P[i]) for i in range(3)]
    tube([(P[0],t[0],.0150,.0150,{A[0]:1},20),(P[1],t[0]+t[1],.0135,.0135,{A[0]:.7,A[1]:.3},60),(P[2],t[1]+t[2],.0125,.0125,{A[0]:.2,A[1]:.8},100),(P[3],t[2],.0115,.0115,{A[1]:1},140)],V(0,1,.6),'feeler',tip=(P[3]+t[2]*.004,{A[1]:1},150),hexa=PENT,col=CP,w=V(1,0,0))
    kv,kf=pebble(16,5,False,.2); add(kv*.027+P[3]+t[2]*.014,kf,[[(420+26*kv[i][0],200+26*kv[i][2]) for i in f] for f in kf],'gold',[{A[1]:1}]*len(kv))
    P=[mir(V(*p),Z) for p in ((-.034,-.214,.196),(-.039,-.231,.174),(-.025,-.238,.150))]; J,JF='Jaw'+sfx,'Jaw_Fang'+sfx
    tube([(P[0],P[1]-P[0],.0165,.0165,{J:1},20),(P[1],P[2]-P[0],.0135,.0135,{J:.4,JF:.6},50)],V(0,-1,0),'fang',x0=330,sw=14,tip=(P[2],{JF:1},84),hexa=PENT,col=CP,w=V(1,0,0))
body=make('Bee_Snow',verts,faces,uvs,smooth,wts); at=body.data.attributes.new('part','INT','FACE'); NM=sorted(set(part)); at.data.foreach_set('value',[NM.index(p) for p in part])
bm=bmesh.new(); bm.from_mesh(body.data); pl=bm.faces.layers.int['part']; bmesh.ops.recalc_face_normals(bm,faces=[f for f in bm.faces if NM[f[pl]]!='wing']); bm.to_mesh(body.data); bm.free()
face=face_patch('Bee_Snow_Face',hv,hf,HEAD_C,HEAD_R,FZ=.004,FH=.066); body['fbx']='bee1/model.py'; body['src']='Bee_Snow'; face['src']='Bee_Snow_Face'
for o in (body,face): print('## ',o.name,len(o.data.vertices),'v',sum(len(p.vertices)-2 for p in o.data.polygons),'tris',{n:sum(len(p.vertices)-2 for p,a in zip(o.data.polygons,part) if a==n) for n in NM} if o is body else '')
# ---- paint
b=Bake([body],1024); b.names(); fp=np.array([NM.index(p) for p in part])[b.fa]; col=np.zeros((b.n,3),np.float32); q=lambda n:fp==NM.index(n); px=b.uvpx*512; BR=('A3564A','86413D','662E33','47202B')
def strip(m,x0,sw,cols): u=(px[m,0]-x0)/sw; v=px[m,1]; i=np.clip(np.floor(u).astype(int),0,len(cols)-1); f=u-i; return u,v,i,np.stack([C(h) for h in cols])[i],np.minimum(f,1-f)
rnd=lambda m,k=12.9898:(np.sin(b.fa[m]*k)*43758.5)%1-.5
m=q('head'); p=b.P[m]-HEAD_C; up=b.nf[m]@nz(V(0,-.2,1)); k=np.clip(.5+.5*(p[:,2]/HEAD_R[2]*.5+up*.5)+rnd(m)*.09,0,1)
c=ramp(k,(0,C('8468D6')),(.25,C('B3A1EE')),(.5,C('D8CDFA')),(.75,C('EFE9FF')),(1,C('FDFCFF'))); col[m]=L(c,C('FFFFFF'),S(.0045,.001,rim_dist(b,body.data,m))*.28)
m=q('thorax'); k=np.clip(.5+.5*b.nf[m]@nz(V(0,-.1,1))+rnd(m)*.12,0,1); c=ramp(k,(0,C('351420')),(.5,C('5E2A33')),(1,C('87443F'))); col[m]=L(c,C('A86052'),S(.0045,.001,rim_dist(b,body.data,m))*.35)
# belly: white, red, white, red; darker underneath
m=q('belly'); a=1-(px[m,0]-8)/96; v=px[m,1]; red=((v>325)&(v<385))|(v>440); sh=np.clip(a+rnd(m)*.10,0,1)
wh=ramp(sh,(0,C('9C88E2')),(.35,C('CDBFF6')),(.7,C('EEE8FF')),(1,C('FFFFFF'))); rd=ramp(sh,(0,C('6E0A22')),(.4,C('A8142C')),(.75,C('D3202F')),(1,C('E93A3C'))); c=np.where(red[:,None],rd,wh)
e=np.min([np.abs(v-k) for k in (325,385,440)],0); c=np.where(red[:,None],L(c,C('5A0A22'),S(4,1,e)*.45),L(c,C('8E78DA'),S(4,1,e)*.45)); c=L(c,C('8E78DA'),S(262,222,v)*.6); col[m]=c
# wings: lilac frame, violet panes, a few veins
m=q('wing'); xy=px[m]; c=np.zeros((m.sum(),3),np.float32); dseg=lambda P_,a_,b_:(lambda a,e:np.linalg.norm(P_-a-np.clip(((P_-a)@e)/max(1e-9,e@e),0,1)[:,None]*e,axis=1))(np.array(a_,float),np.array(b_,float)-np.array(a_,float))
for k,(ld,tr,(ox,oy)) in WG.items():
    s=(xy[:,1]>268) if k=='Up' else (xy[:,1]<=268); X=xy[s]; O=OUTL[k]; dd=np.min([dseg(X,O[i],O[(i+1)%len(O)]) for i in range(len(O))],0); hh=max(o[1] for o in O)-oy; wd=1. if k=='Up' else .76
    Q=lambda x,y:(ox+x*1.1*wd,oy+y*hh); VN=[(Q(0,0),Q(14,.50)),(Q(14,.50),Q(4,.86)),(Q(14,.50),Q(44,.74)),(Q(44,.74),Q(40,.99)),(Q(44,.74),Q(80,.62)),(Q(2,.02),Q(38,.40)),(Q(38,.40),Q(66,.46))]
    dv=np.min([dseg(X,*z) for z in VN],0); t=(X[:,1]-oy)/hh; x=(X[:,0]-ox)/(88*wd)
    g=ramp(np.clip(t*.75+x*.30,0,1),(0,C('8E6CEB')),(.45,C('AE92F8')),(1,C('D3C3FF'))); g=L(g,C('E6DCFF'),S(16,5,dd)*.4)
    g=L(g,C('F1EAFF'),S(3.2,2.0,dv)); c[s]=L(g,C('FBF8FF'),S(6.2,5.0,dd))
col[m]=c
m=q('leg'); u,v,i,c,rim=strip(m,SX,SW,BR); c=L(c,C('2E1220'),S(60,20,v)*.6); c=L(c,C('C67A63'),S(.12,.03,rim)*.45); c=L(c,C('C67A63'),(S(82,86,v)*S(98,94,v))*(i<2)*.45); col[m]=L(c,C('1E0A18'),S(128,186,v)*.85)
m=q('feeler'); u,v,i,c,rim=strip(m,SX,SW,BR); col[m]=L(c,C('C67A63'),S(.12,.03,rim)*.35)
m=q('gold'); a_=(px[m]-[420,200])/26; col[m]=L(ramp(np.clip(.5+.5*a_[:,1]+rnd(m)*.1,0,1),(0,C('D07A06')),(.5,C('FFAE1C')),(1,C('FFD95E'))),C('FFF3B0'),S(.0040,.001,rim_dist(b,body.data,m))*.4)
m=q('nose'); u,v,i,c,rim=strip(m,470,11,('FFB73A','F08A16','C75F0A')); c=L(c,C('A9480A'),S(165,140,v)*.6); col[m]=L(c,C('FFD98A'),np.maximum(S(222,250,v)*.6,S(.14,.03,rim)*.5))
m=q('fang'); st=px[m,0]<322; c=np.zeros((m.sum(),3),np.float32); IC=('EAF6FF','C3DEFB','93B9EF')
u,v,i,k,rim=strip(m,330,14,IC); k=L(k,C('7FA6E8'),S(46,20,v)*.6); c[~st]=L(k,C('FFFFFF'),np.maximum(S(66,84,v),S(.14,.03,rim)*.7))[~st]
u,v,i,k,rim=strip(m,262,18,('BFE4FF','7DB8F8','4A84E4')); k=L(k,C('2E5CC8'),S(52,20,v)*.7); c[st]=L(k,C('FFFFFF'),np.maximum(S(96,130,v)*.8,S(.12,.03,rim)*.65))[st]; col[m]=c
save_half(b,col,D+'tex/Bee_Snow_Body.png','B9A2FA'); print('## used',round(float(b.mask.mean()),2))
body.data.materials.append(material('Bee Snow body',tex(D+'tex/Bee_Snow_Body.png','Bee_Snow_Body'),rough=.75)); face.data.materials.append(face_material('Bee Snow faces',tex(D+'tex/Bee_Snow_Faces.png','Bee_Snow_Faces'))); face_prop(face,0); face.parent=body
bpy.ops.wm.save_as_mainfile(filepath=D+'Bee_Snow.blend'); print('## saved')

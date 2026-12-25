"""The red Christmas mini bosses: the small bug's own model script with a few parts swapped (red shell under a dripping snow cap,
gold crown, longer ice fangs; the spider also gets the card's ribbed back instead of the snowball + holly).
Same skeleton, weights and face patch, so the 8 swap faces of the small bug are used as they are: one new 512 picture per boss.
  blender -b --factory-startup --python boss.py -- Spider|Cockroach|Bee [Green]      -> JOB/boss/[green/]<bug>/<Bug>_Snow_Boss[_Green].blend + tex/
Green = the green mini bosses (*_Boss): the same parts in green, a skull mask round the drawn eyes instead of the crown (after the
user's Skull_Mask, 2026-12-04: "to stand out"). Its holes let every eye drawing of the 8 faces show whole."""
import sys, os, shutil
a_=sys.argv[sys.argv.index('--')+1:]; BUG=a_[0]; GREEN='Green' in a_; NAME=BUG+'_Snow_Boss'+('_Green' if GREEN else ''); HERE='K:/Repository/429R/Tools/Art/Reskin/'; WORK='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/boss/'+('green/' if GREEN else '')+BUG.lower()+'/'; os.makedirs(WORK+'tex',exist_ok=True)
shutil.copyfile(HERE+f'Textures/{BUG}_Snow_Faces.png',WORK+f'tex/{BUG}_Snow_Faces.png')
OLD={'Spider':"D=JOB+'spider1/'",'Cockroach':"D=JOB+'roach/'",'Bee':"D=JOB+'bee1/'"}[BUG]; src=open(HERE+f'Scripts/{BUG.lower()}_snow/model.py',encoding='utf-8').read()
G=dict(zip('4E0720 8C0F29 C41A2D E43338 F66A60 3E0518 FF8A78 EA4340 D42A33 B2182C 7E0E27 5A0820 2A0412 A3152C 6A0C24 8C1830 22040F 3E0A1A 6A1626 5A0A22'.split(),'062A1C 0C4A2A 17703C 2A9650 68C486 04231A 9BE3AE 2F9C54 1F8446 146636 0A4326 053020 021A12 125C32 0A3D25 14603A 03170F 07301F 0F4A2C 062F1E'.split()))
def tint(t):                                                 # the red shell's colours -> green
    for a,b in G.items() if GREEN else (): t=t.replace(f"'{a}'",f"'{b}'")
    return t
def swap(a,b,n=1):
    global src; b=tint(b)
    assert src.count(a)==n,(src.count(a),a[:90]); src=src.replace(a,b)
def lines(start,end,new):                                    # from the line that starts with `start` up to (not with) the one that starts with `end`
    global src
    i=src.index('\n'+start)+1; j=src.index('\n'+end,i)+1; src=src[:i]+tint(new)+'\n'+src[j:]
swap(OLD,f"D={WORK!r}"); swap(f"make('{BUG}_Snow',",f"make('{NAME}',"); swap(f"tex/{BUG}_Snow_Body.png",f"tex/{NAME}_Body.png",2); swap(f"'{BUG}_Snow_Body'",f"'{NAME}_Body'"); swap(f"D+'{BUG}_Snow.blend'",f"D+'{NAME}.blend'")
swap(f"'{BUG} Snow body'",f"'{NAME.replace('_',' ')} body'"); swap(f"body['src']='{BUG}_Snow'",f"body['src']='{NAME}'")
KIT='''
# ==== boss parts
def crown(o,up,fr,R,H,grp,ox,oy,k=1.):
    """Five points, the front one taller, a stone on each. Thick at the foot, sharp at the top. Every half point shares one picture."""
    up=nz(up); fr=nz(fr-up*(fr@up)); sd=np.cross(up,fr); at=lambda a,r,h:o+(fr*np.cos(a)+sd*np.sin(a))*r+up*h; vs,fs,us=[],[],[]; T=lambda u,v:(ox+u*k,oy+v*k)
    def v(p): vs.append(p); return len(vs)-1
    A=[i*np.pi/5 for i in range(10)]; big=lambda i:1.30 if i==0 else 1.
    ob=[v(at(a,R*.94,0)) for a in A]; ib=[v(at(a,R*.78,0)) for a in A]; mid=[v(at(a,R*(1.06 if i%2==0 else 1.03),H*(.40 if i%2==0 else .44))) for i,a in enumerate(A)]; im=[v(at(a,R*.90,H*.42)) if i%2==0 else mid[i] for i,a in enumerate(A)]; tip=[v(at(a,R*1.20,H*big(i))) if i%2==0 else None for i,a in enumerate(A)]
    for i in range(0,10,2):
        for d,c in ((1,0),(-1,24)):
            j=(i+d)%10; f=lambda q,w:(fs.append(q if d>0 else q[::-1]),us.append(w if d>0 else w[::-1]))
            f([ob[i],ob[j],mid[j],mid[i]],[T(c+22,0),T(c,0),T(c,22),T(c+22,22)]); f([mid[i],mid[j],tip[i]],[T(c+22,22),T(c,22),T(c+22,58)])
            f([ib[j],ib[i],im[i],im[j]],[T(48,0),T(58,0),T(58,22),T(48,22)]); f([im[j],im[i],tip[i]],[T(48,22),T(58,22),T(58,58)])
    add(vs,fs,us,'crown',[grp]*len(vs))
    for i in range(0,10,2):                                  # the stones
        c=at(A[i],R*1.215,H*big(i)); r=R*(.20 if i==0 else .145); e=[c+up*r*(1.55 if i==0 else 1),c-up*r]+[c+(fr*np.cos(q)+sd*np.sin(q))*r for q in (A[i],A[i]+np.pi/2,A[i]+np.pi,A[i]-np.pi/2)]; fs,us=[],[]
        for s in range(4): a_,b_=2+s,2+(s+1)%4; fs+=[[a_,b_,0],[b_,a_,1]]; us+=[[T(0+20*(s%2),70),T(18+20*(s%2),70),T(9+20*(s%2),80)],[T(0+20*(s%2),70),T(18+20*(s%2),70),T(9+20*(s%2),61)]]
        add(e,fs,us,'crown',[grp]*6)
def crown_paint(b,m,ox,oy,k=1.):
    x=(b.uvpx[m,0]*512-ox)/k; y=(b.uvpx[m,1]*512-oy)/k; lite=ramp(np.clip(y/58,0,1),(0,C('E08E10')),(.38,C('FFC02C')),(1,C('FFE27A'))); dark=ramp(np.clip(y/58,0,1),(0,C('B5640A')),(.38,C('E5941A')),(1,C('FFC23C'))); c=np.where((x<23.5)[:,None],lite,dark)
    c=L(c,C('FFF0AE'),S(2.4,1.0,np.abs(y-22))*.75); c=L(c,C('9A4F08'),S(3.5,0,y)*.6); c=np.where((x>46.5)[:,None],L(C('8A4208'),C('C97A14'),S(0,50,y)),c); st=y>59.5; g=ramp(np.clip((y-61)/19,0,1),(0,C('D07E0A')),(.47,C('F6A81E')),(.5,C('FFCF4A')),(1,C('FFF2B4'))); g=L(g,C('B5640A'),(x>19)*.18); return np.where(st[:,None],g,c)
BONE=[(0,C('2A1420')),(.16,C('5B3530')),(.36,C('A97C55')),(.58,C('DDBE8C')),(.8,C('F6E7C4')),(1,C('FFFBEC'))]
def mask(eye,corner,nose,ox,oy,w,h_,FZ=-.004,FH=.064):
    """A skull half mask round the drawn eyes, laid out in face-picture pixels (128 a side, 64 up; right half, mirrored).
    eye = centre, radii of the hole; corner = its outer top point. Colours: a strip of bone, dark (left) to light."""
    from mathutils.geometry import delaunay_2d_cdt as cdt
    ex,ey,rx,ry=eye; FA=np.radians(69); hole=[V(ex-rx*np.cos(q),ey+ry*np.sin(q),0)[:2] for q in np.radians(np.arange(0,360,30))]; hole[5]=V(*corner,0)[:2]; mid=V(ex,ey,0)[:2]
    crest=[]
    for p in hole: d=(p-mid)/np.linalg.norm(p-mid); q=p+d*9; q[0]=0 if q[0]<5 else q[0]; crest.append(q)
    out=[(0,60),(18,65),(42,69),(72,69),(98,58),(114,36),(118,10),(112,-16),(99,-36),(86,-49),(77,-72),(68,-55),(52,-58),(34,-57),(24,-75),(15,-57),(8,-68),(0,-57)]
    pts=[V(*p,0)[:2] for p in out]; hts=[9,9,9,9,8,7,6,7,8,9,7,10,10,10,9,11,9,11]; kk=[.50,.62,.72,.70,.60,.46,.40,.40,.44,.50,.86,.52,.50,.52,.90,.54,.90,.54]; lp=[list(range(len(out)))]
    def loop(ps,h,k): i=len(pts); pts.extend(ps); hts.extend([h]*len(ps)); kk.extend([k]*len(ps)); return list(range(i,i+len(ps)))
    H=loop(hole,8,.42); 
    for q,p in zip(crest,hole): loop([q],14 if q[1]>ey-10 else 12.5,.90 if q[1]>ey else .74)
    N=loop([V(*p,0)[:2] for p in nose],10,.36) if nose else []
    loop([V(0,34,0)[:2],V(0,8,0)[:2]],13,.80); loop([V(57,59,0)[:2]],14.5,.95); loop([V(105,-8,0)[:2]],13,.80)
    edges=[(a,(a+1)) for a in range(len(out)-1)]+[(a,b) for a,b in zip(H,H[1:]+H[:1])]+[(a,b) for a,b in zip(N,N[1:])]
    co,_,tri,ov,_,_=cdt([Vector(p) for p in pts],edges,[],0,.01); src_=[o[0] for o in ov]; co=[np.array(c) for c in co]; hh=[hts[i] for i in src_]; k_=[kk[i] for i in src_]
    def pip(p,poly):
        c=False; j=len(poly)-1
        for i in range(len(poly)):
            a,b=poly[i],poly[j]
            if (a[1]>p[1])!=(b[1]>p[1]) and p[0]<(b[0]-a[0])*(p[1]-a[1])/(b[1]-a[1])+a[0]: c=not c
            j=i
        return c
    ring=[pts[i] for i in range(len(out))]; keep=[]
    for f in tri:
        c=sum(co[i] for i in f)/3
        if pip(c,ring) and not pip(c,hole) and not (nose and pip(c,[pts[i] for i in N])): keep.append(list(f))
    def lift(p,h,sg):                                        # below the jaw the teeth hang straight down
        y=max(p[1],-57); z=FZ+y/64*FH; a=p[0]/128*FA*sg; s=np.sqrt(max(0,1-(z/HEAD_R[2])**2)); n=V(np.sin(a)*s*HEAD_R[0],-np.cos(a)*s*HEAD_R[1],z); return HEAD_C+n+nz(n/HEAD_R)*h*.001+V(0,0,-(y-p[1])/64*FH)
    U=lambda k:(ox+3+np.clip(k,0,1)*(w-6),oy+h_*.5); up=nz(V(0,-.45,.9))
    for sg in (1,-1):
        vs,fs,us,at=[],[],[],{}
        def vert(p): return at.setdefault(tuple(np.round(p,6)),len(at))
        def face(P,K):
            if sg<0: P,K=P[::-1],K[::-1]
            n=nz(np.cross(P[1]-P[0],P[2]-P[0])); c=sum(P)/len(P)-HEAD_C
            fs.append([vert(p) for p in P]); us.append([U(k+(n@up-.35)*.16) for k in K])
        L_=[lift(c,h,sg) for c,h in zip(co,hh)]
        for f in keep: face([L_[i] for i in f],[k_[i] for i in f])
        def wall(ids,deep,k0,k1,flip):
            for a,b in ids:
                q=[lift(pts[a],hts[a],sg),lift(pts[b],hts[b],sg),lift(pts[b],deep,sg),lift(pts[a],deep,sg)]; q=q if flip else q[::-1]; face(q,[k0,k0,k1,k1] if flip else [k1,k1,k0,k0])
        wall(list(zip(H,H[1:]+H[:1])),-5,.22,.02,False); wall([(a,a+1) for a in range(len(out)-1)],-4,.34,.16,True)
        if N: wall(list(zip(N,N[1:])),-5,.20,.02,False)
        vs=list(at); add(vs,fs,us,'mask',[{'Head':1}]*len(vs))
def socket(b,m,c,eye,corner,FZ=-.004,FH=.064):              # dark behind the drawn eyes, inside the mask's holes
    q=b.P[m]-HEAD_C; x=np.abs(np.arctan2(q[:,0]/HEAD_R[0],-q[:,1]/HEAD_R[1]))/np.radians(69)*128; y=(q[:,2]-FZ)/FH*64; ex,ey,rx,ry=eye
    e=np.minimum(np.hypot((x-ex)/(rx+5),(y-ey)/(ry+5)),np.hypot((x-(corner[0]+ex)/2)/20,(y-(corner[1]+ey)/2)/20)); return L(c,C('1C0B1E'),S(1.03,.97,e))
def bone_strip(path,ox,oy,w,h):                              # the mask's colours are one strip (every facet corner points at its shade)
    im=bpy.data.images.load(path); a=np.zeros(512*512*4,np.float32); im.pixels.foreach_get(a); a=a.reshape(512,512,4); a[oy:oy+h,ox:ox+w,:3]=np.clip(ramp(np.clip((np.arange(w)+.5-3)/(w-6),0,1),*BONE),0,1)[None]; im.pixels.foreach_set(a.ravel()); im.save(); bpy.data.images.remove(im)
RED=lambda k:ramp(np.clip(k,0,1),(0,C('4E0720')),(.28,C('8C0F29')),(.55,C('C41A2D')),(.8,C('E43338')),(1,C('F66A60')))
WHT=lambda k:ramp(np.clip(k,0,1),(0,C('A797E6')),(.35,C('D2C6F8')),(.7,C('F0EBFF')),(1,C('FFFFFF')))
def drip(t,n,seed,lo,hi):                                    # 0..1 round -> icicle length there (0 between two icicles)
    k=(t%1)*n; i=np.floor(k).astype(int)%n; x=np.abs((k-np.floor(k))*2-1); r=np.random.RandomState(seed); l=r.uniform(lo,hi,n); l[::2]*=r.uniform(.25,.7,len(l[::2])); return l[i]*(1-x**1.25)
def capped(red,white,d,px=.0009):                            # d: metres above the snow's edge
    c=L(red,C('3E0518'),S(-.022,-.001,d)*.55); c=L(c,white,S(-px,px,d)); return L(c,C('B4A3EC'),S(px,px*2,d)*S(.0085,.002,d)*.55)
'''
def red_head(dist,z0,seed,extra=''):
    return f'''m=q('head'); p=b.P[m]-HEAD_C; up=b.nf[m]@nz(V(0,-.2,1)); r=(np.sin(b.fa[m]*12.9898)*43758.5)%1-.5; k=.5+.5*(p[:,2]/HEAD_R[2]*.5+up*.5)+r*.12; t=np.arctan2(p[:,0]/HEAD_R[0],-p[:,1]/HEAD_R[1])/(2*np.pi); e=(np.abs(t)*2)
rc=L(RED(k*.95+.08),C('FF8A78'),S(.0045,.001,{dist})*.30); wc=L(WHT((k-.5)*1.2+.42+r*.25),C('FFFFFF'),S(.0045,.001,{dist})*.3); ed=HEAD_R[2]*({z0})-drip(np.abs(t)*2+.5/9,9,{seed},.010,.034); d=p[:,2]-ed; c=capped(rc,wc,d); {extra}col[m]=c'''
if BUG=='Spider':
    lines('bv,bf=pebble(72','hv,hf=pebble(44',KIT+'''NR=10; RW=[20,44,68,92,116,140,162]; COLS=[(0,.80),(.26,.985),(.74,.985)]; BALL_C,BALL_R=V(0,.300,.290),V(.246,.240,.196)
def rib(th,ph,g): e=2.35; s,c=np.sin(np.radians(th)),np.cos(np.radians(th)); q=(abs(s)**e+abs(c)**e)**(-1/e); g=1-(1-g)*min(1,s*1.25); return V(np.sin(ph)*s*q*g,-np.cos(ph)*s*q*g,c*q*(.93+.07*s))
bv=[V(0,0,.84)]+[rib(th,(r+f-.5)*2*np.pi/NR,g) for th in RW for r in range(NR) for f,g in COLS]+[V(0,0,-.9)]; NC=NR*3; ix=lambda i,j:1+i*NC+j%NC; bf=[[0,ix(0,j),ix(0,j+1)] for j in range(NC)]+[[ix(i,j),ix(i+1,j),ix(i+1,j+1),ix(i,j+1)] for i in range(len(RW)-1) for j in range(NC)]+[[len(bv)-1,ix(len(RW)-1,j+1),ix(len(RW)-1,j)] for j in range(NC)]; bv=np.array(bv)
add(bv*BALL_R+BALL_C,bf,disc(bv,bf,(0,-.30,.95),(0,1,0),(132,380),126,1.78,(246,94),80),'ball',[{'Butt':1}]*len(bv))''')
    swap("((-.046,-.128,.150),(-.049,-.139,.118),(-.043,-.136,.086))","((-.046,-.128,.150),(-.052,-.146,.108),(-.041,-.146,.060))"); swap(".0165,.0165,{J:1}",".0205,.0205,{J:1}"); swap(".0135,.0135,{J:.4,JF:.6}",".0170,.0170,{J:.4,JF:.6}")
    lines('# ---- holly on top','# ---- mesh',"mask((49,2,40,42),(90,39),[(0,-7),(10,-26),(5,-49),(0,-49)],98,95,56,78)" if GREEN else "crown(BALL_C+V(0,-.012,BALL_R[2]*.90),V(0,-.16,1),V(0,-1,0),.088,.112,{'Butt':1},104,94)")
    lines("m=q('ball'); col[m]=snow","m=q('head'); col[m]=snow",'''m=q('ball'); p=(b.P[m]-BALL_C)/BALL_R; t=np.arctan2(p[:,0],-p[:,1])/(2*np.pi); f=((t*NR+.5)%1); zf=(fc[b.fa[m],2]-BALL_C[2])/BALL_R[2]; up=b.nf[m]@nz(V(0,-.25,.95)); k=.5+.5*(p[:,2]*.35+zf*.30+up*.35); side=((f>.26)&(f<.74))*.10-((f>=.74)*.05); gr=np.minimum(f,1-f)*np.sqrt(np.maximum(p[:,0]**2+p[:,1]**2,1e-6))
rc=L(RED(k+side),C('3E0518'),S(.05,.0,gr)*.75); rc=L(rc,C('FF8A78'),S(.012,.004,np.abs(np.minimum(np.abs(f-.26),np.abs(f-.74))))*S(.3,.6,k)*.45); wc=L(WHT((k-.5)*1.3+.62+side*1.5),C('B7A6EE'),S(.05,.0,gr)*.7)
d=(p[:,2]-(.50-drip(t+.5/20,20,3,.16,.62)*S(1.02,.55,gr*0+.6)))*BALL_R[2]; col[m]=capped(rc,wc,d,.0011)''')
    lines("m=q('head'); col[m]=snow","m=q('thorax')",red_head('edge(m)','.66',7))
    lines("m=q('leafF'); a=","a=np.zeros((1024,1024,3)","" if GREEN else "m=q('crown'); col[m]=crown_paint(b,m,104,94)")
    swap("('A3564A','86413D','662E33','47202B')","('7E3038','642530','4B1A28','32101E')")
else:
    HEADTOP={'Cockroach':"crown(HEAD_C+V(0,.020,HEAD_R[2]*.86),V(0,-.10,1),V(0,-1,0),.062,.080,{'Head':1},103,95,.95)",'Bee':"crown(HEAD_C+V(0,.026,HEAD_R[2]*.86),V(0,.06,1),V(0,-1,0),.064,.082,{'Head':1},374,113,.62)"}[BUG]
    SOCK={'Cockroach':'(48,-1,38,46),(88,35)','Bee':'(56,2,38,43),(94,36),.004,.066'}[BUG]
    if GREEN: HEADTOP={'Cockroach':"mask((48,-1,38,46),(88,35),[(0,-20),(8,-33),(7,-45),(0,-39)],97,95,56,78)",'Bee':"mask((56,2,38,43),(94,36),None,371,109,43,56,.004,.066)"}[BUG]
    swap(f"body=make('{NAME}',",HEADTOP+f"\nbody=make('{NAME}',"); src=src.replace("HEAD_C,HEAD_R=",tint(KIT)+"HEAD_C,HEAD_R=",1)
    UVC={'Cockroach':'103,95,.95','Bee':'374,113,.62'}[BUG]; swap("save_half(b,col,",(f"m=q('head'); col[m]=socket(b,m,col[m],{SOCK})" if GREEN else f"m=q('crown'); col[m]=crown_paint(b,m,{UVC})")+"\nsave_half(b,col,")
    swap(".0165,.0165,{J:1}",".0205,.0205,{J:1}"); swap(".0135,.0135,{J:.4,JF:.6}",".0170,.0170,{J:.4,JF:.6}"); swap("BR=('A3564A','86413D','662E33','47202B')","BR=('7E3038','642530','4B1A28','32101E')")
if BUG=='Cockroach':
    swap("((-.036,-.150,.112),(-.040,-.168,.088),(-.026,-.172,.062))","((-.036,-.150,.112),(-.043,-.176,.078),(-.024,-.184,.040))")
    swap("sn=ramp(np.clip(.5+.5*(z/HEAD_R[2]*.5+up*.5)+r*.08,0,1),(0,C('A08CE2')),(.4,C('CFC2F6')),(.65,C('EEE8FF')),(1,C('FDFCFF'))); sn=L(sn,C('FFFFFF'),S(.0045,.001,rim_dist(b,body.data,m))*.28)",
         "k=.5+.5*(z/HEAD_R[2]*.5+up*.5)+r*.12; rdm=rim_dist(b,body.data,m); t=az/180; sn=capped(L(RED(k*.95+.05),C('FF8A78'),S(.0045,.001,rdm)*.30),L(WHT((k-.5)*1.2+.42+r*.25),C('FFFFFF'),S(.0045,.001,rdm)*.3),z-(HEAD_R[2]*.62-drip(t+.5/9,9,5,.008,.030)))")
    swap("c=L(br,C('5B2AB4'),","c=L(br,C('2A0412'),"); swap("c=L(c,C('8455DE'),","c=L(c,C('8C0F29'),")
    lines("m=q('lid'); x,yy","# wings: ice",'''m=q('lid'); x,yy=px[m,0],px[m,1]; c=np.zeros((m.sum(),3),np.float32); t=x<255; ph=(x-108)/140*PH[-1]; s=(yy-270)/230; i=np.clip(np.searchsorted(PH,ph)-1,0,3); rc=np.stack([C(h) for h in ('EA4340','D42A33','B2182C','7E0E27')])[i]; f=np.min([np.abs(ph-k) for k in (30,58,82)],0)
rc=L(rc,C('5A0820'),np.maximum(S(.80,1.0,s),S(.10,0,s))*.5); rc=L(rc,C('4E0720'),S(1.8,.7,f)*.8); rc=L(rc,C('FF8A78'),np.max([S(1.2,2.0,ph-k)*S(4.5,2.6,ph-k) for k in (30,58)],0)*.45); wc=np.stack([C(h) for h in ('FFFFFF','EAE3FF','D6CAFA','C4B4F4')])[i]; wc=L(wc,C('A797E6'),S(1.8,.7,f)*.7)
base=capped(rc,wc,((34+4*np.sin(s*9))+drip(s,13,8,10,40)-ph)*.0016,.0013); base=L(base,C('2A0412'),S(87.6,88.4,ph)); base=L(base,C('A3152C'),S(88.0,88.8,ph)*S(91.4,90.2,ph)*.8); base=L(base,C('B4A3EC'),S(3.0,1.5,ph)); c[t]=base[t]
u=(x>255)&(x<336); k=(yy-20)/220; w_=(x-262)/68; und=ramp(k,(0,C('3E0518')),(.5,C('6A0C24')),(1,C('8C1830'))); und=L(und,C('2A0412'),S(.05,.02,np.abs(((w_*3)%1)-.5))*.6); c[u]=und[u]; c[x>336]=C('3E0518'); col[m]=c''')
if BUG=='Bee':
    swap("((-.034,-.214,.196),(-.039,-.231,.174),(-.025,-.238,.150))","((-.034,-.214,.196),(-.042,-.238,.164),(-.023,-.250,.128))"); swap("sd*.045,sd,.027,.027","sd*.055,sd,.031,.031"); swap("(s0-sd*.012,sd,.036,.036","(s0-sd*.012,sd,.040,.040"); swap("tip=(s1+sd*.012,","tip=(s1+sd*.050,")
    swap("((-.034,-.128,.350),(-.044,-.122,.398),(-.060,-.138,.436),(-.068,-.174,.452))","((-.068,-.140,.334),(-.094,-.134,.376),(-.116,-.152,.410),(-.126,-.190,.424))")      # feelers out beside the crown, like horns
    lines("m=q('head'); p=b.P[m]","m=q('thorax')",red_head('rim_dist(b,body.data,m)','.62',4))
    swap("wh=ramp(sh,(0,C('9C88E2')),(.35,C('CDBFF6')),(.7,C('EEE8FF')),(1,C('FFFFFF'))); rd=ramp(sh,(0,C('6E0A22')),(.4,C('A8142C')),(.75,C('D3202F')),(1,C('E93A3C'))); c=np.where(red[:,None],rd,wh)","wh=ramp(sh,(0,C('"+('40081A' if GREEN else '22040F')+"')),(.5,C('"+('7A1428' if GREEN else '3E0A1A')+"')),(1,C('"+('B02A36' if GREEN else '6A1626')+"'))); rd=RED(sh*.95+.05); c=np.where(red[:,None],"+("wh,rd)" if GREEN else "rd,wh)"))
    swap("c=np.where(red[:,None],L(c,C('5A0A22'),S(4,1,e)*.45),L(c,C('8E78DA'),S(4,1,e)*.45)); c=L(c,C('8E78DA'),S(262,222,v)*.6); col[m]=c","c=L(c,C('2A0412'),S(4,1,e)*.5); col[m]=capped(c,WHT(sh*.6+.45),(a-(.80-drip((v-215)/290,11,9,.06,.30)))*.13*np.where(v<470,1,0)+np.where(v<470,0,-.05),.0012)")
if GREEN: ST={'Spider':'98,95,56,78','Cockroach':'97,95,56,78','Bee':'371,109,43,56'}[BUG]; i=src.index('body.data.materials.append('); i=src.rindex('\n',0,i)+1; src=src[:i]+f"bone_strip(D+'tex/{NAME}_Body.png',{ST})\n"+src[i:]
swap("!='leafF'" if BUG=='Spider' else "!='wing'"," not in('leafF','wing','mask')")          # the mask's faces already look the right way
open(WORK+'model_used.py','w',encoding='utf-8').write(src); exec(compile(src,WORK+'model_used.py','exec'))

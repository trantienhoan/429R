"""The bee's swap faces: 8 pairs of big amber eyes on one 512x512 sheet (2 across, 4 down). The carrot nose and the fangs are 3D."""
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/facekit.py').read())
EX,EY=.86,.02; PLUM=hx('3B1512'); INK=hx('1E0806'); LILAC=hx('FFF1DC'); RIM=hx('8C3F22')
def socket(): return ell(AX-EX,Y-EY,.62,.76)
def base(): f=Face(); m=socket(); f.shape(m); f.on(RIM,cov(np.abs(m+.045)-.02)*.7); return f
def iris(f,r=.51,pupil=.27):
    x,y=AX-EX,Y-EY; d=ell(x,y,r,r*1.18); t=np.clip(-(y/r)*.5+.5,0,1)[...,None]
    f.on(hx('7A2A06'),cov(d)); f.on(hx('D9660C')*(1-t)+hx('FFC043')*t,cov(d+.055)); f.on(INK,cov(ell(x,y-.05,pupil,pupil*1.18)))
    sx=X-np.sign(X)*EX; f.on(hx('FFFFFF'),cov(ell(sx+.13,y-.27,.17,.20))); f.on(hx('FFE9B8'),cov(ell(sx-.20,y+.27,.075,.075)))
def calm(): f=base(); iris(f); return f
def attack():
    f=Face(); PL=[(-.05,-.10),(.28,.06),(.92,.42),(1.58,.74),(1.66,.34),(1.44,-.24),(1.0,-.54),(.5,-.50),(.2,-.34),(-.05,-.30)]; f.shape(poly(AX,Y,PL)-.03)
    d=poly(AX,Y,[(.34,-.12),(.62,.06),(1.02,.28),(1.42,.46),(1.36,.08),(1.12,-.22),(.70,-.32)])-.04; f.on(hx('6A0B78'),cov(d-.05)); k=S(0,.20,-d)[...,None]; f.on(hx('E21CD8')*(1-k)+hx('FF9CF4')*k,cov(d)); f.on(hx('FFFFFF'),cov(ell(AX-.86,Y-.02,.17,.09))*.9); return f
def alert():
    f=base(); x,y=AX-EX,Y-EY; k=S(.7,-.6,y)[...,None]; f.on(hx('FFFFFF')*(1-k)+hx('F6DDC4')*k,cov(ell(x,y,.52,.66))); f.on(hx('D9660C'),cov(np.hypot(x,y)-.19)); f.on(INK,cov(np.hypot(x,y)-.105)); f.on(hx('FFFFFF'),cov(np.hypot(x+.06,y-.07)-.045)); return f
def hurt(): f=base(); f.on(LILAC,cov(seg(AX,Y-EY,[(1.21,.34),(.56,0),(1.21,-.34)],.09))); return f
def laugh():
    f=base(); x=AX-EX; f.on(LILAC,cov(np.maximum(np.abs(np.hypot(x,(Y-EY+.24)*.92)-.40)-.095,-(Y-EY+.22)))); f.on(LILAC,cov(np.hypot(np.abs(x)-.40,Y-EY+.22)-.095)); return f
def dizzy():
    f=base(); x,y=X-np.sign(X)*EX,Y-EY; r=np.hypot(x,y); th=np.arctan2(y,x*np.sign(X)); g=.20; q=(r-(th/(2*np.pi))*g)/g; f.on(LILAC,cov(np.maximum(np.abs(q-np.round(q))*g-.05,r-.50))); return f
def dead(): f=base(); x,y=AX-EX,Y-EY; f.on(LILAC,np.maximum(cov(seg(x,y,[(-.29,.32),(.29,-.32)],.09)),cov(seg(x,y,[(-.29,-.32),(.29,.32)],.09)))); return f
def sleepy():
    f=base(); iris(f); y=Y-EY; l=y-.04+.10*(AX-EX); f.on(hx('6B2C22'),cov(-l)*cov(ell(AX-EX,y,.56,.70))); f.on(INK,cov(np.abs(l)-.04)*cov(np.abs(AX-EX)-.54)); return f
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/facekit_tail.txt').read())

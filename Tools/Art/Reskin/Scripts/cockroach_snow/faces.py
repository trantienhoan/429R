"""The cockroach's swap faces: 8 pairs of big drawn eyes on one 512x512 sheet (2 across, 4 down)."""
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/facekit.py').read())
EX,EY=.77,-.02; RIM=hx('8A4FC4'); BAND=hx('6E3AD0'); SNOW=hx('EEE8FF')
def socket(): return ell(AX-EX,Y-EY,.66,.78)
def base(): f=Face(); m=socket(); f.shape(m); f.on(RIM,cov(np.abs(m+.045)-.022)*.75); return f
def iris(f,r=.54,pupil=.27):
    x,y=AX-EX,Y-EY; d=ell(x,y,r,r*1.16); t=np.clip(-(y/r)*.5+.5,0,1)[...,None]
    f.on(hx('4B0B73'),cov(d)); f.on(hx('6A12A6')*(1-t)+hx('D65BFF')*t,cov(d+.055)); f.on(INK,cov(ell(x,y-.04,pupil,pupil*1.18)))
    sx=X-np.sign(X)*EX; f.on(hx('FFFFFF'),cov(ell(sx+.16,y-.27,.18,.21))); f.on(hx('F0C8FF'),cov(ell(sx-.22,y+.28,.08,.08)))
def calm(): f=base(); iris(f); return f
def attack():
    f=Face(); m=socket(); line=Y-(-.20+.50*AX)                          # the brow: a white V, low at the nose
    v=np.maximum(np.abs(line+.06)-.085,ell(AX-EX,Y-EY,.74,1.2)*(AX>EX)-9*(AX<=EX)); f.shape(np.maximum(m,line)); f.shape(v)
    d=np.maximum(ell(AX-EX,Y-EY,.55,.66),line+.17); f.on(hx('6A0B78'),cov(d-.045)); k=S(0,.22,-d)[...,None]; f.on(hx('E21CD8')*(1-k)+hx('FF9CF4')*k,cov(d)); f.on(hx('FFFFFF'),cov(ell(AX-.74,Y+.18,.15,.09))*.9)
    f.on(BAND,cov(v)); return f
def alert():
    f=base(); x,y=AX-EX,Y-EY; k=S(.7,-.6,y)[...,None]; f.on(hx('FFFFFF')*(1-k)+hx('E2CDFB')*k,cov(ell(x,y,.56,.68))); f.on(hx('8A1CC4'),cov(np.hypot(x,y)-.19)); f.on(INK,cov(np.hypot(x,y)-.105)); f.on(hx('FFFFFF'),cov(np.hypot(x+.06,y-.07)-.045)); return f
def hurt(): f=base(); f.on(LILAC,cov(seg(AX,Y-EY,[(1.14,.36),(.46,0),(1.14,-.36)],.095))); return f
def laugh():
    f=base(); x=AX-EX; f.on(LILAC,cov(np.maximum(np.abs(np.hypot(x,(Y-EY+.24)*.92)-.42)-.10,-(Y-EY+.22)))); f.on(LILAC,cov(np.hypot(np.abs(x)-.42,Y-EY+.22)-.10)); return f
def dizzy():
    f=base(); x,y=X-np.sign(X)*EX,Y-EY; r=np.hypot(x,y); th=np.arctan2(y,x*np.sign(X)); g=.20; q=(r-(th/(2*np.pi))*g)/g; f.on(LILAC,cov(np.maximum(np.abs(q-np.round(q))*g-.052,r-.54))); return f
def dead(): f=base(); x,y=AX-EX,Y-EY; f.on(LILAC,np.maximum(cov(seg(x,y,[(-.31,.34),(.31,-.34)],.095)),cov(seg(x,y,[(-.31,-.34),(.31,.34)],.095)))); return f
def sleepy():
    f=base(); iris(f); y=Y-EY; l=y-.04+.10*(AX-EX); f.on(hx('5B2B78'),cov(-l)*cov(ell(AX-EX,y,.60,.72))); f.on(INK,cov(np.abs(l)-.04)*cov(np.abs(AX-EX)-.58)); return f
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/facekit_tail.txt').read())

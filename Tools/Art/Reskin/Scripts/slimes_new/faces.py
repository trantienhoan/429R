"""The slimes' drawn faces: 8 for the flying slime, 8 for the giant. Each drawing is 4:3 on a 256 x 192 px cell of the slimes' one
picture (Slimes_Paint.png). There is no cut-out: what isn't drawn is the slime's own body, painted behind it by model.py, so the paint
colour and the rainbow go right up to the drawn lines.
face(kind, name) -> (colour, cover, glow, tint): the drawing, how much of it covers the body, its glow, and a pink light on the body
round the eyes. exec this (numpy only); `python faces.py <out.png>` draws them all (on blue, to look
at) and keeps them in <out.npz>, which model.py reads."""
import numpy as np, sys
FS=3; FW,FH=256*FS,192*FS; R=4/3
yy,xx=np.mgrid[0:FH,0:FW]; X=((xx+.5)/FW*2-1)*R; Y=1-(yy+.5)/FH*2; AX=np.abs(X); PX=2/192
NAMES=('Calm','Attack','Alert','Hurt','Laugh','Dizzy','Special','Blink')       # Special: the flying one strains, the giant's mouth is really open
hx=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
def sm(a,b,x): k=np.clip((x-a)/(b-a),0,1); return k*k*(3-2*k)
def cov(d): return np.clip(.5-d/(PX/FS),0,1)
def ell(x,y,a,b): q=np.sqrt((x/a)**2+(y/b)**2); return (q-1)*min(a,b)
def poly(x,y,pts):
    p=np.array(pts,float); d=np.full(x.shape,1e9); s=np.ones(x.shape)
    for i in range(len(p)):
        a,b=p[i],p[i-1]; e=b-a; wx,wy=x-a[0],y-a[1]; t=np.clip((wx*e[0]+wy*e[1])/(e@e),0,1); d=np.minimum(d,(wx-e[0]*t)**2+(wy-e[1]*t)**2)
        c1,c2,c3=y>=a[1],y<b[1],e[0]*wy>e[1]*wx; f=(c1&c2&c3)|(~c1&~c2&~c3); s=np.where(f,-s,s)
    return s*np.sqrt(d)
def seg(x,y,pts,r):
    d=np.full(x.shape,1e9)
    for a,b in zip(pts[:-1],pts[1:]):
        a,b=np.array(a,float),np.array(b,float); e=b-a; t=np.clip(((x-a[0])*e[0]+(y-a[1])*e[1])/(e@e),0,1); d=np.minimum(d,np.hypot(x-a[0]-e[0]*t,y-a[1]-e[1]*t))
    return d-r
def curve(f,a,b,n=28): t=np.linspace(a,b,n); return [(x,f(x)) for x in t]
INK=hx('070A2E'); INK2=hx('1B1F63'); WHITE=hx('FFFFFF'); PINK=hx('FF8FB4'); PINK2=hx('F0588F'); THROAT=hx('4A0A3E'); EVIL=hx('FF3D86'); EVILG=hx('FF12D4'); HOTG=hx('FFB0F6'); TOOTH=hx('F6F2FF'); BLUSH=hx('FF7FB6')
class Face:
    def __init__(s): s.c=np.repeat(np.repeat(INK[None,None],FH,0),FW,1); s.a=np.zeros((FH,FW)); s.g=np.zeros((FH,FW,3)); s.t=np.zeros((FH,FW))
    def on(s,col,k,glow=0.):
        col=np.asarray(col); col=col if col.ndim==3 else col[None,None]; k=k[...,None]; s.c=s.c*(1-k)+col*k; s.g=s.g*(1-k)+col*glow*k
    def draw(s,col,d,ink=0.,glow=0.):
        s.a=np.maximum(s.a,cov(d-ink)); s.on(INK,cov(d-ink)) if ink else None; s.on(col,cov(d),glow)
# where the eyes sit: (x, y, radius) of each kind
EYE=dict(fly=(.585,-.15,.295),giant=(.80,.33,.385))
def sparkle_eyes(f,k,shrink=1.):
    ex,ey,r=EYE[k]; r=r*shrink; x=AX-ex; s=X-np.sign(X)*ex; f.draw(INK,ell(x,Y-ey,r,r)); f.on(INK2,cov(ell(x,Y-ey+.42*r,r*.72,r*.42))*.55)
    f.on(WHITE,cov(np.hypot(s-(.06 if k=='fly' else .16)*r*np.sign(X)-.10*r,Y-ey-.42*r)-.40*r),.45); f.on(WHITE,cov(np.hypot(AX-ex-.50*r,Y-ey+.52*r)-.20*r),.35)
def grin(f,k,big=1.):
    """The open happy mouth: a flat top, a round bottom, a pink tongue."""
    if k=='fly': top,w,dp=-.44,.285,.40; o=np.maximum(ell(X,Y-top,w*big,dp*big),Y-top); f.draw(hx('F2719F'),o,.045); f.on(PINK,cov(np.maximum(ell(X,Y-top+.36*big,.22*big,.24*big),o))*.9)
    else:
        top=lambda x:-.12+.12*x*x; o=np.maximum(ell(X,Y+.10,.55*big,.80*big),Y-top(X)); f.draw(THROAT,o,.05); k_=sm(-.15,-.5,Y)[...,None]; f.on(THROAT*k_+hx('8A1A5E')*(1-k_),cov(o)); f.on(PINK2,cov(np.maximum(ell(X,Y+.90,.42*big,.38*big),o)),.06); f.on(PINK,cov(np.maximum(ell(X,Y+.98,.34*big,.36*big),o+.02))*.8,.06)
def evil_eyes(f,k,rise=0.):
    ex,ey,r=EYE[k]
    if k=='fly': P=[(.13,-.24),(1.02,.26),(.86,-.04),(.80,-.28),(.60,-.42),(.40,-.36),(.28,-.26)]; Q=[(.33,-.245),(.80,.02),(.76,-.18),(.62,-.315),(.46,-.31)]; col,gl=EVIL,.75
    else: P=[(.24,.10),(1.38,.68),(1.30,.30),(1.10,.02),(.76,-.06),(.44,.02)]; Q=[(.50,.115),(1.16,.44),(1.10,.24),(.94,.08),(.72,.03)]; col,gl=EVILG,1.
    P=[(x,y+(rise if y>.05 else 0)) for x,y in P]; f.draw(INK,poly(AX,Y,P)-.02); d=poly(AX,Y,Q)-.035; f.on(col,cov(d),gl); b=sm(.0,.16,-d); f.on(HOTG if k!='fly' else hx('FF9CC2'),b*(.85 if k!='fly' else .5),gl)
    if k!='fly': f.t=np.maximum(f.t,np.exp(-np.clip(poly(AX,Y,Q),0,9)*5.0)*.75)
def shark(f,top,bot,x1,n,up,lo,ink=.05,wide=1.):
    """A grin full of teeth."""
    xs=np.linspace(-x1,x1,25); o=poly(X,Y,[(x,top(x)) for x in xs]+[(x,bot(x)) for x in xs[::-1]]); f.draw(THROAT,o,ink); k=sm(.0,.30,-o)[...,None]; f.on(hx('8E0C62')*(1-k)+THROAT*k,cov(o),.10)
    for i,x in enumerate(np.linspace(-x1*.80,x1*.80,n)): w=x1*.80/(n-1)*1.02; f.on(TOOTH,cov(np.maximum(poly(X,Y,[(x-w,top(x-w)+.2),(x+w,top(x+w)+.2),(x+w,top(x+w)),(x,top(x)-up*(1-.35*abs(x)/x1)),(x-w,top(x-w))]),o)),.14)
    xs=np.linspace(-x1*.62,x1*.62,n-1)
    for i,x in enumerate(xs): w=x1*.62/(n-2)*.80; f.on(TOOTH,cov(np.maximum(poly(X,Y,[(x-w,-1.3),(x+w,-1.3),(x+w*.9,bot(x)),(x,bot(x)+lo),(x-w*.9,bot(x))]),o)),.14)
def cheeks(f,k): (f.draw(BLUSH,ell(AX-(.98 if k=='fly' else 1.12),Y-(-.46 if k=='fly' else -.12),.13,.075)))
def arcs(f,k,up):
    ex,ey,r=EYE[k]; f.draw(INK,seg(AX,Y,curve(lambda x:ey+up*(r*.42-(x-ex)**2/r*1.05),ex-r*.92,ex+r*.92),r*.17))
def calm(k): f=Face(); sparkle_eyes(f,k); grin(f,k); return f
def attack(k):
    f=Face(); evil_eyes(f,k)
    if k=='fly': top=-.50; o=np.maximum(ell(X,Y-top,.34,.36),Y-top); f.draw(WHITE,o,.05,.22); f.on(INK,cov(np.maximum(np.abs(Y+.665)-.012,o))*.0)
    else: shark(f,lambda x:-.34+.36*x*x,lambda x:-.94+.92*x*x,.80,6,.26,.24)
    return f
def alert(k):
    f=Face(); ex,ey,r=EYE[k]; f.draw(WHITE,ell(AX-ex,Y-ey,r*1.02,r*1.12),r*.15,.30); f.on(INK,cov(np.hypot(AX-ex,Y-ey)-r*.40)); f.on(WHITE,cov(np.hypot(X-np.sign(X)*ex-.13*r,Y-ey-.14*r)-r*.12),.4)
    y=-.62 if k=='fly' else -.52; q=.12 if k=='fly' else .21; f.draw(PINK2,ell(X,Y-y,q,q*1.15),.05); f.on(THROAT,cov(ell(X,Y-y-.02,q*.72,q*.80))); return f
def hurt(k):
    f=Face(); ex,ey,r=EYE[k]; f.draw(INK,seg(AX,Y-ey,[(ex+r*.95,r*.72),(ex-r*.75,0),(ex+r*.95,-r*.72)],r*.20)); w=.30 if k=='fly' else .50; y=-.62 if k=='fly' else -.55
    m=seg(X,Y,curve(lambda x:y+.055*np.sin(x*(26 if k=='fly' else 17)),-w,w,60),.035); f.draw(INK,m-.05); f.on(PINK2,cov(m)); f.draw(hx('CFF3FF'),np.minimum(ell(X-(1.0 if k=='fly' else 1.22),Y-(.12 if k=='fly' else .62),.07,.10),poly(X,Y,[(q+(1.0 if k=='fly' else 1.22),p+(.12 if k=='fly' else .62)) for q,p in((-.055,.05),(0,.24),(.055,.05))])),.03,.2); return f
def laugh(k): f=Face(); arcs(f,k,1.); cheeks(f,k); grin(f,k,1.12 if k=='fly' else 1.); return f
def dizzy(k):
    f=Face(); ex,ey,r=EYE[k]; x,y=X-np.sign(X)*ex,Y-ey; q=np.hypot(x,y); f.draw(WHITE,q-r,r*.16,.22); th=np.arctan2(y,x*np.sign(X)); g=r*.52; n=(q-(th/(2*np.pi))*g)/g; f.on(INK,cov(np.maximum(np.abs(n-np.round(n))*g-r*.115,q-r*.92)))
    b=-.62 if k=='fly' else -.52; w=.30 if k=='fly' else .52; f.draw(PINK,np.maximum(ell(X-w*.45,Y-b+.12,w*.30,w*.46),Y-b),.04); f.draw(INK,seg(X,Y,curve(lambda x:b+.06*np.sin(x*(20 if k=='fly' else 13)),-w,w,60),.045)); return f
def special(k):
    f=Face()
    if k=='giant': evil_eyes(f,k,.05); return f       # (the real mouth is open under it)
    ex,ey,r=EYE[k]; f.draw(INK,seg(AX,Y,[(ex-r*1.0,ey+r*.42),(ex+r*.55,ey-.02),(ex-r*.8,ey-r*.55)],r*.19)); f.draw(BLUSH,ell(AX-.93,Y+.44,.19,.12)); f.draw(INK,seg(X,Y,curve(lambda x:-.62+.10*np.cos(x*16),-.24,.24,50),.045)); return f
def blink(k): f=Face(); arcs(f,k,-1.); grin(f,k); return f
ZOOM=dict(fly=1.,giant=.86); X1,Y1,AX1,PX1=X,Y,AX,PX       # (the giant's drawings, a little smaller in their cell: room for the eyes' tips and their light)
def face(k,name):
    global X,Y,AX,PX
    z=ZOOM[k]; X,Y,AX,PX=X1/z,Y1/z,AX1/z,PX1/z
    try: return globals()[name.lower()](k)
    finally: X,Y,AX,PX=X1,Y1,AX1,PX1
def small(a): return a.reshape((192,FS,256,FS)+a.shape[2:]).mean((1,3))
def cell(k,name):
    """The drawing at its real size, top row first: colour (straight), cover, glow, pink light."""
    f=face(k,name); a=f.a.copy(); e=2*FS; a[:e]=0; a[-e:]=0; a[:,:e]=0; a[:,-e:]=0; A=small(a); c=small(f.c*a[...,None])/np.maximum(A,1e-4)[...,None]; t=f.t*np.clip(np.minimum(R-AX,1-np.abs(Y))/.18,0,1); return c,A,small(f.g*a[...,None]),small(t)
def job(q): return cell(*q)
if __name__=='__main__':
    from PIL import Image; from multiprocessing import Pool
    Q=[(k,n) for k in('giant','fly') for n in NAMES]
    with Pool(4) as p: got=p.map(job,Q)
    np.savez_compressed(sys.argv[1].replace('.png','.npz'),**{f'{k}_{n}_{w}':a.astype(np.float32) for (k,n),g in zip(Q,got) for w,a in zip('cagt',g)})
    S=np.zeros((4*192,4*256,3)); BG=dict(giant=(.05,.50,.98),fly=(.02,.72,1.))
    for i,((k,n),(c,A,g,t)) in enumerate(zip(Q,got)): b=np.array(BG[k])*(1-t[...,None]*.7)+EVILG*t[...,None]*.7; S[i//4*192:(i//4+1)*192,i%4*256:(i%4+1)*256]=b*(1-A[...,None])+c*A[...,None]
    Image.fromarray((np.clip(S,0,1)*255).astype(np.uint8)).save(sys.argv[1])

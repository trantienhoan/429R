"""The snowman boss's 8 drawn faces: 1024 x 512, 4 across, 2 down, each drawing 4:3 on a 256 px cell. The carrot nose is 3D (at
0, .15 in the drawing), so nothing is drawn there.   python faces.py <out.png>"""
import numpy as np, sys
from PIL import Image
OUT=sys.argv[1]; SS=4; W=H=256*SS; R=4/3
yy,xx=np.mgrid[0:H,0:W]; X=((xx+.5)/W*2-1)*R; Y=1-(yy+.5)/H*2; AX=np.abs(X); PX=2/256
hx=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
def S(a,b,x): k=np.clip((x-a)/(b-a),0,1); return k*k*(3-2*k)
def cov(d): return np.clip(.5-d/(PX/SS),0,1)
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
INK=hx('150A24'); PINK=hx('FF1F6E'); HOT=hx('FFA3C8'); WHITE=hx('FFFFFF'); TOOTH=hx('F4F0FF'); CHEEK=hx('F7A6CC'); THROAT=hx('5E0A3C')
class Face:
    def __init__(s): s.c=np.repeat(np.repeat(INK[None,None],H,0),W,1); s.a=np.zeros((H,W))
    def on(s,col,k): col=np.asarray(col); col=col if col.ndim==3 else col[None,None]; s.c=s.c*(1-k[...,None])+col*k[...,None]
    def draw(s,col,d,ink=0.):
        """A shape with an ink edge round it."""
        s.a=np.maximum(s.a,cov(d-ink)); s.on(INK,cov(d-ink)) if ink else None; s.on(col,cov(d))
EX,EY=.60,.30
def cheeks(f,col=CHEEK,y=-.16,a=.17): f.draw(col,ell(AX-.94,Y-y,a,a*.55))
def smile(f): f.draw(INK,seg(X,Y,curve(lambda x:-.62+.62*x*x,-.52,.52),.052)); f.draw(INK,seg(AX,Y,[(.47,-.40),(.58,-.50)],.045))
def calm():
    f=Face(); cheeks(f); x=AX-EX; f.draw(INK,ell(x,Y-EY,.235,.285)); s=X-np.sign(X)*EX
    f.on(hx('4A2C78'),cov(ell(s,Y-EY+.13,.15,.10))); f.on(WHITE,cov(ell(s+.07,Y-EY-.10,.085,.095))); f.on(WHITE,cov(ell(s-.09,Y-EY+.10,.04,.045)))
    f.draw(INK,seg(AX,Y,curve(lambda x:.76-.9*(x-EX)**2,.40,.80),.04)); smile(f); return f
EVIL=[(.13,.02),(.42,.30),(1.06,.60),(1.12,.32),(.94,.04),(.62,-.10),(.30,-.10)]
def evil(f,open_=0.):
    P=[(x,y-(open_ if y<.05 else 0)) for x,y in EVIL]; d=poly(AX,Y,P); k=S(.02,.16,-d)[...,None]; f.draw(INK,d-.05); f.on(PINK*(1-k)+HOT*k,cov(d+.012)); f.on(WHITE,cov(ell(AX-.66,Y-.14+open_*.4,.13,.055+open_*.3)))
    f.draw(INK,poly(AX,Y,[(.12,.20),(.40,.52),(1.14,.86),(1.17,.70),(.46,.36),(.18,.10)])-.012)      # heavy brows
def jag(x0,x1,n,top,bot,up,lo):
    """A jagged mouth: teeth down from the top edge, teeth up from the bottom edge. top/bot: the edges' height at x."""
    a=[]; xs=np.linspace(x0,x1,2*n+1)
    for i,x in enumerate(xs): a.append((x,top(x)-(up if i%2 else 0)))
    b=[]
    for i,x in enumerate(xs): b.append((x,bot(x)+(lo if i%2==0 and 0<i<2*n else 0)))
    return a+b[::-1]
def attack():
    f=Face(); evil(f); m=jag(-.80,.80,6,lambda x:-.40+.42*x*x,lambda x:-.80+.80*x*x+(.10 if abs(x)>.79 else 0),.17,.15); d=poly(X,Y,m); f.draw(INK,d-.035); k=S(-.86,-.3,Y)[...,None]; f.on(PINK*(1-k)+THROAT*k,cov(d+.02)); return f
def roar():
    f=Face(); evil(f,.05); top=lambda x:-.28+.10*x*x; bot=lambda x:-.94+.30*x*x; o=poly(X,Y,[(x,top(x)) for x in np.linspace(-.70,.70,15)]+[(x,bot(x)) for x in np.linspace(.70,-.70,15)]); f.draw(INK,o-.06); k=S(.02,.26,-o)[...,None]; f.on(PINK*(1-k)*.75+THROAT*k,cov(o)); 
    for i,x in enumerate(np.linspace(-.54,.54,5)): f.on(TOOTH,cov(np.maximum(poly(X,Y,[(x-.13,-.18),(x+.13,-.18),(x,top(x)-(.30 if i in(1,3) else .20))]),o)))
    for x in np.linspace(-.40,.40,4): f.on(TOOTH,cov(np.maximum(poly(X,Y,[(x-.11,-1.0),(x+.11,-1.0),(x,bot(x)+.21)]),o)))
    return f
def hurt():
    f=Face(); f.draw(INK,seg(AX,Y-EY,[(.86,.22),(.36,0),(.86,-.22)],.065)); f.draw(INK,seg(AX,Y,[(.36,.70),(.86,.56)],.045)); m=seg(X,Y,curve(lambda x:-.58+.10*np.sin(x*15),-.50,.50,60),.05); f.draw(INK,m-.055); f.on(PINK,cov(m)); f.draw(hx('8FD8FF'),ell(X-1.03,Y-.02,.075,.12),.03); return f
def laugh():
    f=Face(); cheeks(f,y=-.10,a=.15); f.draw(INK,seg(AX,Y,curve(lambda x:EY+.20-3.2*(x-EX)**2,.33,.87),.065)); f.draw(INK,poly(AX,Y,[(.22,.50),(.50,.66),(1.02,.86),(1.0,.98),(.42,.80),(.18,.62)]))
    top=lambda x:-.30+.16*x*x; o=np.maximum(ell(X,Y+.30,.70,.64),Y-top(X)); f.draw(INK,o-.05); f.on(THROAT,cov(o)); f.on(PINK,cov(np.maximum(ell(X,Y+.98,.36,.30),o))); z=np.maximum(o,-(Y-top(X)+.17)); f.on(TOOTH,cov(z+.005))
    for x in(-.42,-.21,0,.21,.42): f.on(INK,cov(np.maximum(np.abs(X-x)-.012,z)))
    for s in(-.50,.50): f.on(TOOTH,cov(np.maximum(poly(X,Y,[(s-.11,-.36),(s+.11,-.36),(s,-.66)]),o)))
    return f
def dizzy():
    f=Face(); x,y=X-np.sign(X)*EX,Y-EY; r=np.hypot(x,y); f.draw(WHITE,r-.30,.05); th=np.arctan2(y,x*np.sign(X)); g=.145; q=(r-(th/(2*np.pi))*g)/g; f.on(INK,cov(np.maximum(np.abs(q-np.round(q))*g-.033,r-.27))); f.draw(INK,seg(AX,Y,curve(lambda x:.84-.8*(x-EX)**2,.40,.80),.04))
    f.draw(PINK,np.maximum(ell(X-.24,Y+.72,.13,.20),Y+.62),.045); f.draw(INK,seg(X,Y,curve(lambda x:-.58+.07*np.sin(x*13),-.48,.48,60),.05)); return f
def dead():
    f=Face(); x,y=AX-EX,Y-EY
    for a in([(-.20,.22),(.20,-.22)],[(-.20,-.22),(.20,.22)]): f.draw(INK,seg(x,y,a,.07))
    f.draw(PINK,np.maximum(ell(X-.20,Y+.74,.15,.22),Y+.60),.045); f.draw(INK,seg(X,Y,[(-.46,-.56),(.46,-.60)],.05)); return f
def spew():
    f=Face(); cheeks(f,hx('9FE3C2'),-.24,.24); x=AX-EX; f.draw(WHITE,ell(x,Y-EY,.25,.27),.055); f.on(INK,cov(np.hypot(X-np.sign(X)*(EX-.05),Y-EY+.02)-.085)); f.draw(INK,seg(AX,Y,[(.34,.62),(.86,.78)],.05))
    o=ell(X,Y+.58,.40,.36); f.draw(INK,o-.05); k=S(0,.20,-o)[...,None]; f.on(hx('7FD6E8')*(1-k)+hx('1E3F66')*k,cov(o)); 
    for s in(-.20,.20): f.on(TOOTH,cov(np.maximum(poly(X,Y,[(s-.10,-.18),(s+.10,-.18),(s,-.44)]),o)))
    return f
if __name__=='__main__':
    sheet=np.zeros((512*SS,1024*SS,4))
    for i,fn in enumerate((calm,attack,roar,hurt,laugh,dizzy,dead,spew)):
        f=fn(); a=f.a.copy(); e=2*SS; a[:e]=0; a[-e:]=0; a[:,:e]=0; a[:,-e:]=0; r,c=i//4,i%4; q=sheet[r*H:(r+1)*H,c*W:(c+1)*W]; q[...,:3]=f.c; q[...,3]=a
    o=sheet.reshape(512,SS,1024,SS,4).mean((1,3)); Image.fromarray((o*255+.5).astype(np.uint8),'RGBA').save(OUT)
    bg=Image.new('RGBA',(1408,528),(222,212,250,255)); bg.alpha_composite(Image.open(OUT).resize((1408,528),Image.LANCZOS)); bg.convert('RGB').save(OUT.replace('.png','_view.jpg'),quality=90)

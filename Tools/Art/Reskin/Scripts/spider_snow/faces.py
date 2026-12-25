"""The spider's swap faces: 8 drawn eye sets on one 512x512 sheet (2 across, 4 down). Cell space: x -2..2, y -1..1."""
import numpy as np, sys
from PIL import Image
OUT=sys.argv[1]; SS=4; W,H=256*SS,128*SS
yy,xx=np.mgrid[0:H,0:W]; X=((xx+.5)/W*2-1)*2; Y=1-(yy+.5)/H*2; AX=np.abs(X); PX=2/128
hx=lambda h:np.array([int(h[i:i+2],16)/255 for i in(0,2,4)])
def S(a,b,x): k=np.clip((x-a)/(b-a),0,1); return k*k*(3-2*k)
def cov(d): return np.clip(.5-d/(PX/SS),0,1)          # sharp at 4x; the shrink to 256x128 makes it smooth
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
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
PLUM,INK=hx('2E123F'),hx('1B0828'); LILAC=hx('F3E4FF')
class Face:
    def __init__(s): s.c=np.repeat(np.repeat(PLUM[None,None],H,0),W,1); s.a=np.zeros((H,W))
    def on(s,col,k):
        col=np.asarray(col); col=col if col.ndim==3 else col[None,None]; s.c=s.c*(1-k[...,None])+col*k[...,None]
    def shape(s,d): s.a=np.maximum(s.a,cov(d))
EX,EY=.74,.06
def base(angry=False):
    f=Face()
    if angry: m=poly(AX,Y,[(0,.02),(.35,.22),(1.02,.66),(1.62,.92),(1.58,.3),(1.36,-.22),(.8,-.52),(.3,-.6),(0,-.62)])-.05
    else: m=smin(ell(AX-EX,Y-EY,.80,.84),ell(X,Y+.22,.55,.42),.22)
    f.shape(m); f.on(hx('4A2160'),cov(np.abs(m+.05)-.022)*.9)
    for x,y,r in ((1.72,.10,.085),(1.80,-.24,.075),(1.56,-.50,.085)):     # the little extra spider eyes
        y+=(-.12 if angry else 0); d=np.hypot(AX-x,Y-y)-r; f.shape(d)
    return f
def nose(f,y=-.42):
    d=poly(AX,Y-y,[(0,.24),(.17,.03),(.11,-.12),(0,-.30)])-.03; f.shape(d-.045); f.on(INK,cov(d-.045)); k=cov(d)
    f.on(hx('F7A614'),k); f.on(hx('FFD35A'),k*cov(poly(X,Y-y,[(-.02,.24),(-.17,.03),(-.04,-.02)])-.01)); f.on(hx('D9780A'),k*S(-.02,-.26,Y-y)*.8)
def iris(f,r=.50,pupil=.24,look=0):
    x,y=AX-EX,Y-EY-look; d=ell(x,y,r*.94,r*1.08); k=cov(d); t=np.clip(-(y/r)*.5+.5,0,1)
    f.on(hx('4B0B73'),k); t=t[...,None]; f.on(hx('7A14B4')*(1-t)+hx('D65BFF')*t,cov(d+.055)); f.on(INK,cov(ell(x,y-.05,pupil*.95,pupil*1.1)))
    sx=X-np.sign(X)*EX; f.on(hx('FFFFFF'),cov(ell(sx+.16*r/.5,y-.22*r/.5,.17*r/.5,.20*r/.5))); f.on(hx('F0C8FF'),cov(ell(sx-.20*r/.5,y+.24*r/.5,.075,.075)))
def glow(f,d,w=.2):                                                      # white-hot core, magenta edge
    k=S(0,w,-d)[...,None]; f.on(hx('E21CD8')*(1-k)+hx('FF9CF4')*k,cov(d))
def calm(): f=base(); iris(f); nose(f); return f
def attack():
    f=base(True); d=poly(AX,Y,[(.24,-.12),(.50,.12),(.95,.40),(1.34,.56),(1.27,.20),(1.02,-.10),(.62,-.24)])-.03; f.on(hx('6A0B78'),cov(d-.05)); glow(f,d); f.on(hx('FFFFFF'),cov(ell(AX-.84,Y-.14,.17,.10))*.9); nose(f,-.46); return f
def alert():
    f=base(); x,y=AX-EX,Y-EY; d=ell(x,y,.56,.64); k=S(.9,-.6,y)[...,None]; f.on(hx('FFFFFF')*(1-k)+hx('E2CDFB')*k,cov(d)); f.on(hx('8A1CC4'),cov(np.hypot(x,y)-.20)); f.on(INK,cov(np.hypot(x,y)-.11)); f.on(hx('FFFFFF'),cov(np.hypot(x+.06,y-.07)-.045)); nose(f); return f
def hurt(): f=base(); f.on(LILAC,cov(seg(AX,Y-EY,[(1.12,.36),(.44,0),(1.12,-.36)],.095))); nose(f); return f
def laugh():
    f=base(); x=AX-EX; f.on(LILAC,cov(np.maximum(np.abs(np.hypot(x,(Y-EY+.22)*.92)-.42)-.10,-(Y-EY+.20)))); f.on(LILAC,cov(np.hypot(np.abs(x)-.42,Y-EY+.20)-.10)); nose(f); return f
def dizzy():
    f=base(); x,y=X-np.sign(X)*EX,Y-EY; r=np.hypot(x,y); th=np.arctan2(y,x*np.sign(X)); g=.20; q=(r-(th/(2*np.pi))*g)/g; d=np.abs(q-np.round(q))*g-.052; f.on(LILAC,cov(np.maximum(d,r-.56))); nose(f); return f
def dead(): f=base(); x,y=AX-EX,Y-EY; f.on(LILAC,np.maximum(cov(seg(x,y,[(-.32,.32),(.32,-.32)],.095)),cov(seg(x,y,[(-.32,-.32),(.32,.32)],.095)))); nose(f); return f
def sleepy():
    f=base(); iris(f); y=Y-EY; lid=cov(-(y-.02+.10*(AX-EX)))*cov(ell(AX-EX,y,.56,.62)); f.on(hx('5B2B78'),lid); f.on(INK,cov(np.abs(y-.02+.10*(AX-EX))-.04)*cov(np.abs(AX-EX)-.52)); nose(f); return f
NAMES=['Calm','Attack','Alert','Hurt','Laugh','Dizzy','Dead','Sleepy']; sheet=np.zeros((512*SS,512*SS,4))
for i,fn in enumerate((calm,attack,alert,hurt,laugh,dizzy,dead,sleepy)):
    f=fn(); a=f.a.copy(); e=2*SS; a[:e]=0; a[-e:]=0; a[:,:e]=0; a[:,-e:]=0
    r,c=i//2,i%2; q=sheet[r*H:(r+1)*H,c*W:(c+1)*W]; q[...,:3]=f.c; q[...,3]=a
o=sheet.reshape(512,SS,512,SS,4).mean((1,3)); Image.fromarray((o*255+.5).astype(np.uint8),'RGBA').save(OUT)
bg=Image.new('RGBA',(1024,1024),(214,202,246,255)); bg.alpha_composite(Image.open(OUT).resize((1024,1024),Image.LANCZOS)); bg.convert('RGB').save(OUT.replace('.png','_view.jpg'),quality=90)

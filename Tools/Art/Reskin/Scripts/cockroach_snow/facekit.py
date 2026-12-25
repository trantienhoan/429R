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

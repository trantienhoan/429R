"""The snowman boss's mean faces (user, 2026-12-25: "Make the last boss rarely use his cute face, he is a mean one"): 1024 x 256, 4
across: glare, smirk, grin, cackle. Drawn like the other 8 (faces.py), same place for the carrot.   python mean_faces.py <out.png>"""
import sys, os
sys.argv=[sys.argv[0],sys.argv[1]]; exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)),'faces.py'),encoding='utf-8').read().split("if __name__")[0])
SX=np.sign(X)
def slits(f,low=.0,lid=0.,look=0.):
    """Narrow angry eyes: a heavy lid on top, a small bright pupil that looks at you."""
    P=[(.16,.06+low),(.40,.24+low),(1.00,.50+low-lid),(1.06,.28+low),(.86,.06+low),(.56,-.04+low),(.30,-.02+low)]; d=poly(AX,Y,P); k=S(.01,.13,-d)[...,None]; f.draw(INK,d-.045); f.on(PINK*(1-k)+HOT*k,cov(d+.008))
    x=X-SX*.60-look; f.on(INK,cov(np.maximum(ell(x,Y-.17-low,.075,.17),d+.02))); f.on(WHITE,cov(np.maximum(ell(x+.05,Y-.24-low,.035,.045),d+.03)))
def brows(f,a=(.10,.20),b=(1.16,.80),w=.075,up=0.): f.draw(INK,poly(AX,Y,[(a[0],a[1]-w+up),(a[0]+.04,a[1]+w+up),(b[0]-.10,b[1]+w*.9+up),(b[0],b[1]-w*.8+up),(.52,(a[1]+b[1])/2-w*1.3+up)])-.012)
def fang(f,x,y,w,h,ink=.03): f.draw(TOOTH,poly(X,Y,[(x-w,y),(x+w,y),(x,y-h)]),ink)
def glare():
    f=Face(); slits(f); brows(f); m=curve(lambda x:-.62-.30*x*x*np.sign(1),-.50,.50); fang(f,-.26,-.63,.085,-.19); fang(f,.26,-.63,.085,-.19); f.draw(INK,seg(X,Y,m,.055)); return f
def smirk():
    """One side of the mouth pulled up, a fang over the lip."""
    f=Face(); slits(f,look=.05); brows(f); y=lambda x:-.66+.10*np.sin(x*2.2)+.34*np.clip(x+.05,0,2)**1.7
    f.draw(INK,seg(X,Y,curve(y,-.50,.66),.056)); f.draw(INK,seg(X,Y,[(.60,-.36),(.74,-.42),(.70,-.24)],.045)); fang(f,.30,y(.30)-.02,.095,.24); return f
def teeth(f,top,bot,x0,x1,n):
    o=poly(X,Y,[(x,top(x)) for x in np.linspace(x0,x1,21)]+[(x,bot(x)) for x in np.linspace(x1,x0,21)]); f.draw(INK,o-.055); f.on(TOOTH,cov(o))
    mid=lambda x:(top(x)+bot(x))/2; f.on(INK,cov(np.maximum(seg(X,Y,[(x,mid(x)+(.055 if i%2 else -.055)) for i,x in enumerate(np.linspace(x0+.03,x1-.03,2*n+1))],.018),o)))
    return o
def grin():
    """A wide crooked grin of pointed teeth."""
    f=Face(); slits(f,look=-.03); brows(f,(.10,.16),(1.17,.84)); teeth(f,lambda x:-.52+.36*x*x+.06*x,lambda x:-.86+.66*x*x+.06*x,-.74,.74,7); return f
def cackle():
    """Laughing at you, eyes wide open."""
    f=Face(); evil(f,.02); top=lambda x:-.30+.12*x*x; o=np.maximum(ell(X,Y+.28,.74,.68),Y-top(X)); f.draw(INK,o-.05); f.on(THROAT,cov(o)); f.on(PINK,cov(np.maximum(ell(X,Y+.98,.38,.28),o)))
    for i,x in enumerate(np.linspace(-.54,.54,6)): f.on(TOOTH,cov(np.maximum(poly(X,Y,[(x-.115,-.18),(x+.115,-.18),(x,top(x)-(.30 if i in(1,4) else .19))]),o)))
    for x in(-.24,0,.24): f.on(TOOTH,cov(np.maximum(poly(X,Y,[(x-.10,-1.),(x+.10,-1.),(x,-.76)]),o)))
    return f
sheet=np.zeros((H,4*W,4))
for i,fn in enumerate((glare,smirk,grin,cackle)):
    f=fn(); a=f.a.copy(); e=2*SS; a[:e]=0; a[-e:]=0; a[:,:e]=0; a[:,-e:]=0; q=sheet[:,i*W:(i+1)*W]; q[...,:3]=f.c; q[...,3]=a
o=sheet.reshape(256,SS,1024,SS,4).mean((1,3)); Image.fromarray((o*255+.5).astype(np.uint8),'RGBA').save(OUT)
bg=Image.new('RGBA',(1408,264),(222,212,250,255)); bg.alpha_composite(Image.open(OUT).resize((1408,264),Image.LANCZOS)); bg.convert('RGB').save(OUT.replace('.png','_view.jpg'),quality=90)

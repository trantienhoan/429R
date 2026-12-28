"""The Totem Tower's weak spot sign without its ring (user, 2026-12-25: "remove the circle, keep the middle only"): only the
crack, a little bigger, with a faint glow close to it.   python weak_spot.py <old picture> <new picture>"""
import sys, numpy as np
from PIL import Image
i=Image.open(sys.argv[1]).convert('RGBA'); n=i.size[0]; BIG=1.22; SS=4
a=np.array(i,float); y,x=np.mgrid[0:n,0:n]+.5-n/2; r=np.hypot(x,y)
crack=(a[...,3]>250)&(r<88); keep=a.copy(); keep[...,3]=np.where(crack,255,0); keep[~crack,:3]=a[crack][:,:3].max(0)
w=int(n*BIG*SS/2)*2; big=Image.fromarray(keep.astype(np.uint8),'RGBA').resize((w,w),Image.LANCZOS); o=(w-n*SS)//2; big=big.crop((o,o,o+n*SS,o+n*SS)).resize((n,n),Image.LANCZOS)
b=np.array(big,float); glow=70*np.clip(1-r/92,0,1)**1.6; k=b[...,3]/255; g=np.array(a[n//2,n//2+6,:3]); tone=np.array([255,214,140.]); al=k+(glow/255)*(1-k)
out=np.zeros_like(b); out[...,:3]=(b[...,:3]*k[...,None]+tone*((glow/255)*(1-k))[...,None])/np.maximum(al,1e-4)[...,None]; out[...,3]=al*255
Image.fromarray(np.clip(out,0,255).astype(np.uint8),'RGBA').save(sys.argv[2])

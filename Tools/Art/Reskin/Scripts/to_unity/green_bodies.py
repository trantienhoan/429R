"""The small and fat Christmas bugs' green look: a copy of <Bug>_Snow_Body.png where only the snow (white to lavender and
purple) turns green, white where it's brightest (a snow cap). Legs, berries, gold, ice and wings keep their colours; the
UVs are the same. Run it again after repainting a body: python green_bodies.py"""
import os, numpy as np
from PIL import Image
T=os.path.join(os.path.dirname(os.path.abspath(__file__)),'..','..','Textures','')
KEEP={'Spider':[(98,424,153,500)],'Cockroach':[(98,424,153,500),(153,262,257,500)],'Bee':[(112,0,250,500),(256,376,322,500),(322,420,379,500)]}  # ice and wings: x0,y0,x1,y1 of 512
RAMP=[(.0,(8,44,26)),(.35,(12,74,40)),(.62,(24,112,60)),(.80,(44,150,84)),(.90,(96,190,122)),(.955,(206,240,214)),(1.,(250,255,250))]
for bug,keep in KEEP.items():
    a=np.asarray(Image.open(T+bug+'_Snow_Body.png').convert('RGB')).astype(float)/255; mx,mn=a.max(-1),a.min(-1); d=mx-mn+1e-9; r,g,b=a[...,0],a[...,1],a[...,2]
    h=np.where(mx==r,(g-b)/d%6,np.where(mx==g,(b-r)/d+2,(r-g)/d+4))*60; s=d/(mx+1e-9); L=.3*r+.5*g+.2*b
    snow=((h>232)&(h<290)&(mx>.45))|((s<.05)&(mx>.7)); m=np.asarray(Image.fromarray((snow*255).astype('uint8'))).astype(float)/255
    k=a.shape[0]/512
    for x0,y0,x1,y1 in keep: m[int(y0*k):int(y1*k),int(x0*k):int(x1*k)]=0
    x=[p[0] for p in RAMP]; green=np.stack([np.interp(L,x,[p[1][c]/255 for p in RAMP]) for c in range(3)],-1)
    o=a*(1-m[...,None])+green*m[...,None]; Image.fromarray((o*255).round().astype('uint8')).save(T+bug+'_Snow_Body_Green.png'); print(bug,f'{m.mean():.0%} recoloured')

# Writes the Christmas copy of the bedroom furniture atlas Set 2 (2026-12-23): the living-room paintings show the user's
# Christmas Picture Pack (Exports/Xmas/Picture_Pack; user: "use new images from that pack", not snowball recolours):
# 5 Cocoa Bath, 6 Star Thief, 7 Boxing Day, 10 (the oval) the left of Snow Fort Showdown, 8 Toy Workshop (stored
# turned 90 deg clockwise like the big jigsaw). snow_paint.py (the snowball recolours) is no longer used. Starts from the Halloween atlas; only the 5 canvases (+4 px
# mip-map margin) change, checked below.
#   uv run --python 3.12 --with pillow --with numpy python tools/compose_set2.py [--apply]
import sys, os, numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
REPO="C:/Github_Repository/429R/"
SRC=REPO+"Assets/M_Textures/Bedroom_Furniture_Set2/furniture_set2_Bedroom_Furniture_Set2_Diffuse.png"
DST=REPO+"Assets/Themes/Christmas/Textures/Furniture/Bedroom_Furniture_Set2_Diffuse_Xmas.png"
PACK=REPO+"Exports/Xmas/Picture_Pack/"
# painting -> (picture, where the crop centres across the picture 0..1, turned clockwise in the atlas)
PICTURES={5:("Small/429_Xmas_CocoaBath.png",0.5,False),6:("Small/429_Xmas_StarThief.png",0.5,False),
          7:("Small/429_Xmas_BoxingDay.png",0.5,False),10:("Big/429_Xmas_SnowFortShowdown.png",0.31,False),
          8:("Big/429_Xmas_ToyWorkshop.png",0.5,True)}
def fit(path,w,h,cx):
    p=Image.open(path).convert('RGB'); s=max(w/p.width,h/p.height)
    p=p.resize((round(p.width*s),round(p.height*s)),Image.LANCZOS)
    l=min(max(round(p.width*cx-w/2),0),p.width-w); tp=(p.height-h)//2
    return p.crop((l,tp,l+w,tp+h))
M=4
RECTS={5:(710,892,984,1201),6:(502,1583,776,1893),7:(502,1229,776,1554),8:(3,3,687,1219),10:(721,421,1045,867)}
atlas=Image.open(SRC); mode=atlas.mode; base=np.asarray(atlas).copy(); out=atlas.copy()
allowed=np.zeros(base.shape[:2],bool)
for k,(x0,y0,x1,y1) in RECTS.items():
    X0,Y0,X1,Y1=max(0,x0-M),max(0,y0-M),min(2048,x1+M),min(2048,y1+M)
    allowed[Y0:Y1,X0:X1]=True
    pic,cx,turned=PICTURES[k]
    if turned: piece=fit(PACK+pic,Y1-Y0,X1-X0,cx).rotate(-90,expand=True)   # the wall's wide picture, stored turned
    else: piece=fit(PACK+pic,X1-X0,Y1-Y0,cx)
    if mode=='RGBA':
        al=atlas.crop((X0,Y0,X1,Y1)).getchannel('A'); piece=piece.convert('RGBA'); piece.putalpha(al)
    out.paste(piece.convert(mode),(X0,Y0))
new=np.asarray(out)
diff=(new!=base).any(-1) if new.ndim==3 else (new!=base)
assert not diff[~allowed].any(), "pixels changed outside the canvases"
for k,(x0,y0,x1,y1) in RECTS.items(): assert diff[y0:y1,x0:x1].mean()>0.5, k
print("changed px", int(diff.sum()), "all inside the 5 canvases; mode", mode, atlas.size)
if "--apply" in sys.argv:
    os.makedirs(os.path.dirname(DST),exist_ok=True); out.save(DST); print("wrote", DST)
else:
    out.crop((0,0,1100,1900)).resize((550,950)).save('set2_xmas_preview.png')

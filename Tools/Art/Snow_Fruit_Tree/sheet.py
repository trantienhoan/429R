import os
import sys; from PIL import Image, ImageDraw
W=os.path.dirname(os.path.abspath(__file__))+'/'; out,cols,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); fs=sys.argv[4:]
ims=[Image.open(W+f+'.png').convert('RGB') for f in fs]; h=max(int(i.height*w/i.width) for i in ims)
S=Image.new('RGB',(cols*w,-(-len(ims)//cols)*h)); d=ImageDraw.Draw(S)
for k,i in enumerate(ims): x,y=(k%cols)*w,(k//cols)*h; S.paste(i.resize((w,int(i.height*w/i.width))),(x,y)); d.text((x+6,y+4),fs[k],fill=(255,255,0))
S.save(W+out,quality=90)

from PIL import Image
P='C:/Github_Repository/429R/plan/art/Pumpkin-Tree/Snow-Fruit/'
a=Image.open(P+'01-Turnaround.png').convert('RGB'); d=Image.open(P+'02-Details.png').convert('RGB')
cr=[a.crop((220,40,690,460)),a.crop((900,40,1260,460)),a.crop((215,520,690,960)),d.crop((1090,40,1470,470))]
W,H=640,583; S=Image.new('RGB',(W*4,H*2),(0,20,26))
for k,(c,n) in enumerate(zip(cr,('front','right','back','rear3'))):
    q=min(W/c.width,H/c.height); c=c.resize((int(c.width*q),int(c.height*q))); S.paste(c,(k*W+(W-c.width)//2,0)); r=Image.open(f'r_b_{n}.png').convert('RGB').resize((W,H)); S.paste(r,(k*W,H))
S.save('s_compare.jpg',quality=90)

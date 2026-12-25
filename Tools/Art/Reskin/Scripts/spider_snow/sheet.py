import sys; from PIL import Image
D='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/spider1/'; p=sys.argv[1]; ns=sys.argv[2:]; w=2 if len(ns)<=4 else 4; a=[Image.open(D+f'{p}_{n}.png').convert('RGB') for n in ns]; W,H=a[0].size
im=Image.new('RGB',(W*w,H*((len(ns)+w-1)//w))); [im.paste(x,((i%w)*W,(i//w)*H)) for i,x in enumerate(a)]; im.save(D+p+'.jpg',quality=90)

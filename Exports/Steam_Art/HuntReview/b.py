import math,subprocess,array,sys
def get(f):
 out=[]
 for fl in ['lowpass=f=135','highpass=f=1700','anull']:
  a=array.array('h',subprocess.check_output(['ffmpeg','-v','error','-i',f,'-t','55','-af',fl,'-ac','1','-ar','8000','-f','s16le','-']))
  e=[math.log(100+sum(x*x for x in a[i:i+80])/80) for i in range(0,len(a),80)]
  o=[max(0,e[i]-sum(e[i-5:i])/5) if i>=5 else 0 for i in range(len(e))]
  out.append(o)
 return [sum(q) for q in zip(*out)]
o=get(sys.argv[1])
for st in range(0,4200,600):
 v=o[st:st+600]
 peaks=sorted([x for x in range(4,len(v)-4) if v[x]==max(v[x-4:x+5])],key=lambda x:-v[x])[:12]
 print(sorted([(x+st)/100 for x in peaks]))
 print(sorted([(round(sum(a*b for a,b in zip(v,v[i:]))/len(v),2),i) for i in range(30,102)],reverse=True)[:4])

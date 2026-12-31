# A scored green paper seal stretches twice before unfolding from its center.
seal=mat('Sealed pine',(.004,.054,.034),0,.83)
for j in range(12):
 t0=(j-.5)*tau/12
 verts=[];faces=[]
 for i in range(7):
  t=t0+tau*i/72
  for r in (0,.28,.55,.78,1):
   verts.append((.218*r*cos(t),.054,cz+.28*r*sin(t)))
  if i:
   for l in range(4):
    k=5*(i-1)+l;faces.append((k,k+1,k+6,k+5))
 petal=geo('0 | paper %02d'%j,verts,faces,seal);petal.location.x=cx
 petal.data.materials.append(paper)
 sol=petal.modifiers.new('Ivory lining','SOLIDIFY');sol.thickness=.0018;sol.material_offset=1
 petal.shape_key_add(name='Intact')
 push=petal.shape_key_add(name='Knock')
 curl=petal.shape_key_add(name='Rip')
 for i,pt in enumerate(verts):
  r=(0,.28,.55,.78,1)[i%5]
  push.data[i].co.y-=.129*(1-r*r)**2
  t=t0+tau*(i//5)/72
  r2=(1.72,1.46,1.22,1.01,1)[i%5]+random.uniform(-.075,.075)*(1-r)
  curl.data[i].co=(.218*r2*cos(t),(.012,-.135,-.15,-.036,.054)[i%5],cz+.28*r2*sin(t))
 for f,v in [(1,0),(10,0),(13,.69),(16,0),(18,0),(21,.97),(24,.12),(26,.72),(29,0)]:key(push,'value',f,v)
 for f,v in [(24,0),(27,.45),(31,1)]:key(curl,'value',f,v)
 scales(petal,[(32,1),(41,0)])
# crisp reflected streaks
for loc,power in [((-.8,-1.3,1.48),3.1),((1.5,-1.4,.21),1.6)]:
 d=b.data.lights.new('Rim strip','AREA');d.shape='RECTANGLE';d.size=1.9;d.size_y=.11;d.energy=power;d.color=(1,.94,.72)
 strip=obj('Rim strip',d);strip.location=loc;aim(strip,(0,0,0))
for x,z,r in [(-1.205,.415,.068),(-1.014,-.404,.038),(.259,.504,.045),(1.199,-.363,.059)]:
 leaf=clover('Clover dust',(x,.07,z),r,lime)
if 'mid' in sys.argv:
 for frame in (26,31,36):
  s.frame_set(frame);render('test%d'%frame)
s.frame_set(1)


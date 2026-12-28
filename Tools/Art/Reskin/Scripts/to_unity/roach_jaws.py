"""The Christmas cockroaches' ice jaws, moved out of the drawn eyes (plan/art/Roach-Fangs/README.md, 2026-12-26).
The leap, alert, bite, dodge and walk-back clips tip the jaw bones up 40-46 degrees, which swung the fangs over the eyes. The roots
now sit lower under the cheeks, the tips point down and a little out, and part of each jaw's weight is on the Head: the bite is a
bit smaller on this skin only, no clip changes. export_snow_bugs.py calls fix() on every cockroach. It moves only the jaws
model.py and boss.py built (points exactly where those scripts put them); jaws reshaped by hand in 429_Reskin.blend stay as they are.
model.py and boss.py have the new numbers too: keep the three places the same."""
import numpy as np
PENT=[(np.sin(a),np.cos(a)) for a in np.arange(5)*2*np.pi/5]; JAWS=('Jaw.R','Jaw.L','Jaw_Fang.R','Jaw_Fang.L')
SMALL_OLD=((-.036,-.150,.112),(-.040,-.168,.088),(-.026,-.172,.062)); SMALL=((-.036,-.140,.102),(-.045,-.158,.078),(-.034,-.162,.054))
BOSS_OLD=((-.036,-.150,.112),(-.043,-.176,.078),(-.024,-.184,.040)); BOSS=((-.036,-.140,.102),(-.048,-.166,.068),(-.032,-.174,.032))
HEAD_SHARE=(.5,.5,.35)                                       # root ring, middle ring, tip
def points(P,r0,r1,left):
    """bugkit.tube for the 'fang' part: two rings of five and the tip."""
    P=[np.array(p,float)*((-1 if left else 1),1,1) for p in P]; nz=lambda v:v/np.linalg.norm(v); X=np.array((1.,0,0)); out=[]
    for c,d,r in ((P[0],P[1]-P[0],r0),(P[1],P[2]-P[0],r1)):
        n=nz(np.cross(nz(d),X)); out+=[c+X*q*r+n*s*r for q,s in PENT]
    return np.array(out+[P[2]])
def fix(o):
    """o = a cockroach body object. True when its jaws were the old ones and have been moved."""
    boss='_Boss' in o.name; me=o.data; g=[x.name for x in o.vertex_groups]; old,new,r=(BOSS_OLD,BOSS,(.0205,.0170)) if boss else (SMALL_OLD,SMALL,(.0165,.0135))
    ids=[v.index for v in me.vertices if v.groups and all(g[k.group] in JAWS for k in v.groups)]
    if len(ids)!=22: return False
    for left in (0,1):
        got=np.array([me.vertices[i].co[:] for i in ids[left*11:left*11+11]])
        if np.abs(got-points(old,*r,left)).max()>2e-4: return False
    head=o.vertex_groups['Head']
    for left in (0,1):
        for k,(i,p) in enumerate(zip(ids[left*11:left*11+11],points(new,*r,left))):
            v=me.vertices[i]; h=HEAD_SHARE[k//5]; v.co=p
            for q in list(v.groups): o.vertex_groups[q.group].add([i],q.weight*(1-h),'REPLACE')
            head.add([i],h,'REPLACE')
    me.update(); return True

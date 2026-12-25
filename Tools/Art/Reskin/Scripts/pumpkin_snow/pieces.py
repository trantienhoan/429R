"""The broken snowball: the CURRENT Snow_Ball (and its face) cut into the game's 7 pieces, twice (the runners' pieces and the
pumpkin_0 ones lie differently). A piece keeps the old piece's own point, so it goes in the old one's place; the outside keeps
the ball's own colours, the inside is a dark violet core. The small gap between the pieces is the crack you see while it's
cracked but not broken yet; the cracked face is cut along the same lines.
  blender -b --factory-startup --python pieces.py -- [out .blend]        SRC=<.blend with Snow_Ball and Snow_Ball_Face>"""
import bpy, bmesh, sys, os
import numpy as np
from mathutils import Vector
J='K:/WORK_2026/08_04/_claude/reskin_2026-12-25/snowballs/'; a_=sys.argv[sys.argv.index('--')+1:] if '--' in sys.argv else []
OUT=a_[0] if a_ else J+'Snow_Pieces.blend'; SRC=os.environ.get('SRC') or J+'Snow_Pumpkins.blend'; PX=64; CORE=6; GAP=float(os.environ.get('GAP',.010))
# Where the 7 pieces' own points are in the whole ball (Blender: x right, -y front, z up), from the pumpkins' pieces.
SETS={'Evil':[(0.03742, 0.01273, 0.33981), (-0.16945, -0.12348, 0.26463), (-0.13306, 0.12969, 0.13324), (-0.19592, 0.05212, 0.23242), (-0.03242, -0.1186, 0.08002), (0.0838, 0.14795, 0.1605), (0.10708, -0.16014, 0.23786)],
      'Ball':[(-0.0819, -0.1904, 0.21346), (0.06156, -0.00947, 0.36658), (-0.15388, 0.05067, 0.11338), (0.10525, -0.1732, 0.09456), (0.16434, -0.11943, 0.25869), (-0.0582, 0.07049, 0.35538), (0.07259, 0.10362, 0.10397)]}
bpy.ops.wm.read_factory_settings(use_empty=True)
with bpy.data.libraries.load(SRC) as (src,to): to.meshes=['Snow_Ball','Snow_Ball_Face']
ball,skin=to.meshes; assert ball and skin,('no Snow_Ball in',SRC)
MID=np.mean([v.co[:] for v in ball.vertices],0); REACH=max(np.linalg.norm(np.array(v.co)-MID) for v in ball.vertices)
def core_uv(p): k=np.clip((np.linalg.norm(np.array(p)-MID)/REACH-.15)/.8,.01,.99); return ((2+(PX-4)*k)/PX,(CORE*8+4)/PX)
def cell(me,P,i,fill):
    """What of a mesh lies in piece i: nearer to its point than to any other's, less half the gap."""
    bm=bmesh.new(); bm.from_mesh(me); uv=bm.loops.layers.uv.active; L=bm.faces.layers.int.new('core')
    for j,q in enumerate(P):
        if j==i: continue
        n=(q-P[i])/np.linalg.norm(q-P[i]); r=bmesh.ops.bisect_plane(bm,geom=bm.verts[:]+bm.edges[:]+bm.faces[:],dist=1e-6,plane_co=Vector((P[i]+q)/2-n*GAP/2),plane_no=Vector(n),clear_outer=True)
        e=[g for g in r['geom_cut'] if isinstance(g,bmesh.types.BMEdge)]
        if fill and len(e)>2:
            for f in bmesh.ops.contextual_create(bm,geom=e)['faces']: f[L]=1
    if fill:
        bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=.004); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-4); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
        for f in bm.faces:
            if f[L]:
                for l in f.loops: l[uv].uv=core_uv(l.vert.co)
    return bm
def done(bm,name,at,mats):
    L=bm.faces.layers.int.get('core'); L and bm.faces.layers.int.remove(L); bmesh.ops.translate(bm,verts=bm.verts,vec=-Vector(at)); 
    for f in bm.faces: f.smooth=False
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); [me.materials.append(m) for m in mats]; o=bpy.data.objects.new(name,me); o.location=at; bpy.context.scene.collection.objects.link(o)
    V=np.array([v.co[:] for v in me.vertices]); E=[e for e in me.edges]; ed={}
    for p in me.polygons:
        for k in p.edge_keys: ed[k]=ed.get(k,0)+1
    print('##',name,'tris',sum(len(p.vertices)-2 for p in me.polygons),'open edges',sum(v!=2 for v in ed.values()),'size',np.ptp(V,0).round(3)); return o
for s,P in SETS.items():
    P=np.array(P); face=bmesh.new(); 
    for i in range(7):
        done(cell(ball,P,i,True),f'Snow_{s}_Piece_{i+1}',P[i],ball.materials)
        t=cell(skin,P,i,False); m=bpy.data.meshes.new('t'); t.to_mesh(m); t.free(); face.from_mesh(m); bpy.data.meshes.remove(m)
    o=done(face,f'Snow_{s}_Crack_Face',(0,0,0),skin.materials); o['Face']=11; o.id_properties_ui('Face').update(min=0,max=15,description='Which drawn face: 0-7, 14, 15 funny, 8 fight, 9 hurt, 10 tired, 11 crazy, 12 scared, 13 dizzy')
bpy.data.meshes.remove(ball); bpy.data.meshes.remove(skin)
if __name__=='__main__' or True: bpy.ops.wm.save_as_mainfile(filepath=OUT,compress=True); print('## saved',OUT)

"""Holes test: the same picture with and without back faces, from 14 sides. Pixels that differ = a face pointing the wrong way or a gap (what Unity would show see-through)."""
import bpy, sys, numpy as np; from mathutils import Vector
P,N,F=sys.argv[-3:]; bpy.ops.wm.open_mainfile(filepath=P); s=bpy.context.scene; s.render.engine='BLENDER_WORKBENCH'; sh=s.display.shading; sh.color_type='RANDOM'; sh.light='FLAT'; s.display.render_aa='OFF'; s.render.resolution_x=s.render.resolution_y=500; s.render.film_transparent=True; s.view_settings.view_transform='Standard'
for o in bpy.data.objects:
    if o.type=='MESH' and o.name!=N: o.hide_render=True
o=bpy.data.objects[N]; NM=o.data.attributes['part']; cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(cam); s.camera=cam; cam.data.type='ORTHO'; cam.data.ortho_scale=1.15
def part_of(q):
    if not len(q): return np.zeros(0)
    l=np.where(r<=.0031308,r*12.92,1.055*r**(1/2.4)-.055); return np.array([NM.data[int(np.abs(l-x).sum(1).argmin())].value for x in q[:,:3]])
def near(q):
    q=q[q[:,3]>.5][:,:3]; l=np.where(r<=.0031308,r*12.92,1.055*r**(1/2.4)-.055); f=[int(np.abs(l-x).sum(1).argmin()) for x in q[::3]]; fc.update(f); return [NM.data[i].value for i in f]
def shot(k):
    s.render.filepath=F+k+'.png'; s.render.image_settings.file_format='PNG'; bpy.ops.render.render(write_still=True); i=bpy.data.images.load(s.render.filepath); a=np.empty(500*500*4,np.float32); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(500,500,4)
# depth: colour every face by its number so "another face shows here" counts too
me=o.data; ca=me.color_attributes.new('n','FLOAT_COLOR','CORNER'); r=np.random.RandomState(1).rand(len(me.polygons),3); lp=np.zeros((len(me.loops),4),np.float32); lp[:,3]=1
for p in me.polygons: lp[p.loop_start:p.loop_start+p.loop_total,:3]=r[p.index]
ca.data.foreach_set('color',lp.ravel()); me.color_attributes.active_color=ca; sh.color_type='VERTEX'; tot=0; out=[]; import collections; who=collections.Counter(); key=None; fc=collections.Counter(); hole=[]
for i,d in enumerate([(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]+[(x,y,z) for x in(-1,1) for y in(-1,1) for z in(-1,1)]):
    v=Vector(d).normalized(); cam.location=Vector((0,.08,.24))+v*3; cam.rotation_euler=v.to_track_quat('Z','Y').to_euler(); sh.show_backface_culling=False; a=shot('x'); sh.show_backface_culling=True; b=shot('y'); m=np.abs(a-b).max(2)>.02; out.append(int(m.sum())); who.update(near(a[m])); gp=m&(b[...,3]<.5); m2=m&(b[...,3]>.5); pa=part_of(a[m2]); pb=part_of(b[m2]); hole.append(int(gp.sum()+(pa!=pb).sum())); tot+=int((a[...,3]>.5).sum())
print('##',N,'parts seen from behind',dict(who),'worst faces',[(f,NM.data[f].value,c,[round(x,2) for x in o.data.polygons[f].center],[round(x,2) for x in o.data.polygons[f].normal]) for f,c in fc.most_common(6)]);print('##',N,'pixels that differ per side',out,'of',tot)
print('##',N,'REAL HOLES per side',hole)

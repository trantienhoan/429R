"""Puts the props (Snow_Props.blend, made by model.py) on the wall of the user's open 429_Reskin.blend, under "Ghosts and slimes":
Old, New and Broken of each. Run inside that Blender (exec), never headless; it takes an undo step first and never saves. Run it
again after a new model.py: only the meshes it made itself are replaced."""
import bpy, json, os
import numpy as np
from mathutils import Vector, Matrix
ART='K:/Repository/429R/Tools/Art/Reskin'; NEW=globals().get('NEW') or 'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/props/Snow_Props.blend'; OLD=globals().get('OLD') or 'K:/WORK_2026/08_04/_claude/unity_snow_2026-12-25/rest_meshes.json'
assert os.path.basename(bpy.data.filepath)=='429_Reskin.blend' and bpy.context.mode=='OBJECT',(bpy.data.filepath,bpy.context.mode)
bpy.ops.ed.undo_push(message='Before the Christmas props')
D=bpy.data; TOP='Christmas props'
c=D.collections.get(TOP)
if c:
    for o in list(c.all_objects): D.objects.remove(o)
else: c=D.collections.new(TOP); D.collections['2 Pumpkins and snow'].children.link(c)
def child(n):
    k=D.collections.get(n) or D.collections.new(n)
    if n not in c.children: c.children.link(k)
    return k
# --- the new meshes (the old ones of the same name go) and their materials
with D.libraries.load(NEW) as(src,to): names=[n for n in src.meshes if n.startswith('Snow_')]
for n in names:
    m=D.meshes.get(n)
    if m: m.name='_old '+n
with D.libraries.load(NEW) as(src,to): to.objects=[n for n in src.objects if n.startswith('Snow_')]
got={o.data.name:o for o in to.objects}; place={n:o.matrix_basis.copy() for n,o in got.items()}; face={n:o['Face'] for n,o in got.items() if 'Face' in o}
P=D.materials.get('Snow Props')
def base(m,n): return next((x for x in D.materials if x.name==n),m)
for me in [o.data for o in to.objects]:
    for i,m in enumerate(me.materials):
        n=m.name.split('.')[0]; me.materials[i]={'Snow Prop faces':D.materials['Snow Pumpkin faces'],'Snow Prop eyes':D.materials['Snow Pumpkin eyes']}.get(n,base(m,n))
for i in D.images:
    if os.path.basename(i.filepath.replace('\\','/'))=='Snow_Props.png': i.filepath='//Textures\\Snow_Props.png'; i.name='Snow_Props'; i.reload()
for o in to.objects: D.objects.remove(o)
for m in [m for m in D.meshes if m.name.startswith('_old ')]:
    good=D.meshes.get(m.name[5:]); m.user_remap(good); D.meshes.remove(m)
for m in [m for m in D.materials if m.name.startswith('Snow Prop') and not m.users]: D.materials.remove(m)
# --- the old look
J=json.load(open(OLD)); pal=D.materials.get('Old Christmas props')
if not pal:
    pal=D.materials.new('Old Christmas props'); pal.use_nodes=True; t=pal.node_tree; i=t.nodes.new('ShaderNodeTexImage'); i.image=D.images['Old Xmas_Palette']; b=next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED'); t.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.7
def old(k,name):
    n=name+' - Old mesh'
    if n in D.meshes: return D.meshes[n]
    d=J[k]; v=np.array(d['v']).reshape(-1,3); uv=np.array(d['uv']).reshape(-1,2); Q=np.stack([-v[:,0],-v[:,2],v[:,1]],1); F=np.array(d['sub'][0]).reshape(-1,3)
    if 'Giant' in k: F=np.array([f for f in F if Q[f][:,2].min()>5.6])      # only his head
    use,ix=np.unique(F,return_inverse=True); F=ix.reshape(-1,3); Q=Q[use]; uv=uv[use]
    m=D.meshes.new(n); m.from_pydata(Q.tolist(),[],F.tolist()); L=m.uv_layers.new(name='UVMap'); [setattr(L.data[l.index],'uv',uv[l.vertex_index]) for l in m.loops]; m.materials.append(pal); return m
T=Matrix.Translation; R180=Matrix.Rotation(np.pi,4,'Z')
def put(title,tag,x,z,parts,size=.92,spread=0.,turn=0.):
    k=child(title); e=D.objects.new(f'{title} - {tag}',None); e.empty_display_size=.1; k.objects.link(e)
    A=np.array([(M@v.co)[:] for m,M in parts for v in m.vertices]); lo,hi=A.min(0),A.max(0); mid=Vector((lo+hi)/2); s=size/max(hi-lo)/(1+spread*.8)
    e.matrix_world=T((x,0,z))@Matrix.Rotation(turn,4,'Z')@Matrix.Scale(s,4)
    for m,M in parts:
        o=D.objects.new(f'{m.name.replace(" - Old mesh","")} - {tag}',m); k.objects.link(o); o.parent=e; o.matrix_basis=T((M.translation-mid)*spread-mid)@M
        if m.name in face: o['Face']=face[m.name]
Y=Matrix(); X0,DX=26.2,1.07; ZO,ZN,ZB=3.45,2.25,1.0
g=lambda *n:[(D.meshes[x],Y) for x in n]
pcs=lambda p:[(D.meshes[n],place[n]) for n in names if n.startswith(p)]
S=[('Plain snowball','Snowball_Plain.fbx/pumpkin_1',g('Snow_Plain'),pcs('Snow_Plain_Piece')),('Bowling ball','Snowball_Plain.fbx/pumpkin_1',g('Snow_Round'),None),('Boulder','Snow_Boulder.fbx/Stone_Pumpkin',g('Snow_Boulder'),pcs('Snow_Boulder_Piece')),
   ('Candle bowl','Snow_Candle_Bowl.fbx/pumpkin_2',g('Snow_Candle_Bowl'),pcs('Snow_Candle_Piece')),('Music player','Snow_Music_Player.fbx/pumpkin_music_player',g('Snow_Music_Player','Snow_Music_Player_Face'),pcs('Snow_Music_Piece')),
   ('Santa sack','Santa_Sack.fbx/pumpkin_bag',g('Snow_Sack'),pcs('Snow_Sack_Piece')),("Giant's head",'Pumpkin_Giant_Snow.asset/Pumpkin_Boss',g('Snow_Giant_Head','Snow_Giant_Jaw','Snow_Giant_Eyes'),None)]
L=D.collections['8 Labels and cards']
def text(body,x,z,size,amber=False,align='CENTER'):
    n='Label props '+body; t=D.objects.get(n)
    if not t:
        t=D.objects.new(n,D.curves.new(n,'FONT')); L.objects.link(t)
    t.data.body=body; t.data.size=size; t.data.align_x=align; t.data.materials.clear(); t.data.materials.append(D.materials['Label amber' if amber else 'Label white']); t.location=(x,0,z); t.rotation_euler=(np.pi/2,0,0)
text('CHRISTMAS PROPS',25.0,5.0,.42,True,'LEFT'); text('One picture for all of them (Snow_Props.png, 64 px, colours only). The drawn faces are yours.',25.0,4.65,.13,False,'LEFT')
for t,z in(('Old',ZO),('NEW',ZN),('BROKEN',ZB)): text(t,25.0,z,.15,t!='Old','LEFT')
for i,(t,k,n,b) in enumerate(S):
    x=X0+i*DX; text(t,x,4.25,.13); q=0 if 'Giant' not in t else np.pi
    put(t,'Old',x,ZO,[(old(k,t),Y)],turn=q); put(t,'New',x,ZN,n,turn=q)
    if b: put(t,'Broken',x,ZB,b,spread=.45,turn=.35)
if 'Snow_Plain_Growing' in D.meshes: D.meshes['Snow_Plain_Growing'].use_fake_user=True       # (the same ball hanging from its top, for the tree)
# --- the thrown snowball on the weapons' wall
e=D.objects['Throw_Snowball - New']; o=D.objects.get('Throw_Snowball - New mesh')
if o and o.data.name!='Snow_Plain':
    n7=D.collections['7 Not used (2nd and 3rd looks)']; w=D.objects.new('Throw_Snowball - painted (not used)',o.data); n7.objects.link(w); w.location=(0,0,-1); w.hide_viewport=w.hide_render=True; dim=max(o.dimensions)/e.scale[0]
    o.data=D.meshes['Snow_Plain']; o.scale=(dim/max(v for v in o.data.dimensions if v),)*3 if hasattr(o.data,'dimensions') else (dim/(np.ptp(np.array([v.co[:] for v in o.data.vertices]),0).max()),)*3
bpy.context.view_layer.update(); print('props:',len(c.all_objects),'objects; faces',face,'; thrown one',o and (o.data.name,[round(x,2) for x in o.dimensions]))

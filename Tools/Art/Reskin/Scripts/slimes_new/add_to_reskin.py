"""Puts the new slimes (Slimes.blend, made by model.py) on the wall of the user's open 429_Reskin.blend: "Flying_Slime" and
"Giant_Slime", Calm and Attack. The old ones stay beside them. Run inside that Blender (exec), never headless; it takes an undo step
first and never saves. Run it again after a new model.py: only the meshes it made itself are replaced."""
import bpy, os
from mathutils import Vector, Matrix
NEW=globals().get('NEW') or 'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/slimes/Slimes.blend'
assert os.path.basename(bpy.data.filepath)=='429_Reskin.blend' and bpy.context.mode=='OBJECT',(bpy.data.filepath,bpy.context.mode)
bpy.ops.ed.undo_push(message='Before the new slimes')
D=bpy.data; N=['Slime_Body','Slime_Wing_L','Slime_Wing_R','Giant_Slime_Below','Giant_Slime_Upper']
for n in N:
    m=D.meshes.get('New_'+n)
    if m: m.name='_old New_'+n
for n in('New Slimes',):
    m=D.materials.get(n)
    if m: m.name='_old '+n
# (the wall has the old meshes under the same names: what comes in is told apart by the list, not by its name)
with D.libraries.load(NEW) as(src,to): to.objects=[n for n in N if n in src.objects]
got={}
for n,o in zip(N,to.objects): o.data.name='New_'+n; got[n]=(o.data,o.location.copy(),tuple(o['Paint']))
mat=got['Slime_Body'][0].materials[0]; mat.name='New Slimes'
for n in N:
    got[n][0].materials[0]=mat
for i in list(D.images):
    b=os.path.basename(i.filepath.replace('\\','/'))
    if b in('Slimes_Paint.png','Slimes_Glow.png'): i.filepath='//Textures\\'+b; i.name=b[:-4]; i.alpha_mode='CHANNEL_PACKED'; i.reload()
for o in to.objects: D.objects.remove(o)
for m in [m for m in D.meshes if m.name.startswith('_old New_')]: m.user_remap(D.meshes[m.name[5:]]); D.meshes.remove(m)
for m in [m for m in D.materials if m.name=='_old New Slimes']: m.user_remap(mat); D.materials.remove(m)
TIP='0 Calm, 1 Attack, 2 Alert, 3 Hurt, 4 Laugh, 5 Dizzy, 6 Special (flying: straining; giant: its real mouth is open), 7 Blink'
rep=[]
for tag,face in(('Calm',0),('Attack',1)):
    for kind,parts in(('Flying_Slime',N[:3]),('Giant_Slime',N[3:])):
        e=D.objects[f'{kind} - {tag}']; coll=D.collections[kind]
        for n in('Slime_Eye_L','Slime_Eye_R','Slime_Stem'):
            o=D.objects.get(f'{n} - {tag}')
            if o and o.parent==e: D.objects.remove(o)
        for n in parts:
            me,at,paint=got[n]; o=D.objects.get(f'{n} - {tag}'); first=not o.data.name.startswith('New_')
            if first: base=o.matrix_basis.copy()
            o.data=me
            for s in o.material_slots: s.link='DATA'
            if first:       # where the old part's mesh had its own middle in the corners, the new one's hinge is its origin
                o.matrix_basis=base@Matrix.Translation(at)
            o['Face']=face; o.id_properties_ui('Face').update(min=0,max=7,soft_min=0,soft_max=7,description=TIP); o['Paint']=paint; o.id_properties_ui('Paint').update(subtype='COLOR',min=0.,max=1.,description="The slime's paint colour"); rep.append((o.name,[round(x,2) for x in o.matrix_world.translation],[round(x,2) for x in o.dimensions]))
bpy.context.view_layer.update(); print(rep)

"""Pictures of the boxing snowman put together as in the game (gloves: plain balls where his hands are).
  blender -b <Boxer.blend> --python view.py -- <Snow_Faces.png> <out folder>"""
import bpy, sys, os, numpy as np
from mathutils import Vector, Euler
SHEET,D=sys.argv[-2:]; HERE=os.path.dirname(os.path.abspath(__file__)); s=open(os.path.join(HERE,'..','snowman_boss','view.py'),encoding='utf-8').read(); s=s.replace("bpy.data.objects['Boss_Arm_Ball'].hide_render=True; F=bpy.data.objects['Snowman_Face']",'')
O=bpy.data.objects; F=O['Boxer_Face']; exec(s[s.index('S=bpy'):s.index('def shot')])
def put(n,at,k,rz=0,new=False): o=O[n] if not new else O.new(n+'2',O[n].data); new and S.collection.objects.link(o); o.location=at; o.scale=(k,)*3; o.rotation_euler=(0,0,rz); return o
put('Boxer_Bottom',(0,.0048,.2145),1.12); put('Boxer_Middle',(0,.003,.6523),.92,np.radians(-37)); put('Boxer_Head',(0,.003,1.0109),.75); F.location=(0,.003,1.0109); F.scale=(.75,)*3; put('Boxer_Scarf',(0,0,.4762),1); put('Boxer_Hat',(0,0,.8673),1)
for sx in(-1,1): put('Boxer_Shoulder',(sx*.324,.03,.78),.5,0,sx>0); put('Boxer_Shoulder',(sx*.43,-.30,.80),.55,0,True)
m=bpy.data.materials.new('f'); m.use_nodes=True; t=m.node_tree; b=next(n for n in t.nodes if n.type=='BSDF_PRINCIPLED'); i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(SHEET); i.extension='CLIP'; u=t.nodes.new('ShaderNodeUVMap'); mp=t.nodes.new('ShaderNodeMapping'); t.links.new(u.outputs[0],mp.inputs[0]); t.links.new(mp.outputs[0],i.inputs[0]); t.links.new(i.outputs[0],b.inputs['Base Color']); t.links.new(i.outputs[1],b.inputs['Alpha']); F.data.materials[0]=m
def shot(n,at,frm,W,H,c=8,lens=60): mp.inputs['Scale'].default_value=(.25,.25,1); mp.inputs['Location'].default_value=((c%4)/4,(3-c//4)/4,0); cam.data.lens=lens; cam.location=frm; cam.rotation_euler=(Vector(at)-Vector(frm)).to_track_quat('-Z','Y').to_euler(); S.render.resolution_x=W; S.render.resolution_y=H; S.render.filepath=D+'/'+n+'.png'; bpy.ops.render.render(write_still=True)
shot('front',(0,0,.70),(0,-3.9,.95),620,820); shot('q',(0,0,.70),(2.2,-3.2,1.2),620,820,1); shot('back',(0,0,.70),(-1.5,3.5,1.2),620,820); shot('head',(0,0,1.1),(-.3,-1.9,1.15),620,820,9)

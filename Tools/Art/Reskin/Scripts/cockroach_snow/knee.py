import sys
s=open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/roach/view.py').read(); i=s.index('for i,(n,fc'); s=s[:i]+"""
for i,(d,c,dist) in enumerate((((-1,-.35,.35),(-.13,.08,.12),.75),((-1,.3,.15),(-.13,.08,.12),.75),((-.5,-.2,1),(-.13,.08,.12),.75))):
    d=Vector(d).normalized(); cam.location=Vector(c)+d*dist; cam.rotation_euler=d.to_track_quat('Z','Y').to_euler(); cam.data.lens=60; s.render.filepath=D+f'k_{i}.png'; bpy.ops.render.render(write_still=True)
"""
exec(s)

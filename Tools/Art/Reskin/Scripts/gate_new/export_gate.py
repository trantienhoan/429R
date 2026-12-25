"""The new rooftop gate -> Unity: Tools/Art/Reskin/Unity/Gate/New_Gate.fbx (the stone gate, its metal part, its Christmas snow and the metal
part in 9 pieces, New_Gate_Metal_Piece_0..8, each with its middle as pivot) + pieces.txt (where each piece belongs) + the two small pictures.
Meshes from 429_Reskin.blend if they are in it (saved!), else fresh from model.py. Never saves a .blend.
Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 40 New Rooftop Gates.
  blender -b --factory-startup --python export_gate.py          SRC=<file>: take the meshes from another .blend, SRC=model: from model.py"""
import bpy, bmesh, os, shutil
from mathutils import Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.normpath(os.path.join(HERE, '..', '..')); OUT = os.path.join(ART, 'Unity', 'Gate'); SRC = os.environ.get('SRC') or os.path.join(ART, '429_Reskin.blend')
N = ['New_Gate', 'New_Gate_Metal', 'New_Gate_Snow']; os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
got = []
if SRC != 'model':
    with bpy.data.libraries.load(SRC) as (src, to): got = [n for n in N if n in src.meshes]; to.meshes = got if len(got) == len(N) else []
if len(got) < len(N): exec(open(os.path.join(HERE, 'model.py'), encoding='utf-8').read()); build(); print('## from model.py')
else: print('## from', SRC)
def send(me, at=(0, 0, 0)):
    P = [v.co for v in me.vertices]; print('##', me.name, 'tris', sum(len(p.vertices) - 2 for p in me.polygons), 'lo', [round(min(p[k] for p in P), 3) for k in range(3)], 'hi', [round(max(p[k] for p in P), 3) for k in range(3)])
    o = bpy.data.objects.new(me.name, me); bpy.context.scene.collection.objects.link(o); o.select_set(True)
src = bpy.data.meshes['New_Gate_Metal']; lines = []; cutx = (-.55, .53); cutz = (.80, 1.36); k = 0
for zi in range(3):
    for xi in range(3):
        me = src.copy(); me.name = f'New_Gate_Metal_Piece_{k}'; b = bmesh.new(); b.from_mesh(me); uv = b.loops.layers.uv.active; tilt = .10 if (xi + zi) % 2 else -.12
        for a, (cuts, i) in enumerate(((cutx, xi), (cutz, zi))):
            for side, w in ((0, i - 1), (1, i)):
                if 0 <= w < 2:      # clear_inner keeps the far side of the cut, clear_outer the near one
                    no = Vector((1, 0, tilt)) if a == 0 else Vector((tilt, 0, 1)); co = Vector((cuts[w], 0, 0)) if a == 0 else Vector((0, 0, cuts[w]))
                    r = bmesh.ops.bisect_plane(b, geom=b.verts[:] + b.edges[:] + b.faces[:], dist=1e-5, plane_co=co, plane_no=no.normalized(), clear_inner=side == 0, clear_outer=side == 1)
                    rim = [e for e in r['geom_cut'] if isinstance(e, bmesh.types.BMEdge) and e.is_boundary]; f = bmesh.ops.holes_fill(b, edges=rim, sides=0)['faces']
                    for q in f:
                        q.material_index = 0
                        for l in q.loops: l[uv].uv = (.92, .52)      # the break shows light metal
        bmesh.ops.triangulate(b, faces=[q for q in b.faces if len(q.verts) > 4]); b.to_mesh(me); b.free()
        P = [v.co for v in me.vertices]; lo = Vector([min(p[c] for p in P) for c in range(3)]); hi = Vector([max(p[c] for p in P) for c in range(3)]); mid = (lo + hi) / 2
        for v in me.vertices: v.co -= mid
        s = hi - lo; lines.append(' '.join(f'{x:.4f}' for x in (-mid.x, mid.z, -mid.y, s.x, s.z, s.y))); send(me); k += 1      # Unity's axes: x = -x, y = z, z = -y
for n in N: send(bpy.data.meshes[n])
open(os.path.join(OUT, 'pieces.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n')
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'New_Gate.fbx'), use_selection=True, object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', use_mesh_modifiers=True, use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
for f in ('New_Gate_Trim.png', 'New_Gate_Trim_Glow.png'): shutil.copyfile(os.path.join(ART, 'Textures', f), os.path.join(OUT, f))
print('## out', os.listdir(OUT))

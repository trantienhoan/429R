"""The new paint of the other weapons -> Unity: from 429_Reskin.blend (saved!) the picture layout ("Reskin" UV layer) of every weapon
in "9 Originals", as plain text, and its picture -> Tools/Art/Reskin/Unity/Weapons/Paint. The shapes stay the game's own: Unity
copies its own mesh and only lays the picture new. Never saves a .blend.
Then in Unity: Tools > 429 Game > Theme > Christmas Setup > 41 New Weapon Paint.
  blender -b --factory-startup --python export_paint.py          SRC=<file>: read another .blend"""
import bpy, os, shutil
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.normpath(os.path.join(HERE, '..', '..'))
OUT = os.path.join(ART, 'Unity', 'Weapons', 'Paint'); SRC = os.environ.get('SRC') or os.path.join(ART, '429_Reskin.blend')
# (Not the pan, bow and arrow: menu 39 has their new shapes. Not the snowball and the bowling ball: they are in the new snow props.)
KEYS = ['Baseball_Bat', 'Wooden_Sword', 'Wooden_Shield', 'Tool_Hammer', 'Whack_Mallet', 'Range_Hammer', 'Broom', 'Skull_Gun', 'Skull_Bullet',
        'Boong_Bone', 'Boong_Hammer', 'Bus_Boong', 'Elon_Boong', 'Flip_Flops', 'Flip_Flops_2', 'Pillow']
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=SRC, load_ui=False)
for key in KEYS:
    obs = [o for o in bpy.data.collections['Original ' + key].objects if o.type == 'MESH']
    assert obs, key
    lines = []
    for o in obs:
        me = o.data; uv = me.uv_layers.get('Reskin') or me.uv_layers[0]
        lines.append(f'mesh {o.name}')
        lines += ['v %.6f %.6f %.6f' % tuple(v.co) for v in me.vertices]
        for p in me.polygons:
            lines.append('f ' + ' '.join('%d %.5f %.5f' % (me.loops[i].vertex_index, *uv.data[i].uv) for i in p.loop_indices))
        print('##', key, o.name, 'verts', len(me.vertices), 'faces', len(me.polygons), 'layer', uv.name, 'matrix', [round(x, 3) for r in o.matrix_world for x in r][:12])
    open(os.path.join(OUT, key + '.txt'), 'w', newline='\n').write('\n'.join(lines) + '\n')
    shutil.copyfile(os.path.join(ART, 'Textures', 'W_' + key + '.png'), os.path.join(OUT, 'W_' + key + '.png'))

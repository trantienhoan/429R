import bpy, os
bad = []; ims = [i for i in bpy.data.images if i.source == 'FILE']
for i in ims:
    if not i.filepath.startswith('//'): bad.append('not relative: ' + i.filepath)
    if not os.path.exists(bpy.path.abspath(i.filepath)): bad.append('missing: ' + i.filepath)
    if 'Assets' in i.filepath: bad.append('points into the game: ' + i.filepath)
ob = [o for o in bpy.data.objects if o.type == 'MESH' and 'src' in o]; cp = [o for o in bpy.data.objects if o.type == 'MESH' and o.parent and o.parent.type == 'EMPTY']
orig = {o.data: o for o in ob}
for o in cp:
    if o.data not in orig: bad.append('copy without an original: ' + o.name)
    for s in o.material_slots:
        if s.link != 'OBJECT' or not s.material: bad.append('slot: ' + o.name); continue
        nt = s.material.node_tree; act = nt.nodes.active
        if (not act or act.type != 'TEX_IMAGE') and 'Light Arrow' not in s.material.name: bad.append('paint target not chosen: ' + s.material.name)
        for n in nt.nodes:
            if n.type == 'UVMAP' and n.uv_map not in o.data.uv_layers: bad.append(f'uv layer {n.uv_map} not on {o.name}')
print('## images', len(ims), 'originals', len(ob), 'copies', len(cp), 'problems', sorted(set(bad)) or 'none')
print('## first uv layer kept', sorted({o.data.uv_layers[0].name for o in ob}), '| numbered names:', sorted({x.name for x in list(bpy.data.materials) + list(ims) if x.name[-4:-3] == '.' and x.name[-3:].isdigit()})[:9])
print('## collections', [(c.name, len(c.all_objects)) for c in bpy.context.scene.collection.children])
# same shape and same UVs as the game's files
A = 'K:/Repository/429R/Assets/'; import numpy as np; n = 0; diff = []
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read().split('PAL = dict')[0].split('exec(open')[0]); src = open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read(); exec('def load(' + src.split('def load(')[1].split('def loose_parts')[0])
by = {}
for o in ob: by.setdefault(o['fbx'], []).append(o)
have = {o: ([p.material_index for p in o.data.polygons], np.array([v.co for v in o.data.vertices]), np.array([d.uv for d in o.data.uv_layers[0].data])) for o in ob}; names = {o: o['src'] for o in ob}
for f, os_ in by.items():
    new = load_asset(*f.split('#')) if '.asset' in f else load(f)
    for o in os_:
        m = [x for x in new if x['src'].split('.0')[0] == names[o].split('.0')[0] and len(x.data.vertices) == len(o.data.vertices)]
        ok = any(np.abs(np.array([v.co for v in x.data.vertices]) - have[o][1]).max() < 1e-5 and np.abs(np.array([d.uv for d in x.data.uv_layers[0].data]) - have[o][2]).max() < 1e-6 and [p.material_index for p in x.data.polygons] == have[o][0] for x in m); n += 1
        if not ok: diff.append((f, names[o], len(m)))
print('## compared with the game files:', n, 'meshes, different:', diff or 'none')
v = [(sp.shading.type, sp.region_3d.view_perspective if sp.region_3d else None) for s in bpy.data.screens for a in s.areas for sp in a.spaces if sp.type == 'VIEW_3D']; print('## opens as', set(v), 'view transform', bpy.context.scene.view_settings.view_transform, '| scripts/text:', [t.name for t in bpy.data.texts], '| originals hidden', bpy.context.view_layer.layer_collection.children[-1].hide_viewport)

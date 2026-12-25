"""Bakes one group at final size and saves its clean meshes (with their UV layers) to out/parts/<group>.blend.  -- <kind> <names>"""
import sys, os
A_ = sys.argv[sys.argv.index('--') + 1:]; kind, names_ = A_[0], A_[1].split(','); J = 'K:/WORK_2026/08_04/_claude/reskin_2026-12-25/'; os.makedirs(J + 'out/parts', exist_ok=True); FAM_ = {}
if kind == 'bugs':
    os.environ['N'] = '2048'; WHO_ = names_[0]; sys.argv[sys.argv.index('--') + 1] = WHO_; exec(open(J + 'bugs.py').read())
    if WHO_ == 'spider': FAM_['Spider'] = spider(['Spider_Smol_2', 'Spider_Smol'], 'Spider')
    elif WHO_ == 'spider3': FAM_['Spider_V3'] = spider(['Spider_Smol_3'], 'Spider_V3')
    elif WHO_ == 'roach': FAM_['Cockroach'] = roach()[0]
    else: FAM_['Bee'] = bee()[0]
else:
    NO_SHOW2 = 1; exec(open(J + 'slimes.py').read().split("if __name__ == '__main__' and not globals().get('NO_SHOW2')")[0]); bpy.ops.wm.read_factory_settings(use_empty=True)
    for n in names_:
        if kind == 'weapons': key = 'Throw_Snowball' if n == 'Snowball' else n; FAM_[key] = run(n)[0]; n = key
        elif n in PK: FAM_[n] = paint_pumpkin(n, pumpkin(n))
        elif n in SN: FAM_[n] = (paint_ghost if n.startswith('Ghost') else paint_snowbody if SN[n][1] else paint_snow)(n)
        elif n in SL: FAM_[n] = paint_slime(n)
        else: FAM_[n] = paint_butt(n)
        for o in FAM_[n]: o.name = o.data.name = n + '|' + o['src']
keep = set()
for n, obs in FAM_.items():
    for i, o in enumerate(obs):
        o['family'] = n; o['order'] = i; o.name = o.data.name = n + '|' + o['src']; keep.add(o)
        mi = [p.material_index for p in o.data.polygons]; o['mats'] = '|'.join((m.name if m else '') for m in o.data.materials); o.data.materials.clear()
        for k in range(max(1, len(o['mats'].split('|')))): o.data.materials.append(None)
        o.data.polygons.foreach_set('material_index', mi)
        for l in o.data.uv_layers: l.active_render = l.name == ('Reskin' if 'Reskin' in o.data.uv_layers else o.data.uv_layers[0].name)
        o.data.uv_layers.active = o.data.uv_layers['Reskin'] if 'Reskin' in o.data.uv_layers else o.data.uv_layers[0]
bpy.data.libraries.write(f'{J}out/parts/{kind}_{names_[0]}.blend', keep, fake_user=False); print('## saved', kind, list(FAM_), [[l.name for l in obs[0].data.uv_layers] for obs in FAM_.values()])

"""Puts everything into one tidy file: Tools/Art/Reskin/429_Reskin.blend. Refuses to run over an existing file unless FORCE=1."""
import shutil, glob
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
DST = 'K:/Repository/429R/Tools/Art/Reskin/'; BLEND = DST + '429_Reskin.blend'
if os.path.exists(BLEND) and not os.environ.get('FORCE'): raise SystemExit('## the .blend exists already: not touching it')
for d in ('Textures', 'Textures/Old', 'Cards'): os.makedirs(DST + d, exist_ok=True)
NEED = set()
def new(n): NEED.add(n); shutil.copy2(f'{JOB}out/Textures/{n}.png', f'{DST}Textures/{n}.png'); return tex(f'{DST}Textures/{n}.png', n)
def has(n): return os.path.exists(f'{JOB}out/Textures/{n}.png')
def old(p): n = os.path.basename(p); shutil.copy2(A + p, f'{DST}Textures/Old/{n}'); im = tex(f'{DST}Textures/Old/{n}', 'Old ' + n[:-4]); im.alpha_mode = 'CHANNEL_PACKED'; return im
bpy.ops.wm.read_factory_settings(use_empty=True); stage(); sc = bpy.context.scene; root = sc.collection
for l in [o for o in root.objects if o.type == 'LIGHT']: root.objects.unlink(l); (bpy.data.collections.get('0 Lights and cameras') or bpy.data.collections.new('0 Lights and cameras')).objects.link(l)
CL = {'0': bpy.data.collections['0 Lights and cameras']}; root.children.link(CL['0'])
for k, n in (('1', '1 Bugs'), ('2', '2 Pumpkins and snow'), ('3', '3 Ghosts and slimes'), ('4', '4 Bosses'), ('5', '5 Weapons'), ('8', '8 Labels and cards'), ('9', '9 Originals (real size, for the export)')): CL[k] = bpy.data.collections.new(n); root.children.link(CL[k]); CL[k].color_tag = f'COLOR_0{min(8, int(k))}' if k != '9' else 'NONE'
# ---- the clean meshes
FA = {}
for f in sorted(glob.glob(JOB + 'out/parts/*.blend')):
    with bpy.data.libraries.load(f) as (s, d): d.objects = s.objects
    for o in d.objects: FA.setdefault(o['family'], []).append(o)
for v in FA.values(): v.sort(key=lambda o: o['order'])
def sub(parent, n): c = bpy.data.collections.new(n); parent.children.link(c); return c
TXT = {}
def flat(name, col):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); nt.links.new(e.outputs[0], o.inputs[0]); m.diffuse_color = (*col, 1)
    if isinstance(col, tuple): e.inputs[0].default_value = (*col, 1)
    return m, e, nt
TXT['w'] = flat('Label white', (1, 1, 1))[0]; TXT['a'] = flat('Label amber', (1, .45, .03))[0]
def text(s, x, z, size, col='w', align='LEFT'):
    c = bpy.data.curves.new('Label ' + s.split('\n')[0], 'FONT'); c.body = s; c.size = size; c.align_x = align; c.align_y = 'CENTER'; c.space_line = 1.0; c.materials.append(TXT[col]); o = bpy.data.objects.new(c.name, c); o.rotation_euler = (math.pi / 2, 0, 0); o.location = (x, 0, z); o.hide_select = True; CL['8'].objects.link(o)
CM = {}
def card(kind, n, x, z, w=1.2):
    src = f'{JOB}art/{kind}/{n}.jpg'; shutil.copy2(src, f'{DST}Cards/{n}.jpg'); im = tex(f'{DST}Cards/{n}.jpg', 'Card ' + n)
    if n not in CM: m, e, nt = flat('Card ' + n, (.5, .5, .5)); t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.links.new(t.outputs[0], e.inputs[0]); t.location = (-300, 0); CM[n] = m
    a, b = im.size; h = w * b / a; s = min(1, w / h); me = bpy.data.meshes.new('Card ' + n); W_, H_ = w * s / 2, h * s / 2; me.from_pydata([(-W_, 0, -H_), (W_, 0, -H_), (W_, 0, H_), (-W_, 0, H_)], [], [(0, 1, 2, 3)]); u = me.uv_layers.new(name='UVMap'); [setattr(d, 'uv', q) for d, q in zip(u.data, ((0, 0), (1, 0), (1, 1), (0, 1)))]; me.materials.append(CM[n]); o = bpy.data.objects.new('Card ' + n, me); o.location = (x, 0, z); o.hide_select = True; CL['8'].objects.link(o)
def cell(coll, label, look, obs, mats, x, z, yaw=20, tilt=6, size=1.0):
    """One model in one look: copies that share the mesh, held by one Empty you can move or scale."""
    e = bpy.data.objects.new(f'{label} - {look}', None); e.empty_display_type = 'PLAIN_AXES'; e.empty_display_size = .08; coll.objects.link(e)
    P = np.concatenate([np.array([v.co for v in o.data.vertices]) for o in obs]); R = Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Rotation(math.radians(yaw), 4, 'Z'); Q = P @ np.array(R.to_3x3()).T; lo, hi = Q.min(0), Q.max(0); s = size / max(hi[0] - lo[0], hi[2] - lo[2]); c = (lo + hi) / 2 * s
    e.matrix_world = Matrix.Translation(Vector((x, 0, z)) - Vector(c)) @ R @ Matrix.Scale(s, 4)
    for o, m in zip(obs, mats if isinstance(mats[0], (list, tuple)) else [mats] * len(obs)):
        n = place(o, m, (0, 0, 0), name=f'{o["src"]} - {look}' if len(obs) > 1 else f'{label} - {look} mesh', coll=coll); n.parent = e; n.rotation_euler = (0, 0, 0)
    return e
def lay(o): return o.data.uv_layers['Reskin'].name if 'Reskin' in o.data.uv_layers else None
def first(o): return o.data.uv_layers[0].name
ATL = 'M_Textures/BedRoom_Set_1/NEW/Bedroom_Furniture_Set1_Bedroom_Furniture_Set1_AlbedoTransparency.png'; PALX = 'Themes/Christmas/Textures/Xmas_Palette.png'; PALE = 'Themes/Christmas/Textures/Xmas_Palette_Emission.png'; MT = 'M_Textures/'; XB = 'Themes/Christmas/Textures/Bugs/'
def M(n, img, glow=None, st=1.4, layer=None): return bpy.data.materials.get(n) or material(n, img, glow, st, layer=layer)
def tint(m, col):
    if any(n.type == 'MIX' for n in m.node_tree.nodes): return m
    nt = m.node_tree; p = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); t = p.inputs['Base Color'].links[0].from_node; x = nt.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.label = x.name = 'Body colour (B)'; x.location = (-90, 220); x.inputs[0].default_value = 1; a, b = [i for i in x.inputs if i.type == 'RGBA'][:2]; nt.links.new(t.outputs[0], a); b.default_value = (*[((v + .055) / 1.055) ** 2.4 for v in col], 1); nt.links.new([o for o in x.outputs if o.type == 'RGBA'][0], p.inputs['Base Color']); t.location = (-450, 100); return m
STEP = 1.3; TOP = 12.0; LX = 1.9
def heads(x0, title, cols, sub_): text(title, x0, TOP + 1.15, .42, 'a'); text(sub_, x0, TOP + .80, .13); [text(c, x0 + LX + i * STEP + .1, TOP + .45, .15, 'a' if 'NEW' in c else 'w', 'CENTER') for i, c in enumerate(cols)]
def rowlabel(x0, z, t, note=''): text(t, x0, z + .08, .17); note and text(note.replace(' / ', '\n').replace('. ', '.\n'), x0, z - .20, .085)
SIX = ['Old\nEveryday', 'NEW Everyday\nCalm', 'NEW Everyday\nAttack', 'Old\nChristmas', 'NEW Christmas\nCalm', 'NEW Christmas\nAttack', 'GPT card']; ORIG = {}
def cx(x0, i): return x0 + LX + i * STEP + .1
# ---- wall 1: bugs
heads(0, 'BUGS', SIX, 'One picture for each bug family. Paint one copy and every copy with that look changes.')
G_ = {'Spider': ('Spider', 'Spider_Smol/Spider', 'Spider_Enemy_Pumpkin_Color_Xmas'), 'Spider_V3': ('Spider', 'Spider_Smol/Spider', 'Spider_Enemy_Pumpkin_V3_Color_Xmas'), 'Cockroach': ('Cockroach', 'Cockroach_Smol/Cockroach', 'Cockroach_Enemy_Pumpkin_Color_Xmas'), 'Bee': ('Bee', 'Bee_Smol/Bee', 'Bee_Enemy_Pumpkin_Color_Xmas')}
z = TOP - .35; names = []
for fam, (cd, op, xp) in G_.items():
    gl = new(fam + '_Attack_Glow'); og = old(MT + op + '_Enemy_Pumpkin_Glow.png')
    ms = [M(f'{fam} - Old Everyday', old(MT + op + '_Enemy_Pumpkin_Color.png'), og, 1.0)] + [M(f'{fam} - Everyday {m}', new(f'{fam}_Everyday_{m}'), gl if m == 'Attack' else None) for m in ('Calm', 'Attack')] + [M(f'{fam} - Old Christmas', old(XB + xp + '.png'), og, 1.0)] + [M(f'{fam} - Christmas {m}', new(f'{fam}_Christmas_{m}'), gl if m == 'Attack' else None) for m in ('Calm', 'Attack')]
    ORIG[fam] = ms[1]
    for o in sorted(FA[fam], key=lambda o: o['src']):
        nm = o['src']; c = sub(CL['1'], nm); [cell(c, nm, L_, [o], [m], cx(0, i), z, yaw=24, tilt=14, size=1.15) for i, (L_, m) in enumerate(zip(('Old Everyday', 'Everyday Calm', 'Everyday Attack', 'Old Christmas', 'Christmas Calm', 'Christmas Attack'), ms))]
        rowlabel(0, z, nm.replace('_', ' '), f'picture: {fam}_...'); card('Enemies', cd, cx(0, 6), z); z -= STEP
# ---- wall 2: pumpkins and snow, bosses
X2 = 12.5; heads(X2, 'PUMPKINS AND SNOW', SIX, 'At Christmas the game swaps the pumpkin for a snowball. The drawn faces are yours and stay as they are; Attack shows your Fight face.'); z = TOP - .35
def facemat(n, src, attack):
    """The user's own drawn faces, untouched. Attack = the same sheet moved to its Fight face."""
    if n in bpy.data.materials: return bpy.data.materials[n]
    im = tex(FACES, 'Your snow faces'); m = material(n, im, layer='UVMap'); nt = m.node_tree; p = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); t = p.inputs['Base Color'].links[0].from_node; u = next(x for x in nt.nodes if x.type == 'UVMAP'); mp = nt.nodes.new('ShaderNodeMapping'); mp.location = (-420, -120); u.location = (-620, 0); k = int(src.split('_')[-1]); mp.inputs['Location'].default_value = ((-(k % 4) / 4, (k // 4 - 2) / 4, 0) if attack else (0, 0, 0)); nt.links.new(u.outputs[0], mp.inputs[0]); nt.links.new(mp.outputs[0], t.inputs[0])
    c = nt.nodes.new('ShaderNodeMath'); c.operation = 'GREATER_THAN'; c.inputs[1].default_value = .5; c.location = (-120, -80); nt.links.new(t.outputs[1], c.inputs[0]); nt.links.new(c.outputs[0], p.inputs['Alpha']); return m
os.makedirs(DST + 'Textures/Yours', exist_ok=True); shutil.copy2(A + 'Themes/Christmas/Textures/Faces/Snow_Faces.png', DST + 'Textures/Yours/Snow_Faces.png'); FACES = DST + 'Textures/Yours/Snow_Faces.png'
def pair(k, title, note, a, b, cd, yaw=20, tilt=6):
    global z; c = sub(CL[k], title)
    for side, fam in ((0, a), (3, b)):
        if not fam: continue
        th = 'Everyday' if side == 0 else 'Christmas'; ob = FA[fam]; face = [o for o in ob if '_Face_' in o['src']]; plain = fam.startswith('Boss_Rear') or bool(face); oldm = M('Old furniture picture' if side == 0 else 'Old Christmas colours', old(ATL) if side == 0 else old(PALX), None if side == 0 else old(PALE), .6, layer=first(ob[0]))
        if side: oldm = M(f'Old Christmas colours {first(ob[0])}', old(PALX), old(PALE), .6, layer=first(ob[0]))
        ms = [oldm] + ([M(f'{fam} - {th}', new(f'{fam}_{th}'), layer='Reskin')] * 2 if plain else [M(f'{fam} - {th} {m}', new(f'{fam}_{th}_{m}'), new(f'{fam}_{th}_{m}_Glow'), layer='Reskin') for m in ('Calm', 'Attack')]); ORIG[fam] = ms[1]
        for i, (L_, m) in enumerate(zip((f'Old {th}', f'{th} Calm', f'{th} Attack'), ms)):
            if plain and i == 2 and not face: continue
            if face: m = [[m] if o not in face else [facemat(f'{fam} - your face' + (' (Fight)' if i == 2 else ''), o['src'], i == 2)] for o in ob]
            else: m = [m]
            cell(c, title if side == 0 else title + ' (snow)', L_, ob, m, cx(X2, side + i), z, yaw=(20 if fam == 'Boss_Rear_Snow' else yaw) - (53 if 'Bowling' in fam else 0), tilt=tilt, size=1.1)
    rowlabel(X2, z, title, note); cd and card('Enemies', cd, cx(X2, 6), z); z -= STEP
pair('2', 'Pumpkin', 'pumpkin_0 / snowball + your face. Whack heads, bug pumpkin', 'Pumpkin', 'Snowball', 'PumpkinMan')
pair('2', 'Evil', 'pumpkin_evil / snowball + your face. Breakable pumpkins, Runner (plus its hat)', 'Pumpkin_Evil', 'Snowball_Evil', 'Runner')
pair('2', 'Fat', 'pumpkin_fat / snowball: eyes and brows only', 'Pumpkin_Fat', 'Snowball_Fat', 'Fat')
pair('2', 'Bowling', 'pumpkin_bowling_enemy / snowball + your face', 'Pumpkin_Bowling', 'Snowball_Bowling', 'BowlingEnemy')
pair('2', 'Mob', 'Pumpkin_Mob / Snowball_Mob_Head', 'Pumpkin_Mob', 'Snowball_Mob_Head', 'Mob')
text('BOSSES', X2, z + .42, .30, 'a'); z -= .35
pair('4', 'Final boss', 'Pumpkin_Boss_Z / Snowman_Boss_Parts', 'Pumpkin_Boss', 'Snowman_Boss', 'FinalBoss')
pair('4', 'Boss bug rear', 'pumpkin_4 / Snow_Butt. The bug wears wall 1.', 'Boss_Rear_Pumpkin', 'Boss_Rear_Snow', 'SpiderBoss', yaw=200)
# ---- wall 3: ghosts and slimes
X3 = 25.0; heads(X3, 'GHOSTS AND SLIMES', ['Old', 'NEW Calm', 'NEW Attack', 'GPT card'], 'Same look in both themes. The small slime is white in the picture: "Body colour" in its material tints it, like in the game.'); z = TOP - .35
for fam, cd, nt_ in (('Ghost_1', 'Ghost', 'Ghost_Balloon_1'), ('Ghost_2', 'Ghost', 'Ghost_Balloon_2'), ('Ghost_3', 'Ghost', 'Ghost_Balloon_3'), ('Flying_Slime', 'FlyingSlime', 'Flying_Slime (all small slimes)'), ('Giant_Slime', 'GiantSlime', 'Giant_Slime (all big slimes)')):
    ob = FA[fam]; g = fam[0] == 'G' and fam[1] == 'h'; c = sub(CL['3'], fam)
    ms = [M(f'Old furniture picture {first(ob[0])}', old(ATL), layer=first(ob[0]))] if g else [M(f'{fam} - Old', old('M_Textures/Flying_Slime/' + ('Flying_Slime_Paint.png' if fam[0] == 'F' else 'Giant_Slime_Base.png')), old('M_Textures/Flying_Slime/Flying_Slime_Emission.png'), 1.6)]
    if fam[0] == 'F': tint(ms[0], (.89, .15, .18))
    for m in ('Calm', 'Attack'): q = M(f'{fam} - {m}', new(f'{fam}_Both_{m}'), new(f'{fam}_Both_{m}_Glow'), 1.4 if g else 1.6, layer='Reskin' if g else None); ms.append(q if g else tint(q, (.89, .15, .18)) if fam[0] == 'F' else q)
    ORIG[fam] = ms[1]; [cell(c, fam, L_, ob, [m], cx(X3, i), z, size=1.15) for i, (L_, m) in enumerate(zip(('Old', 'Calm', 'Attack'), ms))]; rowlabel(X3, z, fam.replace('_', ' '), nt_); card('Enemies', cd, cx(X3, 3), z); z -= STEP
# ---- wall 4: weapons, three blocks
X4 = 33.5; text('WEAPONS', X4, TOP + 1.15, .42, 'a'); text('One look in both themes. The new picture uses the second UV layer "Reskin"; your own UVs are untouched.', X4, TOP + .80, .13)
WC = [('Baseball_Bat', 'Bat', 50, 15), ('Wooden_Sword', 'Sword', 80, 5), ('Wooden_Shield', 'Shield', 75, 5), ('Tool_Hammer', 'ToolHammer', 50, 15), ('Whack_Mallet', None, 50, 15), ('Range_Hammer', 'RangeHammer', 50, 15), ('Broom', 'Broom', 50, 15),
      ('Frying_Pan', 'Pan', 70, 10), ('Magic_Bow', 'Bow', 80, 5), ('Light_Arrow', 'Arrow', 50, 15), ('Skull_Gun', 'Gun', 100, 15), ('Skull_Bullet', 'Skull', 65, 5), ('Boong_Bone', 'Bone', 50, 15), ('Boong_Hammer', 'Boong', 50, 15),
      ('Bus_Boong', 'Bus', -35, 20), ('Elon_Boong', 'Elon', 50, 15), ('Flip_Flops', 'FlipFlops', 25, 40), ('Flip_Flops_2', 'FlipFlops', 25, 40), ('Pillow', 'Pillow', 20, 15), ('Throw_Snowball', 'Snowball', 20, 10), ('Bowling_Ball', 'Bowling', 50, 15)]
def oldmats(o):
    out = []
    for n in o['mats'].split('|'):
        l = n.lower(); f = first(o)
        if n == 'Light Arrow': out.append(bpy.data.materials.get('Light Arrow - Old') or material('Light Arrow - Old', color=(.55, .85, 1))); continue
        if n == 'Range_Hammer_0': l = 'metal'
        if n == 'Range_Hammer_1': l = 'wood'
        if o['family'] == 'Elon_Boong': k, p, e = 'Elon_Boong - Old', 'Images/Elon_Boong.png', None
        elif o['family'] == 'Throw_Snowball' or 'xmas' in l or 'palette' in l: k, p, e = f'Old Christmas colours {f}', PALX, old(PALE)
        elif 'floor' in l: k, p, e = f'Old wood {f}', MT + 'Combos/Wood_Stylize_Set_2/wood_stylize_furniture_albedo.png', None
        elif 'wood' in l: k, p, e = f'Old wood {f}', MT + 'Combos/Wood_Stylize_Set_2/wood_stylize_furniture_albedo.png', None
        elif 'metal' in l: k, p, e = f'Old metal {f}', METAL, None
        else: k, p, e = f'Old furniture picture {f}', ATL, None
        out.append(M(k, old(p), e, .6, layer=f))
    return out
METAL = next(p[len(A):].replace('\\', '/') for p in glob.glob(A + 'M_Textures/**/medieval_metal_albedo_set2*.png', recursive=True))
print('## slots', {n: [o['mats'] for o in FA[n]] for n, *_ in WC})
for i, (n, cd, az, el) in enumerate(WC):
    bx = X4 + (i // 7) * 5.9; zz = TOP - .35 - (i % 7) * STEP; ob = FA[n]; t = 'W_' + ('Snowball' if n == 'Throw_Snowball' else n); mnew = M(f'{n} - New', new(t), layer=lay(ob[0])); ORIG[n] = mnew; c = sub(CL['5'], n)
    if i % 7 == 0: [text(h, bx + 1.75 + k * STEP, TOP + .45, .15, 'a' if 'NEW' in h else 'w', 'CENTER') for k, h in enumerate(('Old', 'NEW', 'GPT card'))]
    cell(c, n, 'Old', ob, [oldmats(o) for o in ob], bx + 1.75, zz, yaw=-az, tilt=el, size=1.1); cell(c, n, 'New', ob, [mnew], bx + 1.75 + STEP, zz, yaw=-az, tilt=el, size=1.1); rowlabel(bx, zz, n.replace('_', ' ').replace('Throw ', 'Throwing\n')); cd and card('Weapons', cd, bx + 1.75 + 2 * STEP, zz)
# ---- originals at real size
for fam, ob in FA.items():
    c = sub(CL['9'], 'Original ' + fam)
    for o in ob:
        c.objects.link(o); o.name = o['src'] if o['src'] not in bpy.data.objects else fam + ' ' + o['src']; o.data.name = o.name; o.location = (0, 0, 0)
        for s in o.material_slots: s.material = ORIG[fam] if '_Face_' not in o['src'] else bpy.data.materials[f'{fam} - your face']
        del o['order'], o['mats']
lc = bpy.context.view_layer.layer_collection.children[CL['9'].name]; lc.hide_viewport = True; CL['9'].hide_render = True
# ---- cameras, read me, how the file opens
for n, x, w in (('Cam 1 Bugs', 5.0, 11.2), ('Cam 2 Pumpkins and bosses', X2 + 5.0, 11.2), ('Cam 3 Ghosts and slimes', X3 + 3.2, 9.0), ('Cam 4 Weapons', X4 + 8.6, 18.6)):
    c = bpy.data.cameras.new(n); c.type = 'ORTHO'; H = {'1': 13.6, '2': 13.2, '3': 8.8, '4': 11.4}[n[4]]; c.ortho_scale = max(w, H); o = bpy.data.objects.new(n, c); o.location = (x, -20, TOP + 1.6 - H / 2); o.rotation_euler = (math.pi / 2, 0, 0); CL['0'].objects.link(o); o['res'] = [int(1500 * w / max(w, H)), int(1500 * H / max(w, H))]; sc.camera = sc.camera or o
sc.camera = bpy.data.objects['Cam 1 Bugs']; sc.render.resolution_x, sc.render.resolution_y = 1240, 1500
t = bpy.data.texts.new('READ ME FIRST'); t.write(open(JOB + 'readme.txt', encoding='utf-8').read()); t.cursor_set(0)
for s_ in bpy.data.screens:
    for a in s_.areas:
        for sp in a.spaces:
            if sp.type == 'VIEW_3D':
                sp.shading.type = 'MATERIAL'; sp.overlay.show_floor = sp.overlay.show_axis_x = sp.overlay.show_axis_y = sp.overlay.show_relationship_lines = False; r = sp.region_3d
                if r: r.view_perspective = 'ORTHO'; r.view_rotation = (.70711, .70711, 0, 0); r.view_location = (5.0, 0, 7.2); r.view_distance = 17
for im in bpy.data.images: im.use_fake_user = False
bpy.ops.outliner.orphans_purge(do_recursive=True); bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True, relative_remap=True); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_mainfile(compress=True); print('## saved', BLEND, os.path.getsize(BLEND) // 1024, 'KB', len(bpy.data.objects), 'objects', len(bpy.data.meshes), 'meshes', len(bpy.data.materials), 'materials')

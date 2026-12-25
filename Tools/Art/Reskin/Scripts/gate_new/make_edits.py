"""Writes Tools/Art/Reskin/Unity/Gate/Rooftop_Base_Z_edits.txt: every line of Rooftop_Base_Z.prefab that differs between the old pumpkin
gates and the new ones, the old text and the new text, for the menu "40 New Rooftop Gates" (on) and its Off. Run it only while the OLD
gates are in the prefab (menu 40 Off first)."""
import re
REPO = 'K:/Repository/429R/'; T = open(REPO + 'Assets/Prefabs/Bases/Rooftop_Base_Z.prefab', encoding='utf-8').read().replace('\r\n', '\n'); D = {}
assert 'Gate Snow' not in T, 'the new gates are on: Off first'
for d in re.split(r'\n--- ', T)[1:]:
    m = re.match(r'!u!(\d+) &(-?\d+)( stripped)?\n(\w+):', d); D[m.group(2)] = (m.group(4), d)
go = {re.search(r'm_Name: (.*)', d).group(1): i for i, (k, d) in D.items() if k == 'GameObject' and '\n  m_Component' in d}
comp = lambda n: re.findall(r'component: \{fileID: (-?\d+)', D[go[n]][1])
def one(n, kind): r = [c for c in comp(n) if D[c][0] == kind]; assert len(r) == 1, (n, kind, r); return r[0]
vec = lambda i, f: re.search(r'  (' + f + r': \{.*?\})(?:\n|$)', D[i][1]).group(1); num = lambda s: [float(x) for x in re.findall(r'[xyzw]: (-?[\d.e-]+)', s)]
F = lambda v: format(round(v, 5) + 0., 'g'); V = lambda f, x, y, z: f'{f}: {{x: {F(x)}, y: {F(y)}, z: {F(z)}}}'
E = []; new = [7290429100000000000]
def nid(): new[0] += 1; assert str(new[0]) not in T; return str(new[0])
def edit(note, block, after, old, now): assert old != now; E.append((note, block, after, old, now))
HEAD = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
def box(i, g, s, c): return f'--- !u!65 &{i}\nBoxCollider:\n{HEAD}  m_GameObject: {{fileID: {g}}}\n  m_Material: {{fileID: 0}}\n  m_IncludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n  m_ExcludeLayers:\n    serializedVersion: 2\n    m_Bits: 0\n  m_LayerOverridePriority: 0\n  m_IsTrigger: 0\n  m_ProvidesContacts: 0\n  m_Enabled: 1\n  serializedVersion: 3\n  {V("m_Size", *s)}\n  {V("m_Center", *c)}\n'
def block(i, g, e, c): return f'--- !u!208 &{i}\nNavMeshObstacle:\n{HEAD}  m_GameObject: {{fileID: {g}}}\n  m_Enabled: 1\n  serializedVersion: 3\n  m_Shape: 1\n  {V("m_Extents", *e)}\n  m_MoveThreshold: 0.05\n  m_Carve: 1\n  m_CarveOnlyStationary: 1\n  {V("m_Center", *c)}\n  m_TimeToStationary: 0.3\n'
def head(i): return re.search(r'--- !u!\d+ &' + i + r'\n', T).group(0)
def add(note, n, docs, ids):      # new components on part n: named in its list, written before its last one
    last = comp(n)[-1]; edit(note, go[n], '', f'  - component: {{fileID: {last}}}\n', f'  - component: {{fileID: {last}}}\n' + ''.join(f'  - component: {{fileID: {i}}}\n' for i in ids)); edit(note, '-', '', head(last), docs + head(last))
DEPTH = 5.67; SIDES = [(0, 1), (-1, 0), (0, -1), (1, 0)]; TOWER = (1.945, 1.8, .01); SPAWN = ['Spider', 'Flea', 'Roach', 'Tick']
XSLOT = '\n  m_StaticBatchInfo:'
for g, (sx, sz) in enumerate(SIDES):
    P, R, B, DP, SD = (s.format(g) for s in ('Stone_Pumpkin_Gate.00{}', 'Round_Gate.00{}', 'Gate.00{}', 'Round_Gate.00{}_Drop_Pos', 'Stone_Pumpkin_Gate.00{}_Drop_Pos'))
    t = one(P, 'Transform'); px, py, pz = num(vec(t, 'm_LocalPosition')); dx, dz = sx * DEPTH - px, sz * DEPTH - pz
    # the gate's own axes on the rooftop: z = outward (sx, sz), x = to its right (sz, -sx)
    lx, lz = dx * sz - dz * sx, dx * sx + dz * sz; at = lambda z=0.: V('m_LocalPosition', lx, -py, lz + z)
    fsm = one(P, 'MonoBehaviour'); tag = f'gate {g}: '
    edit(tag + 'the stone pumpkin on top hides (it keeps its events)', one(P, 'MeshRenderer'), '', '  m_Enabled: 1\n', '  m_Enabled: 0\n'); edit(tag + 'and is no longer solid', one(P, 'BoxCollider'), '', '  m_Enabled: 1\n', '  m_Enabled: 0\n')
    i = nid(); add(tag + 'enemies walk round the left tower', P, block(i, go[P], (.78, 1.8, .82), (lx - TOWER[0], -py + TOWER[1], lz + TOWER[2])), [i])
    edit(tag + 'Activate Parts: the metal part goes (it was: the pumpkin breaks)', fsm, '- name: Activate Parts\n', f'value: {{fileID: {go[SD]}}}', f'value: {{fileID: {go[B]}}}')
    edit(tag + 'Activate Parts: the metal part goes off', fsm, '- name: Activate Parts\n|fsmBoolParams:\n', 'value: 1\n', 'value: 0\n')
    edit(tag + 'Destroy Self: the stone gate stays', fsm, '- name: Destroy Self\n', 'actionEnabled: 01\n', 'actionEnabled: 00\n')
    # the stone gate
    t, r = one(R, 'Transform'), one(R, 'MeshRenderer'); sn, st, sf, sr, sm = (nid() for _ in range(5))
    edit(tag + 'the stone gate stands in the wall, round the little pillars', t, '', vec(t, 'm_LocalPosition'), at()); edit(tag + 'its snow at Christmas', t, '', '  m_Children: []\n', f'  m_Children:\n  - {{fileID: {st}}}\n')
    m = one(R, 'MeshFilter'); edit(tag + 'its shape', m, '', vec(m, 'm_Mesh'), 'm_Mesh: {mesh:New_Gate}'); edit(tag + 'its shield and lanterns', r, '', XSLOT, '\n  - {mat:trim}' + XSLOT)
    edit(tag + 'three boxes instead of one filled arch', one(R, 'MeshCollider'), '', '  m_Enabled: 1\n', '  m_Enabled: 0\n')
    o = one(R, 'NavMeshObstacle'); edit(tag + 'enemies walk round the right tower', o, '', vec(o, 'm_Extents'), V('m_Extents', .78, 1.8, .82)); edit(tag + 'enemies walk round the right tower', o, '', vec(o, 'm_Center'), V('m_Center', *TOWER))
    ids = [nid() for _ in range(3)]
    add(tag + 'the towers and the top are solid, the way through is free', R, ''.join(box(i, go[R], s, c) for i, s, c in zip(ids, ((1.5, 3.65, 1.62), (1.5, 3.65, 1.62), (2.5, 1.05, .86)), (TOWER, (-TOWER[0], TOWER[1], TOWER[2]), (0, 2.9, -.07)))), ids)
    snow = f'--- !u!1 &{sn}\nGameObject:\n{HEAD}  serializedVersion: 6\n  m_Component:\n' + ''.join(f'  - component: {{fileID: {q}}}\n' for q in (st, sf, sr, sm)) + f'  m_Layer: 0\n  m_Name: Gate Snow\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: {{xmas}}\n'
    snow += f'--- !u!4 &{st}\nTransform:\n{HEAD}  m_GameObject: {{fileID: {sn}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: 0, y: 0, z: 0}}\n  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {{fileID: {t}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'
    snow += f'--- !u!33 &{sf}\nMeshFilter:\n{HEAD}  m_GameObject: {{fileID: {sn}}}\n  m_Mesh: {{mesh:New_Gate_Snow}}\n'
    rr = '--- !u!23 &' + sr + D[r][1][D[r][1].index('\n'):] + '\n'; rr = rr.replace(f'm_GameObject: {{fileID: {go[R]}}}', f'm_GameObject: {{fileID: {sn}}}').replace('m_CastShadows: 1', 'm_CastShadows: 0'); rr = re.sub(r'  m_Materials:\n(  - .*\n)+', '  m_Materials:\n  - {mat:snow}\n', rr); snow += rr
    snow += f'--- !u!114 &{sm}\nMonoBehaviour:\n{HEAD}  m_GameObject: {{fileID: {sn}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: 65118a7004de37b4db5b038034a0ebe3, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: Assembly-CSharp::Game.Themes.ThemeDecor\n'
    edit(tag + 'its snow at Christmas', '-', '', head(go[R]), snow + head(go[R]))
    # the metal part
    t, m, b = one(B, 'Transform'), one(B, 'MeshFilter'), one(B, 'BoxCollider')
    edit(tag + 'the metal part stands in the arch', t, '', vec(t, 'm_LocalPosition'), at(-.07)); edit(tag + 'its shape', m, '', vec(m, 'm_Mesh'), 'm_Mesh: {mesh:New_Gate_Metal}'); edit(tag + 'its gold studs', one(B, 'MeshRenderer'), '', XSLOT, '\n  - {mat:trim}' + XSLOT)
    edit(tag + 'its box', b, '', vec(b, 'm_Size'), V('m_Size', 2.42, 2.34, .22)); edit(tag + 'its box', b, '', vec(b, 'm_Center'), V('m_Center', 0, 1.17, 0))
    i = nid(); add(tag + 'closed to enemies as long as the metal part is there', B, block(i, go[B], (1.2, 1.2, .35), (0, 1.2, 0)), [i])
    if g == 0:
        q = one(B, 'Rigidbody'); edit(tag + 'fixed like the other three (it was baked into the enemies\' floor)', q, '', 'm_IsKinematic: 1\n', 'm_IsKinematic: 0\n'); edit(tag + 'fixed like the other three', q, '', 'm_Constraints: 0\n', 'm_Constraints: 126\n')
        edit(tag + 'its box is enough', one(B, 'MeshCollider'), '', '  m_Enabled: 1\n', '  m_Enabled: 0\n')
    # what flies when it breaks
    t = one(DP, 'Transform'); edit(tag + 'the pieces come where the metal part was', t, '', vec(t, 'm_LocalPosition'), at(-.07))
    edit(tag + 'the metal part\'s pieces instead of the arch\'s', one(DP, 'MonoBehaviour'), '', 'value: {fileID: 1083852263300936868, guid: 5dbd439948324a641a85b275e9c7cc77,\n            type: 3}', 'value: {drop}')
    # the two purple torches that burn once it is open: on top of the towers (they stood on the pillars)
    par = one(SPAWN[g] + '_Gate_Spawn', 'Transform')
    for i, (k, d) in D.items():
        if k != 'PrefabInstance' or f'm_TransformParent: {{fileID: {par}}}' not in d or 'value: Torch ' not in d: continue
        p = {a: re.search(r'propertyPath: m_LocalPosition\.' + a + r'\n      value: (.*)\n', d).group(1) for a in 'xyz'}; side = 1 if float(p['x']) * sz - float(p['z']) * sx > 0 else -1
        w = dict(x=sx * DEPTH + side * TOWER[0] * sz, y=3.86, z=sz * DEPTH - side * TOWER[0] * sx)
        for a in 'xyz': edit(tag + 'its torch on the tower', i, f'propertyPath: m_LocalPosition.{a}\n', f'      value: {p[a]}\n', f'      value: {F(w[a])}\n')
out = '# Rooftop_Base_Z.prefab: the new rooftop gates (menu 40), old text and new text. Made by Scripts/gate_new/make_edits.py; do not edit by hand.\n'
for note, b, a, old, now in E:
    for s in (old, now): assert '\n====\n' not in s and '\n>>>>\n' not in s
    if now.endswith(old) and now.startswith('--- '): b, now = '+', now[:-len(old)]      # new parts: Off takes them out by their id
    out += f'## {note}\n@{b}|' + a.replace('\n', '\\n') + f'\n<<<<\n{old}\n====\n{now}\n>>>>\n'
open(REPO + 'Tools/Art/Reskin/Unity/Gate/Rooftop_Base_Z_edits.txt', 'w', encoding='utf-8', newline='\n').write(out); print(len(E), 'edits', len(out))
for e in E:
    if 'Position' in e[4] or 'torch' in e[0]: print(e[0][:60], '|', e[3].strip()[:70], '->', e[4].strip()[:80])

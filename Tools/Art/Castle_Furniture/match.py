"""uv run --python 3.12 --no-project --with numpy python match.py <work folder>
Lays the new paint layout on Unity's own meshes: every triangle of unity.json (dump.cs) is looked up among the painted
polygons (w_<group>/layout.pickle) by the place of its three corners. Writes meshes.json for CastleFurnitureMenu.cs.
Nothing is guessed: a triangle without its polygon stops the run."""
import sys, os, json, pickle, collections, numpy as np
W = sys.argv[1].rstrip('/') + '/'; HERE = os.path.dirname(os.path.abspath(__file__)) + '/'
U = json.load(open(W + 'unity.json')); P = json.load(open(W + 'prefabs.json')); GROUPS = 'Blocks Bedroom Storage Livingroom Shelves Steel Chest Books Wardrobe'.split()
SLOTS = ('Wood_Box.fbx',)                                            # at Christmas it is a present with two materials: two here too
STAY = ('Clock_Tower_Drop.003', 'Magical_Seed')                     # the pumpkin on the pendulum and a stray seed: as they are
UNSEEN = {('Clock_Tower_Drop.004', 1), ('Livingroom_Table_2_small', 1)}   # sides their prefabs have no material for: never drawn, so left out
NAME = {'main': '%s', 'cloth': '%s_Cloth'}
painted = collections.defaultdict(list); group = {}
for g in GROUPS:
    for o in pickle.load(open(W + 'w_%s/layout.pickle' % g, 'rb')): painted[o['file']].append(o); group[o['file']] = g
def unity(p): p = np.asarray(p); return np.stack([-p[:, 0], p[:, 2], -p[:, 1]], -1)     # Blender's axes to Unity's  (a mirror: the corners of a side run the other way round)
more = collections.Counter(); pieces = []; bad = 0; stats = collections.Counter()
for m in U['meshes']:
    f = m['fbx']; V = np.array(m['v']).reshape(-1, 3); UV = np.array(m['uv']).reshape(-1, 2); Nn = np.array(m['n']).reshape(-1, 3)
    if f.endswith('/Jenga_Block.fbx'): pieces.append(dict(group='Blocks', old=m['id'], name=m['name'], corners=len(V), **{'from': []}, uv=[], parts=[dict(mat='Block_Brass', tris=[])])); continue
    if m['name'] in STAY: continue
    if f not in painted: print('not painted', f, m['name']); continue
    T = [(s, np.array(x['i']).reshape(-1, 3)) for s, x in enumerate(m['subs']) if x['i']]; best = None
    ways = [(o, 0, False) for o in painted[f]] + [(o, q, True) for o in painted[f] for q in range(4)]
    for o, turn, move in ways:                                       # which painted object is it? the one that holds all its triangles (a model of one part sits on Unity's own origin: turned and moved there)
        if move and best is not None and best[0] == 0 and not best[4]: break
        polys = o['polys']; A = [unity(p['at']) for p in polys]; c, s = [(1, 0), (0, 1), (-1, 0), (0, -1)][turn]; A = [np.stack([a[:, 0] * c + a[:, 2] * s, a[:, 1], a[:, 2] * c - a[:, 0] * s], -1) for a in A]
        lo, hi = np.concatenate(A).min(0), np.concatenate(A).max(0)
        if move: A = [a + (V.min(0) + V.max(0) - lo - hi) / 2 for a in A]; lo, hi = np.concatenate(A).min(0), np.concatenate(A).max(0)
        if np.abs(lo - V.min(0)).max() > .01 or np.abs(hi - V.max(0)).max() > .01: continue
        cen = np.array([a.mean(0) for a in A]); nor = []
        for a in A: k = np.zeros(3); [k.__iadd__(np.cross(a[i] - a[0], a[i + 1] - a[0])) for i in range(1, len(a) - 1)]; nor.append(k / max(1e-12, np.linalg.norm(k)))
        nor = np.array(nor); hits = []; miss = 0; worst = 0; off = 0
        flat = np.concatenate(A); own = np.concatenate([[i] * len(a) for i, a in enumerate(A)]); at = np.concatenate([np.arange(len(a)) for a in A])
        for s, tris in T:
            for t in tris:
                c = V[t]; near = [np.nonzero(np.abs(flat - q).max(1) < .0015)[0] for q in c]; sets = [set(own[n]) for n in near]; both = sets[0] & sets[1] & sets[2]
                if not both: miss += 1; continue
                w = np.cross(c[1] - c[0], c[2] - c[0]); w = w / max(1e-12, np.linalg.norm(w)); cand = []
                for i in both:
                    ls = [[at[j] for j in n if own[j] == i] for n in near]
                    # the corner whose old paint place is the same, when a place comes twice
                    pick = [min(l, key=lambda k: np.abs(polys[i]['old'][k] - UV[v]).max()) for l, v in zip(ls, t)]; e = max(np.abs(polys[i]['old'][k] - UV[v]).max() for k, v in zip(pick, t))
                    cand.append((round(1 - abs(float(nor[i] @ w)), 1), 0 if len(set(pick)) == 3 else 1, 0 if nor[i] @ w < 0 else 1, round(e, 3), i, pick))
                cand.sort(key=lambda x: x[:4]); more[(m['name'], len(cand), cand[0][:3])] += cand[0][3] > .02; hits.append((s, t, cand[0][4], cand[0][5])); worst = max(worst, cand[0][3]); off += cand[0][3] > .02
        if best is None or (miss, off) < (best[0], best[5]): best = (miss, o, hits, worst, move, off)
        if miss == 0 and off == 0: break
    if best is None or best[0]: print('NO MATCH', f, m['name'], m['node'], None if best is None else (best[0], sum(len(t) for _, t in T)), 'size', V.min(0).round(3), V.max(0).round(3)); bad += 1; continue
    miss, o, hits, worst, moved, off = best; new = {}; src = []; uv = []; parts = collections.OrderedDict(); g = group[f]; keepslot = f.endswith(SLOTS)
    for s, t, i, pick in hits:
        if (m['name'], s) in UNSEEN: continue
        p = o['polys'][i]; k = 'old:%d' % s if p['where'] == 'keep' else NAME[p['where']] % (g if g != 'Blocks' else 'Block_Wood'); k = (s, k) if keepslot else (0 if p['where'] == 'main' else 1 if p['where'] == 'cloth' else 2 + s, k); tri = []
        for v, c in zip(t, pick):
            q = np.round(p['new'][c], 5); key = (int(v), float(q[0]), float(q[1]))
            if key not in new: new[key] = len(src); src.append(int(v)); uv += [key[1], key[2]]
            tri.append(new[key])
        parts.setdefault(k, []).extend(tri)
    name = 'Castle_' + m['name'].replace('.', '_'); stats[g] += 1; stats['corners before'] += len(V); stats['corners now'] += len(src); stats['slots before'] += len(T); stats['slots now'] += len(parts); stats['triangles'] += len(hits)
    if worst > .02: print('   paint place differs', f.split('/')[-1], m['name'], round(worst, 3), off, 'of', len(hits))
    if m['shapes']: print('   BLEND SHAPES', m['name'])
    pieces.append(dict(group=g, old=m['id'], name=name, corners=len(V), **{'from': src}, uv=uv, parts=[dict(mat=k[1], tris=parts[k]) for k in sorted(parts)]))
names = collections.Counter((p['group'], p['name']) for p in pieces if p['from']); print('same name twice', [k for k, v in names.items() if v > 1])
seen = collections.Counter()
for p in pieces:
    k = (p['group'], p['name'])
    if p['from'] and names[k] > 1: seen[k] += 1; p['name'] += '_%d' % seen[k]
print(dict(stats)); print('other paint place:', {k: v for k, v in more.items() if v}); print('BAD', bad)
if bad: sys.exit(1)
C = json.load(open(HERE + 'prefabs.json')); json.dump(dict(prefabs=C['prefabs'], nested=C['nested'], oldMaterials=C['oldMaterials'], dark=C['dark'], darkMaterials=C['darkMaterials'], darkDrops=C['darkDrops'], pieces=pieces), open(HERE + 'meshes.json', 'w', newline='\n'), separators=(',', ':')); print('written', os.path.getsize(HERE + 'meshes.json') // 1000, 'kB')

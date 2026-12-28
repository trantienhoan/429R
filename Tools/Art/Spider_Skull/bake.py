"""Which texel lies where on a bug's back. Only reads the .blend; writes <work folder>/lay.npz.
blender -b Assets/Blender/<file>.blend --python bake.py -- <work folder> <object> <bone,bone...> [other objects that share the picture...]
  spider:    Spider_Enemy_NEW.blend     Spider_Smol    Butt,Butt1        Spider_Smol_2 Spider_Smol_3
  cockroach: Cockroach_Enemy_NEW.blend  Cockroach_Smol wing_lid.L        Cockroach_Smol_2 Cockroach_Smol_3
  bee:       Bee_Enemy_NEW.blend        bee_smol       Butt,Butt1,Butt2  bee_smol_2 bee_smol_3"""
import bpy, os, sys, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); exec(open(os.path.join(HERE, '..', '..', '..', '.claude', 'skills', 'blender-429r', 'scripts', 'uvpaint.py'), encoding='utf-8').read())
out, name, bones, *rest = sys.argv[sys.argv.index('--') + 1:]; bones = set(bones.split(','))
def part(ob, bm, f):
    l = bm.verts.layers.deform.active; return all(len(v[l].items()) and ob.vertex_groups[max(v[l].items(), key=lambda k: k[1])[0]].name in bones for v in f.verts)
o = bpy.data.objects[name]; lay = bake_layout([o], 2048, 2048, part); mask, pos, nrm = lay.mask.copy(), lay.pos.copy(), lay.nrm.copy(); others = [bpy.data.objects[n] for n in rest]
taken = bake_layout([o], 2048, 2048, lambda ob, bm, f: not part(ob, bm, f)).mask                # the texels of every other part, on every shape: they stay as they are
for q in others: taken |= bake_layout([q], 2048, 2048, lambda ob, bm, f: not part(ob, bm, f)).mask
more = lambda p: np.stack([p[:, 0] * 0 + 1, *p.T, p[:, 0] ** 2, p[:, 1] ** 2, p[:, 2] ** 2, p[:, 0] * p[:, 1], p[:, 0] * p[:, 2], p[:, 1] * p[:, 2]], 1)
for q in others:                                                                                 # the other shapes' backs are cut a little differently: their extra texels, put where they lie on the first shape's back
    l2 = bake_layout([q], 2048, 2048, part); extra = l2.mask & ~mask & ~taken; both = l2.mask & lay.mask & (lay.nrm[..., 2] > -.3); a, b = l2.pos[both].astype(float), lay.pos[both].astype(float); fit = np.linalg.lstsq(more(a[::7]), b[::7], rcond=None)[0]
    off = np.linalg.norm(more(a) @ fit - b, axis=1); print('BAKED', q.name, 'extra texels', extra.sum(), 'fit off by (mm) 50/95%', (np.percentile(off, [50, 95]) * 1000).round(1));     left = np.zeros(pos.shape, np.float32); left[both] = b - more(a) @ fit; known = both.copy()                                 # what the fit misses is carried over from the nearest shared texels, so the mark meets at the edges
    for _ in range(160):
        c = np.zeros(known.shape, np.float32); t = np.zeros_like(left)
        for r in ((1, 0), (-1, 0), (0, 1), (0, -1)): k = np.roll(known, r, (0, 1)); c += k; t += np.where(k[..., None], np.roll(left, r, (0, 1)), 0)
        g = (c > 0) & ~known & extra
        if not g.any(): break
        left[g] = t[g] / c[g, None]; known |= g
    pos[extra] = more(l2.pos[extra].astype(float)) @ fit + left[extra]; nrm[extra] = l2.nrm[extra]; mask |= extra
every = taken | mask
np.savez(os.path.join(out, 'lay.npz'), mask=mask, first=lay.mask, pos=pos, nrm=nrm.astype(np.float16), any=every, face=lay.face, stacked=lay.stacked); print('BAKED', name, lay.mask.sum(), 'with the other shapes', mask.sum())

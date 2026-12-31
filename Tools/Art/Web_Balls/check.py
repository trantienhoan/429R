"""Web balls, the check: reads the FBX files as Unity does and holds them against the old balls.

    blender --background --factory-startup --python Tools/Art/Web_Balls/check.py -- <folder with the new FBX files>

Unity takes a mesh's points straight from the file: times the file's unit (cm), X turned round (Bake Axis Conversion off, Use File
Scale on, Scale Factor 1, as in the old balls' .meta). The old web shot is measured without its loose threads."""
import sys, os
import numpy as np, addon_utils
addon_utils.enable('io_scene_fbx')
from io_scene_fbx import parse_fbx
HERE = os.path.dirname(os.path.abspath(__file__)); MODELS = os.path.join(HERE, '..', '..', '..', 'Assets', 'Models', 'Bedroom_Stuffs')


def read(path):
    root, _ = parse_fbx.parse(path); sub = lambda e, n: [c for c in e.elems if c.id == n]
    props = {p.props[0]: p.props[4:] for p in sub(sub(root, b'GlobalSettings')[0], b'Properties70')[0].elems}; unit = props[b'UnitScaleFactor'][0] * .01
    objs = sub(root, b'Objects')[0].elems; g = [e for e in objs if e.id == b'Geometry']; assert len(g) == 1, 'one mesh a file'
    v = np.array(sub(g[0], b'Vertices')[0].props[0]).reshape(-1, 3) * unit * (-1, 1, 1); faces, f = [], []
    for i in sub(g[0], b'PolygonVertexIndex')[0].props[0]:
        f.append(i if i >= 0 else ~i)
        if i < 0: faces.append(f[::-1]); f = []
    uv = sub(g[0], b'LayerElementUV'); node = [e.props[1].split(b'\0')[0].decode() for e in objs if e.id == b'Model']
    mats = sub(sub(g[0], b'LayerElementMaterial')[0], b'Materials')[0].props[0]
    return v, faces, len(uv), node, len(set(mats)), {k.decode(): props[k][0] for k in (b'UpAxis', b'FrontAxis', b'UnitScaleFactor')}


def parts(v, faces):
    root = list(range(len(v)))
    def top(i):
        while root[i] != i: root[i] = root[root[i]]; i = root[i]
        return i
    for f in faces:
        for a in f[1:]: root[top(a)] = top(f[0])
    out = {}
    for i in range(len(v)): out.setdefault(top(i), []).append(i)
    return sorted(out.values(), key=len, reverse=True)


def box(v): return v.min(0), v.max(0), v.max(0) - v.min(0), (v.max(0) + v.min(0)) / 2


def say(name, v): lo, hi, size, mid = box(v); print('   %-22s x %.4f y %.4f z %.4f   centre %+.4f %+.4f %+.4f' % ((name,) + tuple(size) + tuple(mid)))


def main():
    folder = sys.argv[sys.argv.index('--') + 1]; old = {}
    for n in ('New_Web_Ball', 'Web_Ball'):
        v, f, uv, node, mats, axes = read(os.path.join(MODELS, n + '.fbx')); print('OLD', n, sum(len(x) - 2 for x in f), 'triangles', node, axes); say('all of it', v)
        p = [q for q in parts(v, f) if len(q) >= 25]; ball = v[sum(p, [])]; say('main ball', ball); old[n] = box(ball)
    for n, was in (('Web_Shot', 'New_Web_Ball'), ('Web_Cocoon', 'Web_Ball'), ('Web_Cocoon_Eyes', 'Web_Ball')):
        v, f, uv, node, mats, axes = read(os.path.join(folder, n + '.fbx')); p = parts(v, f); edges = {}
        for x in f:
            for a, b in zip(x, x[1:] + x[:1]): k = (min(a, b), max(a, b)); edges[k] = edges.get(k, 0) + 1
        print('NEW', n, sum(len(x) - 2 for x in f), 'triangles', node, axes, '| UV sets', uv, '| materials', mats, '| pieces', [len(q) for q in p], '| edges without two faces', sum(1 for c in edges.values() if c != 2)); say('all of it', v); say('main ball', v[p[0]])
        a, b = box(v[p[0]]), old[was]; print('   against %s: size %s %%, centre off by %s mm' % (was, np.round((a[2] / b[2] - 1) * 100, 1), np.round((a[3] - b[3]) * 1000, 2)))
        # the volume is positive when every face looks out
        print('   volume', round(sum(np.dot(v[x[0]], np.cross(v[x[1]], v[x[2]])) for x in f) / 6 * 1e6), 'cm3, farthest point %.4f from the pivot, %.1f %% of the diameter past a round ball that size' % (np.linalg.norm(v, axis=1).max(), (np.linalg.norm(v, axis=1).max() / a[2].mean() - .5) * 100))


main()

"""Castle furniture: the user's own models, face for face, in a new painted finish (plan/art/Furniture/README.md).
Every flat side of every board gets its own small piece of one shared painting (equal sides share a piece), painted from
its place in the piece of furniture: base colour by the board's job, long soft grain, plank joints, a light on the outer
edges, soft shade in the corners. Geometry, pivots, names and normals are not touched. Runs inside Blender: see build.py."""
import bpy, math, os, zlib, struct
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R = 'C:/Github_Repository/429R/'
def hx(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float) / 255
HONEY, CARAMEL, CHESTNUT, COCOA = hx('#E9A353'), hx('#B96328'), hx('#A55830'), hx('#60351F')
SLATE, STEEL, BRASS = hx('#29384F'), hx('#526786'), hx('#F4BF52')
BERRY, PETROL, NAVY, IVORY, ORANGE = hx('#A52A40'), hx('#14595C'), hx('#223968'), hx('#FFF1C9'), hx('#F47D24')

# ---------------------------------------------------------------- small maths
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def mix(a, b, t): t = np.asarray(t, float); return a + (b - a) * (t[..., None] if t.ndim else t)
def _h(i, j, s): n = (i * 374761393 + j * 668265263 + s * 1274126177) & 0xffffffff; n = ((n ^ (n >> 13)) * 1103515245) & 0xffffffff; return ((n ^ (n >> 16)) & 0xffff) / 65535.
def noise(x, y, s=0):
    i, j = np.floor(x).astype(np.int64), np.floor(y).astype(np.int64); f, g = x - i, y - j; f = f * f * (3 - 2 * f); g = g * g * (3 - 2 * g)
    return (_h(i, j, s) * (1 - f) + _h(i + 1, j, s) * f) * (1 - g) + (_h(i, j + 1, s) * (1 - f) + _h(i + 1, j + 1, s) * f) * g - .5
def unit(v): return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)

# ---------------------------------------------------------------- geometry
class Piece:                      # one mesh object
    def __init__(s, o, shift, label=None):
        s.o = o; m = o.data; mw = np.array(o.matrix_world); v = np.empty(len(m.vertices) * 3); m.vertices.foreach_get('co', v)
        s.v = v.reshape(-1, 3) @ mw[:3, :3].T + mw[:3, 3] + shift
        s.polys = [list(p.vertices) for p in m.polygons]; s.loops = [list(p.loop_indices) for p in m.polygons]
        s.mat = [(m.materials[p.material_index].name.split('.')[0].replace('G_', '') if m.materials and m.materials[p.material_index] else '') for p in m.polygons]
        s.n = np.array([s.newell(s.v[p]) for p in s.polys]); s.c = np.array([s.v[p].mean(0) for p in s.polys])
        key = {}; s.rep = [key.setdefault(tuple(np.round(x, 4)), len(key)) for x in s.v]
        s.edges = {}
        for i, p in enumerate(s.polys):
            for a, b in zip(p, p[1:] + p[:1]):
                a, b = s.rep[a], s.rep[b]
                if a != b: s.edges.setdefault((min(a, b), max(a, b)), []).append(i)
        s.pt = {r: x for r, x in zip(s.rep, s.v)}
        s.tag = [label(s, i) if label else '' for i in range(len(s.polys))]
        s.parts = s.components()
    @staticmethod
    def newell(q):
        n = np.zeros(3)
        for a, b in zip(q, np.roll(q, -1, 0)): n += np.cross(a, b)
        return n / max(np.linalg.norm(n), 1e-12)
    def components(s):
        p = list(range(len(s.polys)))
        def f(a):
            while p[a] != a: p[a] = p[p[a]]; a = p[a]
            return a
        first = {}
        for i, q in enumerate(s.polys):
            for v in q:
                r = (s.rep[v], s.mat[i], s.tag[i]); first.setdefault(r, i); p[f(i)] = f(first[r])
        g = {}
        for i in range(len(p)): g.setdefault(f(i), []).append(i)
        return [Part(s, q) for q in g.values()]

class Part:                       # one board, leg, cushion ...
    def __init__(s, piece, polys):
        s.piece, s.polys = piece, polys; s.tag = piece.tag[polys[0]]; vs = np.unique([v for i in polys for v in piece.polys[i]]); P = piece.v[vs]
        s.mat = piece.mat[polys[0]]
        area = np.array([piece_area(piece.v[piece.polys[i]]) for i in polys]); N = piece.n[polys]
        square = area[np.abs(N).max(1) > .995].sum() / max(area.sum(), 1e-9)
        if square > .5: F = np.eye(3)
        else:                                                       # a slanted one: its own axes
            a = N[np.argmax(area)]; q = piece.polys[polys[int(np.argmax(area))]]; e = [piece.v[y] - piece.v[x] for x, y in zip(q, q[1:] + q[:1])]
            b = max(e, key=np.linalg.norm); b = unit(b - a * (a @ b)); F = np.array([b, np.cross(a, b), a])
        s.F = F; L = P @ F.T; s.lo, s.hi = L.min(0), L.max(0); s.dim = s.hi - s.lo; s.order = np.argsort(-s.dim)
        s.box = P.min(0), P.max(0); s.role = None; s.opt = {}

def piece_area(q): return np.linalg.norm(sum(np.cross(a - q[0], b - q[0]) for a, b in zip(q[1:], q[2:]))) / 2

# ---------------------------------------------------------------- what each board is
def guess(part, top, H):
    """The board's job from its shape. (z up; the furniture stands on 0)"""
    lo, hi = part.box; d = hi - lo; m = part.mat
    if 'Metal' in m: return 'metal'
    if hi[2] - H[0] < .16 and lo[2] - H[0] < .02: return 'foot'
    if d[2] < .4 * min(d[0], d[1]): return 'slab'
    if d[2] > 2.5 * max(d[0], d[1]): return 'post'
    return 'panel'

# ---------------------------------------------------------------- charts
class Chart: pass
def charts_of(part, model):
    s = part.piece; F = part.F; ax = np.concatenate([F, -F]); dirs = {i: int(np.argmax(ax @ s.n[i] + np.array([0, 1e-4, 2e-4, 0, 1e-4, 2e-4]))) for i in part.polys}
    near = {i: [] for i in part.polys}
    for e, q in s.edges.items():
        for a in q:
            for b in q:
                if a != b and a in near and b in near and dirs[a] == dirs[b]: near[a].append(b)
    done = set(); out = []
    for i in part.polys:
        if i in done: continue
        g = [i]; done.add(i)
        for a in g:
            for b in near[a]:
                if b not in done: done.add(b); g.append(b)
        c = Chart(); c.part, c.piece, c.polys, c.model = part, s, g, model; c.N = ax[dirs[i]]
        k = dirs[i] % 3; others = [j for j in part.order if j != k]          # u = the long way
        c.U = F[others[0]]; c.V = np.cross(c.N, c.U); c.end = part.order[0] == k and part.dim[k] > 1.6 * part.dim[others[0]]
        pts = np.concatenate([s.v[s.polys[j]] for j in g]); c.u0, c.v0 = (pts @ c.U).min(), (pts @ c.V).min(); c.w, c.h = np.ptp(pts @ c.U), np.ptp(pts @ c.V)
        c.role = part.role; out.append(c)
    return out

RAYS = None
def rays(n=26):
    k = np.arange(n) + .5; r = np.sqrt(k / n); t = math.pi * (1 + 5 ** .5) * k
    return np.stack([r * np.cos(t), r * np.sin(t), np.sqrt(1 - k / n)], 1)
def shade_grid(c, tree, reach=.30, step=.024, floor=0.):
    """Soft shade on a coarse grid; nan where another board covers the spot."""
    nu, nv = max(3, int(c.w / step) + 2), max(3, int(c.h / step) + 2); g = np.full((nv, nu), np.nan)
    us = np.linspace(.02, .98, nu) * c.w + c.u0; vs = np.linspace(.02, .98, nv) * c.h + c.v0
    pos, nrm, ins = locate(c, *np.meshgrid(us, vs)); K = rays()
    for j in range(nv):
        for i in range(nu):
            if not ins[j, i]: continue
            n = nrm[j, i]; p = pos[j, i] + n * .004; t = unit(np.cross(n, [0, 0, 1.] if abs(n[2]) < .9 else [1., 0, 0])); b = np.cross(n, t); s = 0; back = 0
            for k in K:
                d = t * k[0] + b * k[1] + n * k[2]; hit = tree.ray_cast(Vector(p), Vector(d), 3.)
                far = min(hit[3], reach) if hit[0] is not None else reach
                if hit[0] is not None and hit[1].dot(Vector(d)) > 0: back += 1
                if d[2] < 0 and floor is not None: far = min(far, max(0, (p[2] - floor)) / -d[2])
                s += min(far / reach, 1) ** .6
            g[j, i] = np.nan if back > len(K) * .45 else s / len(K)
    c.covered = np.isnan(g)[ins].mean() if ins.any() else 1.; c.sure = ins
    # fill the covered and outside spots from their neighbours: a broken piece shows no black mark there
    hole = np.isnan(g)
    for _ in range(nu + nv):
        if not hole.any(): break
        q = np.pad(g, 1, constant_values=np.nan); n = np.stack([q[1:-1, 2:], q[1:-1, :-2], q[2:, 1:-1], q[:-2, 1:-1]]); ok = ~np.isnan(n); cnt = ok.sum(0)
        f = np.where(ok, n, 0).sum(0) / np.maximum(cnt, 1); new = hole & (cnt > 0); g[new] = f[new]; hole = np.isnan(g)
    c.grid = np.nan_to_num(g, nan=.8)
    if not c.model['whole']:                                                # where two boards touched: only a soft trace
        f = .68 if c.covered > .02 else .42; c.grid = np.where(c.grid < f, f + .12 * (c.grid / f - 1), c.grid)
def locate(c, U, V):
    """The place, the side's normal and its number for points of a chart; inside or not."""
    pos = c.U * U[..., None] + c.V * V[..., None]; dep = np.zeros(U.shape); nrm = np.broadcast_to(c.N, pos.shape).copy(); ins = np.zeros(U.shape, bool); best = np.full(U.shape, 9.); s = c.piece; c.pid = np.full(U.shape, -1)
    for i in c.polys:
        q = s.v[s.polys[i]]; a, b, d = q @ c.U, q @ c.V, q @ c.N; n = s.n[i]; nn = n @ c.N
        for k in range(1, len(q) - 1):
            x0, y0, x1, y1, x2, y2 = a[0], b[0], a[k], b[k], a[k + 1], b[k + 1]; D = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
            if abs(D) < 1e-10: continue
            s1 = ((U - x0) * (y2 - y0) - (V - y0) * (x2 - x0)) / D; s2 = ((V - y0) * (x1 - x0) - (U - x0) * (y1 - y0)) / D; out = np.maximum(np.maximum(-s1, -s2), s1 + s2 - 1)
            m = (out < 1e-3) | ((out < best) & ~ins)
            if m.any():
                dep[m] = (d[0] + s1 * (d[k] - d[0]) + s2 * (d[k + 1] - d[0]))[m]; nrm[m] = n; best[m] = out[m]; ins |= out < 1e-3; c.pid[m] = i
    return pos + c.N * dep[..., None], nrm, ins
def bilinear(g, x, y):
    h, w = g.shape; x = np.clip(x * (w - 1), 0, w - 1.001); y = np.clip(y * (h - 1), 0, h - 1.001); i, j = x.astype(int), y.astype(int); f, k = x - i, y - j; f = f * f * (3 - 2 * f); k = k * k * (3 - 2 * k)
    return (g[j, i] * (1 - f) + g[j, i + 1] * f) * (1 - k) + (g[j + 1, i] * (1 - f) + g[j + 1, i + 1] * f) * k

def edge_info(c, limit=24):
    """The hard edges round this chart's sides: ends, whether they stick out, the other side's normal."""
    s = c.piece; mine = set(c.polys); out = []
    for (a, b), q in s.edges.items():
        if len(q) != 2 or not (q[0] in mine or q[1] in mine): continue
        n0, n1 = s.n[q[0]], s.n[q[1]]; ang = math.degrees(math.acos(max(-1, min(1, n0 @ n1))))
        if ang < limit: continue
        convex = (s.c[q[1]] - s.c[q[0]]) @ n0 < 0
        out.append((s.pt[a], s.pt[b], convex, ang, {q[0]: n1, q[1]: n0}, q))
    return out
def seg_dist(P, a, b): d = b - a; t = np.clip(((P - a) @ d) / max(d @ d, 1e-12), 0, 1); return np.linalg.norm(P - a - t[..., None] * d, axis=-1)

# ---------------------------------------------------------------- the paint
def light_of(c): return np.clip(c * 1.12 + .10 * (1 - c), 0, 1)
WOOD = {'slab': (HONEY, CARAMEL), 'shelf': (HONEY, CARAMEL), 'panel': (CHESTNUT, COCOA), 'post': (hx('#B4632F'), COCOA), 'rail': (hx('#C87A3A'), CHESTNUT), 'frame': (hx('#D48B42'), CARAMEL), 'foot': (COCOA * 1.1, COCOA * .7), 'raw': (hx('#DDA566'), hx('#B97A3E')), 'log': (hx('#7C4A2A'), hx('#4A2A1A')), 'split': (hx('#D9A463'), hx('#B4783C')), 'emerald': (hx('#1C7558'), hx('#0B3527'))}
METAL = {'metal': (STEEL * .82, SLATE), 'brass': (BRASS, BRASS * .62), 'slate': (STEEL * .72, SLATE * .85), 'gold': (hx('#E2A93C'), hx('#A96F1D')), 'steel_top': (hx('#7088AC'), STEEL * .8), 'steel': (STEEL, SLATE), 'steel_dark': (STEEL * .74, SLATE * .85), 'paper': (hx('#F6E6BE'), hx('#D9BE8A')), 'jewel': (NAVY, NAVY * .6)}

def paint(c, pos, nrm, pid, ao, px):
    """Colour and the bent normal for every pixel of a chart. px = metres per pixel."""
    part, s, o = c.part, c.piece, c.part.opt; role = c.role; shp = ao.shape; zlo, zhi = c.model['z']; z = pos[..., 2]; seed = c.model['seed'] + part.polys[0]
    up = nrm[..., 2]; bend = np.zeros(shp + (3,)); G = part.F[part.order[0]]; P2 = part.F[part.order[1]]
    along, x2 = pos @ G, pos @ P2; x3 = pos @ part.F[part.order[2]]; end = (np.abs(nrm @ G) > .8) & (role != 'raw' or part.dim[part.order[1]] < .25)
    if role in ('cloth',) or role in CLOTH: col, bend = cloth(c, pos, nrm, pid, ao, px); return finish(col, ao, .80), bend
    if role in METAL:
        base, dark = METAL[role]
        if 'base' in o: base = o['base']; dark = base * .55
        col = np.broadcast_to(base, shp + (3,)).copy(); col = col * (1 + .05 * noise(along * 9, x2 * 9, seed))[..., None]; col = mix(col, dark, .55 * ss(.2, -1, up)); hi, wide = light_of(base) * 1.12, .0035 if role not in ('steel', 'steel_top', 'steel_dark') else .006
        if role in ('steel', 'steel_dark'): col = mix(col, dark, .35 * ss(.8, 0, (z - zlo) / max(zhi - zlo, .01)))
        if role == 'paper': col = col * (1 - .16 * ss(.1, .45, noise(along * .4, x3 * 260, seed)))[..., None]
    else:
        base, foot = WOOD[role]; t = (z - zlo) / max(zhi - zlo, .01)
        if role == 'frame': G, along, x2, end = grain_by_poly(c, pos, pid); 
        # the planks
        W = part.dim[part.order[1]]; n = o.get('planks', max(1, round(W / .20)) if role in ('slab', 'shelf', 'panel') and W > .30 else 1); lo2 = part.lo[part.order[1]]; k = np.zeros(shp); joint = np.full(shp, 9.)
        if role != 'frame' and n > 1:
            q = (x2 - lo2) / W * n; k = np.clip(np.floor(q), 0, n - 1); f = q - k; jd = np.minimum(np.where(k > 0, f, 9), np.where(k < n - 1, 1 - f, 9)) * W / n; joint = np.where(np.abs(nrm @ P2) < .7, jd, 9.); side = np.where(f < .5, 1., -1.)
        tone = 1 + .075 * (_h(k.astype(np.int64), np.int64(seed) * 0 + 7, seed) - .5) * 2 if n > 1 else 1 + .05 * (_h(np.int64(seed), np.int64(3), 5) - .5) * 2
        col = np.broadcast_to(base, shp + (3,)) * np.asarray(tone)[..., None]
        col = mix(col, foot, (.10 if role in ('slab', 'shelf') else .34) * ss(.75, 0, t)) if role not in ('raw', 'foot') else col
        # long soft grain, a few darker heart lines
        wob = noise(along * 1.6, x2 * 5 + k * 7, seed + 1) * .035; v = x2 + x3 + wob; g = noise(along * .9 + k * 3.7, v * 34, seed + 2) * .60 + noise(along * 1.7, v * 95, seed + 3) * .45 + noise(along * .5, v * 11 + k, seed + 4) * .7
        g = np.where(end, 0, g); col = col * (1 + .125 * g)[..., None]; heart = ss(.24, .40, noise(along * .55 + k * 2.3, v * 17, seed + 5)) * (~end); col = mix(col, foot, .20 * heart)
        if end.any():                                                       # end grain: paler, with soft rings
            r = np.hypot(x2 - (lo2 + W * .5) if n < 2 else (x2 - lo2) % (W / n) - W / n / 2, x3 - part.lo[part.order[2]] + .05); ring = np.sin(r * 300 + noise(x2 * 22, x3 * 22, seed) * 2.5)
            e = mix(col, np.minimum(light_of(base), 1), .45 if role not in ('foot', 'log') else .1) if role != 'log' else np.broadcast_to(hx('#DDA768'), col.shape); e = e * (1 + .035 * ring)[..., None]; col = np.where(end[..., None], e, col)
        col = mix(col, foot, .28 * ss(-.2, -1, up))
        if n > 1:
            col = mix(col, foot * .55, .80 * np.exp(-(joint / .0026) ** 2)); col = mix(col, light_of(base), .45 * np.exp(-((joint - .0085) / .0035) ** 2))
            bend = bend + P2 * (side * -.75 * np.exp(-(joint / .0055) ** 2))[..., None]
        sock = c.model.get('sock')
        if sock and role in ('post', 'panel') and part.box[0][2] < zlo + .02:   # the dark shoe of a leg
            m = ss(sock + px, sock - px, z - zlo); col = mix(col, (COCOA * 1.12) * (1 + .12 * g)[..., None], m)
        hi, wide = light_of(mix(base, HONEY, .35) if role not in ('foot', 'raw') else (base if role == 'raw' else mix(base, CARAMEL, .5))), .0050
    edges = edge_info(c); lit = np.zeros(shp); dark = np.zeros(shp)
    for a, b, convex, ang, other, q in edges:
        d = seg_dist(pos, a, b); here = np.isin(pid, q); 
        if convex:
            k = min(1, ang / 60); lit = np.maximum(lit, k * (.95 * np.exp(-(d / wide) ** 2) + .30 * np.exp(-(d / (wide * 3.2)) ** 2))); w = .5 * np.exp(-(d / (wide * 1.25)) ** 2) * k
            for i in q:
                m = pid == i
                if m.any(): bend[m] += (other[i] * w[..., None])[m]
        else: dark = np.maximum(dark, .45 * np.exp(-(d / .010) ** 2))
    if role == 'frame':
        for a, b in mitres(c): d = seg_dist(pos, a, b); dark = np.maximum(dark, .75 * np.exp(-(d / .0026) ** 2))
    n2 = noise(along * 4, x2 * 25, seed + 9); lit = lit * ss(.30, .62, ao) * (1 + .35 * n2)
    col = mix(col, hi, np.clip(lit, 0, 1) * (.78 if role not in ('foot',) else .55)); col = mix(col, col * .45, dark)
    for f in o.get('extra', []): col, bend = f(c, pos, nrm, pid, ao, px, col, bend)
    return finish(col, ao, .82), bend
def finish(col, ao, k): s = 1 - k * (1 - ss(.05, .93, ao)); return np.clip(col * np.stack([s, s ** 1.12, s ** 1.06], -1), 0, 1)
def grain_by_poly(c, pos, pid):
    s = c.piece; shp = pid.shape; al, ac = np.zeros(shp), np.zeros(shp); G = c.U
    for i in c.polys:
        m = pid == i
        if not m.any(): continue
        q = s.v[s.polys[i]]; e = max((b - a for a, b in zip(q, np.roll(q, -1, 0))), key=np.linalg.norm); e = unit(e); al[m] = pos[m] @ e; ac[m] = pos[m] @ np.cross(s.n[i], e)
    return G, al, ac, np.zeros(shp, bool)
def mitres(c):
    s = c.piece; mine = set(c.polys)
    def g(i): q = s.v[s.polys[i]]; return unit(max((b - a for a, b in zip(q, np.roll(q, -1, 0))), key=np.linalg.norm))
    return [(s.pt[a], s.pt[b]) for (a, b), q in s.edges.items() if len(q) == 2 and q[0] in mine and q[1] in mine and s.n[q[0]] @ s.n[q[1]] > .99 and abs(g(q[0]) @ g(q[1])) < .5]

def soft_light(c): return np.clip(c * 1.14 + .012, 0, 1)
CLOTH = {'berry': (hx('#98263A'), hx('#5C1329')), 'petrol': (PETROL, hx('#0C3A40')), 'navy': (NAVY, hx('#131F42')), 'ivory': (hx('#F3E3BE'), hx('#B79B78'))}
def cloth(c, pos, nrm, pid, ao, px):
    part, o = c.part, c.part.opt; base, deep = CLOTH[c.role]; shp = ao.shape; seed = c.model['seed'] + 31; zlo, zhi = c.model['z']; lo, hi = part.box; t = (pos[..., 2] - lo[2]) / max(hi[2] - lo[2], .01); up = nrm[..., 2]
    col = np.broadcast_to(base, shp + (3,)) * (1 + .10 * noise(pos[..., 0] * 5 + pos[..., 2] * 3, pos[..., 1] * 5 + pos[..., 2] * 4, seed))[..., None]
    col = mix(col, soft_light(base), .22 * ss(.2, 1, up) + .12 * t); col = mix(col, deep, .40 * ss(.55, 0, t) + .15 * ss(0, -1, up)); bend = np.zeros(shp + (3,))
    for a, b, convex, ang, other, q in edge_info(c, 20):
        d = seg_dist(pos, a, b)
        if convex and ang < o.get('pipe', 62): col = mix(col, soft_light(base), .34 * np.exp(-(d / .012) ** 2))
        if not convex: col = mix(col, deep * .8, .55 * np.exp(-(d / .012) ** 2))
    pipe = np.full(shp, 9.)
    for a, b in o.get('pipes', []) or [(a, b) for a, b, cv, ang, _, q in edge_info(c, 20) if cv and ang >= o.get('pipe', 62)]: pipe = np.minimum(pipe, seg_dist(pos, a, b))
    r = o.get('pipe_r', .0085)
    if pipe.min() < 1:
        col = mix(col, deep * .75, .75 * np.exp(-((pipe - r * 1.25) / (r * .55)) ** 2)); m = ss(r + px * .7, r - px * .7, pipe); g = mix(np.broadcast_to(BRASS * .80, shp + (3,)), light_of(BRASS), np.exp(-(pipe / (r * .5)) ** 2)); col = mix(col, g, m)
    for f in o.get('extra', []): col, bend = f(c, pos, nrm, pid, ao, px, col, bend)
    return col, bend
def plinth(z1):
    """A wooden skirting round the foot of something upholstered, up to z1."""
    def f(c, pos, nrm, pid, ao, px, col, bend):
        z = pos[..., 2]
        if z.min() > z1 + .03: return col, bend
        al = pos @ unit(np.cross(c.N, [0, 0, 1.]) if abs(c.N[2]) < .9 else np.array([1., 0, 0])); g = noise(al * .9, z * 60, 5) * .6 + noise(al * 1.8, z * 130, 6) * .5
        w = np.broadcast_to(CHESTNUT, col.shape) * (1 + .12 * g)[..., None]; w = mix(w, light_of(mix(CHESTNUT, HONEY, .35)), .85 * np.exp(-((z - z1 + .004) / .0045) ** 2)); w = mix(w, COCOA, .45 * ss(z1 - .02, z1 - .06, z))
        for a, b, cv, ang, _, q in edge_info(c, 40):
            if cv: w = mix(w, light_of(mix(CHESTNUT, HONEY, .35)), .7 * np.exp(-(seg_dist(pos, a, b) / .0045) ** 2))
        col = col * (1 - .55 * np.exp(-np.clip(z - z1, 0, 1) / .009) * (z > z1))[..., None]; return mix(col, w, ss(z1 + px, z1 - px, z)), bend
    return f
def rivet(points, r=.012):
    def f(c, pos, nrm, pid, ao, px, col, bend):
        for p in points(c) if callable(points) else points:
            q = pos - np.array(p); d = np.linalg.norm(q, axis=-1)
            if d.min() > .1: continue
            col = col * (1 - .5 * np.exp(-np.clip(np.linalg.norm(q + [0, 0, r * .25], axis=-1) - r, 0, 1) / (r * .3)) * (d > r * .95))[..., None]
            m = ss(r + px * .6, r - px * .6, d); l = np.linalg.norm(q - [0, 0, r * .4], axis=-1); b = mix(np.broadcast_to(BRASS * .62, col.shape), light_of(BRASS), ss(r * 1.3, r * .1, l)); col = mix(col, b, m); bend = bend + unit(q) * (.8 * (d / r) * (d < r))[..., None]
        return col, bend
    return f
def tufts(points, r=.020):
    """Buttons sewn into a cushion."""
    def f(c, pos, nrm, pid, ao, px, col, bend):
        for p in points:
            q = np.array(p) - pos; h = q @ c.N; q = q - (h * (np.abs(h) < .06))[..., None] * c.N; d = np.linalg.norm(q, axis=-1)
            if d.min() > .3: continue
            deep = CLOTH[c.role][1]; col = mix(col, deep, .62 * np.exp(-(d / .045) ** 2)); bend = bend + unit(q) * (.55 * (d / .05) * np.exp(-(d / .05) ** 2))[..., None]
            m = ss(r + px, r - px, d); b = mix(np.broadcast_to(BRASS * .85, col.shape), light_of(BRASS), ss(r, 0, np.linalg.norm(q - np.array([0, 0, r * .4]), axis=-1))); col = mix(col, b, m)
        return col, bend
    return f

# ---------------------------------------------------------------- the two seasons' prints (0 Everyday: pumpkins, 1 Christmas: snowflakes)
SEASON = 0
def _ell(a, b, cx, cy, w, h): return (np.hypot((a - cx) / w, (b - cy) / h) - 1) * min(w, h)
def pumpkin(col, a, b, R, px):
    a, b = a / R, b / R; p = px / R; near = np.minimum(np.minimum(_ell(a, b, -.55, -.08, .45, .60), _ell(a, b, .55, -.08, .45, .60)), _ell(a, b, 0, -.05, .60, .72)); col = col * (1 - .28 * np.exp(-np.clip(near, 0, 9) / .09) * (near > 0))[..., None]
    stem = np.maximum(np.maximum(np.abs(a + .10 * (b - .6)) - (.13 - .06 * (b - .6)), .5 - b), b - 1.0 - .15 * a); col = mix(col, hx('#6F7A33'), ss(p, -p, stem)); col = mix(col, hx('#97A24A'), .7 * ss(p, -p, stem) * ss(.0, -.08, a + .10 * (b - .6)))
    for x, w, h, k in ((-.62, .36, .56, .80), (.62, .36, .56, .74), (-.33, .36, .66, .93), (.33, .36, .66, .88), (0, .31, .70, 1.04)):
        d = _ell(a, b, x, -.08, w, h); c = np.clip(np.broadcast_to(ORANGE * k, col.shape) * (1 + .10 * ss(-.5, .5, b))[..., None] + .10 * np.exp(-(((a - x + .06) / .12) ** 2 + ((b - .22) / .30) ** 2))[..., None], 0, 1); c = mix(c, hx('#A9441A'), .75 * ss(-.085, 0, d)); col = mix(col, c, ss(p, -p, d))
    return col
def snowflake(col, a, b, R, px, dyed=None):
    a, b = a / R, b / R; p = px / R; d = np.full(a.shape, 9.); th = .070
    for k in range(6):
        t = math.pi / 3 * k + math.pi / 2; u, v = a * math.cos(t) + b * math.sin(t), -a * math.sin(t) + b * math.cos(t); d = np.minimum(d, np.hypot(u - np.clip(u, 0, .93), v) - th)
        for at, ln in ((.42, .22), (.68, .22)):
            for s in (-1, 1): e = np.array([math.cos(s * math.pi / 3), math.sin(s * math.pi / 3)]); q = np.clip((u - at) * e[0] + v * e[1], 0, ln); d = np.minimum(d, np.hypot(u - at - q * e[0], v - q * e[1]) - th * .86)
    col = col * (1 - .28 * np.exp(-np.clip(d, 0, 9) / .07) * (d > 0))[..., None]; return mix(col, IVORY * [.99, .97, .92] if dyed is None else dyed, ss(p, -p, d))
def prints(points, flake=None):
    """[(centre, the side it lies on, up, half size)]: a pumpkin, at Christmas a snowflake."""
    def f(c, pos, nrm, pid, ao, px, col, bend):
        for q, n, up, R in points:
            n, up = np.array(n, float), np.array(up, float)
            if c.N @ n < .8: continue
            d = pos - np.array(q); a, b = d @ np.cross(up, n), d @ up; m = (np.abs(a) < R * 1.4) & (np.abs(b) < R * 1.4) & (np.abs(d @ n) < .12)
            if m.any(): g = snowflake(col, a, b, R, px, flake) if SEASON else pumpkin(col, a, b, R, px); col = np.where(m[..., None], g, col)
        return col, bend
    return f
def dye(where, colour, line=None, lw=.007):
    """Another colour where where(pos) > 0 (metres inside), with a gold line at the border."""
    def f(c, pos, nrm, pid, ao, px, col, bend):
        d = where(pos)
        if d.max() < -.03: return col, bend
        l = (col @ [.3, .59, .11]) / max(1e-6, float((col @ [.3, .59, .11]).mean())); w = np.broadcast_to(colour, col.shape) * np.clip(.72 + .28 * l, .6, 1.15)[..., None]; col = mix(col, w, ss(-px, px, d))
        if line is not None: col = mix(col, col * .55, .6 * np.exp(-((np.abs(d) - lw * 1.3) / (lw * .5)) ** 2)); col = mix(col, light_of(line) if False else line, ss(lw + px, lw - px, np.abs(d)))
        return col, bend
    return f

# ---------------------------------------------------------------- one painting for all
def outline(c):
    s = c.piece; return [(s.v[s.polys[i]] @ c.U - c.u0, s.v[s.polys[i]] @ c.V - c.v0, s.loops[i]) for i in c.polys]
def same(a, b):
    """Two equal sides (one may be the other's mirror image): how to lay b on a, or None."""
    if a.role != b.role or a.end != b.end or abs(a.w - b.w) > .004 or abs(a.h - b.h) > .004 or a.part.opt.get('own') or b.part.opt.get('own') or a.model.get('look') != b.model.get('look'): return None
    if abs(a.N[2] - b.N[2]) > .2 or abs(a.part.box[0][2] - b.part.box[0][2]) > .02 and a.role not in ('metal', 'brass', 'slate'): return None
    pa = np.array(sorted({(round(x, 3), round(y, 3)) for u, v, _ in outline(a) for x, y in zip(u, v)}))
    for fu in (0, 1):
        for fv in (0, 1):
            if a.up != b.up and False: continue
            if (np.sign(a.U[2]) != np.sign(b.U[2]) * (-1 if fu else 1)) and abs(a.U[2]) > .5: continue
            if (np.sign(a.V[2]) != np.sign(b.V[2]) * (-1 if fv else 1)) and abs(a.V[2]) > .5: continue
            q = [(b.w - x if fu else x, b.h - y if fv else y) for u, v, _ in outline(b) for x, y in zip(u, v)]; q = np.array(q)
            d = np.abs(pa[:, None] - q[None]).max(-1)
            if d.min(0).max() > .006 or d.min(1).max() > .006: continue
            g = b.grid[:, ::-1] if fu else b.grid; g = g[::-1] if fv else g
            if g.shape == a.grid.shape and np.abs(g - a.grid).mean() < .05 and np.quantile(np.abs(g - a.grid), .97) < .16 and np.abs(g - a.grid).max() < .34: return fu, fv
    return None
def pack(sizes, W):
    """Skyline: where each rectangle goes, and the height used."""
    sky = [(0, 0, W)]; at = [None] * len(sizes); top = 0
    for i in sorted(range(len(sizes)), key=lambda i: (-sizes[i][1], -sizes[i][0])):
        w, h = sizes[i]; best = None
        for k, (x, y, l) in enumerate(sky):
            if x + w > W: break
            j, need, yy = k, w, y
            while need > 0: yy = max(yy, sky[j][1]); need -= sky[j][2]; j += 1
            if best is None or yy < best[0]: best = (yy, x)
        yy, x = best; at[i] = (x, yy); top = max(top, yy + h); new = []
        for a, y, l in sky:
            if a + l <= x or a >= x + w: new.append((a, y, l)); continue
            if a < x: new.append((a, y, x - a))
            if a + l > x + w: new.append((x + w, y, a + l - x - w))
        new.append((x, yy + h, w)); sky = sorted(new); m = [sky[0]]
        for a, y, l in sky[1:]:
            if m[-1][1] == y: m[-1] = (m[-1][0], y, m[-1][2] + l)
            else: m.append((a, y, l))
        sky = m
    return at, top
def png(path, a):
    a = (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8); h, w, _ = a.shape; raw = np.concatenate([np.zeros((h, 1), np.uint8), a.reshape(h, -1)], 1).tobytes()
    def ch(t, d): return struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    open(path, 'wb').write(b'\x89PNG\r\n\x1a\n' + ch(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 2, 0, 0, 0)) + ch(b'IDAT', zlib.compress(raw, 6)) + ch(b'IEND', b''))

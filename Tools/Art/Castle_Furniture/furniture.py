"""What every piece of furniture is made of: per model, the jobs of its boards (what castle's general rules can't know)."""
from castle import *
B = 'Assets/Models/Bedroom_Stuffs/'; L = 'Assets/Models/Livingroom_Stuffs/'; D = B + 'Furniture_Drops/'

def grain(part, axis, across=None):
    """Which way the wood runs: x, y or z."""
    i = 'xyz'.index(axis); rest = [int(j) for j in part.order if j != i]
    if across: j = 'xyz'.index(across); rest = [j] + [q for q in rest if q != j]
    part.order = np.array([i] + rest)
def size(p): return p.box[1] - p.box[0], p.box[0], p.box[1]
def wood(p, whole, tops=(), top_plank=.20):
    """The general rules: tops honey, legs chestnut, thin rails between."""
    d, lo, hi = size(p); a = np.sort(d); H = p.H
    if 'Metal' in p.mat: p.role = 'brass'; return
    if p.role == 'knob' or len(p.polys) >= 40 and a[2] < .13: p.role = 'brass'; return
    if d[2] < .10 and min(d[0], d[1]) > .2: p.role = 'slab' if hi[2] > H - .03 or any(abs(hi[2] - t) < .03 for t in tops) else 'shelf'; p.opt['planks'] = max(1, round(min(d[0], d[1]) / top_plank))
    elif d[2] > 2.2 * max(d[0], d[1]) and max(d[0], d[1]) < .22: p.role = 'post'; grain(p, 'z')
    elif d[2] < .22 and min(d[0], d[1]) < .10: p.role = 'rail'; grain(p, 'x' if d[0] > d[1] else 'y'); p.opt['planks'] = 1
    else: p.role = 'panel'; grain(p, 'z', 'x' if d[0] > d[1] else 'y')

# ---- the box
def box_label(s, i):
    n, c = s.n[i], s.c[i]; k = int(np.argmax(np.abs(n))); d = c @ n
    if 'Metal' in s.mat[i] or abs(n[k]) < .98 or len(s.polys) < 100: return ''
    if k == 2: return 'lid' if abs(d + .03) < .004 or abs(d - .451) < .004 else ''
    return 'side' if abs(d + .03) < .004 or abs(d - .542) < .004 else ''
def box_drop_label(s, i):
    n = s.n[i]; hi = s.v.max(0) - s.v.min(0)
    if np.sort(hi)[1] < .3: return ''                                      # a rail
    k = int(np.argmax(np.abs(n))); d = abs(s.c[i][k] - (.286 if k < 2 else .2405))
    return 'side' if abs(n[k]) > .995 and not (k < 2 and .272 < d) else 'brace'
def box(p, whole):
    d = p.box[1] - p.box[0]; thin = int(np.argmin(d))
    if p.role == 'metal': p.role = 'slate'
    elif p.tag == 'lid' or p.tag == 'side' and thin == 2: p.role = 'panel'; grain(p, 'x', 'y'); p.opt['planks'] = 3
    elif p.tag == 'side': p.role = 'panel'; grain(p, 'z'); p.opt['planks'] = 3
    else: p.role = 'frame'

# ---- the work table
def table(p, whole):
    d = p.box[1] - p.box[0]
    if p.role == 'metal': p.role = 'brass'
    elif d[0] > .6 and d[1] > .7 and d[2] > .5: p.role = 'panel'; grain(p, 'z', 'y')
    elif d[1] < .04 and .15 < d[2] < .3: p.role = 'rail'; grain(p, 'x'); p.opt['planks'] = 1
    elif .1 < d[2] < .2: p.role = 'panel'; grain(p, 'x'); p.opt['planks'] = 1
    elif p.role == 'panel': grain(p, 'z')

# ---- the book shelf
def shelf_label(s, i): return 'top' if s.n[i][2] > .9 and 1.86 < s.c[i][2] < 1.94 and 'Metal' not in s.mat[i] else ''
def plate(c): return [c.U * (c.u0 + c.w / 2) + c.V * (c.v0 + c.h / 2) + c.N * (c.piece.v[c.piece.polys[c.polys[0]]] @ c.N).mean()] if min(c.w, c.h) > .07 else []
def shelf(p, whole):
    d, lo, hi = size(p)
    if p.role == 'metal': p.role = 'slate'; p.opt['extra'] = [rivet(plate, .014)]
    elif p.tag == 'top': p.role = 'slab'; grain(p, 'y' if d[1] > d[0] else 'x'); p.opt['planks'] = 2 if d[1] > d[0] else 1
    elif lo[2] < .02 and hi[2] < .17: p.role = 'foot'
    elif d[2] > 1.7 and d[1] > 1: p.role = 'panel'; grain(p, 'z', 'y')
    elif d[2] > 1.7: p.role = 'panel'; grain(p, 'z', 'x'); p.opt['planks'] = 2
    elif d[2] < .3 and d[1] < .2: p.role = 'rail'
    elif p.role == 'slab': p.role = 'shelf'; p.opt['planks'] = 2

# ---- the sofas
def sofa(p, whole):
    d, lo, hi = size(p); p.role = 'foot' if d[2] < .15 and d[0] < .12 else 'berry'
    if p.role == 'berry':
        p.opt['extra'] = [plinth(.195)]
        if d[2] > .7: p.opt['extra'].append(tufts([(.232 + .006, .699 + y, z) for y, z in ((-.27, .80), (0, .80), (.27, .80))]))
def sofa_two(p, whole):
    d, lo, hi = size(p); p.role = 'foot' if d[2] < .15 and d[0] < .13 else 'berry'
    if p.role == 'berry':
        p.opt['extra'] = [plinth(.215)] if lo[2] < .2 else []
        if d[2] > .7 and d[0] > .9: m = (lo[0] + hi[0]) / 2; p.opt['extra'].append(tufts([(m + x, .703, .80) for x in (-.30, 0, .30)]))

# ---- the bed: honey frame, chestnut boards, a navy quilt with prints, ivory sheet and pillow
QUILT = [((x, y, .32), (0, 0, 1), (0, -1, 0), .125) for x, y in ((.30, .87), (.98, .87), (.64, 1.07), (.30, 1.27), (.98, 1.27), (.64, 1.44))] + \
        [((x, y, .15), (s, 0, 0), (0, 0, 1), .085) for x, s in ((0, -1), (1.28, 1)) for y in (.84, 1.12, 1.40)] + [((x, 1.57, .15), (0, 1, 0), (0, 0, 1), .085) for x in (.32, .64, .96)]
def bed(p, whole):
    d, lo, hi = size(p); n = p.piece.o.name
    if 'Pillow' in n: p.role = 'ivory'; p.opt.update(season=True, own=True, pipe=50, pipe_r=.007, extra=[prints([((lo[0] + d[0] / 2, lo[1] + d[1] / 2, hi[2]), (0, 0, 1), (0, -1, 0), .125)], hx('#2C4787'))]); return
    if 'Sheet' in n:
        if d[1] > 1.4: p.role = 'ivory'; p.opt.update(season=True, pipe=999)
        else: quilt(p, lo)
        return
    if 'Floor' in p.mat: p.role = 'panel'; grain(p, 'z', 'x'); p.opt['planks'] = 7
    if d[1] > 1.4 or d[0] < .7 and d[1] > .7: p.role = 'shelf'; grain(p, 'x', 'y'); p.opt['planks'] = 9 if d[1] > 1.4 else 4
    elif d[2] > .4 and d[0] < .2: p.role = 'rail'; grain(p, 'z'); p.opt['planks'] = 1
    elif 'Floor' not in p.mat: p.role = 'rail'; grain(p, 'x'); p.opt['planks'] = 1
def quilt(p, at):
    o = np.array([at[0], at[1] - .40, at[2]]); k = [(tuple(np.array(q) + o), n, u, r) for q, n, u, r in QUILT]
    p.role = 'navy'; p.opt.update(season=True, own=True, pipe=999, extra=[prints(k), dye(lambda P: .58 + o[1] - P[..., 1], hx('#F3E3BE'), BRASS * .92), dye(lambda P: .040 + o[2] - P[..., 2], hx('#E0A53F'))])
def bed_mini(p, whole):
    d, lo, hi = size(p)
    if 'Metal' in p.mat: p.role = 'steel'
    elif d[1] < .6: p.role = 'ivory'; p.opt.update(own=True, pipe=50, pipe_r=.007)
    elif d[1] > 1.4: p.role = 'ivory'; p.opt.update(pipe=999)
    else: quilt(p, lo); p.opt['season'] = True

# ---- shelves and cupboards
def coffer(p, whole):
    wood(p, whole)
    d, lo, hi = size(p)
    if p.role == 'post': p.opt['planks'] = 1
    if p.role == 'panel' and .3 < d[1] < .6 and lo[0] < .12: p.role = 'rail'; grain(p, 'z', 'y'); p.opt['planks'] = 2     # its two doors
def cupboard(p, whole):
    """Shelf 01, 02, 03: honey tops, chestnut body, lighter doors with brass knobs."""
    wood(p, whole, tops=(.81, .89)); d, lo, hi = size(p)
    if p.name == 'shelf_01':
        if lo[2] > 2.1 and hi[2] > 2.2: p.role = 'rail'; p.opt['planks'] = 1; grain(p, 'y')
        elif lo[0] < .12 and hi[0] < .18 and len(p.polys) == 14: p.role = 'rail'; grain(p, 'z' if d[2] > 1 else 'y', 'y' if d[2] > 1 else 'z'); p.opt['planks'] = 2
    elif p.role == 'panel' and lo[0] < .10 and hi[0] < .13 and .3 < d[1] < .7 and d[2] > .4: p.role = 'rail'; grain(p, 'z', 'y'); p.opt['planks'] = 2
    if p.role == 'panel' and d[2] > 1 and max(d[0], d[1]) > .5 and min(d[0], d[1]) < .02: p.opt['planks'] = 5
def wardrobe(p, whole):
    """The storage room's: Shelf 01 with iron hinges and corner straps."""
    if 'Iron' in p.mat: p.role = 'steel'
    else: cupboard(p, whole)
def rack(p, whole): wood(p, whole, top_plank=.18)
def hang(p, whole):
    d, lo, hi = size(p); steel = 'Metal' in p.mat; wood(p, whole)
    if d[2] > .15: p.role = 'post'; grain(p, 'z')
def basket(p, whole):
    d, lo, hi = size(p)
    if d[2] > .28: p.role = 'panel'; grain(p, 'z', 'x' if d[0] > d[1] else 'y')
    if d[2] > .28 and hi[2] > .40: p.role = 'panel'                       # a broken side with its piece of rim
    elif d[2] < .10 and lo[2] < .02: p.role = 'foot'
    elif d[2] < .10: p.role = 'frame'
def basket_label(s, i): c = s.c[i]; return 'rim' if c[2] > .355 and s.v[s.polys[i]][:, 2].min() > .33 else ''

# ---- chairs and stools
def seat_label(z0, z1):
    def f(s, i): v = s.v[s.polys[i]]; return 'seat' if 'Metal' not in s.mat[i] and v[:, 2].min() > z0 and v[:, 2].max() < z1 and (abs(s.n[i][2]) > .9 or np.ptp(v[:, :2], 0).max() > .20) else ''
    return f
def chair(p, whole):
    d, lo, hi = size(p)
    if 'Metal' in p.mat: p.role = 'slate'
    elif p.tag == 'seat': p.role = 'slab'; p.opt['planks'] = 3; grain(p, 'y', 'x')
    elif d[2] < .16 and max(d) > .15 and min(d[0], d[1]) < .1: p.role = 'rail'; p.opt['planks'] = 1; grain(p, 'x' if d[0] > d[1] else 'y')
    else: p.role = 'post'; grain(p, 'z'); p.opt['planks'] = 1
def stool(p, whole):
    d, lo, hi = size(p)
    if 'Sofa' in p.mat: runner(p, .34 * .33, 1, 1, .055, 0); p.opt['extra'].append(prints([((d[0] / 2, d[1] / 2, hi[2]), (0, 0, 1), (0, -1, 0), .13)])); return
    wood(p, whole)
    if d[2] < .15 and min(d[0], d[1]) > .3 and hi[2] < .43: p.role = 'rail'; p.opt['planks'] = 1        # the ring of rails
def bed_stool(p, whole):
    wood(p, whole); d, lo, hi = size(p)
    if len(p.polys) >= 30 and max(d) < .08: p.role = 'brass'
    elif lo[2] > .15 and d[2] < .3 and min(d[0], d[1]) < .04: p.role = 'rail'; p.opt['planks'] = 1; grain(p, 'x')

# ---- tables with a cloth
def runner(p, drop, nx, ny, R, inner=.075):
    """The petrol cloth: a gold hem below, a gold line round the top, the season's prints on the hanging sides."""
    d, lo, hi = size(p); z = lo[2] + d[2] * .50; k = []
    for i in range(nx): x = lo[0] + d[0] * (i + .5) / nx; k += [((x, lo[1], z), (0, -1, 0), (0, 0, 1), R), ((x, hi[1], z), (0, 1, 0), (0, 0, 1), R)]
    for i in range(ny): y = lo[1] + d[1] * (i + .5) / ny; k += [((lo[0], y, z), (-1, 0, 0), (0, 0, 1), R), ((hi[0], y, z), (1, 0, 0), (0, 0, 1), R)]
    p.role = 'petrol'; e = [prints(k), hem(.020)]
    if inner: e.append(frame_line(lo, hi, inner))
    p.opt.update(season=True, own=True, pipe=999, extra=e)
def hem(w):
    """A gold band along the cloth's lower border (it may hang unevenly: measured from its real edge)."""
    def f(c, pos, nrm, pid, ao, px, col, bend):
        if abs(c.N[2]) > .8: return col, bend
        s = c.piece; mine = set(c.part.polys); d = np.full(col.shape[:2], 9.)
        for (a, b), q in s.edges.items():
            if len([i for i in q if i in mine]) == 1 or len(q) == 2 and min(s.n[q[0]][2], s.n[q[1]][2]) < -.8:
                if any(i in mine for i in q) and max(s.pt[a][2], s.pt[b][2]) < c.part.box[1][2] - .05: d = np.minimum(d, seg_dist(pos, s.pt[a], s.pt[b]))
        g = mix(np.broadcast_to(BRASS * .84, col.shape), light_of(BRASS), .6 * np.exp(-((d - w * .45) / (w * .3)) ** 2)); col = mix(col, col * .5, .7 * np.exp(-((d - w * 1.15) / (w * .22)) ** 2)); return mix(col, g, ss(w + px, w - px, d)), bend
    return f
def frame_line(lo, hi, t, w=.007):
    def f(c, pos, nrm, pid, ao, px, col, bend):
        if c.N[2] < .8: return col, bend
        d = np.minimum(np.minimum(pos[..., 0] - lo[0], hi[0] - pos[..., 0]), np.minimum(pos[..., 1] - lo[1], hi[1] - pos[..., 1])) - t; col = mix(col, col * .55, .6 * np.exp(-((np.abs(d) - w * 1.3) / (w * .5)) ** 2)); return mix(col, BRASS * .92, ss(w + px, w - px, np.abs(d))), bend
    return f
def ring_line(m, r, w=.007):
    def f(c, pos, nrm, pid, ao, px, col, bend):
        if c.N[2] < .8: return col, bend
        d = np.hypot(pos[..., 0] - m[0], pos[..., 1] - m[1]) - r; col = mix(col, col * .55, .6 * np.exp(-((np.abs(d) - w * 1.3) / (w * .5)) ** 2)); return mix(col, BRASS * .92, ss(w + px, w - px, np.abs(d))), bend
    return f
def low_table(p, whole):
    d, lo, hi = size(p)
    if 'Sofa' in p.mat and d[2] > .1: runner(p, .25, 4 if d[0] > d[1] else 2, 2 if d[0] > d[1] else 4, .075); return
    if max(d) < .10: p.role = 'brass'; return                             # a pin on a leg
    wood(p, whole)
    if d[2] < .11 and min(d[0], d[1]) > .3 and hi[2] > p.H - .09: p.role = 'slab'
def round_table(p, whole):
    d, lo, hi = size(p)
    if 'Sofa' in p.mat:
        m = lo + d / 2; r = d[0] / 2 - .004; k = [((m[0] + r * math.cos(t), m[1] + r * math.sin(t), lo[2] + d[2] * .5), (math.cos(t), math.sin(t), 0), (0, 0, 1), .085) for t in (math.pi / 6 * (i * 2) for i in range(6))]
        p.role = 'petrol'; p.opt.update(season=True, own=True, pipe=999, extra=[round_prints(m, k), hem(.020), ring_line(m, d[0] / 2 - .10)]); return
    if d[2] > .3: p.role = 'post'; grain(p, 'z')
    elif d[2] < .11 and d[0] > 1: p.role = 'slab'; p.opt['planks'] = 6; grain(p, 'x', 'y')
    else: p.role = 'rail'; p.opt['planks'] = 1
def round_prints(m, k):
    """On a round cloth: laid along the curve."""
    def f(c, pos, nrm, pid, ao, px, col, bend):
        if abs(c.N[2]) > .8: return col, bend
        q = pos - np.array(m); t = np.arctan2(q[..., 1], q[..., 0]); r = .70
        for at, n, up, R in k:
            t0 = math.atan2(n[1], n[0]); a = ((t - t0 + math.pi) % (2 * math.pi) - math.pi) * r; b = pos[..., 2] - at[2]; w = (np.abs(a) < R * 1.4) & (np.abs(b) < R * 1.4)
            if w.any(): g = (snowflake if castle_season() else pumpkin)(col, a, b, R, px); col = np.where(w[..., None], g, col)
        return col, bend
    return f
def castle_season(): import castle; return castle.SEASON

# ---- clocks, hanger, fire wood
def clock(p, whole): p.role = 'rail'; p.opt['planks'] = 1; grain(p, 'x')
def tower_label(s, i):
    if 'Wood' not in s.mat[i]: return ''
    v = s.v[s.polys[i]]; z = s.c[i][2]; x = abs(v[:, 0] - .4555).max(); y = v[:, 1].min()
    if v[:, 2].max() < .22: return 'foot'
    if .58 < v[:, 2].min() and v[:, 2].max() < .74 or 1.68 < v[:, 2].min() and v[:, 2].max() < 1.84 or v[:, 2].min() > 2.33 and (x > .345 or s.n[i][2] > .35): return 'trim'
    return ''
def tower(p, whole):
    d, lo, hi = size(p)
    p.role = {'trim': 'rail', 'foot': 'foot'}.get(p.tag, 'panel'); p.opt['planks'] = 1; grain(p, 'x' if p.tag else 'z', 'z' if p.tag else 'x')
def hanger(p, whole):
    d, lo, hi = size(p)
    if d[2] > 1: p.role = 'post'; grain(p, 'z'); p.opt['planks'] = 1
    else: p.role = 'rail'; p.opt['planks'] = 1
def fire_wood(p, whole): p.role = 'log'; p.opt['planks'] = 1; grain(p, 'x')
def fire_label(s, i): return ''
def holder(p, whole): p.role = 'slate'

# ---- reinforced ones: the same boards in slate steel
def steel(fn):
    M = {'slab': 'steel_top', 'shelf': 'steel_top', 'rail': 'steel', 'frame': 'steel', 'panel': 'steel_dark', 'post': 'steel', 'foot': 'steel_dark', 'raw': 'steel_dark', 'metal': 'brass'}
    def f(p, whole):
        was = p.mat; p.mat = p.mat.replace('Bedroom_Metal_New', 'Wood_Furniture'); p.role = 'panel' if p.role == 'metal' and p.mat != was else p.role
        if p.role == 'panel' and p.mat != was: p.role = guess(p, None, (0, p.H))
        fn(p, whole); p.role = M.get(p.role, p.role); p.opt.pop('planks', None); p.opt.setdefault('extra', [])
        if p.role in ('steel_top', 'steel_dark', 'steel'): p.opt['extra'] = [rivet(corners, .011)]
    return f
def corners(c):
    if min(c.w, c.h) < .10 or c.role in METAL and c.N[2] < -.9: return []
    n = (c.piece.v[c.piece.polys[c.polys[0]]] @ c.N).mean(); t = .032
    return [c.U * (c.u0 + u) + c.V * (c.v0 + v) + c.N * n for u in (t, c.w - t) for v in (t, c.h - t)]

# ---- the reward chests: emerald boards, gold bands
def chest(p, whole):
    if 'Metal' in p.mat: p.role = 'gold'; return
    d, lo, hi = size(p); p.role = 'emerald'; grain(p, 'y' if d[1] > d[0] else 'x'); p.opt['planks'] = 2 if d[2] < .28 else 1
    if .044 < lo[0] and hi[0] < .605 and d[1] > .7 and len(p.polys) > 1 or len(p.polys) == 3 and (abs(lo[1] - .06) < .012 or abs(lo[1] - .80) < .012): p.role = 'raw'   # its inside
# ---- the plain books: one jewel colour each, gold bands and corners, cream pages (the ones with a picture stay)
JEWEL = {'8': hx('#2A4A86'), '9': hx('#A8283C'), '10': hx('#1B6A6E'), '11': hx('#E0A02E'), '12': hx('#8A4A2A'), '13': hx('#1C7558')}
def book(p, whole):
    d, lo, hi = size(p)
    if len(p.polys) < 40: p.role = 'paper'; grain(p, 'z', 'y'); return
    p.role = 'jewel'; p.opt['base'] = JEWEL[p.piece.o.name.split('_')[-1].split('.')[0]]; p.opt['own'] = True; g = BRASS * .92
    def f(c, pos, nrm, pid, ao, px, col, bend):
        x, z = pos[..., 0], pos[..., 2]; inside = np.abs(c.N[1]) > .8 and False; spine = ss(.176, .184, x); col = mix(col, col * .74, spine); col = mix(col, col * .6, np.exp(-((x - .180) / .003) ** 2) * (abs(c.N[1]) > .8))
        for a in (.050, .264): m = ss(.0085 + px, .0085 - px, np.abs(z - a)) * ss(.180, .182, x); col = mix(col, g, m); col = mix(col, light_of(BRASS), .7 * m * np.exp(-((z - a - .002) / .003) ** 2))
        if abs(c.N[1]) > .8:
            k = np.minimum(x - lo[0] + z - lo[2], x - lo[0] + hi[2] - z); col = mix(col, col * .55, .7 * np.exp(-((k - .049) / .003) ** 2)); col = mix(col, g, ss(.046 + px, .046 - px, k))
        return col, bend
    p.opt['extra'] = [f]

KEEP = ('Set1', 'Set2')          # clock faces, hands, the pumpkin on the pendulum: as they are
MODELS = {
    'box': dict(fbx=L + 'Wood_Box.fbx', drop=D + 'Wood_Box_Drop.fbx', label=box_label, roles=box, drop_label=box_drop_label),
    'table': dict(fbx=B + 'Work_Table.fbx', drop=D + 'Work_Table_Drop.fbx', roles=table, sock=.105),
    'bed': dict(fbx=[B + 'Bedroom_Bed.fbx', B + 'Bedroom_Bed_Sheet.fbx', B + 'Bedroom_Bed_Pillow.fbx'], drop=D + 'Bedroom_Bed_Drop.fbx', roles=bed, keep=()),
    'bed_mini': dict(fbx=B + 'Bedroom_Bed_Mini.fbx', roles=bed_mini, keep=()),
    'bed_stool': dict(fbx=B + 'Bedroom_Bed_Stool.fbx', drop=D + 'Bedroom_Bed_Stool_Drop.fbx', roles=bed_stool, sock=.06),
    'coffer': dict(fbx=B + 'Bedroom_Coffer.fbx', drop=D + 'Bedroom_Coffer_Drop.fbx', roles=coffer, sock=.07),
    'long_table': dict(fbx=B + 'Bedroom_Long_Table.fbx', roles=low_table, sock=.08),
    'shelf_01': dict(fbx=L + 'Shelf_01.fbx', drop=D + 'Shelf_01_Drop.fbx', roles=cupboard, sock=.09),
    'wardrobe': dict(fbx='Assets/Models/Lair/Lair_Wardrobe.fbx', roles=wardrobe, name='shelf_01', sock=.09),
    'shelf_03': dict(fbx=B + 'Shelf_03.fbx', drop=D + 'Shelf_03_Drop.fbx', roles=cupboard, sock=.08),
    'rack': dict(fbx=B + 'Bedroom_Stuffs_Shelf.fbx', drop=D + 'Bedroom_Stuffs_Shelf_Drop.fbx', roles=rack, sock=.05),
    'work_chair': dict(fbx=B + 'Work_Table_Chair.fbx', roles=chair, label=seat_label(.285, .345)),
    'basket': dict(fbx=B + 'Candy_Basket.fbx', drop=D + 'Candy_Basket_Drop.fbx', roles=basket, drop_label=basket_label),
    'hang': dict(fbx=B + 'Shelf_Hang.fbx', roles=hang), 'hang_2': dict(fbx=B + 'Shelf_Hang_2.fbx', roles=hang),
    'clock': dict(fbx=B + 'BR_Clock.fbx', drop=D + 'BR_Clock_Drop.fbx', roles=clock),
    'shelf': dict(fbx=L + 'Book_Shelf.fbx', drop=D + 'Book_Shelf_Drop.fbx', roles=shelf, label=shelf_label, drop_label=shelf_label),
    'sofa': dict(fbx=L + 'Livingroom_Sofa_Small.fbx', drop=D + 'Livingroom_Sofa_Small_Drop.fbx', roles=sofa),
    'sofa_two': dict(fbx=L + 'Livingroom_Sofa_Couple.fbx', drop=D + 'Livingroom_Sofa_Couple_Drop.fbx', roles=sofa_two),
    'chair': dict(fbx=L + 'LivingRoom_Chair.fbx', roles=chair, label=seat_label(.40, .475)),
    'stool': dict(fbx=L + 'LivingRoom_Stool.fbx', drop=D + 'LivingRoom_Stool_Drop.fbx', roles=stool, sock=.06),
    'low_table': dict(fbx=L + 'Livingroom_Table.fbx', drop=D + 'Livingroom_Table_Drop.fbx', roles=low_table, sock=.09),
    'low_table_2': dict(fbx=L + 'Livingroom_Table_2.fbx', roles=low_table, sock=.08),
    'low_table_2s': dict(fbx=L + 'Livingroom_Table_2_small.fbx', drop=D + 'Livingroom_Table_2_Drop.fbx', roles=low_table, sock=.08),
    'round_table': dict(fbx=L + 'Livingroom_Table_3.fbx', drop=D + 'Livingroom_Table_3_Drop.fbx', roles=round_table, sock=.05),
    'shelf_02': dict(fbx=L + 'Shelf_02.fbx', drop=D + 'Shelf_02_Drop.fbx', roles=cupboard, sock=.08),
    'tower': dict(fbx=L + 'Clock_Tower.fbx', drop=D + 'Clock_Tower_Drop.fbx', roles=tower, label=tower_label, drop_label=tower_label),
    'hanger': dict(fbx=L + 'Cloth_Hanger_Tree.fbx', roles=hanger),
    'fire_wood': dict(fbx=L + 'Fire_Wood.fbx', roles=fire_wood), 'holder': dict(fbx=L + 'Wood_Holder.fbx', roles=holder),
    'chest': dict(fbx=B + 'Treasure_Chest.fbx', drop=D + 'Treasure_Chest_Drop.fbx', roles=chest), 'chest_anim': dict(fbx=B + 'Treasure_Chest_and_Anims.fbx', roles=chest),
}
for i in range(8, 14): MODELS['book_%d' % i] = dict(fbx=L + 'Bedroom_Book_%d.fbx' % i, roles=book, keep=())
for n, f, was in (('bed', 'Bedroom_Bed_Metal', bed), ('bed_stool', 'Bedroom_Bed_Stool_Metal', bed_stool), ('basket', 'Candy_Basket_Metal', basket), ('coffer', 'Bedroom_Coffer_Metal', coffer), ('shelf_03', 'Shelf_03_Metal', cupboard), ('shelf_01', 'Shelf_01_Metal', cupboard), ('work_chair', 'Work_Table_Chair_Metal', chair),
                  ('table', 'Work_Table_Metal', table), ('shelf', 'Book_Shelf_Metal', shelf), ('low_table_2s', 'Livingroom_Table_2_Metal', low_table), ('low_table', 'Livingroom_Table_Metal', low_table), ('hang', 'Shelf_Hang_Metal', hang), ('hang_2', 'Shelf_Hang_2_Metal', hang)):
    MODELS[n + '_steel'] = dict(fbx=B + f + '.fbx', roles=steel(was), label=MODELS[n].get('label'), name=n, keep=())
GROUPS = {'Bedroom': ['box', 'table', 'bed', 'bed_mini', 'bed_stool', 'coffer', 'work_chair', 'basket', 'clock'], 'Storage': ['long_table', 'shelf_01', 'shelf_03', 'rack', 'hang', 'hang_2'],
          'Livingroom': ['sofa', 'sofa_two', 'chair', 'stool', 'low_table', 'low_table_2', 'low_table_2s', 'round_table'], 'Shelves': ['shelf', 'shelf_02', 'tower', 'hanger', 'fire_wood', 'holder'],
          'Steel': [n for n in MODELS if n.endswith('_steel')], 'Chest': ['chest', 'chest_anim'], 'Books': ['book_%d' % i for i in range(8, 14)],
          'Wardrobe': ['wardrobe']}

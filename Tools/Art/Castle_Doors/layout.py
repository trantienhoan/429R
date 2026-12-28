"""Castle doors: the sizes paint.py and model.py share, and where each picture sits in the one 2048 atlas.
Leaf space: x right, z up, d out towards the room (metres); the leaf's middle is x 0, its planks' front is d 0."""
HW, Z0, Z1 = .5335, .006, 1.907                      # a single leaf: half its width, its foot and top
RW = 1.063                                          # one half of the double door
N = 2048; PAD = 6
JOINTS = {                                          # where the boards meet
    'lucky': [-.5335, -.318, -.106, .106, .318, .5335],
    'forgotten': [-.5335, -.318, -.106, .106, .318, .5335],
    'wc': [-.5335, -.325, -.10, .115, .330, .5335],
    'abyss': [-.5335, -.352, -.175, .005, .185, .360, .5335],
    'royal': [.004, .215, .427, .639, .851, 1.063],
    'plain': [-.5335, -.318, -.106, .106, .318, .5335],
}
WOOD_BOX = {'lucky': (-HW, HW), 'forgotten': (-HW, HW), 'wc': (-HW, HW), 'abyss': (-HW, HW), 'royal': (0, RW), 'plain': (-HW, HW)}
# name: width m, height m, pixels per metre
PATCHES = {('wood_' + k): (b - a, Z1 - Z0, 240 if k == 'plain' else 360) for k, (a, b) in WOOD_BOX.items()}
PATCHES.update({('bare_' + k): (b - a, Z1 - Z0, 150) for k, (a, b) in WOOD_BOX.items() if k != 'plain'})   # the same boards without the ironwork's shadows (broken pieces)
PATCHES.update({
    'strap_green': (1.056, .172, 900), 'strap_slate': (.96, .128, 900), 'strap_iron': (2.02, .130, 660),
    'hinge': (.50, .138, 900), 'lintel': (1.476, .180, 880), 'post': (1.913, .176, 640), 'skull_post': (1.70, .176, 640),
    'foot': (.20, .20, 800), 'horseshoe': (.46, .47, 620), 'coin_clover': (.2, .2, 1240), 'coin_skull': (.2, .2, 1240),
    'lock': (.22, .20, 1100), 'lock_old': (.22, .20, 1100), 'shield': (.42, .47, 640), 'sign': (.46, .17, 1100), 'paper': (.12, .20, 560),
    'stud': (.06, .06, 1300), 'gem': (.09, .09, 1300)})
SW = {}                                             # small colour strips: 48 long (u, plain), 32 across (v, shaded)
SWATCHES = [k + '_' + t for k in ('honey', 'chestnut', 'walnut', 'cherry', 'plain') for t in ('edge', 'side', 'gap')]
SWATCHES += ['pale', 'crack', 'slate_edge', 'slate_side', 'iron_edge', 'iron_side', 'blue_edge', 'blue_side', 'gold_edge', 'gold_side', 'gold_face',
             'tube_steel', 'tube_rust', 'tube_gold', 'tube_old', 'tube_slate', 'knuckle', 'leaf_a', 'leaf_b', 'leaf_edge', 'moon', 'moon_lip',
             'ivory', 'ivory_side', 'carved', 'paper_roll', 'paper_side', 'plum', 'coin_rim', 'amber', 'violet', 'violet_edge', 'dust']
for s in SWATCHES: PATCHES[s] = (64, 32, 1)

def pack():
    """Tries a few orders of laying the pictures out (guillotine cuts) and takes the first that fits."""
    items = [(n, round(w * p), round(h * p)) for n, (w, h, p) in PATCHES.items()]
    for order in (lambda t: (-t[2], -t[1]), lambda t: (-max(t[1], 2 * t[2]), -t[1]), lambda t: (-t[1] * t[2], -t[1]), lambda t: (-max(t[1:]), -min(t[1:]))):
        for fit in (lambda f, W, H: (f[1], min(f[2] - W, f[3] - H)), lambda f, W, H: min(f[2] - W, f[3] - H), lambda f, W, H: f[2] * f[3]):
            for split in (0, 1, 2):
                rect = {}; free = [(0, 0, N, N)]
                for n, w, h in sorted(items, key=order):
                    W, H = w + 2 * PAD, h + 2 * PAD; best = min((f for f in free if f[2] >= W and f[3] >= H), key=lambda f: fit(f, W, H), default=None)
                    if not best: break
                    x, y, fw, fh = best; free.remove(best); rect[n] = (x + PAD, y + PAD, w, h); flat = split == 0 or split == 2 and fw - W < fh - H
                    a, b = ((x + W, y, fw - W, H), (x, y + H, fw, fh - H)) if flat else ((x + W, y, fw - W, fh), (x, y + H, W, fh - H)); free += [r for r in (a, b) if r[2] > 0 and r[3] > 0]
                else: return rect
    raise SystemExit('the pictures do not fit')
RECT = pack()

# ---- where things are on the leaves (paint.py lays their soft shadows, model.py puts them there)
STRAP_Z = (1.655, .262); STRAP_H = .168
SHOE = (-.095, 1.178); SHOE_R = (.215, .118); COIN = (-.095, 1.172); COIN_R = .096
RING = (.325, 1.01)                                  # the ring's hook; the ring hangs under it
HINGE_Z = (1.610, .400)
CHAIN = {'forgotten': ((-.468, 1.300), (.468, 1.300), .225), 'wc': ((-.465, .985), (.470, 1.105), .215), 'abyss': ((-.470, 1.215), (.470, 1.215), .235)}
LOCK = {'forgotten': (.0, 0), 'wc': (.165, -13), 'abyss': (.105, -12)}         # x on the chain, tilt in degrees
SIGN = (.085, 1.335, 1.6)                            # middle, turn
MOON = (.015, 1.625, .098)
ROLL = (-.392, 1.215)
WARN = {'wc': (.0, .285), 'abyss': (.015, .235)}
SHIELD = (0, .640)
DIAG = [((1.030, 1.800), (.120, 1.265)), ((1.030, .125), (.300, .560))]        # the double door's straps, right half (mirrored on the left)
RRING = (.420, 1.195, .118)                          # its rings: middle x, top z, radius
XARM = (.470, 1.865, .470, .045)
CARVE = [((.330, 1.575), -24, .370), ((-.265, .800), 22, .300)]
JAMB = 1.30                                          # the warning on the fixed posts

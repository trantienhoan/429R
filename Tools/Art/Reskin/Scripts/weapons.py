"""Paints the weapons (one look for both themes, as the guide says). -- <name>|all [N]"""
exec(open('K:/WORK_2026/08_04/_claude/reskin_2026-12-25/kit.py').read())
from mathutils.bvhtree import BVHTree
OUT = JOB + 'out/Textures/'; Bd = 'Models/Bedroom_Stuffs/'; We = 'Models/Weapons/'
def ao(o, dist=.4, n=40):
    """How open each vertex is: 1 = free, 0 = deep inside a hollow."""
    if 'ao' in o: return np.array(o['ao'], np.float32)
    me = o.data; bv = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices for p in me.polygons]); D = max(o.dimensions) * dist; rng = np.random.default_rng(1); R = rng.normal(size=(n, 3)); R /= np.linalg.norm(R, axis=1, keepdims=True); out = []
    for v in me.vertices:
        nn = v.normal; h = 0
        for r in R:
            d = Vector(r); d = d if d.dot(nn) > 0 else -d; d = (d + nn * .35).normalized(); hit = bv.ray_cast(v.co + nn * D * .004, d, D); h += 0 if hit[0] is None else 1 - .5 * hit[3] / D
        out.append(1 - h / n)
    o['ao'] = [float(x) for x in out]; return np.array(out, np.float32)
class W: pass
def G(w, lo, mid, hi, f=.55): return ramp(np.clip(w.t, 0, 1), (.08, C(lo)), (.5, C(mid)), (.95, C(hi)))
RED = ('8E1730', 'D42F45', 'F0545F'); GOLD = ('B8730F', 'F0AE2C', 'FFDF7A'); PINE = ('0C3F2E', '177A58', '35A878'); WOOD = ('6B3421', 'A65A33', 'D08A52'); COCOA = ('3A2024', '613839', '8A5550'); BONE = ('A58D78', 'DECDAC', 'F3E6C8'); SLATE = ('1C2236', '343D5A', '5A668C'); PETROL = ('0A3438', '17646A', '2F9296'); STEEL = ('3C486A', '6A7BA6', 'A9B8DC'); BLUE = ('1B4FA8', '2F7BE0', '6FB2FF'); TURQ = ('0E8F92', '1FB8B4', '54DACE')
def wraps(x, a, b, n=5):
    k = (x - a) / (b - a) * n; return S(.10, .02, np.abs(k - np.round(k))) * (x > a) * (x < b)
def sel(c, col, k): return L(c, col, np.asarray(k, np.float32)) if np.asarray(k).dtype != bool else np.where(np.asarray(k)[:, None], col, c)
def bat(w):
    z = w.z; c = G(w, *RED); c = sel(c, G(w, *GOLD), S(.236, .238, z) * S(.268, .266, z)); c = sel(c, G(w, *GOLD), S(.765, .767, z) * S(.800, .798, z)); g = L(G(w, *WOOD), C('4A2A2E'), wraps(z, .045, .236, 5) * .75); c = sel(c, g, (z > .042) & (z < .237)); return c
def sword(w):
    y, z = np.abs(w.y), w.z; hw = np.interp(z, [-.541, -.46, -.05], [0, .056, .056]); c = G(w, *WOOD); grain = S(.10, .02, np.abs((w.y * 55 + .25 * np.sin(z * 11)) % 1 - .5)); c = L(c, C('8A4A2C'), grain * .35)
    lime = S(.0028, .0016, np.abs(w.y - .011 * np.sin((z + .30) * 38)) ) * (z > -.44) * (z < -.12); c = L(c, C('Lime'), lime)
    c = sel(c, L(G(w, *PINE), C('Lime'), S(-.012, -.002, y - hw) * .75), S(-.021, -.019, y - hw)); c = np.where((z > -.075)[:, None], G(w, *GOLD), c)
    return np.where(((z > .012) & (z < .148) & ((y < .0235) | (z > .07)))[:, None], L(G(w, *PINE), C('0A3024'), wraps(z, .012, .148, 5) * .9), c)
def shield(w):
    r = np.hypot(w.y, w.z); back = w.nf[:, 0] < -.3; pl = S(.05, .015, np.abs((w.y / .074 + .5) % 1 - .5) * 1.0); face = L(G(w, *PINE), C('0A3024'), S(.45, .485, np.abs((w.y / .074) % 1 - .5)) * .8); face = L(face, C('35A878'), S(.022, .0, np.abs(r - .165)) * .35)
    wood = L(G(w, *WOOD), C('5A2C22'), S(.45, .485, np.abs((w.y / .074) % 1 - .5)) * .9); c = np.where(back[:, None], wood, face); c = sel(c, G(w, *GOLD), S(.186, .188, r)); a = np.arctan2(w.z, w.y) * 8 / (2 * math.pi); riv = np.hypot((a - np.round(a)) * 2 * math.pi / 8 * .203, r - .203); c = L(c, C('8A5510'), S(.011, .008, riv) * (np.abs(w.nf[:, 0]) > .3)); c = L(c, C('FFE9A0'), S(.006, .003, riv) * (np.abs(w.nf[:, 0]) > .3))
    c = np.where((w.part == w.boss)[:, None], G(w, *GOLD), c); return np.where((w.part == w.grip)[:, None], G(w, *COCOA), c)
def toolhammer(w):
    y, z = w.y, np.abs(w.zz); c = G(w, *WOOD); head = w.mat == 1; hc = G(w, *COCOA); hc = L(hc, G(w, *GOLD), S(.052, .054, z)); hc = L(hc, ramp(w.t, (.1, C('F08C1A')), (.5, C('Amber')), (.95, C('FFE9A0'))), S(.128, .130, z)); c = np.where(head[:, None], hc, c)
    grip = (~head) & (y < .10); c = np.where(grip[:, None], L(G(w, *PINE), C('0A3024'), wraps(y, -.125, .10, 6) * .9), c); c = np.where(((~head) & ((y < -.125) | ((y > .085) & (y < .11))))[:, None], G(w, *GOLD), c); return np.where((((~head) & (y >= .11)))[:, None], G(w, *COCOA), c)
def mallet(w):
    z, y = w.z, np.abs(w.y); head = w.part == w.head; c = L(G(w, *PINE), C('0A3024'), wraps(z, -.06, .16, 6) * .9); c = np.where(((z < -.06) | ((z > .16) & (z < .19)))[:, None], G(w, *GOLD), c); c = np.where((z >= .19)[:, None], G(w, *WOOD), c)
    h = L(G(w, *GOLD), G(w, *RED), S(.040, .038, y)); h = L(h, C('FFF2CB'), S(.0035, .002, np.abs(y - .045))); return np.where(head[:, None], h, c)
def broom(w):
    z = w.z; r = np.hypot(w.x, w.y); c = G(w, *WOOD); c = np.where((z > .97)[:, None], G(w, *PETROL), c); c = sel(c, G(w, *GOLD), ((np.abs(z - .985) < .018) | (np.abs(z - 1.07) < .012)))
    br = ramp(np.clip(.6 * w.t + .4 * S(-.25, .2, z), 0, 1), (.05, C('B8730F')), (.5, C('F0AE2C')), (1, C('FFDF7A'))); br = L(br, C('FFE9A0'), S(-.12, -.25, z) * .6); c = np.where((w.part > 0)[:, None], br, c); return np.where(((w.part == 1) & (z > .20))[:, None], L(G(w, *PETROL), G(w, *GOLD), S(.022, .020, np.abs(z - .31))), c)
def pan(w):
    r = np.hypot(w.y, w.z - .46); inside = r < .135; c = G(w, *SLATE); c = L(c, C('6A78A8'), S(.09, .02, np.hypot(w.y + .04, w.z - .50)) * .35 * inside); lip = (w.part == w.bowl) & (r > .133) & (w.x > .012); c = np.where(lip[:, None], G(w, *GOLD), c); h = w.part == w.han; c = np.where(h[:, None], G(w, *WOOD), c); return np.where((h & (w.z < .035))[:, None], G(w, *GOLD), c)
def boong(w):
    y = w.y; c = G(w, *GOLD); c = L(c, G(w, *RED), S(.145, .155, y)); c = np.where((y > .425)[:, None], G(w, *GOLD), c); c = np.where((y < -.125)[:, None], G(w, *RED), c); c = L(c, C('FF9AA4'), S(.012, .004, np.abs(y - .30)) * .0)
    c = np.where((w.part == 2)[:, None], G(w, *GOLD), c); c = np.where((w.part == 3)[:, None], G(w, *RED), c); return c
def bone(w):
    c = G(w, *BONE); c = L(c, C('8A6E86'), S(.70, .25, w.ao) * .8); b = w.part == 1; c = np.where(b[:, None], G(w, *WOOD), c); return np.where((b & (w.z > .300))[:, None], G(w, *GOLD), c)
def gun(w):
    c = G(w, *BONE); c = L(c, C('8A6E86'), S(.80, .40, w.ao) * .7); barrel = (w.part == 0) & (w.y < -.12) & (np.hypot(w.x + .004, w.z - .148) < .064); c = np.where(barrel[:, None], G(w, '1A1230', '3A2A5A', '6A55A0'), c)
    d = np.hypot((np.abs(w.x + .004) - .043) * 1.0, w.z - .128); so = S(.028, .023, d) * (w.y > .045) * (w.part == 0) * (w.nf[:, 1] > .1); c = L(c, C('Socket'), so); c = L(c, C('Violet'), S(.011, .006, d) * so)
    no = S(.012, .008, np.hypot((w.x + .004) * 1.3, (w.z - .088) * .8)) * (w.y > .085); c = L(c, C('Socket'), no); c = np.where((w.part == 3)[:, None], G(w, *GOLD), c); c = np.where((w.part == 2)[:, None], G(w, *COCOA), c); return np.where(((w.part == 0) & (w.y < -.405) )[:, None], G(w, *GOLD) * .25 + c * .75, c)
def skull(w):
    c = G(w, *BONE); c = L(c, C('8A6E86'), S(.95, .45, w.ao) * .8); a, zz = np.abs(w.y), w.z; d = np.hypot((a - .064) * .92 + (zz - .105) * .12, (zz - .105) * 1.08); f = (w.x > .09) & (w.nf[:, 0] > .05); so = S(.044, .038, d) * f; c = L(c, C('Socket'), so); c = L(c, C('Violet'), S(.018, .010, d) * so)
    no = (S(.018, .015, a + np.maximum(zz - .015, 0) * .28) * (zz < .060) * (zz > .0)) * (w.x > .15); return L(c, C('Socket'), no)
def bus(w):
    x, y, z = w.x, w.y, w.z; c = G(w, *GOLD); side = np.abs(w.nf[:, 1]) > .8; c = np.where((z < .062)[:, None], G(w, *COCOA), c); c = L(c, C('6B3421'), S(.004, .002, np.abs(z - .092)) * (x < .2) * .0)
    glass = side & (((np.abs(y) > .0985) & (np.abs(y) < .1012)) | False) & (z > .131) & (z < .1995) & np.any([(x > a) & (x < b) for a, b in ((-.155, -.090), (-.069, -.006), (.022, .081), (.101, .181))], 0); glass |= (w.nf[:, 0] < -.5) & (x > -.1835) & (z > .118) & (z < .203) & (np.abs(y) < .088); glass |= (w.nf[:, 0] > .7) & (x > .180) & (x < .1912) & (z > .131) & (z < .1995) & (np.abs(y) < .088); gl = ramp(np.clip((z - .10) / .10 + .25 * np.sin((x + z) * 90), 0, 1), (0, C('1F6FD0')), (.6, C('Sky')), (1, C('C9F1FF'))); c = np.where(glass[:, None], gl, c)
    wh = (z < .058) & (np.hypot(np.minimum(np.abs(x - w.wx[0]), np.abs(x - w.wx[1])), z - .029) < .034) & (np.abs(y) > .06); c = np.where(wh[:, None], G(w, *SLATE), c); hub = np.hypot(np.minimum(np.abs(x - w.wx[0]), np.abs(x - w.wx[1])), z - .029) < .014; c = np.where((wh & hub)[:, None], G(w, *GOLD), c)
    bowl = w.part == 2; c = np.where(bowl[:, None], G(w, *RED), c); ch = (x > .10) & (z > .2125) & (w.part == 0) & (np.hypot((x - .160) - np.clip(z - .23, 0, .2) * .30, y) < .062) & ~((w.nf[:, 2] > .97) & (z < .225)); c = np.where(ch[:, None], G(w, *RED), c); return np.where((ch & (z > .315))[:, None], G(w, *GOLD), c)
def flip(w):
    sole = (w.fz < .0145) & ~((w.nf[:, 2] > -.2) & (np.abs(w.nf[:, 2]) < .8) & (w.z > .0145)); c = np.where(sole[:, None], G(w, *TURQ), G(w, *RED)); c = L(c, C('FFF2CB'), S(.0030, .0015, np.abs(w.z - .0125)) * (~sole)); foot = sole & (w.nf[:, 2] > .8); return L(c, C('B6F5EC'), S(.0, .02, -(np.hypot(w.x * 1.35, w.y - .012) - .072)) * .35 * foot)
def bow(w):
    z = np.abs(w.z); c = G(w, *PINE); c = L(c, C('Lime'), S(.55, .95, w.t) * .35 * (z > .12)); c = np.where((z > .455)[:, None], G(w, *GOLD), c); c = np.where((z < .105)[:, None], G(w, *GOLD), c); return np.where((z < .072)[:, None], L(G(w, *COCOA), C('2A1418'), wraps(w.z, -.072, .072, 6) * .8), c)
def arrow(w):
    y = w.y; c = ramp(w.t, (0, C('SLATE' if False else '343D5A')), (1, C('8A98C4'))); tip = w.part == 0; c = np.where(tip[:, None], ramp(np.clip(-y / .13, 0, 1), (0, C('FFFFFF')), (.5, C('A8F0FF')), (1, C('Sky'))), c); c = np.where((w.part == 2)[:, None], ramp(w.t, (0, C('Sky')), (1, C('D6F8FF'))), c); return np.where(((w.part == 1) & (y > -.16))[:, None], G(w, *GOLD), c)
def pillow(w):
    lo, hi = w.P.min(0), w.P.max(0); m = (lo + hi) / 2; h = (hi - lo) / 2; d = (w.P - m) / h; c = G(w, *BLUE); edge = np.maximum(np.abs(d[:, 0]), np.abs(d[:, 1])); u, v = d[:, 0] * h[0] / .085, d[:, 1] * h[1] / .085; gx, gy = u - np.round(u), v - np.round(v); od = ((np.round(u) + np.round(v)) % 2 == 0); star = S(.17, .13, np.abs(gx) ** .6 + np.abs(gy) ** .6 - .42); c = L(c, C('Gold'), star * od * (np.abs(w.nf[:, 2]) > .35) * (edge < .86)); return np.where((np.abs(w.P[:, 2] - m[2]) < .020)[:, None] & (edge > .80)[:, None], G(w, *GOLD), c)
def elon(w):
    old = w.old; l = old.mean(1); red = (old[:, 0] > .45) & (old[:, 1] < .3); white = l > .93; glass = (l < .035) & (w.part == 1); dark = l < .22; lines = (l > .56) & (l < .9) & (w.nf[:, 2] > .8)
    c = G(w, '25304E', '46578A', '7F93C8'); c = np.where(dark[:, None], G(w, '10162A', '232B47', '3D4872'), c); c = np.where(glass[:, None], ramp(np.clip((w.z - .13) / .09 + .22 * np.sin((w.x * 1.2 + w.y) * 26), 0, 1), (0, C('1B63C8')), (.55, C('Sky')), (1, C('D6F5FF'))), c)
    c = np.where((lines & (w.part < 3))[:, None], G(w, '2F7BE0', '44C7F7', 'A8F0FF'), c); c = np.where(red[:, None], C('Danger'), c); c = np.where(white[:, None], C('Core'), c); sp = np.array([k in range(3, 39) and k not in (5, 11, 14, 20, 23, 29, 32, 38) for k in range(41)]); c = np.where(sp[w.part][:, None], G(w, *GOLD), c)
    pipe = w.part == 39; c = np.where(pipe[:, None], G(w, '10162A', '2A3560', '5468A8'), c); c = np.where((pipe & (w.z > .245))[:, None], G(w, *GOLD), c); return np.where((((w.part == 0) | (w.part == 1)) & (w.x < -.24) & (w.z > .128) & (np.abs(w.y) < .05) & (np.hypot(w.x + .285, w.y) < .034))[:, None], G(w, *GOLD), c)
def rangehammer(w):
    a = (w.z - w.y) / 2 ** .5; p_ = np.abs((w.z + w.y) / 2 ** .5); head = w.mat == 0; c = L(G(w, *PINE), C('0A3024'), wraps(a, -.075, .11, 7) * .9); c = np.where(((a < -.080) | (a > .112))[:, None], G(w, *GOLD), c); h = L(G(w, *GOLD), G(w, *RED), S(.036, .034, p_)); h = L(h, C('FFF2CB'), S(.0032, .0018, np.abs(p_ - .040))); return np.where(head[:, None], h, c)
def snowball(w):
    h = (w.z - w.z.min()) / np.ptp(w.z) if len(w.z) > 1 else w.z * 0 + .5; return ramp(np.clip(.5 * w.t + .5 * h, 0, 1), (.05, C('6E6FB8')), (.35, C('A9B8EA')), (.65, C('Ice')), (1, C('Frost')))
def bowlball(w):
    h = (w.z - w.lo[2]) / (w.hi[2] - w.lo[2]); c = ramp(np.clip(.55 * w.t + .45 * h, 0, 1), (.05, C('1B2F78')), (.35, C('4C74D8')), (.65, C('B9CDF8')), (1, C('Frost'))); return L(c, C('Socket'), S(.7, .3, w.ao) * .95)
JOBS = {  # name: (fbx, mesh names, painter, extra)
    'Baseball_Bat': (We + 'Weapon_Baseball_Bat.fbx', None, bat), 'Wooden_Sword': (We + 'Weapon_Wooden_Sword.fbx', None, sword), 'Wooden_Shield': (We + 'Weapon_Wooden_Shield.fbx', None, shield), 'Tool_Hammer': (Bd + 'Tool_Hammer.fbx', None, toolhammer), 'Whack_Mallet': ('Models/Bonus/Whack/Whack_Mallet.fbx', None, mallet), 'Broom': (Bd + 'Broom.fbx', None, broom), 'Frying_Pan': (We + 'Weapon_Frying_Pan.fbx', None, pan), 'Boong_Hammer': (Bd + 'Boong_E031.fbx', None, boong), 'Boong_Bone': (Bd + 'Boong_Bone.fbx', None, bone), 'Skull_Gun': (Bd + 'Boong_Bone_Gun.fbx', None, gun), 'Skull_Bullet': ('Models/Livingroom_Stuffs/Skull_2.fbx', None, skull), 'Bus_Boong': (Bd + 'Boong_V01.fbx', None, bus), 'Flip_Flops': (Bd + 'flip_flop.fbx', None, flip), 'Flip_Flops_2': (Bd + 'flip_flop2.L.fbx', None, flip), 'Magic_Bow': (We + 'Magic_Bow.fbx', None, bow), 'Light_Arrow': (We + 'Light_Arrow.fbx', None, arrow), 'Elon_Boong': (Bd + 'Elon_Boong.fbx', None, elon), 'Range_Hammer': ('Prefabs/Bonus/Slime_Field/Range_Hammer.asset', None, rangehammer), 'Snowball': ('Themes/Christmas/Models/Snowball_Plain.fbx', None, snowball), 'Bowling_Ball': ('Models/PlayGround/pumpkin_bowling.fbx', None, bowlball), 'Pillow': (Bd + 'Bedroom_Bed_Pillow.fbx', None, pillow)}
def ctx(b, obs):
    w = W(); w.P = b.P; w.x, w.y, w.z = b.P.T; w.zz = w.z; w.nf = b.nf; w.ns = b.ns; w.part = b.part; w.mat = np.zeros(b.n, int); w.ao = np.ones(b.n, np.float32)
    for k, o in enumerate(obs):
        q = b.ob == k; mi = np.array([p.material_index for p in o.data.polygons]); w.mat[q] = mi[b.fa[q]]; A_ = ao(o); fv = np.array([A_[list(p.vertices)].mean() for p in o.data.polygons]); co = np.array([v.co for v in o.data.vertices], np.float32)
        me = o.data; vi = [list(p.vertices) for p in me.polygons]; mx = max(len(v) for v in vi); I = np.array([v + [v[-1]] * (mx - len(v)) for v in vi]); F = b.fa[q]; X = co[I[F]]; d = 1 / (np.linalg.norm(X - b.P[q][:, None], axis=2) ** 2 + 1e-7); w.ao[q] = (d * A_[I[F]]).sum(1) / d.sum(1)
    w.fz = np.zeros(b.n, np.float32)
    for k, o in enumerate(obs): q = b.ob == k; w.fz[q] = np.array([max(o.data.vertices[v].co.z for v in p.vertices) for p in o.data.polygons], np.float32)[b.fa[q]]
    w.t = np.clip(b.tone(.6) * (.55 + .45 * w.ao) , 0, 1); lo = [np.ptp(b.P[b.part == k], 0) if (b.part == k).any() else None for k in range(b.part.max() + 1)]
    return w
def second_uv(obs, layer='Reskin'):
    """A second UV layer with a clear patch for every part. The original layer stays first and untouched."""
    [x.select_set(False) for x in bpy.context.scene.objects]
    for o in obs:
        me = o.data; me.uv_layers[0].active_render = True; n = me.uv_layers.new(name=layer); me.uv_layers.active = n; o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=.012, area_weight=.0); bpy.ops.object.mode_set(mode='OBJECT')
    for o in obs: o.data.uv_layers.active = o.data.uv_layers[0]
def run(name, N=1024, force=False):
    fbx, nm, fn = JOBS[name]; obs = load_asset(fbx) if fbx.endswith('.asset') else load(fbx, nm)
    def paint(b):
        w = ctx(b, obs); w.lo = np.min([np.array([v.co for v in o.data.vertices]).min(0) for o in obs], 0); w.hi = np.max([np.array([v.co for v in o.data.vertices]).max(0) for o in obs], 0)
        if name == 'Elon_Boong':
            im = tex('Images/Elon_Boong.png'); a_ = np.empty(1024 * 1024 * 4, np.float32); im.pixels.foreach_get(a_); a_ = a_.reshape(1024, 1024, 4); uvp = (b.uvpx * 1024).astype(int) if hasattr(b, 'uvpx') else np.zeros((b.n, 2), int); w.old = a_[uvp[:, 1], uvp[:, 0], :3]
        nparts = [(k, b.P[b.part == k]) for k in range(int(max(loose_parts(o.data).max() for o in obs)) + 1)]
        if name == 'Wooden_Shield': w.boss, w.grip = 1, 2
        if name == 'Whack_Mallet': w.head = 1
        if name == 'Frying_Pan': w.han, w.bowl = 0, 2
        if name == 'Bus_Boong': w.glassy = .0985; w.wx = (-.118, .128)
        return fn(w)
    # can the original UVs hold these colours? paint twice, with the faces drawn in opposite order, and compare
    b1 = Bake(obs, 1024); layer = None; force = force or b1.n < 500; c1 = paint(b1) if not force else None
    # colour conflict: for every face, colour at its middle vs. the texture there
    img = np.zeros((1024, 1024, 3), np.float32); img[b1.mask] = 0 if force else c1; bad = tot = 0
    for k, o in enumerate([] if force else obs):
        me = o.data; ul = me.uv_layers[0].data; cen = np.array([p.center for p in me.polygons], np.float32); f = Bake.__new__(Bake); f.P = cen; f.nf = np.array([p.normal for p in me.polygons], np.float32); f.ns = f.nf; f.fa = np.arange(len(cen)); f.ob = np.full(len(cen), k); f.n = len(cen); f.part = loose_parts(me); f.obs = obs; cc = paint(f)
        for p in me.polygons:
            u = np.mean([ul[l].uv for l in p.loop_indices], 0) % 1; q = img[min(1023, int(u[1] * 1024)), min(1023, int(u[0] * 1024))]; ar = p.area; tot += ar; bad += ar * (np.abs(q - cc[p.index]).max() > .22)
    share = bad / max(tot, 1e-9); need = name != 'Elon_Boong'
    print(f'## {name}: faces showing a wrong colour on the original UVs {"-" if force else format(share, ".0%")}, texels {b1.n} of 1M -> ' + ('second UV layer' if need else 'original UVs'))
    if need:
        second_uv(obs)
        layer = 'Reskin'; b = Bake(obs, N, layer); c = paint(b)
    else: b = Bake(obs, N) if N != 1024 else b1; c = paint(b)
    b.image('W_' + name, c, f'{OUT}W_{name}.png', grow=8); return obs, layer
if __name__ == '__main__' and '--' in sys.argv and not globals().get('NO_RUN'):
    A_ = sys.argv[sys.argv.index('--') + 1:]; bpy.ops.wm.read_factory_settings(use_empty=True); stage(); names = list(JOBS) if A_[0] == 'all' else A_[0].split(','); i = 0
    VIEW = {'Skull_Gun': [(100, 15), (-60, 15)], 'Skull_Bullet': [(65, 5), (130, 10)], 'Wooden_Shield': [(75, 5), (-100, 10)], 'Wooden_Sword': [(80, 5), (-100, 5)], 'Frying_Pan': [(70, 10), (-100, 10)], 'Bus_Boong': [(-35, 20), (150, 20)], 'Flip_Flops': [(25, 40), (190, 35)], 'Flip_Flops_2': [(25, 40), (190, 35)], 'Magic_Bow': [(80, 5), (-100, 5)]}
    for nme in names:
        obs, layer = run(nme); m = material('W_' + nme, tex(f'{OUT}W_{nme}.png'), layer=layer)
        lo = np.min([np.array([v.co for v in o.data.vertices]).min(0) for o in obs], 0); hi = np.max([np.array([v.co for v in o.data.vertices]).max(0) for o in obs], 0); ce = Vector((lo + hi) / 2); s = 1 / max(hi - lo)
        for az, el in VIEW.get(nme, [(50, 15), (-130, 15)]):
            for o in obs:
                n = place(o, m, (0, 0, 0)); n.matrix_world = Matrix.Translation((i % 6 * 1.15, 0, -(i // 6) * 1.15)) @ Matrix.Rotation(math.radians(el), 4, 'X') @ Matrix.Rotation(math.radians(-az), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-ce)
            i += 1
        for o in obs: o.hide_render = True
    rows = (i + 5) // 6; Wd = 6 * 1.15; H = rows * 1.15; shot(f'{JOB}shots/w_{A_[1] if len(A_) > 1 else "all"}.jpg', (Wd / 2 - .575, 0, -H / 2 + .575), max(Wd, H), 0, 0, (1800, int(1800 * H / Wd)))

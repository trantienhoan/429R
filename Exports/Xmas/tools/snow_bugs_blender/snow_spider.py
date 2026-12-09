# Snowball spider (Christmas 2026-12-08), on the pumpkin spider's UVs (part classes as in spider_pumpkin_paint/paint.py).
# Headless on Assets/Blender/Spider_Enemy_NEW.blend, never saves the .blend. Writes:
#   TEST (default): this folder; APPLY (env SNOW_APPLY=1): Assets/Themes/Christmas/Textures/Bugs/
#   Spider_Enemy_Pumpkin_Color_Xmas / _Normal_Xmas (snow look), Spider_Enemy_Pumpkin_Green_Color_Xmas / _Green_Normal_Xmas
import bpy, os, math
import numpy as np
exec(open(r"K:/Repository/429R/.claude/skills/blender-429r/scripts/uvpaint.py", encoding="utf-8").read())
JOB = os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(JOB, "snow_common.py"), encoding="utf-8").read())
APPLY = os.environ.get("SNOW_APPLY") == "1"
OUT = r"K:/Repository/429R/Assets/Themes/Christmas/Textures/Bugs" if APPLY else JOB
# Optional (2026-12-09, the red mini bosses): SNOW_ONLY = one model version to paint for (Spider_Smol_3 has its own UV
# layout: the shared texture puts its snow edge on a straight mesh edge), SNOW_OUT = folder, SNOW_LOOKS = "green" etc.,
# SNOW_PREFIX = file name start (Spider_Enemy_Pumpkin_V3 for model 3's own textures).
OUT = os.environ.get("SNOW_OUT") or OUT
LOG = []
def log(*a): LOG.append(" ".join(str(x) for x in a)); print(*a)

img = bpy.data.images["Spider_Enemy_Base_Color"]
W, H = img.size
objs = [bpy.data.objects[n] for n in ("Spider_Smol_3", "Spider_Smol_2", "Spider_Smol")]
if os.environ.get("SNOW_ONLY"):
    objs = [bpy.data.objects[os.environ["SNOW_ONLY"]]]
lay = bake_layout(objs, W, H)
arm = bpy.data.objects["Spider_Armature"]
LEGB = [b.name for b in arm.data.bones if "_Up_0" in b.name]
BI = {n: i for i, n in enumerate(LEGB)}
HEADS = np.array([tuple(arm.data.bones[n].head_local) for n in LEGB], np.float32)
TAILS = np.array([tuple(arm.data.bones[n].tail_local) for n in LEGB], np.float32)
EYES = np.array([tuple(arm.data.bones[b.name].head_local) for b in arm.data.bones if b.name.startswith("Eye_")], np.float32)
BODY, HEAD, EYE, FANG, LEG0 = 1, 2, 3, 4, 10
def part_of(g):
    if g in BI: return LEG0 + BI[g]
    if g.startswith("Eye"): return EYE
    if g.startswith("Jaw") or g.startswith("Antent"): return FANG
    if g in ("Head", "Neck"): return HEAD
    return BODY
part = np.zeros((H, W), np.int32)
for k, ob in enumerate(objs):
    gname = {g.index: g.name for g in ob.vertex_groups}
    codes = np.ones(len(ob.data.polygons), np.int32)
    for p in ob.data.polygons:
        acc = {}
        for vi in p.vertices:
            for g in ob.data.vertices[vi].groups:
                acc[g.group] = acc.get(g.group, 0.0) + g.weight
        if acc:
            codes[p.index] = part_of(gname[max(acc, key=acc.get)])
    sel = lay.mask & (lay.obj == k)
    part[sel] = codes[lay.face[sel]]

# The Halloween pumpkin texture: the eyes keep its colours.
pump = pixels(bpy.data.images.load(r"K:/Repository/429R/Assets/M_Textures/Spider_Smol/Spider_Enemy_Pumpkin_Color.png", check_existing=True))

def paint(look):
    col = pump.copy()
    height = np.zeros((H, W), np.float32)
    # ---- the back body: a ribbed ball, rim + icicles, holly sprig on the stem
    m = part == BODY
    P = lay.pos[m]
    mn, mx = P.min(0), P.max(0)
    c = (mn + mx) / 2; c[0] = 0.0
    D = P - c
    R = np.linalg.norm(D, axis=1) + 1e-6
    d = D / R[:, None]
    h = (P[:, 2] - mn[2]) / (mx[2] - mn[2])
    phi = np.arctan2(D[:, 0], -D[:, 1])
    rib = 0.5 + 0.5 * np.cos(10 * phi)
    groove = (1 - rib) ** 7
    r0 = float(np.median(np.linalg.norm(D[:, :2], axis=1)))
    span = mx[2] - mn[2]
    up = np.clip(0.55 * h + 0.45 * (0.5 + 0.5 * d[:, 2]), 0, 1)
    arc = np.abs(phi) * r0
    if look == "snow":
        rim = mn[2] + span * (0.47 + 0.025 * np.cos(5 * phi) + 0.012 * np.cos(13 * phi))
        ice = (0.034 * r0 / 0.2, 0.016 * r0 / 0.2, 0.025 * r0 / 0.2, 0.075 * r0 / 0.2)
    else:
        rim = mn[2] + span * (0.79 + 0.025 * np.cos(6 * phi) + 0.012 * np.cos(11 * phi))
        ice = (0.034 * r0 / 0.2, 0.016 * r0 / 0.2, 0.025 * r0 / 0.2, 0.075 * r0 / 0.2)
    below = rim - P[:, 2]
    base, hgt, nice = shell(P, up, groove, look, below, arc, ice)
    # The stem: a twig stub, with a holly sprig round it.
    ang_up = np.arccos(np.clip(d[:, 2], -1, 1))
    top = d[:, 2] > 0.5
    Q = np.stack([D[:, 0], D[:, 1]], 1).astype(np.float32)
    hc, ha, hh = holly(Q, r0)
    ha = ha * top
    base = L(base, hc, ha)
    hgt = np.where(ha > 0, hh, hgt)
    stub = S(0.075, 0.05, ang_up)
    base = L(base, TWIG, stub)
    hgt = hgt + stub * 0.6
    col[m, :3] = base
    height[m] = hgt
    log(f"{look}: body r0 {r0:.3f} span {span:.3f}, icicle texels {nice}, holly texels {int((ha > 0).sum())}")
    # ---- head: snow (or green with a frosty top), coal sockets, a coal mouth
    m = part == HEAD
    P = lay.pos[m]; N = lay.nrm[m]
    mn, mx = P.min(0), P.max(0)
    hh_ = (P[:, 2] - mn[2]) / (mx[2] - mn[2])
    base, hgt = frost_cap(P, np.clip(0.6 * hh_ + 0.4 * (0.5 + 0.5 * N[:, 2]), 0, 1), look)
    ed = np.min(np.linalg.norm(P[:, None, :] - EYES[None, :, :], axis=2), axis=1)
    sock = S(0.020, 0.008, ed)
    base = L(base, COAL, sock * 0.92)
    front_low = S(0.3, 0.8, -N[:, 1]) * S(0.45, 0.2, hh_)
    base = L(base, COAL2, front_low * 0.85)
    col[m, :3] = base
    height[m] = hgt * (1 - sock) - sock * 0.5
    # ---- eyes: the Halloween colours (already in col)
    # ---- fangs: icicles
    m = part == FANG
    P = lay.pos[m]
    col[m, :3] = ice_fang(S(0.19, 0.148, P[:, 2]))
    # ---- legs: candy canes, icy thorns
    m = part >= LEG0
    P = lay.pos[m]
    bi = part[m] - LEG0
    names = np.array(LEGB)[bi]
    base, hgt, t, r = candy_cane(P, HEADS[bi], TAILS[bi], names, pitch=0.032)
    thorn = S(0.016, 0.032, r)
    base = L(base, ICE_HI, thorn * 0.9)
    col[m, :3] = base
    height[m] = hgt
    return col, height

looks = {lk: paint(lk) for lk in os.environ.get("SNOW_LOOKS", "snow,green").split(",")}
for name, code in (("body", BODY), ("head", HEAD), ("eyes", EYE), ("fangs", FANG)):
    log(f"{name}: {int((part == code).sum())} texels")
log(f"legs: {int((part >= LEG0).sum())} texels")
finish_and_write(lay, W, H, looks, OUT, os.environ.get("SNOW_PREFIX") or "Spider_Enemy_Pumpkin", log)
open(os.path.join(JOB, "spider_log.txt"), "w", encoding="utf-8").write("\n".join(LOG))

# Snowball bee (Christmas 2026-12-08), on the pumpkin bee's UVs (part classes as in bee_pumpkin_paint/paint.py).
# Headless on Assets/Blender/Bee_Enemy_NEW.blend, never saves the .blend. Writes:
#   TEST (default): this folder; APPLY (env SNOW_APPLY=1): Assets/Themes/Christmas/Textures/Bugs/
#   Bee_Enemy_Pumpkin_Color_Xmas / _Normal_Xmas (snow), Bee_Enemy_Pumpkin_Green_Color_Xmas / _Green_Normal_Xmas
# Abdomen: snow with two candy-red bands, an icy underside with icicles (green look: green under a snow cap, red bands);
# thorax: snow fluff (green fluff with a snowy top); stinger: an icicle; wings: frost; head snow with coal sockets;
# candy-cane legs and antennae; ice jaws. The red eyes stay.
import bpy, os, math
import numpy as np
exec(open(r"K:/Repository/429R/.claude/skills/blender-429r/scripts/uvpaint.py", encoding="utf-8").read())
JOB = os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(JOB, "snow_common.py"), encoding="utf-8").read())
APPLY = os.environ.get("SNOW_APPLY") == "1"
OUT = r"K:/Repository/429R/Assets/Themes/Christmas/Textures/Bugs" if APPLY else JOB
LOG = []
def log(*a): LOG.append(" ".join(str(x) for x in a)); print(*a)

img = bpy.data.images["Bee_Enemy_Base_Color"]
W, H = img.size
objs = [bpy.data.objects[n] for n in ("bee_smol_3", "bee_smol_2", "bee_smol")]
lay = bake_layout(objs, W, H)
arm = bpy.data.objects["bee_smol_armature"]
BN = {b.name for b in arm.data.bones}
LIMBS = [b.name for b in arm.data.bones if ("_Up_0" in b.name or b.name.startswith("Anten_"))]
LI = {n: i for i, n in enumerate(LIMBS)}
HEADS = np.array([tuple(arm.data.bones[n].head_local) for n in LIMBS], np.float32)
TAILS = np.array([tuple(arm.data.bones[n].tail_local) for n in LIMBS], np.float32)
EYEB = np.array([tuple((arm.data.bones[b].head_local + arm.data.bones[b].tail_local) / 2) for b in BN if b.startswith("Eye_")], np.float32)
HEAD, BUTT, THORAX, STING, FANG, WING, LIMB0 = 1, 2, 3, 4, 5, 6, 10
def part_of(g):
    if "_Wing_" in g: return WING
    if g in LI: return LIMB0 + LI[g]
    if g.startswith("Jaw"): return FANG
    if g in ("Butt", "Butt1"): return BUTT
    if g == "Butt2": return STING
    if g == "Spine": return THORAX
    return HEAD
part = np.zeros((H, W), np.int32)
for k, ob in enumerate(objs):
    gname = {g.index: g.name for g in ob.vertex_groups}
    codes = np.full(len(ob.data.polygons), HEAD, np.int32)
    for p in ob.data.polygons:
        acc = {}
        for vi in p.vertices:
            for g in ob.data.vertices[vi].groups:
                acc[g.group] = acc.get(g.group, 0.0) + g.weight
        if acc:
            codes[p.index] = part_of(gname[max(acc, key=acc.get)])
    sel = lay.mask & (lay.obj == k)
    part[sel] = codes[lay.face[sel]]

old = pixels(img)
pump = pixels(bpy.data.images.load(r"K:/Repository/429R/Assets/M_Textures/Bee_Smol/Bee_Enemy_Pumpkin_Color.png", check_existing=True))
AX0 = np.array(tuple(arm.data.bones["Butt"].head_local), np.float32)
AX1 = np.array(tuple(arm.data.bones["Butt1"].tail_local), np.float32)

eye = (part == HEAD) & lay.mask
ed = np.full((H, W), 9.0, np.float32)
idx = np.nonzero(eye)
ed[idx] = np.min(np.linalg.norm(lay.pos[idx][:, None, :] - EYEB[None, :, :], axis=2), axis=1)
eye = eye & (ed < 0.04) & (old[..., 0] > 0.45) & (old[..., 0] > old[..., 1] * 1.4)
log(f"eye texels {int(eye.sum())}")

def paint(look):
    col = pump.copy()
    height = np.zeros((H, W), np.float32)
    # ---- abdomen
    m = part == BUTT
    P = lay.pos[m]
    ax = AX1 - AX0
    axn = ax / np.linalg.norm(ax)
    sa = np.clip(((P - AX0) @ ax) / float(ax @ ax), 0, 1)
    rad = P - (AX0 + sa[:, None] * ax)
    side = np.cross(axn, np.array([0, 0, 1], np.float32)); side /= np.linalg.norm(side)
    upv = np.cross(side, axn)
    theta = np.arctan2(np.abs(rad @ side), rad @ upv)
    rr = float(np.median(np.linalg.norm(rad, axis=1)))
    rib = 0.5 + 0.5 * np.cos(12 * theta)
    groove = (1 - rib) ** 7
    up = np.clip(1 - theta / np.pi, 0, 1)
    if look == "snow":
        rim_th = 0.60 * np.pi + 0.06 * np.cos(sa * 19)
    else:
        rim_th = 0.12 * np.pi + 0.04 * np.cos(sa * 17)
    below = (theta - rim_th) * rr
    arc = sa * float(np.linalg.norm(ax))
    base, hgt, nice = shell(P, up, groove, look, below, arc, (0.020, 0.010, 0.010, 0.026))
    band = np.zeros_like(sa)
    for c0 in (0.38, 0.66):
        band = np.maximum(band, S(0.075, 0.045, np.abs(sa - c0)))
    edge_line = np.zeros_like(sa)
    for c0 in (0.38, 0.66):
        edge_line = np.maximum(edge_line, S(0.012, 0.0, np.abs(np.abs(sa - c0) - 0.06)))
    on = (below < 0) if look == "snow" else (below > 0)
    red = L(RED_DK, RED, S(0.0, 1.0, up)) * (1 + 0.03 * (vnoise(mirror(P), 200) - 0.5))[:, None]
    base = np.where(on[:, None], L(base, red, band), base)
    base = np.where(on[:, None], L(base, CANE_WHITE, edge_line * (look == "green") * 0.8), base)
    hgt = hgt - band * on * 0.12
    col[m, :3] = base
    height[m] = hgt
    log(f"{look}: abdomen icicle texels {nice}, radius {rr:.3f}")
    # ---- stinger: an icicle
    m = part == STING
    P = lay.pos[m]
    bh_ = np.array(tuple(arm.data.bones["Butt2"].head_local), np.float32)
    bt_ = np.array(tuple(arm.data.bones["Butt2"].tail_local), np.float32)
    st = np.clip(((P - bh_) @ (bt_ - bh_)) / float((bt_ - bh_) @ (bt_ - bh_)), 0, 1)
    col[m, :3] = ice_fang(st)
    # ---- thorax: snow fluff (green fluff under a snowy top)
    m = part == THORAX
    P = lay.pos[m]; N = lay.nrm[m]
    fuzz = (vnoise(mirror(P), 900) - 0.5) * 2
    up = np.clip(0.5 + 0.5 * N[:, 2], 0, 1)
    base, hgt = frost_cap(P, up, look, at=0.90)
    base *= (1 + 0.07 * fuzz)[:, None]
    col[m, :3] = np.clip(base, 0, 1)
    height[m] = hgt + 0.15 * fuzz
    # ---- wings: frost, veins from the root
    m = part == WING
    P = lay.pos[m]
    root = np.array([0.075, -0.052, 0.293], np.float32)
    q = mirror(P) - root
    dist = np.linalg.norm(q, axis=1)
    ang = np.arctan2(q[:, 1], q[:, 0])
    vein = np.exp(-((np.sin(ang * 9)) ** 2) * 40) * S(0.02, 0.06, dist)
    base = L(C("#D9E9F7"), C("#F6FBFF"), S(0.05, 0.35, dist))
    base = L(base, C("#8FB5DC"), vein * 0.5)
    col[m, :3] = base
    # ---- head: snow (green with a frosty top), coal sockets
    m = (part == HEAD) & ~eye
    P = lay.pos[m]; N = lay.nrm[m]
    up = np.clip(0.6 * S(0.18, 0.34, P[:, 2]) + 0.4 * (0.5 + 0.5 * N[:, 2]), 0, 1)
    base, hgt = frost_cap(P, up, look, at=0.82 if look == "green" else 0.70)
    sock = S(0.042, 0.030, ed[m])
    base = L(base, COAL, sock * 0.9)
    col[m, :3] = base
    height[m] = hgt * (1 - sock) - sock * 0.5
    # ---- jaws: ice
    m = part == FANG
    P = lay.pos[m]
    col[m, :3] = ice_fang(S(0.19, 0.162, P[:, 2]))
    # ---- legs and antennae: candy canes
    m = part >= LIMB0
    P = lay.pos[m]
    bi = part[m] - LIMB0
    names = np.array(LIMBS)[bi]
    ant = np.char.find(names, "Anten_") >= 0
    base, hgt, t, r = candy_cane(P, HEADS[bi], TAILS[bi], names, pitch=0.022, last_tags=("_Up_04", "Anten_04"))
    base = L(base, ICE_HI, S(0.012, 0.026, r) * (~ant) * 0.8)
    col[m, :3] = base
    height[m] = hgt
    return col, height

looks = {lk: paint(lk) for lk in ("snow", "green")}
for name, code in (("head", HEAD), ("abdomen", BUTT), ("thorax", THORAX), ("stinger", STING), ("wings", WING), ("jaws", FANG)):
    log(f"{name}: {int((part == code).sum())} texels")
log(f"legs + antennae: {int((part >= LIMB0).sum())} texels")
finish_and_write(lay, W, H, looks, OUT, "Bee_Enemy_Pumpkin", log)
open(os.path.join(JOB, "bee_log.txt"), "w", encoding="utf-8").write("\n".join(LOG))

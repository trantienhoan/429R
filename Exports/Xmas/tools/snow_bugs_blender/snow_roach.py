# Snowball cockroach (Christmas 2026-12-08), on the pumpkin cockroach's UVs (part classes as in
# roach_pumpkin_paint/paint.py). Headless on Assets/Blender/Cockroach_Enemy_NEW.blend, never saves the .blend. Writes:
#   TEST (default): this folder; APPLY (env SNOW_APPLY=1): Assets/Themes/Christmas/Textures/Bugs/
#   Cockroach_Enemy_Pumpkin_Color_Xmas / _Normal_Xmas (snow), Cockroach_Enemy_Pumpkin_Green_Color_Xmas / _Green_Normal_Xmas
# The wing lids are snow with blue lengthwise grooves and an icicle fringe along their lower edge (green look: green lids
# under a snow cap); the abdomen is snow (green); hind wings frost; head snow with coal sockets; candy-cane legs and
# antennae; ice jaws. The eyes keep their colours.
import bpy, os, math
import numpy as np
exec(open(r"K:/Repository/429R/.claude/skills/blender-429r/scripts/uvpaint.py", encoding="utf-8").read())
JOB = os.path.dirname(os.path.abspath(__file__))
exec(open(os.path.join(JOB, "snow_common.py"), encoding="utf-8").read())
APPLY = os.environ.get("SNOW_APPLY") == "1"
OUT = r"K:/Repository/429R/Assets/Themes/Christmas/Textures/Bugs" if APPLY else JOB
LOG = []
def log(*a): LOG.append(" ".join(str(x) for x in a)); print(*a)

img = bpy.data.images["Cockroach_Enemy_Atlas"]
W, H = img.size
objs = [bpy.data.objects[n] for n in ("Cockroach_Smol_2", "Cockroach_Smol", "Cockroach_Smol_3")]
lay = bake_layout(objs, W, H)
arm = bpy.data.objects["Cockroach_Smol_Armature"]
BN = {b.name for b in arm.data.bones}
LIMBS = [b.name for b in arm.data.bones if ("_Up_0" in b.name or b.name.startswith("Anten_"))]
LI = {n: i for i, n in enumerate(LIMBS)}
HEADS = np.array([tuple(arm.data.bones[n].head_local) for n in LIMBS], np.float32)
TAILS = np.array([tuple(arm.data.bones[n].tail_local) for n in LIMBS], np.float32)
EYEB = np.array([tuple((arm.data.bones[b].head_local + arm.data.bones[b].tail_local) / 2) for b in BN if b.startswith("Eye_")], np.float32)
HEAD, BUTT, LID, WING, FANG, LIMB0 = 1, 2, 3, 4, 5, 10
def part_of(g):
    if g not in LI and g.endswith(".001") and g[:-4] in LI: g = g[:-4]   # the back legs (.001) have bones of their own
    if g in LI: return LIMB0 + LI[g]
    if g.startswith("wing_lid"): return LID
    if g.startswith("wing"): return WING
    if g.startswith("Jaw"): return FANG
    if g == "Butt": return BUTT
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

# Leg texels are shared by many leg faces (mirror halves, middle and hind legs, the three variants), and some hind-leg
# segments squeeze a whole segment onto a small piece of a middle leg's island. Painted from the middle leg, that small
# piece's stripes got stretched over the hind segment: solid red. So on leg texels the most stretched face (largest 3D
# area per UV area) decides the position; faces with more room just show the stripes closer together.
def dominant_group(ob, bm, f, dl, gname):
    acc = {}
    for v in f.verts:
        for gi, w in v[dl].items():
            acc[gi] = acc.get(gi, 0.0) + w
    return gname[max(acc, key=acc.get)] if acc else ""
ratio = {}
for ob in objs:
    bm, owned = mesh_of(ob)
    dl = bm.verts.layers.deform.active
    uvl = bm.loops.layers.uv.active
    gname = {g.index: g.name for g in ob.vertex_groups}
    for f in bm.faces:
        g = dominant_group(ob, bm, f, dl, gname)
        if part_of(g) < LIMB0: continue
        uv = [l[uvl].uv for l in f.loops]
        ua = 0.5 * abs(sum(uv[i].x * uv[i - 1].y - uv[i - 1].x * uv[i].y for i in range(len(uv))))
        ratio[(ob.name, f.index)] = f.calc_area() / max(ua, 1e-12)
    done(bm, owned)
edges = np.quantile(np.array(list(ratio.values())), np.linspace(0, 1, 9))
edges[-1] += 1
limb_pos = np.zeros((H, W, 3), np.float32); limb_has = np.zeros((H, W), bool)
for b in range(8):
    lo, hi = edges[b], edges[b + 1]
    lb = bake_layout(objs, W, H, lambda ob, bm, f: lo <= ratio.get((ob.name, f.index), -1) < hi)
    limb_pos[lb.mask] = lb.pos[lb.mask]; limb_has |= lb.mask
sel = (part >= LIMB0) & limb_has
moved = int((np.linalg.norm(limb_pos[sel] - lay.pos[sel], axis=1) > 0.01).sum())
lay.pos[sel] = limb_pos[sel]
log(f"leg texels now painted from their most stretched face: {int(sel.sum())} ({moved} moved > 1 cm)")

old = pixels(img)
pump =pixels(bpy.data.images.load(r"K:/Repository/429R/Assets/M_Textures/Cockroach_Smol/Cockroach_Enemy_Pumpkin_Color.png", check_existing=True))
def axis_z(y): return 0.191 - 0.151 * (y - 0.071)

# Eyes, as found for the pumpkin paint: head texels round the eye bones that were bright in the old atlas.
eye = (part == HEAD) & lay.mask
ed = np.full((H, W), 9.0, np.float32)
idx = np.nonzero(eye)
ed[idx] = np.min(np.linalg.norm(lay.pos[idx][:, None, :] - EYEB[None, :, :], axis=2), axis=1)
lum = old[..., 0] * 0.6 + old[..., 1] * 0.4
eye = eye & (ed < 0.035) & (old[..., 0] > 0.55) & (lum > 0.40)
log(f"eye texels {int(eye.sum())}")

# The lids' outer edge: per slice along y, the largest angle from the top that lid texels reach.
ml = part == LID
Pl = lay.pos[ml]
th_l = np.arctan2(np.abs(Pl[:, 0]), Pl[:, 2] - axis_z(Pl[:, 1]))
ybins = np.linspace(Pl[:, 1].min(), Pl[:, 1].max(), 41)
yi = np.clip(np.digitize(Pl[:, 1], ybins) - 1, 0, 39)
th_max = np.array([np.percentile(th_l[yi == b], 99.5) if (yi == b).any() else 0.0 for b in range(40)], np.float32)
th_max = np.convolve(np.pad(th_max, 2, mode="edge"), np.ones(5) / 5, "valid").astype(np.float32)
rad_l = float(np.median(np.linalg.norm(np.stack([Pl[:, 0], Pl[:, 2] - axis_z(Pl[:, 1])], 1), axis=1)))
log(f"lid edge angle {np.degrees(th_max.min()):.0f}..{np.degrees(th_max.max()):.0f} deg, radius {rad_l:.3f}")

def paint(look):
    col = pump.copy()
    height = np.zeros((H, W), np.float32)
    for code in (LID, BUTT):
        m = part == code
        P = lay.pos[m]; N = lay.nrm[m]
        za = axis_z(P[:, 1])
        out = np.stack([P[:, 0], np.zeros(len(P)), P[:, 2] - za], 1)
        out /= np.linalg.norm(out, axis=1, keepdims=True) + 1e-6
        theta = np.arctan2(np.abs(P[:, 0]), P[:, 2] - za)
        rib = 0.5 + 0.5 * np.cos(12 * theta)
        groove = (1 - rib) ** 7
        up = np.clip(1 - theta / np.pi, 0, 1)
        if code == LID:
            yb = np.clip(np.digitize(P[:, 1], ybins) - 1, 0, 39)
            edge = th_max[yb]
            if look == "snow":
                rim_th = edge - 0.30 + 0.04 * np.cos(P[:, 1] * 90)
            else:
                rim_th = 0.45 + 0.05 * np.cos(P[:, 1] * 70)       # a narrow snow strip along the top: the green stays green
            below = (theta - rim_th) * rad_l
            arc = P[:, 1] - ybins[0]
            base, hgt, nice = shell(P, up, groove, look, below, arc, (0.022, 0.011, 0.012, 0.030))
            seam = S(0.006, 0.002, np.abs(P[:, 0]))
            base = L(base, SNOW_GROOVE if look == "snow" else GREEN_GROOVE, seam * 0.7)
            hgt = hgt - seam * 0.6
            inner = np.einsum('ij,ij->i', N, out) < -0.15           # the lid's underside: frosty ice
            under = L(C("#CFE2F3"), C("#EAF4FC"), S(0.0, 1.0, 0.5 + 0.5 * np.cos(9 * theta)))
            base = np.where(inner[:, None], under, base)
            hgt = np.where(inner, 0.0, hgt)
            log(f"{look}: lid icicle texels {nice}")
        else:
            if look == "snow":
                base, hgt = snow_surface(P, up, groove)
                base = L(base, PACKED, S(0.55 * np.pi, 0.9 * np.pi, theta) * 0.6)
            else:
                base, hgt = green_surface(P, up, groove)
        col[m, :3] = base
        height[m] = hgt
    # hind wings: frost
    m = part == WING
    P = lay.pos[m]
    along = S(0.04, 0.38, P[:, 1])
    vein = np.exp(-((np.sin(np.abs(P[:, 0]) * 140 + P[:, 1] * 30)) ** 2) * 18)
    base = L(C("#DDEBF7"), C("#F5FAFF"), along)
    base = L(base, C("#9DBEDF"), vein * 0.45)
    col[m, :3] = base
    # head: snow (green with a frosty top), coal sockets
    m = (part == HEAD) & ~eye
    P = lay.pos[m]; N = lay.nrm[m]
    up = np.clip(0.6 * S(0.08, 0.26, P[:, 2]) + 0.4 * (0.5 + 0.5 * N[:, 2]), 0, 1)
    base, hgt = frost_cap(P, up, look, at=0.85 if look == "green" else 0.70)
    sock = S(0.034, 0.022, ed[m])
    base = L(base, COAL, sock * 0.9)
    col[m, :3] = base
    height[m] = hgt * (1 - sock) - sock * 0.5
    # jaws: ice
    m = part == FANG
    P = lay.pos[m]
    col[m, :3] = ice_fang(S(-0.105, -0.15, P[:, 1]))
    # legs and antennae: candy canes
    m = part >= LIMB0
    P = lay.pos[m]
    # The nearest limb bone, not the vertex group: Smol_3 (it wins the shared texels) weights its hind legs to the
    # middle legs' groups although they sit 9 cm further back, which turned their stripes into solid red.
    dists = []
    for j in range(len(LIMBS)):
        A_, B_ = HEADS[j], TAILS[j]
        AB_ = B_ - A_
        tj = np.clip(((P - A_) @ AB_) / float(AB_ @ AB_), 0, 1)
        dists.append(np.linalg.norm(P - (A_ + tj[:, None] * AB_), axis=1))
    bi = np.argmin(np.stack(dists, 1), 1)
    log(f"{look}: limb texels moved to a nearer bone {int((bi != part[m] - LIMB0).sum())}")
    names = np.array(LIMBS)[bi]
    ant = np.char.find(names, "Anten_") >= 0
    base, hgt, t, r = candy_cane(P, HEADS[bi], TAILS[bi], names, pitch=0.026, last_tags=("_Up_04", "Anten_05"))
    base = L(base, ICE_HI, S(0.012, 0.026, r) * (~ant) * 0.8)
    # Hip plates weighted to a leg bone but sitting off it (behind its head or > 3 cm away): body underside, not cane.
    AB = TAILS[bi] - HEADS[bi]
    t_raw = np.einsum('ij,ij->i', P - HEADS[bi], AB) / np.maximum(np.einsum('ij,ij->i', AB, AB), 1e-9)
    far = (t_raw < -0.05) | (r > 0.03)
    # The thick first segments (coxae): their UVs are cut into small pieces shared by several legs, so spiral stripes
    # turned whole faces solid red. White snow-candy with one red ring at the knee instead.
    hip = np.char.find(names, "_Up_01") >= 0
    ring = S(0.80, 0.88, t) * S(1.0, 0.95, t)
    coxa = L(L(CANE_WHITE, SNOW_LO, S(0.0, 0.8, 1 - t) * 0.35), RED, ring)
    base = np.where(hip[:, None], coxa, base)
    hgt = np.where(hip, 0.12 * ring, hgt)
    under, uh = (snow_surface if look == "snow" else green_surface)(P, np.full(len(P), 0.2, np.float32), np.zeros(len(P), np.float32))
    if look == "snow":
        under = L(under, PACKED, 0.5)
    base = np.where(far[:, None], under, base)
    hgt = np.where(far, uh, hgt)
    log(f"{look}: hip texels off their leg bone {int(far.sum())}")
    col[m, :3] = base
    height[m] = hgt
    return col, height

looks = {lk: paint(lk) for lk in ("snow", "green")}
for name, code in (("head", HEAD), ("butt", BUTT), ("lids", LID), ("wings", WING), ("jaws", FANG)):
    log(f"{name}: {int((part == code).sum())} texels")
log(f"legs + antennae: {int((part >= LIMB0).sum())} texels")
finish_and_write(lay, W, H, looks, OUT, "Cockroach_Enemy_Pumpkin", log)
open(os.path.join(JOB, "roach_log.txt"), "w", encoding="utf-8").write("\n".join(LOG))

# Headless, never saves: renders one bug (env BUG = spider / roach / bee) with the test snow textures from this folder
# (or env SNOW_SRC), both looks, into one sheet (<bug>_sheet.png; composed in Blender: this PC's Pillow can't read
# Blender 5.3 PNGs). The roach gets a 4th view with its lids open (Alert).
import bpy, os, math
import numpy as np
from mathutils import Vector
D = os.path.dirname(os.path.abspath(__file__))
SRC = os.environ.get("SNOW_SRC", D)
sc = bpy.context.scene
BUG = os.environ.get("BUG", "spider")
CFG = {
    "spider": dict(arm="Spider_Armature", mesh="Spider_Smol", act="Spider_Idle", frame=15, target=(0, 0.18, 0.25), dist=1.45,
                   col=("Spider_Enemy_Base_Color", "Spider_Enemy_Atlas"), nrm="Spider_Enemy_Normal", tex="Spider_Enemy_Pumpkin",
                   glow="Spider_Smol/Spider_Enemy_Pumpkin_Glow.png"),
    "roach": dict(arm="Cockroach_Smol_Armature", mesh="Cockroach_Smol", act="Cockroach_Idle.001", frame=30, target=(0, 0.10, 0.18),
                  dist=1.25, col=("Cockroach_Enemy_Atlas",), nrm="Cockroach_Enemy_Normal", tex="Cockroach_Enemy_Pumpkin",
                  glow="Cockroach_Smol/Cockroach_Enemy_Pumpkin_Glow.png", extra=("Cockroach_Alert.001", 300, (0.9, -0.6, 0.8))),
    "bee": dict(arm="bee_smol_armature", mesh="bee_smol", act="Bee_Fly_2", frame=None, target=(0, 0.05, 0.25), dist=1.25,
                col=("Bee_Enemy_Base_Color",), nrm="Bee_Enemy_Normal", tex="Bee_Enemy_Pumpkin", glow="Bee_Smol/Bee_Enemy_Pumpkin_Glow.png"),
}[BUG]
arm = bpy.data.objects[CFG["arm"]]
sp = bpy.data.objects[CFG["mesh"]]
for ob in bpy.data.objects:
    if ob.type == 'MESH' and ob != sp: ob.hide_render = True
for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
    try:
        sc.render.engine = eng; break
    except TypeError:
        pass
sc.view_settings.view_transform = 'Standard'
sc.render.image_settings.file_format = 'PNG'
RX, RY = 640, 520
sc.render.resolution_x, sc.render.resolution_y = RX, RY
w = bpy.data.worlds.new("_claude_world"); sc.world = w
try: w.use_nodes = True
except Exception: pass
w.node_tree.nodes.get("Background").inputs[0].default_value = (0.13, 0.14, 0.17, 1)
for name, energy, rot in (("_k", 3.0, (50, 0, -35)), ("_f", 1.0, (60, 0, 150))):
    ld = bpy.data.lights.new(name, 'SUN'); ld.energy = energy
    lo = bpy.data.objects.new(name, ld); sc.collection.objects.link(lo); lo.rotation_euler = [math.radians(a) for a in rot]
fme = bpy.data.meshes.new("_floor"); fme.from_pydata([(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)], [], [(0, 1, 2, 3)])
fmat = bpy.data.materials.new("_floor_mat")
try: fmat.use_nodes = True
except Exception: pass
next(n for n in fmat.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs["Base Color"].default_value = (0.25, 0.26, 0.29, 1)
fme.materials.append(fmat)
sc.collection.objects.link(bpy.data.objects.new("_floor", fme))
cd = bpy.data.cameras.new("_cam"); cd.lens = 50; cd.clip_start = 0.01
cam = bpy.data.objects.new("_cam", cd); sc.collection.objects.link(cam); sc.camera = cam
ad = arm.animation_data; ad.use_nla = False
def use(act_name, frame):
    act = bpy.data.actions.get(act_name) or next(a for a in bpy.data.actions if a.name.startswith(act_name))
    ad.action = act
    try:
        if len(act.slots): ad.action_slot = act.slots[0]
    except AttributeError:
        pass
    sc.frame_set(int(act.frame_range[0]) + 10 if frame is None else frame)
use(CFG["act"], CFG["frame"])
target = Vector(CFG["target"])
VIEWS = [(0.85, -1.0, 0.6), (0, -1, 0.35), (-0.7, 1.0, 0.6)]
mat = sp.active_material
nt = mat.node_tree
bsdf = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
col_node = nrm_node = None
for n in nt.nodes:
    if n.type == 'TEX_IMAGE' and n.image:
        if n.image.name.startswith(CFG["col"]): col_node = n
        elif n.image.name.startswith(CFG["nrm"]): nrm_node = n
gt = nt.nodes.new("ShaderNodeTexImage")
gt.image = bpy.data.images.load(r"K:/Repository/429R/Assets/M_Textures/" + CFG["glow"])
nt.links.new(gt.outputs["Color"], bsdf.inputs["Emission Color"])
bsdf.inputs["Emission Strength"].default_value = 1.0
rows = []
for tag in ("", "_Green"):
    col_node.image = bpy.data.images.load(os.path.join(SRC, f"{CFG['tex']}{tag}_Color_Xmas.png"), check_existing=False)
    im = bpy.data.images.load(os.path.join(SRC, f"{CFG['tex']}{tag}_Normal_Xmas.png"), check_existing=False)
    im.colorspace_settings.name = 'Non-Color'
    if nrm_node: nrm_node.image = im
    row = []
    shots = [(None, d) for d in VIEWS] + ([("extra", CFG["extra"][2])] if "extra" in CFG else [])
    for i, (kind, dvec) in enumerate(shots):
        use(*(CFG["extra"][:2] if kind else (CFG["act"], CFG["frame"])))
        cam.location = target + Vector(dvec).normalized() * CFG["dist"]
        cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
        p = os.path.join(D, f"_tmp_{i}.png"); sc.render.filepath = p
        bpy.ops.render.render(write_still=True)
        ri = bpy.data.images.load(p, check_existing=False)
        row.append(np.array(ri.pixels[:], np.float32).reshape(RY, RX, 4)); bpy.data.images.remove(ri)
    rows.append(np.concatenate(row, 1))
full = np.concatenate(rows[::-1], 0)
out = bpy.data.images.new("_sheet", full.shape[1], full.shape[0]); out.pixels = full.ravel().tolist()
out.filepath_raw = os.path.join(D, os.environ.get("SNOW_SHEET", BUG + "_sheet.png")); out.file_format = 'PNG'; out.save()
for i in range(4):
    try: os.remove(os.path.join(D, f"_tmp_{i}.png"))
    except OSError: pass
print("SHEET", out.filepath_raw, "normal node", bool(nrm_node))

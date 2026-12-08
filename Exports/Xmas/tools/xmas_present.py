"""Christmas present box (user, 2026-12-08: "change all the candy wood box to [the] empty_box thing but use new x-mas
presents box model, use the same flying to Player's face function"; Christmas theme only, the candy box only).

Builds in an EMPTY Blender, with xmas_models.py's helpers and palette:
- Present_Box.fbx, one mesh per look (LOOKS below; the rooftop gift pile's 5 paper + ribbon pairs, user 2026-12-08:
  "add random colors like the rooftop gifts"): "Present_Box" (red + gold, the theme's own look), "Present_Box_Green",
  "_Blue", "_Gold", "_White". The base, the lid and the bow together, the wood box's size (0.572 x 0.481 x 0.572 in
  its own numbers, bottom at 0, as Wood_Box.fbx; the bow stands above). Two parts: paper and cream (first), ribbon and
  bow (second), so each of the wood box's two material slots draws one part.
- Present_Box_Pieces.fbx: TWO pieces per look, like the paper boxes' drops (user, 2026-12-08: "them boxes x-mas break
  and drop like lego, check Empty_Box model. Let them be top and down part"): "Present_Piece_001" = the lid with its
  bow (it rides on the wood box's lid panel, Wood_Box_Drop.001) and "Present_Piece_006" = the open base (on the bottom
  panel, .006); "Present_Piece_Green_001" ... per look. Unity's menu switches the other 16 wood pieces off at Christmas.
In the game, ThemeRandomLook picks a look per box, and the pieces take their box's look.
Previews: Exports/Xmas/Pictures/blender/present_box.png (red), present_looks.png (all 5), present_box_top.png,
present_pieces.png (the two put together), present_pieces_open.png (the lid lifted), present_pieces_looks.png.

  blender -b --factory-startup --python Exports/Xmas/tools/xmas_present.py [-- --no-export] [--no-render]
  blender -b --factory-startup --python Exports/Xmas/tools/xmas_present.py -- --add-box-parts

THE BOX IS THE USER'S (2026-12-08: the bow "I want to edit it in blender"; the box "I can fix the box, set it up in
blender for me. Same place with the bow"): Exports/Xmas/Present_Box.blend, collection "Edit me":
  Present_Base  the bottom piece: an open box
  Present_Lid   the top piece: open underneath
  Present_Bow   on the lid (the top piece takes it along)
World space = the box's own: bottom middle at the origin, front = -Y, the lid top at z = BOW_SEAT (0.485).
Colours by material: Present_Paper faces get the look's paper colour, Present_Ribbon its ribbon colour, Present_Inside
cream (any other material: paper on the base and lid, ribbon on the bow). Modifiers are applied; smooth shading and
sharp edges are kept. This script only READS the file. --add-box-parts adds Present_Base and Present_Lid once (the
shapes below, after a backup) and saves it; it refuses if they're there. A missing object falls back to the built-in
shape.

Then, on Halloween, in Unity: Tools > 429 Game > Theme > Christmas Setup > 9 Present Boxes.
Colours: LOOKS and INSIDE below (palette swatch names from xmas_models.py). The first look is the theme's own.
"""
import datetime
import math
import os
import shutil
import sys

import bmesh
import bpy
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "xmas_models.py")

# xmas_models.py's helpers and palette, without running its main() (which opens and saves Xmas_Models.blend).
_code = open(SRC, encoding="utf-8").read().rstrip()
assert _code.endswith("main()"), "xmas_models.py should end with main()"
_code = _code[: -len("main()")]
_argv = sys.argv
sys.argv = [sys.argv[0]]  # its argument parsing must not see ours
exec(compile(_code, SRC, "exec"), globals())
sys.argv = _argv
_MY_ARGS = _argv[_argv.index("--") + 1:] if "--" in _argv else []
EXPORT = "--no-export" not in _MY_ARGS  # --no-export: previews only
RENDER = "--no-render" not in _MY_ARGS
ADD_BOX_PARTS = "--add-box-parts" in _MY_ARGS

# name suffix, paper, ribbon (the rooftop gifts' pairs, GIFTS in xmas_models.py). The first is the theme row's look.
LOOKS = [
    ("", "RED", "GOLD"),
    ("_Green", "GREEN", "RED"),
    ("_Blue", "BLUE", "SILVER"),
    ("_Gold", "GOLD", "RED"),
    ("_White", "WHITE", "GREEN"),
]
INSIDE = "CREAM"

# The wood box (Unity numbers, its own space: bottom centre at 0).
W = 0.5717248          # width and depth
H = 0.48054594         # height
LID = 0.08             # the lid's height
INSET = 0.008          # the base is this much narrower than the lid on each side
WALL = 0.012           # the cardboard's thickness (the base and lid are open boxes)
BAND = 0.07            # ribbon width
PROUD = 0.004          # the ribbon stands this far off the paper
BOW = 0.22             # the built-in bow's width
BOW_SEAT = H + PROUD   # the lid's top with its ribbon: the bow sits here
Z_RANGE = (0.0, 0.60)  # the palette's dark-to-light runs over this height (box and pieces alike)

# The two pieces: the wood piece each rides on (Wood_Box_Drop.NNN) and that piece's place (Unity, in Wood_Box_Drop).
TOP_PIECE = ("001", (0.017412288, 0.46211985, 0.039657243))     # the wood lid panel: the lid and the bow
BOTTOM_PIECE = ("006", (0.017412296, 0.018458167, -0.03965754))  # the wood bottom panel: the base

SHOW_BOX = Vector((0.0, 0.0, 0.0))     # where the boxes stand in the scene (Blender; one look per 0.8 m along +x)
SHOW_PIECES = Vector((0.0, 1.4, 0.0))   # and the pieces, put together (one look per 0.8 m along +x)
SHOW_STEP = Vector((0.8, 0.0, 0.0))

BOX_BLEND = REPO + "/Exports/Xmas/Present_Box.blend"
BACKUPS = "K:/WORK_2026/08_04/_claude/xmas_present_2026-12-08/backups"
EDIT_COLLECTION = "Edit me"
PART_OBJECTS = {"base": "Present_Base", "lid": "Present_Lid", "bow": "Present_Bow"}
DEFAULT_ROLE = {"base": "paper", "lid": "paper", "bow": "ribbon"}
ROLES = ["paper", "ribbon", "inside"]
ROLE_MATERIALS = {  # the .blend's materials: name, colour in Blender (the red look's)
    "paper": ("Present_Paper", (0.62, 0.03, 0.04, 1.0)),
    "ribbon": ("Present_Ribbon", (0.95, 0.66, 0.14, 1.0)),
    "inside": ("Present_Inside", (0.92, 0.80, 0.62, 1.0)),
}
# The built-in shapes are built with these swatches standing for the roles.
ROLE_SW = {"paper": "RED", "ribbon": "GOLD", "inside": "CREAM"}
SW_ROLE = {swi(sw): role for role, sw in ROLE_SW.items()}


def B2U(v):
    """Blender point/direction -> Unity numbers (the inverse of U2B)."""
    return Vector((-v.x, v.z, -v.y))


def ribbon_material():
    """A second palette material, so the ribbon and bow are their own part (submesh) in Unity."""
    mat = bpy.data.materials.get("Xmas_Palette_Ribbon")
    if mat is None:
        mat = palette_material().copy()
        mat.name = "Xmas_Palette_Ribbon"
    return mat


def split_ribbon_slot(ob, first_ribbon_face):
    """The ribbon and bow (every face from first_ribbon_face on: add_parts puts them last) go to the second slot."""
    me = ob.data
    me.materials.append(ribbon_material())
    n = 0
    for p in me.polygons:
        if p.index >= first_ribbon_face:
            p.material_index = 1
            n += 1
    print("RIBBON FACES", ob.name, n, "of", len(me.polygons))


# ------------------------------------------------------------------------------------------------ the built-in shapes
def open_cup(bm, y_closed, y_open, half, wall, sw_out, sw_in):
    """A square open box (Unity numbers): closed at y_closed, open at y_open, walls `wall` thick. Paper outside and on
    the rim, cardboard inside. Watertight, so its normals point out."""
    d = 1.0 if y_open > y_closed else -1.0
    inner = half - wall
    corners = ((-1, -1), (1, -1), (1, 1), (-1, 1))

    def ring(h, y):
        return [bm.verts.new(U2B(sx * h, y, sz * h)) for sx, sz in corners]

    oc, oo = ring(half, y_closed), ring(half, y_open)
    io, ic = ring(inner, y_open), ring(inner, y_closed + d * wall)
    L = layer(bm)
    made = []

    def face(vs, sw):
        f = bm.faces.new(vs)
        f[L] = swi(sw)
        made.append(f)

    face(oc, sw_out)
    for i in range(4):
        j = (i + 1) % 4
        face((oc[i], oc[j], oo[j], oo[i]), sw_out)  # outside
        face((oo[i], oo[j], io[j], io[i]), sw_out)  # the rim
        face((io[i], io[j], ic[j], ic[i]), sw_in)   # inside
    face(ic, sw_in)
    bmesh.ops.recalc_face_normals(bm, faces=made)


def ribbon_sides(bm, y0, y1, half, sw):
    """The ribbon down the four sides of a box `half` wide, from y0 to y1: thin strips on the outside only."""
    h, mid, off = y1 - y0, (y0 + y1) / 2, half + PROUD / 2
    for s in (-1, 1):
        ubox(bm, (0, mid, s * off), (BAND, h, PROUD), sw)
        ubox(bm, (s * off, mid, 0), (PROUD, h, BAND), sw)


def coded_base(bm):
    body = W / 2 - INSET
    open_cup(bm, 0.0, H - LID, body, WALL, ROLE_SW["paper"], ROLE_SW["inside"])
    ribbon_sides(bm, 0.0, H - LID, body, ROLE_SW["ribbon"])


def coded_lid(bm):
    open_cup(bm, H, H - LID, W / 2, WALL, ROLE_SW["paper"], ROLE_SW["inside"])
    ribbon_sides(bm, H - LID, H, W / 2, ROLE_SW["ribbon"])
    for size in ((BAND, PROUD, W + 2 * PROUD), (W + 2 * PROUD, PROUD, BAND)):  # the cross on top
        ubox(bm, (0, H + PROUD / 2, 0), size, ROLE_SW["ribbon"])


def coded_bow(bm):
    for yaw in (0, 90):
        bow(bm, (0, BOW_SEAT + 0.29 * BOW, 0), BOW, ROLE_SW["ribbon"], yaw=yaw)


CODED = {"base": coded_base, "lid": coded_lid, "bow": coded_bow}


# ------------------------------------------------------------------------------------------------ parts
# A part = (verts in Blender space, faces as vertex index lists, smooth per face, sharp edges as index pairs,
#           role per face: "paper" / "ribbon" / "inside").
def coded_part(kind):
    bm = new_bm()
    CODED[kind](bm)
    bm.verts.index_update()
    L = layer(bm)
    part = ([v.co.copy() for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces],
            [f.smooth for f in bm.faces], [(e.verts[0].index, e.verts[1].index) for e in bm.edges if not e.smooth],
            [SW_ROLE.get(f[L], DEFAULT_ROLE[kind]) for f in bm.faces])
    bm.free()
    return part


def role_of(mat, kind):
    name = (mat.name if mat is not None else "").lower()
    for role in ("ribbon", "inside", "paper"):
        if role in name:
            return role
    return DEFAULT_ROLE[kind]


def load_user_parts():
    """Present_Box.blend's Present_Base / _Lid / _Bow (modifiers applied, world space = the box's space), by kind.
    Read only: the file is never saved here."""
    found = {}
    if not os.path.exists(BOX_BLEND):
        print("USER BOX: no", BOX_BLEND, "(the built-in shapes)")
        return found
    want = set(PART_OBJECTS.values())
    with bpy.data.libraries.load(BOX_BLEND, link=False) as (src, dst):
        dst.objects = [n for n in src.objects if n in want]
    for ob in dst.objects:
        if ob is None or ob.type != "MESH":
            continue
        kind = next(k for k, n in PART_OBJECTS.items() if n == ob.name)
        bpy.context.scene.collection.objects.link(ob)
        bpy.context.view_layer.update()
        ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = ev.to_mesh()
        mw = ob.matrix_world.copy()
        slots = [s.material for s in ob.material_slots]
        verts = [mw @ v.co for v in me.vertices]
        faces = [list(p.vertices) for p in me.polygons]
        smooth = [p.use_smooth for p in me.polygons]
        sharp_attr = me.attributes.get("sharp_edge")
        sharp = [tuple(e.vertices) for e in me.edges if sharp_attr is not None and sharp_attr.data[e.index].value]
        roles = [role_of(slots[p.material_index] if p.material_index < len(slots) else None, kind) for p in me.polygons]
        ev.to_mesh_clear()
        data = ob.data
        bpy.data.objects.remove(ob)
        if data is not None and data.users == 0:
            bpy.data.meshes.remove(data)
        found[kind] = (verts, faces, smooth, sharp, roles)
        zs = [v.z for v in verts] or [0.0]
        print(f"USER {PART_OBJECTS[kind]}: {len(verts)} verts {len(faces)} faces,",
              {r: roles.count(r) for r in ROLES}, sum(smooth), "smooth,", len(sharp), "sharp, z",
              round(min(zs), 3), "..", round(max(zs), 3))
    return found


def add_parts(bm, parts, offset, look):
    """Adds parts to bm, moved by offset (Blender), coloured by look (role -> swatch): every non-ribbon face first,
    then the ribbon faces. Returns the index of the first ribbon face."""
    L = layer(bm)
    made = [[bm.verts.new(v + offset) for v in part[0]] for part in parts]
    first_ribbon = 0
    for ribbon_pass in (False, True):
        if ribbon_pass:
            first_ribbon = len(bm.faces)
        for (verts, faces, smooth, sharp, roles), mv in zip(parts, made):
            for f, sm, role in zip(faces, smooth, roles):
                if (role == "ribbon") != ribbon_pass:
                    continue
                try:
                    nf = bm.faces.new([mv[i] for i in f])
                except ValueError:  # a doubled face
                    continue
                nf[L] = swi(look[role])
                nf.smooth = sm
    for (verts, faces, smooth, sharp, roles), mv in zip(parts, made):
        for a, b in sharp:
            e = bm.edges.get((mv[a], mv[b]))
            if e is not None:
                e.smooth = False
    loose = [v for v in bm.verts if not v.link_faces]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    return first_ribbon


# ------------------------------------------------------------------------------------------------ the models
def build_box(parts, coll, k, suffix, look):
    bm = new_bm()
    first_ribbon = add_parts(bm, [parts["base"], parts["lid"], parts["bow"]], Vector(), look)
    name = "Present_Box" + suffix
    ob = to_object(bm, name, coll, export_file="Present_Box", export_name=name,
                   location=SHOW_BOX + SHOW_STEP * k, zrange=Z_RANGE)
    bm.free()
    split_ribbon_slot(ob, first_ribbon)
    return ob


def build_pieces(parts, coll, k, suffix, look):
    made = []
    for (nnn, pos), kinds in ((TOP_PIECE, ("lid", "bow")), (BOTTOM_PIECE, ("base",))):
        pivot = U2B(*pos)
        bm = new_bm()
        add_parts(bm, [parts[x] for x in kinds], -pivot, look)
        name = "Present_Piece" + suffix + "_" + nnn
        made.append(to_object(bm, name, coll, export_file="Present_Box_Pieces", export_name=name,
                              location=pivot + SHOW_PIECES + SHOW_STEP * k, zrange=Z_RANGE))
        bm.free()
    return made


def report_bounds(ob):
    pts = [B2U(Vector(c)) for c in ob.bound_box]
    lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    print("BOUNDS", ob.name, tuple(round(x, 4) for x in lo), tuple(round(x, 4) for x in hi),
          "tris", sum(len(p.vertices) - 2 for p in ob.data.polygons))


# ------------------------------------------------------------------------------------------------ the user's file
def role_materials():
    mats = []
    for role in ROLES:
        name, colour = ROLE_MATERIALS[role]
        mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
        mat.use_nodes = True
        bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf is not None:
            bsdf.inputs["Base Color"].default_value = colour
            bsdf.inputs["Roughness"].default_value = 0.7
        mat.diffuse_color = colour  # the Solid view's colour
        mats.append(mat)
    return mats


def role_object(kind, coll, mats):
    bm = new_bm()
    CODED[kind](bm)
    L = layer(bm)
    roles = [SW_ROLE.get(f[L], DEFAULT_ROLE[kind]) for f in bm.faces]
    me = bpy.data.meshes.new(PART_OBJECTS[kind])
    bm.to_mesh(me)
    bm.free()
    if me.attributes.get("sw") is not None:
        me.attributes.remove(me.attributes["sw"])
    for m in mats:
        me.materials.append(m)
    for p, role in zip(me.polygons, roles):
        p.material_index = ROLES.index(role)
    ob = bpy.data.objects.new(PART_OBJECTS[kind], me)
    coll.objects.link(ob)
    return ob


def add_box_parts():
    """Adds Present_Base and Present_Lid (today's shapes, coloured by material) to the user's Present_Box.blend, next
    to their bow, after a backup. Refuses if either is there."""
    if not os.path.exists(BOX_BLEND):
        print("NOT DONE: no", BOX_BLEND)
        return
    bpy.ops.wm.open_mainfile(filepath=BOX_BLEND)
    there = [n for n in (PART_OBJECTS["base"], PART_OBJECTS["lid"]) if bpy.data.objects.get(n) is not None]
    if there:
        print("NOT DONE:", there, "already in", BOX_BLEND, "(it's the user's)")
        return
    os.makedirs(BACKUPS, exist_ok=True)
    backup = BACKUPS + "/Present_Box_" + datetime.datetime.now().strftime("%Y%m%d_%H%M%S") + ".blend"
    shutil.copy2(BOX_BLEND, backup)
    print("BACKUP", backup)
    mats = role_materials()
    edit = bpy.data.collections.get(EDIT_COLLECTION)
    if edit is None:
        edit = bpy.data.collections.new(EDIT_COLLECTION)
        bpy.context.scene.collection.children.link(edit)
    base = role_object("base", edit, mats)
    lid = role_object("lid", edit, mats)
    # The bow gets the ribbon material (it was the palette), so colour = material everywhere in the file.
    bow_ob = bpy.data.objects.get(PART_OBJECTS["bow"])
    names = [m.name for m in mats]
    if bow_ob is not None and bow_ob.type == "MESH" and not any(
            s.material is not None and s.material.name in names for s in bow_ob.material_slots):
        for s in bow_ob.material_slots:
            s.material = mats[ROLES.index("ribbon")]
        if not bow_ob.material_slots:
            bow_ob.data.materials.append(mats[ROLES.index("ribbon")])
    # The old closed reference box would sit inside the new parts: a wire outline of the wood box's size takes its place.
    old_ref = bpy.data.objects.get("Present_Box_Reference")
    ref_coll = old_ref.users_collection[0] if old_ref is not None and old_ref.users_collection else None
    if old_ref is not None:
        me = old_ref.data
        bpy.data.objects.remove(old_ref)
        if me is not None and me.users == 0:
            bpy.data.meshes.remove(me)
    if ref_coll is None or ref_coll == bpy.context.scene.collection:
        ref_coll = bpy.data.collections.new("Reference (not exported)")
        bpy.context.scene.collection.children.link(ref_coll)
    else:
        ref_coll.name = "Reference (not exported)"
    bm = new_bm()
    ubox(bm, (0, H / 2, 0), (W, H, W), "RED")
    me = bpy.data.meshes.new("Wood_Box_Size")
    bm.to_mesh(me)
    bm.free()
    if me.attributes.get("sw") is not None:
        me.attributes.remove(me.attributes["sw"])
    size = bpy.data.objects.new("Wood_Box_Size", me)
    size.display_type = "WIRE"
    size.hide_select = True
    size.hide_render = True
    ref_coll.objects.link(size)
    bpy.context.view_layer.update()
    for o in bpy.context.view_layer.objects:
        if o is not None:
            o.select_set(False)
    bpy.context.view_layer.objects.active = lid
    lid.select_set(True)
    bpy.ops.wm.save_as_mainfile(filepath=BOX_BLEND)
    print("ADDED", base.name, len(base.data.polygons), "faces,", lid.name, len(lid.data.polygons), "faces ->", BOX_BLEND)


# ------------------------------------------------------------------------------------------------ main
def main():
    if ADD_BOX_PARTS:
        add_box_parts()
        return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    user = load_user_parts()
    parts = {k: user[k] if k in user else coded_part(k) for k in PART_OBJECTS}
    print("PARTS", {k: ("user's" if k in user else "built-in") for k in PART_OBJECTS})
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    coll = collection("Xmas_Present")
    boxes, all_pieces = [], []
    for k, (suffix, paper, ribbon) in enumerate(LOOKS):
        look = {"paper": paper, "ribbon": ribbon, "inside": INSIDE}
        boxes.append(build_box(parts, coll, k, suffix, look))
        all_pieces.append(build_pieces(parts, coll, k, suffix, look))
    box, pieces = boxes[0], all_pieces[0]
    report_bounds(box)
    for p in pieces:
        report_bounds(p)
    if EXPORT:
        export_file("Present_Box", boxes)
        export_file("Present_Box_Pieces", [p for ps in all_pieces for p in ps])
    if RENDER:
        render([box], PICS + "/present_box.png", view=(0.55, -1.0, 0.45), margin=1.15, res=(700, 600))
        render(boxes, PICS + "/present_looks.png", view=(0.35, -1.0, 0.45), margin=1.05, res=(1500, 500))
        render([box], PICS + "/present_box_top.png", view=(0.2, -0.35, 1.0), margin=1.15, res=(700, 600))
        render(pieces, PICS + "/present_pieces.png", view=(0.55, -1.0, 0.45), margin=1.15, res=(700, 600))
        for ps in all_pieces:  # lift each lid off its base
            ps[0].location.z += 0.32
            ps[0].location.x += 0.05
        bpy.context.view_layer.update()
        render(pieces, PICS + "/present_pieces_open.png", view=(0.55, -1.0, 0.6), margin=1.1, res=(700, 700))
        render([p for ps in all_pieces for p in ps], PICS + "/present_pieces_looks.png", view=(0.35, -1.0, 0.6),
               margin=1.05, res=(1500, 600))
    print("DONE (no .blend saved)")


main()

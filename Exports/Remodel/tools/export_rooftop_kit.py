"""Exports the user's rooftop kit (Rooftop_Cubes_Blockout.blend, collection "Here"; user picked this file 2026-12-01)
to Unity: one FBX per kit piece, each at its own pivot (location/rotation/scale reset in memory only), the user's object
names kept inside. Also writes the user's assembled layout (the copies at x >= 15: plaza middle (41, 0)) to
Exports/Remodel/Rooftop_Kit_Layout.json for building the rooftop later. Never saves the .blend.
  blender -b Exports/Remodel/Rooftop_Cubes_Blockout.blend --python Exports/Remodel/tools/export_rooftop_kit.py -- <out_dir> [stone|own]
  Add "cuts" after the look to export only the cut battlements (CUTS below) and leave the 12 pieces and the layout alone.
  Add "only:Block_0,Cube_2,Cube_3" after the look to export just those pieces (the layout JSON stays as it is).
  (out_dir = Assets/Models/Rooftop/Kit to update Unity; then run Tools > 429 Game > Rooftop > Build Rooftop Kit Prefabs)
FBX settings = the bedroom kit's: -Z forward, Y up, Apply Transform, FBX_SCALE_ALL, modifiers applied (Center's Smooth
by Angle), no smoothing groups."""
import bpy, os, sys, json, math

ARGS = sys.argv[sys.argv.index("--") + 1:]
OUT = ARGS[0]
# "stone" (default; user 2026-12-01: "Today's rooftop stone"): each piece gets material slots Rooftop_Floor /
# Rooftop_Wall / Rooftop_Metal (Unity's Build Rooftop Kit Prefabs maps them onto the kit's Rooftop_Kit_Floor_Mat,
# Rooftop_Kit_Wall_Mat and Bedroom_Metal_Mat; before 2026-12-02 today's Rooftop_Cursed_Mat / Rooftop_Wall_Mat) and
# box-projected UVs: the floor texture once every 8 m (one kit cube; it was the old rooftop's 12.7 m), the wall texture
# every 6.4 m (measured on Rooftop_Base_Z). Only the exported copies change: the .blend (and
# the user's own UVs in it) is never saved. "own": the user's UVs and grey-box materials as they are.
LOOK = ARGS[1] if len(ARGS) > 1 else "stone"
ONLY_CUTS = "cuts" in ARGS[2:]
# "only:Block_0,Cube_2" after the look: export just those pieces (the layout JSON is left alone), e.g. after a UV fix.
ONLY = next((set(a[5:].split(",")) for a in ARGS[2:] if a.startswith("only:")), None)
FLOOR_REPEAT_M = 8.0   # 2026-12-02: the kit floor texture is one 8 m cube (was 12.7, the old rooftop's)
WALL_REPEAT_M = 6.4
HERE_DIR = os.path.dirname(os.path.abspath(__file__))
LAYOUT = os.path.join(HERE_DIR, "..", "Rooftop_Kit_Layout.json")

# kit piece (the original, stacked by the user near x = 0) -> FBX file name
PIECES = {
    "Block_0": "Rooftop_Kit_Block_0",
    "Battlement_block_0": "Rooftop_Kit_Battlement_block_0",
    "Battlement_block_1": "Rooftop_Kit_Battlement_block_1",
    "Gate.0": "Rooftop_Kit_Gate",
    "Center": "Rooftop_Kit_Center",
    "Cube_1": "Rooftop_Kit_Cube_1",
    "Cube_2": "Rooftop_Kit_Cube_2",
    "Cube_3": "Rooftop_Kit_Cube_3",
    "Glowing_Rock_1": "Rooftop_Kit_Glowing_Rock_1",
    "Glowing_Rock_2": "Rooftop_Kit_Glowing_Rock_2",
    "Glowing_Rock_3": "Rooftop_Kit_Glowing_Rock_3",
    "Light_Pole": "Rooftop_Kit_Light_Pole",
}

# Shorter copies of the user's side battlement for the kit rooftop (user 2026-12-01: close the plaza's corners; the start
# arm's 3 battlements leave 1.36 m holes where its blocks meet). FBX name -> (kit piece, length in m along the piece).
# Each keeps the piece's own end at local -Y (the end the user's layout turns to the plaza), is cut square at the length
# and capped, then centred on its length. Made from the piece with its modifiers applied; the .blend is never saved.
CUTS = {
    "Rooftop_Kit_Battlement_Corner_Long": ("Battlement_block_1", 5.17),
    "Rooftop_Kit_Battlement_Corner_Short": ("Battlement_block_1", 4.17),
    "Rooftop_Kit_Battlement_Gap": ("Battlement_block_1", 1.40),
}

here = bpy.data.collections["Here"]
os.makedirs(OUT, exist_ok=True)


def slot_material(slot):
    return bpy.data.materials.get(slot) or bpy.data.materials.new(slot)


def loose_parts(bm):
    """Face index -> part number (faces joined by edges), parts numbered biggest first."""
    seen, parts = {}, []
    for f in bm.faces:
        if f.index in seen:
            continue
        stack, comp = [f], []
        while stack:
            x = stack.pop()
            if x.index in seen:
                continue
            seen[x.index] = len(parts)
            comp.append(x.index)
            for e in x.edges:
                stack.extend(g for g in e.link_faces if g.index not in seen)
        parts.append(comp)
    order = sorted(range(len(parts)), key=lambda i: -len(parts[i]))
    rank = {p: r for r, p in enumerate(order)}
    return {fi: rank[p] for p, comp in enumerate(parts) for fi in comp}


def slot_of(name, face, part):
    """Which of today's materials a face of this piece wears."""
    up = face.normal.z > 0.7
    if name in ("Block_0",):                # top AND bottom: the user lays some blocks upside down for variety
        return "Rooftop_Floor" if abs(face.normal.z) > 0.7 else "Rooftop_Wall"
    if name == "Center":
        # Remodelled 2026-12-02 (user: "You remodel it"): one piece, a middle disc 3.1 m across, 1 cm over the floor
        # (floor stone on top; the seal, r 1.52 m with its top 2 cm up, and the tree stand on it) inside two low rings
        # (wall stone). The user's old ring stage (a base disk + 4 ring quarters, "part == 0 and up" was its floor) is
        # kept in the .blend as mesh Center_old_2026-12-02.
        return "Rooftop_Floor" if up and face.calc_center_median().xy.length < 1.52 else "Rooftop_Wall"
    if name.startswith("Glowing_Rock"):
        return "Rooftop_Floor"
    if name == "Light_Pole":                # the post is stone; the arm, bracket and lantern are iron
        return "Rooftop_Wall" if part == 0 else "Rooftop_Metal"
    return "Rooftop_Wall"                   # battlements, gate, loose cubes


def stone_look(o, name):
    import bmesh
    me = o.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    part = loose_parts(bm)
    face_slot = {f.index: slot_of(name, f, part[f.index]) for f in bm.faces}
    slots = [s for s in ("Rooftop_Floor", "Rooftop_Wall", "Rooftop_Metal") if s in face_slot.values()]  # used ones only
    uv = bm.loops.layers.uv.active or bm.loops.layers.uv.new("UVMap")
    # Side faces count their height from the piece's foot (2026-12-01): the wall texture doesn't tile top to bottom (its
    # mossy dark band is its bottom edge), so pieces with the pivot in the middle (Block_0, Cube_2, Cube_3) had that band
    # across the middle of every side. Pieces with the pivot at the foot (battlements, gate, ring stage) are unchanged.
    foot = min(v.co.z for v in bm.verts)
    # Wall-stone tops (2026-12-02): the wall texture's foot band means it doesn't tile top to bottom, so a top face mapped
    # straight across (u, v = x, y) showed that band and a hard line wherever v wrapped (across the ring stage's middle).
    # Tops now run the piece's longer side along u (which tiles) and centre the shorter side in the texture's clean middle
    # (v 0.6): no wrap on any top up to ~4.5 m across.
    xs = [v.co.x for v in bm.verts]
    ys = [v.co.y for v in bm.verts]
    mid_x, mid_y = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    long_y = (max(ys) - min(ys)) > (max(xs) - min(xs))
    for f in bm.faces:
        slot = face_slot[f.index]
        f.material_index = slots.index(slot)
        repeat = FLOOR_REPEAT_M if slot == "Rooftop_Floor" else WALL_REPEAT_M
        n = f.normal
        ax = max(range(3), key=lambda i: abs(n[i]))
        for loop in f.loops:
            x, y, z = loop.vert.co
            if ax == 0:
                u, v = (y if n.x > 0 else -y), z - foot
            elif ax == 1:
                u, v = (-x if n.y > 0 else x), z - foot
            elif slot == "Rooftop_Wall":
                side = 1 if n.z > 0 else -1
                u, v = (y, (mid_x - x) * side) if long_y else (x, (y - mid_y) * side)
                v += 0.6 * repeat
            else:
                u, v = x, (y if n.z > 0 else -y)
            loop[uv].uv = (u / repeat, v / repeat)
    # Slots first: clearing them afterwards would reset every face's material index to 0.
    me.materials.clear()
    for s in slots:
        me.materials.append(slot_material(s))
    bm.to_mesh(me)
    bm.free()
    me.update()

def cut_copy(src_name, length, new_name):
    """A copy of a kit piece, cut square `length` m from its -Y end, capped, centred on its length."""
    import bmesh
    src = bpy.data.objects[src_name]
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(src.evaluated_get(deps))
    me.name = new_name
    o = bpy.data.objects.new(new_name, me)
    bpy.context.scene.collection.objects.link(o)
    bm = bmesh.new()
    bm.from_mesh(me)
    y0 = min(v.co.y for v in bm.verts)
    cut = y0 + length
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0.0, cut, 0.0), plane_no=(0.0, 1.0, 0.0), clear_outer=True)
    rim = [e for e in bm.edges if e.is_boundary and all(abs(v.co.y - cut) < 1e-4 for v in e.verts)]
    caps = bmesh.ops.holes_fill(bm, edges=rim, sides=0)["faces"]
    caps = bmesh.ops.triangulate(bm, faces=caps, quad_method="BEAUTY", ngon_method="BEAUTY")["faces"]
    for f in caps:
        f.normal_update()
        if f.normal.y < 0:
            f.normal_flip()
    for v in bm.verts:
        v.co.y -= y0 + length / 2.0
    bm.to_mesh(me)
    bm.free()
    me.update()
    ys = [v.co.y for v in me.vertices]
    print("CUT", new_name, "from", src_name, "length %.3f" % (max(ys) - min(ys)), "caps", len(caps), "faces", len(me.polygons))
    return o


def export_one(o, fbx):
    for x in bpy.data.objects:
        x.select_set(False)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    path = os.path.join(OUT, fbx + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z",
                             axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False)
    print("EXPORTED", o.name, "->", path)


if ONLY_CUTS:
    for fbx, (src, length) in CUTS.items():
        o = cut_copy(src, length, fbx)
        if LOOK == "stone":
            stone_look(o, src)
        export_one(o, fbx)
    raise SystemExit(0)

# The user's layout: every copy in "Here" at x >= 15, by which kit piece's mesh it uses.
by_mesh = {bpy.data.objects[n].data.name: n for n in PIECES}
layout = []
for o in here.objects:
    if o.type != "MESH" or o.location.x < 15 or o.data.name not in by_mesh:
        continue
    layout.append({"object": o.name, "piece": PIECES[by_mesh[o.data.name]],
                   "blender_location": [round(v, 4) for v in o.location],
                   "blender_rotation_deg": [round(math.degrees(a), 2) for a in o.rotation_euler],
                   "blender_scale": [round(v, 4) for v in o.scale]})
layout.sort(key=lambda e: e["object"])
if ONLY is None:
    with open(LAYOUT, "w", encoding="utf-8") as f:
        json.dump({"note": "User's assembled rooftop (Rooftop_Cubes_Blockout.blend, Here, x >= 15). Blender space, Z up; "
                           "plaza middle at (41, 0); block tops at z = 0.", "pieces": layout}, f, indent=1)
    print("LAYOUT", len(layout), "copies ->", os.path.abspath(LAYOUT))

for name, fbx in PIECES.items():
    if ONLY is not None and name not in ONLY:
        continue
    o = bpy.data.objects[name]
    for x in bpy.data.objects:
        x.select_set(False)
    o.hide_set(False)
    o.hide_viewport = False
    o.location = (0.0, 0.0, 0.0)
    o.rotation_euler = (0.0, 0.0, 0.0)
    o.scale = (1.0, 1.0, 1.0)
    if LOOK == "stone":
        stone_look(o, name)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    path = os.path.join(OUT, fbx + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, axis_forward="-Z",
                             axis_up="Y", mesh_smooth_type="OFF", use_mesh_modifiers=True, add_leaf_bones=False,
                             bake_anim=False)
    print("EXPORTED", name, "->", path)

# Re-UV the user's "Sword" and "Shield" (Assets/Blender/Bedroom_Walls.blend) onto wood areas of the furniture atlas
# (Bedroom_Furniture_Set1 = Unity Bedroom_Set_1_Mat). User 2026-12-07: "re-UV the new wooden sword and shield".
# Only these two objects' UVs move; the atlas is NOT repainted; the shape, names and material stay.
#
# Run it
#   - live in Blender (Text Editor > Run Script, or the MCP): changes the open file's two meshes; then SAVE the .blend;
#   - or headless before the export (the export never saves the .blend):
#     blender -b Assets/Blender/Bedroom_Walls.blend --python Exports/Weapons_New/Wooden_Gear/reuv_wooden_gear.py
#             --python Exports/Weapons_New/Wooden_Gear/export_wooden_gear.py -- <Assets/Models/Weapons/ folder>
# Safe to run again: it lays every face out from the shape, not from the old UVs.
#
# The wood areas (u0, v0, u1, v1; v up, the 2048 atlas):
#   WARM = the Jenga block's warm brown wood (no strong grain direction)
#   DARK = the shelf's dark wood (grain runs along v)
# Each part is laid flat (box projection by face normal) and scaled evenly to fit its area, so the wood is never
# stretched. Faces on both sides of a part share the same wood (that is fine for plain wood).
import bpy, bmesh

WARM = (0.318, 0.762, 0.365, 0.790)
DARK = (0.039, 0.749, 0.091, 0.773)
DARK_GRAIN = (0.039, 0.749, 0.060, 0.773)     # its left side, where the grain is plainest (for the handle)

# which area each part takes, and whether its long side runs along u (True) or v (False)
SWORD = {
    "blade":  (WARM, True),
    "guard":  (DARK, True),
    "handle": (DARK_GRAIN, False),
    "pommel": (DARK, True),
}
SHIELD = {
    "face":   (WARM, True),     # the front and back middle (inside the raised rim)
    "rim":    (DARK, True),     # the raised rim ring front and back, the outer edge and the steps
    "boss":   (DARK, True),     # the round knob in front
    "grip":   (DARK_GRAIN, False),  # the bar behind
}
MARGIN = 0.0012   # UV kept free inside each area's border (~2.5 texels)


def axes_for(n):
    """Two mesh axes to lay a face flat on, by its normal (box projection). The mesh's long axis Z stays second."""
    ax = max(range(3), key=lambda i: abs(n[i]))
    if ax == 0:
        return (1, 2)      # faces looking along X: (y, z)
    if ax == 1:
        return (0, 2)      # along Y: (x, z)
    return (1, 0)          # along Z: (y, x)


def sword_part(f):
    z = f.calc_center_median().z
    if z < -0.05:
        return "blade"
    if z < 0.09:
        return "guard"
    if z < 0.23:
        return "handle"
    return "pommel"


def loose_index(bm):
    part, seen = 0, {}
    for v in bm.verts:
        if v.index in seen:
            continue
        stack = [v]
        seen[v.index] = part
        while stack:
            x = stack.pop()
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen:
                    seen[y.index] = part
                    stack.append(y)
        part += 1
    return seen, part


def shield_parts(bm):
    """disc = the biggest loose part, boss = the one in front (+X), grip = the one behind (-X)."""
    seen, n = loose_index(bm)
    groups = {}
    for v in bm.verts:
        groups.setdefault(seen[v.index], []).append(v)
    disc = max(groups, key=lambda k: len(groups[k]))
    others = [k for k in groups if k != disc]
    mean_x = {k: sum(v.co.x for v in groups[k]) / len(groups[k]) for k in others}
    boss = max(others, key=lambda k: mean_x[k])
    grip = min(others, key=lambda k: mean_x[k])
    names = {disc: "disc", boss: "boss", grip: "grip"}

    def part_of(f):
        p = names[seen[f.verts[0].index]]
        if p != "disc":
            return p
        c = f.calc_center_median()
        r = (c.y * c.y + c.z * c.z) ** 0.5
        if abs(f.normal.x) > 0.7 and r < 0.245:
            return "face"
        return "rim"
    return part_of


def lay_out(bm, uv, faces_by_part, table):
    report = []
    for part, faces in faces_by_part.items():
        if not faces:
            continue
        (u0, v0, u1, v1), long_along_u = table[part]
        u0, v0, u1, v1 = u0 + MARGIN, v0 + MARGIN, u1 - MARGIN, v1 - MARGIN
        raw = {}
        for f in faces:
            a, b = axes_for(f.normal)
            for l in f.loops:
                raw[l] = (l.vert.co[a], l.vert.co[b])
        xs = [p[0] for p in raw.values()]
        ys = [p[1] for p in raw.values()]
        x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
        w, h = max(x1 - x0, 1e-6), max(y1 - y0, 1e-6)
        # the long side of the part goes along u or v as asked
        swap = (h > w) == long_along_u
        if swap:
            w, h = h, w
        s = min((u1 - u0) / w, (v1 - v0) / h)
        cu, cv = (u0 + u1) / 2, (v0 + v1) / 2
        for l, (px, py) in raw.items():
            px -= (x0 + x1) / 2
            py -= (y0 + y1) / 2
            if swap:
                px, py = py, -px
            l[uv].uv = (cu + px * s, cv + py * s)
        report.append(f"{part}: {len(faces)} faces, {s * 2048:.0f} texels per mesh unit, swap {swap}")
    return report


def reuv(name, table, part_fn_maker):
    ob = bpy.data.objects[name]
    me = ob.data
    in_edit = ob.mode == "EDIT"
    if in_edit:
        bm = bmesh.from_edit_mesh(me)
    else:
        bm = bmesh.new()
        bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    uv = bm.loops.layers.uv.active
    part_of = part_fn_maker(bm)
    groups = {k: [] for k in table}
    for f in bm.faces:
        groups[part_of(f)].append(f)
    rep = lay_out(bm, uv, groups, table)
    if in_edit:
        bmesh.update_edit_mesh(me)
    else:
        bm.to_mesh(me)
        bm.free()
        me.update()
    return rep


for line in reuv("Sword", SWORD, lambda bm: sword_part):
    print("[reuv] Sword", line)
for line in reuv("Shield", SHIELD, shield_parts):
    print("[reuv] Shield", line)
print("[reuv] done: SAVE the .blend if this ran in your open Blender")

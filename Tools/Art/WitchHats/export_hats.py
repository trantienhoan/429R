"""Room_Choice_Hats.blend (edited by hand) -> the three FBXs Unity uses. The .blend is only read, never saved.

Run (after saving the .blend):
  blender.exe -b --factory-startup Tools/Art/WitchHats/Room_Choice_Hats.blend --python Tools/Art/WitchHats/export_hats.py -- [--check] [--out <folder>]

Takes Room_Hat_Green, Room_Hat_Black and Room_Hat_Blue, each with the meshes parented to it and its modifiers, wherever it stands in
the file; sets it on the table, makes its collider again from its new shape, and writes Assets/Models/RoomChoiceHats/Room_Hat_<colour>.fbx
(the same names inside, so the prefabs keep their links). --check only says what it finds. Then in Unity: Tools > 429 Game >
Rooms > Room Choice Hats > Check.
"""
import bpy, bmesh, importlib.util, math, os, sys
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
sys.dont_write_bytecode = True
_spec = importlib.util.spec_from_file_location("build_hats", os.path.join(HERE, "build_hats.py"))
B = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(B)

ROOM = 0.25              # metres from its middle a hat may reach to the left and right (the closest spots are 0.50 apart)
TALL = 0.36              # above this it could reach the sign over it
COLOURS = ("Green", "Black", "Blue")


def family(ob):
    return [ob] + [c for c in ob.children_recursive if c.type == "MESH" and "Collider" not in c.name]


def collect(ob, said):
    """The hat as one triangle mesh, standing on 0,0,0."""
    deps = bpy.context.evaluated_depsgraph_get()
    bm, mats = bmesh.new(), set()
    for part in family(ob):
        ev = part.evaluated_get(deps)
        me = ev.to_mesh()
        me = me.copy()
        ev.to_mesh_clear()
        me.transform(part.matrix_world)
        if part.matrix_world.determinant() < 0:
            me.flip_normals()
        mats |= {m.name for m in part.data.materials if m}
        if not me.uv_layers:
            said.append(f"LOOK AT {part.name}: it has no UV map (its colour)")
        elif me.uv_layers.active.name != "UVMap":
            me.uv_layers.active.name = "UVMap"
        bm.from_mesh(me)
        bpy.data.meshes.remove(me)
    if len(mats) != 1:
        said.append(f"LOOK AT {ob.name}: {len(mats)} materials ({', '.join(sorted(mats))}); the hats in the game wear one")
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    xs, ys, zs = zip(*[tuple(v.co) for v in bm.verts])
    at = ob.matrix_world.translation
    mid = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2))
    if (mid - Vector((at.x, at.y))).length > 0.12:           # (its origin is elsewhere, e.g. All Transforms applied)
        said.append(f"{ob.name}: origin not under it, its own middle is used")
        at = Vector((mid.x, mid.y, 0))
    bmesh.ops.translate(bm, verts=bm.verts[:], vec=(-at.x, -at.y, -min(zs)))
    me = bpy.data.meshes.new("x")
    for f in bm.faces:
        f.material_index = 0
    bm.to_mesh(me)
    bm.free()
    me.materials.append(bpy.data.materials[sorted(mats)[0]] if mats else None)
    return me


def collider(me):
    """The hull of the hat with few corners."""
    bm = bmesh.new()
    bm.from_mesh(me)
    hull = bmesh.ops.convex_hull(bm, input=bm.verts[:])
    outer = {g for g in hull["geom"] if isinstance(g, bmesh.types.BMVert)}
    corners = []
    for apart in (0.012, 0.02, 0.03, 0.04):
        corners = []
        for v in sorted(outer, key=lambda v: -v.co.length):
            if all((v.co - o).length > apart for o in corners):
                corners.append(v.co.copy())
        if len(corners) <= 60:
            break
    bm.free()
    bm = bmesh.new()
    for q in corners:
        bm.verts.new(q)
    bmesh.ops.convex_hull(bm, input=bm.verts[:])
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    out = bpy.data.meshes.new("c")
    bm.to_mesh(out)
    bm.free()
    return out


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "--out" in args:
        B.OUT = args[args.index("--out") + 1]
        os.makedirs(B.OUT, exist_ok=True)
    said, ready = [], []
    known = set()
    for colour in COLOURS:
        name = "Room_Hat_" + colour
        ob = bpy.data.objects.get(name)
        if ob is None or ob.type != "MESH":
            said.append(f"STOP {name}: not in the file (renamed?)")
            continue
        known |= {o.name for o in family(ob)}
        me = collect(ob, said)
        shape = collider(me)
        co = [v.co for v in me.vertices]
        wide, deep, high = max(abs(c.x) for c in co), max(abs(c.y) for c in co), max(c.z for c in co)
        tris = len(me.polygons)
        print(f"HAT {name}: {tris} triangles, {2 * wide:.3f} wide x {2 * deep:.3f} deep x {high:.3f} high (m), collider {len(shape.vertices)} corners")
        if not 400 <= tris <= 800:
            said.append(f"LOOK AT {name}: {tris} triangles (the plan: 400 to 800)")
        if wide > ROOM:
            said.append(f"LOOK AT {name}: reaches {wide:.3f} m to a side, over {ROOM} it can touch the next hat")
        if high > TALL:
            said.append(f"LOOK AT {name}: {high:.3f} m high, over {TALL} it can reach its sign")
        ready.append((name, me, shape, B.HATS[colour][3]))
    for o in bpy.data.objects:
        if o.type == "MESH" and o.name not in known and "Collider" not in o.name and not o.name.startswith("Guide") and not o.hide_get():
            said.append(f"LOOK AT {o.name}: not a hat nor parented to one, it is left out")
    for line in said:
        print("HAT", line)
    if "--check" in args or any(x.startswith("STOP") for x in said):
        print("HAT nothing written")
        return
    for name, me, shape, spot in ready:
        for n in (name, name + "_Collider"):
            if n in bpy.data.objects:
                bpy.data.objects[n].name = n + "_was"
            if n in bpy.data.meshes:
                bpy.data.meshes[n].name = n + "_was"
        me.name, shape.name = name, name + "_Collider"
        ob, col = bpy.data.objects.new(name, me), bpy.data.objects.new(name + "_Collider", shape)
        for o in (ob, col):
            bpy.context.scene.collection.objects.link(o)
        B.export(ob, col, spot)
        print("HAT exported", name)
    # The palette, if it was painted over in Blender (it is packed in the file).
    img = bpy.data.images.get(B.PALETTE)
    path = os.path.join(B.OUT, B.PALETTE)
    if img and img.packed_file and (not os.path.exists(path) or open(path, "rb").read() != img.packed_file.data):
        open(path, "wb").write(img.packed_file.data)
        print("HAT palette written")


main()

# Headless: blender -b Assets/Blender/Bedroom_Walls.blend --python Exports/Weapons_New/Wooden_Gear/export_wooden_gear.py
# The wooden sword and shield (user 2026-12-07: weaker legendary sword and shield, look C = the user's "Sword" and
# "Shield" in Bedroom_Walls.blend, furniture atlas). Works on copies and NEVER saves the .blend. Writes
#   Assets/Models/Weapons/Weapon_Wooden_Sword.fbx (+ _Broken.fbx: the blade snapped in two)
#   Assets/Models/Weapons/Weapon_Wooden_Shield.fbx (+ _Broken.fbx: split down the middle)
# Each mesh keeps the user's UVs and size (object scale 0.688 baked in), turned the way the legendary ones lie in Unity:
#   sword: blade down (-Y in Unity), hilt up, crossguard along Z, flat along X;
#   shield: face upright (Y/Z), the boss (front) towards -X in Unity, the grip bar behind it (+X).
# The menu Tools > 429 Game > Weapons > Set Up Wooden Sword And Shield builds the prefabs from these.
import bpy, bmesh, sys
from mathutils import Matrix, Vector

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "K:/Repository/429R/Assets/Models/Weapons/"
scene = bpy.context.scene


def copy_baked(name, new_name):
    src = bpy.data.objects[name]
    ob = src.copy()
    ob.data = src.data.copy()
    ob.name = new_name
    ob.data.name = new_name
    scene.collection.objects.link(ob)
    ob.data.transform(src.matrix_world)       # its rotation (Z 180) and scale (0.688) into the mesh
    ob.matrix_world = Matrix.Identity(4)
    ob.parent = None
    return ob


def bounds(ob, verts=None):
    vs = verts if verts is not None else [v.co for v in ob.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return mn, mx


def loose_parts(me):
    bm = bmesh.new()
    bm.from_mesh(me)
    seen, parts = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, comp = [v], []
        seen.add(v.index)
        while stack:
            x = stack.pop()
            comp.append(x.co.copy())
            for e in x.link_edges:
                y = e.other_vert(x)
                if y.index not in seen:
                    seen.add(y.index)
                    stack.append(y)
        parts.append(comp)
    bm.free()
    return sorted(parts, key=len, reverse=True)


def half(ob, co, no, keep_positive, name):
    """A copy of ob cut by the plane (co, no), keeping one side, the cut closed with faces that borrow the UVs of the
    faces next to them (a streak of the same wood)."""
    piece = ob.copy()
    piece.data = ob.data.copy()
    piece.name = name
    piece.data.name = name
    scene.collection.objects.link(piece)
    bm = bmesh.new()
    bm.from_mesh(piece.data)
    uv = bm.loops.layers.uv.active
    res = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no,
                                 clear_inner=keep_positive, clear_outer=not keep_positive, dist=1e-5)
    cut = [e for e in res["geom_cut"] if isinstance(e, bmesh.types.BMEdge) and e.is_valid and e.is_boundary]
    made = bmesh.ops.holes_fill(bm, edges=cut, sides=0)["faces"]
    made_set = set(made)
    outward = -no if keep_positive else no
    for f in made:
        f.normal_update()
        if f.normal.dot(outward) < 0:
            f.normal_flip()
        for loop in f.loops:
            # the UV this corner has on an old face
            for other in loop.vert.link_loops:
                if other.face not in made_set:
                    loop[uv].uv = other[uv].uv.copy()
                    break
    bm.to_mesh(piece.data)
    bm.free()
    piece.data.update()
    return piece, len(made)


def export(objs, path):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.hide_set(False)
        o.hide_viewport = False
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
                             axis_forward="-Z", axis_up="Y", mesh_smooth_type="OFF", add_leaf_bones=False,
                             bake_anim=False, path_mode="STRIP", use_mesh_modifiers=True)
    print("EXPORTED", path, [o.name for o in objs])


# ---- the sword: blade down, the crossguard (its widest row) at the origin
sword = copy_baked("Sword", "Weapon_Wooden_Sword")
mn, mx = bounds(sword)
wide = max(abs(v.co.y) for v in sword.data.vertices)
guard_z = [v.co.z for v in sword.data.vertices if abs(v.co.y) > wide * 0.8]
guard = (min(guard_z) + max(guard_z)) / 2
if mx.z - guard > guard - mn.z:     # the longer side is the blade: it goes down
    sword.data.transform(Matrix.Rotation(3.14159265, 4, "Y"))
    mn, mx = bounds(sword)
    guard_z = [v.co.z for v in sword.data.vertices if abs(v.co.y) > wide * 0.8]
    guard = (min(guard_z) + max(guard_z)) / 2
centre = Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, guard))
sword.data.transform(Matrix.Translation(-centre))
mn, mx = bounds(sword)
guard_z = [v.co.z for v in sword.data.vertices if abs(v.co.y) > wide * 0.8]
print("SWORD size", tuple(round(v, 3) for v in (mx - mn)), "blade", round(-mn.z, 3), "hilt", round(mx.z, 3),
      "guard z", round(min(guard_z), 3), round(max(guard_z), 3))
# Snapped in the middle of the blade, a little slanted.
blade_mid = mn.z * 0.5
s_hilt, n1 = half(sword, Vector((0, 0, blade_mid)), Vector((0, 0.3, 1)).normalized(), True, "Weapon_Wooden_Sword_break.000")
s_tip, n2 = half(sword, Vector((0, 0, blade_mid)), Vector((0, 0.3, 1)).normalized(), False, "Weapon_Wooden_Sword_break.001")
print("SWORD pieces: cap faces", n1, n2)
export([sword], OUT + "Weapon_Wooden_Sword.fbx")
export([s_hilt, s_tip], OUT + "Weapon_Wooden_Sword_Broken.fbx")

# ---- the shield: the main disc centred on the origin, the boss (front) towards +X in Blender = -X in Unity
shield = copy_baked("Shield", "Weapon_Wooden_Shield")
parts = loose_parts(shield.data)
disc_mn, disc_mx = bounds(shield, parts[0])
centre = (disc_mn + disc_mx) / 2
shield.data.transform(Matrix.Translation(-centre))
parts = loose_parts(shield.data)
# The boss is the round part in front, the bar the long one behind: front = the side the boss sticks out of.
boss = min(parts[1:], key=lambda p: (max(v.y for v in p) - min(v.y for v in p)))
boss_x = sum(v.x for v in boss) / len(boss)
if boss_x < 0:
    shield.data.transform(Matrix.Rotation(3.14159265, 4, "Z"))
mn, mx = bounds(shield)
print("SHIELD size", tuple(round(v, 3) for v in (mx - mn)), "x", round(mn.x, 3), round(mx.x, 3), "boss x was", round(boss_x, 3))
h_a, n1 = half(shield, Vector((0, 0, 0)), Vector((0, 1, 0.25)).normalized(), True, "Weapon_Wooden_Shield_break.000")
h_b, n2 = half(shield, Vector((0, 0, 0)), Vector((0, 1, 0.25)).normalized(), False, "Weapon_Wooden_Shield_break.001")
print("SHIELD pieces: cap faces", n1, n2)
export([shield], OUT + "Weapon_Wooden_Shield.fbx")
export([h_a, h_b], OUT + "Weapon_Wooden_Shield_Broken.fbx")
# never saved

"""Reads the armor's rest places and weights out of Assets/Blender/Knight_429.blend (never saves it) into armor_weights.txt.
    blender -b --factory-startup Assets/Blender/Knight_429.blend --python Tools/Art/KnightArmor/read_weights.py
Then in Unity: Tools > 429 Game > Clover Knight > Weight The Armor (Assets/Clover429/Editor/CloverArmorWeights.cs)."""
import os
import bpy

arm = bpy.data.objects["Pie_Knight_Armature"]
out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "armor_weights.txt")
with open(out, "w", newline="\n") as f:
    for name in ("Pie_Knight_Chest_Piece", "Pie_Knight_Boots"):
        o = bpy.data.objects[name]
        groups = {g.index: g.name for g in o.vertex_groups}
        m = arm.matrix_world.inverted() @ o.matrix_world
        f.write("#%s\n" % name)
        for v in o.data.vertices:
            p = m @ v.co
            w = [(groups[g.group], g.weight) for g in v.groups if g.weight > 1e-4]
            f.write("%.6f %.6f %.6f %s\n" % (p.x, p.y, p.z, " ".join("%s=%.4f" % x for x in w)))
print("WROTE", out)

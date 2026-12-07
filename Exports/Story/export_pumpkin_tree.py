# Exports the Pumpkin Tree from the user's master prop file into the game (2026-12-07, user: "check Pumpkin_Tree model in
# Bedroom_Walls.blend . Import it to Unity").
#
# Run (Blender closed or open, it doesn't matter: this opens the SAVED file in the background and never saves it):
#   "G:/steam/steamapps/common/Blender/blender.exe" -b "K:/Repository/429R/Assets/Blender/Bedroom_Walls.blend"
#       --python "K:/Repository/429R/Exports/Story/export_pumpkin_tree.py"
# It writes Assets/Models/Bedroom_Stuffs/Pumpkin_Tree.fbx (the game's tree; its .meta, the prefab and the Animator stay as
# they are), then in Unity: click the Editor once (it re-imports), then Tools > 429 Game > Story > Pumpkin Tree: Leaves From
# Seed Pieces (keeps Read/Write on and prints the leaves per piece count).
#
# What goes in: objects Pumpkin_Tree_Armature (bones Bone, Bone.001, Bone.002, Stone_Pumpkin_Bone) and Pumpkin_Tree (the
# skinned mesh, materials Pumpkin_Tree + Pumpkin_Leaves, in that order), with the NLA strip Pumpkin_Tree_Grow as the
# take "Pumpkin_Tree_Armature|Pumpkin_Tree_Grow" (the Animator's clip). Stone_Pumpkin is NOT exported (it is its own
# model in Unity). Keep those names: Unity links the prefab's colliders, lights and clip to them.
# Settings = the old file's (Oct 26): -Z forward, Y up, scale "All Local" (FBX unit scale 1), no leaf bones, baked
# animation from the NLA strips, all bones keyed, modifiers applied (Smooth by Angle), normals only.
# Checked 2026-12-07: every vertex of the grown tree matched the old FBX (position within 2 mm, same normal and UV)
# except the old file's 7 flat leaf cards on the roots, which the .blend no longer has.
import os
import sys

import bpy

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
OUT = os.path.join(REPO, "Assets", "Models", "Bedroom_Stuffs", "Pumpkin_Tree.fbx")
if "--" in sys.argv and len(sys.argv) > sys.argv.index("--") + 1:
    OUT = sys.argv[sys.argv.index("--") + 1]  # another place, e.g. to compare first

tree = bpy.data.objects["Pumpkin_Tree"]
arm = bpy.data.objects["Pumpkin_Tree_Armature"]
view_layer = bpy.context.view_layer


def layer_of(coll, lc=None):
    lc = lc or view_layer.layer_collection
    if lc.collection == coll:
        return lc
    for child in lc.children:
        found = layer_of(coll, child)
        if found:
            return found
    return None


# Only in this background copy: make the two objects visible and selected (the saved file is never touched).
for coll in set(tree.users_collection) | set(arm.users_collection):
    coll.hide_viewport = False
    lc = layer_of(coll)
    if lc:
        lc.exclude = False
        lc.hide_viewport = False
for ob in view_layer.objects:
    ob.select_set(False)
for ob in (tree, arm):
    ob.hide_set(False)
    ob.hide_viewport = False
    ob.select_set(True)
view_layer.objects.active = arm

bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"},
    apply_unit_scale=True, apply_scale_options="FBX_SCALE_NONE", global_scale=1.0,
    axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    use_mesh_modifiers=True, mesh_smooth_type="OFF", use_armature_deform_only=False, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True, bake_anim_use_all_actions=False,
    bake_anim_force_startend_keying=True, bake_anim_step=1.0, bake_anim_simplify_factor=1.0,
    path_mode="AUTO", embed_textures=False)
print("Pumpkin Tree exported to", OUT)

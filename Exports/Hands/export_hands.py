# Exports the Knight hands from Hand_Poses.blend to the FBX files the game uses:
#   Hand_Right_Animations.fbx (Hand_Knight_Right_Armature + Hand_Right)
#   Hand_Left_Animations.fbx  (Hand_Knight_Left_Armature + Hand_Left)
# Every NLA strip becomes one clip named like the strip (Hand_Knight_Fist, Hand_Knight_Grip, ...).
# Run headless (Blender closed or not, the SAVED file is used; nothing is saved back):
#   blender.exe -b Exports/Hands/Hand_Poses.blend --python Exports/Hands/export_hands.py -- <out folder>
# <out folder> defaults to Assets/Models/Hands/Knight next to this repo's Exports folder.
import bpy, math, os, sys
from mathutils import Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
here = os.path.dirname(bpy.data.filepath)
out_dir = argv[0] if argv else os.path.normpath(os.path.join(here, "..", "..", "Assets", "Models", "Hands", "Knight"))

HANDS = (("Hand_Knight_Right_Armature", "Hand_Right", "Hand_Right_Animations.fbx"),
         ("Hand_Knight_Left_Armature", "Hand_Left", "Hand_Left_Animations.fbx"))


def fcurve_bags(action):
    for layer in action.layers:
        for strip in layer.strips:
            yield from strip.channelbags


def drop_dead_curves(arm):
    """Curves for bones the armature doesn't have (the old f_ring) make the exporter skip a clip: dropped in memory."""
    bones = {b.name for b in arm.data.bones}
    gone = 0
    for track in arm.animation_data.nla_tracks:
        for strip in track.strips:
            for bag in fcurve_bags(strip.action):
                for fc in list(bag.fcurves):
                    if fc.data_path.startswith('pose.bones["') and fc.data_path.split('"')[1] not in bones:
                        bag.fcurves.remove(fc)
                        gone += 1
    return gone


def old_mesh_node(mesh):
    """The game's FBX (2026-10) had the hand mesh object turned 90 deg on X at 0.01 scale; the .blend has that applied
    since. Put it back in memory (the vertices counter-turned, so nothing moves), so the FBX matches the old one."""
    want = Matrix.Translation(mesh.location) @ Matrix.Rotation(math.radians(90), 4, 'X') @ Matrix.Scale(0.01, 4)
    if (mesh.matrix_basis - want).is_identity or abs(mesh.scale.x - 0.01) < 1e-6:
        return
    mesh.data = mesh.data.copy()
    mesh.data.transform(want.inverted() @ mesh.matrix_basis)
    mesh.matrix_basis = want


for arm_name, mesh_name, file_name in HANDS:
    arm, mesh = bpy.data.objects[arm_name], bpy.data.objects[mesh_name]
    old_mesh_node(mesh)
    arm.animation_data.action = None
    for track in arm.animation_data.nla_tracks:
        track.mute = False
        track.is_solo = False
    gone = drop_dead_curves(arm)
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    arm.hide_set(False); mesh.hide_set(False)
    arm.select_set(True); mesh.select_set(True)
    bpy.context.view_layer.objects.active = arm
    path = os.path.join(out_dir, file_name)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_NONE', axis_forward='-Z', axis_up='Y', bake_space_transform=False,
        use_mesh_modifiers=True, mesh_smooth_type='OFF', add_leaf_bones=False,
        primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL',
        bake_anim=True, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True,
        bake_anim_step=1.0, bake_anim_simplify_factor=1.0)
    strips = [s.name for t in arm.animation_data.nla_tracks for s in t.strips]
    print(f"EXPORTED {path}: clips {strips}; dropped {gone} curves of missing bones")

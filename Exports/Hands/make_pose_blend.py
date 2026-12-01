# Builds Exports/Hands/Hand_Poses.blend from a COPY of the user's Hand_Right.blend (both Knight hands):
# adds the Grip and Trigger poses as new actions + NLA strips next to Pinch/Fist/Take. The user's file is not saved.
import bpy, sys
argv = sys.argv[sys.argv.index("--") + 1:]
OUT = argv[0]
O = bpy.data.objects

def fcurves(action):
    for layer in action.layers:
        for strip in layer.strips:
            for bag in strip.channelbags:
                yield from bag.fcurves

def bone_of(fc):
    return fc.data_path.split('"')[1] if fc.data_path.startswith('pose.bones["') else None

def copy_keys(dst, src):
    dst.keyframe_points.clear()
    dst.keyframe_points.add(len(src.keyframe_points))
    for d, s in zip(dst.keyframe_points, src.keyframe_points):
        d.co = s.co; d.interpolation = s.interpolation; d.easing = s.easing
        d.handle_left_type = s.handle_left_type; d.handle_right_type = s.handle_right_type
        d.handle_left = s.handle_left; d.handle_right = s.handle_right
    dst.update()

def mixed(name, base, index_from):
    """A copy of base with every index-finger curve taken from index_from."""
    old = bpy.data.actions.get(name)
    if old: bpy.data.actions.remove(old)
    act = base.copy(); act.name = name; act.use_fake_user = True
    src = {(fc.data_path, fc.array_index): fc for fc in fcurves(index_from)}
    n = 0
    for fc in fcurves(act):
        b = bone_of(fc)
        if b and b.startswith("f_index.") and (fc.data_path, fc.array_index) in src:
            copy_keys(fc, src[(fc.data_path, fc.array_index)]); n += 1
    return act, n

def add_strip(arm, strip_name, action, start):
    track = arm.animation_data.nla_tracks[0]
    for s in list(track.strips):
        if s.name == strip_name: track.strips.remove(s)
    s = track.strips.new(strip_name, int(start), action)
    s.name = strip_name
    return s

# The game's LEFT hand was exported from Hand_Left.blend (its Hand_Left weights match the game; the left copy in
# Hand_Right.blend has 63 different thumb-base weights), so the left armature + mesh come from there.
LEFT_SRC = argv[1] if len(argv) > 1 else None
if LEFT_SRC:
    old_arm, old_mesh = O["Hand_Knight_Left_Armature"], O["Hand_Left"]
    old_actions = {s.action for t in old_arm.animation_data.nla_tracks for s in t.strips}
    old_data = (old_mesh.data, old_arm.data)
    bpy.data.objects.remove(old_mesh); bpy.data.objects.remove(old_arm)
    bpy.data.meshes.remove(old_data[0]); bpy.data.armatures.remove(old_data[1])
    for a in old_actions:
        if a.users == 0: bpy.data.actions.remove(a)
    with bpy.data.libraries.load(LEFT_SRC, link=False) as (src, dst):
        dst.objects = ["Hand_Knight_Left_Armature", "Hand_Left"]
    coll = bpy.data.collections.get("Collection") or bpy.context.scene.collection
    for ob in dst.objects:
        coll.objects.link(ob)
    # Appending brought its own copy of the material (Knight_Hand_VR.001): use the file's one, so the FBX keeps the
    # name Unity remaps to the game's material.
    for slot in O["Hand_Left"].material_slots:
        m = slot.material
        if m and m.name.endswith(".001") and m.name[:-4] in bpy.data.materials:
            slot.material = bpy.data.materials[m.name[:-4]]
            if m.users == 0: bpy.data.materials.remove(m)
    print("LEFT FROM", LEFT_SRC, [o.name for o in dst.objects], [a.name for a in bpy.data.actions])

report = []
for arm_name, prefix, fist_strip, take_strip, new_names in (
        ("Hand_Knight_Right_Armature", "Hand_Knight_", "Hand_Knight_Fist", "Hand_Knight_Take", ("Hand_Right_Grip", "Hand_Right_Trigger")),
        ("Hand_Knight_Left_Armature", "Hand_Knight_Left_", "Hand_Knight_Left_Fist", "Hand_Knight_Left_Take", ("Hand_Left_Grip", "Hand_Left_Trigger"))):
    arm = O[arm_name]
    strips = {s.name: s for t in arm.animation_data.nla_tracks for s in t.strips}
    fist, take = strips[fist_strip].action, strips[take_strip].action
    grip, g = mixed(new_names[0], fist, take)
    trig, t = mixed(new_names[1], take, fist)
    add_strip(arm, prefix + "Grip", grip, 16)
    add_strip(arm, prefix + "Trigger", trig, 21)
    arm.animation_data.action = None
    report.append(f"{arm_name}: {grip.name} ({g} index curves from {take.name}), {trig.name} ({t} from {fist.name})")

sc = bpy.context.scene
sc.frame_start, sc.frame_end = 1, 25

txt = bpy.data.texts.get("README_Hand_Poses") or bpy.data.texts.new("README_Hand_Poses")
txt.clear()
txt.write("""Hand poses for the Knight hands (429R), made 2026-12-01 from copies of Assets/Models/Hands/Knight/Hand_Right.blend (right hand) and Hand_Left.blend (left hand).
Each pose is a 5-frame action; the game holds its LAST frame (frame 5 of the action).
NLA strips on each armature's [Action Stash] track (strip name = clip name in Unity):
   1-5 Pinch (not used any more), 6-10 Fist (grip + trigger), 11-15 Take (open),
  16-20 Grip (grip only: middle, pinky, thumb close, index points), 21-25 Trigger (trigger only: index closes).
Edit a pose: select the armature, NLA editor, click the strip, Tab (tweak mode), pose the fingers at the strip's
last frame, key them (I), Tab out. Only finger and thumb bones; leave hand.R (it turns and grows the hand).
Save, then tell Claude: it exports Hand_Right_Animations.fbx / Hand_Left_Animations.fbx and switches Unity over.
""")
bpy.ops.wm.save_as_mainfile(filepath=OUT, relative_remap=True)
print("MADE", OUT); [print("  ", r) for r in report]

# Knight hand poses (Hand_Poses.blend)

Made 2026-12-01 from copies of your `Assets/Models/Hands/Knight/Hand_Right.blend` (right hand) and `Hand_Left.blend`
(left hand: the game's left hand came from that file). Your own files were not changed.

## What is in it

Both Knight hands. Each armature has one NLA track, `[Action Stash]`, with 5 strips. A strip's name is its clip
name in Unity:

| Frames | Right strip (action) | Left strip (action) | When the game shows it |
|---|---|---|---|
| 1-5 | Hand_Knight_Pinch (Hand_Right_Pinch) | Hand_Knight_Left_Pinch | not used any more |
| 6-10 | Hand_Knight_Fist (Hand_Right_Fist) | Hand_Knight_Left_Fist | grip + trigger |
| 11-15 | Hand_Knight_Take (Hand_Right_Take) | Hand_Knight_Left_Take | nothing pressed (open) |
| 16-20 | Hand_Knight_Grip (Hand_Right_Grip) | Hand_Knight_Left_Grip | grip only (NEW) |
| 21-25 | Hand_Knight_Trigger (Hand_Right_Trigger) | Hand_Knight_Left_Trigger | trigger only (NEW) |

The game shows the LAST frame of each pose (frame 5 of its action = the strip's last frame). The first frames only
ease into it.

The left hand's actions keep their old names (Hand_Knight_Right_Z_Fist / _Pinch / _Take); the strip names are what count.

## Edit a pose (click by click)

1. Open `Exports/Hands/Hand_Poses.blend`.
2. Switch an editor to the **NLA Editor** (or open the Animation workspace and set the bottom editor to Nonlinear
   Animation).
3. Click the armature (`Hand_Knight_Right_Armature` or `Hand_Knight_Left_Armature`), then click the strip you want,
   e.g. `Hand_Knight_Grip`.
4. Press **Tab** (tweak mode: the strip turns green and its action plays alone).
5. Go to the strip's last frame (Grip = 20, Trigger = 25, Fist = 10, Take = 15).
6. In **Pose Mode**, turn the finger and thumb bones (`f_index.01-03.R`, `f_middle.*`, `f_pinky.*`, `thumb.*`).
   Leave `hand.R`: it turns the whole hand and makes it grow 1.8x on the grip.
7. Select the bones you moved and press **I** to key them (Location/Rotation/Scale is fine).
8. Press **Tab** again to leave tweak mode.
9. **Save** (Ctrl+S). Then tell Claude: it exports both FBX files and switches the game over.

Both hands are edited one by one; the left hand is a mirror copy with the same bone names (.R on both).

## Export (Claude does this; for reference)

```
blender.exe -b Exports/Hands/Hand_Poses.blend --python Exports/Hands/export_hands.py
```

It writes `Assets/Models/Hands/Knight/Hand_Right_Animations.fbx` and `Hand_Left_Animations.fbx` (every strip = one
clip; the old f_ring curves are dropped in memory only). Then in Unity: **Tools > 429 Game > Player > Hand Poses:
Grip + Trigger** puts the FBX's Grip and Trigger clips on the hand Animators.

Installed 2026-12-01 10:35 (your Trigger edits; Unity check before installing: same asset IDs, hierarchy, mesh and
bind poses as the old FBX, so the scene's hands and the Animators kept their links).

Checked 2026-12-01 (export of this file before any edit, compared with the game's FBX): bones, mesh (590 vertices),
weights and the Take/Pinch clips match exactly, and the left Fist does too. Two differences:
- the right fist's pinky: your Hand_Right.blend (saved 2026-11-12) has it tucked in a little less than the game, up to
  27 degrees on the tip joint (the game's FBX is from 2026-10-13);
- the mesh object's own turn (90 degrees, 0.01 scale in the old file, applied in the .blend since): the export
  script puts it back in memory, so the FBX matches.

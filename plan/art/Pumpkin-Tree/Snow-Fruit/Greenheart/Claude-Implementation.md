# 429 | Greenheart Christmas tree — Claude Code implementation

Implement, wire, test and ship the Christmas effect in the existing planting sequence. Use the right side of [the comparison](../../../../../429-Greenheart-Comparison.mp4) as the starting point. Preserve the growing snowball, green energy, snow-tipped leaves and opening moment. The priority is making the snowball feel like fruit that the tree grows and holds. Avoid a floating ball wearing a separate crown.

## 1. Establish the baseline

- Check current changes and protect concurrent edits. Read docs/429-fangs-and-tree-progress.md, Assets/Scripts/Story/ShellGrows.cs and CoreAfterShell.cs. Inspect Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab, its live theme selection and any overrides or prefab-building scripts.
- Plant once through normal gameplay. Record from the front and side at emergence, half growth, full growth, shake, shell break and settled core. Check the branch-to-ball gap in Unity first. The offline preview lacks soil occlusion and cannot establish a gameplay bug.
- Work on a temporary variant first. Keep the same tree rig, clip, object names, theme switch, hit detection, PlayMaker events, drops, room completion and time to next room. Do not alter Halloween or other snowballs.

## 2. Make the fruit belong to the tree

Use the existing growth curve and actual reveal events. Frame numbers below describe the reference clip at 30 fps. Never fire effects from a fixed delay.

| Moment | Target in the headset |
|---|---|
| Emergence, roughly frames 66–96 | Let a tiny green bud emerge with the visible snowball. Fade in by growing the geometry from zero. Hide all lights below soil. |
| Early growth, roughly frames 96–158 | Grow the leaf bases from the fork toward the lower surface of the ball. A few gold-green sparks travel upward along the trunk's green marking and enter the fruit. |
| Filling out, roughly frames 158–312 | Keep eight alternating long and short leaves. Curve them under the ball. Keep their tips in the bottom third of its silhouette. Leave a large clean white surface. Draw the six small lights inward and let them disappear by full size. |
| Full shell and shake | Hold the cradle steady at the fork. Allow the snowball to shake inside it. Avoid copying violent shell movement onto the leaves. |
| Actual break | Keep the base planted. Ease the tips outward over about 0.64 s while the existing core swells. Release one short burst of up to twelve sparks, gone by 1.15 s. Preserve the existing shell sound and fragments. |
| Afterward | Leave a quiet emerald cup with thin gold veins and snow tips, visible from the side. Stop animating when settled. |

If daylight shows between the branches and fruit in Unity, anchor the base to an existing animated fork transform or a small authored socket under the appropriate bone. Extend a short tapered green stem between the socket and the fruit underside as needed. Collapse it into the leaf base as the gap closes. Inspect at 0°, 45°, 90° and behind. If contact already holds, skip the stem. Never move the gameplay shell to compensate. Keep the leaves broad and gently folded. Reduce the gold if it resembles a metal crown.

## 3. Bring in the prototype and correct its weak points

1. Copy GreenheartShape.cs and GreenheartBloom.cs from this folder into the runtime assembly containing ShellGrows. Import GreenheartVertex.shader into the project shader folder. Create one shared material using 429/Greenheart Facets. Check the active render pipeline, both stereo eyes, depth occlusion, colour space and player shader inclusion. Keep a serialized material reference.
2. Add GreenheartBloom to Christmas Snow_Core alongside ShellGrows and CoreAfterShell. Assign the same Stone_Pumpkin MeshRenderer as ShellGrows and the shared material. Keep all new renderers visual-only. Verify the theme code never enables them for the pumpkin version.
3. Fix the prototype's tracking before tuning art. ShellGrows.KeepTo intentionally updates physics in steps. Expose a read-only TryGetVisualSphere(out center, out radius) from ShellGrows using the exact world place and radius * Share calculated in Follow. Invalidate on Finish and disable. During the full shell, use the restored shell sphere. Use the visible core bounds after reveal. Never use the stepped collider as the growing visual anchor. The underlying renderer's forceRenderingOff is normal while Growing Ball is visible.
4. Preserve continuity. Run after both existing LateUpdates. Hold the last valid pose across a one-frame handoff, blend leaf spread and radius into the smaller core over its existing swell, and keep the fork attachment fixed. Convert positions to mesh-local space correctly for scaled or rotated parents. Avoid the prototype's repeated reset of localScale after settling.
5. Mirror CoreAfterShell's shellSeen rule. Only emit the opening burst once after a real visible shell transitions to the revealed core. A missing shell, already grown tree, late theme activation or fallback reveal gets the settled cup without a burst. Clear state on reuse. Missing optional references should disable only the decoration and log a useful warning once.
6. Tune GreenheartShape.Build. Replace the abrupt size threshold with smooth emergence. Clamp spark travel to the visible trunk-to-fruit path and keep it clear of the player's eyes. Use the existing growth progress for gathering. Do not add a second animator, real-time lights, a full-screen flash, extra camera motion or a new wait.

## 4. Performance and verification

- Target one additional opaque renderer and shared material, under 256 triangles at peak, zero steady managed allocations per frame. Reuse mesh buffers and delegates. Stop rebuilding after the reveal. Verify no leaked runtime meshes, duplicate children or material instances after ten activations. Profile against the original in the same room. Trim sparks first if needed.
- Check a normal run, interrupted growth, early shake, pause/resume, reload, missing shell, repeat planting and switching themes. Confirm no double ball, blink, physics mismatch, burst on load, broken progression or Halloween decoration. Compare the pre-change and post-change completion events and timings.
- Inspect from arm's length and 3 m, seated and standing, in dark and snowy rooms. Verify actual PC VR and Quest builds when available. Report untested devices explicitly. Do not claim headset performance from the Editor.

## 5. Finish in the live game

After the Editor checks pass, apply the tested changes to the production Christmas branch of Pumpkin_Tree and any authoritative regeneration path. Preserve prefab GUIDs and existing references. Reopen the scene and plant the real spawned prefab. Remove temporary comparison objects. Keep an inspector toggle to disable just Greenheart and restore the prior presentation.

Return changed paths, test results, profiler measurements where available and one short same-camera before/after recording from the real planting sequence. Include a side view during early growth and a close view across shell break. Flag remaining clipping or device checks. The deliverable is the working in-game tree.

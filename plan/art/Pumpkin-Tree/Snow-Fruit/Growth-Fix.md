# 429 | Grow the snowball with the tree

Claude Code implementation brief · Christmas rooftop only · 26 December 2026

[Recorded sequence](Playtest-Growth.jpg) · 30:14.75–30:25.75, one frame per second, left to right. Private playtest reference.

## Diagnosis

The big ball rises almost fully formed. [Growth.csv](Growth.csv) measures the original stone proxy at 1.625 units high below ground, 1.680 by frame 120, 1.762 at 240 and 1.840 at 420. That is already 88% at the start. The recording shows a blue ball coming through the floor well before the branches catch up. The exact winter mesh dimensions need a Unity check.

Two separate objects matter in Assets/Prefabs/Items/Breakable/Pumpkin_Tree.prefab.

- Stone_Pumpkin is the outer shell. The Christmas theme swaps its mesh. It has a solid SphereCollider and PlayMaker logic. Preserve the shell's existing motion, shake, crack, fragments and timing.
- Snow_Core is the smaller, permanent visual inside the fork. ThemeSnowFruitTreeMenu.Core fits it to about 85% of the outer size and lowers it slightly. Assets/Scripts/Story/CoreAfterShell.cs hides it until the outer renderer disappears, then shows it at full scale and disables itself. This accounts for the second abrupt reveal.

## Desired sequence

The deposited Green gathers into a snow seed, the trunk lifts it, and the shell fills out as the branches wrap around it. The burst reveals the luminous heart already inside. Keep the existing pace and let the player keep moving.

| Moment | Outer visual scale relative to authored size | Direction |
|---|---:|---|
| First visible at the soil | 0.20 | Small glowing seed nestled in the existing green pool |
| Trunk first breaks through | 0.40 | Keep the seed in contact with soil or emerging wood |
| Fork catches the ball | 0.70 | Branches visibly support its lower edge |
| Before shell shake and crack | 1.00 | Reach the exact original size and pose before fragments appear |

These are initial art targets. Use a smooth monotone curve with eased endpoints. Inspect the actual first-visible, support and crack moments in Unity. The source animation spans 420 frames and Pumpkin_Tree_Animator.controller has state speed 0.5. Use evaluated clip progress for growth, not a separate seven-second timer. Verify against the actual break event, documented around 11 seconds. Finish the outer animation before that event even if playback speed changes.

## Implementation order

1. Inspect current theme bindings and record the baseline in both seasons. Check when the shell becomes solid, grabbable or hittable. Keep the original rig, root, health, slot transforms, seed counts, events, lights, collider and drops intact.
2. Animate the Christmas visual only. Reuse an existing visual-only transform if available. Otherwise use a single temporary child mesh renderer with the resolved Christmas mesh and shared material while growing. Leave the shell's renderer enabled for its existing visibility logic. Suppress its drawing with forceRenderingOff while the child draws. Follow the original renderer's enabled and hierarchy state, stop immediately on break, and restore its previous drawing state on completion or teardown. Avoid duplicate drawing. Never scale the whole Stone_Pumpkin transform or its parent bone.
3. Anchor growth to the support below. Scaling only around the centre will leave an air gap. Measure the actual bottom from mesh bounds in tree-local space. During emergence hold the visible bottom just inside the soil, then blend to the fork support as it rises. Return to exact authored placement at full size. Check front and side in motion. If a hand or projectile can hit invisible shell volume while the visual is small, use a small independent seed during the existing noninteractive lead-in and finish growth before contact becomes possible. Do not ship an invisible wall.
4. Smooth the second reveal in CoreAfterShell. Retain the current shell visibility test. Start at 0.90 of the core's own authored scale when the shell cracks, ease to 1.02 over 0.20 s and settle to 1.00 over 0.12 s. Keep its base seated in the fork. Cache the authored transform once, restore on disable, and reset the hidden state on reuse. Avoid the current self-disable leaving a pooled tree unable to replay. Do not count delayed initialization or a missing shell reference as a normal burst. Avoid a second growth from zero.
5. Keep the wiring in ThemeSnowFruitTreeMenu so re-running Christmas Setup 44 preserves it. Use existing green light and mist. No added particle systems, new lights, per-frame material instances or physics changes.

## Acceptance

Compare side by side with the recorded sequence. Check one complete growth at normal speed and scrub the emergence and shell break frame by frame. Verify no hovering, double ball, disappearing frame, mismatched debris or visible pop from standing and seated eye height. Test early tree destruction, two consecutive spawns, scene exit mid-growth, few versus six seed pieces and Everyday. Confirm original fruit release timing, 16 anchor positions, defense start, health, colliders and final silhouette. Report what was tested in Editor and what still needs headset verification.

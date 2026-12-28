# 429 | Snow Fruit Tree - Blender handoff

Start here for the Christmas tree upgrade — [Claude implementation plan](Greenheart/Claude-Implementation.md). The [original prototype](Greenheart/README.md) is a visual reference.

Follow-up from the December 26 headset recording — [smooth shell growth and core reveal](Growth-Fix.md). In the game since 2026-12-27: [progress](../../../../docs/429-fangs-and-tree-progress.md).

Build the Christmas visual for the rooftop defense tree. Preserve Everyday and all existing game behavior. Read CLAUDE.md and docs/429-Story.md. Start in a working copy outside Assets. Leave the master Bedroom_Walls.blend and active Pumpkin_Tree.fbx untouched until the replacement passes comparison.

## Reference order

1. [Turnaround](01-Turnaround.png) gives the front, profile, back and top. [Details](02-Details.png) adds the opposite profile, rear three-quarter, under-canopy intent, core, stem and snow cap. [Growth](03-Growth.png) describes the visual beats. These illustrations vary slightly. Use the front as the design guide. Mirror the right profile for depth if the left drawing conflicts. Do not flatten the tree to match a drawing.
2. Open [Growth-Reference.blend](Growth-Reference.blend) in Blender 5.3.1 or compatible. This is the actual existing tree and stone pumpkin with simplified preview materials, isolated from Assets/Blender/Bedroom_Walls.blend. It is a motion and scale reference, not an import-ready snow model. Scrub 0-420. Choose Front, Back, Left, Right, Top, Front 3Q, Rear 3Q or Eye level in the Outliner, then Ctrl+Numpad 0 to set the active camera. Front looks along Blender +Y. Confirm orientation against the Unity prefab. Inspect the canopy from below on both sides.
3. [Growth.csv](Growth.csv) measures the original evaluated mesh every 5 frames in Blender world space, Z up. [Unity-Slots.csv](Unity-Slots.csv) stores all 16 local positions under Pumpkin_Spawn in Unity, Y up. The parent's scale and rotation matter. Never paste raw CSV coordinates into Blender as world positions. Draw gizmos at the actual slot world transforms in a temporary Unity preview. For a Blender overlay, export positions relative to the prefab root after evaluating the grown pose, then use the project's axis conversion. If art and attachments disagree, preserve attachments.

## Build from the existing silhouette

- At frame 420 the source tree spans 5.980 x 6.367 x 5.605 Blender units along X/Y/Z. Its base is at Z -0.277 and top at 5.328. The stone proxy centre is near (0.007, -0.229, 3.077), vertical span 1.840. Preserve scale, root sink, rest pose, hit surfaces, bounds and the open central fork. Compare actual Unity snowball dimensions before finalizing clearance.
- Start with a warm chestnut flared trunk, large simple angular root planes and a broad Y fork supporting the core. Paint restrained sap channels from the roots to the fork. Keep the back quieter. Preserve the actual radial branch reach around the full 360 degrees. Avoid thin twigs, faces, vines, Christmas stockings, hanging decorations and pine silhouettes.
- Group the existing foliage visually into a high central crown, shoulder pads and low outer lobes. Leave open pockets for fruit. Aim for dark teal undersides that contrast with the white balls. Paint snow only on exposed upward planes in the grown pose, fading to cool blue on the lip. No snow under branches. Favor painted facets and existing material slots over a new transparent shell. Avoid white caps that float when leaves are thinned.
- Palette in sRGB: root shadow #613422, bark #A65326, edge #DF8B39, sap #B3FF52, underside #064942, canopy #06866E, maple accents #39D792, snow #F2F9FF, ice shade #B5C9ED, fruit underside #A79BD7. Use flat colours and broad gradients. No grain. Reuse Seed_Green_Light and Green_Mist. No point lights per fruit.
- Keep the large centre snowball separate from little throwable fruit. The centre catches green light at the base. Small fruit has lavender lower facets and no green core. A short curved stem is optional only if it stays with the tree, does not hover after release and never becomes part of the projectile. Keep all 16 anchors even though only a subset is visible in the front illustration. Never bake snowballs into the canopy.

## Rig and motion

Keep Pumpkin_Tree_Armature, skinned object Pumpkin_Tree and the NLA strip Pumpkin_Tree_Grow. Bone is the root. Bone.001 is its child and Bone.002 follows Bone.001. Stone_Pumpkin_Bone is a separate child of Bone. Copy the original weights, normals, UVs, bone order, bind poses and transforms. Keep material order Pumpkin_Tree then Pumpkin_Leaves. Do not export the separate Stone_Pumpkin prop. The Unity theme provides the winter replacement.

| Frames | Source motion | Art check |
|---|---|---|
| 0-120 | Core rises from below ground. At 120 its centre is near Z -0.13. | No loose fruit, floating snow or detached glow. |
| 150-240 | Tree top crosses ground near 150. Core reaches Z 1.71 at 240. | New fork must cradle the rising core. |
| 240-360 | Trunk extends, core reaches Z 3.01. | Keep the crown compressed. Check folded branch intersections. |
| 360-390 | Tree top rises from Z 3.28 to 4.39. | Read the unfurling silhouette from eye height. |
| 390-420 | Top reaches Z 5.33. Core stays near Z 3.08. | Preserve the late bloom and original gameplay-controlled fruit timing. |

The source is 60 fps, 7 seconds. Pumpkin_Tree_Animator.controller uses state speed 0.5, nominally 14 seconds with other multipliers at 1. Check actual runtime state timing. Do not bake half-speed into the clip or add a second scale animation. Retain existing hit jiggle, drop, break and cleanup events. Do not add a competing transform animation to the crown or slots.

## Implementation checks

1. Start with a seasonal material pass in isolation. Only use a new winter mesh if required to achieve the canopy. Keep existing object names and skeleton. An alternate mesh must be bound before SeedTreeLeaves reads it. Check ChristmasThemeSetup.cs, PumpkinTreeGreenMenu.cs, PumpkinTreeSetupMenu.cs, SeedTreeLeaves.cs and SeedTreeHealth.cs. Never overwrite the shared Everyday source to install winter art.
2. Preserve individually connected leaf islands. SeedTreeLeaves groups triangles by shared positions. Do not weld leaf clusters together or add detached snow triangles to the leaf submesh. Prefer painted cap colours on the same island. Keep Read/Write enabled. Test 4, 5, 6 and 9 seed pieces against the current baseline of 102, 170, 238 and 442 leaves. Preserve the health formula. Test seasonal swaps and leave the Everyday look unchanged.
3. Exports/Story/export_pumpkin_tree.py defaults to the live FBX. Use its explicit output override after -- for a disposable comparison FBX. Match -Z forward, Y up, no extra leaf bones, original NLA name and baked frame step. Do not run the default exporter against the live file during previews. The reference blend's Study materials are for viewing only.
4. Check tree growth in both themes, all 16 slots at full height, moving spawn anchors, fruit grab/release, collision, hits, falling fruit, death while fruit is growing, broken pieces, restart and room cleanup. Test in a dark room from 3 m. Profile the maximum leaf state with active fruit on Quest and PC VR. The source Blender tree alone has 4,787 triangles before runtime leaf multiplication. Keep costs near baseline and report measured differences.
5. Deliver a separate winter working blend, reference-matched camera captures at frames 150, 240, 360, 390 and 420, comparison FBX and Unity validation notes. Keep any untested platform marked pending.

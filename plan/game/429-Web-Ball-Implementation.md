# 429 | Low-poly spider silk set

Claude Code, implement this in the active 429R Unity checkout. Deliver the meshes, painted texture, prefab integration and verification in one pass. The approved sheet is [429-Web-Ball-Concept.png](429-Web-Ball-Concept.png). Open it before modeling. Match its front, side and back views. The bedroom at the bottom is a readability example only.

## 1. Scope and baseline

Keep both seasons, all existing combat values, grabbing, break logic, rewards and spawn behavior. A player should recognize the white shot, the violet poison shot and a potentially occupied cocoon at 3 m against snow or dark wood. No new gameplay or sounds. Prioritize silhouettes and material replacement over animation.

- Check git status, project version, local instructions and concurrent edits. Record before views in the current rooms and the actual projectile at full size. Use existing asset folders and exporter conventions. Keep source models and their .meta files intact. Use new mesh assets and update prefab references in place.
- Resolve GUIDs for Assets/Models/Bedroom_Stuffs/New_Web_Ball.fbx, Web_Ball.fbx in that folder, and all target prefabs. Inventory direct scene references, nested variants, runtime overrides and any broken-state copies. Review each before migration. Do not replace every use of Assets/Materials/Bedroom_Set_1_Mat.mat. It is shared by unrelated scenery.
- Record each target's local mesh bounds, pivot, axes, transform, renderer settings, collider, attachment, layer, scripts, FSM references and child anchors. Capture actual world diameters under parents. Check the installed build scenes and asset dependencies for additional variants. Record any that cannot be exercised.

## 2. Build two meshes in Blender

Use a single editable source with separate shot and cocoon objects. Keep a repeatable export or source file under the project's art source convention, outside Assets if that is how other Blender files are stored. Export only the intended meshes. Apply scale to exported geometry and match each original pivot and axis without moving the prefab. Check final triangulated counts after Unity import.

| Asset | Target | Hard cap including optional details | Design |
| --- | ---: | ---: | --- |
| Web shot, also used by bees | 120 tris | 160 tris | Tight spherical winding, web emblem on broad front wrap, one short tapered loose end |
| Cocoon | 220 tris | 260 tris | Plumper irregular winding, broad diagonal opening, dark inset, two optional amber eyes |

1. Start with a closed faceted dark core. Try an 8-sided shape with three latitude rings and two poles, about 48 triangles. Maintain a ball silhouette from all six axes. No transparent holes.
2. Build three prominent crossing bands on the shot. Start with 8 segments around each strip, two triangles per segment. Let short painted overlaps suggest the remaining wraps. For the cocoon use four or five bands with 10–12 segments each. Cover roughly three quarters of the visible core. Make the front bands broad enough to read from a distance.
3. Fit strips flush to the surface, lift at crossings and bury ends under the next wrap. Cut away hidden faces where safe. Check for flickering and backface holes. Paint edge highlights on the UV islands. Avoid solidify, subdivision, hair, cloth, bones, physical string and double-sided shaders. Make the loose tip a small faceted wedge under 15% of the diameter. Keep it out of the grip and collision geometry.
4. Leave a triangular dark opening on the cocoon. Make two tiny amber faceted eyes with pale centers in that opening only for confirmed spider occupants. Combine them into the same mesh/material for fixed occupied variants. If occupancy changes at runtime use an eye-free and eyed shared mesh swap on the existing state change. Unknown, empty or flea contents get the plain cocoon. Never add eyes to a projectile.
5. Keep the main ball diameter within 5% of the measured original on each axis. Preserve the center and contact surface. Recheck the large and small variants individually. If original axes differ, export an aligned mesh variant instead of rescaling gameplay roots.

## 3. Paint one small silk atlas

Use one 256 × 256 sRGB opaque base-color texture with mipmaps, bilinear filtering and suitable existing Quest compression. Author new UVs on the new assets. One UV set, one submesh, one shared material per renderer. Match the game's existing lightweight opaque shader. No alpha blending, normal map, live light, noise, grain or expensive glow.

| Use | Suggested sRGB |
| --- | --- |
| Silk edge / web emblem | #F7FAFF |
| Main wrap | #DCE7FF |
| Turned wrap | #A6BDF6 |
| Fold shadow | #788BD5 |
| Indigo gap | #30356D |
| Deep opening | #151933 |
| Eyes / center | #FFAC25 / #FFF3AB |
| Bee highlights / body / gaps | #F0DBFF / #B281F0 / #432364 |

Reserve the upper half for the silk strips and a slightly darker panel with a simple white web emblem. Use 5–6 spokes and two angular cross rings with strokes at least 3–4 source texels thick. Reserve lower cells for the core gradient, folds and eyes. Dilate island colors into at least 4 px of gutter. Use broad flat gradients and large color blocks. Check mip bleed and readability with bloom disabled. If the emblem shimmers, simplify it first.

Use a dedicated shared silk material for both white meshes. For bees reuse the shot mesh and tint the same texture with the dedicated purple material. Check the actual result under room lighting. If the tint makes it muddy, use a recolored copy of the same small atlas for the bee material. Never tint the shared white material at runtime or instantiate materials per shot.

## 4. Integrate in this order

Paths below are relative to Assets/Prefabs. Use Unity prefab APIs or Inspector and save only intentional differences. Preserve prefab GUIDs, root MeshFilter and MeshRenderer components, variant inheritance, serialized references and overrides.

| Prefab | Work and invariants |
| --- | --- |
| Enemies/Enemies_Smarter/Spider_Web_Ball | Assign shot mesh and silk material. Preserve root scale, radius, web addition, charge, gravity, giant scaling, swat logic and splat. Check shots during formation and flight. |
| Enemies/Enemies_Smarter/Bee_Poison_Sting | Inherit shot geometry. Explicitly preserve the violet look, trail, straight flight, poison, hold and damage settings. Verify the texture on Assets/Data/Effects/Bee Poison Web.mat even if it already exists. Check its other users before editing. |
| Bee_Poison_Sting_Small | Locate the variant by name and GUID. Verify inherited appearance and existing small-shot values. Remove only proven stale visual overrides. |
| Items/Breakable/Web_Ball_On_Web | Fit cocoon to web socket. Test XR grab, throw, damage FSM, break and release. Preserve Spider_Pos. |
| Items/Breakable/Web_Ball_On_Barrel | Fit to barrel surface. Test movement and break order with barrel intact and destroyed. Preserve Spider_Pos. |
| Items/Breakable/Web_Ball_On_Flea | Preserve all three Spider_Pos transforms. Trace release logic before selecting eyes. Check overlaps at the original scale. |
| Items/Breakable/Web_Ball_On_FleaBig | Preserve Flea_Pos and numbered anchors. Default to plain silk. Check large silhouette and all release positions. |

Check actual FSM actions and spawn scripts. Anchor names alone do not establish contents. Never roll a second random outcome for visuals or change an existing reward to justify the eyes.

### Keep the art after regeneration

Inspect Assets/Scripts/Enemies/Editor. Make minimal changes only to paths that can restore obsolete art.

- SmarterSpiderSetupMenu.cs currently sources the shot from Web_Ball_On_Web. Load the explicit eye-free shot mesh and dedicated material when creating it. Migrate existing prefabs separately because creation may skip existing assets.
- BeePoisonWebMenu.cs uses the bedroom atlas as the source for its material. Point creation at the silk material and handle the already-created purple material too. Preserve poison color, trail, shader properties and both variants.
- Review BalanceBeeBossesMenu.cs and KamikazeBeeSetupMenu.cs for earlier visual overrides. Keep their balance settings intact. Check PlayGroundSlimesSetupMenu.cs because it loads the shot prefab. Exercise any live slime consumer.
- If automating replacement, preflight all assets and abort cleanly on a missing reference. Provide a dry-run summary. Run the appearance pass twice, with zero new differences on pass two. Exercise broad historical setup menus only in an isolated copy if they rewrite unrelated content.

## 5. Optional polish after the static pass works

- Keep the white shot readable while charging. During flight only, try one small tapered mesh with two short silk tails totaling at most 12 triangles and roughly half a ball diameter long. Fold into the shot budget. Check orientation against velocity. Skip this if it adds per-shot renderers or overlaps the bee trail.
- Assets/Scripts/Enemies/WebBall.cs derives hit radius and effect size from transform scale. Never squash, spin or animate that root. Skip launch squash unless a visual-only path already exists. Do not disturb Hold, Launch, MakeGiant, Burst, TellEnd or hit events.
- On a successful swat only, optionally add three short, pooled silk fragments lasting 0.15–0.25 s through the existing EffectPool flow. Do not modify a shared puff for other users or trigger twice. Preserve the existing splat and audio. Use the correct variant color.
- If an occupied cocoon has a safe visual child, allow a tiny 2–3 degree wiggle on first approach, once per activation. Otherwise keep it still. Keep anchors and physics stationary. Clear any transient state when disabled, reused or broken. No per-object polling just for idle motion.

## 6. Acceptance and handoff

1. Compile and check the console. Compare before/after serialized values for all seven targets. Confirm no missing scripts, references, materials, prefab unpacking or unrelated scene changes. Verify unchanged bedroom props.
2. Capture front, back and side turnarounds, then player-eye views at 1 m, 3 m and 6 m in a dark room and on snow. Check with both eyes in VR when available. Verify the white ball cannot be confused with a snowball, and the purple ball remains clearly poisonous.
3. Test ordinary and giant spider charge, interrupted charge, launch, fist/held item/shield swats, player hit, scenery hit and miss. Compare web buildup, duration, hit radius and boss events to baseline. Test both bee sizes and any slime use. Ensure no duplicate trails, effects or damage.
4. Break each cocoon through its supported interactions. Confirm correct release count, position, contents, scoring and room progression once. Repeat after restart or reuse. Ensure no eyes remain floating.
5. Compare the same busy encounter before and after on available hardware. Record imported triangles, materials, draw calls, GC allocations and CPU/GPU frame times. Aim for unchanged base renderer count and no new per-frame allocations. Strip optional effects first if performance drops.
6. Save comparison images and a short report under plan/game/Web-Ball-Evidence/. Include exact changed paths, material and mesh counts, tested modes, known gaps and any outstanding headset checks. Distinguish Editor checks from Quest and PC VR tests. Leave unrelated work alone. Do not delete the original models or commit other people's edits.

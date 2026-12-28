# 429 | Two seasons, one Knight
### Claude Code production brief • 25 December 2026 • Quest and PC VR

Start on the rooftop. Work in the updated 429R project. Follow local instructions and ownership of UNITY_LOCK.txt. Keep original .blend sources, prefab GUIDs, scenes, unrelated edits and save data intact. Work in copies outside Assets for authoring. No automatic publishing. The owner will judge feel in a headset after the integration pass.

## Read this before touching a model

The GitHub snapshot reviewed is trantienhoan/429R at b1dfa3e3d1ba6d536aa6ba326254be14a2005d1b. See Exports/Remodel/REMODEL_LIST.md for historical model and broken-piece links, Exports/Xmas/XMAS_RESKIN_LIST.md for old theme rules, docs/429-all-gates-progress.md and docs/429-final-test-run.md for the latest gate integration. The owner's two-theme rules here override older art plans, especially stockings, obsolete cubes and differing gate numbers. Confirm local HEAD and uncommitted updates before using any filenames.

The CSV indexes 615 distinct prefab paths found in GitHub search. Search is capped and misses large Unity files, generated meshes and some indirect dependencies. A hit proves a file exists at that revision, not that it spawns. The older stage inventory is a second lead. Never bulk-replace assets from the list. The pictures are art direction, not texture maps or proof of the current silhouettes. Where a drawing invents a shape, expression accessory, limb, painted face on a tool or unrelated detail, the source wins. Keep the intended colour placement and expression.

### First checkpoint • establish coverage

1. Record branch, HEAD, dirty files, active theme and build target. Back up only touched assets with their meta files. Check theme switcher and kit builders for generated outputs that a rebuild would overwrite.
2. Write an Editor-only report outside Assets. Enumerate prefab, model, mesh, material and animation assets via AssetDatabase.FindAssets. Start dependency walks at enabled build scenes, GAMESTAGES, room data, theme catalogs, Resources and any addressable groups in use. Traverse nested prefabs and variants, inactive children, pooled spawns, PlayMaker references and script-assigned objects. Include MeshFilter, SkinnedMeshRenderer, sprite faces, particle meshes, broken drops, LOD groups and collision-only meshes.
3. Log runtime renderer paths and original asset GUID plus local file ID during staged Play Mode visits. Cover the intro, all randomized room variants, special stages, final boss and ending, both modes of every gate, standalone Back Road, shops and previews. Capture both real theme configurations in clean worktrees or backed-up project copies. Runtime toggling alone missed portions of the rooftop, fighters and bowling island in the previous test.
4. Join results against Prefab-actions.csv and Stage-model-links.csv. Group by mesh plus material override. Record active, indirect, editor only, retired or unresolved. Add missing rows with scene, spawn owner, mesh, material slot, texture, UV channel, triangle count, linked broken parts, theme, proposed change and verification status. Do not revive retired challenges. Keep unknowns untouched until traced.
5. Save comparable eye-height before shots and profiler captures. Make one reversible sample each of a wall, a breakable and an enemy before expanding their families. Test project reimport and rebuild. Use separate local checkpoints after each phase.

## Non-negotiable visual rules

Everyday means Halloween pumpkins. Christmas means snow. Keep the existing wrapped candies, hats and clover artwork, models, colours and effects untouched. Check shared material consumers before editing. Never paint over a protected atlas region. No Christmas stockings anywhere, including prints, decals and generated decor. No vines on the snowman boss.

Use broad candy-like facets, one bright face, one saturated side and a soft darker base. No grain, fine scratches, noisy AO or photoreal textures. Use Palette.csv as proposed sRGB targets. Preserve existing UV islands and padding. Repaint in place on copies of the existing maps. One shared palette per compatible family, existing material slots and shader pipeline. Prefer opaque surfaces. Avoid material instances per enemy, per-object lights, full-screen bloom and transparent outline shells.

Freeze names, paths, pivots, transforms, dimensions, rig, bind poses, bone weights, blend shapes, mesh IDs, UVs, submeshes, socket alignment and animation clips. Keep colliders, centers of mass, joints, XRI grip points, hit windows, projectile origins, spawn anchors, NavMesh and game rules. Default to repainting. Any faceting must keep silhouettes and existing vertex bindings. No auto-decimation or re-unwrapping. Reuse both existing seasonal bodies where required. If a counterpart is absent, mark it for matching authoring from 429 source rather than deforming a live rig. Keep intact and broken versions consistent.

## 1 • Rooftop and motion

Use the Clover Citadel modular sheet for components and Christmas Rooftop for illumination. Earlier fortress images show superseded stone cubes. Retain current gate trees and current gameplay. Check Assets/Scripts/Rooms/Editor/RooftopKitBaseMenu.cs and the live selector for Rooftop_Base_Kit versus Rooftop_Base_Z. Preserve Rooftop_Base_Pos and Rooftop_Kit_Joints.asset. Update the sources used by rebuilds.

- Start with Center, Block_0, the two battlement blocks, gap, short and long corners. Lift black floors to slate blue. Paint a broad lighter lip and violet underside, align seam values across rotated joins. Retain the clover exactly. Everyday uses dark indigo stone with copper-lit edges. Christmas uses cool lavender stone, pale snow floor and blue side planes. Snow sits only on exposed upper surfaces. Check internal faces, wall undersides, thresholds, seams and every tabletop.
- Gate and Light_Pole get warm amber cores in dark housings. Glowing_Rock_1–3 keep their existing gameplay colours. Leave the tree interaction volumes clear. Keep Gate 1 Archery and Infinity Hammer, Gate 2 Boxing Arena and Fight Club, Gate 3 Ball Valley and Snow Bowling. Back Road remains a separate entrance. Verify its sign from spawn. Keep all Knight boards legible against both skies.
- Motion is decorative and optional on existing visual-only children. Start with a shared slow lantern emission curve of ±6% over 3 seconds and a 2° banner-tip sway over 4 seconds with staggered phases. On tree impact, use the existing hit event for a brief warm edge flash that settles in 0.2 seconds. Reset on disable. No new Animator per wall, moving scenery underfoot, moving colliders, camera motion or modifications to existing clips. Skip any part controlled by animation already.
- If the cloud system exists, retain the calm white to combat charcoal change. Keep the cloud layer below the skyline and separate from the white floor. Never change floor brightness during a throw. Check close, 3 m and opposite-gate sightlines. Walk all seams, hit all trees, open and exit every gate and restart the rooftop.

## 2 • Storage and bedroom

Trace Bedroom_Kit_Base and its generator. Use the storage sheet's timber-and-plaster frame with an amber door latch and simple recessed panels. Everyday gets pumpkin ochre plaster and deep blue night fabric. Christmas gets cream plaster, navy star fabric and a cool window. Match modular door, boarded opening and lock extents. Keep chains, lock visibility and interactive handles. Avoid snow indoors. Test entry and return, hidden targets, boxes, random room variants and the chained door.

## 3 • Living room and playroom

Trace Livingroom_Kit_Base. Use petrol-green wainscoting, brass trim and chestnut floor. Keep the hearth warm in both themes. Swap wall motifs and framed paintings from pumpkins to snowy story scenes on the exact same surfaces. Keep original picture crops, frame ratios, puzzle tile UVs and readable piece boundaries. Make the playroom center quieter than the toys. Preserve stack dimensions, balance and grab access. Confirm sofa silhouettes, corners, openings and shelf sightlines in all layouts.

## 4 • Furniture and throwables

Inspect the shared Bedroom_Furniture_Set1 albedo and theme overrides before repainting. Beds and pillow share seasonal textile colours. Keep one shape for each. Keep boxes identical year round. Differentiate loot boxes using their existing latch, band or badge. Preserve lids and fracture seams. Use contrasting spines for books. Pair every intact prop with its drops. Maintain grab, throw, impact, break and reset behavior. Test both hands and repooled props. Check all table variants including metal, magic-hat, lair and small ones for zero snow.

## 5 • Weapons

Use Weapon-guide.csv and the individual cards. The same finish applies year-round, including the candy cane weapon. The pillow is the explicit textile exception. If Hammer_Pillow shares bed material, isolate the pillow region and keep the grip neutral. Do not give weapons an AI mood system. A second view means an optional existing hit, block or draw highlight only. Keep shaft, grip, impact face and release direction readable from first-person view. Match shop and selection previews to the actual item. Verify both grips, throw and release, continuous hammer replenishment, aiming, bow draw, projectile origin, shield block, returns and drops.

## 6 • Enemies

Use Enemy-guide.csv. Four views per card read left to right, Everyday CALM / ATTACK above Christmas CALM / ATTACK. Repeated rows for slimes are intentional. Follow the brief over any incidental image differences. Keep variant sizes, hats, existing face sets and user-drawn faces. Do not bake faces over custom art. Use the existing expression layer or reserve the non-face accent only for custom faces.

Drive the expression from the existing combat state. Spawn, patrol and recovery use CALM. Enter ATTACK on committed wind-up, hold through active damage, clear on cancellation, stun, defeat, phase reset and pool return. Reapply on reuse and theme change. No independent timers that misrepresent damage. Use shared face variants on the same UV layout or existing face indices. Preserve the distinction between attack, damage flash and stun. Dark sockets and upper lids should carry the expression even in grayscale. Keep bright pupils visible without bloom. Use plum lower planes, cocoa feet and coloured cuffs against snow.

For the giant, retain pumpkin_boss_Z naming and check the Doom variant separately. Inspect ThemeSnowArmMenu.cs, Snowman_Boss_Z.asset, Snowman_Boss_Parts.fbx and Snowman_Arm_Ball.asset. Keep articulated faceted snowballs, round fists and the arm break sequence. No tendrils. Check that the face follows the head independently of hat wobble. Repaint without reparenting rig nodes. Verify slam, throw, arm loss, stun, snowball supply and defeat.

## 7 • Only with time left before local noon

Prioritize hit readability over decoration. Inspect Enemy_Hit_Splash, existing Hit_Splash variants, Stun_Stars, web ball, poison sting, Smoke_Puff and Snow_Arm_Puff. Reuse pooled systems. Try 4–8 opaque chips for 0.15–0.3 s per nearby impact, cap simultaneous bursts and reduce distant effects first. Keep sparks away from eyes, projectiles and prompts. Compare worst-case overdraw in both eyes. Leave music unchanged for this pass. If time remains, list current cues and check that the danger cue, voice and hit feedback remain audible.

## Release checks and time management

Use Asia/Ho_Chi_Minh local time. At start record minutes until 12:00. Reserve the last 20% for integration and reporting. Work in order. Finish a tested rooftop slice before widening. If behind, leave an explicit remaining list and skip optional effects first. Do not promise a complete rebuild by noon.

For each phase compile, inspect missing references, compare transforms and material counts, test one real spawn and return and capture before/after. Test a full theme round trip on a clean copy. Compare actual imported triangle totals, materials, draw calls, GPU and CPU frame time, memory and transparent overdraw with baseline at identical resolution and refresh. Default to zero added triangles, renderers and material slots. Check worst cases with a swarm, smashed furniture, infinite hammer spam, boxing and the final boss. Report regressions and revert just the offending art.

Headset checklist for the owner: test native Quest separately from PC VR if both targets exist. At 3 m in a dark room and against the Christmas floor, randomize ten calm and attack views per family. Target at least nine correct calls without relying on colour, then confirm in motion. Check eyes and mouth in both lenses, controller alignment, snow contrast, face wobble, frame timing and comfort. Mark any untested target pending.

Deliver local change log, screenshots per phase, completed inventory with unresolved links, test outcomes per platform and rollback locations. No gameplay changes, no deletion of shared assets and no publish.


### Exact project checks

Of the 615 paths, 599 sit under Assets including one XRI example. The remaining 16 are backups outside Assets. Exclude backups and samples. The 227 historical stage rows provide additional leads and overlap the index.

- Assets/Themes/Christmas/Decor/Xmas_Stockings.prefab exists. Check Assets/Scripts/Themes/ThemeDecor.cs and Assets/Scripts/Themes/Editor/ChristmasThemeSetup.cs. Remove stocking placement and regeneration, keep the source file. Verify Christmas after a rebuild. Check ThemePresentBoxMenu.cs for unwanted seasonal changes to shared boxes.
- Check ThemePack.cs, ThemeState.cs, ThemePictures.cs and RandomFace.cs before introducing any alternate materials. Trace FaceReactions.cs and the Face Workshop. Prefer extending the actual state path. Preserve authored faces and all hand-painted player images.
- Inspect BedroomKitSetupMenu.cs, LivingroomKitSetupMenu.cs, KitWallpaperMenu.cs and ThemeHolidayJigsawMenu.cs. Inspect ThemeBoxingSnowmanMenu.cs, ThemeGateSnowMenu.cs and ThemeBackRoadSnowMenu.cs for special-case renderers that bypass the normal theme swap.
- The art pack covers families. Share the appropriate sheet across small, fat, giant, smarter, tree and boss variants, retaining all existing distinctive accessories. Never infer an active enemy from a card. Use the current scene and spawner inventory to resolve ambiguous roles.

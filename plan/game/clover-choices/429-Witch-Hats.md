> Reference copy • [Open current project source](../../../docs/clover-choices/429-Witch-Hats.md). If the files differ, use the current source.

# 429 | Witch hats and snow-free tables

Claude Code, implement both tasks in the Unity project. Model the new room-choice hats in Blender, replace the old visuals in place and remove snow from every tabletop in the game. Make both changes survive regeneration and theme switches. Read project instructions, inspect the working tree and preserve concurrent edits. Deliver the source models, Unity changes, verification and screenshots.

## Visual reference

![Use the blue and green hats at the bottom as the modeling reference](../../../docs/clover-choices/Knight-Choices.png)

Use the two hats on the wooden table at the bottom of this image. The goal is the same silhouette, clean colors and readable gold buckle at actual VR viewing distance. The cards above the hats are a separate UI feature. Keep them intact. The illustration shows two hats, while the live selection system also uses black. Give black the same construction in charcoal.

## 1. Audit the three active choices

Compare the [existing two-hat capture](../../../docs/clover-choices/review/02_two_hats.jpg) and [additional angles](../../../docs/clover-choices/review/03_hats_more_views.jpg) with the target above. Preserve the existing review files and capture new comparisons separately.

Start with Assets/Prefabs/Items/Hat_Blue.prefab, Hat_Green.prefab and Hat_Black.prefab. Capture their world-space bounds, local pivots, rotations, spawn directions, material slots, renderer, MeshCollider, XR grab settings, attach transforms and PlayMaker dependencies. Record before screenshots with two and three hats. Check nested overrides in both original rooms and Lair variants.

- Assets/Scripts/Adventure/RoomSets.cs, HatOffer, waits for the exact child names Hat_Green(Clone), Hat_Blue(Clone) and Hat_Black(Clone). The three-position table currently offers green and blue at Hat_1_Pos and Hat_3_Pos. The two-position table offers green and black at Hat_1_Pos and Hat_2_Pos. Keep positions, names, prefab GUIDs, roots, FSM state names, skull mapping, random choices and saves unchanged. Never hard-code room type from hat color.
- Check Assets/Prefabs/BedRoom/Bedroom_Coffer+Magic_Hats.prefab, Livingroom_Table_2+Magic_Hat.prefab and Assets/Prefabs/Lair/Lair_Hat_Table.prefab and Lair_LR_Hat_Table.prefab. Trace direct and generated spawns in Rooms/Editor/MagicHatsSetupMenu.cs and the Lair builders.
- Keep the selection hats distinct from sleeping hats, Recipe_Hat, decorative tower and house hats, enemy hats and Santa hats. Follow actual references before changing any other asset. Never globally overwrite a shared legacy hat FBX.

## 2. Blender modeling brief

Build a reusable low-poly master with two hand-shaped tip directions. Save the editable source and optional export script under Tools/Art/WitchHats outside Assets. Export Unity-ready meshes to Assets/Models/RoomChoiceHats. Reuse existing project materials where appropriate.

| Variant | Crown and brim | Tip as viewed from the front |
| --- | --- | --- |
| Hat_Blue | Royal blue, suggested #305BC5, navy underside | Bends left and dips down |
| Hat_Green | Leaf green, suggested #369446, forest underside | Bends right and dips down |
| Hat_Black | Charcoal, suggested #343345, cool violet highlights | Shorter hooked tip with a pronounced downward curl |

Match the image in game lighting. Color values are starting points. Keep black readable against a dark room. The silhouette should resemble a little soft wizard hat even in grayscale.

1. Use brim diameter D as the unit. Start with total height 0.65–0.72 D and crown base diameter 0.55–0.60 D. Fit the old footprint and clearance under the floating room plaque first. Keep the brim broad, with a slightly lifted lip, subtle undulations and a flat central resting area. Close the underside so it looks finished when lifted and inspected.
2. Use a 12–16 sided brim and tapered, faceted crown. Shape five or six progressively smaller rings along a curved centerline. Keep the bottom nearly vertical, then lean the upper third sideways, kink it once and let the last point droop. Add one or two natural folds at the bend. Avoid a tall rigid traffic-cone shape.
3. Wrap a warm yellow-gold band around the crown just above the brim, about 0.10 D tall. Add narrow gold piping around the whole brim, roughly 0.015 D thick. Keep gold visible from above at a standing player's angle.
4. Center a chunky square gold buckle at the front, about 0.19 D wide with a beveled frame, recessed dark center and bright upper edge. It should be the strongest detail after the tip. Keep the rest clean, without lettering, extra badges, snow or hanging ornaments.
5. Use low-poly facets, restrained highlights and broad color regions. Aim for 400–800 triangles per hat, a single opaque material slot and shared palette where practical. Use no extra lights, simulated cloth or added particle systems. Apply transforms and normals, check the mirrored version for reversed faces and export only intended geometry. Keep the master editable.

## 3. Replace the visuals safely

- Prefer swapping the MeshFilter and material on the existing prefab renderer. Match the original pivot and orientation in the export or a visual-only transform. The current roots are scaled around 0.7. Preserve root transforms, XR interaction layers, collider behavior, mass and gravity. Blue already uses different render and collision meshes. Inspect both before changing either.
- Keep the original collider if it fits. If the brim is frustrating to grab or clips the table, fit a lightweight convex proxy or simple compound shapes around the brim and lower crown. Keep existing triggers separate. The bent tip must not push another hat, lift itself on spawn or trigger a choice. Test the grab from the brim and crown.
- Face the buckle toward the usual approach on each table. Verify the tips do not overlap adjacent hats, cover the room preview or obscure the skull. Keep the hidden reveal concealed until the original selection event. Preserve GrowthParticles, Rooms/MagicHatAura.cs and the current lift, throw, skull reveal, sound and cleanup behavior. The aura should fade on grab or displacement and stay off. No added confirmation prompt.
- Test the active Adventure picker and older random-room path. Retain all three colors even where only two appear. Confirm any setup tools regenerate the updated look without replacing player-facing prefab references.

## 4. Remove snow from ALL tabletops

This is a separate global art requirement. Every tabletop must show its intended clean wood, metal, cloth or other finish, including outdoor tables, inactive variants, tables spawned later and broken top fragments. Keep the Christmas theme, ambient falling snow and snow on unrelated surfaces.

### Fix the known source first

1. Check which theme is active and record current overrides. Inspect Assets/Data/Themes/Christmas Theme.asset. At audit time five entries are tagged **Hat Table Snow**. They affect the two Lair choice tables and their two _Drop prefabs, including Livingroom_Table_2_Drop.000. Resolve targets, renderer paths and material slots before editing.
2. If Christmas overrides are currently applied, restore the original slots with the existing theme revert workflow before removing those mappings. Preserve unrelated scene edits and overrides. Verify original wood and cloth references, including Lair_Wood_Aged_Mat and Sofa_Furniture_Mat. Preserve any other Christmas styling that is unrelated to snow.
3. Change Assets/Scripts/Themes/Editor/ThemeHatTableSnowMenu.cs so its setup command no longer adds snow. Prefer converting it to a repeatable audit and cleanup command with dry-run output. Check callers, aggregate setup and generated assets. Remove obsolete table snow mappings using the theme's normal editing APIs. Do not leave serialized snowy materials on active prefabs after removing their revert records.
4. Search for the three Hat_Table_Wood_Snow_Mat_Xmas, Hat_Table_Cloth_Snow_Mat_Xmas and Hat_Table_Top_Snow_Mat_Xmas material GUIDs. Remove remaining table assignments. Leave shared assets intact unless verified unused. Never disable the global snow shader or edit shared wood to fix a single table.

### Audit the rest of the project

- Enumerate project-owned prefabs, nested instances, scene overrides, theme swaps and runtime builders. Search names and actual renderer roles. Include work tables, living room tables 1–3, small and metal variants, both hat-table families, the coffer used as a choice table, Lair tables, rooftop tables, playground and house work/anvil tables, minigames, Dreamland and their broken equivalents. Include table surfaces with unexpected names. Avoid changing chairs named Work_Table_Chair, unrelated objects resting on tables, vendor samples and backup exports.
- Inspect shader snow-on-top flags, snowy material overrides, generated snow caps, separate snow meshes, decals and runtime application. Check generic snow setup and cap generators for reapplication. Exclude verified tabletop renderer paths or material slots at generation time. Avoid broad substring exclusions or filtering only the currently active scene. If the top shares a material with snowy scenery, use a clean per-slot assignment or table-specific material. Preserve collision, interaction, breakability and drops.
- Report each affected asset, renderer path, source of snow and action taken. Include table families verified already clean. Run the audit again after theme regeneration. No table snow should return.

## 5. Acceptance tests and handoff

- Compile runtime and Editor assemblies. Confirm no new console errors, missing references, lost materials, duplicate objects or unrelated scene changes.
- Capture all three hats from front, side, above and below, then the two- and three-hat arrangements from seated and standing eye heights. Verify gold trim, brim clearance, room-card readability and actual selection with either hand. Lift, drop and throw each color. Reopen a saved room and verify exactly one correct room choice and one skull reveal.
- Test Christmas → Halloween → Christmas, scene reload, table respawn, table destruction and a second setup pass. Inspect intact and broken surfaces in both close and wide views. Verify bare tops everywhere and retained snow on adjacent scenery. Record any content unreachable in the available build.
- Compare triangles, materials and draw calls with the old hats. Save screenshots and an audit report in docs/clover-choices/hat-review. Return the changed files, Blender source, import steps, completed tests, untested headset checks and rollback instructions. Keep changes local.

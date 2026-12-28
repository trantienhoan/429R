# 429 | Castle skulls

Claude Code handoff · 26 December 2026 · concept and static audit only

![Eight skull designs](Skull-Family.png)

## Start with the shelf

Build Chip and Grump in Blender first. Put both on a bedroom shelf next to the existing candle, then capture the trio at hand distance and 3 m in a dark room and against Christmas snow. The goal is for players to recognize a throwable, a magic choice and a threat without reading text. Use the [castle door fixture](../Doors/Skull-Candle.png) as the family reference. Leave the shipped door, weapon paint, hats and clover alone.

Use one broad, slightly flattened dome, two deep sockets, a little inverted heart nose and three square teeth. Give the back a recognizable bevel so it looks finished when turned in the hand. One chipped tooth gives Chip a lopsided grin. Grump has heavy sleepy lids that still read as harmless. Reserve glowing sockets for the giant. The purple candle keeps its existing meaning. The sheet labels are for artists only.

Suggested shared swatches in sRGB

| Surface | Base | Shadow or accent |
|---|---|---|
| Warm bone | #FFE2B5 | #BD865A |
| Socket | #27192C | #49304A |
| Candle | #FFB743 | #FFF2A0 |
| Curse and chaos | #8F43CE | #DA94FF |
| Stuffs | #4E6BC4 | #48EFFA |

Keep the lower edge tan against snow. Use broad flat facets, one bevel on visible edges, recessed dark socket caps and baked gradients. Masks need real openings. Avoid extra light sources, bloom dependence, transparent shells and per-instance materials. Use the existing shared palette where possible. Preserve UVs for retained geometry and match existing atlas regions for new faces. Make a separate shared swatch material only if needed.

## What is in the project

The [inventory](Skull-Inventory.csv) counts direct serialized file references, excluding recovery scenes from the main count. The [usage list](Skull-Usage.csv) includes named objects, source files, dependencies and recovery scenes for traceability. [Mesh estimates](Skull-Meshes.csv) come from FBX polygon indices before Unity import. These are counts per source file, independent of instance count.

54 skull-named files including audio, examples and editor content. 19 skull-named prefabs under Assets/Prefabs. 15 skull-named FBXs under Assets/Models including one dedicated collider and one five-piece debris file. The main 2 Game Scene references Skull_And_Candle and Random_Breakable_Skull directly. Follow nested room and enemy references too. Name and GUID searches cannot establish which variants spawn, identify every unnamed painting, or detect all runtime loads. Verify in Unity before replacing anything.

## Swap by role, in this order

| Pass | Sources and targets | Work and constraints |
|---|---|---|
| 1 · Loose props | Livingroom_Stuffs/Skull_2 and Skull_3 → matching breakable prefabs | Chip and Grump respectively. Aim for 350–550 triangles each, currently about 1,056 each. Keep pickup shape, flat resting base, sockets for drops and hit behavior. Check Random_Breakable_Skull, shelves, tables, lair variants and the direct mesh in Play_Ground_Z. Leave XRI example SkullProjectile untouched. |
| 2 · Candle | Bedroom_Stuffs/Skull_and_Candle → Skull_And_Candle | Fit Chip beneath the existing wick. Mold three broad wax drips into the crown. Keep CandleFlame, sparks, point light, base height and break timing. Check both Jenga block types and bedroom furniture. Target 500–750 triangles. |
| 3 · Magic hats | Skull_Blue → Skull_Stuffs, Skull → Skull_Chaos | Give Stuffs square sockets and a flush blue diamond. Give Chaos a single jagged purple inlay and uneven sockets. Readable by shape when color disappears. Keep SkullReveal spin, overshoot, near trigger, FSM growth, smoke, drop positions and room mapping. Skull_Pumpkin already switches pumpkin and snow art. Preserve both variants. |
| 4 · Enemy fittings | Skull_Mask.000 → seven bee and cockroach prefabs. Skull_Mask.001 → Pumpkin_6 and Pumpkin_6_Chaos. .002 and .003 → Pumpkin_6 1 and Pumpkin_6 2 | Fit the same thin curved mask to each original mount separately. Preserve individual cutouts and pivots. Check front, profile and attack frame to keep eyes, hat and mouth visible. Spiders use the full Skull.fbx in several prefabs. Use a neutral Chip form there, preserving their mount and enemy silhouette. Check enabled overrides in both themes. |
| 5 · Playground | Giant_Skull and Skull_Mini | Keep the giant broad and heavy. Paint violet inside the sockets and pulse once just before an existing ghost emission if the event is available. The ghost on the board illustrates the existing spawn. Preserve jiggle, hit, drop, bush and regrowth behavior where configured. Both FBXs currently estimate 2,056 triangles. Aim for 1,200–1,600 giant and 250–400 mini. Leave Giant_Skull_Collider unchanged. |
| 6 · Breakage | Furniture_Drops/Skull_drop → Skull_drop, Hammer_Skull_drop, all three candle prefabs and Boong_Gun | Match the new bone underside on five original pieces. Keep five mesh bindings, existing piece pivots, force, sound, lifetime and pooling. Aim for 450–700 triangles total versus 1,572. Check gun and Hammer_Boong_Bone separately before sharing replacements. |

All budgets are starting targets. Prioritize a clean silhouette and compare actual Unity stats before claiming a performance gain.

## Protect existing work

- Skull.fbx has seven direct consumers including Whack_Machine, Spider White, TheSpider, TheSpider 1, Spider_Boss_PumpkinButt, House_Skull and Skull_Chaos. Never overwrite this shared source with the Chaos design. Bind the special mesh only on the magic prefab. Preserve Whack's danger rim, hit effect and Christmas coal wherever this mode remains reachable. Do not re-enable retired challenges.
- Castle_Skull_Door.asset already feeds Door_1-4_Set. Skull_Gun.asset and Skull_Bullet.asset already feed Boong_Gun and Boong_Skull_Bullet. Verify visual consistency only. Keep the revive coin skull legible with its existing red result and orientation. Leave Fairy and Fire_Woods_n_Cauldron particle art, sounds, editor watermarks and sample assets intact.
- Skull_Candle_Purple, Skull_Candle_Purple_Big and all four House_Skull* prefabs have zero direct consumers outside recovery in this scan. Check runtime string loads and editor setup menus first. If active, reuse the matching visual, retaining purple wax, wick scale and the original big candle mount. Leave dormant assets available. The same check applies to skull_cross.png.

## Implementation and acceptance

1. Read CLAUDE.md and current progress notes. Inspect current changes and preserve concurrent work. Capture baseline prefab paths, renderer targets, mesh file IDs, material slots, parent transforms, bounds, overrides and active states. Inspect setup scripts for rebinding on regeneration.
2. Save editable Blender sources alongside existing project art sources. Import new visual meshes separately. Keep original GUIDs, prefab names, all child paths, local origins, scale, animations and gameplay components. For nested FBX instances use renderer mesh overrides where supported. Never unpack the entire prefab or replace a collider to change a visual. Make the editor swap repeatable, with a dry run that reports missing bindings and skips unknown overrides.
3. Test each pass before moving on. Force each hat outcome including seasonal Pumpkins. Confirm the room advances once, even with near touch. Grab, throw and smash both loose skulls, inspect fragments and reload. Check candle flames while blocks fall. Inspect enemy attacks and deaths, giant ghost emission and respawn. Test existing coin, gun, hammer and door interactions. Reopen saved prefabs and verify no missing references or material instances.
4. Check PC VR and Quest in both themes. Compare batches, triangles and frame time with the same room seed and view. Include a busy shelf break. Record headset checks still pending. Save before/after views and a list of changed bindings in docs. Roll back individual swaps from that binding list if a visual obscures cues or changes physics.

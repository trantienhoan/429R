> Reference copy • [Open current project source](../../../../Exports/Remodel/ROOFTOP_KIT_PLAN.md). If the files differ, use the current source.

# Rooftop kit: where it is + plan to redo the rooftop (2026-12-01, PLAN ONLY, waiting for the user's go)

## Where the kit is
Only in Blender (nothing exported, nothing in Assets/, nothing in 2 Game Scene or Rooftop_Base_Z):
- `Exports/Remodel/Rooftop_Cubes_Blockout.blend`: the user's kit + assembled layout (collection "Here", objects at
  x >= 15: plaza middle (41, 0), west-arm block (29, 0), gate (25.4, 0)). Made 11-16 by
  `Exports/Remodel/tools/rooftop_cubes_blockout.py`, edited by the user 11-17 (commit 7ef7758f).
- `Exports/Remodel/Rooftop_Colour_Test.blend`: the same kit coloured with the palette (auto UVs, runes, lanterns),
  made by `tools/colour_test.py` 11-17, **last edited by the user 2026-11-24** (commit 5f4b54a3): the newest version.
- Palette atlas: `Exports/Remodel/Palette/Rooftop_Palette.png` + `Rooftop_Palette_Emission.png`; runes:
  `Exports/Remodel/Rune_Library.blend`.
- Pictures: `Exports/Remodel/colour_test_renders/night_bird.png` (the coloured kit), `rooftop_cubes_renders/`
  (top view next to today's rooftop, eye level). Design: `Exports/Rooftop_Concept/PROMPTS_v2_cubes.md`; look +
  checklist (all unticked): `Exports/Remodel/ROOFTOP.md`.
- If the user built more pieces on the second PC, they were not pushed (only one branch, no stash).

## The pieces (sizes from the scripts; the user may have changed them in Blender since)
| Piece | Size |
|---|---|
| Block_0: floor cube | 8 x 8 m top, 4 m deep, 0.25 m bevel |
| Battlement | low wall 0.5 m high, 0.6 m thick; merlons 0.8 m wide up to 1.1 m, one every ~1.6 m; outer edges only |
| Gate | 2 towers 1.4 x 1.4 x 4.2 m, 4.8 m apart; arch 6.2 x 1.2 x 0.9 m at 3.9 m; 7 bars; stone pumpkin keystone |
| Center: ring stage | two-step dais r 3.2 / 2.5 m, 0.2 m steps, gold rune ring r 2.2 m (the tree grows in it) |
| Light_Pole | stone post with a hanging lantern (glow) |
| Cube_1/2/3 | loose small cubes (decor, stacked) |
| Glowing_Rock_1/2/3 | cream glowing stepping stones, ~1 x 0.8 m |

Layout: 2 x 2 plaza (16 x 16 m) + N/E/W paths of 1 cube (8 m) + the start path of 2 cubes (16 m) south, a gate at
each path end: 32 m E-W x 40 m N-S.
Today (Rooftop_Base_Z, measured): floor x -15.6..15.6, z -34..15.6; the 4 gates only ~6 m from the middle.

## Plan (each step tested before the next; the old rooftop stays as the fallback)
1. **User picked `Rooftop_Cubes_Blockout.blend` as the final kit (2026-12-01).** Export from it, not from
   Colour_Test; the palette colouring in Colour_Test was only a test (the look/colours still to agree on).
2. **Export: DONE 2026-12-01.** `tools/export_rooftop_kit.py` (headless, never saves the .blend) wrote 12 FBX, one per
   piece at the user's own pivot, to `Assets/Models/Rooftop/Kit/Rooftop_Kit_<piece>.fbx`: Block_0, Battlement_block_0,
   Battlement_block_1, Gate, Center, Cube_1/2/3, Glowing_Rock_1/2/3, Light_Pole (all had their own UVs; Center's Smooth
   by Angle applied). The user's placed copies (5 blocks, 3 battlements, 1 gate; plaza middle (41, 0)) are in
   `Exports/Remodel/Rooftop_Kit_Layout.json` (Blender space; Unity = (-x, z, -y)). **Look: today's rooftop stone
   (user's pick):** the export's slots Rooftop_Floor / Rooftop_Wall / Rooftop_Metal + box UVs at today's scale (floor
   12.7 m, walls 6.4 m per repeat) wear Rooftop_Cursed_Mat / Rooftop_Wall_Mat / Bedroom_Metal_Mat in Unity.
   To re-export after a Blender change: `blender -b Exports/Remodel/Rooftop_Cubes_Blockout.blend --python
   Exports/Remodel/tools/export_rooftop_kit.py -- Assets/Models/Rooftop/Kit`, then the menu below.
3. **Prefabs: DONE 2026-12-01 (menu RUN, 12 prefabs; pictures K:/WORK_2026/08_04/_claude/rooftop_kit_2026-12-01/
   kit_row2.png + kit_layout2.png).** Menu Tools > 429 Game > Rooftop > Build Rooftop Kit Prefabs (`Scripts/Rooms/Editor/RooftopKitMenu.cs`)
   makes `Assets/Prefabs/Rooftop/Kit/Rooftop_Kit_<piece>.prefab`: the model nested (a re-export updates it), Teleport
   layer for floor cube / ring stage / glowing rocks, Wall layer for the rest, box colliders (mesh colliders for the
   gate, ring stage and light pole), Read/Write on. Re-running only refits; never rebuilds an existing prefab.
   NOTE: the Back Road Runner session (2026-12-01) is changing Rooftop_Base_Z too: step 4 must start from its latest
   version.
4. **New base `Rooftop_Base_Kit`: BUILT 2026-12-01** (user: "Yes, build it"; answers: N/E/W gates at the arm ends,
   start arm 3 cubes to z -32, the south gate at the plaza's south edge, N/E arms = copies of the user's west arm).
   Menu Tools > 429 Game > Rooftop > Build Kit Rooftop (`Scripts/Rooms/Editor/RooftopKitBaseMenu.cs`) rebuilds
   `Assets/Prefabs/Bases/Rooftop_Base_Kit.prefab` fresh from today's Rooftop_Base_Z every run (GUID kept): 27 kit
   pieces (10 floor cubes = the rooftop's teleport area), today's looks off (cross model, battlements, pebbles, wall
   colliders, old teleport boxes, old fall edges), the 4 gate groups moved whole (door 15.4 m out N/W/E, 7.6 m S),
   12 new fall edges round the cross; kept: lid (seal + tree spot), Info FSM, light, Animator, back road runner, road
   end note. Menus Use Kit Rooftop / Use Old Rooftop swap what Room_Bases/Rooftop_Base_Pos makes (scene change).
   No ring stage, light poles, rocks or loose cubes placed yet (not in the user's layout). Today's round doors stand
   inside the kit gates (the kit gate's opening is 4.9 x 4.5 m, the round door 4.2 x 3.0 m).
5. **Fix-ups: DONE 2026-12-01** (Build Kit Rooftop does them): today's invisible battlement wall boxes off, seamless
   8 m floor boxes, green path exits on the plaza's open corners (Story/RooftopStartExits), back road runner + road end
   note fitted to the 5.6 m start arm (the kit's end battlement sinks whole: BackRoadRunner End Wall Piece). Probed:
   tutorial (dark + lit), whack 6: nothing in a wall or over the void. Not run yet: whack 7, the seal/tree/boss flow,
   EM4 spawns. The list below is what was planned:
   **(planned)**
   tutorial spots (Fairy, Tip Knight, dice, candles, start pumpkin, the 4 path circles) set for today's wider arms
   (the kit start arm is 5.6 m wide inside its battlements); the back road runner + road end note (arm half width
   5.15, end ~-33 today); the green path's random rooftop exits ((+-5.2, -8.2) is off the kit's floor; the Rooftop
   Doorway battlement cuts are for today's model); whack 6/7 barrel spots, EM4 spawn points; LiveNavMesh's 40 m area
   stops at z -20 (as today). Spider_Tree now walks ~10.5 s from the N/E/W gates (6.5 s from S) to the tree.
   Decor not placed yet: ring stage (its 0.63 m ring is too high for bugs to climb: they couldn't reach the tree
   inside it), light poles, glowing rocks, loose cubes.
5b. **SWITCHED 2026-12-01 (user: "Yes, switch it"):** Use Kit Rooftop run; 2 Game Scene's Room_Bases/Rooftop_Base_Pos now
   makes Rooftop_Base_Kit. The user saves the scene to keep it. Use Old Rooftop (then save) goes back. Re-run Build Kit
   Rooftop after any change to Rooftop_Base_Z.
5c. **FINISHED 2026-12-01 evening** (user, watching the bot: "the rooftop is not completed with its setup"; answers: seed
   stones at the arm mouths, corners closed with short battlements, glowing stepping stones, cube piles, the ring stage round
   the seal, shallow joints, no light poles). Build Kit Rooftop's Finish(): cut battlements (export script "cuts":
   Corner_Long 5.17 m, Corner_Short 4.17 m, Gap 1.4 m: the start arm's walls had 1.36 m holes), ring stage 80 % sunk to
   0.2 m rims, the user's west-gate cube pile x3, the user's glowing-rock trail (N/E/W + 9 on the start arm, glow material
   Rooftop_Glow_Rock_Mat), Kit Joints strips 3 cm down. Use Kit Rooftop also moves the 3 seed-stone spots and 6 EM4 ghost
   spots in the scene. The green path sinks the corner battlement it leaves through. Details + test numbers:
   Assets/NOTES_Next_Time.md RESUME HERE.
5d. **OLD GATES FITTED 2026-12-01 night** (user: "re-use the stones and gates for now, re-scale them, make them fit with
   the new rooftop kit"): Tools > 429 Game > Rooftop > Fit Old Gates To Kit Rooftop (`Scripts/Rooms/Editor/RooftopKitFitMenu.cs`,
   re-runnable, Build Kit Rooftop calls it): the 4 stone pumpkin gates 1.35x in the plaza's arm mouths, the 3 gate stones
   5.5 m kit copies there (scene spots), the seal into the ring stage, the user's bars grouped + iron + own UVs (south ones =
   the back road's end wall), the roof break hides the kit (Stages/ShowRenderers), 4 floor texture shifts. Export UV fix:
   side faces count v from the foot (Block_0/Cube_2/Cube_3 re-exported with `only:`). Details: Assets/NOTES_Next_Time.md.
6. **Test**: Play-Through Bot through tutorial -> whack 6/7 -> tree -> punch -> boss; pictures from the start path
   and the plaza; frame times on the rooftop.

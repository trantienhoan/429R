# Christmas: morning check

To look in Unity: **Tools > 429 Game > Theme > Christmas**. **Halloween** puts every old value back.
Pictures are in `Exports/Xmas/Pictures`. On the sheets, Halloween is on the left and Christmas on the right.
Nothing is committed. The project is left on Halloween.

## 1. Theme menu (done)
- Tools > 429 Game > Theme > Christmas / Halloween / Check.
- Each swap is one row in `Assets/Data/Themes/Christmas Theme.asset`.

## 2. Snowballs (please check)
Pictures:
- `unity/sheet_halloween.png` (before) next to `unity/sheet_runners.png` and `unity/sheet_others.png`
- `unity/sheet_extras_props.png`
- `unity/sheet_extras_rooms.png`
- the Blender close-ups are in `blender/`

What changed:
- **Runners Pumpkin_0–10, bad, skull, start and secret pumpkins:** snowballs with coal faces. Their hats, masks and glasses stay.
- **Fat, rolling and bug pumpkins, whack heads and the Runner Giant:** snowballs. The rainbow and clock whack looks stay.
- **Whack mob:** snow head on the same skeleton. Its orange pants stay for now (they come from the room picture, step 5).
- **Pumpkin Man:** snowball body. He is one prefab, so he is a snowman in the gate 2 boxing too.
- **House props:**
  - the pumpkin room pumpkins become snowballs and little snowmen
  - the candle bowl becomes a snow lantern, with its candle and a warm glow inside
  - the radios become a snowman head under the horn
  - the candy bag becomes a Santa sack
  - the bosses' crown becomes a Santa hat
  - the pumpkin butt becomes a snow shell with the same openings
- **Broken pieces:** snow chunks with the old names and places. Their colliders were refit to the chunks, so the chunks lie on the floor.
- **Stay Halloween:**
  - the 3 gates and the PlayGround, including its radio and candy bags
  - the tree pumpkins (step 3)
  - the cursed barrels
  - the dice decals
- **To change a shape later:** edit `Exports/Xmas/tools/xmas_models.py` (Blender) and run it. Then, on Halloween, run Tools > 429 Game > Theme > Christmas Setup > 1 Snowballs.

## 3. Snowman boss and the rooftop giants (please check)
**RE-DRAWN 2026-12-08 afternoon** (you: "Do the giant snowman now" -> snowman boss; then "the snowman does not need those vines, remove them").
Pictures: `unity/xmas_boss/boss_before_after.png` (before / now / close-ups), `unity/xmas_boss/boss_snowman_unity.png`
(idle, still, side, back, head, middle), `blender/boss_snowman_front.png`, `_side.png`, `_back.png`.
- New: packed-snow collars where the balls meet; 5 coal buttons (3 waist, 2 chest); a string of Christmas lights round
  the waist (dark wire, 12 glowing bulbs: red, gold, green, blue); round coal eyes, brows and grin; a carrot with growth
  rings; the Santa hat has a fluffy fur brim, a fluffy pompom and a holly sprig (2 leaves, 3 berries); the scarf is
  knitted red with green and white stripes, a knot, a long and a short tail with fringes.
- **The vines are gone** (all of them, also the twig arms and fingers): his arms are now just the snowball shoulders,
  elbows and fists, floating like the Pumpkin Man's gloves.
- Same bones, so every move plays as before; the slide butt is still the bottom snowball.
- In the idle clip his face swings up and back over the head at times (the old pumpkin's head-top move). It did that
  before too; seen from below in the game it looks like he throws his head back.

Older pictures (before the re-draw):
- `unity/boss_poses_1.png` and `unity/boss_poses_2.png`: the pumpkin boss next to the snowman in the same frame of 8 moves
- `unity/boss_big_moves.png`: the snowman in his 8 biggest moves
- `unity/xmas_boss/`: close-ups. `X_boss_move_cracked.png` shows the butt cracks in snow colours.
- `blender/boss_snowman_front.png`, `_side.png`, `_back.png`
- `unity/giant_front_poses.png` and `unity/giant_back_poses.png`: the rooftop giant, Halloween next to Christmas

What changed:
- **Pumpkin boss (pumpkin_boss_Z, its Doom copy and the opening's boss):** a snowman on the same bones, so every move plays as before.
  - 3 big snowballs, snowball shoulders, elbows and fists
  - an angry coal face, a carrot nose, a Santa hat and a red scarf
  - his vines: REMOVED 2026-12-08 (see the top of this section)
  - the slide butt is the bottom snowball, in the same place and size, so the cracks and the collider still fit
- **Rooftop giants** (the 2 that climb out of the barrels at the end): a snow head with the same carved face, coal mouth and red eyes. The skeleton and the barrel stay.
- **To change the snowman later:** the shapes are made by `build_snowman_boss` in `Exports/Xmas/tools/xmas_models.py`; run `blender -b --factory-startup --python Exports/Xmas/tools/xmas_models.py -- --parts boss --export Snowman_Boss_Parts`. Or edit the parts by hand in `Exports/Xmas/Xmas_Models.blend` (collection Xmas_Snowman_Boss), save, and run `... -- --parts none --export Snowman_Boss_Parts --no-render`. Then, on Halloween, run Christmas Setup > 1 Snowballs. Don't run `--parts boss` after hand edits: it rebuilds the parts from the script. A NEW part name also needs a line in `BossRules` (`ChristmasThemeSetup.cs`), or the menu reports it missing.

Found on the way, CHECKED 2026-12-08 (not a bug, left as it is): the boss's butt cracks never draw because you asked for that on 2026-11-11 ("not really good, remove it for now"). `Boss_Butt_Cracks.mat` Collapse = 1 is how they were switched off. The butt still takes 1/5 damage and breaks at 20%. If you want the cracks back (in snow colours at Christmas), say so: it's one line in `PumpkinBossBrain.PrepareButtLook`, `crackMade.SetFloat(CollapseId, 0f);`, tested in Play. Pictures at 30 / 60 / 95% cracked: `K:/WORK_2026/08_04/_claude/hub_fixes_2026-12-08/boss_cracks/` (see NOTES_Next_Time, RESUME HERE, 2026-12-08 hub-fixes).

## 4. Tree: the old Pumpkin_Tree; tree pumpkins = snowballs (changed 2026-12-08 evening)
You (12-08 evening): "use the old pumpkin_tree. The new tree is not needed, remove it", then "since the pine cone
actually look not that good, let's just use pumpkin tree for now. Swap Pumpkin_On_Tree with a Snowball".
- **The tree:** the rooftop's Pumpkin_Tree keeps its own model at Christmas (its green Christmas colours stay). The pine
  is gone: its rows are out of the Christmas pack, `Pine_Tree.fbx` / `Pine_Tree.asset` are deleted (git still has them;
  `xmas_models.py` no longer exports Pine_Tree).
- **Tree pumpkins:** the thrown one (Pumpkin_On_Tree: grown on the tree, dropped by broken furniture and baskets) is the
  plain snowball; it keeps its own convex collider. The growing one is the same snowball hanging under its stem point
  (`Themes/Christmas/Models/Snowball_Growing.asset`). Broken: snow chunks, as before. The pine cones aren't used now
  (`Pine_Cone.fbx` and its code are kept, in case you want them back later).
- **The green stone pumpkin in the crown:** a big snowball. It still shakes and bursts into snow chunks after 11 s.
- Menu: Christmas Setup > **2 Tree Snowballs** (was 2 Pine Tree, then 2 Pine Cones; run on Halloween; safe to run again).
- Gate 1 still drops PUMPKINS at Christmas (decided 2026-12-08, Christmas Setup > 8 Gate 1 Pumpkins): the gate copies
  `Prefabs/Gates/Pumpkin_On_Tree_Gate` and `pumpkin_2_Drop_Gate` are in no theme's swap list; house furniture in gate 1's
  junk piles wears the copy's look while gate 1 is out (`ThemeGateTwin`). The gates' own tree stays Halloween.
- **The tree's broken pieces (changed 12-08 night):** snow on top, where each piece faced up on the standing tree (branch
  tops, crown, root flares); the trunk keeps its glowing bark. Picture:
  `unity/xmas_check/tree_pieces_snow_in_game_2026-12-08.png`. Menu: Christmas Setup > **12 Tree Pieces Snow** (run on
  Halloween). More or less snow = Snow On Top: Starts At / Full At on `Pumpkin_Tree_Drop_Snow_Mat_Xmas` (or the menu's
  numbers, then run it again). The standing tree itself has no snow.
- **The rooftop's pumpkin gates (changed 12-08 night):** snow on the arch tops and the stone pumpkins' caps; the arch's
  broken pieces too. Picture: `unity/xmas_check/rooftop_gate_snow_in_game_2026-12-08.png`. Menu: Christmas Setup >
  **13 Rooftop Gate Snow** (run on Halloween). The standing tree stays bare (you, 12-08).

## 5. Snow bugs: re-drawn as SNOWBALL BUGS (12-08 noon, please check)
Picture: `unity/xmas_bugs/snowball_bugs_unity.png` (rows: spider, cockroach, bee; columns: Halloween, snow front, snow back, green front, green back).

What changed (new textures only, same models and moves, no hats):
- **All three:** packed-snow shells with blue grooves, lumps and sparkles, little icicles hanging under a rim, candy-cane legs, ice fangs, coal round the eyes. They now have their own bumps too (a Christmas normal map).
- **Spider:** a holly sprig on its back. **Cockroach:** snow wing lids with an icicle fringe, frosty wings. **Bee:** red bands, an ice stinger.
- **Small, fat and boss bugs:** they stay green (your rule), with just a little snow on top.
- **Ghost bugs** (not used in the game now): unchanged, ice blue.
- The eyes keep their colours.
- **To change it later:** colours are at the top of `Exports/Xmas/tools/snow_bugs_blender/snow_common.py`; how to run it is in the README there. Then, on Halloween, run Christmas Setup > 3 Snow Bugs (it sets the colour and the bumps). The old simple painter `Exports/Xmas/tools/snow_bugs.py` would overwrite the new look: don't use it.

## 6. Paintings and prints (please check)
Pictures:
- `unity/prints_halloween_vs_christmas.png`: the 3 paintings, the jigsaw, the rug, the hat, the bed and the pillow
- `unity/prints_books_halloween_vs_christmas.png`: the 3 books, front and back
- `paintings/painting_1.png`, `_2.png`, `_3.png`: the paintings at full size

What changed:
- **The 3 paintings:** a snowball hit by a Santa slipper, a wooden club and a hammer (with glowing eyes). Same jokes as the pumpkin ones, on a red Christmas-card glow with falling snow.
- **The jigsaw** shows the Christmas painting too.
- **The round rug:** red and green, with a big snowflake and a holly ring.
- **The bed sheet and pillows** (the bed, the pillow hammer): the same green cloth. Ghosts become snowman heads, pumpkins become baubles, bats become holly, the spider becomes a snowflake, and candy corn becomes candy canes. The stars stay.
- **The books:** "NOEL" with a tree, "SNOW: FRIEND OR FOE?" and a snowman book.
- **The sleeping pumpkin's hat:** red and white stripes.
- Only these props wear the new picture (a Christmas copy of the furniture texture). Everything else that borrows colours from it stays as it is.
- **To change them later:** edit and run, in `Exports/Xmas/tools`: `xmas_paintings.py` (Blender, the 3 scenes), then `compose_paintings.py --atlas`, then `xmas_prints.py`. Then, on Halloween, run Christmas Setup > 4 Prints.

Please decide:
- **The gate's bed:** the PlayGround uses the same bed (Lair_Bed), so its bedding is Christmas too. Keep it, or keep Halloween there? Keeping Halloween needs a gate copy of the bed.
  - **DECIDED 2026-12-08: keep it as built (Christmas bedding in the gate too). No change.**

Good to know:
- Picture_Hang_1 and _2 only hang through Random_Picture_Deco, which the game doesn't use now. Picture_Hang_3 and the jigsaw are in.
- Unity re-saved 15 XR sample materials (`Assets/Samples/XR Interaction Toolkit/...` and `Assets/XRI_Examples/...`) at 02:03 with its automatic URP clean-up. They aren't game materials (probably from my scan of every prefab). Keep them, or undo them with git.

## 7. Kit rooms and rooftop (please check)
Pictures:
- `unity/rooms_halloween_vs_christmas.png`: the bedroom kit, the living room kit, the bedroom base
- `unity/rooftop_halloween_vs_christmas.png`: the lid, the lid close up, the floor, the walls, the pit (lid off)
- `rooms/`: each texture, before and after. Every shot is also in `unity/xmas_rooms/`.

What changed (new textures only, same models):
- **Bedroom wallpaper:** deep red with a gold damask. The drips, moss and dirt are gone.
- **Living room wallpaper:** green and red stripes with gold pins. The drips are gone.
- **Rooftop floor:** snow on the stones, soft grey joints, the curse craters snowed over (their shape still shows), no leaves.
- **Rooftop lid:** a snow dusting. The carved pumpkin is a snowball face: red eyes (glowing red like the giants'), a carrot nose, a coal grin. The roots and the ring light round the lid glow frost blue (they were purple).
- **Walls and battlements:** colder, frosted stone, no moss. No snow on top: the wall texture repeats up the wall, so a snow line would repeat as stripes.
- **The pit under the lid:** snow-dusted dirt with a soft drift round the edge. Its glow is frost blue.
- **To change them later:** edit `Exports/Xmas/tools/xmas_rooms.py` and run it (`--only floor,pit` runs just those). Unity picks up the new pictures. Run Christmas Setup > 5 Rooms (on Halloween) only when the list of swaps changes.

Good to know:
- The old base rooms (Bedroom_Base_Z, Livingroom_Base_Z) wear the same wallpapers, but the game scene doesn't use them now (it uses the kit rooms).
- The brick-end walls, the kit lamp, the breakable brick wall's pieces and the rooftop's broken pieces are Christmas too. The gates don't use these materials.
- The snow is a cold white. If it glares in the headset at night, it's one number (`SNOW` in the tool).
- The pictures use editor lights, not the game's. Not checked in the headset yet.

## 8. Decor, falling snow and the sky (please check)
Pictures:
- `unity/decor_bedrooms_halloween_vs_christmas.png`: the mini and big bedroom
- `unity/decor_living_rooftop_halloween_vs_christmas.png`: the living room, the playroom, the rooftop
- `unity/xmas_decor/X_rooftop_tree_close.png`: the little tree and the gifts close up
- `unity/sky_snow_halloween_vs_christmas.png`: the sky (moon side, other side), the tree's falling leaves, the bunting
- `unity/xmas_snow/snow_roof.png`, `snow_room.png`: the falling snow
- `blender/decor_*.png`: each decor piece

What changed:
- **Falling snow:** on Christmas it snows round the player on the rooftops only (changed 2026-12-08, see below; before, it snowed in the house and the gates too). One particle box follows the camera: 140 flakes a second, 12 x 12 m. Halloween has none.
- **Sky:** moonlit snow clouds and a soft ring round the moon. The red glow on the south horizon is frost blue.
- **The tree's falling leaves:** snowflakes.
- **Bunting:** red, white and green. It hangs only in the old Bedroom_Base_Z, which the game doesn't use now.
- **Decor** (58 pieces, no colliders, they come and go with their walls):
  - coloured light strings along the tops of the kit room walls (42 strings)
  - each bedroom: a wreath, a garland, 3 stockings
  - the living room: 2 garlands, a wreath, 3 stockings
  - the spider webs stay
  - the rooftop: a candy cane on each corner block, a little tree with gifts in the NW corner of the square (moved twice on 2026-12-08; see below).
  - NEW 2026-12-08: a soft layer of snow on top of every rooftop wall block and column (326 snow caps; see below).
- **Your RoomKit.cs:** 2 lines so a decoration on a wall doesn't count as wall (the walls seen from above, and how deep a wall sinks). `ThemeDecor.cs` is a new empty marker.

Editor Play test (test save only, deleted after):
- **Christmas:** the snow is made at the start (about 1,000 flakes round the camera) and follows the player into the rooms.
- The tutorial's dark walk hides the snow until the fairy is reached (it hides every self-lit particle but hers). Then the snow is back.
- **Bedroom:** all 14 pieces of the small bedroom show. The big bedroom came and went: its 15 pieces rose and sank with their walls and were hidden once it had gone.
- **Rooftop:** the 6 pieces sit where planned.
- **Halloween:** no snow, and 0 of the 6 rooftop pieces show.
- Picture: `unity/xmas_decor/play_bedroom_in_game.png` (the fairy's cage is in it from the test jump).
- Not checked in the headset: the frame time with up to 1,400 flakes, and how bright the snow looks.

To change later:
- Snow amount, speed, flake size: `Assets/Resources/Themes/Xmas_Snowfall.prefab`.
- Sky and tree flakes: `Exports/Xmas/tools/xmas_sky.py`. Bunting: `xmas_rooms.py --only bunting`.
- Decor shapes: `xmas_models.py --parts decor --export Xmas_Decor` (Blender), then, on Halloween, Christmas Setup > 7 Decor.
- Decor places: the tables `KitLights`, `KitSpots` and `RooftopSpots` in `ChristmasThemeSetup.cs`, then, on Halloween, Christmas Setup > 7 Decor. You can also move a piece in Prefab Mode, but a re-run of 7 Decor puts it back.

Please decide:
- **Snow indoors:** it snows inside the house and in the gates too. Keep it, or only on the rooftop? Rooftop-only needs a small roof check in `ThemeSnowfall.cs`.
  - **DECIDED 2026-12-08: snow on the rooftop only. DONE.** (CHANGED the same night, you: "Do snow particle
    everywhere. It's a magic snow.": it snows everywhere now, see section 14. Rooftop only is the Off setting.)
    - It snows on the start rooftop and on the main rooftop, the boss fight included. No snow in the house rooms or the 3 gates.
    - How: `ThemeSnowfall.cs` snows while the `Rooftop_Base` global is alive and the camera is within 80 m of it. It fades in over 2 s and out over 1.5 s, then stops and clears.
    - The dark walk still hides the snow until you reach the fairy. Then it fades in.
    - Tested in Editor Play, Christmas:
      - Start rooftop: about 1,010 flakes, faded in over 1.5 s once the fairy was reached.
      - Bedroom: 0 flakes 2.1 s after the jump.
      - Main rooftop: faded in again over 2 s.
      - Gate 1: 0 flakes 2.4 s in.
      - Halloween: no snow object at all.
- **Gifts:** keep them in the north arm, or put them where they show from the middle?
  - **DECIDED 2026-12-08: shown from the middle. DONE.**
    - The little tree and the gifts moved to the far end of the west arm, in line with its mouth: tree at (-13.1, -0.45), gifts at (-11.5, 0.75).
    - From the middle you see them through the west gate's bars: the star, the lights and the gifts show, though dim while the gate is shut.
    - The spot is past the boss arena's edge and away from the green path (north arm), the runner (south arm) and the whack props.
    - Pictures in `unity/xmas_decor/`: `X_rooftop_gifts_from_middle.png` (eye height 1.6 m), `X_rooftop_gifts_from_middle_low.png` (0.7 m) and `X_rooftop_gifts_close.png`.
  - **MOVED AGAIN 2026-12-08 (you: "make the tree and gifts easy to see from the rooftop middle"):** at the west arm's end they were
    too small and the gate hid them. Now they stand in the square's NW inside corner, between the north and west gates:
    tree (-5.1, 5.1), gifts (-3.8, 5.3). From the middle they are in plain view, next to Whack 6's candy-basket crates.
- **Rooftop floor and walls (you, 2026-12-08: "I don't want these lines crack on the snowy floor ... add a layer of snow on top of
  these collumns"):** DONE.
  - The snowy floor is one clean snow layer now: no grout lines, no cracks. It also has its own soft bump map, because the
    stone's bump map drew the lines back in the light. Tool: `xmas_rooms.py --only floor`.
  - Every flat top of the rooftop walls, blocks and columns wears a soft rounded snow cap that hangs a little over the edge.
    There are 326 caps, about 29k triangles. Christmas Setup > 7 Decor builds them (Decor/Snow_Caps/); they are off on Halloween.
  - Pictures: `K:/WORK_2026/08_04/_claude/xmas_snow_2026-12-08/pics/snow_*.png` (K: PC).
  - **Softer caps (you, 2026-12-08: "some of the part look too sharp"):** a wider rounded edge, two shoulder rows instead of
    one, a little more dome and softer corners. Now about 43k triangles (was 29k): check on Quest. Pictures:
    `K:/WORK_2026/08_04/_claude/xmas_snowheads_2026-12-08/pics/soft_*.png`.
- **Laughing snowball heads + Santa / elf hats (you, 2026-12-08):** DONE, Editor-tested in Play (not in the headset).
  - The runner snowball (Pumpkin_0-10, bad, skull, chaos) laughs: eyes squeezed shut (^ ^) in round coal stones, the carrot,
    a wide-open mouth (dark inside, a red tongue) ringed by round coal stones. Its broken pieces carry the same face.
  - All coal stones on every snowball face are round pebbles now (you: "don't just use cube").
  - Witch_Hat (Pumpkin_3/5, Bad_Pumpkin_3/5, the tower's prize hat) -> a red Santa hat with a white fur band and pompom.
    Witch_Hat_2 (Pumpkin_7, Bad_Pumpkin_7, the whack mob's Pumpkin_7) -> a green elf hat with a red band and a gold bell.
    The other runners keep their hats, glasses and masks. Christmas Setup > 1 Snowballs adds the rows.
  - **Set up the face stones yourself:** open `Exports/Xmas/Xmas_Models.blend`. The laughing head is `XS_Snowball_Evil`;
    its 25 face pieces are its children, in collection `Xmas_Face_Laugh` (Stone_Eye_01-08, Stone_Mouth_01-14, Carrot,
    Mouth, Tongue). Move (G), turn (R), scale (S), copy (Shift+D) or delete (X) them; keep them children of the head.
    Tip: Snap to Face (Project) slides a stone over the snowball. Save, close Blender, then run
    `blender -b --python Exports/Xmas/tools/xmas_models.py -- --parts snowballs,chunks --export Snowball_Evil,Snow_Chunks_Evil`
    (or ask Claude). A rebuild keeps your stones where they are; only `--reset-faces` puts the script's face back.
- **Your stones on the 4 little snowmen (2026-12-08 11:53):** exported as you placed them (`Snowball_Z.fbx`, in Unity).
  - Tidied (you said yes): the 3 square buttons on the third snowman are round now, and every stone is smooth-shaded.
  - After an edit: `blender -b --factory-startup --python Exports/Xmas/tools/xmas_models.py -- --parts none --export Snowball_Z --no-render`.
  - Never `--parts extras`: it rebuilds those snowmen from code and your stones are gone.
    No Unity menu is needed after that: the FBX re-imports with the same mesh names.

## 9. Seamless snow on every snowy thing (2026-12-08 afternoon, please check)
You: "add texture snow seamless for all the current snowy things we are using".
Picture: `unity/xmas_snow/snow_before_after.png` (14 things; in each pair, left = the plain palette, right = the new snow).
- The Christmas palette material (`Xmas_Palette_Mat`) now uses its own shader `429/Xmas Snow Lit`
  (`Assets/Shader/XmasSnow/`): a tiling snow texture + snow bumps on the snow colours only (coal, carrot, hat, scarf,
  lights stay clean). The texture sticks to the model (it doesn't slide when he moves) and has no seams.
- On: the snowman boss, the rooftop giants' heads, the whack mob, runners, fat and bowling snowballs, the Pumpkin Man,
  the pumpkin-room snowmen, the snow lantern, the pine's snow, the snow chunks, the snow radio.
- Not on (they have their own painted look): the rooftop snow floor, the snow bugs, the Santa sack (red, no snow).
- Fixed on the way: the rooftop giants' snow came out flat on the head (an old copy of the mesh stayed on the graphics
  card); the giant's mesh is now copied a safer way.

## 10. Coal stones built inside out: FIXED (2026-12-08 afternoon, you: "Yes, fix them")
Some round coal stones came out of Blender inside out (Blender kept stale face directions when a stone was turned).
Blender shows both sides, so they looked fine there; Unity hides the back, so in the game such a stone looked like a
hollow ring or a thin sliver.
- Picture: `unity/xmas_stones/stones_before_after.png` (top = before, bottom = now).
- The script is fixed, so new builds come out right (the snowman boss was rebuilt with it).
- 43 stones were turned the right way round in `Xmas_Models.blend` without moving anything (every corner checked
  against a backup): Snowball_Face 5, Snowball_Evil 8 (your laugh-face mouth stones 07-14), Snowball_Fat 6,
  Snowball_Mob_Head 8, Snowball_Bowling 2, Snowball_Z 1 (your little snowman 008), snow chunks 13. Re-exported, then
  Christmas Setup > 1 Snowballs. A Unity check of every Christmas FBX now finds none.
- **Found on the way:** this morning's tidy of your 4 little snowmen (round buttons, smooth stones) was in the FBX but not
  in `Xmas_Models.blend` any more: at 12:08 the file was saved again with the snowmen exactly as before the tidy (most
  likely an open Blender window saved over it). I re-did the same tidy; your stones didn't move. **If you have
  Xmas_Models.blend open in Blender, close it without saving (or File > Revert) before you edit it again.**
- Snow radio: its coal is ROUND now too (you, later: "make the snow radio's coal stones round too"). Only the radio
  (`XS_Snow_Music_Player` and its pieces `XC_Music_0..10`) was rebuilt in `Xmas_Models.blend`, without `--parts extras`,
  so your 4 little snowmen weren't touched: 7 square stones on the head became round ones (5 on piece 5, 2 on piece
  10); every other object in the file is unchanged and none of the new stones is inside out. Snow_Music_Player and
  Snow_Music_Player_Chunks re-exported, Christmas Setup > 1 re-run. In Unity only the head and pieces 5 and 10
  changed. Picture: `unity/xmas_stones/radio/radio_round_coal_before_after.png`.
- Backups: `K:/WORK_2026/08_04/_claude/xmas_stones_2026-12-08/` (the .blend before the flip and before the re-tidy, the
  old FBX).

## 11. Laughing face = coal smile; little snowmen kept (2026-12-08 afternoon)
You: "there are too many stones as the snowman of the left and I want to remove the mouth of snowman of the right";
then picked "C: coal smile" and "Keep as they are".
- **Laughing face** (all runners Pumpkin_0-10 + chaos, bad and skull pumpkins, and their broken chunks): the dark open
  mouth, the red tongue and the 7 top mouth stones (Stone_Mouth_01-07) are deleted from `Xmas_Models.blend`; the 7 bottom
  stones (Stone_Mouth_08-14) stay as a coal smile. Your other 16 face pieces didn't move. Snowball_Evil and
  Snow_Chunks_Evil re-exported, Christmas Setup > 1 re-run. Picture: `unity/xmas_stones/laugh_mouth_before_after.png`
  (the options I drew: `blender/laugh_mouth_options.png`).
- **Little snowmen:** no change. The crowded face was my picture: the pumpkin room's 9 snowball/snowman versions sit at
  the same spot and the game shows one; my picture had switched them all on. One at a time:
  `unity/xmas_stones/faces_one_at_a_time.png`.
- Backup before the mouth change: `K:/WORK_2026/08_04/_claude/xmas_stones_2026-12-08/Xmas_Models_before_mouth.blend`.

## 12. Candy baskets = open presents, candies kept (2026-12-08 evening, please check)
You: "Some Candy basket, remove it and swap with a box of present. Still keep candies inside."
- **The house's candy baskets** (Bedroom_Candy_Basket and Bedroom_Candy_Basket_P) are an open present at Christmas: the
  present box's base without the lid, the same size as the basket, in random colours like the presents (red + gold,
  blue, gold, green, white). The candies sit in it as before (the _P basket holds its snowballs).
- **Broken:** the bottom piece is the same open box, in the same colour; the 4 wall pieces are hidden but still there,
  because each one still turns into a tree snowball when it goes (a basket gives as many as on Halloween).
- The PlayGround's own baskets (PG_Candy_Basket and its pieces) stay baskets. The PlayGround's spawn spots that make the
  house basket itself show the present. The metal basket (PlayGround only) is not changed.
- Menu: Christmas Setup > **10 Candy Basket Presents** (run on Halloween; safe to run again; needs 9 Present Boxes
  first). Model: `Themes/Christmas/Models/Present_Candy_Box.asset` (made from your Present_Box pieces).
- Tested in Editor Play on Christmas: 5 baskets came out in 4 colours, a broken basket's piece took its basket's colour,
  0 errors. Pictures: `unity/xmas_check/candy_cane_and_basket_presents_2026-12-08.png`,
  `unity/xmas_check/basket_present_broken_2026-12-08.png`.

## 13. Candy cane remade from your picture (2026-12-08 evening, please check)
You (with a picture): "I want the candy cone to look like this at least."
- Thick and cartoony: about 1/9 of its height across (was 1/16), wide tilted red and white rings with clean edges,
  little white sugar dots in pairs on the red, a round white tip, the same snow at its foot. Same height (1.19 m, 1.3x
  on the rooftop corners).
- Only the cane changed: rebuilt in a copy of `Xmas_Models.blend` and exported (Xmas_Decor.fbx: the other 8 decor
  meshes have the same vertex counts and sizes in Unity). Your open Blender got the same new cane but is NOT saved: save
  Xmas_Models.blend when you're ready.
- Code: `decor_candy_cane` / `add_candy_cane_tube` in `Exports/Xmas/tools/xmas_models.py`; rebuild script
  `K:/WORK_2026/08_04/_claude/xmas_cane_2026-12-08/cane_rebuild.py` (never `--parts decor`: it would rebuild your
  hand-edited little tree).
- **Glow (you: "Yes, make them glow"):** the canes now wear the presents' material (Xmas_Present_Mat: the same colours
  with a faint self-light), so they show at night on the rooftop like the presents do. Only the cane changed; the other
  decor keeps the palette. In code: `GlowingDecor` in ChristmasThemeSetup.cs (Christmas Setup > 7 Decor keeps it).
  Tested in Editor Play on Christmas, 0 errors. Picture: `unity/xmas_check/candy_cane_glow_before_after_2026-12-08.png`.
- Pictures: `unity/xmas_check/candy_cane_and_basket_presents_2026-12-08.png` (Unity, lit),
  `unity/xmas_check/candy_cane_blender_2026-12-08.png` (Blender, the side your picture shows).

## 14. No wall cracks, snow floors indoors, magic snow everywhere (2026-12-08 night, please check)
You: "remove the crack lines on the rooftop walls. Fill all the floor with snow, even inside room, change all the
Pumpkin_On_Tree to Snowball_Throwable ... Analyze things and give suggestions." + "Do snow particle everywhere. It's a
magic snow." Then "Yes, build all".
- **Rooftop walls:** no crack lines now, on the walls, battlements, arms and gates. They were in the colour AND in the
  stone's normal map (that one drew them back as grooves), so both have a Christmas copy now: the cracks filled from
  clean plaster further on (`xmas_rooms.py --only wall`). One new row (Rooftop_Wall_Mat's normal map).
- **Snow floors indoors:** all 40 floor tiles of the bedroom (18) and living room (22) are one even layer of snow at
  Christmas: a new seamless snow texture with soft bumps (`xmas_rooms.py --only roomfloor`) on a new material,
  `Themes/Christmas/Materials/Room_Snow_Floor_Mat_Xmas` (a copy of the wood floor's, a little glossier). Only the floor
  tiles wear it: the wood material is also on broken doors and a roof piece, and those stay wood. Rugs and furniture
  stay. Christmas Setup > 5 Rooms makes the material and the 40 rows.
- **Snowball_Throwable:** no object by that name exists. At Christmas the tree pumpkin (Pumpkin_On_Tree) already IS
  the snowball (section 4) and works the same, because it's the same prefab. Not renamed: 5 scripts, 10 pumpkin
  prefabs, 2 scene groups and the cauldron recipe find it by its name, and Halloween's pumpkin would be "Snowball".
- **Magic snow everywhere:** it snows in the rooms, on the rooftops, at the boss and in the gates. The flakes fall
  through ceilings and furniture (magic; making them hit things would cost the Quest). About 1 flake in 10 is a glint:
  a little 4-point sparkle, frost blue or gold, that twinkles as it falls. Christmas Setup > 11 Magic Snow Glints makes
  them (on `Resources/Themes/Xmas_Snowfall`). The dark walk still hides the snow until you reach the fairy.
  - To go back to rooftop only: untick **Everywhere** on Xmas_Snowfall's Theme Snowfall. Fewer or more glints: the
    Magic Glints child's Emission rate (14 a second).
- **Tested** in Editor Play on Christmas, `_claude_test` (deleted), 0 errors in 2 runs: switch = 1641 values in 108
  files, 0 problems (pack 1643 rows). Bedroom and living room: snowing, about 1,010 flakes + 100 glints, all 40 tiles
  snow. Main rooftop: no cracks on the walls or gates. PC Editor 15.1 ms a frame in the bedroom (not a Quest number).
  Back on Halloween after, everything Halloween again, 2 Game Scene not dirty.
- **Not checked in the headset:** the frame time with snow falling indoors, and whether the white floors glare under
  the room lamps.
- Pictures (`unity/xmas_check/`): `bedroom_floor_before_after_2026-12-08.png`, `snow_everywhere_rooms_2026-12-08.png`,
  `rooftop_walls_no_cracks_2026-12-08.png`, `rooftop_wall_textures_before_after_2026-12-08.png` (the wall's colour
  and normal map: Christmas before / after).

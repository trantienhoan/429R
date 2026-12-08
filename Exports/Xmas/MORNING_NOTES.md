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
Pictures:
- `unity/boss_poses_1.png` and `unity/boss_poses_2.png`: the pumpkin boss next to the snowman in the same frame of 8 moves
- `unity/boss_big_moves.png`: the snowman in his 8 biggest moves
- `unity/xmas_boss/`: close-ups. `X_boss_move_cracked.png` shows the butt cracks in snow colours.
- `blender/boss_snowman_front.png`, `_side.png`, `_back.png`
- `unity/giant_front_poses.png` and `unity/giant_back_poses.png`: the rooftop giant, Halloween next to Christmas

What changed:
- **Pumpkin boss (pumpkin_boss_Z, its Doom copy and the opening's boss):** a snowman on the same bones, so every move plays as before.
  - 3 big snowballs, snowball shoulders, elbows and fists
  - an angry coal face, a carrot nose, a Santa hat and a red scarf
  - his vines stay as brown twigs
  - the slide butt is the bottom snowball, in the same place and size, so the cracks and the collider still fit
- **Rooftop giants** (the 2 that climb out of the barrels at the end): a snow head with the same carved face, coal mouth and red eyes. The skeleton and the barrel stay.
- **To change the snowman later:** edit the parts in `Exports/Xmas/Xmas_Models.blend` (collection Xmas_Snowman_Boss), save it, and run `blender -b --python Exports/Xmas/tools/xmas_models.py -- --parts none` to export. Then, on Halloween, run Christmas Setup > 1 Snowballs. Don't run `--parts boss` after hand edits: it rebuilds the parts from the script.

Found on the way (old, in both themes, not changed): the boss's butt cracks never draw. `Boss_Butt_Cracks.mat` has Collapse = 1, and the boss's copy keeps it. The fix is one line in `PumpkinBossBrain.PrepareButtLook`: `crackMade.SetFloat(CollapseId, 0f);`.

## 4. Pine tree and pine cones (please check)
Pictures:
- `unity/tree_halloween_vs_christmas.png`: the grown tree, the player's view, and two moments of the grow
- `unity/xmas_pine/`: more shots (`X_seed_4_pieces.png`, `X_seed_9_pieces.png`: the branches the seed pieces show)
- `blender/pine_tree_front.png`, `pine_cone.png`, `pine_cone_tip.png`, `snow_boulder.png`

What changed:
- **The tree (Pumpkin_Tree):** a snowy pine with lights, baubles and a gold star. It's on the same bones, so it grows out of the floor with the same animation. The seed pieces still add branches.
- **Tree pumpkins:** pine cones with snowy tips and a holly sprig, on 16 branch tips. They keep their convex collider (with a flat bottom, so they don't roll). A woken cone still becomes a runner snowball, and a broken one falls apart into snow chunks.
- **The green stone pumpkin in the crown:** a big snowball. It still shakes and bursts into snow chunks after 11 s.
- **To change it later:** edit `Exports/Xmas/tools/xmas_models.py` and run `blender -b --python Exports/Xmas/tools/xmas_models.py -- --parts pine,cone,boulder`. Then, on Halloween, run Christmas Setup > 1 Snowballs and 2 Pine Tree.

Please decide:
- **Gate 1's cauldron** makes the same tree pumpkins, so at Christmas it makes pine cones. The same goes for furniture, the boss and the candy basket, which drop these pumpkins in the house. Keep the cones everywhere, or keep pumpkins in the gate? Keeping them needs a pumpkin copy for the gate.
- The gates' own tree (House_Pumpkin_Tree) stays Halloween.

Also Christmas, not changed yet:
- The tree's broken pieces keep the bark look.
- The rooftop's old stone gate pumpkins (switched off) would also burst into snow.

Size: the pine has 9,008 triangles (the old tree has 4,787), and up to about 20,000 with all 9 seed pieces. A cone has 928 (was 752).

## 5. Snow bugs (please check)
Picture: `unity/bugs_halloween_vs_christmas.png` (Halloween left, Christmas right). More in `unity/xmas_bugs/`.

What changed (new textures only, same models and moves):
- **Spiders and cockroaches:** snow-white shells and twig-brown legs.
- **Bees:** white with candy-cane red stripes.
- **Small, fat and boss bugs:** they stay green (your rule), now a deeper holly green.
- **Ghost bugs** (not used in the game now): ice blue.
- The eyes keep their colours.
- **To change the colours later:** edit the colour lists at the top of `Exports/Xmas/tools/snow_bugs.py` and run `uv run --python 3.12 --no-project --with pillow --with numpy python -I Exports/Xmas/tools/snow_bugs.py --write`. Then, on Halloween, run Christmas Setup > 3 Snow Bugs.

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
- **Falling snow:** on Christmas it snows round the player everywhere (house, rooftop, gates). One particle box follows the camera: 140 flakes a second, 12 x 12 m. Halloween has none.
- **Sky:** moonlit snow clouds and a soft ring round the moon. The red glow on the south horizon is frost blue.
- **The tree's falling leaves:** snowflakes.
- **Bunting:** red, white and green. It hangs only in the old Bedroom_Base_Z, which the game doesn't use now.
- **Decor** (58 pieces, no colliders, they come and go with their walls):
  - coloured light strings along the tops of the kit room walls (42 strings)
  - each bedroom: a wreath, a garland, 3 stockings
  - the living room: 2 garlands, a wreath, 3 stockings
  - the spider webs stay
  - the rooftop: a candy cane on each corner block, a little tree with gifts in the north arm. From the middle, the tree's top shows over the wall. The gifts show when you look over the wall.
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
- **Gifts:** keep them in the north arm, or put them where they show from the middle?

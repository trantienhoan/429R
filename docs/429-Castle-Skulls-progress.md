# Castle skulls – progress

Step 4A of [the final hunt plan](../plan/game/429-Hunt-Plan-Final.md), after [the art direction](../plan/art/Skulls/README.md). Built in the night of 2026-12-28.

- **Editable source:** `Tools/Art/Castle_Skulls/Castle_Skulls.blend` (scripts and rebuild steps in its [README](../Tools/Art/Castle_Skulls/README.md))
- **Export:** `Tools/Art/Castle_Skulls/Export/Castle_Skulls.fbx` → `Assets/Models/Castle_Skulls/Castle_Skulls.fbx`
- **Texture:** `Assets/M_Textures/Castle_Skulls/Castle_Skulls.png` and `_Glow.png`, one material `Assets/Materials/Castle_Skulls/Castle_Skulls_Mat.mat`
- **Every changed binding, prefab by prefab:** [BINDINGS.md](../Tools/Art/Castle_Skulls/BINDINGS.md)
- **Menu:** Tools > 429 Game > Art > Castle Skulls (dry run, each group on its own, all, and **Back To The Old Skulls**)

The old `Skull.fbx` was not touched. 18 meshes, 17,040 triangles before, 8,308 now.

| Group | Prefabs | Triangles, old → new |
|---|---|---|
| 1 Magic hats | `Skull_Stuffs` (square sockets, flush blue diamond), `Skull_Chaos` (uneven sockets, jagged purple inlay) | 1084 → 574, 1084 → 568 |
| 2 Loose skulls | `Skull_2` = Chip, `Skull_3` = Grump | 1056 → 550, 1056 → 580 |
| 3 Candle | `Skull_And_Candle` (its copies on both Jenga towers and `Door_1-4_Set` follow) | 1256 → 748 |
| 3b Purple candles (not used in the game today) | `Skull_Candle_Purple`, `_Big` | 1256 → 748, 1284 → 744 |
| 4 Masks | bee and roach mini bosses and their pumpkin forms, `Cockroach_Giant`, `TheBee 1`, `TheCockroach`, `TheCockroach 1`, `Pumpkin_6` and its three variants | 1016 → 616, half masks 556 → 316 and 624 → 294 |
| 4b Spiders' skull | `Spider_Boss_PumpkinButt`, `TheSpider`, `TheSpider 1`, `Spider White` | 1084 → 532 |
| 5 Playground | `Giant_Skull`, `Skull_Mini` (violet eyes) | 2056 → 982, 2056 → 404 |
| 6 Break pieces | `Skull_drop`, the three candles, the door's candles | 1572 → 652 (five together) |
| 6b Weapons that wear pieces | `Hammer_Skull_drop`, `Boong_Gun` (their own paint kept) | same pieces |

Code change: `SkullReveal.cs` has a new value `front`. The two hat skulls now end their spin with the face to the player. (The old ones showed the back of the head.)

## Tested in the Editor (Play, throwaway save, 2026-12-28; not in a headset)

| Group | What ran | Result |
|---|---|---|
| The menu | Dry run; each group in; all back to the old ones; in again | 18 models at the right size, 0 missing. Back: 60 of 60 old models, no line different. In again: the same as before |
| 1 Hats | Both hats of the Bedroom table lifted, with the reveal, in both themes; the Halloween pumpkin hat too | Right skull under each, once; it broke; the room moved on exactly once; the face ends towards the player |
| 2 Loose | Shelves and random spawns, picked up, thrown, hit until broken | Break into the five new pieces. (A soft scripted throw alone didn't break them, hits did: as before) |
| 3 Candle | `Jenga_Block`, `Jenga_Block Chaos`, `Door_1-4_Set` | 4 of 4 flames on the wicks, standing, while the blocks fall, and lying |
| 4 Masks | Every mount in both themes, front and side, then defeated | Halloween: they show on the bee and roach bosses (both looks), the pumpkin spider boss's skull, `Pumpkin_6` and its variants. Christmas: on `Pumpkin_6` and its variants; the bosses' winter looks hide the mask, as they hid the old one |
| 5 Playground | Giant hit until down, its slimes, the return after 15 s, the mini | Collider and slimes unchanged; it comes back with the new face |
| 6 Pieces | `Skull_drop`, `Hammer_Skull_drop`, `Boong_Gun` | 5, 10 and 5 new pieces, 0 old ones; the weapons' paint kept |

Left open: `Giant_Skul_Drop` (the giant's own broken pieces) is still the old brown model. The giant isn't in today's game.

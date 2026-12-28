> Reference copy • [Open current project source](../../../../docs/clover-choices/hat-review/README.md). If the files differ, use the current source.

# Room-choice hats and bare tabletops (2026-12-24)

Plan: `docs/clover-choices/429-Witch-Hats.md`. Looks only: which hat gives which room, the skulls, the random picks, the saves, the sounds and the throwing are the same. The glow round the hats is off (user, 2026-12-24).

## Pictures

- `01_tables_before_after.jpg`: three hats, two hats in the living room, two hats in the bedroom, standing and seated.
- `02_tables_more_angles.jpg`: front, side, from above.
- `03_hats_all_sides.jpg`: each hat from five sides.
- `04_in_play.jpg`: in Play, with the room signs and a lifted hat, without the glow.

## The hats

- The models are the user's own edit: `Tools/Art/WitchHats/Room_Choice_Hats.blend`. Claude made the first version; the .blend is the master now.
- To change them again: edit and save the .blend, then run `export_hats.py` (it only reads the .blend) and go back to Unity. The prefabs keep their links.
- Swapped on `Hat_Green`, `Hat_Black` and `Hat_Blue` (Assets/Prefabs/Items): model, material, collision shape, and the glow (`GrowthParticles`) switched off. Names, links, positions and FSMs were left alone.

| Hat | Triangles before | Now | Points (vertices) in Unity now | Height in Blender | Materials |
|---|---|---|---|---|---|
| Green | 572 | 544 | 1,075 | 0.268 m | 1, shared by all three |
| Black | 572 | 544 | 1,090 | 0.286 m | 1, shared by all three |
| Blue | 572 | 544 | 1,077 | 0.279 m | 1, shared by all three |

The old hats had about 370 to 425 vertices; the new ones have more because of their sharp edges and colour borders. One mesh and one material slot each, as before, so the draw calls should be the same (not measured on a Quest).

## Snow

Five places on four prefabs wore snow, all from the theme rows `Hat Table Snow`. They are gone. The other 38 prefabs with tables were clean. See `TABLE_AUDIT.md` and `table_audit.csv`.

## Tested in the Editor

- Compile: 0 errors. The hat menu and the table clean up, run twice: nothing left to change. The open scene was never changed.
- Christmas > Halloween > Christmas: all 1,941 theme rows back on Christmas, tables bare on both sides, hats unchanged.
- Hats dropped on five table and hat sets: they lie flat (turned 0.6 degrees at most), stay in their spots, 16 mm or more between neighbours.
- Reach: points all round each hat, 72 of 72 within a hand's 10 cm (old hats: 68 of 72).
- In Play, on a throwaway save, no headset (the hands were moved by a script):
  - all three tables (storage 3 hats, bedroom 2, living room 2), each colour lifted, with the left and the right hand (the hand's own reach was read at blue's brim and tip and green's tip; the rest rests on the points above);
  - every lifted hat gave its own room and exactly one skull; taking the other hats right after gave no second one;
  - thrown at 4.0 m/s (green, black, blue);
  - game left and started again on the same save: one hat on the table, the room chosen before, one skull;
  - a new run after that: a fresh table with two hats;
  - broken table pieces wear plain wood and metal; no glow on any hat; 0 errors.
- Not tested: leaving the game while a hat is in the air; the hats on a Quest.

## Left for the headset

- Size and colour of the hats in the hand, seated and standing, in both eyes.
- Grabbing by the brim and by the tip with real hands, from near and far.
- Throwing by hand: how it feels with the new shape.
- Quest frame time with a hat table and its signs up.

## Undo

- Hats: Tools > 429 Game > Rooms > Room Choice Hats > Back To The Old Hats. This also brings the glow back. (Apply puts the new ones back.) Only the glow: tick `GrowthParticles` on in each hat prefab.
- Snow on the tables: the originals are in `Documents/429R_claude_backups/2026-12-24/witch_hats/before` (four table prefabs, `Christmas Theme.asset`, `ThemeHatTableSnowMenu.cs`).

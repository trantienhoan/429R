> Reference copy • [Open current project source](../../../../docs/clover-choices/hat-review/TABLE_AUDIT.md). If the files differ, use the current source.

# No snow on any tabletop: the audit (2026-12-24)

Tool: Tools > 429 Game > Theme > Christmas Setup > 14 Bare Tabletops > Check (Changes Nothing) / Clean Up. The full list, one line per prefab: `table_audit.csv`.

## Snow found and removed (5 places, 4 prefabs)

| Prefab | Part | It wore | It wears |
|---|---|---|---|
| Lair_Hat_Table | root [0] | Hat_Table_Wood_Snow_Mat_Xmas | Lair_Wood_Aged_Mat |
| Lair_LR_Hat_Table | root [0] | Hat_Table_Wood_Snow_Mat_Xmas | Lair_Wood_Aged_Mat |
| Lair_LR_Hat_Table | root [1] | Hat_Table_Cloth_Snow_Mat_Xmas | Sofa_Furniture_Mat |
| Lair_Hat_Table_Drop | Livingroom_Table_2_Drop.000 [0] | Hat_Table_Top_Snow_Mat_Xmas | Lair_Wood_Aged_Mat |
| Lair_LR_Hat_Table_Drop | Livingroom_Table_2_Drop.000 [0] | Hat_Table_Top_Snow_Mat_Xmas | Lair_Wood_Aged_Mat |

All five came from the theme rows noted `Hat Table Snow` in `Christmas Theme.asset`. They were taken out by the theme's own step, so the Halloween wood and cloth went back first (the pack has 1,941 rows now, 1,946 before).

## Tables checked and found clean

42 of 942 prefabs have a table, desk, bench, coffer, counter, anvil or plinth in them, 254 parts in all:

- **PlayGround and house** (5): Play_Ground_Z, House_Table_Anvil, House_Work_Table, PG_Bench, Table_2_small
- **Bedroom / living room (old set)** (10): Bedroom_Coffer, Bedroom_Coffer_Metal, Bedroom_Work_Table, Bedroom_Work_Table_Metal, Livingroom_Table, Livingroom_Table_2, Livingroom_Table_2_Metal, Livingroom_Table_2_small, Livingroom_Table_3, Livingroom_Table_Metal
- **Hat tables** (6): Bedroom_Coffer+Magic_Hats, Livingroom_Table_2+Magic_Hat, Lair_Hat_Table, Lair_Hat_Table_Drop, Lair_LR_Hat_Table, Lair_LR_Hat_Table_Drop
- **Bowling arena (plinths, counters)** (3): Bowling_Arena, Bowling_Lane, Fire_Column
- **Broken pieces** (7): Bedroom_Coffer_Drop, Livingroom_Table_2_Drop, Livingroom_Table_3_Drop, Livingroom_Table_Drop, PG_Bench_Drop, PG_Table_2_Drop, Work_Table_Drop
- **Lair rooms** (10): Lair_Coffer, Lair_Coffer_Drop, Lair_LR_Table_2, Lair_LR_Table_2_Drop, Lair_LR_Table_3, Lair_LR_Table_3_Drop, Lair_Table_Small, Lair_Table_Small_Drop, Lair_Work_Table, Lair_Work_Table_Drop
- **Dreamland** (1): Dreamland_Island

No table stands in `2 Game Scene` itself (0 parts): all of them come from these prefabs. The same table spawned later, or its broken pieces, is one of these.

## The other way round: everything that wears snow

Every renderer in the 942 prefabs with a snow material was listed too, so a table with an odd name could not hide. What is left is not a table and stays: room floors, fairy lights and wreaths, rooftop walls and gates (caps), the arena floors, the snowman's bridge, the bowling lanes and drifts, snowballs, snowmen and their faces, the tree and its broken pieces. No scene in `Assets/Scenes` uses a snow material directly. The falling snow has no collisions: it never settles on anything.

## What could put it back

- `14 Hat Table Snow` (the menu that made it) is now `14 Bare Tabletops`: it can only take snow away.
- Snow caps (7 Decor) are built only on the rooftop's stone walls (`Rooftop_Wall_Mat`). No table wears that.
- Ten other setup steps were run as dry runs on Halloween (1-7, 11, 12, 13): none of them names a table.
- Christmas > Halloween > Christmas, with a clean up on both sides: 0 changes, 1,941 of 1,941 rows on Christmas, tables bare.

Not looked at: XR Interaction Toolkit samples and the Pocket Portal demo (never in the game).

# Christmas pictures (put in 2026-12-22)

Plan: `docs/429-Xmas-Picture-Replacement.md`. Tool: `Exports/Xmas/tools/xmas_pictures.py`.

| Where in the game | Picture | Texture changed |
|---|---|---|
| Picture_Hang_1 | Small/429_Xmas_CocoaBath | shared furniture atlas, box 985,486 to 1273,777 |
| Picture_Hang_2 | Small/429_Xmas_StarThief | shared furniture atlas, box 1285,261 to 1492,469 |
| Picture_Hang_3 | Small/429_Xmas_BoxingDay | shared furniture atlas, box 999,259 to 1211,472 |
| Picture_Hang_4_Broken (9 pieces) | Small/429_Xmas_StarThief | Holiday_Jigsaw_Tangled.png |
| Picture_Hang_8_Broken (28 pieces) | Big/429_Xmas_SnowFortShowdown | Holiday_Jigsaw_Sled_Ride.png |

- Atlas: 172,020 of 4,194,304 pixels changed, none outside the three boxes. File names, .meta files (GUIDs, import
  settings) and materials are unchanged. The originals are in `_originals/`.
- Back to the old pictures: `python -I Exports/Xmas/tools/xmas_pictures.py --restore`
- The other wide picture (Toy Workshop) instead of the snow fort: `python -I Exports/Xmas/tools/xmas_pictures.py --apply --toy`
- `compose_paintings.py --atlas` and `xmas_prints.py` start again from the Halloween atlas: run `--apply` again after them.
- Picture_Hang_1 and _2 only come through `Random_Picture_Deco.prefab`, which nothing in the game uses now, so players
  see Picture_Hang_3 and the two jigsaws.
- Left alone: Picture_Hang_4 (the lair portrait), Picture_Hang_8 whole (it has no Christmas canvas), 1 to 3 _Broken, and
  everything Halloween.

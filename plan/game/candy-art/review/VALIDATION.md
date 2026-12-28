> Reference copy • [Open current project source](../../../../docs/candy-art/review/VALIDATION.md). If the files differ, use the current source.

# Wrapped candies: what was checked (2026-12-24, second PC)

Plan: `docs/candy-art/429-Candy-Models.md`. Nothing is committed. No scene needs saving: no scene holds a copy of its own.

## Triangles (plan: 300 to 500)

| To eat | Old | New | Magic | New |
|---|---|---|---|---|
| Candy_1 Max Health | 216 | 292 | Chain Zap | 236 |
| Candy_2 Weapon Efficiency | 108 | 336 | Deep Freeze | 432 |
| Candy_4 Move Speed | 216 | 292 | Big Shove | 312 |
| Candy_5 Toughness | 504 | 332 | Bubble | 368 |
| Candy_7 Throw Power | 288 | 404 | Candy Magnet | 356 |
| Candy_8 Fist Size | 288 | 420 | Sweet Heart | 296 |

Four are a little under 300 (236, 292, 292, 296): their signs are simple shapes. All twelve share one material and one 128 x 128 palette.

## Checked

| Check | Result |
|---|---|
| Scripts compile (offline and in Unity) | 0 errors |
| Dry run, apply, apply again | 53 to change, 53 changed, then 0 changed |
| Prefab changes | Only mesh and material. Unity also wrote five default values of Enemy Hit Damage into each candy |
| Prefab ids, names, physics, grab, sounds, FSMs | Not touched |
| Front, back, turned, bright, dark (Editor pictures) | Signs read the right way round on both sides (05, 06, 07) |
| Shop panel, copy of the scene's (Editor) | Pictures and names right, every name fits (04) |
| Magic boards, built by the game's own code (Editor) | All six new models show (08) |
| Gift basket, metal basket, Dreamland sweets, the PlayGround's basket (Editor) | New look (09) |
| Play, throwaway save, no headset: drop | All six lie on the floor with the new look (10) |
| Play: grab | Candy_1 held in the right hand (11) |
| Play: eat | Six eaten, each raised its own stat |
| Play: break | Six broken, 30 pieces, named Candy_Drop.000 to .004 |
| Play: errors in the console | 0 during the candy test |
| Back To The Old Candies, then Apply again | Old look back in every file, then the new look again. The five Dream_Candy prefabs get new inner ids each time, nothing else differs. Unity warned "inconsistent result" for the icons drawn twice; all 12 still load and show right |
| Play: 60 candies in view, new against old | 5.07 ms a frame against 5.17 (Editor, four turns each), same batches (100), about 5% more triangles in view. A first run said 8.2 against 5.8, but it timed the new ones right after they spawned |

## Not checked

- In a headset: size in the hand, reading the signs from a distance, Quest frame time.
- The Halloween theme in Play. The theme pack has no rows on these candies, so both themes show the same ones.
- The road candies on the Back Road: changed and listed by the command, not looked at.
- The Adventure setup menu's new magic candy step: compiled, not run.

## To know

- **Colours:** the plan's table is used for all six. Candy_7 and Candy_8 were cream eyeballs before; cream would make them look the same.
- **Magic boards:** the round badge beside the candy is gone (user, 2026-12-24: it repeated the candy's own sign), in the Clover look and the old look; the candy stands in the middle, about half as big again. `ChoiceBoard.cs`; the file before: `Documents/429R_claude_backups/2026-12-24/candy_art/originals_badge`. The candy rocks 25 degrees to each side, 5 s there and back, instead of turning, and glows by 0.35 of its colours on the boards only (user; its material has 0.13; 0.3, 0.45 and 0.6 compared in the dark and in bright light, from 0.45 yellow and blue wash out). Both looks opened in Play: angles -25.0 to 25.0, 0 errors (12; 08 is the Editor picture).
- **Shop:** the price icon is also a red wrapped candy, a bit like the Fist Candy.
- **Floating:** a resting candy's lowest point is 13 to 17 cm above the floor, because its solid ball is 30 cm in radius. The ball is the old one (physics kept).
- **Back Road "Candy Village":** its giant candy corns are baked into `Assets/Data/Effects/Back Road Scenery.asset` and still have the old look.
- The old models stay: Dreamland's marshmallows use `Candy_5.fbx`.

## Make them again

1. Colours or shapes: `docs/candy-art/candy-models.csv` and `Tools/CandyArt/build_candies.py`, then
   `blender -b --factory-startup --python Tools/CandyArt/build_candies.py`.
2. Unity: Tools > 429 Game > Candies > Wrapped Candies > Check, then Apply. "Draw The Icons Again" after a colour change.

## Undo

- Tools > 429 Game > Candies > Wrapped Candies > **Back To The Old Candies** (old look, icons, baskets, magic boards).
- Or the files as they were before: `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-24/candy_art/originals` (shop names too).

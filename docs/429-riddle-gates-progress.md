# Riddle Gates on the Back Road: what is built and what was measured

2026-12-26. Plan: [429-Runner-Riddle-Gates.md](../plan/game/429-Runner-Riddle-Gates.md).
Tested in the Unity Editor only. **Nothing here has been in a headset yet. The switch is on.**

## What the player meets

From about 150 m on, a castle wall with three doors stands across the road every 120 to 180 m. Over the doors is a small riddle, on each door an answer. The door in line with the player's head has the gold frame. No hand, no button, no words.

| Metres | Riddles | Time to read |
|---|---|---|
| up to 100 | none | |
| 100 to 299 | count 1 to 5 pictures, plus up to 10. The run's first is 2 + 3 or three stars | 6 s |
| 300 to 599 | also minus, plus up to 20, pictures plus pictures, A B A B ? | 5.5 s |
| 600 to 999 | also times, up to 20 | 5 s |
| from 1,000 | also division without a rest, number rows with step 1 or 2 | 4.5 s |

| Answer | What happens |
|---|---|
| Right | The door bursts, a bell, a check and the streak's flame. 18 candies lie behind it, two by two |
| 3 right in a row | 22 candies |
| 5 in a row | 18 candies and a Fairy Shield, 20 s |
| 10 in a row | 18 candies and a Candy Magnet, 6 s. It starts where the road's candies start again, so no second is lost. Then the count goes round again |
| Wrong | The door folds flat, a wooden bonk, one stumble like a barrel's. The right answer is shown down the road. The streak is over |
| Wrong with a shield | The shield takes it: no stumble. The streak is over |
| No fair chance (a bug on the face, looked away, the giant's roar, too late, a jump past it) | The wall sinks. No prize, no stumble, the streak stays |

## Switches

- `Tools > 429 Game > Runner > Riddle Gates > Riddle Gates On`: the one switch. Off, the road is exactly as before. It is the tick `Riddles` in `Assets/Resources/Back Road Pacing.asset`; every number (places, seconds, candies) stands below it.
- `... > Set Up`: puts the model, picture, materials and sounds together again after a change. Can be run again safely.
- `... > Test The Riddles And Roads`: works out 24,000 riddles twice and builds 400 roads.
- Only the Back Road run by itself has them. The old pacing, practice and everything else never do.

## Where things are

- Code, all in `Assets/Scripts/Runner`: `RunnerPuzzle.cs` (the riddles), `RunnerGatePlan.cs` (where the walls stand), `RunnerRiddles.cs` (question, answer, streak, prizes), `RunnerGateWall.cs` (what is seen), `RiddleGateLook.cs`. Menu and tests: `Editor/RiddleGatesMenu.cs`, `Editor/RiddleGateTests.cs`.
- Small changes in `BackRoadRunner.cs`, `BackRoadRunner.Solo.cs`, `RunnerRoad.cs`, `RunnerRows.cs`, `RunnerPacing.cs`, `RunnerExtras.cs`, `RunnerShow.cs`, `Editor/BackRoadPacingMenu.cs` and `Adventure/GameHud.cs` (a small picture before the last line).
- Model, picture and how to make them again: [Tools/Art/Riddle_Gate](../Tools/Art/Riddle_Gate/README.md). The wood, slate and gold are the castle doors' own picture.
- Shaders `RiddleGate.shader`, `RiddleSigns.shader`; materials in `Assets/Materials/Riddle_Gate`; the list of parts and sounds in `Assets/Data/BackRoad/Riddle Gate Look.asset`.
- Sounds are the project's own: `Clear,_resonant_bell_1`, `bone_bonk_1`, `ka_ching`. No new controller buzz.
- No scene or prefab was changed: the wall is made while the road opens.

## Good to know

- The digits are the Knight's font, but its 4 closes up from afar and reads as a 9. The sheet has its own open 4.
- In a new slot's dark first walk the story switches off every particle effect, the road's own sparkles too. The riddle stars are drawn as signs instead, so they are always there.
- A run that won a shield or a magnet goes on the "with pick-ups" best list, as one with a picked-up card does.

## Tested

| Test | Result |
|---|---|
| Switch off, compared with the code before | Three seeded runs (300 m caught, 640 m left, 1,100 m finished) are the same at all 40 marks: seconds, frames, candies, score, bumps, coins. 200 planned roads of 3,000 m, 410,185 barrels and candies: identical. The old pacing test gives the same text |
| Switch on, as saved | The road by itself has riddles. In practice, with the old catch and with the old pacing it has none. The pacing test gives the same text |
| Riddles | 24,000 riddles of 1,000 runs worked out again by a second way: one right door each, 8,000 times left, middle and right. From 1,000 m 60% sums, 30% pictures, 10% patterns |
| Roads | 400 roads of 3,180 m, 8,152 walls: the first at 150 to 156 m, then 120 to 221 m apart (152 on average). Never less time to read than planned, at least 2.5 s from a wall to the next barrel. No candy points to a door |
| Every kind, right and wrong | 8 of 8 each: the right prize, only in the winning lane, one stumble for a wrong door, the wall gone behind the player |
| Lane | On the line (-0.80 m) it keeps the lit door; 4 cm past it the next one; back within 5 cm keeps; a change of mind in the last 2.2 m counts |
| Streak | 3, 5, 10 give 22 candies, 18 and the shield, 18 and the magnet; all of them can be picked up. The magnet starts 9.6 m past the wall and lasts 6.00 s |
| Shield | Takes one wrong door without a stumble, the streak is over, the next wrong door stumbles |
| Not fair | Looked away, bug on the face, bug at the last moment, jumped near, jumped past: the wall goes, the streak stays |
| Body | Seated (eyes at 1.05 m) and tall (1.95 m): seen and answered |
| Head beside the rig | Half a metre to the right and to the left of the play area's middle: the door in line with the head counts, right and wrong |
| Pause | 1.5 s in the middle of a question: nothing moved, the right answer still counted |
| The run ends in the middle of a question | Caught, RETRY, Finish, HOME, Leave the Run, back to the rooftop: the wall is gone, no object or mesh left, a new run starts with streak 0 and an easy riddle |
| Looks | Christmas (bulbs, snow on the wall): all eight kinds right and wrong. Every day (neither): all eight right, four of them also wrong. All can be read from the pictures |

## With riddles and without

More candies on the owner's word, 2026-12-26 ("put more candies behind the right doors"): 18 behind every right door and 22 behind the third in a row. It was 3 and 5, and none with the shield and the magnet.

The same test runner on six roads, 1,200 m each, told to answer 80% right. It is simple and never jumps.

| Road | Riddles right | Candies with | Candies without | Score with | Score without |
|---|---|---|---|---|---|
| 101 | 6 of 7 | 357 | 303 | 2,985 | 2,715 |
| 102 | 7 of 7 | 409 | 436 | 3,245 | 3,380 |
| 103 | 7 of 7 | 433 | 438 | 3,365 | 3,390 |
| 104 | 7 of 7 | 382 | 361 | 3,110 | 3,005 |
| 105 | 4 of 7 | 334 | 406 | 2,870 | 3,230 |
| 106 | 6 of 7 | 368 | 395 | 3,040 | 3,175 |
| **Average** | **37 of 42** | **381** | **390** | **3,103** | **3,149** |

- **The score is about even now:** 1.5% lower on average, from 11% lower (three wrong doors) to 10% higher. With 3 and 5 candies it was 3 to 15% lower on roads 101 and 102.
- A wall keeps about 16 candies off the road: there are none while a question is up, or they would point to a door. Over 400 roads that leaves 78% of the road's candies.
- Bugs jump by chance, so the same road differs a little from run to run. Roads 101 and 102 without riddles were played before the change, which does not touch a road without riddles.
- Time (226.2 s), Clover Coins (paid by metres) and best distances are the same. The giant is 10.0 m behind on average after 300 m with riddles, 10.3 to 10.4 m without; nobody was caught.
- To change it: `Candies` (18) and `More Candies` (22) in Back Road Pacing.

## What it costs

Measured in the Editor on the PC, the same view at 9 m from the wall, with the wall and without it, three times each. (One of the three without it was slower than all others, 8.5 ms, and is left out.)

| | With the wall | Without it |
|---|---|---|
| Main thread, average | 6.1 to 6.2 ms | 6.0 ms |
| 95 of 100 frames under | 7.5 to 7.7 ms | 7.2 to 7.3 ms |
| Batches | 76 | 64 |
| Triangles in view | 19,000 | 18,000 |
| New memory a frame | 52 KB | 50 KB |

- While a door bursts: 7.0 ms on average, 74 batches, 20,000 triangles.
- The whole wall is 17 meshes with 1,674 triangles; 1,374 are drawn with a question up. 2 materials. No light, no shadow, no collider, no particles.
- Memory on the PC: signs 1.3 MB, meshes 0.3 MB. The door picture (5.3 MB) is the castle doors' own and is in the game once.
- Memory on Quest, worked out from the import settings: signs 0.7 MB (ASTC 4x4), door picture 0.6 MB (1024, ASTC 6x6), meshes 0.3 MB.
- Opening the road takes 7.0 to 7.8 ms with riddles, 6.6 to 7.2 ms without. Nothing is made or destroyed while running.
- **Frame rate on a Quest or in a PC headset is not measured.**

## Only a headset can show

1. Can every sum and picture be read in time, from the first metre it is up, in both eyes, also at 1,000 m?
2. Does running at a wall feel fine, and do the bursting boards and the folding door stay comfortable near the face?
3. Is it clear without a word that the head's lane chooses the door, and is the gold frame noticed?
4. Is a wrong door funny and not annoying? Is the right answer seen down the road?
5. Are walls every 120 to 180 m the right number, and are 18 candies a nice reward or too many at once?
6. Are bell, bonk and candy sounds loud enough beside the music and the giant?
7. Seated play, and a small room: can all three doors be reached?
8. Frame rate on Quest and on the PC with a headset.

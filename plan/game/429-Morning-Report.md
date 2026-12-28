# Morning report | 28 December 2026

What the night built from [the final plan](429-Hunt-Plan-Final.md). Everything below ran in the Unity Editor on a throwaway save. **Nothing has been in a headset, and no build was made.** Numbers come from a bot that hits by script: they say whether the rules hold, not whether it is fun.

## In short

| Step | State | Switch |
|---|---|---|
| 1. One hat is always hide and seek | Done, tested | One Hat Always Hide And Seek |
| 2. Midnight Reading, he escapes and hides again | Done, tested | Midnight Reading |
| 3A. Snowball War (Pumpkin War on Halloween) | Done, tested on all four levels | Snowball War |
| 3B. Living-room boxing | In the game. Expert fits. Hard ended too soon that night and got its own rule later that day; Easy stays short on purpose. Later still: [Expert's five knockdowns and fewer candies](../../docs/429-review-rest-progress.md) | Living Room Boxing Terms |
| 4A. Castle skulls, all six groups | Modelled, in the prefabs, tested | Art > Castle Skulls > Back To The Old Skulls |
| 4B. Winter spider card | Done | Christmas Setup > 46 |
| 4B. Winter portrait | Done. **Hangs at Christmas since your yes** (28 December, morning) | Christmas Setup > 47 |
| 5. The other seven rooms | Measured that night. Built and tested later that day, **switched off until you have played Midnight Reading**: [results](429-Room-Layouts-Measured.md) | The Seven Other Hide And Seek Rooms (off) |
| 6. Bigger challenges after a win | Done, tested | Bigger Challenges After A Win |
| 6. Rooftop: gates open sooner after a win | Done, measured | Rooftop Gates Open Sooner After A Win |

The switches without a path are in Tools > 429 Game > Adventure > Hunt And War > On or Off. Each works alone.

## What to test in the headset (about 10 minutes)

First press Play in the Editor, start a run, then pick the room in the menu. It comes as the next Bedroom or Living Room.

1. **Snowball War on Defence I** · `Hunt And War > Next (Play Mode) > Living Room: Snowball War`. Play the first minute without reading. Hit one with a book, smash the sofa he hides behind, try to catch a ball. Is looking for the laughing head afterwards natural?
2. **Midnight Reading** · `Next (Play Mode) > Bedroom: Midnight Reading`. Standing and seated: can you find him? Is the second escape funny or annoying? Does the last find move the room on, once?
3. **One Expert bout** in the Living Room bonus. How long, how many clean counters, are you tired? Look at both hat skulls. The winter portrait hangs in the Storage.
4. **Snowball War on Defence III.** Smash all the furniture. Do you see every ball coming, and is it still fair?

The Defence level is picked with the leaves on the Fairy's card, on a slot that has won.

## Two things for you to decide

1. **Boxing on Hard** still ends after about 21 s. The likely cause: on Hard most hits still count double. Expert's new rule (only a hit during his punch or after a parry counts double) would make it longer. The plan gave that rule to Expert only, so I left it. **Built later that day** with [GPT's softer rule](429-After-Overnight-Review.md): 45 to 78 s with a new test fighter, headset test left ([progress](../../docs/429-hard-boxing-progress.md)).
2. **The spiders' painted skull** looks a lot like the Punisher's. Old paint, nothing changed. Worth a new one before Steam. **Done later that day:** the spiders, both spider cards, the cockroach and the bees have [a new skull](../../Tools/Art/Spider_Skull/README.md).

## 1. Hats

- The second hat is always hide and seek: the plain Bedroom, Chaos Bedroom or Midnight Reading, and the plain or Chaos Living Room. The first hat is always a challenge, never the same one twice in a row.
- The plain Bedroom and Living Room pay 20 Wraps now, not 10. Pumpkin Party also pays 20 (it was 15), so no hat is worth less than another.
- 800 simulated runs (400 first runs, 400 after a win): 0 against the rules.

## 2. Midnight Reading

- He has to be found twice on a first run and three times after a win. Found, he laughs, puffs away and hides elsewhere with another face. Only the last find is the real one.
- Hints: he laughs after 8 s, peeks longer after 16 s, moves closer after 25 s. No clock.
- Small surprises lie in wrong places. All furniture smashed: he stops escaping.
- Fixed the same night: hitting and grabbing him in one laugh could count as two finds; the hints stopped for good after the first hit of the last round; sweets and skulls you had picked up stayed behind in later rooms.
- On Halloween he kept the same face every time, because all pumpkins share one carved head. Now he changes between three of your own pumpkin heads (`pumpkin_evil`, `pumpkin_0`, `pumpkin_3`).

  ![his three Halloween faces](morning-2026-12-28/halloween-faces.jpg)

- Tested in both themes: hit, grab, another face each time. At Christmas also: hints, everything smashed, fallen out of the room (he comes back at the same find), quit in the middle (the same room comes back); paid 20 Wraps once, the room moved on once. About half of the floor squares are free to stand on.

## 3A. Snowball War

The old purple seals are gone from the game. The code of Return To Sender is still there, but it no longer comes up. With the switch off, the Living Room simply uses its other challenges. Saves are not affected.

| Level | Snowmen | At once | Bot's time | Shortest gap between two balls | Hits on a bot that stands still |
|---|---:|---:|---:|---:|---:|
| First run | 3 | 2 | 12 to 25 s | 2.45 s (rule: 2.40) | 1 to 4 |
| Defence I | 5 | 2 | 13 to 24 s | 1.90 s (rule: 1.90) | 0 to 3 |
| Defence II | 7 | 3 | 17 to 30 s | 1.56 s (rule: 1.55) | 1 to 3 |
| Defence III | 9 | 3 | 19 to 30 s | 1.30 s (rule: 1.30) | 2 to 9 |

The bot hits someone about every two seconds and hardly misses, so it is faster than the plan's times (18 to 60 s). You will need longer; how long is for the headset. Standing still for a minute on Defence III, you get hit by 16 of 17 balls. Two balls at most were in the air at once, as the rule says.

Paid once (20 Wraps, 23 on Defence I), then the room moved on once. Dying in the fight: one revive as always, then game over, nothing left behind. Quitting in the middle: the same room and the same challenge come back, nothing paid.

**Odd cases, each run once and passed:** one touch on two parts of a body counts once; the last two hit at the same moment (one laughing head comes out, one handover); a snowman hit by his friend's ball gets dizzy, never counts; cover carried off; all furniture gone; the player walking about; the player's back turned (no ball from behind in 9 s); a ball still in the hand when the fight ends (harmless, gone once let go); a big box thrown through the room; a held book stops 5 of 5 balls; seated eyes at 1.0 m on Defence III with throws only (9 of 9, 73 s); left alone for 75 s (he comes out by himself, no free win).

**Found and fixed the same night** (tested again after the fix):

- With every piece of furniture smashed, no new snowmen came and the fight could end without its reward. Now they come and stand in the open: 9 of 9 on Defence III in a completely empty room.
- After a hit you now really get 2.2 s of rest. A second snowman who was already winding up could throw into it.
- Two balls could leave closer together than the rule after a slow frame.
- A snowman behind books on a sofa could not be reached by low throws. He now picks a freer place, and moves on after 16 s without being hit.
- A ball still in your hand after the fight gave an error when you picked it up again. A ball you threw and a snowman used again could still count as yours. Hanging balls piled up behind a player who walks about (now 3 at most).

**Cost** in the same furnished room, Editor on this PC: 3.40 ms of game work a frame without the fight, 3.51 ms with it (room for 90 frames a second: 11.1 ms). About 20 KB more memory use a frame. In the headset: not measured.

## 3B. Living-room boxing

Only the bonus after the Living Room. Gate 2, the boxer you draw, and Easy are as before.

- **Expert:** only a hit during his wind-up or throw, or right after a parry, counts double. After the first knockdown he feints more; after the second he reads the same hand three times running and comes back.
- **Hard:** three quick head hits, and he closes both gloves before his face for a moment. His body is open then.
- The plan's numbers are in: Easy ×1.00, Hard ×1.15, Expert ×1.30.

The bot throws up to 3 punches a second and goes for openings. Against the old Expert it wins in about 21 s, in the first round, like your two recorded bouts (24 s).

| | Bouts | Average length | Over in round 1 | Head hits that count double | First knockdown | Candies |
|---|---:|---:|---:|---:|---:|---:|
| Expert, old | 5 | 21 s | 5 of 5 | 71% | 5.3 s | 152 |
| Expert, new rule, ×1.00 | 5 | 37 s | 4 of 5 | 29% | 6.9 s | 184 |
| Expert, new rule, ×1.15 | 5 | 48 s | 3 of 5 | 32% | 8.0 s | 259 |
| **Expert, new rule, ×1.30 (in the game)** | 9 | **58 s** | 4 of 9 | 36% | 8.4 s | 309 |
| Hard, old | 4 | 18 s | 4 of 4 | 72% | 4.7 s | 81 |
| **Hard, new, ×1.15 (in the game)** | 6 | **21 s** | 6 of 6 | 65% | 5.9 s | 86 |
| Hard, tried at ×1.50 | 5 | 24 s | 5 of 5 | 70% | 7.4 s | 104 |
| Easy, unchanged | 3 | 13 s | 3 of 3 | 48% | 2.2 s | 30 |

- **Expert reaches the plan's 55 to 75 s on average, but it is all or nothing:** four of nine bouts ended in a K.O. after about 25 s, the other five went all three rounds (84 s) with 5 or 6 knockdowns.
- **Hard and Easy do not reach their goals** (40 to 60 s and 25 to 45 s). Higher numbers hardly help on Hard, because most hits still count double there. See the question near the top.
- **A longer bout pays about twice the candies** (309 instead of 152 on Expert) and costs more health. The reward formula is unchanged.
- One punch told twice, at once and again 1.2 s later, counts once.
- Fixed the same night: Hard's closed gloves opened again too early. The Hard row is from after that fix.
- Left out of the table: three first bouts in which no punch of the bot landed. Its keyboard controls were still off, a fault of the test, not of the game.

## 4A. Castle skulls, group by group

Real geometry in all six groups: 18 new models, 17,040 triangles before, 8,308 now. The old `Skull.fbx` was not touched.

- **Source:** [Castle_Skulls.blend](../../Tools/Art/Castle_Skulls/Castle_Skulls.blend), scripts and rebuild steps in the [README](../../Tools/Art/Castle_Skulls/README.md)
- **Export:** `Tools/Art/Castle_Skulls/Export/Castle_Skulls.fbx` → `Assets/Models/Castle_Skulls/Castle_Skulls.fbx`, texture and glow map in `Assets/M_Textures/Castle_Skulls/`
- **Every changed binding,** prefab by prefab: [BINDINGS.md](../../Tools/Art/Castle_Skulls/BINDINGS.md)
- **Menu:** Tools > 429 Game > Art > Castle Skulls: What Would Change (a dry run), each group alone, all, and Back To The Old Skulls. Back was tried: 60 of 60 old models returned with no line different, then the new ones went in again.

![all skulls, old and new](morning-2026-12-28/all-old-and-new.jpg)

- [x] **1. Both magic hats.** `Skull_Stuffs`: square eyes, flush blue diamond, 1084 → 574 triangles. `Skull_Chaos`: uneven eyes, jagged purple stone, 1084 → 568. The horn is gone. In Play: each hat shows the right skull once, it breaks, the room moves on once. Both now end their spin with the face to you (before, you saw the back of the head). At Halloween the green hat still brings the laughing pumpkin (`Skull_Pumpkin`, not changed): seen in Play, once, it broke, and the Pumpkin Party came.
- [x] **2. Chip and Grump.** `Skull_2` (1056 → 550) and `Skull_3` (1056 → 580). In Play: on the shelves, picked up, thrown, broken into five new pieces.
- [x] **3. Candle skull.** `Skull_And_Candle`, 1256 → 748. In Play: on both Jenga towers and on the candle door the flame sits 3 cm over the wick, 4 of 4, standing, while the blocks fall, and lying.
- [x] **4. Enemy masks and spider skulls.** 1016 → 616, half masks 556 → 316 and 624 → 294, spiders 1084 → 532, at every old mount. In Play, in both themes, each one looked at from the front and the side, then defeated:
  - **Halloween:** the mask shows on the bee boss, the green bee boss, the roach boss, the green roach boss, and on `Pumpkin_6`, `Pumpkin_6_Chaos` and the two half-mask pumpkins. The skull shows on the pumpkin spider boss. The eyes look out through the holes.
  - **Christmas:** the masks show on the snowballs, over the wide-eyed face and the laughing face. On the bosses the winter looks hide them, just as they hid the old ones.
  - All ten still die as before. Place, turn and size of the pumpkins' masks are the same numbers as before.

  ![masks at Halloween and Christmas](morning-2026-12-28/enemy-masks.jpg)

- [x] **5. Playground giant and mini.** 2056 → 982 and 2056 → 404, violet eyes. The giant's collider is unchanged. In Play: slimes still fly out when it is hit, it leaves the small skull, and it comes back after 15 s with the new face. **Left open:** the giant's own broken pieces are still the old brown ones. The giant is not in today's game (the old gates are retired), so nobody sees them.
- [x] **6. Five break pieces.** 1572 → 652 together. Also worn by the bone hammer (10 pieces) and the Boong Gun (5); their own paint is kept, and so is the door artwork.

## 4B. Christmas pictures

![winter pictures in their frames](morning-2026-12-28/winter-pictures.jpg)

- **Spider card over the shelves** (`Lair_Specimen_Board`): at Christmas a spider grows snowy armour in four steps. **In the game.** Halloween keeps the pumpkin one. Menu: Christmas Setup > 46.
- **Portrait in the Storage** (`Picture_Hang_4`): the crowned snowman with the Fairy's jar, and the pumpkin king's crown as his shadow. **In the game since your yes** (28 December, morning). Halloween keeps the old one; checked by switching the theme and back. Menu: Christmas Setup > 47 takes it off and puts it on.
- The small jigsaw stays Tangled, the big one Sled Ride.
- Sources: `Tools/Art/Winter_Pictures/` (Blender files, scripts, README).
- Checked in Play with the portrait hung: whole, half done, solved, time run out, switched off and on, and hung again in a new run. Each showed the right picture, for the small and the big jigsaw.
- **Worth a thought before Steam:** the skull painted on the game's spiders, also on this card, looks a lot like the Punisher's. It is the old paint; nothing was changed. (New skull since later that day, on the spiders and both cards.)

## 6. Bigger challenges after a win

The first run is as before. What the bot met:

| Challenge | First run | Defence I | II | III | Played at Defence III |
|---|---:|---:|---:|---:|---|
| The Imposter: finds / heads | 1 / 4 | 2 / 4 | 2 / 5 | 3 / 5 | 3 finds, 10 s |
| Take Cover: shots | 3 | 4 | 5 | 6 | 6 of 6 stopped, 32 s |
| Under The Crates: boxes | 2 | 3* | 3 | 3 | 3 boxes, 21 s |
| Barrel Surprise, Pillow Fight: heads | 6 | 7 | 8 | 9 | 14 s each |
| Paint Panic: slimes / colours | 8 / 2 | 10 / 2 | 11 / 3 | 12 / 3 | read, not played |
| Build It Back: gaps | 2 | 3 | 3 | 4 | 4 gaps, 28 s |
| Toy Fortress: blocks to break | 4 | 4 | 5 | 5 | 5 blocks, 18 s |

*Three boxes on Defence I was already the rule before tonight; GPT's table said 2. Kept.

The counts on Defence I and II were read in Play, room by room. With the switch off the challenges are the old ones (checked with the Imposter and Barrel Surprise).

The wave after a challenge has 0 to 2 bugs more, never more than the plain room's.

**Found and fixed the same night:** after a win the Imposter's last find did not count, so that room paid nothing. Now it pays once: 23 Wraps on Defence I, 30 on Defence III (checked in both themes).

## 6b. The rooftop tree

After a win the four gates open one after another earlier than before. The stage still lasts 124 s, the giants and the last boss are as before, and a first run is unchanged.

| Level | Gates open at | Bugs that came | First bug | Tree damage before | Tree damage now |
|---|---|---:|---:|---:|---:|
| Defence I | 12, 62, 93, 124 s (was 31, 62, 93, 124) | 65 → 69 | 24 s → 9 s | 24% (1 run) | **17%, 20%, 17% (3 runs)** |
| Defence II | 12, 40, 75, 110 s | 60 → 78 | 24 s → 9 s | 12% (1 run) | 26% (1 run) |
| Defence III | 10, 32, 58, 84 s | 64 → 84 | 24 s → 7 s | 19% (1 run) | 46% (1 run) |

- **Changed later on 28 December,** after five fights a level: the last two gates open at 82 and 114 s on Defence II and at 72 and 102 s on Defence III. The tree loses about 33% and 38% there now ([numbers](../../docs/429-review-rest-progress.md)).
- **Defence I meets both goals of the plan:** the first bug after 8 to 12 s, and 15 to 30% damage to the tree.
- The guard here is a bot that takes out one bug every 1.6 s, near the tree. You hit harder, so expect less damage. One run says little: the same settings can differ by 10%.
- **Not done on purpose:** GPT wanted 3 to 5 of 10 ordinary bugs sent to the tree. Every one of them already goes for the tree, so that rule would have made it easier.
- Healing drops are unchanged. The rule said to cut them only if the tree stays untouched, and it doesn't.
- **Not measured:** whether you still gain health up there. The bot can't tell candy from real healing.

## Halloween

The project was switched to Halloween, tested, and switched back. Every file is byte for byte as before the switch, apart from the fix for his faces.

| What ran at Halloween | Result |
|---|---|
| Pumpkin War, Defence I and III | 5 of 5 in 12 s, paid once; 9 of 9 in 49 s with throws only |
| Midnight Reading, first run and after a win | 2 and 3 finds, three carved faces, paid once |
| The hats | the green hat's laughing pumpkin and the Chaos skull, each once |
| The Imposter, Under The Crates, Build It Back, Take Cover, Toy Fortress, Barrel Surprise, Pillow Fight | all won, right numbers |
| Masks and spider skull | see 4A, group 4 |
| Storage pictures | your original portrait, spider card and both old jigsaws, in every state |
| Boxing | Hard 22 s, Expert 84 s: as at Christmas |
| Rooftop, Defence I | 66 bugs, first one after 8.6 s, tree damage 17%: as at Christmas |

## Everything together

The bot played one whole main game at Christmas on a slot with one win (Defence I): four challenges, three hat tables, the rooftop tree, the last boss and the ending, back at the start after 23.6 minutes. **0 errors, 0 warnings, 0 shortcuts.** Two days ago the same run took 23.4 minutes. The bot can't lose and never dodges, so this says that nothing gets stuck, not that it feels right. The bonus rounds were skipped in this run. The bot's own report: [PlayThroughBot_2026-12-28_0507](../../Exports/Tests/PlayThroughBot_2026-12-28_0507.md).

Its rooms: Under The Crates, Pillow Fight, Barrel Surprise, Build It Back. Snowball War and Midnight Reading were not picked in this run; they were tested in their own rooms, up to the fight that follows.

## What is not tested

- **Anything in a headset:** comfort, reach, throwing feel, 90 frames a second, boxing length with real arms, whether two or three finds are fun.
- Playing in a real build. All of this ran in the Editor on this PC. The build is yours to make.
- Paint Panic from start to end after the change (its numbers were read in Play).
- Whether you still gain health on the rooftop.
- One run each on the rooftop for Defence II and III.
- The purple candles and the giant skull are in the project but not in today's game.

## Going back

| What | How |
|---|---|
| Hats, Midnight Reading, Snowball War, boxing, bigger challenges, rooftop gates | Tools > 429 Game > Adventure > Hunt And War > On or Off: each has its own switch |
| Skulls | Art > Castle Skulls > Back To The Old Skulls: all of them. To lose only one group: go back, then put the other groups in again, each has its own line there |
| Winter spider card | delete the rows named "Winter Specimen Card" in `Assets/Data/Themes/Christmas Theme.asset`, or ask me |
| Winter portrait | Christmas Setup > 47, on and off |
| Everything from before tonight | the local checkpoint "Overnight 12-28: the approved plan, before any change" on the branch `checkpoints/gates-2026-12-25`. Nothing was committed to main and nothing was pushed. |

## Files

- **New:** in `Assets/Scripts/Adventure/`: `HuntSettings.cs`, `SnowballWar.cs`, `HideAndSeek.cs`, `RooftopGates.cs`, `Editor/HuntMenu.cs`. Also `Assets/Scripts/Bonus/PumpkinBoxer.LivingRoom.cs`, `Assets/Scripts/Rooms/Editor/CastleSkullMenu.cs`, `Assets/Scripts/Themes/Editor/ThemeWinterPicturesMenu.cs`, and all numbers in `Assets/Resources/Hunt And War.asset`.
- **Changed:** `AdventureFlow.cs`, `AdventureSettings.cs`, `Encounter.cs`, the `Encounters…` files, `RoomPlan.cs`, `RoomSets.cs`, `DefenceNow.cs`, `ProtectSettings.cs`, `PumpkinBoxer.cs`, `SparringRound.cs`, `HeldThings.cs`, `RunAwayPumpkin.cs`, `SkullReveal.cs`, `BugHorde.cs`, `StaggeredSpawn.cs`, `ThemeWords.cs`, `Adventure Settings.asset`, `Christmas Theme.asset`, the skull prefabs in [BINDINGS.md](../../Tools/Art/Castle_Skulls/BINDINGS.md), `Lair_Specimen_Board.prefab`, `Picture_Hang_4.prefab` (one default line). The scene was not saved.
- **Notes updated:** [the story note](../../docs/429-Story.md), [skulls](../../docs/429-Castle-Skulls-progress.md), [the playtest checklist](../../docs/429-playtest-checklist.md) (section 9b), [the measured layouts](429-Room-Layouts-Measured.md).
- **Test logs and pictures** (outside the project): `C:/Users/ADMIN/Documents/429R_claude_backups/2026-12-28/overnight/`, folders `bench/logs` and `pictures`.

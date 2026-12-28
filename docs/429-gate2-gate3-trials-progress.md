# Gates 2 and 3: two trials, what is built and what was measured

2026-12-28. Plan: [Gate 2 pressure and Gate 3 smash](../plan/game/429-Gate2-Pressure-and-Gate3-Smash.md).
Tested in the Unity Editor only, with simulated players. **Nothing here has been in a headset yet.** Your own pace in the same mode hasn't been recorded either.

Both trials are **off**. Everything plays as before until you press a small button on a game's board, or switch them on for everybody.

## How to try them

In the Editor or in a test build (never in a build for the shop), a gate's board has one more small button:

| Gate | Game | Button | Says |
|---|---|---|---|
| 2 | Fight Club, rival THE BRAWLER (press RIVAL till he comes) | the last small one, then EXPERT | `EXPERT: AS BEFORE` / `EXPERT: TRIAL` |
| 3 | Ball Valley | under the two cards, then PEACEFUL | `PEACEFUL: AS BEFORE` / `PEACEFUL: CRASH LANE` |

Not in Play, under `Tools > 429 Game > Gate Games`:

- `Trials - Expert Brawler For Everybody` and `Trials - Crash Lane For Everybody`: on or off, a tick shows which.
- `Trials - Buttons In Test Builds`: the two small buttons, there or not.
- `Trials - Set Up The Bucket And The Crash Lane`: makes the prefabs again from `Smash_Kit.fbx`. Already run.

Each trial keeps its own bests. The old records are never touched, and one press goes back.

### Your own baseline first

1. Fight Club, the Brawler, `EXPERT: AS BEFORE`, EXPERT. Play the 3 minutes three times.
2. The same with `EXPERT: TRIAL`.
3. Ball Valley, `PEACEFUL: CRASH LANE`, PEACEFUL. As often as you like.

The game writes what happened to `%USERPROFILE%/AppData/LocalLow/MeLikePie/Four Twenty Knight - 429/Playtest/`: `Boxing_Bouts.csv` (one line a bout), `Boxing_Windows.csv` (every 10 seconds) and `Valley_Smash.csv` (one line a lane). Only in the Editor and in test builds.

## Gate 2: the Expert Brawler

What is different in the trial (`Assets/Resources/Gate Games.asset` > Expert Trial > Rules):

- **His daze** takes 1.5 times as much. It takes the place of the arena's 1.5, never on top of it.
- **Double hits:** once for each punch of his, while he winds up, throws, or stands open after a parry. Every other hit is a plain one. The Clown's laugh still counts double.
- **You can punch one of his wind-ups away, not two in a row.** The next one comes through, with a stronger glow. It can be dodged, blocked and parried.
- **His gloves close** for 1.1 s after two quick punches at the same spot on his head. His body is open then. A punch on the gloves can bring a jab, or a step in and a hook.
- **At the ropes** he steps round you.
- **Three minutes:** first straight at you, then other combinations and he guards where he was hit, then mixed up with feints.
- **Shorter breaks** between his attacks, and he keeps going more often after a blocked punch.
- **Fair:** every punch still shows at least 0.28 s before it comes, two of his hits never land closer than about half a second, and after three in a row he waits 0.8 s. He only knows what has already happened, never where your hand is now.

### Measured (bot, 180 s, not a headset)

Four kinds of bot: *paced* hits about as often as you do, *owner* is quicker, *frantic* never stops, *careful* defends most.

| Bot | | Knockdowns in 3 min | He starts attacks | He throws | His hits that land | Longest run of yours |
|---|---|---:|---:|---:|---:|---:|
| paced, 3 bouts each | before | 18 to 21 | 0.54 a second | 0.45 | 17 to 31 | 14 hits, 8.7 s |
| | **trial** | **12 to 13** | **0.74** | **0.60** | 32 to 42 | 13 hits, 6.5 s |
| owner, 5 and 3 bouts | before | 22 to 28 | | 0.42 | | |
| | **trial** | **17 to 18** | **0.75** | **0.53** | 24 to 35 | 15 hits, 5.1 s |
| frantic, 1 bout each | before | 34 | | 0.53 | | 90 hits, 26.8 s |
| | **trial** | **21** | **0.87** | **0.59** | 38 | 14 hits, 5.2 s |
| careful, 1 bout each | before | 20 | | | | |
| | **trial** | **12** | **0.81** | **0.67** | 30 | 6 hits, 4.4 s |

A second here is a second in which both can fight: without the greeting, the falls and the breaks. The *paced* rows are the fair comparison: the same bot before and after. The bot changed a little while I was building, so some "before" rows of the other three come from its first version.

- **He swings about a third more often, and nobody hits him freely for half a minute any more.**
- **Not yet as often as you, as far as I can tell.** Your two recorded Living Room bouts had 0.83 to 0.96 *landed* hits a second, falls included, so you punch more often than that. He starts 0.74. Whether that is enough is for your own three bouts to say, not for the bot. If not: `waits` and `parryTimes` down first.
- **Coins and records:** Expert's best tier needs 4 knockdowns. Every bot gets 12 or more, so nothing is out of reach. Rewards unchanged.

Each change alone, *paced*, one bout each (one bout varies by about 2 knockdowns):

| Only this | Knockdowns | He starts attacks |
|---|---:|---:|
| all of it set back to the old numbers | 20 | 0.52 |
| daze 1.5 | 13 | 0.53 |
| double hits once for each punch of his | 16 | 0.48 |
| one wind-up at most punched away | 18 | 0.61 |
| the gloves close | 18 | 0.50 |
| he keeps going, shorter openings | 20 | 0.63 |
| shorter waits, the three minutes | 20 | 0.54 |

So the daze and the double hits make him last longer; the wind-ups that come through and the shorter openings make him swing more.

### The arena

`specialists` 1.65 and `champion` 1.25 are written down in the same place, with `arena` off. The plan asks for the comparison in the headset first. The other rivals play as before (checked with the Rabbit).

## The metal bucket

Only in the trial. A dented steel bucket, tipped back, with a stripe in the colour of his gloves, two rivets, a small clover and its handle behind. The Champion's has a gold rim, and his crown sits on top of it (it shows when the arena's trial goes on).

- A clean head hit kicks the rim, with the metal sound the game already had. One dent at 40% of his daze, a second at 75%, and it pops off at the knockdown. He gets a new one when he is back up.
- Only a look: no armour, no second bar, no collider on him.
- At Christmas it takes the place of his Santa hat while he wears it: both together were a heap.
- Pictures from the front at standing and seated height, from the side, far away and with his head knocked back: eyes, mouth and a face you drew stay free, as snowman and as pumpkin.

**Found on the way, mended:** the Champion's belt hung round his *head* and hid his face, in the normal game too, since the All Gates work. Its height is now 0.02 (was 0.62) and its size 0.66 (was 0.70), in `Gate Games.asset` > the last rival.

## Gate 3: the crash lane

Peaceful with things to run into. The old Peaceful, its strokes and its best stay as they are; Battle, the campaign's valley and Snow Bowling are untouched.

- **The start:** six colourful balls in a loose heap, a thin line of stacked gifts behind them, a clear run-up. Two fences, a snowman, barrels and boxes lead on to the next crash. The six caves stay free. 29 things, laid out anew for every try.
- **Moving:** walking breaks what is soft, a dash ploughs through all of it. The dash with both fists is as before (12 m/s for 0.35 s, about 4.2 m). New here only: **press the left stick** and you dash where you look. Nothing moves you by itself, no shaking.
- **Balls** roll longer (damping 0.5, not 0.9) and are pushed harder when you walk into them (3, not 1.2).
- **The goal:** all six in, however they get there. A ball that rolls in before you have moved doesn't count and comes back. The crowd in the cave cheers.
- **Payoff:** the first smash of a dash brings the next one 1.2 s sooner. Six things in a row: a firework.
- **Broken things** stand again after 25 s, and only 11 m or more from you. At most 40 flying bits, from a pool, without colliders.
- **At the end:** things smashed and the longest chain, with their own bests. No penalty for strokes.

### Measured (bot, not a headset)

| | |
|---|---|
| 300 layouts | all different, nothing overlaps, no cave blocked |
| First crash after the start | 2.6 to 2.7 s |
| One rush straight ahead (8 layouts) | 6 to 14 things broken in one chain; gifts, a fence and the snowman every time |
| A ball in a cave from that rush, within 5 s | 4 of 8 |
| Running through for 45 s | 21 of 29 things broken, 10 stood again behind the player |
| Stopped short, falls into a hole | 0 to 1, 0 |
| Standing still for 20 s | nothing starts, nothing counts |
| A bot that runs without aiming, 60 to 75 s | 2 of 6 balls in. A whole rack will take a person a few minutes |
| Two racks one after the other in the real game scene | another layout, 8 coins (5, and 3 for the first ever), then 5. Paid once each |
| The way home | nothing left behind, the campaign's save the same |
| To draw | about 45 objects, 21,000 triangles. The headset's frame time isn't measured |

Battle, the campaign's valley and the old Peaceful start with the same numbers as before (push 1.2, damping 0.9, no things to break).

## Not in this copy of the project

The plan's last part (points, TOP 3, `FreePlayBests.WinterRanks`) speaks of code that isn't here. Probably it's on another PC and was never pushed. Nothing was changed for it, and the lane's bests use their own names, so the two won't clash.

The recordings on `D:` couldn't be opened from here: the drive isn't connected. The numbers of your own bouts are the ones in the plan.

## Also seen

- **Mended (2026-12-28):** the breakable present in Snow Bowling (`Break_Parcel.prefab`) drew all five colours in the same spot. Now it draws one, picked by chance each time, like the present boxes in the rooms (`ThemeRandomLook`). The menu that makes it (`GateGamesMenu.cs`, `OneColour`) can't bring the mistake back. Tested in the Editor: 100 presents, each with one colour, all five colours came up; one broken, nothing left of it.
- **Mended (2026-12-28):** gate 1's present (the stacks in the snow range and the box on a slime's head) had the same mistake. Now there is a prefab for each colour (`Range_Present.prefab` = red, plus `_White`, `_Blue`, `_Gold`, `_Green`), all five in `Winter Range Settings` > christmas > boxes; the piles take them in turn. The menu (`WinterRangeMenu.cs`, `Presents`) makes them this way. Tested in the Editor in the bow and hammer games: 8 boxes, 8 drawn (was 5 for each box). Breaking one was not tested again; that code is unchanged.
- **Mended (2026-12-28, user: "give it some cloud below"):** the presents and little trees beside the bowling lanes hung in the air (the lane is a raised bridge there). Now each sits in its own small cloud, the kit's `SlimeBowl_Kit_Cloud_Puff`, as the floating rocks do. Halloween's pumpkins and boxes too. The cloud is only a look (no collider) and stays when the thing on it is broken. `SnowBowling.Cloud`; `Gate Games.asset` > bowling > Decor Cloud (empty = no clouds), Decor Cloud Size 0.4, Decor Sink 0.09. Tested in the Editor in both themes: 1 lane 6 things and 6 clouds, 3 lanes 14 and 14, no cloud comes up through a lane or the plaza, nothing left behind afterwards.

## Files

- Boxing: `Assets/Scripts/Bonus/PumpkinBoxer.Pressure.cs`, `BoutBucket.cs`, `BoutLog.cs`, `SparringRound.Club.cs`
- Lane: `Assets/Scripts/BallValley/SmashLane.cs`, `SmashProp.cs`, `BallValleyGate.Club.cs`, `BallValleyPlayer.cs`
- Boards: `Assets/Scripts/Adventure/ClubGames.cs`, `WinterGames.cs`, `GateGameSettings.cs`, `Editor/SmashTrialsMenu.cs`
- Models: `Tools/SportsArt/build_smash.py` > `Assets/Models/Winter_Sports/Smash_Kit.fbx` > `Assets/Prefabs/WinterSports/Smash_*.prefab`

## Next, after your headset test

1. Your three bouts before and after. Does he swing about as often as you do?
2. If yes: the same for the other rivals, one by one, then the arena's two numbers.
3. The lane: how long till your first crash, and do you press AGAIN by yourself? If yes, two more lanes.

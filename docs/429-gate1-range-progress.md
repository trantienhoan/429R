# 429 | Gate 1 range: what depends on Gate 1, and progress

Plan: [429-Gate1-Winter-Range.md](429-Gate1-Winter-Range.md). Started 2026-12-24.

## What only "Defend the Pot" gives

Free Play gives nothing on purpose (Practice is on: every reward, stat, achievement and save is refused). So these come from the Challenge alone:

| Thing | Where it's given |
|---|---|
| The way to the rooftop, the tree and the boss | `CauldronDefence` -> `GateEnd` (home or tree) -> `GateExit.Begin` -> The_Seed -> GAMESTAGES' Path 1 ON |
| 5 seed pieces for the tree (345 health) | `GateEnd.PathPieces`, the four gear bools and The_Seed |
| +3 (easy bow) or +6 (hard bow) more | the Shooting Slimes extra after the pot, `SeedsIntoSoil.AddBonusPieces` |
| A Boss Seed at the end of that road | the boss's chest, the same as on the main road |
| The first-clear prize of the cooking game | `CookingRewards`, unlock `CookingGameFirstClear` |
| Achievements GATE_CAULDRON and ALL_GATES, stat GATES_WON | `Achievements.OnGateWon`, only outside Practice |
| Achievement SLIMES_HARD | Shooting Slimes with the hard bow, only outside Practice |

Nothing in the story, the main road, the other two gates or the Back Road waits for Gate 1. Only the two achievements would become impossible, and a slot would lose its shorter road to the tree, if the Challenge had no entry.

Decision on 25 December 2026 — remove the legacy challenge entry entirely. Audit the dependencies above.

## What the plan says that the live project doesn't

- **Seal prices.** All three seals cost 1 Boss Seed and nothing else (user, 2026-11-26). There is no choice of seed types, so "Choose ONE seed type." would be wrong today. The plaque reads the real prices and says it only when a seal has more than one.
- **Stone debris.** A paid seal doesn't break into stones now: it flies off like a rocket (`RocketAway`).
- **Free Play floor.** `FreeGame.Floor` puts a real-time lamp over every range. The new range doesn't use it.

## The Back Road

`BackRoadRunner` opens from walking into the south arm (or from Free Play). It never asks a seal, an unlock or a gate bool. The three seals stand west, east and north, so no tree is on its way.

## Built (2026-12-24 to 25), tested in the Editor, not in a headset

- **Board.** Gate 1's circle and the Fairy's Gate 1 ask only ARCHERY, INFINITY HAMMER or BACK. IDs `range.bow` and `range.hammer`, own best scores. No seed, no achievement, no story change; Clover Coins come from the shared wallet (All Gates).
- **Medals and coins** go by slimes, not points: 3, 7 and 11 slimes popped in a whole minute. A slime counts once a life. Practice, things, a present off a head and a fist count nothing; DONE before the bell gives no medal. For the wallet: `SlimeFieldGame.ValidTargets`, `FullRound`, `PlayedSeconds`, `Chances`.
- **Presents.** Every third hopping slime peeks out from under a present. The first hit knocks it off (+5), the second pops the slime.
- **Defend the Pot is out** (user, 2026-12-25). No switch brings it back: with the field off, gate 1 says "Closed for now." and so does its tree; with the gate picker or the whole Adventure off, its circle starts nothing (`GatePicker.Retired`). Its code, records and assets are kept. What is lost with it is the table above.
- **Field.** 27 breakable pieces at Christmas, 30 at Halloween. Slimes are the user's two models only.
- **Hammer.** A light copy (296 vertices) of Hammer_Tool with a line round it (`Shader/RangeOutline.shader`). Fists, guard, beam, drawing and Throw Assist are off for the hands while the game is on, and come back on every way out. Weapon wear can't touch it.
- **Trees.** The Seed Lock dresses its own stone as it wakes (`Paths/GateTree.cs`): same price, unlock, circle and save. 2,900 to 4,300 triangles each; a stone was 43,900. Halloween: a plain evergreen. Ornaments: bow and hammer; boxing gloves and the Champion's belt; a cue, a black 8 and two bowling pins.
- **Knight look.** The gate board, the plaques, the Fairy's board and the circle's 3-2-1 are emerald and gold with the clover (`CloverLook`). The Fairy's Gate 1 card shows the field, one picture for each theme (`Resources/FairyBoard/Gate_1_Christmas.png`, `Gate_1_Halloween.png`). The old stones' own price panel, seen only with the trees switched off, keeps its old look.

| Off switch | What comes back |
|---|---|
| Tools > 429 Game > Adventure > Slime Field > Off | Nothing: gate 1 is closed for now |
| Tools > 429 Game > Paths > Gate Trees > Off | The stone cubes |

Numbers to tune: `Assets/Resources/Winter Range Settings.asset`, `Assets/Resources/Gate Trees.asset`. Pictures: `docs/gates-ui/` (entrance, play and results of both games, the three trees and their plaques); the first round's are in `docs/gate1-range/`.

## Numbers (Editor on the PC, never the headset's)

| Check | Result |
|---|---|
| 30 alternating throws | 30 thrown, 30 given, 0 wrong |
| 15 left, 15 right | 15 and 15, 0 wrong |
| 8 throws with both hands at once | 16 of 16 |
| 7 dropped at the feet | all cleaned up, 0 left |
| Leaving with two in hand | 0 hammers left, 0 grabs left, hands as before |
| Direction | at most 9 degrees off the hand's swing (all of it aim help, 9 is its limit) |
| A full minute (bot, 25 Dec 01:43) | hammer 27 and 23 slimes of 31 and 27 chances (360 and 330 points); bow 50 and 43 of 54 and 46 (670 points in the first) |
| A present | first hit: off, +5, no slime counted; second hit: +1; none left lying about |
| DONE after a few seconds | 3 slimes, no whole minute, no medal, both games |
| Nobody in sight | at most 0.11 s of 60 s; an idle minute 0.00 s in both games; all scenery broken 0.00 s |
| Frame time, main thread | rooftop 4.1 to 4.4 ms; field standing 3.9 to 4.0 ms (97 batches, 39k triangles); all 27 pieces breaking at once 4.0 to 4.1 ms; all broken 3.84 ms |
| Slowest frame while all 27 break | was 25 to 27 ms at the first break of a visit (the puffs were made then); they are made while the view is dark now: 6.2 to 8.0 ms in 4 of 5 runs, one slow frame of 26 ms in the fifth, cause not found (the rooftop alone has such frames too, 20 to 38 ms) |
| Garbage | the same on the rooftop and in the field (34 to 47 KB a frame, the Editor's own), about 3 to 4 KB more while everything breaks |
| Lights in the field | 0 |
| Trees | five arrows: one board, nothing paid; no seed: can't pay; two presses: one seed, once; nothing left in the way; one circle; the same after a reload |

## Not tested

The headset: throw feel, hammer size, seated height, comfort, frame time. Halloween as a whole game (its field and tree were looked at with the theme swapped for a moment). A build.

## 26 December 2026, after the owner's headset run

- **Hammers could not be seen in a finished game.** A thrown hammer was drawn as a built-in cube with Unity's default material, which a build doesn't draw. It now has the hammer's own model, bounces, lies in the snow and is gone 7 s after the throw (`gone`). A hand that opens late still throws at least 10 degrees up (`throwUp`). Both are in `Assets/Resources/Winter Range Settings.asset`.
- **One bow.** It is held 14 cm below its middle, falls when let go and hangs in its place again after about a second. Never a second one.
- Tested in Play in the Editor: 32 throws, all gone at 7.0 s, none early; whole minutes with both weapons; bow with one hand and both. Not in a headset yet.

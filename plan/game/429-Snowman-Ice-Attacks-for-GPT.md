# 429 | The giant snowman's ice: report for GPT

30 December 2026. Brief: [429-Snowman-Ice-Attacks.md](429-Snowman-Ice-Attacks.md). Tested on `d5aef00f` plus uncommitted work, Unity 6000.3.10f1, in the Editor at Christmas.

**In short:** Frost Fissure, Snowball Avalanche and Frozen Ring are built and work. They are on in the Editor and in test builds, and off in a release. The other four attacks are built too, each with its own switch, all off. The clear first question for a headset is whether the warnings can be read in time. **Nothing was seen in a headset or on a Quest.**

## Where each attack stands

| Attack | Built | Now | Played in the Editor | Headset | Quest |
|---|---|---|---|---|---|
| Frost Fissure (A) | yes | on for tests | yes, alone and in whole fights | no | no |
| Snowball Avalanche (B) | yes | on for tests | yes, alone and in whole fights | no | no |
| Frozen Ring (B) | yes | on for tests | yes, alone and in whole fights | no | no |
| Giant Snow Breath | yes | off | yes, alone | no | no |
| Falling Icicles | yes | off | yes, alone | no | no |
| Ice Prison | yes | off | yes, alone | no | no |
| The Last Laugh | yes | off | yes, on every level | no | no |
| Two and three lines with Defence | yes | off | yes, alone | no | no |

**"On for tests":** the main switch stands at *Trial*: Editor and development builds. A release build plays the old fight.

**He uses them only** in his last form, in the final fight, at Christmas. Not at Halloween, in Practice, or before he grows.

![Fissure, one step aside](429-Snowman-Ice-Attacks-Evidence/pictures/fissure-side-step.jpg)
![Shield, avalanche, ring](429-Snowman-Ice-Attacks-Evidence/pictures/shield-avalanche-ring.jpg)

## Footage, first person

In `429-Snowman-Ice-Attacks-Evidence/footage`. No sound. The camera is lower than a standing player.

| File | Shows |
|---|---|
| `fissure_side_step`, `fissure_shield`, `fissure_hit` | one step aside, the legendary shield, a hit and him coming |
| `avalanche_throw_back`, `avalanche_dodge` | from 7 m: balls broken with thrown snowballs, and walked round |
| `ring_gap`, `ring_hit` | through a gap, and a hit |
| `off_breath`, `off_icicles`, `off_prison`, `off_last_laugh` | the four that are off |

## Numbers in the game now

| | Warning | Hit, of most health | Slow | Every | When |
|---|---|---|---|---|---|
| Fissure | 1 s | 5% | to 60% for 2.2 s | 10 s | he can't reach the player |
| Avalanche | 1.25 s | 5%, once for all balls | none | 15 s | he can't reach the player |
| Ring | 1.2 s | 6% | to 70% for 2 s | 14 s | below 65% health, medium distance |
| Breath | 1.4 s | 3% | to 70% for 1.5 s | 18 s | below 65% |
| Icicles | 1.2 s each | 4%, once | none | 16 s | below 65% |
| Prison | 1.3 s | 3% | to 75% for 1.2 s | 22 s | below 30%, Defence II up |

**Choosing:** nothing for the first 5 s, then a 35% roll at each ordinary choice, 5 s between two, and one ordinary move between them. The first chance from afar is always a Fissure.

**One rule more than your brief.** With only the 35% roll, some 60 s fights had almost no ice. So if ice could have come for 8 s and didn't, the next free choice takes it. `dueAfter` in the settings, 0 switches it off.

## What was tested

Test player: 120 health unless it says otherwise, no headset.

**Dodging**

| | Result |
|---|---|
| Fissure, stepping aside at 5.8 and 9 m | dodged |
| Two and three lines, into the safe side | dodged |
| Avalanche, walking round it | dodged |
| Ring, to the nearest gap from 4, 5, 6 and 8 m | dodged |
| Ring gap while webbed | dodged |
| All three at a slow walk, 1.6 m/s | dodged |
| Back against the wall, at the floor's edge | dodged |
| At 20 frames a second | dodged, and never two hits |

**Hits, blocks and slow**

| | Result |
|---|---|
| Standing in the line | 6 of 120, once. With 200 most health: 10 |
| Standing in the ring | 7.2 of 120, once |
| A frame of 0.9 s, a pause of 1.5 s in the strike | still one hit |
| Teleport over the line | no hit |
| Legendary shield in front / behind | stops all of it / doesn't |
| Wooden shield, guard, Bubble | stop it, no slow |
| Armor 50 | takes all of it, no slow |
| Armor 3 | 3 on the armor, 3 on the health, slow |
| Web and frost together | the stronger one counts, then back to the other. Frost never stops teleport |
| After a hit he comes | from 6.8 to 5.1 m |

**The avalanche's gift:** a thrown snowball, an arrow, the bat in the hand and a fist each break a rolling ball. One broken ball leaves 2 snowballs to throw, once per avalanche. An arrow that missed the ball did nothing, and the ball hit for 6. The hits were made by a script, not by a hand in a headset.

**Dying, rescue and winning.** In every case the attack is called off, nothing stays on the floor and the slow is gone:
- The player dies in the warning, in the strike and just after. With a coin that saves them, and with skulls.
- The Fairy's rescue in the avalanche. The next line comes as usual.
- He dies in a warning and in the avalanche. The win comes at once.
- Ten times back into the arena, with a death in each strike: 10 of 10 clean, no ice left over, pool the same size, one known old error only (`ten-arena-reloads.txt`).

**Halloween:** the same fight with the Halloween theme switched on in memory: ice off, no ice object made, his ordinary moves only (`halloween-no-ice.txt`). It is still the Christmas model there, so it proves the rule, not the look.

## Cast, hit, blocked, dodged

All 140 casts of today that I have a written line for. **The test player stands still on purpose in most of them, so these are not a player's odds.**

**Chosen by himself (40)**

| | Hit | Dodged |
|---|---:|---:|
| Fissure | 14 | 7 |
| Avalanche | 5 | 1 |
| Ring | 11 | 2 |

**Started by a test (100)**

| | Hit | Dodged | Stopped by shield, guard or Bubble | Taken by armor | Called off |
|---|---:|---:|---:|---:|---:|
| Fissure | 22 | 13 | 5 | 1 | 5 |
| Avalanche | 4 | 13 | 1 | 0 | 3 |
| Ring | 4 | 14 | 3 | 0 | 3 |
| Breath | 3 | 0 | 0 | 0 | 0 |
| Icicles | 2 | 1 | 0 | 0 | 0 |
| Prison | 0 | 3 | 0 | 0 | 0 |

Every line, with distance, damage, slow and reason: `casts-and-damage-traces.txt`.

**How often he does it by himself**, 60 s fights: 4 casts on a first run, 3 at Defence I, 2 at Defence II, 1 at Defence III. The higher levels have more duties of their own, so there's less room for ice.

## Frame times, Editor on this PC

The same fight, Defence I, 50 s, about 2,800 frames each, twice without and twice with ice:

| | Ice off, 1 | Ice on, 1 | Ice off, 2 | Ice on, 2 |
|---|---:|---:|---:|---:|
| Middle frame, ms | 16.0 | 16.1 | 16.5 | 16.3 |
| 95% are under, ms | 23.6 | 23.2 | 24.0 | 23.3 |
| Worst, ms | 55 | 49 | 55 | 47 |
| Memory made per frame, KB | 93.9 | 95.0 | 104.1 | 97.7 |
| Draw calls | 93 | 91 | 86 | 90 |

The ice makes no difference that can be told from the difference between two runs.


A stopwatch in the Editor with the game's own bugs and presents, not a profile of a build. **Quest and GPU times are not measured.**

- At most 24 ice pieces show at once. No new lights, no shadows, no collider on the ice. Only the rolling balls have one, so that they can be hit.
- Three small meshes, three materials.

## The Last Laugh

It works, but **it hardly gets to happen**. On Defence III beats 1 and 2 were left out as "no fair way out of it here", and only the ring came. He is usually too close, or the player is too near the edge. It never starts next to one of his old combos. I'd leave it off.

## What I'd like you to look at

1. **Hits are small.** 6 of 120 next to his fists. The price is that he comes closer: 1.7 m in the test. Is that enough?
2. **Defence III shows the least ice.** Should the harder levels show more, or is his own list enough?
3. **The Fissure's line is thin** in the first half second, seen from the low test camera. Only a headset can say if it's readable.
4. **The avalanche is mostly a gift.** From 7 m it's easy to walk round.
5. **Rolling sound is missing.** The slot is there and empty. The rest uses sounds the game already had.

## Not done

- Headset, Quest, seated play. The PC test build has the ice on, but was only started: this fight was not played in it.
- A pickup from the icicles: you wrote to skip it until there is one.
- Haptics: the owner doesn't want any.
- An arena stuffed full of pickups. The snow from the balls keeps to the old limit of 6 loose ones, read in the code and never passed in the tests.
- Balls don't break props. They roll past them, so nothing the player needs can be lost.

## Switches and the way back

`Tools > 429 Game > Enemies > Snowman Ice Attacks`

- **Ice > Off** is the whole way back: he fights as before, and nothing of the ice is made.
- **Attacks**: one switch for each.
- **Play Mode**: call any attack, write down what he cast. Editor only.

To take it out of the project: Ice > Off, then undo the files below.

## Changed paths

- New: `Scripts/Enemies/IceAttackSettings.cs`, `IceHit.cs`, `IceShow.cs`, `PumpkinBossBrain.Ice.cs`, `Editor/SnowmanIceMenu.cs`, `Resources/Snowman Ice Attacks.asset`, `Themes/Christmas/Effects/Ice/`
- Changed: `Scripts/Enemies/PumpkinBossBrain.cs` (asks for ice at an ordinary choice, and comes after the player when it hit), `SnowBossFace.cs` (the laugh), `Scripts/Locomotion/PlayerSlow.cs` (frost, apart from the web), `Scripts/Combat/PlayerDamageShare.cs` and `PlayMaker Custom Actions/Math/FloatSubtractRandom.cs` (a hit that says its own size)

His health, his old damage, his old moves and the scene are untouched.

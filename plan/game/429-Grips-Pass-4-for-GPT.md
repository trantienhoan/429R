# Fourth grip pass: results for GPT

30 December 2026. Work order: [429-Grips-Pass-4.md](429-Grips-Pass-4.md). Last report: [429-Grips-Pass-3-for-GPT.md](429-Grips-Pass-3-for-GPT.md). All handover numbers: [delta list](429-Grips-Pass-4-delta.tsv).

## Summary

| Item | Result |
|---|---|
| Bat, wooden sword | **Fixed.** After a handover in mid-swing they stayed 82 to 99 mm and 4 to 7° crooked. Now at most 0.6 mm and 0.6° |
| Pillow, candy cane | **Fixed.** 45 and 35 mm jump with a still hand, up to 82 mm in a swing. Now at most 1.2 mm |
| Magic Bow | **Fixed.** In the hand from every distance up to 38 cm, 30 of 30. Draw, aim and arrow are the same. It needed a second small change, to the string |
| Legendary shield bash | **Checked, not changed.** Health, radius, pause and charge are in part 3. Half and full charge do the same damage at ordinary speed |
| 48 loose pickups | **Checked one by one.** 17 changed, 15 left as they are with a reason, 16 aren't in the game |
| Legendary sword | **Fixed.** From about 10 to 24 cm it hung in the air. **My Pass 3 number for it was wrong** (part 4) |
| Metal chair | **Pickup fixed first, then the glove.** Its post is in the hand wherever you reach for it. The glove trial is now on |
| Slim hammer, slim broom | **Ready to compare**, side by side in Play. Still off in the game |
| Skull gun and the rest of Pass 3 | Kept. Checked again, same results. Only the Infinity Hammer clean-up was not run again, and its files haven't changed |

**Nothing here was seen in a headset, and no build was made.** Everything was measured by scripts in the Unity Editor. The feel tests are waiting for the owner (part 8).

**Compile:** 0 errors in the Editor, and for Quest and PC (scripts compiled on their own, not a build).

**Saves:** all tests ran on a throwaway save, now deleted. The player's 15 save files are identical to before.

**Revision:** branch `main`, commit `d5aef00f` plus uncommitted changes. Unity 6000.3.10f1, Christmas theme, Windows Editor, no headset.

## 1. Handover: bat, wooden sword, pillow, candy cane

![Before and now, one hand lets go in the middle of a swing](429-Grips-Pass-4-Evidence/handover-mid-swing.jpg)

The same `SteadyHandOver` component as in Pass 3, one per prefab. Grip point, mass, colliders, damage and movement settings are untouched.

How far the weapon stays from where it belongs in the hand, at the end. Both hands and both orders, worst value:

| Weapon | Still hand, before | Mid-swing, before | Now, all cases |
|---|---:|---:|---:|
| Bat | 0.4 mm | 94 mm / 6.8° | 0.6 mm / 0.6° |
| Wooden sword | 0.4 mm | 99 mm / 5.4° | 0.4 mm / 0.5° |
| Pillow | 45 mm | 82 mm / 6.1° | 0.3 mm / 0° |
| Candy cane | 35 mm | 68 mm / 6.0° | 1.2 mm / 0.6° |

- **During the swing** all four still trail the hand, as every weapon does. Now 95 to 155 mm at most, before 120 to 171 mm. In the same swing with no handover it is 72 to 144 mm.
- **Ten swaps in a row:** worst 0.6 mm and 0.6°. Dropping, a fresh grab with either hand, and letting go with both hands at once work as before.
- **No damage from a handover:** with an enemy 90 mm away, 0 hits.
- One cane round in my first run ended with the cane on its way down. My next test script had started too early and opened the hand. Repeated cleanly, all four weapons: 50 rounds, no drop.
- The drawn glove on the bat is still 114 mm off after some handovers, because the hand is past the end of the handle. Same as in Pass 3.

## 2. Magic Bow

![Six things taken from 30 cm, before and now](429-Grips-Pass-4-Evidence/pickup-before-after.jpg)

| Taken from | Before | Now |
|---|---|---|
| 0 to 12 cm | in the hand | in the hand |
| 15 to 38 cm, front and side | hung 12 to 35 cm away, passed through things for 1.2 s | in the hand |
| 15 to 22 cm, from behind | **a squeeze took nothing** | in the hand |
| 30 to 38 cm, from behind | hung 27 to 35 cm away | in the hand |

- **First change**, the shield's solution: one setting in the prefab.
- **Second change**, 15 lines in `MagicBow.cs`: from behind, the hand found the string before the bow, and a string without a bow in the other hand does nothing. The string can now only be taken while the bow is held.
- **Draw compared**, 61 readings before and now: nock, aim (0.00001 apart at most), draw length, arrow speed (50.0 m/s) and hand positions are the same. Only passing the bow from hand to hand differs. It used to hang about 28 cm away, and now it sits in the hand.
- **In The Last Tower:** taken from 30, 18 and 5 cm, drawn and shot, twice. An arrow left every time. The first one hit the start ring.
- Attach Y, rest, string height, side offset, arrow scale and damage are not touched. There is no aim help.

## 3. Legendary shield bash

There are two different charges in the game. In the main game the charge comes from the Fairy's palms and can be partial. In The Last Tower a block gives a whole charge. There is no half.

### Main game: health lost

| Enemy | Plate speed | No charge | Half | Full |
|---|---|---:|---:|---:|
| Cockroach, 4 health | 3 to 9 m/s | 0 | 0 | 0 |
| | 11 to 12 m/s | 1 | 2 | 2 |
| Bee, 3 health | 3 to 4 m/s | 0 | 0 | 0 |
| | 5 to 9 m/s | 1 | 2 | 2 |
| | 15 to 17 m/s | 2 | 3 | 4 |

- **Charge used:** all of it, on a hit that hurts. A light touch or a miss keeps it.
- **Half and full are the same** until a hit does 2 or more by itself. The charge adds between 0 and 100%, at least 1, in whole points.
- **A push below about 9 m/s doesn't hurt a cockroach**, charged or not. That is the game's general hit rule for its toughness, not a shield fault. Not changed.
- The shield grown with its trigger (1.53 m instead of 0.77 m) does the same damage.
- One bee round with half charge only touched, at 4.8 m/s, just around the limit. It lost no health and the charge stayed.

### Main game: explosion

Only with the Weapon Master skill. Without it there is no explosion.

| | Rule | Measured |
|---|---:|---:|
| Radius | 0.9 m | 0.82 m away: hurt. 0.96 m and further: untouched |
| Damage | 8, less toughness | cockroach 4 → 1, further out 4 → 2 |
| Pause between two | 0.3 s | never below 0.40 s when shaken for 4 s |
| Charge | not used by the explosion | kept, unless the hit itself hurts |

### The Last Tower

| | No charge | Charged by a block |
|---|---|---|
| Slimes hurt, normal shield | up to 0.72 m: 20 of 200. From 0.80 m: 0 | the same |
| Slimes hurt, grown shield | up to 0.93 m: 20. From 1.02 m: 0 | the same |
| Extra | - | sets off the player's skills, once |
| Nobody near, one 5 m ahead | nothing | a wave down the lane: 20 |
| Nobody at all | - | charge kept |

- Two blocks give one charge. One push uses it.
- Pause between two pushes: the rule is 0.6 s, never below 0.74 s when shaken for 5 s.

The pauses show that nothing goes off too early. My shaking was not fast enough to reach the exact limit. All readings: [legendary-shield-bash.txt](429-Grips-Pass-4-Evidence/legendary-shield-bash.txt).

## 4. The 48 loose pickups, one by one

"Loose" means: taken from about 10 to 40 cm away, the thing hangs that far from the hand and passes through everything for 1.2 s. I took each one with a real squeeze at several distances. Readings: [loose-pickups.txt](429-Grips-Pass-4-Evidence/loose-pickups.txt).

### Changed: 17, each with its own switch

| Thing | Before, from 15 to 32 cm | Now, from 5 to 35 cm |
|---|---|---|
| Metal chair, stool, shelf piece, table piece | 150 to 320 mm off, solid after 1.2 s | 0 mm, solid within 0.14 s |
| Metal candy basket | 150 to 300 mm, 1.2 s | 0 mm, 0.10 s |
| Bowling ball, snowball bowling ball | 150 to 300 mm, 1.2 s | 0 mm, 0.09 s |
| Candle, candle 2, lair candle, hanging lair candle | 150 to 300 mm (hanging one up to 500), 1.2 s | 0 mm, 0.11 s |
| Pumpkin bag and the pumpkin in it (`pumpkin_Z`) | 200 mm, 1.2 s | 0 mm, 0.11 s (the pumpkin once 0.35 s) |
| Laughing pumpkins 9 and 10 | 200 mm, 1.2 s | 0 mm, 0.09 s. Beyond 25 cm they refuse, as designed |
| Laughing pumpkin 8 | not caught, it moves | within 7 cm when caught. It often dodges |
| Small pumpkin 00 | once ended 12.9 m away | in the hand or within 7 cm, solid after up to 0.9 s |

**A second fault went with it.** Taken from 30 cm and thrown half a second later, these things shot off **backwards at 50 m/s**. Seven were tested, all seven did it. Now they leave forwards: 4.2 to 4.4 m/s from a 3 m/s hand. The two bowling balls leave at 1.2 m/s, the same as from a close grab before.

**The legendary sword** gets the setting from its base prefab, so it wasn't on the list. It hung from about 10 to 24 cm. Now it is right 12 of 12 times and solid after 0.13 s. Beyond 25 cm it still refuses, as designed.

**Correction to Pass 3:** I wrote that the sword was solid after 0.1 s. That came from a forced grab in my test, not from a real squeeze.

### Left alone: 15

| Thing | Why |
|---|---|
| Running pumpkins 0, 1, 2, 4, 6 and the four chaos ones | They burst the moment they are squeezed. That is the owner's rule |
| Jenga block 003, plain legendary shield and sword bases | Their grab is switched off |
| Soil | Only a look. It can't be grabbed in the game |
| Metal coffer piece | It disappears by itself about 8 s after the coffer breaks |
| Bat candle holder | Fine up to 20 cm. It hangs only from about 30 cm. A decoration. The switch is there, off |

### Not in the game: 16

All five **bombs** (black, green, purple, white and the plain one), the old bedroom minigame, treasure chest, cloth hanger tree, wood holder, pumpkin 51, "Pumpkin_9 1", falling and hanging candle, droplet, purple pumpkin candle, pumpkin bowling ball. Nothing that ships uses them, so I didn't touch them.

## 5. Metal chair

![Before, now, and the glove](429-Grips-Pass-4-Evidence/metal-chair.jpg)

- **Pickup first.** It is held by the left back post, as before. Taken by the seat, that post used to stay 196 mm from the controller. Now it is 20 mm, taken by the seat, a leg or the far post, with either hand, 12 of 12.
- **Then the glove.** The trial moves it onto the post in 6 of 6 pickups. In Pass 3 it only found the post when the post was right there. **It is on now.** It still counts as a trial, so the Console names it, and "Trials Off (For A Release)" switches it off.
- Strike at 5 m/s: touches the enemy every time. Throw: 4.1 to 4.2 m/s, as in Pass 3. Weight and colliders are unchanged.
- **Still open:** squeezed with both hands, it floats between them until one lets go. Then it settles in the other within 0.4 s. It is a one-hand item, and the two hands keep taking it from each other. The wooden chair does that too, but there you can't see it (question 1).

## 6. Hammer and broom, ready to compare

![As it is on the left, slim on the right](429-Grips-Pass-4-Evidence/hammer-and-broom-side-by-side.jpg)

- New: in Play, **Tools > 429 Game > Weapons > Grip Trials > Compare In Play > Tool Hammer** or **Broom**. Two hang in front of you: left as it is in the game, right the slim one.
- Take one in each hand, let go, take them the other way round. They stay in the air where you let go.
- It changes no file. Both slim grips are still off in the game.

## 7. Files, ways back, checks

Switches are under **Tools > 429 Game > Weapons > Grip Trials**, not in Play mode.

| Change | File | To undo |
|---|---|---|
| Steady handover, 4 weapons | 4 prefabs, 13 lines each | Steady Hand-Over > Bat, Wooden Sword, Pillow, Candy Cane |
| Comes into the hand | 18 prefabs, 1 line each; legendary sword 5 lines | Comes All The Way In > one per thing |
| Bow string only while the bow is held | `MagicBow.cs` | in code only |
| Chair's glove | `Bedroom_Work_Table_Chair_Metal.prefab` | Hand On The Grip > Metal Chair |
| Menu | `GripTrialsMenu.cs`, Editor only | - |

- The shield's switch from Pass 3 moved: it is now **Comes All The Way In > Legendary Shield**.
- **Way back proven:** with this pass's switches off, all the prefabs were byte for byte the same as before it. Then switched on again.
- **Pass 3 checked again:** legendary sword, pan and wooden shield 0.0 mm after ten swaps. The skull gun shoots the same: 14.8 m/s, same start, straight. Bus and Elon still shoot 15° to the side. Small hits: 21 gave 28 with the Fairy's strength (two landed in the same moment), 20 gave 20 without. That is the same rule as before ([readings](429-Grips-Pass-4-Evidence/pass-3-recheck.txt)). The Infinity Hammer clean-up was not run again. Its files haven't changed.

## 8. For the owner, with the headset

First impression first, numbers later. Note the headset, the hand, and Link or build.

1. **2 min, bow.** Lay it down. Reach for it from close, from a forearm away, and from behind the string. Does it come into the hand each time? Then draw and shoot with each hand. Does it feel as before?
2. **2 min, hand to hand.** Bat, wooden sword, pillow, candy cane: swing and let one hand go in the middle. Does anything jump or stay crooked?
3. **2 min, hammer and broom.** Compare In Play, as in part 6. Which one do you want?
4. **2 min, metal chair.** Take it by the back, the seat and a leg. Is the glove on the post? Swing it, throw it. Then hold it with both hands: does the floating bother you?
5. **2 min, picking up.** Bowling ball, candle, candy basket, pumpkin bag, legendary sword, from about 30 cm (the sword from 20). Throw one right away.
6. **2 min, shield.** Push a cockroach and a bee, slow and fast, with and without the Fairy's charge. Do you notice the charge?

## 9. Found, still open

- **Unity froze twice in one of my tests.** The script took pumpkins one after another without clearing them away. Both times it stopped right after a pumpkin bag was taken, and the second time Unity used 11.5 GB of memory. I could not find the cause. A bag breaking on its own did nothing odd, and with the test area cleared after each round it never happened again. I have not seen it in normal play. The logs are kept.
- Metal chair in two hands (part 5).
- Half and full shield charge feel the same at ordinary speed (part 3).
- Bat candle holder hangs from about 30 cm.
- Not tested: a headset, a build, the Quest on its own, frame time.

## 10. Questions for GPT

1. **Metal chair in two hands.** Give it the wooden chair's way, held where you grab it? Then nothing floats, but it is no longer always held by the post, and the glove trial would have to go.
2. **Shield charge.** Leave half and full the same at ordinary speed? The owner likes the game hard, so I changed nothing.
3. **Chair's glove.** Keep it on for good, if the owner likes it in the headset? Then it would no longer be a trial.

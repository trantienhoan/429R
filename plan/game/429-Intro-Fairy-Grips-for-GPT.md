# Opening snowman, Fairy's help and weapon grips: results for GPT

30 December 2026. Work order: [429-Claude-Intro-Fairy-Grips-2026-12-30.md](429-Claude-Intro-Fairy-Grips-2026-12-30.md). This page contains two of the game's surprises (the Fairy at the last boss, the opening). Keep it out of public material.

## Summary

| Part | Result |
|---|---|
| Snowman in the opening | He hung in the air: the sides of his ball were 31 to 34 cm above the ground, both sides the same. His lower ball is 7% bigger now, only in the opening. Standing, he touches the ground or sits up to a few cm in it. The boss you fight is unchanged |
| Fairy's last chance | 85% chance, 85% health, then 7.0 s of 1.35 times the damage, from the moment the player can move again. All tests passed. One catch: hits of 1 point gain nothing |
| Weapon grips | One cause for nearly all of them: a held weapon comes to the controller's own point, and the fist that is seen is 8 cm behind it. Fixed for four weapons whose handle fits the fist: bat, frying pan, wooden sword, wooden shield. The rest is measured, shown and left for you |

**Nothing here was seen in a headset.** Everything below was measured by scripts in the Unity Editor or read in the source. Whether it feels right is open.

## 1. What was tested, and how

- Branch `main`, commit `d5aef00f` plus the uncommitted changes listed in part 5. Unity 6000.3.10f1, Christmas theme, Windows Editor, no headset.
- **Read in the source and the assets:** who sets a grip while playing, scene overrides, which weapons the game can reach, the Halloween side of the opening.
- **Run by scripts in the Editor:** the whole opening (frame by frame), the real last boss fight, every weapon in both hands. On a throwaway save. The player's own saves were compared before and after: identical.
- **By a person:** nothing.
- **Failed on the way, then solved:** the first snowman measurement was 8 times too small and thrown away. In the first grip trial the bat turned 18 degrees when the second hand took it; the final version turns 0.
- **Failing at the end:** nothing. The game's scripts compile without errors in the Editor, and for Quest and PC (compiled on their own, 0 errors). No build was made.
- **Not run:** the opening at Halloween, and any frame time measurement.

## 2. Opening snowman

![Before and after, same cameras](429-Intro-Fairy-Grips-Evidence/intro-snowman.jpg)

- **Object:** `Opening_Battle(Clone)/Boss/pumpkin_boss`, lower ball on the bone `Root/Hips`, size 8, 48 m from the player, ground at y 0.200.
- **He has no legs.** By the owner's rule no snowman has feet, so "left" and "right" are the lowest left and right corners of his one bottom ball.
- **Cause:** the model, not the animation. The ball's middle tip was near the ground, the wide part around it was not, and at 48 m that reads as floating.
- **Change:** the ball's 342 points (of 5,140) are 7% bigger round the ball's own middle. That is `1 + 338 / 4822`, so no downward offset was needed. It is a second model, used only by the opening. No scaling per frame. Rig and collider untouched. The numbers that keep his arms outside his belly grew with the ball.

Gap in mm between the lowest left/right corner and the ground. Left and right are equal in every state, so one number stands for both. Below 0 is in the snow. Median, then the highest frame.

| State | Frames before / after | Before | After | |
|---|---|---|---|---|
| Punch right | 568 / 528 | 313, highest 338 | -22, highest 0 | standing |
| Punch left | 592 / 456 | 314, highest 338 | -26, highest 0 | standing |
| Clap | 86 / 92 | 326, highest 338 | -26, highest 0 | standing |
| Notice | 145 / 132 | 275, highest 2514 | -40, highest 2178 | hops, part of the animation |
| Throw | 117 / 113 | -1100 | -1382 | leans and sinks, part of the animation |
| Dizzy | 152 / 141 | -668 | -1011 | sinks, part of the animation |
| Cyclone | 224 / 197 | -9102 | -9440 | in the ground, part of the animation |
| Jump and landing | 90 / 83 | highest 19844 | highest 19506 | in the air, part of the animation |

- The highest standing frame touches at 0 mm, so the 5 mm goal is met there. In the median pose the corners are 2 to 3 cm and the middle tip 30 cm in the snow. The animation breathes by that much; a ball that never sinks would float again at the top of the breath.
- Idle was seen for only 4 frames (after: -37 mm). The opening has no separate turn or exit state.
- **Battle boss:** `pumpkin_boss_Z.prefab` and its model have the same checksum as before.
- **Halloween:** checked in the assets, not in Play. That theme still points to the pumpkin's own model, and the snowman's body script is off there.

## 3. Fairy's last chance

Giant's toughness 1.5 in these tests. "Before / during / after" is damage done to the giant.

| What | Wanted | Measured |
|---|---|---|
| Chance | 85% | 84.90% in 100,000 rolls. A roll of 0.849986 comes, 0.850068 doesn't. One roll per fight |
| Health | 85% | 510 of 600. Rounding: 85 of 100, 284 of 333 |
| Start | when the player can move | +0.000 s after control comes back |
| End | 7 s | still on at 6.99 s, off at 7.01 s |
| Pause | uses none of it | 4 s in the menu used 0 s |
| Safe time | unchanged | 2.00 s after control |
| Clover (coin) instead | no gain in strength | up with 300 of 600, blast 67, no boost |
| Second death in the same fight | game over | not asked again, boost gone |
| Cleanup | nothing left | gone at: death, giant beaten, new run, another slot, scene loading. Never written to the save |

| Source | Before | During | After |
|---|---|---|---|
| Bare fist | 1 | **1** | 1 |
| Air blade | 1 | **1** | 1 |
| Thrown hammer | 9 | 12 | 9 |
| Light arrow | 6 | 8 | 6 |
| Skull gun | 2 | 3 | 2 |
| Blast of 10 | 7 | 9 | 7 |
| Blast of 100 | 67 | 90 | 67 |
| Blast that isn't the player's | 7 | 7 | 7 |
| With upgrades: throw / arrow / gun | 11 / 21 / 10 | 15 / 28 / 14 | 11 / 21 / 10 |
| Uppercut's extra blow (called directly) | 8 | 11 | 8 |
| The giant's blows on the player | | 7 to 14 | 7 to 14 |

The bat was swung too (4, 5, 6), but the swings weren't equally hard, so it proves nothing by itself.

- **Where damage comes in:** `EnemyHitDamage` (collision, knock-out, judged hits, blasts) and the part of `Blast` for things with plain health. The factor goes in once, before rounding.
- **Not covered, on purpose:** things that count hits by their own rules (fat pumpkin, ghosts, laughing heads, whack, the tree). None of them is in the boss's arena.
- **The catch:** damage is whole numbers. 1 stays 1, 2 becomes 3, 3 becomes 4, 4 becomes 5, 6 becomes 8. A player with bare fists gets no help from the boost.

## 4. Weapon grips

Full list: [429-grips.tsv](429-grips.tsv), 345 rows. 1,162 prefabs were read, all load. Four have missing scripts, all from packages, none used by the game (two in Pocket Portal VR, two sample doors).

| | Rows |
|---|---|
| Everything that can be grabbed | 345 |
| Reachable in the game | 252 |
| of these: free grip, meant to be (thrown and picked up anywhere) | 212 |
| fixed now | 4 |
| already good (legendary sword and shield) | 2 |
| measured, left for review | 16 (9 weapons, 6 Dreamland toys, the Infinity Hammer) |
| props with a fixed grip, **not** posed one by one | 18 |

- **Cause:** the grip (the Attach child) comes to the controller's own point. The fist is 77 mm behind and 20 mm above it. The legendary sword and shield got their own script for this on 27 December (`HandOnHandle`); the others never did.
- **Fix:** the Attach child of four weapons, moved by exactly that amount. Nothing turns, so they point where they pointed. With it, "Snap To Collider" is off for these four, or the second hand would turn them.
- **Rule for what was changed:** a fixed grip, and a handle the fist can close round (up to about 5 cm thick). Nothing was guessed.
- No scene overrides a weapon's grip. No PlayMaker action moves one.

### Changed

![Right hand](429-Intro-Fairy-Grips-Evidence/grips-changed-right.jpg)
![Left hand](429-Intro-Fairy-Grips-Evidence/grips-changed-left.jpg)

Pink: the line through the closed fist. Yellow: the handle. Blue dot: the controller's point. The pictures were brightened, all by the same amount.

| Weapon | Attach before | Attach after | Handle to fist, right / left, before | After | Angle to the fist, right / left |
|---|---|---|---|---|---|
| Bat | 0, 0.12, 0 | 0.0017, 0.1207, 0.0795 | 79 / 79 mm | 14 / 15 mm | 66 / 55° |
| Frying pan | 0, 0.12, 0 | 0.0785, 0.1072, 0.0034 | 80 / 80 mm | 16 / 13 mm | 44 / 74° |
| Wooden sword | 0, 0.0867, 0.0011 | 0, 0.0930, 0.0804 | 79 / 79 mm | 15 / 15 mm | 59 / 60° |
| Wooden shield | 0.0778, 0, 0 | 0.0008, -0.02, 0 | 130 / 130 mm | 53 / 53 mm | 31 / 31° |

- **Still over your 10 mm and 5 degrees, and why:** the fist is modelled half palm-down and does not turn with the weapon. One grip in the middle serves both hands, which leaves 15 mm to the side. The angle did not change. Moving the Attach child alone cannot do better.
- **Wooden shield:** the knuckles are just behind the strap now. The strap lies on the wood, so there is no room for fingers.
- **Every step in both hands:** neutral, a cut of 0.3 s, trigger, drop, taken by the other hand. Back to the same pose each time (0.0 mm, 0.0 degrees).
- **In that very fast cut** the weapon trails the hand, as every held weapon does. How far, and how much it turns out of line, before and after:

| | Bat | Frying pan | Wooden sword | Wooden shield |
|---|---|---|---|---|
| Farthest behind | 30 / 30 cm | 22 / 22 cm | 20 / 21 cm | 13 / 16 cm |
| Most out of line | **8 / 38°** | 31 / 22° | 29 / 36° | **9 / 32°** |

  The bat and the shield turn clearly more than before for a moment: the hand no longer pulls close to their centre of mass. They are back in place when the hand stops. This was one cut per weapon and hand, faster than most real ones.
- **Second hand:** turns the weapon by 0 degrees when it takes hold. The shield used to turn 25.
- **Reach:** the tip is 8 cm nearer to the player. In a test swing at a box all four still hit, 0.02 to 0.03 s later.

### The three most questionable poses (not changed)

![Skull gun, bow, candy cane](429-Intro-Fairy-Grips-Evidence/grips-most-questionable.jpg)

1. **Skull gun.** The fist is 5 to 6 cm behind the column and level with its top, half hidden by the jaw. It shoots straight. The owner set this grip by hand (March and September).
2. **Bow.** The fist is 79 mm behind the grip, between the string and the riser. The earlier "0 mm" in the bow handoff was the controller's point, not the fist that is seen. Not touched: rest, offset and arrow length must stay.
3. **Candy cane.** The shaft is 10 cm thick. The fist rests on its surface. Moved in, the hand would vanish inside the cane.

### The other weapons (not changed)

![The others, right hand](429-Intro-Fairy-Grips-Evidence/grips-others-unchanged.jpg)

| Weapon | Handle to fist, right / left | Note |
|---|---|---|
| Legendary sword | 0 / 0 mm, 0° | Good. Near grab only, as wanted |
| Legendary shield | On its bar, 0° | Good. (The list says 18 mm because bar and plate were measured together) |
| Whack mallet | 65 / 65 mm | Same fault as the bat, thin handle. Left alone because the table is laid out for today's reach |
| Tool hammer | 64 / 64 mm | Handle 8 cm thick. The Infinity Hammer copies its look from this grip |
| Infinity Hammer | not posed | Made in code, with the same grip as the tool hammer |
| Broom | 69 / 70 mm | Stick 8 cm thick, fist on its surface |
| Pillow | 29 / 40 mm | No handle, held by one end |
| Bus | 75 / 74 mm to the grip point | No handle. **Shoots 15 degrees to the right of the hand**, in both hands. Set by hand by the owner (July) |
| Elon car | 75 / 67 mm to the grip point | No handle, fist touches the back. **Same 15 degrees**, set by hand (April) |
| Boong hammer, bone hammer, flip-flops | free | Held where the hand takes them. The old menu "Set Up Weapon Grips" would make the Boong hammer fixed again: don't run it without deciding that |

Letting go with the first hand while the second holds on: pan, wooden shield and legendary sword swing round into the second hand (25 to 30 degrees). The pan and the legendary sword did that before too, and so did the shield. Bat, wooden sword and broom stay where they are.

### A trial, not in the game

![Now in the game, and with the hand turning too](429-Intro-Fairy-Grips-Evidence/grips-trial-hand-turns.jpg)

With `HandOnHandle`, the legendary sword's script, bat, pan and wooden sword come to 0 to 1 mm and 0 to 1 degree in both hands. It turns the hand that is seen, which goes beyond "move the Attach child", so it was only tried.

## 5. Files, way back, risks

| Part | Files | Way back |
|---|---|---|
| Snowman | New: `ThemeOpeningSnowmanMenu.cs`, `New_Snowman_Boss_Opening.asset`. Changed: `Opening_Battle.prefab`, one row in `Christmas Theme.asset`, three lines in `ThemeNewSnowmanBossMenu.cs` | Tools > 429 Game > Theme > Christmas Setup > 33b ... Off. Checked: gives back the old files exactly |
| Fairy | New: `FairyBoost.cs`. Changed: `FairyLastChanceSettings.cs`, `FairyLastChance.cs`, `Checkpoints.cs`, `ReviveActions.cs`, `PlayerRevive.cs`, `EnemyHitDamage.cs`, `Blast.cs`, `PumpkinBossBrain.cs`, `Fairy Last Chance.asset` | In the asset: Boost Times 1 and Boost Seconds 0. Old numbers: 0.75 and 0.5 |
| Grips | New: `GripInTheFistMenu.cs`. Changed: the four weapon prefabs, one line each in `PanAndBatSetupMenu.cs` and `WoodenGearSetupMenu.cs` | Tools > 429 Game > Weapons > Put Grips In The Fist (Off). Checked: gives back the old grips |

- Saving the four prefabs also wrote four `EnemyHitDamage` settings into them that were missing. They have the values the code uses anyway.
- `EditorStartupPrefs.asset` shows as changed too. PlayMaker wrote this PC's folder into it. It means nothing.
- Also uncommitted, from an earlier request the same day: the lantern that falls when its post breaks.
- **Risks:** 8 cm less reach with four weapons. In very fast swings the bat and the wooden shield lag more in their angle (part 4). The opening's snowman is a copy, so a later change to the boss model needs menu 33 again (it runs 33b by itself).

## 6. For the headset (owner)

1. Watch the opening. Does he stand on the ground when he claps?
2. Bat, pan and wooden sword, each hand: is the handle in your fist? Is the reach still right? Swing the bat hard: does it feel loose?
3. Wooden shield: is the hand where you expect it? Then take it with the second hand too.
4. Skull gun, bow and candy cane: which one bothers you?
5. Lose to the last boss in a slot that has beaten him once. When she brings you back: do you feel that you hit harder?

## 7. To decide

1. **Boost and small hits.** Bare fists gain nothing. Keep it, or carry the fraction so that about every third punch does 2?
2. **Hand turns with the weapon.** Use `HandOnHandle` for bat, pan and wooden sword as well?
3. **Whack mallet and tool hammer.** Same 8 cm. Moving them changes the reach on the whack table.
4. **Bow.** A fix of its own: fist on the grip without moving rest, offset or arrow?
5. **Bus and Elon car.** Keep the 15 degrees, or shoot where the hand points?
6. **Thick handles and the wooden shield.** Leave the hand on the surface, or change the models (thinner grip, a real bar on the shield)?

Stopped here, as the plan says.

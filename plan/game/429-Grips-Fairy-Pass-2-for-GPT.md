# Second grip and Fairy pass: results for GPT

30 December 2026. Work order: [429-Grips-Fairy-Pass-2.md](429-Grips-Fairy-Pass-2.md). First report: [429-Intro-Fairy-Grips-for-GPT.md](429-Intro-Fairy-Grips-for-GPT.md). All numbers per hand: [delta list](429-Grips-Fairy-Pass-2-delta.tsv). This page contains surprises of the game (the Fairy at the last boss, the opening). Keep it out of public material.

## Summary

| Item | Result |
|---|---|
| Bow | **Changed.** The bow hand is drawn on the grip under the gem, 79 mm → 0. Bow, string, arrow and aim are identical |
| Bat, pan, wooden sword, wooden shield | **Changed to C.** The weapon is held as it was before the first pass, and the drawn hand sits on the handle. The reach the first pass took (up to 75 mm) is back |
| Whack mallet | **Changed.** Hand on the handle, 65 mm → 0. Same 13 of 13 heads with each hand |
| Infinity Hammer | **Changed.** Hand on the handle, 65 mm → 0, in the range and in the tower. Same throw |
| Skull gun | **Changed.** Hand lower on the column, clear of the jaw. Same shot. The column is thicker than the fist |
| Tool hammer, broom | **Not changed.** A slim grip for each is ready as a trial, off |
| Bus, Elon car | **Not changed.** A straight shot for each is ready as a trial, off. The owner picks |
| Legendary pair, candy cane, pillow, 212 free grips | Not touched |
| Small hits with the Fairy's strength | **Changed.** 3 hits do 4, 10 do 13, 20 do 27. Bigger hits as before |
| Opening | Long idle and Halloween checked, both good. Nothing changed |

**Nothing here was seen in a headset, and no build was made.** Everything was measured by scripts in the Unity Editor.

## 1. What was tested

Branch `main`, commit `d5aef00f` plus uncommitted changes. Unity 6000.3.10f1, Christmas theme, Windows Editor. All Play tests ran on a throwaway save; the player's saves were compared before and after and are identical.

| Test | How many |
|---|---|
| Resting pose, final files | 12 weapons, both hands: 24 |
| Resting pose, comparison of 0, A, B, C | 4 weapons, 4 ways, both hands: 32, and the legendary pair |
| Cuts | 5 fast and 5 normal per hand, 13 weapon versions: 260 |
| Reach at fixed controller poses | 3 per hand, 13 versions: 78 |
| Bow poses | off, on, off again: 60 readings |
| Bow at near targets | 0.25, 0.5, 1, 3 m, both hands, before and after: 16 shots |
| Bow in the two gates, final files | 4 full draws per hand and gate: 16 shots |
| Held weapon switched off, taken again, destroyed | 7 weapons, both hands: 42, the glove was back at 0.0 mm and 0.0° every time |
| Whack | 13 heads, both hands, before and after: 52 hits |
| Bus and Elon | both hands, both versions: 8 shots, read at 3 and 6 m |
| Small hits | 53 hits in counted rows, 38 more over a real seven seconds, 26 rule checks |
| Rescue in the real boss fight | 2 whole ones with a pause and a second death, 1 clover, 1 double knock-out |

**Compile:** 0 errors in the Editor, and for Quest and PC (compiled on their own, without a build).

**Went wrong on the way:**
- The drawn hand first flew more than 1 m out to a weapon pulled in from far away, for 0.1 s. Fixed: it is measured from the controller now, and stays home until the weapon is near.
- The first check of the double knock-out after its fix proved nothing, because the player was still protected and did not fall. Repeated properly.
- The first pass reported peaks of 38° and 32° for bat and shield. That was one single cut each. Five cuts per hand don't show it (part 3).

## 2. Bow

![Bow before and after, both hands](429-Grips-Fairy-Pass-2-Evidence/bow.jpg)

Only the drawn hand moves. The bow, its attach point, the string, the 46 mm side offset and the arrow are untouched, and no second 79 mm was added.

| | Before | Now |
|---|---|---|
| Fist to grip, right / left | 79 / 79 mm | 0 / 0 mm |
| Fist to grip, angle | 59° | 0° |
| Shaft to the middle of the hand | 78 to 80 mm | 87 to 88 mm |

- **Drift of bow, nock, aim, arrow start and arrow direction:** 0.00 mm and 0.00° at idle, half draw, full draw, tilt, after release and after a drop. After swapping hands up to 1.35 mm, the same with the change off. Arrow speed 50.0 m/s.
- **Near targets:** the hit points are identical at all four distances.
- **Archery and The Last Tower:** all 16 arrows left exactly on the drawn shaft (0.00°). While the bow swings, the hand is at most 4.8 mm and 3.6° off the grip.
- After a drop and after leaving the gate both hands are back at 0.0 mm.
- **Separate, not changed:** a straight pull still points 3.5° to the side at full draw, the same for both hands. It is in the [bow handoff](429-Bow-Grip-Handoff.md) since 29 December.

## 3. Bat, pan, wooden sword, wooden shield

![Right hand](429-Grips-Fairy-Pass-2-Evidence/melee-right.jpg)

![Left hand](429-Grips-Fairy-Pass-2-Evidence/melee-left.jpg)

0 = original, A = first pass (weapon moved into the fist), B = A plus the drawn hand, C = original hold plus the drawn hand. Sword and shield are the owner's new models, in the game since today; all versions below were measured with them.

**At rest**

| | Fist to handle, 0 / A / C | Angle, 0 and A | Angle, C |
|---|---|---|---|
| Bat | 79 / 15 / 0 mm | 65° right, 55° left | 0° |
| Pan | 80 / 16 right, 13 left / 1 mm | 44° right, 74° left | 0° |
| Wooden sword | 79 / 15 / 0 mm | 60° | 0° |
| Wooden shield | 78 / 8 / 0 mm | 31° | 0° |

**Reach of the tip in front of the controller, in mm, held at 0 / 40 / 80°.** Left and right are equal.

| | 0 | A | C |
|---|---|---|---|
| Bat | 574 / 662 / 755 | 510 / 616 / 762 | 575 / 662 / 755 |
| Pan | 297 / 403 / 526 | 236 / 357 / 533 | 293 / 403 / 526 |
| Wooden sword | 231 / 521 / 628 | 156 / 475 / 634 | 231 / 521 / 628 |
| Wooden shield | 105 / 223 / 236 | 91 / 177 / 243 | 105 / 223 / 236 |

**Lag in a fast cut, median and highest of five.** Left and right are equal.

| | Turn behind, 0 | A | C | Tip behind, 0 | A | C |
|---|---|---|---|---|---|---|
| Bat | 12, 13° | 12, 14° | 13, 13° | 294, 333 mm | 304, 321 | 310, 329 |
| Pan | 13, 20° | 13, 13° | 12, 13° | 234, 284 mm | 266, 272 | 249, 254 |
| Wooden sword | 13, 14° | 12, 15° | 13, 14° | 288, 296 mm | 273, 336 | 294, 325 |
| Wooden shield | 12, 13° | 12, 13° | 12, 13° | 180, 204 mm | 190, 197 | 193, 196 |
| Legendary sword, control | 12, 14° | | | 193, 281 mm | | |

- Normal cuts: 6 to 7° median in every version. After a cut the weapon is back in 0.05 to 0.10 s, the legendary sword in 0.02 to 0.03 s.
- **C it is:** it gives the reach back, and its lag is that of the original. B would keep A's shorter reach. The physics are the original's, no global setting was changed.
- **How the hand looks:** the fingers close round every handle in both hands. They sink up to 21 to 23 mm into bat, pan and sword, about as in the legendary sword (20 mm). To get there the drawn hand turns 31 to 74° against the controller; the legendary sword does 60°. The game has no arm, only the glove, so no wrist can stretch.
- **Shield:** the flush strap is gone. The new shield has a raised bar on two brackets. Fist on the bar, about 1 cm of air, knuckles clear of the board.

**Second hand**

| | Second hand takes hold | Then moves 80 mm aside | First hand lets go |
|---|---|---|---|
| Bat | 0.0°, 0 mm | turns 31° | 0°, 0 mm |
| Pan | 0.0°, 0 mm | turns 26° | 26°, 174 mm |
| Wooden sword | 0.0°, 0 mm | turns 30° | 0°, 0 mm |
| Wooden shield | 0.0°, 0 mm | 0° | 0°, 220 mm |
| Legendary sword, control | 0.0°, 0 mm | turns 30° | 30°, 282 mm |

The 25 to 30° are normal two-handed steering, not a kick at pick-up. The jump when the first hand lets go is old and comes from the shared code. The legendary sword does it most, so nothing was changed there.

## 4. The other gaps

![Mallet and skull gun](429-Grips-Fairy-Pass-2-Evidence/mallet-and-gun.jpg)

In the "before" pictures the pink line is the hole of the fist, the yellow line the handle, the blue dot the controller's point.

- **Whack mallet:** the mallet's place in the hand is identical. 13 of 13 heads with each hand, one hit per head. Mean strength 0.639 → 0.633 right, 0.592 → 0.587 left, which is frame noise. The furthest hole asks for a hand 0.72 m out. The buzz is sent once, in the same place as the counted hit (read in the code). Seated reach needs the headset.
- **Skull gun:** clear of the jaw, shots 0.0° sideways and 0 to 0.5° up, as before. **Limit:** the column is thicker than the fist, so the fingers are up to 44 mm inside it and don't show on the far side. A slimmer column is a job for the model.

![Infinity Hammer](429-Grips-Fairy-Pass-2-Evidence/infinity-hammer.jpg)

- **Infinity Hammer:** ready, held, thrown, the next one and put away, in the range and in the tower. Held 0.0 mm and 0.00° from the controller. Throw speed and path identical with the change off, on and off again. Its own thick handle looks right with the hand on it, so its slim handle stays off.

![Slim grip trial](429-Grips-Fairy-Pass-2-Evidence/slim-grip-trial.jpg)

- **Tool hammer and broom:** kept at 65 and 69 mm. The trial gives a narrow waist where the hand is, thick ends, 0 mm and 0°. It is a copy of the model; mass, colliders, attach and hits stay. It changes the silhouette, so it waits for the owner's eye.
- **Bus and Elon car**, sideways miss of the shot against the hand's forward, right and left hand equal:

| | At 3 m | At 6 m |
|---|---|---|
| Bus, as it is (15°) | 81 cm | 161 cm |
| Bus, straight | 0 cm | 0 cm |
| Elon car, as it is (15°) | 82 cm | 162 cm |
| Elon car, straight | 1 cm | 1 cm |

The shot drops 6 to 10 cm at 3 m and 16 to 22 cm at 6 m in both versions. The whole vehicle turns with its muzzle. No aim assist.

## 5. Small hits

**What a hit of 1 is.** A bare fist does a flat 1 by the owner's own rule. Its raw damage is not below the minimum, so your baseline of one point is the real one. Multiplied by 1.35 it rounded back to 1. Air blades end at 1 the same way.

**What was built** (`FairyBoost.SmallHitAt`, called in `EnemyHitDamage`): each accepted hit that is exactly 1 with and without the strength adds 35. At 100 it pays one extra point and keeps the rest. Fists and air blades share one count, only against the giant. The extra point only comes off its health: no second hit, stun, sound or effect.

| Hits of 1 | Damage | Row |
|---|---|---|
| 3 | 4 | 1 1 2 |
| 10 | 13 | |
| 10, fists and air blades mixed | 13 | |
| 20 | 27 | 1 2 1 1 2 1 1 2 1 1 2 1 1 2 1 1 2 1 2 1 |
| 10 without the strength | 10 | |
| 38 in a real rescue | 48 | the last extra point just before 7 s, only 1s after it |

| Check | Result |
|---|---|
| Bigger hits | 6 → 8, 11 → 15, 14 → 19, 21 → 28 with weapons, blast of 100: 67 → 90 (toughness 1.5). 9 → 12 by calculation, no weapon gave a 9 this time |
| 6.99 s / 7.00 s | the third hit pays / doesn't |
| The strength ends | blast 90 at the start, 67 at 7.00 s |
| Pause | 4 s of pause used 0 s |
| Clover | up with 300 of 600, blast 67, small hits give nothing |
| Second death | game over, she doesn't come twice |
| New target, end, death, new fight | the count starts from nothing |
| Both fall in the same moment | the win counts, she still picks the player up |

**One small fix from the last row:** she also gave her strength then, with the giant already beaten. It did no harm. Now she gives it only while a giant stands. A normal rescue was run again afterwards, same numbers as above.

No forced rescue is left in settings or prefabs: 85%, 85%, 35%, 7 s.

## 6. Opening

- **Long idle:** 972 frames over 16.5 s, ten breaths. The rim of the ball touches or is in the snow in every frame (median 49 mm deep, at the top of the breath 23 mm).
- **Halloween:** played through once, 1,849 frames, with the theme's 65 Halloween values set in memory only. The pumpkin giant stands about 1 m deep in the ground, as it was made. Nothing of the snowman is left on it.

![Halloween opening](429-Grips-Fairy-Pass-2-Evidence/halloween-opening.jpg)

## 7. The six toys and the eighteen unposed rows

Nothing changed. Details at the end of the [delta list](429-Grips-Fairy-Pass-2-delta.tsv).

- **7 of the 18 rows are not things of their own.** They are the copies of five Dreamland toys on the island (bat, shooter, torch, rod, three marshmallow sticks). None overrides its grip.
- **The six toys** share the old gap, 29 to 73 mm. None is a weapon, the bat has no damage.
- **The other 11 are props.** Four candles are held well (4 to 20 mm). Pen, eraser, drawer and shelf part are 38 to 70 mm off and hit nothing.
- **Three worth a look later:**
  1. **Metal work chair:** two-handed and it hits like a weapon. 72 mm off.
  2. **Pumpkin bag:** it hits. 41 mm right, 20 mm left.
  3. **Bat candle holder:** no grip point at all. 38 mm right, 65 mm left.
- **Seen on the way:** an Infinity Hammer still in the hand when the player leaves the gate stays in the scene as a loose object. Old and small, not touched. **Wrong, corrected in the third pass:** that came from the test setup, the real gate cleans up ([third report](429-Grips-Pass-3-for-GPT.md), part 2).

## 8. Not tested

- Anything in a headset: comfort, whether a hand looks displaced, seated reach at Whack.
- A build, the Quest on its own, frame time.
- Halloween with the theme really switched on by its menu.
- The legendary shield pulled in from far away. It uses the older hand code, which could show the same short flight of the hand.

## 9. Switches and rollback

Everything is under **Tools > 429 Game > Weapons > Grip Trials**. Each switch changes one weapon and writes its file back as it was; the switched-off trials were compared with the files before this pass and are byte for byte the same.

| To undo | Click |
|---|---|
| Bow, mallet, skull gun, Infinity Hammer | Hand On The Grip > its name (takes the tick away) |
| Bat, pan, wooden sword, wooden shield | its name > **A** for the first pass, **0** for the original |
| To try the slim handles | Slim Grip > Tool Hammer or Broom |
| To try the straight shots | Shoots Straight > Bus or Elon Car |
| Small hits | in `EnemyHitDamage.cs`, set `small` to false |
| No strength for a beaten giant | in `ReviveActions.cs`, take the `GiantStands` check away |

## 10. For the owner, with the headset

In this order. Say which one feels displaced or loose before looking at any number.

1. The bow at full draw, with each hand.
2. Fast swings with the bat and the pan.
3. The shield from one hand to the other.
4. All outer holes in Whack, also sitting.
5. Bus and Elon car as they are, then with Shoots Straight on.

## 11. Questions for GPT

1. Skull gun: a slimmer column on the model, or is a half-hidden fist fine?
2. Tool hammer and broom: does the narrow waist suit the chunky style?
3. The metal chair hits like a weapon. Give it the hand on the handle too, or leave it a piece of furniture?
4. The weapon jumps when the first hand lets go of a two-handed hold (pan, shield, legendary sword). Worth its own small job?

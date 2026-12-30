# Third grip pass: results for GPT

30 December 2026. Work order: [429-Grips-Pass-3.md](429-Grips-Pass-3.md). Last report: [429-Grips-Fairy-Pass-2-for-GPT.md](429-Grips-Fairy-Pass-2-for-GPT.md). All handover numbers: [delta list](429-Grips-Pass-3-delta.tsv).

## Summary

| Item | Result |
|---|---|
| Legendary sword, wooden shield, pan | **Fixed.** The weapon no longer jumps when one hand lets go: 161 to 281 mm → 0 mm, 26 to 30° → 0° |
| Bat, wooden sword | Weapon behaviour unchanged. Still 0 mm with a still hand. Mid-swing they keep an old fault (part 1) |
| Infinity Hammer | No loose hammer was ever left behind. **My note in the last report was wrong** (part 2). Two hidden leftovers on the tower's results screen are gone |
| Legendary shield | **Fixed, three faults.** The glove flew up to 1.1 m out, the shield hit nothing for 1.2 s after a pull, and taken from 30 cm it hung in the air |
| Skull gun | **Changed.** Slimmer grip, fingers visible round the far side in both hands. Same shot |
| Tool hammer, broom | **Trials redrawn**, softer steps, off |
| Metal chair | **New trial**, off. The glove goes to the rail only when the rail is right there |
| Bus, Elon car | Unchanged. The straight trial is still off |
| Fairy, small hits, opening | Not touched. 20 small hits still give 27, and 20 without her strength |

**Nothing here was seen in a headset, and no build was made.** Everything was measured by scripts in the Unity Editor. The feel tests are waiting for the owner (part 6).

**Compile:** 0 errors in the Editor, and for Quest and PC (scripts compiled on their own, not a build).

**Revision:** branch `main`, commit `d5aef00f` plus uncommitted changes. Unity 6000.3.10f1, Christmas theme, Windows Editor, no headset. All Play tests ran on a throwaway save. The player's saves were compared afterwards and are identical.

## 1. The handover

![Right hand lets go](429-Grips-Pass-3-Evidence/handover-right-hand-lets-go.jpg)
![Left hand lets go](429-Grips-Pass-3-Evidence/handover-left-hand-lets-go.jpg)

**Why it jumped.** When the first hand lets go, XR Interaction promotes the other hand to "first hand". It then holds the weapon by its fixed grip point, so it pulls that point into the new palm. No PlayMaker action or custom script does it. The bat and the wooden sword don't jump because they already switch to "hold it where the hand is" (dynamic attach).

**Why not reuse the bat's way.** It stores where the weapon is at that instant. In a swing the weapon trails behind the hands, and that lag stays in the grip for good.

**What was built.** `SteadyHandOver.cs`, on these three weapons only. While both hands hold, it notes how the weapon is meant to sit in each hand. When one lets go, the other keeps exactly that. Let go completely, and the next hand takes the weapon by its grip as before. It adds no speed, damage or smoothing.

### Still hand: the first hand lets go

Second hand moved 80 mm sideways first, as in Pass 2. Five repeats per hand, both hands the same within 1 mm.

| Weapon | Before: root / turn / tip | Now |
|---|---:|---:|
| Legendary sword | 281 mm / 30.0° / 422 mm | 0 / 0 / 0 |
| Wooden shield | 161 mm / 29.8° / 253 mm | 0 / 0 / 0 |
| Frying pan | 174 mm / 25.7° / 307 mm | 0 / 0 / 0 |
| Bat (control) | 0.4 mm / 0° / 0.9 mm | the same |
| Wooden sword (control) | 0.4 mm / 0.5° / 0.3 mm | the same |

- Measured at the weapon's root, its end, the grip and the target. Read before the release, at the release, over the next five physics steps, and up to half a second. There is no late correction.
- **Your 220 mm / 0° for the wooden shield** came from Pass 2, with the second hand in another spot on the bar. This time it was 60 mm along the bar, so it also turned.

### Still hand: the second hand lets go

Two repeats per hand before, five now.

| Weapon | Before: root / turn / tip | Now |
|---|---:|---:|
| Legendary sword | 191 mm / 29.7° / 352 mm | 0 / 0 / 0 |
| Wooden shield | 0 mm / 29.7° / 143 mm | 0 / 0 / 0 |
| Frying pan | 53 mm, 127 on the way / 25.7° / 222 mm | 0 / 0 / 0 |

### Let go in the middle of a swing

| Weapon | Before, at the end | Now, at the end | Now, most on the way | Same swing, nobody lets go |
|---|---:|---:|---:|---:|
| Legendary sword | 282 mm / 30° | 0 / 0° | 98 to 134 mm | 83 to 92 mm |
| Wooden shield | 161 mm / 30° | 0 / 0° | 120 to 132 mm | 120 to 122 mm |
| Frying pan | 174 mm / 26° | 0 / 0° | 93 to 108 mm | 89 to 104 mm |
| Bat (control) | 91 to 108 mm / 6 to 7° | 99 to 105 mm / 5 to 6° | 174 to 189 mm | 120 to 122 mm |
| Wooden sword (control) | 114 to 115 mm / 7° | 102 to 128 mm / 5 to 9° | 186 to 199 mm | 118 to 130 mm |

What is left on the way is the ordinary trailing of a weapon in a fast swing. For the legendary sword it is up to 42 mm more than in a swing where nobody lets go.

**Found:** bat and wooden sword stay about 10 cm and 5 to 9° crooked after a mid-swing handover, until they are dropped. That is old. They are your controls, so I left them (question 1).

### Repeats, damage, dropping

| Test | Result |
|---|---|
| Ten swaps in a row, 5 weapons | worst 0.0 mm and 0.0°; bat and wooden sword 0.5 mm and 0.6° |
| Both let go at once, taken again with either hand | sits as on a fresh grab, to 0.4 mm |
| Drop speed after the swaps | 0.17 to 0.44 m/s, only gravity |
| Switched off while held, then taken again | the normal grip is back |
| Handover 90 mm from an enemy | before: the old jump went 17 to 25 cm into it, yet dealt no damage. Now: nothing moves, no damage |
| A real swing right after it | connects every time, as before |

The old jump never dealt damage in this test. It was only something to see. All readings: [handover-strike-and-swaps.txt](429-Grips-Pass-3-Evidence/handover-strike-and-swaps.txt).

In the big table, the column "enemy hits anywhere in the scene" counts every enemy in the game. It is not evidence for one weapon. The test with the enemy pinned in place is.

**The drawn hand** used to stay where the first hand had been. Now it stays with the player's hand, or slides to the nearest bit of handle: 0 mm off for the three weapons and the wooden sword. On the bat it is still 114 mm off (it was 183), because the hand is past the end of the handle.

## 2. Infinity Hammer

**Correction.** Pass 2 said a hammer still in the hand stays in the scene as a loose object. That came from my own test setup, not from the game. In the real range and tower, leaving already removed everything before I changed anything.

**What was really left:** on the tower's results screen, two switched-off hammers, until the player left. Now 0 (one line in `RangeHammers.cs`).

| Leaving | Range | Tower |
|---|---|---|
| Both held, three times in a row, grip still squeezed | 0 left, 3 of 3 | 0 left, 3 of 3 |
| One held | 0 left | 0 left |
| One held, one flying | 0 left | 0 left |
| Restart with both held | 2 new ones, no doubles | 2 new ones, no doubles |
| Round over, then home | 0 left | 0 left |
| Straight to another game | 0 left | 0 left |

"0 left" covers hammers, outlines, thrown hammers and the script that owns them, hidden ones too. After each exit both gloves were home at 0.0 mm and both fists worked. All counts: [hammer-cleanup.txt](429-Grips-Pass-3-Evidence/hammer-cleanup.txt).

Thick handle and throw are as in Pass 2.

## 3. Legendary shield, pulled in

Tested three times per hand: pull from 2.5 m, let go on the way, pull again, drop, take again. The flying glove was real, and two more faults came up.

| | Before | Now |
|---|---:|---:|
| Glove leaves its arm during a pull | 1.0 to 1.15 m | 4 to 14 mm |
| Glove leaves its arm after a drop | 0.5 to 1.15 m | 3 mm |
| Shield passes through everything after a pull, until | 1.5 s | 0.33 s |
| Shield dropped with a still hand, after a pull | shot off at 50 m/s | falls |
| Taken from 30 cm away | stayed 26 cm from the hand | in the hand after 0.07 s |

- **Glove:** measured from the controller now, the guard from Pass 2. The legendary sword uses the same line and is held exactly as before.
- **Passing through:** the pull waits until the grip reaches the palm. These two sit 8 cm deeper in the hand, so it waited until its time ran out. **The legendary sword had the same fault**: solid after 1.2 s, now 0.1 s.
- **Hanging:** the shield used XR's loose pick-up mode. Now it uses the mode of the other shields. It has its own switch.
- Not added: far grab for the sword.
- Let go on the way, the shield still flies on towards the player, like every pulled thing.

**Block, bash, throw**, taken close by or pulled, either hand: blocks from the front, not from behind, not when held out to the side. A bash at 5 m/s touches the enemy 4 of 4 times. Thrown at 3 m/s of hand it flies at 4.1 to 4.5 m/s.

All readings: [legendary-shield.txt](429-Grips-Pass-3-Evidence/legendary-shield.txt).

## 4. Shapes

### Skull gun, in the game now

![Skull gun before and now](429-Grips-Pass-3-Evidence/skull-gun-grip.jpg)

| | Pass 2 | Now | Legendary sword |
|---|---:|---:|---:|
| Column goes into the fist, right / left | 44 / 44 mm | 20 / 19 mm | 20 / 20 mm |
| Part of the glove's points inside it | 48 / 44% | 27 / 26% | 19 / 20% |

- Only the column between jaw and foot is slimmer. Skull, foot and muzzle are the same. The glove sits 2 cm higher and is clear of the teeth in the pictures.
- Same shot: start point, direction and speed are identical, 14.8 m/s.
- Same material, colliders, mass, pivot and names. The model went from 1,853 to 2,667 triangles.

### Tool hammer and broom, trials, off

![Tool hammer and broom](429-Grips-Pass-3-Evidence/tool-hammer-and-broom.jpg)

- Each end now steps down over about 4 to 5 cm in two bevels. The hammer keeps its green wrap across the grip and its thick ends. The broom runs out over 18 cm into the wooden shaft, with head and gold bands as they were.
- Column in the fist: hammer 18 mm, broom 19 mm.

### Lying loose

![Lying loose, before and slim](429-Grips-Pass-3-Evidence/lying-loose.jpg)

Outer sizes are the same to the millimetre.

### Metal chair, trial, off

![Chair, trial off and on](429-Grips-Pass-3-Evidence/metal-chair-trial.jpg)

**It isn't quite a free pickup.** It always goes for one fixed grip, the left post of its back, wherever it is touched. If it is taken from just out of reach, it hangs there with that post about 20 cm from the hand.

- So the glove goes to the post only when the post is within 8 cm. Otherwise it stays on the arm (0 mm off). My first version reached 27 cm through the air, and I took that out.
- 12 rounds, taken by the seat, a leg and the far post: lift, hand over, strike and throw work with both hands, trial on or off. A strike at 5 m/s touched the enemy in 11 of the 12, a light touch each time. The miss was with the trial on, the chair hanging 20 cm from the hand. I didn't look into it further.
- Its weight, colliders and pick-up are not changed. Readings: [metal-chair.txt](429-Grips-Pass-3-Evidence/metal-chair.txt).

## 5. Trials and releases

- The switches change the weapon's own file. So a trial that is on is in every session, Link or build. Checked in Play: with Shoots Straight on, Bus and Elon shoot 0° instead of 15° to the side.
- New: when Play starts, the Console says which trials are on. A build with one in it gives a warning.
- New: **Grip Trials > Trials Off (For A Release)** puts all six back. The files are byte for byte the same as before.
- **Now:** all six are off: slim hammer, slim broom, slim Infinity Hammer (from Pass 2), chair, Bus, Elon.

## 6. For the owner, with the headset

First impression first, numbers later. Note the headset, the hand, and Link or build.

1. **2 min.** Legendary sword, wooden shield and pan from hand to hand, both ways. Then a fast cut and a block. Does anything jump?
2. **2 min.** The bow at full draw with each hand, then swing the bat.
3. **2 min.** The skull gun close up. Then hammer and broom, as they are and with Slim Grip. The chair by a rail and by the seat, then with Hand On The Grip > Metal Chair. The furthest Whack holes, sitting.
4. **3 min.** Bus and Elon at 3 and 6 m, as they are and with Shoots Straight, taking turns.

## 7. Files and ways back

Switches are under **Tools > 429 Game > Weapons > Grip Trials**, not in Play mode.

| Change | File | To undo |
|---|---|---|
| Steady handover | new `SteadyHandOver.cs`, three prefabs | Steady Hand-Over > Legendary Sword, Frying Pan, Wooden Shield |
| Shield comes all the way in | `Pie_Knight_Shield_Legendary.prefab` | Legendary Shield Comes All The Way In |
| Slim skull gun | `Boong_Gun.prefab`, new `Skull_Gun_Slim_Grip.asset` | Slim Grip > Skull Gun |
| Hammer, broom, chair, straight shots | none while off | Trials Off (For A Release) |
| Glove from the controller; glove after a handover | `HandOnHandle.cs`; one line each in `Weapon_Baseball_Bat.prefab` and `Weapon_Frying_Pan.prefab` | in code only |
| Pull ends when the grip is in the palm | `GentleFarGrab.cs`, two lines | take `PalmFor(...)` out of both |
| Tower's hidden hammers | `RangeHammers.cs`, `OnDestroy` | take the line out |
| Menu and slimmer | `GripTrialsMenu.cs`, `NarrowGrip.cs`, Editor only | - |

Switched back, the prefabs were compared with their copies from before this pass: identical.

## 8. Found, not changed

- **The Magic Bow hangs too.** Taken from 30 cm away, it stays 27 cm from the hand and passes through things for 1.2 s. From close up and from 2 m it is fine. It uses the same loose mode as the shield did. 48 other prefabs use it as well, such as the bombs, the pumpkins and the chair.
- **Pillow and candy cane** also jump at a handover, 45 and 35 mm. The broom doesn't.
- Pumpkin bag and bat candle holder: still on the list, low priority.
- Not tested: a headset, a build, the Quest on its own, frame time.

## 9. Questions for GPT

1. Bat and wooden sword stay crooked after a mid-swing handover. Give them the new handover too? It is the same component, and with a still hand nothing would change.
2. The bow from 30 cm: the same one-line fix as the shield? It would be its own switch, and the grip stays as it is.
3. Slim hammer and broom: is the shape right now, before the owner tries it?

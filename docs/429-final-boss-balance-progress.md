# Final boss balance and close sword pickup: what is built and what was measured

2026-12-27. Plan: [429-Final-Boss-Balance.md](../plan/game/429-Final-Boss-Balance.md).
Tested in the Unity Editor only, with a scripted player who holds a real sword. **Nothing here has been in a headset yet.**

## What changed

| Change | Where | Off switch |
|---|---|---|
| On the last giant, the first 3 points of the weapon bonus are multiplied as before; the rest counts once a hit. A +10 legendary smash does 25 instead of 39 | `EnemyHitDamage` on `pumpkin_boss_Z.prefab` | `Held Bonus Once`, `Held Points Multiplied` |
| The sword's air blade brings him only its own 1 or 2, not the +10 again | the same | the same |
| The Boong Gun's skulls follow the same rule on him (the owner's yes, 2026-12-27). A hard hit at +10 does 15 instead of 22 | `WeaponPower` on `Boong_Skull_Bullet.prefab` | `Bonus Once On Giant` |
| Two weapons at once, one of them the legendary sword: for 0.8 s after one hand's hit counts, the other hand's hit only taps him for 1 (the owner's yes, 2026-12-27). A shield is no weapon here, and two wooden swords stay as they were | `EnemyHitDamage` on `pumpkin_boss_Z.prefab` | `Other Hand Seconds` 0 |
| His first slam always comes down. Quick hits no longer replace it with the cyclone | `PumpkinBossBrain` on the same prefab | `Opening Slam Lands` |
| Two closing rings on the floor show where the fists of that first slam come down, 0.8 s before | the same prefab, with the rain's own ring | `Opening Slam Mark` 0 |
| The legendary sword can be picked up only from near (0.25 m, measured from the hand) | `NearGrabOnly` on `Pie_Knight_Sword_Legendary.prefab` | remove it, or a bigger `Reach` |

Nothing else moved: 729/765 health, toughness 1.5, hit cooldown 0.30, his answer to quick hits, dizzy times, true form at 40%, damage to the player, Chaos, prices. All other enemies, rooms and mini bosses count hits as before.

**Where this differs from the plan.** The plan counts the whole bonus once. Measured, that tamed the strong Knight but also made an ordinary one (wooden sword, +4) need 83 seconds or more, against 52 to 54 before. Keeping the first 3 points multiplied fixes the strong Knight and leaves the ordinary one close to where he was. `Held Points Multiplied` 0 is the plan's exact rule.

**Tried and left out:** `dizzyAfterDamage` 0.11 changed nothing. `trueFormBelow` 0.45 cut off his first true-form attack. `dizzySeconds` 1.5 was not needed.

## Exact damage

| Weapon | Bonus | Normal, hard, smash elsewhere | On him |
|---|---:|---|---|
| Legendary sword | 10 | 13, 26, 39 | 13, 19, 25 |
| Wooden sword | 10 | 12, 24, 36 | 12, 17, 22 |
| Legendary sword | 5 | 8, 16, 24 | 8, 14, 20 |
| Wooden sword | 4 | 6, 12, 18 | 6, 11, 16 |
| Either | 0 to 3 | unchanged | unchanged |
| Legendary sword, two hands | 10 | 20, 40, 60 | 20, 29, 38 |
| Boong Gun's skull | 10 | 11, 22, 33 | 11, 15, 19 |

Fists, flying jabs, thrown things, a sword just let go and all other shots (Elon Boong, Bus Boong, the bow, the Fairy's powers) count as before.

## Fights

Time is from the first hit that counts to the last. The player swings at him without dodging unless it says so, and can't die, so the damage taken shows what he would have faced.

| Player | Fights | Seconds, middle (range) | True form at | Hits | His attacks, first / true form | Dizzy s | Damage taken |
|---|---:|---|---|---|---|---|---|
| Before, legendary +10 | 5 | **9.7** (9.6 to 9.8) | 8.0 to 8.9 (in 2 of 5) | 30 to 34 | 1 / 1 | 0.0 to 2.0 | 247 to 275 |
| Now, legendary +10 | 17 | **21.7** (16.4 to 42.9) | 12.7 to 18.5 | 56 to 89 | 2 to 4 / 1 to 8 | 2.0 to 2.3 | 334 to 1646 |
| Now, legendary +10, dodging | 3 | **35.9** (20.9 to 37.2) | 15.6 to 17.4 | 62 to 67 | 2 to 3 / 2 to 7 | 2.0 | 824 to 1641 |
| Before their own rule, two legendary swords +10 | 5 | **8.9** (8.4 to 12.7) | 7.2 (in 1 of 5) | 57 to 68 | 1 to 2 / 1 | 0.0 to 2.0 | 0 to 371 |
| Now, two legendary swords +10 | 6 | **20.6** (17.5 to 32.4) | 12.2 to 15.2 | 108 to 121 | 2 / 1 to 8 | 2.0 | 228 to 1273 |
| Now, two legendary swords +4 | 1 | **28.0** | 15.4 | 151 | 2 / 4 | 2.0 | 1267 |
| Before that rule, legendary and wooden sword +10 | 2 | **13.7** (10.9 to 16.5) | 9.3 to 9.6 | 58 to 68 | 1 / 1 | 1.5 | 214 to 355 |
| Now, legendary and wooden sword +10 | 3 | **21.6** (20.6 to 26.2) | 16.0 to 22.1 | 80 to 105 | 2 to 5 / 1 to 2 | 1.6 to 2.0 | 658 to 1072 |
| Two wooden swords +10 (unchanged) | 3 | **17.6** (14.0 to 25.5) | 11.6 to 13.1 | 51 to 63 | 1 to 2 / 1 to 5 | 1.5 to 2.0 | 296 to 848 |
| Legendary sword and shield +10 (unchanged) | 2 | **25.2** (15.6 to 34.7) | 9.6 to 9.8 | 67 to 73 | 1 / 1 to 6 | 2.0 to 3.5 | 209 to 1341 |
| One legendary sword +10 in both hands (unchanged) | 3 | **13.2** (12.4 to 17.7) | 9.6 to 17.3 | 36 to 40 | 1 / 1 | 2.0 | 14 to 438 |
| Now, legendary +10, he woke by himself | 1 | **24.9** | 12.8 | 59 | 2 / 4 | 2.0 | 672 |
| Now, legendary +10, challenge 1 (765 health) | 2 | **22.6** (19.6 to 25.6) | 13.9 to 15.9 | 63 to 72 | 2 / 2 to 3 | 2.0 | 667 to 927 |
| Now, legendary +10, Chaos | 2 | **32.9** (30.5 to 35.3) | 21.1 to 22.2 | 85 to 87 | 4 to 5 / 3 | 2.0 | 1642 to 1755 |
| Now, legendary +10, Halloween (the pumpkin boss) | 2 | **22.9** (21.5 to 24.2) | 13.5 to 14.3 | 59 to 61 | 2 / 2 to 4 | 2.0 | 497 to 787 |
| Before, wooden +4 | 2 | **53.0** (52.3 to 53.6) | 29.8 to 34.2 | 69 to 70 | 6 to 7 / 5 to 6 | 3.5 to 5.0 | 2549 to 2960 |
| The plan's exact rule, wooden +4 | 3 | **82.8**; 2 not over in time, 92, 127 health left | 41.9 to 61.1 | 91 to 110 | 9 to 16 / 9 to 13 | 3.6 to 5.0 | 4299 to 5548 |
| Now, wooden +4 | 3 | **58.2** (55.2 to 61.1); 1 not over in time, 6 health left | 29.4 to 40.4 | 78 to 91 | 6 to 10 / 7 to 11 | 2.0 to 6.5 | 3025 to 4691 |
| Now, wooden +2 | 1 | **102.5** | 39.4 | 132 | 10 / 20 | 6.8 | 5723 |
| Now, wooden +0 | 1 | -; 1 not over in time, 111 health left | 99.7 | 184 | 26 / 14 | 6.5 | 8246 |
| Before its own rule, Boong Gun +10 only | 3 | **15.5** (14.2 to 16.0) | 9.8 to 12.8 | 35 to 42 | not counted | not counted | 295 to 532 |
| Now, Boong Gun +10 only | 5 | **21.7** (20.2 to 23.1) | 13.1 to 15.8 | 55 to 58 | not counted | not counted | 510 to 1059 |
| Now, Boong Gun +4 only | 1 | **41.3** | 23.8 | 96 | not counted | not counted | 1678 |

What the table says:

- **The strong Knight** now meets both forms in every fight. Before, his first slam was cut off every time and he reached the true form in 2 of 5 fights.
- **The ordinary Knight** (wooden sword, +4) is close to where he was before.
- **The beginner's fight is long, and it was before.** A wooden sword with +2 takes about 100 seconds, with no bonus at all more than 150. The plan's target is 45 to 75. Nothing here made it longer: up to 3 bonus points count exactly as before. A thrown snowball does 6 or 8, as much as a good hit of the bare wooden sword, and the scripted player never throws one.
- **The Boong Gun** was a quick win at +10, because GPT's plan leaves shots out. The owner had it tamed too.
- **Two legendary swords** were the quickest win of all. An earlier version of this note said 11 to 17 s, but that test had a wooden sword in the left hand. With two real ones he was down in about 9 s. The owner had them tamed too, and now they take as long as one.
- **One quick win stays, on purpose:** one legendary sword held in both hands. Two hands do half as much damage again on every enemy, so he falls in 12 to 18 s. The owner's decision, 2026-12-27: leave it.
- The scripted player never misses, never tires and hits 2 to 3 times a second. A real player is slower. His baseline matches the recording, though: 9.7 s against 9.9 s.

The Halloween fights were played with the whole project switched to Halloween and then put back byte for byte.

**Winning by just swinging in place.** From the five strong fights of the finished build, all without dodging:

| The player's health | Fights he would win | Down after |
|---:|---:|---|
| 120 | 0 of 5 | 8.2 s |
| 285 | 0 of 5 | 10 to 14 s |
| 420 | 2 of 5 | 17 to 20 s in the other three |

**His first slam up close.** The fists land 3.2 to 4.7 m in front of him. Right at his body you are inside them, so the slam misses a player who stays there, as designed. Stepping straight back is what gets you hit, hence the rings. They come 0.8 s before and close as the fists land; his attack sound starts 1.6 s before. From sword reach the rings are down at your feet while you look up at him, so only the headset can tell whether they help.

## The legendary sword's pickup

A real press of the grip, for each hand, with the wooden sword as the control:

| From | Legendary sword | Wooden sword |
|---|---|---|
| 3 m and 1 m, pointing at it | stays where it is, does not move at all | comes to the hand |
| 0.1 m | picked up | picked up |
| 1 m past the tip of the grown blade | not taken | (doesn't grow) |

The same holds for a sword delivered by the shop, again after letting go, and it stays in the hand however it is waved. The setup menu puts the rule on again. A seated player has to bend down to 0.25 m to take it from the floor.

The second hand joins on the small and on the grown sword, gets the two-hand bonus (x1.5) and can take the sword over, exactly as without the new rule.

## Not tested

- Any headset: how the fight feels, whether the slam can be read, how tired an arm gets, seated play.
- Quest on its own. All numbers are from the PC Editor.
- The Elon Boong and the Bus Boong on him: in the test their shots hardly ever reached him, so the numbers say nothing. Their damage is unchanged.
- A real beginner: the scripted player shows how long the fight is, not whether it is fun or fair.
- The wounded shortcut (38 health): one blow still ends it, as before.

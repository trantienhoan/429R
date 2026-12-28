> Reference copy • [Open current project source](../../../docs/hands-and-tips/VALIDATION.md). If the files differ, use the current source.

# Hands and tips: what was measured

24 December 2026. Unity Editor on the second PC, Play mode, throwaway save. **Nothing here was tried in a headset.** Hands were moved by a test script.

## Hot Hands: 7 hits in 3 s against 5 hits in 3.5 s

Real rooms, real bugs, the same seeds for both settings, 5 pairs each (Playroom at 0.5 s: 3 pairs). No Hot Hands time was changed in code: the test set the two numbers while playing.

**Assumed, not measured:** a punch every 0.75 s or 0.5 s on average (up to 30% faster or slower), 75% of them strong enough to count, 34% hard. The Knight stands in the middle, turns to the nearest bug, never dodges, never guards, never dies. Bare = no points; mid = +1 damage; strong = +3 damage.

Middle value of the runs, 7 in 3 s > 5 in 3.5 s. Bold = past the 15% line.

| Room | A punch every | Knight | Clear, s | Change | Runs that got hot | Health lost (average) |
|---|---|---|---|---|---|---|
| Storage | 0.75 s | bare | 34.7 > 30.3 | -13% | 0 > 4 of 5 | 52 > 42 |
| Storage | 0.75 s | mid | 23.2 > 27.4 | +18% | 0 > 1 of 5 | 13 > 6 |
| Storage | 0.75 s | strong | 19.2 > 17.4 | -9% | 0 > 0 of 5 | 6 > 8 |
| Storage | 0.5 s | bare | 30.7 > 26.4 | -14% | 0 > 5 of 5 | 34 > 19 |
| Storage | 0.5 s | mid | 22.6 > 23.7 | +5% | 0 > 2 of 5 | 17 > 18 |
| Storage | 0.5 s | strong | 18.0 > 18.0 | 0% | 0 > 0 of 5 | 3 > 1 |
| Living Room | 0.75 s | bare | 62.8 > 43.1 | **-31%** | 0 > 5 of 5 | 255 > 112 |
| Living Room | 0.75 s | mid | 41.1 > 36.0 | -12% | 0 > 5 of 5 | 109 > 87 |
| Living Room | 0.75 s | strong | 35.9 > 29.6 | **-18%** | 0 > 1 of 5 | 51 > 27 |
| Living Room | 0.5 s | bare | 55.7 > 47.9 | -14% | 3 > 5 of 5 | 160 > 122 |
| Living Room | 0.5 s | mid | 40.2 > 38.7 | -4% | 1 > 5 of 5 | 92 > 46 |
| Living Room | 0.5 s | strong | 33.9 > 34.7 | +2% | 0 > 2 of 5 | 22 > 17 |
| Playroom with its rush | 0.75 s | bare | 152.1 > 109.4 | **-28%** | 0 > 5 of 5 | 1081 > 607 |
| Playroom with its rush | 0.75 s | mid | 110.1 > 90.3 | **-18%** | 0 > 5 of 5 | 769 > 521 |
| Playroom with its rush | 0.75 s | strong | 68.0 > 67.2 | -1% | 0 > 5 of 5 | 377 > 337 |
| Playroom with its rush | 0.5 s | bare | 123.1 > 117.2 | -5% | 3 > 3 of 3 | 1016 > 779 |
| Playroom with its rush | 0.5 s | mid | 101.9 > 83.8 | **-18%** | 2 > 3 of 3 | 709 > 551 |
| Playroom with its rush | 0.5 s | strong | 66.4 > 60.6 | -9% | 1 > 3 of 3 | 343 > 258 |

What it means:

- **At 7 in 3 s, Hot Hands almost never starts**: 10 of 84 runs, and in none of the 45 at the relaxed pace. At 5 in 3.5 s it starts in 59 of 84.
- **The trial passes the plan's warning line (more than 15% faster) in the later rooms.** At the relaxed pace, bare fists clear the Living Room 31% faster and the Playroom 28% faster. The mid Knight's Playroom is 18% faster at both paces.
- Once hot, it lasts for about 70% of a long fight, because any touch keeps it hot (the old rule, not changed).
- The +18% in Storage and the strong Knight's -18% in the Living Room are mostly chance: Hot Hands started in only 1 of those 5 runs each. Five runs can't settle a difference under about 15 to 20%.
- If it feels too strong in the headset, try 6 hits in 3.5 s before changing the damage.

Not run: mixed weapons, barrel bees, a guarding Knight, the Bedroom.

## Drawing: 0.4 m against 0.35 m a step

Measured on its own, with Hot Hands at 7 in 3 s. Damage by length, no seeds eaten:

| Line | 0.08 m | 0.36 m | 0.41 m | 0.71 m | 0.81 m | 1.06 m | 1.21 m | 1.41 m | 1.5 m |
|---|---|---|---|---|---|---|---|---|---|
| 0.4 m a step (now) | 1 | 1 | 2 | 2 | 3 | 3 | 4 | 4 | 4 |
| 0.35 m a step (trial, off) | 1 | 2 | 2 | 3 | 3 | 4 | 4 | 5 | 5 |

3 and 6 seeds add 3 and 6 to every number. No room runs were made for the drawing.

## Gestures

| Checked | Result |
|---|---|
| Hot Hands just inside, exactly at and past the time, one hand and both, 5 and 7 | All right |
| One swing touching one bug with 6 colliders | 1 hit |
| One swing through 5 separate things | 5 hits, so the trial can start in one swing (your rule of 31 October) |
| A light tap keeps it hot; 3 s after the last one it is cold; a new run starts cold | All right |
| Guard: shield after 0.36 s, 3 of 3; lowered early, no shield; down and up again after a break | All right |
| Guard worth 10, 16 and 22 at Toughness 0, 3 and 6; the rest of the hit goes through | All right |
| Double bump: wide, then small, 3 of 3; no wide start, or more than 3 s later: nothing | All right |
| 20 empty grab-and-throws, 20 arm swings, 20 straight punches, 20 crossing hooks | 0 menus, 0 drawings, 0 beams |
| A controller lost while drawing, bumping or guarding, then back | Nothing fires, a fresh gesture is needed |
| Drawing punched at 2.7 m/s, 3 of 3; a slow push | Flies; nothing |

A 0.42 m line fits in a circle 16 cm across; the longest (1.5 m) in 20 cm.

## Cards and pictures

- 47 cards in the catalog. **89 board cards and 81 Pause lines** forced in both themes: all fit, none names the secret.
- 300 picks: none repeated within the last five, none that didn't fit the moment.
- Moving the shop button to another key changes the letter on the card.
- The setup menus run twice: the second run changes nothing. Tips written by hand are carried over, in order checked with 3 made-up lines and 1 changed hint, then taken out again.
- No own tips were found on the Knight or on Pause: all 34 and all 5 were the game's.

## Frame cost (Editor, not a Quest)

| | Middle frame | Slow frames (p95) | Garbage a frame |
|---|---|---|---|
| Looks off | 4.91 ms | 5.61 and 5.66 ms | 45.5 KB |
| Looks on | 4.98 and 5.02 ms | 5.77 and 5.85 ms | 45.6 KB |

## Pictures

- `tutorial_pictures_in_game.png`: the four tutorial pictures the game shows. (The line under Make A Fist is the test's; the game has its own.)
- `tutorial_pictures_before_after.png`: all five, old and new, with the Enemy picture no page uses.
- `cards_before_after.png`: the Knight's board and Pause, old and new.
- `hands.png`: gold seam, guard rim, crack, bump marks, drawing. (The level-up card still has its old words there.)

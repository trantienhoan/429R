> Reference copy • [Open current project source](../../../docs/runner-rescue/TESTS.md). If the files differ, use the current source.

# Runner rescue: what was tested (2026-12-24)

Plan: [429-Runner-Rescue.md](../../../docs/429-Runner-Rescue.md). All in the Editor, in Play, without a headset, on the throwaway profile. Rooms were reached
by a jump, not played through. Full traces: `Documents/429R_claude_backups/2026-12-24/runner_rescue/traces` (`before`, `after*`; the last code is
`after_final`). Test program: `.../bench/RunnerRescueBench.cs` (not in the project).

## What made the room go on by itself

1. **Storage room, the main cause (corrected 2026-12-24, late).** The room took its own corners for outside. The cobwebs hang on the corner
   posts, and the wall check (`RoomKit.BehindWall`) counts a post with its cobweb as wall, so 0.7 to 1.3 m of each corner is "behind the wall".
   All 4 spots where Pumpkin_1 is made are in those corners: two on top of the wardrobes, two behind the boxes. They are inside the real walls
   (faces at 3.70 m, nothing in between). From the wardrobes, 2.5 m up, the old rescue found no floor within 2 m, took all its health away, and
   that counted as a break. The first version of this page said the spots were behind the walls: that was wrong.
2. **Every room:** a lost one that was hurt, held or older than 17 s was killed, and so was any that fell more than 2 m.
3. **Chase pumpkins (3, 5, 7):** their hop goes through the wall, and there they were killed with health left.
4. **Rolling out of a fire** broke it with nobody's hand in it. The sky has the same tag as a fire.

The same lines, before (storage room, nobody does anything) and after ("behind the wall" here = what the wall check said; it was a corner):

```
before  Pumpkin_1 made at (3.5, 2.5, 3.6) behind the wall > "no floor in the room to blink to" > health 0 > Pumpkin_1 = true > the room goes on
after   Pumpkin_1 made at (3.46, 0.08, -3.51) behind the wall, 15 HP > RETURNED to (2.10, 0.00, 1.08), 15 HP > the room waits
after   Pumpkin_1 hit 15 > 5 HP, thrown over the edge > RETURNED with 5 HP > hit 5 > 0 > Pumpkin_1 = true, once > the room goes on
```

## Numbers

Made 20 times with different seeds, nobody does anything for 5 s: how often the room went on by itself.

| Room | Before | After | After, in the shorter Adventure (20 each) |
|---|---|---|---|
| Storage | 10 of 20 (twice) | 0 of 20 | boxes 0, barrels 0 |
| Bedroom | 0 of 20 | 0 of 20 | pillows 0, imposter 0, chaos 0, pumpkins 0 |
| Living room | 0 of 20 | 0 of 20 | barrels 0, giant 0, chaos 0 |
| Playroom | 0 of 20 | 0 of 20 | fortress 0, paint 0, jenga 0 |

After: 0 bad places when made and 0 bad places 5 s later in all of them.

Lost on purpose (fell, over an edge, behind a wall; new, hurt, 25 s old, just let go, six times in a row): before, 13 of 26 moved the room on and 4 more
left it stuck. After (over 130 tries), 0 moved the room on, the health was the same every time, and it was back in 0.0 to 0.5 s (1.2 s for a dizzy one behind a wall).

| Chase, the player runs into it | Before: went on with health left | After (last code) |
|---|---|---|
| Pumpkin 5, bedroom | 4 of 4 | 0 of 5 |
| Pumpkin 3, living room | 4 of 4 | 0 of 5 |
| Pumpkin 7, playroom | 4 of 4 | 0 of 5 |

28 rescues in those 15 chases, none cost health. Nobody near for 60 s: it still waits, same health (15 of 15).

Odd cases, all right: two edges at once = one return; last hit right on the edge = one break; out of a fire by itself = no break, just after the player's
hit = breaks as before; a clean-up's shield = nothing; three quarters of the room blocked = back at once; the whole room blocked = it waits, back 0.2 s
after; no NavMesh = back after 2.3 s; held out over the edge and let go = back; stuck fast in a solid block = out after 1.2 s; another pumpkin over the edge
falls as before; room cleaned up while it is lost = no progress.

Pay: won, lost twice, then broken = 0 Wraps while lost, then paid once (storage 10, bedroom 15, living room 20, playroom 15). The same room again = 0.

## 2026-12-25: the wall check without the cobwebs

`RoomKit.BehindWall` skips what hangs on a wall piece with a name starting with `Lair_` (cobwebs, egg sacs, bug holes). One spot moved: `--MiniBedroom--/Pumpkin_1_Pos/2`,
25 cm into the room (menu Lair > Arrange Storage Room; the scene is saved). The wall check against the real wall colliders, every 10 cm, and one snowball on each spot
for 3 s (Play, 25 Dec 00:25, `traces/wallfix`):

| Room | Inside, but called outside: before | After | Behind a real wall, called inside | Stayed on its spot, full health |
|---|---|---|---|---|
| Storage | 301 of 5373 (3.0 m2) | 0 | 0 | 4 of 4 (before 0 of 4) |
| Bedroom | 384 of 5416 (3.8 m2) | 60 (the thickness of the two doors) | 0 | 7 of 7, one of them down on the floor below its spot as before (before 4 of 7) |

Living room and playroom have the same cobwebs; they are not run yet. The full list is in [429-final-test-run.md](../../../docs/429-final-test-run.md), under "Lost snowball".

## Not tested

- The headset, a build, the Quest's frame time.
- A run played from the start (rooms were reached by a jump), the Adventure switched off, quitting the game in the middle of a rescue.
- Halloween: only the pumpkin wore its Halloween look (storage room and Pumpkin 5), the rest of the room was Christmas.
- Pushed under a hat table it stays there: the table is open at the sides, a hand reaches it. It is not put back.

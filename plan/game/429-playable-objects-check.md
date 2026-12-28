> Reference copy • [Open current project source](../../docs/429-playable-objects-check.md). If the files differ, use the current source.

# 429 · Playable Objects: what the plan gets right, and what it aims at that isn't in the game

Checked 2026-12-23: `429-Playable-Objects.md` and `.zip` (the zip holds the same plan, a prefab list and a 3-file prototype). Read and compiled only: nothing was put into the project, nothing was played.

## The short of it

The idea fits the game, and half of the plan's list can be done. **But its first job, "five musical eggs", is for the roach egg pile, and that pile was taken out of the game on 2026-12-09** (your words then: it looks like cockroach's shit). Three more of its P1 targets are out too.

| The plan's target | In the game now? |
|---|---|
| Lair_Roach_Eggs (the five musical eggs) | **No.** Taken out 2026-12-09 |
| Lair_Claw_Scratches | **No.** Taken out 2026-11-26 |
| Lair_Growth_Chart (the pumpkin ruler) | **No.** Taken out 2026-11-26 |
| Lair_Roach_Nest, Lair_Nest_Big | **No.** The roach nest was taken out 2026-11-26; nothing uses the big one |
| Lair_Wall_Vine | **No.** Nothing uses it |
| Webs: Strand, Sheet, Round, Corner | Yes, in the bedroom and living room kits |
| Lair_Bug_Hole | Yes, both kits |
| Lair_Egg_Sac_Cluster, Lair_Web_Strand_Sac | Yes, bedroom kit |
| Lair_Jar_Huddle, Lair_Glow_Jar | Yes, in the scene (the bedroom, living room and playroom lairs) |

"In the game" here means: some prefab, the scene or a settings file points at it. Whether a player can reach it still has to be looked at in Play.

## The prototype (Assets/Fun429 in the zip)

- `EggNotes429.cs`, `EggNoteContact429.cs`: compile with the project, 0 errors (Editor and player). It uses the game's own Fist.Landed and HeldThings.ByPlayer, as the plan says.
- It needs exactly five egg capsules under one root. The Egg_Sac_Cluster in the bedroom isn't built like that, so it would only log its warning and do nothing there.
- It buzzes the hand on a pop (`DamageBuzz`). Your rule for effects so far is no haptics, so I'd take that line out.
- `Bloop429.wav`: mono, 44.1 kHz, 0.2 s.

## What I would build first instead

1. **Webs that pluck.** They hang in two rooms, every player passes them, and they are looks only now (no collider, no script). Flick: a note by length, and the web bends. A hard hit snaps it into a puff.
2. **The bug hole that knocks back.** Knock, and something knocks back; a second knock, and two eyes look out.
3. **The egg sac cluster as the instrument**, with the prototype's five notes, instead of the pile that is gone.

Each is one small component on an existing prefab, added by a menu with an Off, as everything else here.

The plan's full audit (every reachable object, both themes, one CSV row each) is a job of its own: most of it is Play-mode and headset work.

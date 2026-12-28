# Spider barrel packs: what is built and what was measured

2026-12-28. Plan: [The barrels in the corner](../plan/game/429-Spider-Barrel-Packs.md) (the owner's file).
It builds on the single [Spider Barrels](429-spider-barrels-progress.md): the same warning, rush, crash and dizzy spider.
Tested in the Unity Editor only, on a throwaway save, with a scripted player. **Nothing here has been in a headset yet.**

## What you meet

- A small group of barrels stands in the corner. In the Bedroom three (new), in the Living Room its own five.
- Eight times in ten there are spiders in two of them. After your first win it can also be three. Two times in ten they are just barrels with their usual loot, and nothing hints at it.
- They stay quiet for at least 3 seconds after the room has settled. Then they wake when you look their way from 3 to 5 m for half a second, or when you hit one. You don't need to start the fight first.
- You hear two knocks from two different barrels. The first one gets legs, the second one only peeks out.
- They charge one after the other. The next warning starts a third of a second after the last crash. Never two at once, and never more than two of their spiders out.
- Smash one before it runs, and its dizzy spider falls out. Pick one up, and it never runs by itself; break it later, and its spider still comes out.
- Nobody looked? Then they get one more chance when the fight starts. After that they stay barrels.
- Their spiders don't count for anything: not for the wave, the boss, the exit or the seed.

## Where

| Room | Barrels | With a spider (the first one runs first) |
|---|---|---|
| Living Room, the usual layout (`living.stuffs`) | its own five | (-2.92, 2.96), (-2.06, 3.35) |
| Bedroom, the usual layout (`bedroom.stuffs`) | three new ones | (-2.32, 2.14), (-1.90, 2.95), (-2.75, 2.95) |

Two places differ from your plan, both because of what already stands there:
- **Bedroom:** at (-2.75, 2.10) the broom is in the way. The front barrel stands between the other two instead, so three still fit.
- **Living Room:** the second front barrel carries a box, and the two at the back carry the top one. So one of the back ones moves to the front, and the top one stands on the other. The same five barrels, and nothing falls when one runs off. Only two are free there, so a trio is a pair in this room.

**Not switched on:** the Storage and the Playroom corners are written down but off, and the Midnight Reading corner isn't written down yet. They wait for a test in their rooms, as your plan asks.

## How often

One roll per corner and run, the same again after a reload.

| 1,000 runs each | Just barrels | Pair | Trio | With spiders |
|---|---|---|---|---|
| Your plan | 20% | 60% | 20% | 80% |
| Bedroom, after a first win | 21.4% | 57.0% | 21.6% | 78.6% |
| Living Room, after a first win | 17.3% | 64.1% | 18.6% (stands as a pair) | 82.7% |

- Before the first win, every trio is a pair. The share with spiders stays the same.
- The defence you play (Calm, Defence I to III) plays no part.
- **How often a player meets one** also depends on whether the usual layout comes up at all. In 400 simulated runs it did in 26.5% (Living Room) and 10.3% (Bedroom). So about **1 run in 4** has a group with spiders. The single barrels came in about 1 run in 9.

## Try it

1. In Unity press Play and start a run on a test slot.
2. `Tools > 429 Game > Adventure > Spider Barrels > Force Pair (Play Mode)`. The next Living Room or Bedroom is then the usual one, with a pair.
3. The others: `Force Trio` (Bedroom), `Decoration Only`, `Show Corner Candidates` (coloured marks in the Scene view, with the reason when a place is no good).

**Switch:** `... > Spider Barrels > On or Off: Packs`. Off = the single barrels as before. `Off` = none at all.
**Numbers and places:** `Assets/Resources/Adventure Settings.asset`, part `Spider Barrels > Packs`.
**The Console** tells every step after `[Spider Barrel]`: the run, the room, what was rolled, what stands there, why a barrel was left out, who woke, and the most spiders out at once.

## What the tests showed

By script in the Editor. The player, the hands and the throws were scripted, and the player mostly stood still.

| Check | Living Room | Bedroom |
|---|---|---|
| Pair, just looked at | both run, one after the other | both run, one after the other |
| A trio really stands as three | (as a pair) | 11 of 12 times; once the third place was not free, so a pair |
| Trio | (stands as a pair) | all three run; the third waited 4 s while two spiders were out |
| Most rushing at once, most spiders out | 1, 2 | 1, 2 |
| First one broken before it runs | its spider falls out there, the other one still runs | the same |
| Two broken at the same instant | two spiders | two spiders |
| Three broken at the same instant | – | two spiders, never three |
| First one picked up | it never runs by itself; the partner does. Broken 6 s later, its spider still comes out | the same |
| Held in front of you | the partner bursts on it | the same |
| Thrown at its partner | the same | the partner bursts and lets its spider out, the thrown one stays whole |
| A hit while it rushes | it bursts after 0.80 m, its spider there | it bursts after 0.80 m, its spider there |
| Its spider vanishes | the partner still runs, nothing waits for it | the partner still runs |
| The room ends in the warning or in the rush | the barrel is an ordinary barrel again: seen, loose, can be picked up, upright | the same |
| The room ends with a spider out | the spider goes in a puff, no kill, no loot | the same |
| A pause in the menu | it stands still (0.000 m in 1.5 s), then goes on | the same |
| Seated, and from the left and the right | seated and right: both run. Far left: one runs, the other has no clear view of you and waits for the fight | seated and right: both run. Far left (2.7 m away): nothing runs from so near, and nothing knocks |
| A wall in between | nothing wakes while you can't see them | – |
| Nobody looked, the fight starts | both run, 1 s after the first bug is out | both run, as soon as the way is clear |
| The last bug of the room falls during a rush | it trips after 0.15 m and bursts at once, no spider; the partner stays a barrel, the room goes on | the same |
| The room's pumpkin breaks during a warning | the fight starts as always; that barrel still runs and bursts, then the partner. Never more than two spiders | the same |
| You die with one spider out and the second one warning | – | the pack ends with the room, 0 spiders and 0 errors after |
| Just barrels | nothing wakes, not even when one is broken | the same |
| A challenge room (Barrel Ambush, `living.barrels`) | no group, its own barrels start their ambush as before (the script can't play it to its end) | – |
| `Packs` switched off: the single barrel of before | twice no barrel stood free (its old rules, unchanged), so none | wakes 1 s into the fight, runs 4.2 m, its spider falls out |

**Clips** (Editor, a script plays): `Exports/Spider_Barrels/`: 1 Living Room pair, 2 Bedroom trio, 3 just barrels.

**Frame time** (Editor, this PC, one picture, not two as in a headset; the same rooms): 5.1 ms (Bedroom) and 5.5 ms (Living Room) while the barrels stay barrels, 5.2 and 5.8 ms while two or three run. The slowest 1% of frames: 6 to 8 ms without, 9 to 10 ms with. Two single hitches of 33 and 40 ms came once each, the first of them with no spider awake.

**Not checked:** anything in a headset, the frame rate on the Quest, and the coloured marks of `Show Corner Candidates` (they only show in the Scene view of an open Editor). In a headset, look at: whether you hear where the two knocks come from, whether a third of a second between two charges is enough to step aside standing and seated, and whether the top barrel in the Living Room is easy to reach.

## How it is made

- `Assets/Scripts/Adventure/SpiderBarrelDirector.Packs.cs`: the roll, the corner, who wakes, turns, clean-up. `SpiderBarrelDirector.cs` holds what both kinds share and the single barrels.
- `Assets/Scripts/Enemies/SpiderBarrelCharge.cs`: the warning, the rush and the crash as before, plus the short peek.
- Only `Assets/Prefabs/BedRoom/Wood_Barrel.prefab` is used. No scene was changed: the Bedroom's three are made as the room fills, and the Living Room's two are moved for that one run.
- One corner is one entry under `Packs > Corners`: on or off, the room, up to three places, and the room's own barrels to move. To switch on the Storage or the Playroom, tick `On` there, then try it with `Force Pair` in that room.

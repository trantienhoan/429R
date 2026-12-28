# Spider Barrels: what is built and what was measured

2026-12-26. Plan: [429-Spider-Barrels.md](../plan/game/429-Spider-Barrels.md). Barrel models: [Barrels/README.md](../plan/art/Furniture/Barrels/README.md).
Tested in the Unity Editor only. **Nothing here has been in a headset yet.**

**Since 2026-12-28 they come in groups:** [Spider barrel packs](429-spider-barrel-packs-progress.md). What stands below about where, how often and when they wake is the older rule with single barrels. It comes back when the packs are switched off.

## What the player meets

An ordinary barrel in the Bedroom or the Living Room shakes, a spider peeks out under it, stands up with the barrel on its back (0.95 s), then runs straight at the player once (4.5 m a second, 5.5 m at most). It bursts on the first thing it meets: the player, a fist, a weapon, a shield, a thrown thing, a bug, a wall, or nothing at all. One spider is left, dizzy for 1.8 s with a ring of stars, then it fights like any other spider.

## Where and how often

- Only the layouts `bedroom.stuffs` and `living.stuffs`. The other 13 layouts never have one (checked one by one), so the storage room, the whack barrels, the barrel layouts, the gates and the Back Road are left out.
- Its own roll for each run and room: 30% (over 20,000 seeds: Bedroom 30.1%, Living Room 30.7%). At most 2 a run and never two rooms in a row.
- **It is rare.** The two layouts come up in 16% (Bedroom) and 21% (Living Room) of 3,000 simulated runs, so with 30% a player meets one in about 1 run in 9. With `chance` at 1 it would be about 1 run in 3. More layouts would make it more common: a decision for the owner.
- Barrel used: `Assets/Prefabs/BedRoom/Wood_Barrel.prefab`. The Living Room has five of its own. The Bedroom has none, so it gets one in the corner, or one step further in when something lies there.
- It wakes only in a fair moment: the fight is on, the barrel is 3 to 6 m away and in view, the way is clear, nobody touched it.
- Spider: `Spider_Normal.prefab` with the look of the theme that is on (Everyday or Christmas).

## Switch

`Tools > 429 Game > Adventure > Spider Barrels`: Set Up, On, Off, Force The Next Room (Play Mode). It is **on** now. All numbers are in `Assets/Resources/Adventure Settings.asset`, part `spiderBarrels`. Off, the rooms are exactly as they were.

## How it is made

- `Assets/Scripts/Adventure/SpiderBarrelDirector.cs`: the roll, which barrel, when it may wake, clean-up.
- `Assets/Scripts/Enemies/SpiderBarrelCharge.cs`: tell, run and crash. `SpiderBarrelPuppet.cs`: the spider under the barrel.
- `Assets/Scripts/Enemies/SpiderBrain.BarrelCrash.cs`: the spider that comes out.
- Small hooks in `SpiderBrain.cs`, `SpiderBrain.Face.cs`, `BugFace.cs`, `KnightArmorHider.cs`, `BonusRound.cs`, `RoomSets.cs`, `AdventureSettings.cs`.
- The barrel breaks through its own damage script (`EnemyHitDamage`), so its pieces and candy come out once and as always. Its hit on the player goes through the event `Damage`, one light bite (6 to 9 health), so shield, guard and Toughness count.
- The spider belongs to nobody's wave: it is not in the count, does not hold up the boss, the exit or the next room, and is removed when the room is cleared, the player dies or the run is loaded again. It gives what one more ordinary spider gives.

## Measured

| Test | Result |
|---|---|
| 36 single cases (hit, dodge, wall, shield, bat, fist, thrown shoe, hit while it wakes, bug or box in the way, grabbed before and at the last moment, killed or hit while dizzy, last bug falling in each phase, leaving in each phase, pause in each phase, low frame rate) | all as planned: one break, one set of pieces, one spider, nothing left over |
| Tell / dizzy | 0.95 to 0.97 s / 1.80 to 1.85 s |
| First bite after the crash | 3.7 to 3.8 s |
| Living Room, off and on | both: 7 of 7 counted, one boss, the green path opens; with it on, the barrel's spider was still alive |
| Bedroom, off and on | both: 8 of 8 counted, one boss, the green path opens |
| The player dies from its hit | coin toss as always, nothing left over, the fight goes on |
| 12 in a row | the same number of objects, meshes, materials and sounds before and after |

A thrown thing that breaks the barrel can also knock the dizzy spider back.

## Still to see in a headset

Whether the wake-up is seen in time, whether stepping aside is comfortable, whether the hit feels fair, the sound and its place, the size of the spider under the barrel, and the frame rate on a Quest.

## Last checks (2026-12-26, in the Editor)

- The old barrel fights on the rooftop (Whack 6 and 7, retired from the road but still in the game) with the new barrels: 5 of 5 and 8 of 8 break one after another, their bees come out, then one big bee, then the chest.
- BARREL AMBUSH (Living Room): the heads pop out of the new barrels, 10 hits end it, the fight goes on.
- A main-game run by the bot from the start to the ending with Spider Barrels on: no errors. It rolled other layouts, so it met no Spider Barrel.
- The menu **Force The Next Room (Play Mode)** now also gives the room the layout that may have one (Editor only; `RoomSets.Commit`).
- The old free-play copies of Whack 6 and 7 stand 400 m away, where every bug is removed at once, so no bees come there. Nothing in the game leads to them any more.

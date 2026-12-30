# Dreamland: progress (resume from here)

Plan: `docs/429-Dreamland.md` (the user's, 2026-12-22: "implement EVERYTHING", phases in order, each tested before the next).
Rules kept: no scene edit needed, no PlayMaker YAML by hand, real saves never touched, tests only on profile `_claude_test`, nothing
committed or pushed by Claude, no haptics by default (user's rule), candy models/colours unchanged.

| Phase | State |
|---|---|
| 0 Trace the route | done 2026-12-22 |
| 1 Round trip + first pumpkin | built, Editor test passes |
| 2 Island, clouds, music, sky, whale | built, Editor test passes |
| 3 Physics playground | built, Editor test passes |
| 4 Cooking + creatures | built, Editor test passes |
| 5 Firework workshop | built, Editor test passes |
| 6 Cloud fishing | built, Editor test passes |
| 7 Integration, comfort, performance | built, Editor test passes; **headset and GPU part open** |

**Every test here ran in a hidden Editor with scripted hands. Nothing was tried in a headset, on a Quest, or with a real controller.**

## Phase 0: what was found
- Unity 6000.3.10f1, URP 17.3, XRI 3.3.1, OpenXR. One build scene: `Assets/Scenes/2 Game Scene.unity`. Theme now: Christmas.
- **Idle point for all three stories = GAMESTAGES `Stage 1 - The Start`.** First Meeting / Fairy Gone reach it once the Fairy's circle
  is entered; Fairy Free starts there. Before it (`Move to Fairy`) StoryDarkWalk rewrites light and hides particles, so no entrance
  then. A checkpoint resume skips the start rooftop: no entrance, resume unchanged.
- The run starts by `Pumpkin_0 && Bracer_Gear`, by `Cube_N && Gate_N`, or by the global event `next`. Dreamland uses none of them.
- **Dangers and how they're met:** the sky's FIREKILL sphere (75 m) -> `WorldEdgeHold.Hold/Release`; `FallOutOfWorld` (55 damage below
  y -4) -> off during a visit, own gentle recovery; the start pumpkin turns into a boss after 300 s ("Wait and Transform" FSM) ->
  paused during a visit (its wait starts over); Christmas snow, Sky Flyers, story hints -> paused; back road opens at head z < -20 ->
  the island sits at z >= 4; `CurrentlySpawnedStuffs` is cleared by the stages -> the island isn't under it.
- Throws raise `PlayerEvents.Thrown` (Steam THROWS stat); shop, wrist inventory and level menu open anywhere -> guarded by
  `DreamSession.IsAway`. No EXP, loot or damage reaches anything without EnemyHitDamage / Health FSMs, and island toys have none.
- **Placement decision:** island prefab loaded from Resources at (300, 0, 20) only for the visit, destroyed after it; the XR rig,
  hands, camera and listener are the game's own. The owner (`DreamSession`) makes itself when the scene loads, so there is nothing in
  the scene to save and Re-Dream starts clean.
- CloudSea429 is here: its texture is reusable, its script and shader aren't (tied to the rooms and combat).
- **Missing art/audio (stand-ins made in code, see the list at the end):** whale, rod, bobber, fish, old boot, rocket, records, dial,
  bell, mushrooms, trampoline, slingshot, launcher, baseball, soot creature, dishes; Christmas, piano and fire/rain music.
- Never use `Obito - Chua Xong.mp3` (looks like a commercial song).

### Baseline (hidden Editor on this PC, CPU only: no headset, no GPU time)
Rooftop idle, First Meeting: main thread median 3.29 ms, 95% 4.70 ms; GC median 7,538 B a frame (the game's own); physics 0.072 ms;
1,817 objects; 1 rig, 1 listener, 1 scene; far plane 40 m; 154 campaign fields compared before/after.
Gate routes: not replayed here (Dreamland touches none of their code); left to phase 7's regression.

**Availability is now Editor only** (user, 2026-12-22: until the headset check). Player builds have no entrance and no Fairy card. A built Quest or PC
test needs `Settings > Availability > Everyone` first; Play in the Editor with the headset on Link does not.

## Play it
- Start a run; on the start rooftop a pumpkin sleeps under a glowing moon at (-3.7, 0, -12.4), behind the start. Touch the moon (hand or ray).
  Since 2026-12-29 it's there only for a save that has finished a round at each of the three gates (won or lost; see "The way in is
  earned" below). Then it comes 1.5 s after the rooftop goes quiet and stays until the run starts, in all three stories. The free
  Fairy's board also has a Dreamland card.
- Home: the arch's moon behind the arrival spot, or the pause menu's **Return to Rooftop**.
- `Tools > 429 Game > Dreamland`: Build Or Refresh (adds only what's missing), Rebuild Every Station, Settings, Check References;
  in Play mode Go To Dreamland, Preview Whale, Reset Toys, Force Catch; Remove Dreamland.

## Where to tune
| What | Where |
|---|---|
| On / Editor only / off, **Require All Gates** (on), entrance spot, fades, caps (24 props, 6 friends, 3 rockets), paints, haptics (off), quiet effects, the Fairy's card | `Resources/Dreamland/Dreamland Settings` |
| Dishes | `Resources/Dreamland/Dream Recipes` |
| Catches and their weights | `Resources/Dreamland/Dream Catches` |
| Everything else (rod, pitching machine, trampoline, race, friends, whale, skies) | the component on its station in `Dreamland_Island.prefab` |

`Build Or Refresh` leaves stations that exist alone (hand moves stay). `Rebuild Every Station` replaces them.

## What was built
- **Runtime** `Assets/Scripts/Dreamland/` (namespace `Game.Dreamland`), **builders** in its `Editor/` folder, prefabs and settings in
  `Assets/Resources/Dreamland/`, meshes / materials / toys / sounds in `Assets/Dreamland/`, shaders in `Assets/Shader/Dreamland/`,
  the sound script `Exports/Dreamland/make_sounds.py`, the card picture `Resources/FairyBoard/Dreamland.png`.
- **Game files touched** (small guards: shut while `DreamSession.IsAway`): `PauseMenu.cs` (one extra button), `Shop.cs`, `LevelUpMenu.cs`,
  `Achievements.cs`, `WristInventoryUI.cs`; `StoryFairyBoard.cs` (the fifth card). No scene, FSM, enemy or candy asset was changed.

## Results by phase (hidden Editor, this PC)
| Phase | Checked |
|---|---|
| 1 | 7 visits by moon, menu and arch; refused while paused; a toy in the hand stays behind; put back off the edge with no damage; the game moving on brings the player home; campaign fields the same after each visit |
| 2 | records, sky dial, whale, campfire, petting; Re-Dream from the island starts clean |
| 3 | bottles, blocks, shooter, bat and pitching machine, trampoline, slingshot; reset |
| 4 | marshmallow raw / golden / burnt, 4 dishes, painting, spider fetch, race, boxer, ghost, baby boss |
| 5 | dip, cap, dock, light by lantern or torch, 3 in a row, calm mode (60 of 180 sparks), leaving mid-flight |
| 6 | flick and trigger cast, crank and trigger reel, all 7 catches, 3 nests with a swap, throwing back, dropping the rod in all 6 states, changing hands, leaving mid-reel |
| 7 | sleeping slime -> petted -> rainbow soup -> rainbow rocket; three stories; no gate and all gates bought; gates 1, 2, 3 and the main run each start after a visit with 0 errors; rapid exit; no Christmas snow present |

### Measured (CPU only; 160 fields compared, no GPU or headset time)
| Where | Main thread median / 95% | Physics | Objects |
|---|---|---|---|
| Rooftop before | 2.87 / 3.55 ms | 0.04 ms | 1,782 |
| Island idle | 3.64 / 4.66 ms | 0.15 ms | 3,042 |
| 47 things thrown at once | 3.89 / 4.96 ms | 0.16 ms | 3,219 |
| 3 bursts in snow, friends active | 3.92 / 5.09 ms | 0.18 ms | 3,095 |
| Pier, nests full | 3.89 / 4.82 ms | 0.13 ms | 3,067 |
| Rooftop after ten more visits | 2.91 / 3.51 ms | 0.04 ms | 1,788 |

Garbage: median 6,986 B a frame on the rooftop and on the island alike (the game's own). The whole island: 361 submeshes,
140,982 triangles, 26 materials, 6 lights, no shadow casters, 15 particle systems. Heaviest: the cloud sea (11,424), the twig nests
(9,160) and the race cockroaches (19,608 for all three). Fine for PC VR on paper; **for Quest it needs a real frame-time check first**.

### Bugs found by the tests and fixed
A held toy followed the player home; friends got stuck on each other; a stick rolled for ever; the caught slime could only be dipped on at
one point; catches had a home over the clouds; the paint discs were 23,808 triangles for 12 flat circles (now 192); a rooftop notice opening during the fade could have come along (now the trip is called off).

### Final re-run (after the last edit: phases 4 and 5; phases 1, 2, 3, 6, 7 just before it)
Phases 2, 4, 5 and 7's chain and load test: all pass. What was left red, and why:
- Phase 1: a candle in the hand came along. Only the test's forced grip does that: the real grip (XRI "State Change") can't take a thing again
  without a new press. The scripted petting there missed; the same petting passes in phase 2.
- Phases 1 and 7: `StartPumpkinTutorial` was added to the save: the rooftop's own tutorial page came up during the comparison.
- Phase 3: once the barrel ended 0.28 m from home after a reset (the last run; not explained further, the range's reset button puts it
  back). The scripted bat never hit a bottle with a pitched ball, so that one combination is unproven.
- Phase 6: one check on a chest in a nest: the test's own forced grip had taken it out. The slime's nest held for the whole run.

## The way in is earned (2026-12-29, owner's brief `plan/game/429-Dreamland-Unlock.md`)
- **Rule:** one round played to its own end in gate 1, 2 and 3, any order, over any number of runs. A loss counts. Leaving, DONE before the
  minute is over, and a picker don't.
- **Where:** `FreeGame.PlayedOut` (each of the eight games says when its round really ended), `FreePlay.Flow` (credits it at once),
  `FreePlayBests.FinishGate / GatesDone` (kept per slot in `FreePlay.json`, entry "gates played to the end", bits 1, 2, 4),
  `DreamSession.Locked` (the one question for the sleeper, the card, the moon and going in).
- **Why not the main save:** it's held shut while a gate's game runs. `FreePlay.json` is written at once and goes with the slot when that is deleted.
- **Old slots:** looked through once, by their gate records. The last game played there counts, even if it was stopped early.
- **Open for everybody again:** switch off Require All Gates in `Dreamland Settings`. What was played is kept.
- Editor-tested on the throwaway save, results in the brief. Not in a headset.

## Still open
1. **Headset pass** (nothing below is proven): both eyes, scale, comfort of the trampoline and slingshot, reach when seated (the marshmallow
   sticks and the torch stand lowest, 0.44 m), the flick cast's strength (`DreamRod` > Flick Speed 4.2), the crank with real hands, recentre.
2. **GPU and Quest frame times**: not measurable in a hidden Editor.
3. **Halloween theme**: not switched (it rewrites many prefabs); the island uses its own fixed looks, and a visit without the Christmas snow passed.
4. The gates and the main run were checked to start, not played to the end.
5. Steam: the THROWS stat doesn't count island throws, on purpose.

## Missing art and audio (stand-ins now)
- Made in code: whale, rod, bobber, pumpkin fish fins, old boot, firework bomb, rockets, records, dial, bell, trampoline, slingshot, pitching
  machine, soot creature, dishes. Swap = put your model in the station's child of the same name.
- Made by script and **not listened to**: two records (Christmas Evening, Quiet Piano), fire-and-rain, night loop, all small sounds (chimes, squeak,
  snore, reel, whale). Put a better file over the same name in `Assets/Dreamland/Sounds`.

## Undo
`Tools > 429 Game > Dreamland > Remove Dreamland` takes the built parts away; or set Availability to Off. The main save has no field for it. `FreePlay.json`
keeps one small entry a slot (the gates played), which does no harm without Dreamland.

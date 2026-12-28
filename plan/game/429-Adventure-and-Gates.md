> Reference copy • [Open current project source](../../docs/429-Adventure-and-Gates.md). If the files differ, use the current source.

# 429 • Shorter Adventure and three replayable gates

## Claude Code handoff

Implement the changes below in 429R. Start with the short campaign and one complete Free Play activity. Prove that both can return safely, then expand across the remaining stages. Work through P0–P3 in order. Keep P4 as a separate expansion backlog. Do not build a separate Arcade destination. The three gates are the arcade. Dreamland remains independent and optional.

**Player test** — A tired player can get from the Playroom to the final confrontation without another whacking session. A returning player can box for three minutes, rematch, then leave with the campaign untouched. A player who wants a longer challenge can still earn seed pieces through any gate and take them to the tree.

### How to work

- Check local instructions, git status, current branch, active scene, prefabs and theme. Reference inspected at 74c6b17f. Other work may be in progress. Never revert unrelated changes. Coordinate a single writer for the Unity scene, GAMESTAGES, saves and shared prefabs. Work on isolated code or tests while another session owns a shared asset.
- Check for existing replay, Dreamland, Face Workshop and special-stage improvements before adding parallel systems. Keep existing visuals and both holiday themes. Work in small reversible changes. Keep original routes available as developer fallbacks until replacements pass. Do not expose a second campaign mode just for testing.
- Create docs/429-flow-progress.md with phase, tests, files, previous vs new behavior, next action and remaining headset checks. Finish each pass with a playable build where possible. Continue independent work through missing hardware checks. Never mark unrun tests passed. No publishing or pushing.

## 1. Target experience and defaults

| Entry | Player promise | First tuning target |
|---|---|---|
| Adventure | Four rooms, meaningful choices, rest, tree and final boss | 12–18 active minutes, excluding elective games, intro, ending and voluntary rest |
| Gate 1 • Witch's Playground | Cook, throw, destroy or shoot | 90-second archery or a longer cooking challenge |
| Gate 2 • Boxing Club | Quick spar, low-pressure practice or workout | 1–3 minute quick bout or configurable rounds |
| Gate 3 • Snowball Valley | Snooker, bowling and running | Short sessions with immediate restart |
| Dreamland | Relax and explore | No timers, separate entry if installed |

Proposed defaults pending playtesting: preserve purchased gate unlocks for both modes, existing demo restrictions, slot progression, permanent upgrades and campaign death rules. Free Play is available through an unlocked gate without first beating the final boss. Existing direct rooftop Runner access remains. No gate purchase or campaign resume may be required twice. Avoid placing new booths on the Runner's south approach.

**Modes have different rules**

- Adventure follows the story. Keep core room rewards mandatory. Earned minigames are optional. Collect temporary powers. Keep one tree defence and one final boss.
- Gate Challenge preserves the existing gate game and combat stakes. After its main objective, offer the extra activity for bonus seed pieces or bank the base result. Skipping the extra pays zero extra pieces. Offer Return Home or Continue to Tree before any irreversible rooftop handoff. Explain risk before a lethal extra such as Shooting Slimes. Do not silently change the current penalty for failing a challenge.
- Free Play starts the selected activity directly, with no campaign gauntlet before or after. Provide Replay, Change Activity and Home at results, and an exit during play. Health, damage and scoring are local to the activity. Use harmless practice defaults. A runner catch ends the attempt locally. Practice does not grant campaign loot, seed pieces, XP, achievements, boosts or permanent stats. Separate local practice records by activity, difficulty and materially different assists.
- Return Home after a completed Challenge grants the normal earned permanent outcome once. Run-only seed pieces expire on Home. Show the exact number forfeited before confirming. No banking across runs. An abandoned Challenge earns no completion reward. Do not silently abandon an existing Adventure to launch Free Play. Offer a safe idle rooftop entry first. If supporting entry from a suspended slot, preserve its checkpoint exactly.

## 2. P0 • Trace dependencies and measure

- [ ] In Assets/Scenes/2 Game Scene.unity trace GAMESTAGES, the rooftop base and Lid Info FSMs, seed/chest prefabs, tree, enemy managers, gate completion listeners and boss trigger. Produce a table of each current state, side effects, completion signal and new owner. Use PlayMaker/Unity editor APIs and validate the active scene. Do not hand-edit serialized FSM arrays.
- [ ] Main route observed: Bonus Round PR → Rooftop_ON → Prepare_Whack_6 → Whack 6 → Just Wait → Prepare_Whack_7 → Whack 7 → Damage The Lid → Wait For the Punch → clean it → BOSS. Gate route Rooftop_ON PG also reaches Prepare_Whack_6. CP Rooftop returns through Rooftop_ON. Preserve activation, environment, cleanup, spawn anchors and checkpoint work independently from the fights. Check every BoolAnyTrue input, even unnamed references.
- [ ] Trace the Bee_Boss and Bee_Boss_PumpkinButt events, whack_6/7, Treasure_Chest_and_Seed_CULUA, Seed_Whack, The_Seed, Lid Damage, Roof_Start, SeedsIntoSoil, BOSSPUNCH and the existing cleanup. A state named Damage The Lid contains SetCheckpoint and Wait in the inspected scene. It does not by itself prove the lid received Damage. Never force BOSSPUNCH to bypass the tree.
- [ ] Review Scripts/Gates/GateExit.cs under Assets. Its automatic seed consumption, filling of Bracer_Gear, Chest_Gear, Head_Gear and Shield_Gear, plus The_Seed and player relocation, can start the finale before a new menu appears. Trace every caller, including timeout and fallback routes. Resolve the choice before starting that coroutine or setting any advance signal. No grenade, seed, falling player or auto-open can commit the other choice.
- [ ] Review Save/Checkpoints.cs, Save/SaveManager.cs, Menus/PauseMenu.cs, Steam/Achievements.cs, Steam/DemoBuild.cs, Story/StoryStart.cs, Story/StoryFairyBoard.cs, Paths/PathGate.cs and the gate purchase flow. Both portal countdown and Fairy card can initiate travel. Route both through the same selection once. Check demo restrictions before selection. Cancel clears transient gate intent, requires stepping off before re-entry and never toggles purchase flags.
- [ ] Record baseline using isolated profiles following Testing/Editor/PlayThroughBot.cs. Count stage seconds, real pauses, travel, valid strikes by hand, enemy peaks, optional time, damage, rewards and result. Log shortcuts separately. The December 17 report used god mode and ten shortcuts. Its 33.7 minutes and 2,183 punches are diagnostic only. A 75-second shortcut is not measured player difficulty.

## 3. P0 • Shorten the main run first

### Rooftop preparation replaces mandatory barrels

- [ ] Preserve the rooftop construction and all necessary non-barrel side effects. Route the main entrance, gate continuation and resume through one quiet preparation state. Keep both barrel prefabs, their existing FSMs and their original rewards available for controlled reuse. Never spawn their bees, timers or arena triggers on the short route.
- [ ] Record the reward that Whack 6 actually supplies. Move an indispensable item to the preparation pedestal once. Keep optional loot with optional play. Replace Whack 7's final-seed handoff with the existing seed interaction on the pedestal. Explicitly verify whether each seed is visual, a gear flag, or a counted tree piece. Preserve the original no-extra count and tree health per route, without adding a second seed on gate return.
- [ ] Let the player lower their arms. Show assembled pieces, expected tree strength, Get a Rest and Plant Seed. No auto-start. When the player deliberately plants, play the existing seed flight, start tree defence once, then allow the actual boss trigger. Make the final item recoverable when dropped. Keep the existing pause and comfort behavior.
- [ ] Compare the effective piece count immediately before SeedsIntoSoil consumes it. Its GatePieces override and BonusPieces are transient. SeedTreeHealth currently uses five as baseline and 20% per extra or missing piece by default. Check actual prefabs. Verify ordinary Adventure, secret-room bonus, every gate difficulty and skipped/failed extras. Do not hard-code every path to five.

### Checkpoints and the two choices

- [ ] Keep CP Rooftop resumable before planting. CP Boss currently blocks Get a Rest. Enter it only at the intended point of no return. Preserve the existing no-resume boss policy and tell the player before planting. Avoid writing CP Boss for a practice game or Home. Legacy CP Rooftop saves must work even without newly stored run data.
- [ ] Add backward-compatible per-slot run fields where needed: run ID, route, current room, committed variant/choice IDs, powers, pending offers, settled rewards, rooftop readiness and an unconsumed seed summary. Use stable IDs. Restore before checkpoint entry actions and never restore both a stored total and its component bonus twice. Handle old saves, missing IDs, reset, win, Re-Dream, failed revives and profile switching. Keep permanent data separate.
- [ ] Persist the choice and reward changes together through the existing save path. Test closing the game during each offer, after claiming, during fade and after loading. Bonus Round BR and PR currently set checkpoints alongside PlayBonusRound. Bonus Round LR follows a different path. Do not lose an offer on quit or let a player claim twice. Use one per-run reward key per encounter. Guard double taps and overlapping callbacks.

### Energy and pacing

- [ ] Keep clearing every enemy before the Yellow Seed as the house bonus qualification. At Totem Tower, Sparring and Whack-a-Pumpkin offer Play or Take a Small Reward. Show the reward before selection. Start at roughly one quarter of a typical successful payout, tuned separately per game. Never give both, never grant a completion achievement for skipping. Keep the same core power offer on either path. Guard the next state's cleanup even when no bonus arena was created.
- [ ] Review health consequences of earned bonuses. Trial local damage for sparring without changing Gate 2 Challenge. Keep earned candy and normal campaign progression. Avoid accidental healing or duplicated buffs.
- [ ] Preserve the first magical journey. On repeat runs test direct green paths without the deliberate minimum-distance detour. Inspect Story/GreenPath.cs and its callers. Keep guidance, voice cues, navigation validity, teleport option and arrival events. Never auto-move the headset.
- [ ] After Bedroom offer an untimed Fairy rest stop. First reuse a quiet existing floor with no threats. Offer healing once per run, then Continue or Get a Rest. Put the earned Bedroom bonus option here if it avoids a second menu. Preserve CP LivingRoom. Add a campfire, white clouds and merchant only after the flow works. Do not require Dreamland assets.

**First gate for release** — Finish the four-room path with every bonus skipped, then all earned and played. Confirm neither barrel fight ran, both choices actually exited, the tree starts once, boss can be defeated, and victory returns to a clean rooftop. Compare active minutes and reported fatigue before adding more encounters.

## 4. P0–P1 • Give each gate a Challenge and Free Play entrance

### Prove one vertical slice first

- [ ] Use one lightweight mode picker at unlocked gates. Put a physical representative item next to each choice, with a short label, expected time and whether campaign rewards count. Support near touch and ray, either hand, seated use, and cancel. Reuse the existing XR rig, listener and fade. Never auto-start a gate on the same click used to enter the menu.
- [ ] Start with Gate 2 Quick Fight. Inspect Gates/BoxingGate.cs, Bonus/PumpkinBoxer.cs, Bonus/SparringRound.cs and any existing practice controller. Run one opponent, one 28-second round, local hits and K.O., then Rematch, Activities or Home. Bypass the five fighters and Super Man, bridge, seeds, GateExit and boss. Preserve ordinary sparring, block, parry, dodge, haptics and AI.
- [ ] Set the activity context before activating any gameplay prefab. Use one controller owning entering, playing, result and leaving. Cancel stale events and coroutines by session ID. Free Play must never set Gate_N just to reuse its scene, issue a campaign kill, dispatch achievement events, spawn campaign candy or touch a checkpoint. Suppress effects at the producer. The save system can write on pause or quit, so snapshot-and-revert is insufficient. Keep real preferences such as audio volume functional.
- [ ] On exit resolve both hands, held equipment, spawners, projectiles, enemies, pools, temporary listeners, effects, ambient loops, lighting, screen tint, locomotion restrictions and stat overrides. Restore the rig at a safe marker outside trigger zones. Never delete arbitrary objects from the live stage. Handle forced exit during countdown, defeat, pause, results and scene unload. A quit during practice opens the normal campaign slot next time.
- [ ] After ten quick rematches and exits compare health, gear, level, buffs, coins, checkpoint, purchases, seeds, achievements, inventory and original records. Validate no new campaign events during the session, including pause and quit. Test a normal paid gate challenge immediately afterwards. Only then expand.

### Roll out existing activities

| Gate | Challenge route to preserve | Independent Free Play activities |
|---|---|---|
| 1 • Witch's Playground | Cook & Defend → optional Shooting Slimes | Cooking, Shooting Slimes, Whack-a-Pumpkin, barrel variants 6/7 and Paint Bees if its older prefab passes validation |
| 2 • Boxing Club | Boxing gauntlet → optional Snowman Bridge | Quick Fight, configurable Sparring, Totem Tower, Snowman Bridge and Draw Your Opponent if installed |
| 3 • Snowball Valley | Ball Valley → optional Snowball Bowling | Classic Ball Valley, peaceful snooker, bowling and Back Road Runner |

- [ ] For Gate 1 check PlayGround/PlayGroundGame, CauldronDefence, Bonus/ShootingSlimesStage and the actual pot-break hook. Do not revive obsolete SpecialStage3Trigger routes. Direct archery must have no live pot, delayed gate seed or yard relocation. Barrel game endpoints must use local win conditions instead of writing whack_6 or whack_7. Keep the mallet game distinct from the barrels.
- [ ] For Gate 2 check difficulty-specific earnings and bridge timeout. Inspect Bonus/DarumaStage for fall damage, reset, teleport restrictions and exit. Disable lethal falls only in practice. Verify the bridge cannot leave the player stranded on its distant platform.
- [ ] For Gate 3 inspect BallValley/BallValleyGate, Bowling/BowlingStage and Runner/BackRoadRunner. Bypass forced death and campaign restart on practice catch or valley collapse. Preserve the normal rooftop Runner entrance. Stop existing runner, valley and bowling score events from contaminating practice records or Steam tracking.
- [ ] For every completed Challenge record the actual source gate before destroying it. Steam/Achievements.OnGateWon currently identifies the live stage on exit. Preserve its existing award and stat semantics even when Home bypasses GateExit. Do not invoke it twice on Continue. Verify quitting an unfinished gate, skipping a bonus, a legitimate zero-piece timeout and winning an extra. Avoid a second gear grant or stage spawn.
- [ ] Verify all three paths after the shared rooftop refactor. A gate holding The_Seed already must not receive another one. Account for GearGuard, auto-eat, the delayed Lid event, fade timing and tree placement. No black-screen wait for a missing tree before the player has chosen Plant. Preserve Gate 2's existing difficulty override and Gate 3's lane multiplier.

## 5. P1–P2 • Make each Adventure run different

**Preserve the four room identities.** Reuse the existing authored room kits and hats first. Each chosen encounter has a layout, objective, threat mix, fatigue rating, duration target and a compatible exit. Choose one substantial difference per encounter. Replace part of the current work rather than extending the wave count.

| Room | First new variant | Second new variant | Constraint |
|---|---|---|---|
| Storage | Box Mountain, a short search through a bounded pile | Barrel Surprise, one short pop-up sequence replacing part of the fight | Keep a safe first room and a reachable early weapon |
| Bedroom | Pillow Fight, knock targets down with throwable pillows | The Imposter, three decoys with one directional laugh and a visual clue | Keep the chained-door secret room reachable and clean it up |
| Living Room | The Giant, one telegraphed elite replacing the swarm | Barrel Ambush, an optional shortened Whack 7 with one bee wave | No repeated boss spawns or extra rooftop seed |
| Playroom | Toy Fortress, break marked supports to reveal the target | Paint Panic, color matching with a reduced follow-up fight | Both existing branches currently reach Jenga. The new routes must actually bypass it |

- [ ] Start with one variant per room, then the second. Inspect RoomKit, SkullReveal, PumpkinRoomFill, SecretRoom, StagePumpkinRescue, StoryBossEscape, existing enemy managers and GAMESTAGES' objective signals. Preserve story timing, room seed, Green Path, bonus qualification and safe failure recovery. A variant with no ordinary swarm needs an explicit equivalent success condition. Never auto-award a bonus because zero enemies spawned.
- [ ] Offer two hats with a large icon, plain reward, risk and activity preview before Rooms 2 and 3. Integrate into existing hat decisions. No repeated menu for the same choice. Room 1 teaches the basics, Room 4 gets a compatible finale. Keep both choices valid under current unlocks, theme and demo. Provide a safe authored fallback when options are scarce.
- [ ] Use a seeded selection independent of combat randomness. Save pending offers and committed IDs. Prefer fresh variants across runs, avoid back-to-back heavy activity and avoid both barrel encounters in one run. Include at least one lighter room. Validate reach, GPU/physics budget, NavMesh, fall edges, secret-room overlaps, pooled state and room teardown. Simulate 100 seeds with rest/reload and print invalid or repeated combinations.
- [ ] Offer one of three magical candies after rooms 1–3. Show an icon, short effect and hand preview. Consume once, persist through a legitimate resume, clear on run end. Keep run powers separate from permanent level stats and timed PlayerBuffs. Respect SpecialStageStats and suspend powers in score-sensitive bonuses and practice. Avoid duplicate event subscriptions after reload.
- [ ] Start with six tunable powers: chain lightning to one nearby target, freeze after repeated hits, heavier knockback on ordinary bugs, one-hit bubble on cooldown, candy magnet and increased candy healing. Guard against recursive procs, boss stunlock, physics launches and reward duplication. Keep buffs useful for both hands. Reuse existing effects. Test same-seed replay before adding combinations.
- [ ] Tune towards Storage 1–2 min, Bedroom 2–3, Living Room 2–3, Playroom 2–3, tree 1–2 and boss 2–3. Include travel and normal decisions in the active-run measurement. Shorten repeated waits, redundant waves and cleanup delays before lowering difficulty. If a player still reaches the boss tired, compare a three-room test route only after verifying missing seed, gear and checkpoint implications.

## 6. P2–P3 • Improve repeat visits

- [ ] Gate 1: add a passive endless archery range with stationary, moving and flying targets and an endless toggle. Reuse the bow. Add a moving-target gallery with pumpkins, bottles, ghosts and a Fairy to avoid. Add kitchen ingredient toss and a resettable destruction yard with a hard prop cap. Keep explosives harmless to the player in practice.
- [ ] Gate 2: offer Just Punch, Quick Fight and Workout. Provide optional opponent, passive/defensive/aggressive behavior, difficulty, 1/3/5/endless rounds, 30/60/90-second rounds and 10/20/30-second breaks. Default to local scoring and no campaign damage. Add the reactive laughing punching bag with hand-specific hit counts, combos, best speed and a clearly labeled game score. Never imply calibrated force or encourage maximal swings. Use custom faces only if available.
- [ ] Gate 3: Peaceful Snooker stops bots, shrink, damage and forced endings. Balls settle until struck. Reuse pockets with manual reset and optional hammer or cue. Preserve separate Classic rules. Support solo bowling and easy restart. Verify relaxed play can idle without penalty.
- [ ] Add local bests, medals and replay prompts. Key results by mode, settings and assists. Free Play trophies are cosmetic. Keep them separate from campaign inventory and Steam achievements. Include an accessible exit and personal best near each activity.
- [ ] After direct replay proves stable, replace the simple picker surroundings with compact physical lobbies. Gate 1 gets a shooting carnival, Gate 2 a boxing gym with bell and training corner, Gate 3 a sports lodge. Load only the chosen activity. Allow one clear gesture to replay a favorite. A physical trophy shelf can display earned medals. Do not require walking across a lobby between attempts.

## 7. P4 • Later experiments, outside the first release

Test one at a time. Gate 1 can add chain-reaction archery and alternate gallery weapons. Gate 2 can add training pads and survival boxing. Gate 3 can add Last Ball Standing, Crazy Physics, Time Attack, giant golf and sandbox rules. Expand Adventure with haunted furniture, giant bedroom, moving decoys and pinball. Try ice plus heavy shatter or floating lightning only when basic powers are stable. Keep Steam leaderboard changes separate.

## 8. Acceptance and handoff

| Test | Required result |
|---|---|
| Fresh, returning, boss-beaten, old rooftop save and demo | Valid choices, same purchases, no access bypass or stranded checkpoint |
| Main with skips, all bonuses, mixed choices and failed qualification | No required barrels, one correct reward per offer, tree and boss once |
| Each gate via portal and available Fairy card | Same picker, cancel works, no double trigger, all unlocked routes remain usable |
| Gate main win × skip/lose/win extra × Home/Continue where legal | Correct base and bonus pieces, awards once, no gate state leaking into next run |
| Quit or pause during offer, save, fade, planting, bonus and practice | No lost or duplicated rewards, no boss checkpoint before planting, no overwritten campaign |
| Repeated practice, activity switching, tracking loss and early exit | No stuck grabs, lingering AI, duplicated audio, invalid teleport or progress leakage |
| Both themes, seated/standing, either hand, teleport and arm swing | Visible reachable controls, readable icons, comfortable fade, no required extreme reach |

Use Steam-disabled isolated tests for award routing. Inspect the bot's existing shortcuts and disable them for acceptance runs. A route requiring a forced state is a failure. Report first blocked state, missing signal and reproduction. Compare CPU/GPU frame times, missed frames, memory, collider counts and GC allocations before/after ten repeats. Keep loaded rooms and simultaneous enemies bounded. Never accept a profiler result based on triangle count alone.

**Headset decision** — First compare original vs short route on separate rested sessions with the same equipment and comparable rooms. Record time, optional minutes, physical effort from 1–5 after each room, pre-boss effort, unwanted stops and willingness to replay. Stop on discomfort. Aim for pre-boss effort at most 3/5 and a voluntary second activity. Validate with new and returning players before treating 12–18 minutes as balanced. Next test the two-hat choice and ask players to predict the consequence before lifting one.

Deliver a short summary per phase with changed files, Unity setup, tested cases, remaining risks, tuning controls and rollback. Do not call the release ready until Adventure, all three gate continuations and independent exits have been tested. Where tests are unavailable leave explicit follow-up instructions.

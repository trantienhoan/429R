> Reference copy • [Open current project source](../../docs/429-Special-Stages.md). If the files differ, use the current source.

# 429 • Special stage improvements
## Implementation brief for Claude Code

Work in the local 429R Unity project. Implement the seven existing stage improvements in small, reversible passes. Begin with the baseline and P0. Continue through P1 and the P2 replay tools. P3 is a follow-up design for a separate Arcade destination. Keep it out of the campaign build until replay isolation is demonstrated. Do not add an eighth challenge during this pass.

### Working rules

- Read local project instructions and check the working tree. Preserve unrelated edits. Reference reviewed on GitHub at 74c6b17f. Local serialized settings and active routes take precedence. Check Assets/NOTES_Next_Time.md and Exports/Special_Stages for context. Older notes describe superseded routes and settings.
- Track each checklist item, changed paths, test evidence, headset checks pending and next step in docs/429-special-stages-progress.md. Continue from there on later sessions. Keep summaries short. No automatic publish or push.
- Use existing components, event hooks, XR interactions, pools and Inspector tuning. Change the active prefab or settings asset where serialized values override code. Preserve prefab GUIDs and references. Do not mass-rebuild stages or hand-edit PlayMaker YAML. In particular, verify the Whack setup menu before using it, as an older version rebuilds a different hole layout.
- Treat proposed values as experiments. Preserve the current tuning as a rollback preset. Keep rules consistent in Christmas and Halloween. Never use real save slots for tests. Follow Testing/Editor/PlayThroughBot.cs and its isolated test folder. Paths below are relative to Assets/Scripts unless otherwise noted.

## 0 • Establish the baseline

- [ ] Trace the actual routes from GAMESTAGES, Assets/PlayMaker Custom Actions/Bonus/PlayBonusRound.cs and gate prefabs. Record eligibility, timers, difficulty, health rules, rewards and exit for each. Bedroom → Totem Tower, Living Room → Sparring, Playroom → Whack. The starting rooftop's south road starts Runner. Gate 1 cauldron → Shooting Slimes, Gate 2 boxing → Snowman Bridge, Gate 3 Ball Valley → Snowball Bowling. Do not restore old Paint Bees or Daruma routes by accident.
- [ ] Verify the three house rounds still require clearing all enemies before taking the Yellow Seed. Retain the existing earned-bonus card. Record which stages use Level/SpecialStageStats.cs. Check restoration on success, timeout, abort, scene reload and death where applicable. Leave gate-specific survival rules intact.
- [ ] Capture one baseline per stage using existing editor tools where available. Log stage, theme, difficulty, time, action counts, rewards, damage and exit in development builds only. Check normal entry as well as forced tests. Mark missing Unity or headset evidence explicitly. Never treat bot results as human difficulty ratings.

## P0 • First playable improvements

### 1. Totem Tower — reward precision

- [ ] Inspect Bonus/BonusRound.cs, Bonus/NestingPumpkin.cs, Combat/Fist.cs and Assets/Prefabs/Bases/Bonus_Round.prefab. Confirm current clock and per-floor bonus. The notes report 235 punches in about 32 seconds before the timer change. Measure distinct strokes using the existing stroke ID logic. OnPunchLanded records score, so trace actual damage before applying bonuses.
- [ ] Prototype one visible weak patch on the active bottom floor. Make it reachable from the front at seated and standing height. Start with 2× damage on the patch. Let ordinary punches still work. Give a crisp crack and brief visual response. Never award damage twice from one stroke or change global fist damage.
- [ ] After a floor lands, briefly brighten the patch for 0.7 seconds. A precise hit during that window earns a stronger single hit, capped at 3× total. Ignore contacts while floors are dropping. No need for harder physical swings. Keep the one-hit hat, candy payout and leaderboard counting intact.
- [ ] Test regular punches against aimed punches with the same rhythm. Target 25–40% fewer strokes for accurate play, with no extra payout per floor. Confirm left and right hands, last-floor transition, timeout, hat and paused landing. Compare before changing the timer again.
- Later polish if readable: six floor reactions in order — normal, slowly moving patch, peekaboo hands, small visual hop, inflating cheeks, nervous laugh. Keep a reachable target. Try an armor crack on three perfect jabs only if the basic timing bonus still needs depth.

### 2. Shooting Slimes — interrupt the spit

- [ ] Inspect Bonus/ShootingSlimesStage.cs, Bonus/GiantSlime.cs, the actual Magic Bow projectile and Enemies/SlimeBomber.cs. Spit currently calls the giant animation and creates a bomber together. Split only this stage's sequence into tell → interrupt window → release. Do not change shared giant behavior in other modes.
- [ ] Start with a 1.0 s visible mouth opening on Easy and 0.7 s on Hard. Use puffed cheeks, mouth glow and an inhale. A valid player arrow through the opening cancels that pending bomber once. The giant gulps, puffs up and burps candy-shaped confetti. Delay its next attack by 2 seconds. Give feedback even with sound off. An ordinary miss fires the original shot.
- [ ] Give each giant its own pending state. Reserve capacity before telling, recheck the active projectile cap at release, and cancel pending shots on cleanup. Pause during menus and player-down states. Preserve the 90-second round, existing giant arrivals, bow choices, deaths and seed payouts. Verify with two giants winding up together. No delayed shots after the victory screen.
- [ ] Record interrupts, hits on player, shots and idle survival. Compare standing still, defensive punching and active archery. Run Gate 1 end to end. The recorded bot once teleported out during the transition. Fix the test's stuck detection for that transfer if reproduced.
- Later polish: a punched bomber can interrupt a giant under the same rules. Try a final coordinated volley within the existing cap. Avoid simultaneous unavoidable face hits.

### 3. Snowball Bowling — shorten downtime

- [ ] Inspect BallValley/BallValleyGate.cs BonusBowling, Bowling/BowlingStage.cs and PlayGround/BowlingRollAssist.cs. Check actual serialized round times and rack count per lane. Compare the existing preset against 45/55/60 seconds. Start with the gate bonus only. Measure time from black-ball defeat to return, including lane pick, setup and rewards.
- [ ] Verify that the required racks can physically spawn, reset and clear at a reasonable pace on each lane count. If Hard is too tight, reduce rack workload or relax its cap. Preserve three scored rounds, pieces per win × lanes and zero extra pieces for a lost round. Never deduct previously earned pieces.
- [ ] Test straight, slightly off-center and intentional wide throws with current assist, reduced assist and no assist. Keep the chosen lane. Avoid abrupt correction or cross-lane snaps. Compare hit rate and player sense of control. Keep original timing selectable until a headset comparison.
- Later polish: first introduce a split ball, then a bomb ball. A single throw owns all child contacts. Resolve each rack and reward once. Restrict blasts to pins. Moving pins, a giant final pin, magnet, fire and ghost balls are optional experiments after pacing works.

## P1 • Four focused passes

### 4. Pumpkin Sparring — teach the counter

- [ ] Inspect Bonus/PumpkinBoxer.cs and Bonus/SparringRound.cs. Timed parry, haptics, a guard opening and distinct difficulty styles already exist. On Outcome.Parried, make the existing opening visible with a sharp sound, a small glove spark and a surprised face lasting only while vulnerable. Preserve ordinary blocks and dodge-only haymakers. Do not stack another multiplier.
- [ ] Demonstrate one slow jab on Easy. Try a glove touch before the bell and a hat adjustment after a knockdown. Retain the bow and early K.O. Track counters after parries, K.O. times, exit health and zero-payout rounds. The recorded Hard and Expert bot results used different outcomes from ordinary punches. Test skilled defense before nerfing Expert. Compare a small participation floor for completed rounds only in a separate tuning preset. Keep current live rewards by default.

### 5. Whack — make both hands matter

- [ ] In Bonus/WhackRound.cs OnWhacked, pair two different valid heads hit by opposite mallets within 0.18 s. Consume each hit once. Award a single celebratory double chime and paired star burst. Start with one extra candy per pair outside frenzy. Preserve combo and score rules. No pairing across pauses, restarts, penalties or identical heads.
- [ ] Test a final five-second reward-only burst using the existing gold frenzy system. Trigger once per run. Stop time-extending heads during the finale. Resolve overlap with existing frenzy without stacking rewards. Compare total candy against baseline before enabling by default.
- [ ] Make coal unmistakable against dark holes using a bright jagged rim and distinctive face. Retain the comic knock-away. Test removing the candy deduction while keeping combo loss. WhackHammer already returns to its post. Highlight that post and let the player retrieve it easily. Test both mallets lost, stool and floor reach, seated reach and a second round. No forced hand attachment.

### 6. Snowman Bridge — make a catch understandable

- [ ] Inspect Bonus/DarumaStage.cs and Gates/BoxingGate.cs. Keep the current turn grace and resume grace as baseline. Log the first movement source that trips a catch. Show a brief hand, head or foot icon explaining why. Pair the stop cue with a clear visual change and sound. Never punish a fake-out.
- [ ] During tracking loss suspend movement judgments, then rebase poses on tracking recovery, recenter or pause return. Verify normal tremor and small adjustments, deliberate movement and walking. Test start platform, halfway, final step and timeout. Keep catches from sticking. Test a halfway restart only as a separate preset. Preserve the existing reward and gate exit.
- [ ] Add a short racer gag during a safe movement interval, such as a confident slime overtaking the player and freezing in a ridiculous pose. No blocking the path or masking the stop cue.

### 7. Back Road Runner — vary the run without increasing discomfort

- [ ] Inspect Runner/BackRoadRunner.cs and its road, sky, obstacle and score helpers. First prototype a short candy magnet and a one-collision Fairy Shield. Use obvious expiry cues. Prevent double collection and consecutive collision spam. Clear effects on death, restart and exit. Keep ordinary runs comparable by separating modified records if scoring changes materially.
- [ ] Reuse pooled roadside sections to vary scenery at 100, 250, 500 and 1,000 m. Progress from pumpkin road to forest, candy village, clouds and giant pumpkin country, then remix. Avoid camera motion, moving horizons and surprise acceleration. Add a chasing pumpkin stumble sound and a visible shadow gag without making players turn around.
- Later experiments: giant fists, obstacle slow motion and ghost. Test one at a time. Keep an unmodified run available.

## P2 • Replay without campaign side effects

- [ ] Start with editor-only direct replay for one house round and one gate bonus. Trace ownership of scene objects, player stats, FSMs, music, teleport restrictions and stage disposal. Reuse the project's test profile. If a stage requires story state, supply a scoped adapter rather than forging completion flags.
- [ ] Add the remaining five. Provide start, restart, exit and difficulty selection where supported. Use separate practice results. Suppress writes to campaign inventory, EXP, unlocks, achievements, leaderboards, seeds and checkpoints throughout practice, including pause and quit. Do not save and roll back a real slot. Recover from abandoning a run while holding a prop.
- [ ] Repeat entry, early exit, completion and restart ten times. Compare profile fields and active object counts. Check one listener, one rig, no extra hands, stuck movement, lingering music, pending spawns or hit callbacks. Fail closed if a practice stage cannot be isolated.

## P3 • Arcade design after replay passes

Use one optional rooftop entrance distinct from the three campaign gates. First present seven physical booth cards with the stage image, one action, difficulty if supported, personal best and immediate retry. Expand to a small carnival only after the compact selector is working. Keep original campaign discovery intact. Suggested default is to unlock a booth after its first encounter, with Runner open immediately. Preserve existing saves. Avoid writing a new unlock schema until migration is tested. Paint Bees is a possible later eighth booth. Leave Steam leaderboards, trophies and additional modes for a separate release.

## Verification and handoff

Test the current preset and one changed preset at a time on the same headset and refresh setting. Alternate the order across players. Use the same difficulty for comparisons. Have a first-time player try without coaching, then replay. Ask what caused their last miss and whether they want another round.

| Stage | Record | Main decision |
|---|---|---|
| Tower | Unique punches per floor, clear time, arm fatigue 1–5 | Does accuracy save effort? |
| Slimes | Interrupts, face hits, idle vs active survival | Can the player explain the mouth cue? |
| Bowling | Whole bonus duration, attempts per rack, wins by lane count | Can a player finish without rushing every throw? |
| Sparring | Parries followed by counters, payout, exit health | Can the player identify the opening? |
| Whack | Pairs, time without mallets, candy total | Is recovery obvious and payout controlled? |
| Bridge | Catch reason, false catches, restart time | Does the player agree with the call? |
| Runner | Distance, comfort, pickup clarity, frame spikes | Will the player voluntarily retry? |

- [ ] Measure CPU/GPU frame time, dropped frames and GC allocations in the busiest moments. Compare both eyes, seated/standing reach, left/right hand use, softer movements, pause and tracking recovery. No new camera shake or forced viewpoint rotation. Keep pooled effects bounded.
- [ ] Run the existing main and gates-only bot checks plus targeted tests for all seven stages. Check house bonus earned and skipped, gate seed totals, real win and timeout, equipment and stat restoration, save/reload and both themes. Distinguish code review, editor execution and headset validation.
- [ ] At each phase report files changed, how to reproduce, baseline vs candidate results, pending headset checks, tuning controls and rollback. Continue independent work if Unity or hardware is unavailable. Never describe untested settings as balanced. Keep speculative experiments disabled until evaluated.

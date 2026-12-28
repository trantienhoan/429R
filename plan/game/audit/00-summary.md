> Reference copy • [Open current project source](../../../docs/audit/00-summary.md). If the files differ, use the current source.

# 429 – Four Twenty Knight: audit summary (2026-12-22)

This is an audit only; no game files were changed. The details are in `01-game-overview.md`, `02-gameplay-audit.md`,
`03-technical-audit.md` and `04-improvement-backlog.md`.

The audit is based on code, settings, scene and prefab data, and the project's own bot reports. **No headset play and
no profiling were done for it.** Since 2026-12-05 nothing at all has been tested in a headset.

## Current identity

- **What it is:** a physical, slapstick VR brawler in a dream-house. It runs on Unity 6000.3.10f1 with XRI 3.3.1 and
  PlayMaker.
- **Platforms:** it ships on **both PC VR (Steam) and Quest (Android)**, not PC only. The code tunes for Quest
  throughout.
- **Theme:** currently the Christmas edition (snowmen and snow bugs); the original is Halloween.
- **Story:** you are the Knight, freeing the Fairy from the Pumpkin boss.
- **Structure:** one scene and one PlayMaker flow, GAMESTAGES (123 states). A run goes start rooftop → storage, bedroom,
  living room and playroom → rooftop barrel fights → defend the Pumpkin Tree → the final boss → the Fairy ending → a new
  run.
  - It is a roguelite loop: level, EXP and items are kept between runs. Wraps, gloves and armor are lost on death.
  - Three post-game gates (Defend the Cauldron, Boxing, Ball Valley) each have a bonus stage, and each feeds the same
    finale.
  - 14 playable modes in total.
- **Tone:** cheeky, and hard on purpose.

## Strongest existing mechanics

1. **One fair damage rule for everything.** Swing speed grades a hit as normal, hard or smash. Walking or turning can
   never count as a swing. Every hitter has a 0.3 s cooldown.
2. **Readable enemies.** All bugs share one brain: wind-ups with the aim locked (so stepping back works), an attack queue,
   and blocking with any held object.
3. **Signature VR moments:** slapping a face-clinging roach off, flying punches, Hot Hands, and bottles you shake into
   grenades.
4. **Layered hit feedback:** the enemy freezes (never the view), with a red blink, a cartoon splash and stun stars.
5. **Long-term hooks:** 21 levels with visible unlocks, the shop, legendary gear, leaderboards, a boss that grows with
   every win, and gates bought with seeds.
6. **Solid engineering habits:** atomic saves with `.bak` copies, an enemy cap, a VFX pool, and a play-through bot.

## 10 most important improvement opportunities

1. **FTUE-01: the first run had no gloves (BUILT 2026-12-22).** A new save hides the Knight, who carries them, so fists
   only tapped for 1. Now the Fairy leaves a pair. Needs a headset check.
2. **DEATH-01: a death restarted the whole run (BUILT 2026-12-22).** A game over now goes back to the last checkpoint
   with the coins refilled.
3. **HEAD-01: none of the work from the last 17 days has been tested in a headset.** That includes all the Christmas
   content, the gates and the bonus stages. A recorded checklist pass is the single biggest unknown.
4. **COMF-01: there is no smooth-turn option.** The toggle exists only in the start scene, which doesn't ship.
5. **FLOW-01: a room's grown laughing pumpkin can trigger the ending.** If it isn't caught it becomes a real boss after
   360 s. Killing it skips to the ending. Decided: a secret win, now told on a card (BUILT 2026-12-22).
6. **CLAR-01, CLAR-02, CLAR-03: players can't see:**
   - what they keep or lose on death;
   - how many enemies are left (the bot needed shortcuts for 6 stages);
   - the rule that earns a bonus round.
7. **COMF-02: forced motion and things flying at your face have never had a comfort check.** That covers launches,
   knock-offs, stomp throws, view flinch, box bombs, slime bombers and the web on the view. Consider one "gentle motion"
   option.
8. **COMBAT-01 and COMBAT-02: hits that should land may not.**
   - Thrown objects are Discrete and the bugs are kinematic, so throws can pass through them. Turn on continuous
     collision only while an object is in flight.
   - A held weapon that is already inside a body never registers a second hit.
9. **PERF-01 and PERF-02: the Quest GPU and physics pacing are unmeasured.**
   - The renderer runs HDR, 4× MSAA, post-processing and point-light shadows, plus up to 1,400 snowflakes.
   - Physics runs at 90 Hz, but nothing sets the display refresh rate and 91% of bodies aren't interpolated.
   - Measure all of this first.
10. **STEAM-01: none of the 53 achievements or 29 stats exist on Steamworks yet**, and nothing has been tested with Steam
    running.

## 5 biggest technical risks

1. **Unknown on-device performance.** No profiler captures exist. The Christmas content alone adds about 43k snow-cap
   triangles, plus particles in every room.
2. **PlayMaker and C# are linked by about 300 names as plain strings**, and many of them fail silently. Examples: the
   hard-coded state names in `GameOverHold`, and `GetFsmFloat` in `Blast.cs`. There is no validator.
3. **Test coverage is thin.** There are no unit tests and no CI. The bot only runs from a menu, has reached 71 of 123
   states, and has never covered the death, game-over, checkpoint-resume, shortcut or demo paths.
4. **Room clean-up and long sessions leak.** The bot found objects left behind after rooms. The effect pool only grows,
   runtime materials are never destroyed, and `SaveManager` leaks two subscriptions per reload. Repeated runs stay in
   one scene, so it all builds up.
5. **The physics stack is complex.** Five systems shape held bodies, with no tracking-loss handling and a 0.333 s max
   timestep. Edge cases (a grab during a teleport, lost tracking) are untested.

## 5 most important questions for human playtesting

1. On a fresh save, do bare-fist taps feel like punching on run 1, and do they understand what to do in the first 2 minutes?
2. When the run restarts after a death 20+ minutes in, do players accept it or quit? Did they expect to go back to a
   checkpoint?
3. Are the forced launches, knock-offs and face-flying threats comfortable, and do players flinch into real walls?
4. How long does finding the last enemy take, and does the chaos rebirth (a clean mini-boss kill brings it back
   stronger) feel like a surprise or a punishment?
5. Does the headset hold its frame rate with the snow, the boss swarm and the boss fight, and do the white snow floors
   glare?

## Preserve

- The single damage and hit-grading rule, the cooldowns, and the rule that turning never counts as a swing.
- Aim lock at the wind-up, the attack queue and blocking with any held object: the enemies are fair.
- The signature moments above, and the guard shield.
- Haptics only on damage dealt, and the Level Up gesture: both are user rules.
- The roguelite meta (levels, items, a boss that grows with each win), the shop and the leaderboards.
- The laughing-pumpkin countdown with its green glow, and the Fairy story and ending.
- The save system's atomic writes, and the play-through bot.
- The playful voice.

## Possibly unnecessary or overcomplicated

- **Too many stacked enemy modifiers:** rare molt, chaos rebirth, fast-kill spare, bug merge, anomaly swap, brave in
  numbers. Each one is good, but together they erode how readable the enemies are.
- **Too many currencies** (12+), some kept and some lost.
- **Modes that repeat each other:** gate 2 reuses the Sparring opponent, gate 3 runs two ball sports back to back, and
  every route ends in the same tree defence and boss.
- **Code that nothing reaches:** six built modes (Paint Bees, the old Special Stage 3, and others) and 41 MonoBehaviours
  with no reference. Archive them; don't delete them without asking.
- **The "WORKING SITE / can't guarantee the fun" notice** in paid gate content.

## Recommended implementation order

1. **Release basics (S):** STEAM-01 (Steamworks setup), COMF-01 (a smooth-turn toggle), SAVE-04 (2 lines).
2. **First-time experience (S):** FTUE-01 (starter gloves), a kept/lost panel (CLAR-01), CLAR-03 (the bonus-round hint).
3. **Headset pass and measurement (M):** HEAD-01 together with the PERF-01 and PERF-02 captures. Use `SlowFrameLog`,
   OVR Metrics and the checklist.
4. **Fix what the headset shows:** GPU settings, the refresh rate and fixed step, COMF-02 (a gentle-motion option),
   AUDIO-01 (voice priorities).
5. **Hit reliability (S–M):** COMBAT-01 (continuous collision while thrown), XR-01 (tracking loss), then COMBAT-02 only
   if the playtest shows a problem.
6. **Design calls:** all settled; FLOW-01, ENEMY-01 and WORK-01 were built on 2026-12-22.
7. **Safety nets (M):** TEST-01 (bot modes for death, resume and the shortcut, plus a batch entry point), PM-01 (a
   PlayMaker name-check menu), CLEAN-01 (a leftover budget).
8. **Long-session and tidy-up work (S):** PERF-04, PERF-05, SAVE-01 to SAVE-03, PHYS-01, LOG-01, DOC-01, DEAD-01.

**I couldn't verify:** any device behaviour or numbers, which leftover objects are meant to stay, and the EnemyManager
wave sizes.

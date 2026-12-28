> Reference copy • [Open current project source](../../../docs/audit/02-gameplay-audit.md). If the files differ, use the current source.

# 02 — Gameplay audit

This audit comes from reading code, prefabs and settings, plus the project's own bot reports and notes. **No headset
play was done for it, and none has been done on anything built since 2026-12-05** (`Assets/NOTES_Next_Time.md`, TO DO §1).

Each finding is tagged:
- **[Fact]**: verified in code or data.
- **[Risk]**: a plausible player-facing problem that needs a playtest.
- **[Question]**: a design call only the developer can make.

Nothing here claims that a subjective feel problem is proven.

The developer has said, more than once, that **the difficulty is deliberate** (memory: "hard on purpose"). Difficulty
items below are therefore framed as facts to check against intent, not as defects.

## 1. Combat satisfaction and consistency

**Strengths [Fact]**
- One damage rule serves every melee path: `Combat/EnemyHitDamage.cs` `OnCollisionEnter` with `HitSettings.Evaluate`.
  Speed decides the grade: no hit below 3, normal 3–8, hard from 8, smash from 16. That is easy to learn: "swing harder,
  hit harder".
- The feedback is layered and tuned:
  - an enemy-only freeze frame (0.04 / 0.07 / 0.11 s, so the view never stutters);
  - a red blink and a cartoon splash coloured per enemy;
  - stun stars, per-weapon sounds and a smash crunch;
  - haptics only when you deal damage (a deliberate user rule).
- Fairness guards are in place:
  - a 0.3 s cooldown per hitter, so there is no machine-gun damage from jitter;
  - turning and walking cannot count as a swing (`HeldSwingLimit`, `CarryHeldThings`);
  - enemy aim locks at wind-up, so stepping back always works;
  - a hiss warns of an off-screen strike (`SpiderBrain.WarnIfUnseen`).

**Risks**
- **[Risk] On the first run, punches are only weak taps.**
  - On a new save the start rooftop is the "First Meeting" version, with no guide Knight
    (`PlayMaker Custom Actions/Story/StoryStartMeeting.cs` turns `Knight_pos` off). So there are no gloves.
  - With `needGloves: 1` (`Resources/Glove Kinds.asset`) and `bareFists: 1` (scene, `Combat/Fist.cs`, a user rule of
    2026-11-18), a bare fist taps for 1 damage: no hard hits, no flying punches, no blasts. (The older doc comment in
    `Combat/Gloves.cs` still says it "does nothing"; that comment is stale.)
  - Correction (2026-12-22): the "MAKE A FIST!" page is skipped without gloves (`glovePages` 1 in
    `StartGamePumpkin.prefab`), so run 1 never taught punching at all.
  - **Fixed 2026-12-22:** the Fairy now leaves a pair on the first meeting (FTUE-01). The lines below describe the game
    before that.
  - The Knight with gloves first appears on the **second** run (Fairy Gone mode).
  - The only `GlovePickup` in the project is on `Knight.prefab`, and the notes' own test shows "run 1 fresh save: ...
    0 Knights" (`NOTES_History.md:858`). So the whole first run is bare-fisted. The start pumpkin's health FSM looks like
    30, i.e. about 30 taps.
  - Both choices are the user's (gloves 11-12/11-18, no Knight on the first meeting 11-25), but their combination is
    probably unintended. The first impression of the core verb is "my punches are weak". **Highest-priority playtest
    item.**
- **[Risk] Missed hits on thrown objects and small bugs.**
  - Throwables (bottles, candies, pumpkins, chairs, the non-legendary sword and shield) use Discrete collision.
  - Bugs are kinematic and also Discrete.
  - The code itself warns that faster throws can "fly through a small bug" (`PlayerLevel.maxThrowScale` tooltip).
  - A clean throw that passes through a target feels like the game cheated.
- **[Risk] A held weapon that is already touching gets no second hit.** `HeldPassThrough` lets a held weapon sink into
  bodies. A new swing that starts while the weapon still overlaps creates no new `OnCollisionEnter`, so that swing does
  nothing. "Grinding" a weapon against a big enemy (a boss, a Fat Pumpkin) may feel dead.
- **[Risk] Thresholds are global, but weapon lengths differ.**
  - The grades use contact speed × Power (bat 2, pillow 1.15, candy cane 1.4).
  - A short pillow swing needs a higher hand speed for the same grade.
  - This is intended weighting, but only a playtest can tell whether light weapons feel useless.
- **[Question] Two-handed bonus.** ×1.5 damage for ×2 wear (`TwoHandedGrip`). Whether players will discover it depends
  on tip #15.

## 2. Physical interaction reliability

- **[Fact] Many systems change the same rigidbodies:**
  - Execution order −200 `CarryHeldThings`, then 50 `HeldSwingLimit`, then XRI grab;
  - `GentleFarGrab` (a settle fix);
  - `KeepInReach` on seed pieces;
  - `WeaponStand` (keeps the bow from getting lost).

  Each has a documented reason, but together they are hard to reason about. A new edge case (grabbing during a
  teleport, a webbed slow-down, a scripted launch) can interact in unexpected ways. This **needs a "grab everything,
  then do every movement type" test pass**.
- **[Fact] Lost items are handled for the important pieces:** seed pieces return into reach (`KeepInReach`), and the bow
  has a stand. **[Risk]:** other quest-critical physics items (chests, the Boss Seed, recipe candies in gate 1) — I
  could not confirm each has a recovery path.
- **[Fact] Fall edges:** a fall costs 55 health and puts you back (`FallOutOfWorld`). Props fall too, and the notes say
  room walls stop pushed props at the living-room edge.
- **[Risk] Gesture-gated level-up.** The Level Up menu opens only with arms wide, then the fists bumped twice in the
  middle (`FistBump.cs`; a user rule, so it is kept). The risk is discoverability: it is taught by tip #6 only, and
  points can sit unspent.

## 3. Enemy variety and counterplay

**[Fact] Wide variety with readable counters:**
- spiders: web meter and lunges;
- cockroaches: face cling plus slap, hiding, bull charge;
- bees: dives, kamikaze, poison webs, wing loss, ticking bomb;
- slimes, fat/bowling/bomb pumpkins, box bombs;
- a multi-phase boss with telegraphed killer moves.

One brain (`SpiderBrain`) gives them shared, learnable rules: a wind-up, aim lock, an attack queue, and blocking with any
held object.

**Risks**
- **[Risk] Stacked modifiers make enemies unpredictable.** On top of a base bug, the game can apply:
  - a rare molt (3.5%, random wind-ups and jinks);
  - a chaos rebirth (75% when killed without it hurting you; ×2 health, ×1.5 damage);
  - the fast-kill spare (a kill within 3 s leaves 1 health, then 66% chaos);
  - a bug merge at the limit;
  - an anomaly swap (0.3%);
  - "brave in numbers" (the attack queue is dropped above 7 of a kind);
  - boss minions that attack "nearly non-stop".

  Each is fun alone. Together they can break the "learnable rules" promise above.
  - **The chaos rebirth in particular punishes good play.** Killing a mini boss cleanly, without taking damage, is
    exactly what makes it come back twice as strong. The developer may intend this ("hard on purpose"). It needs a
    playtest question: do players read it as a reward or a punishment?
- **[Risk] Hunting the last enemy.**
  - Rooms end when every enemy is dead.
  - Cockroaches hide inside rotting pumpkins (`StartHide`), and runner pumpkins flee and hide.
  - In the 12-17 bot run, **four room stages and both barrel stages ended by the bot's "killed the enemies left"
    shortcut after 75–95 s** (`Exports/Tests/PlayThroughBot_2026-12-17_0936.md`).
  - The bot is a weak player, so this is not proof. It does point at a "where is the last one?" lull.
  - **I found no "enemies left" counter or last-enemy marker.**
- **[Fact] Every room teaches its gimmick once:** the start page and the runner page. Gimmicks such as face cling, web
  and poison are taught by tips only. **[Risk]:** a first face cling may feel like a bug in the game rather than a bug
  enemy.

## 4. Difficulty progression

**[Fact] Measured by the bot (god mode on, never dodges or blocks):**
- full main run: 16,757 damage taken;
- for a 120-health player that would be about 106 downs;
- the heaviest stages: BOSS 5,475, Enemy 3 Stuffs 3,126, Whack 7 2,819.

This is **not** a difficulty measure for a human, because the bot never dodges. It does show **where** damage
concentrates: the playroom, the rooftop barrel stage 7 and the boss.

**[Fact] The death economy:**
- There is 1 base revive coin per run, at 50% clover odds.
- With no revive left, the whole run restarts from the start rooftop (`Save/Checkpoints.cs` `Die()`), and all Wraps are
  lost.
- Checkpoints only matter for quit/resume, never for death.
- The bot's full run took 33.7 minutes with shortcuts.

So a new player who dies twice in the playroom can lose 25+ minutes of room progress. Level, EXP and items are kept, so
the next run is stronger (a roguelite loop).

**[Question] Is "a death = a new run" the intended structure?** (Answered and built 2026-12-22: option B.)
- It is consistent across the code. The save menu even says "saves at every checkpoint", which players will read as
  "I respawn at checkpoints". They don't.
- This is the **single biggest design question** for commercial readiness.
- Option A: keep the roguelite loop, but say so clearly (wording, a death screen line).
- Option B: make checkpoints respawn points after the revive coins run out.

**[Fact] Scaling:**
- The boss gets +20% health per win, up to 5 wins.
- The level cap is 21 (15,280 EXP).
- Candy buffs taper (full value to 5 points, 0.1 each up to 10).
- Healing above max tapers to 50%, then 10%, then 5%.
- There is no global difficulty option. Per-mode EASY/HARD/EXPERT choices exist only in Sparring, the Boxing Gate,
  Shooting Slimes and bowling.

**[Risk] Accessibility to difficulty.** Players who find the core run too hard have no option except grinding levels.

## 5. Gameplay repetition

**[Fact] The room structure repeats four times:**
1. a hat table or stage pumpkin;
2. catch the runner pumpkin;
3. the boss escape cut;
4. walls drop;
5. waves;
6. the mini boss;
7. a chest seed;
8. a green-path walk of at least 36 m (the dark hallway alone is 36 m, a user rule of 11-29).

The hat variants (Chaos, Stuffs, Pumpkins) and the different bugs per room vary the contents, not the beats.

**[Fact] Overlaps between modes:**
- Two red-light/green-light builds (one is dead code).
- Ball Valley and Snowball Bowling back to back in gate 3.
- `PumpkinBoxer` is both the living-room Sparring bonus and the whole of gate 2.
- Gate 1 stacks four defend/survive layers: the cauldron, the pot divers, Shooting Slimes, then the tree defence.
- "Flying thing slams your face" recurs in 4+ places.

**[Risk]** The rooftop tree defence and the boss end **every** route, gates included. A player doing all three gates sees
the same finale four times (with +20% boss health each win).

## 6. Player motivation and rewards

**[Fact] Strong long-term hooks:**
- 21 levels with visible stat unlocks: flying punches at Fist Size 1/3/5/6/10, Hot Hands, the Swollen Hand;
- candy-shop specials and legendary gear;
- saved leaderboards (Totem, Whack, the runner);
- 53 achievements;
- the boss growing per win;
- gates bought with seeds.

**[Risk] Too many currencies:**
- Wraps
- Yellow seed pieces
- Green Seed
- Boss Seed
- EXP
- 6 candy kinds with run-only buffs
- stat points
- gift points
- revives
- gloves
- armor
- boong buffs
- Seed Power

Several of these are lost on death and others are kept. Players may not know what they keep, and that **is** a clarity
problem whatever the difficulty. A single "what you keep / what you lose" line on the death screen would cover most of
it.

**[Risk] Losing every Wrap on death makes players hoard.** It discourages spending in the shop, which may be the point
(the tip says "Don't die rich").

## 7. First-time player experience (highest risk area)

In order of what a new player meets:
1. The health warning, then a 30 s cutscene (skippable by holding 2.5 s), then the slot menu (hold 2 s), then a dark
   walk where the Fairy is the only light. That is a lot of waiting before the first verb. **[Risk]**
2. **No gloves on the first run, so punches only tap for 1** (section 1). **[Risk, high]**
3. **No tip board on the first run** (it is on the Knight). The first-run player gets the fewest tips. **[Fact]**
4. Height is not set up at first launch. "High Recommended" is shown only on the Knight's board, which is absent on run
   1. **[Fact]**
5. **Turn style:** snap 45° only. The shipping game has no smooth-turn option (`SetTurnTypeFromPlayerPref.cs` reads a
   pref that only the unused `1 Start Scene` writes). **[Fact]**
6. The gesture-only level-up menu, the hold-B shop and the hold-Y bag are all taught by tips. **[Fact]**
7. The "WORKING SITE / I can't guarantee the fun" notice in the gates is the user's choice. **[Question]** It may read as
   "unfinished" to paying players.

## 8. Clarity of objectives

**[Fact] Guidance that exists:**
- the green fairy-dust path to the exit;
- the laughing pumpkin's growing glow as a countdown;
- "BONUS ROUND!" cards;
- tutorial pages that follow the head.

**[Risk] Unclear rules:**
- **Bonus rounds are earned by an invisible rule:** kill every enemy *before* taking the seed. There is a tip line, but
  no in-room hint.
- **Whether the room is finished** (section 3).
- **The 360 s runner timer.** If the laughing pumpkin is not caught in time it becomes a full `pumpkin_boss_Z`.
  - `PumpkinBossBrain.Gone()` sends the global `Win` with no state check (lines 2998–3016).
  - The skill doc says "killing any real Pumpkin_Boss_Z … the run is won".
  - The history notes record "gate 1 ended at the ending once".
  - **[Question]** Is it intended that beating a room's grown boss skips the rest of the run to the ending? If so, it
    should be signalled; if not, it is a sequence break.
- **Room names:** the storage room's checkpoint is "CP Bedroom" and the playroom's is "CP Scale LR". This is only latent,
  because the slot line does not show the room name.

## 9. Pacing

**[Fact] Bot stage times:**
- room fights 78–98 s each;
- bonus rounds 24–98 s;
- green-path walks 11–21 s each;
- "Thank For Playing" 61.5 s;
- full run about 34 min with shortcuts.

**[Risk] Dead time stacks up:**
- several walks (the dark walk, green paths);
- cutscene-like states (boss escape, gate fades);
- a pause on each tutorial page.

The developer already named "too much moving around" as the missing piece (PLAN, 11-27) and answered it with
stay-in-place events. Those are in the gates, not in the core run.

**[Question]** Shorten the green-path walks (36 m minimum, a user rule of 11-29) or make them skippable on repeat runs?

## 10. VR comfort, fatigue and accessibility

**[Fact] Comfort features that exist:** vignette levels, a scripted-move vignette, teleport, hold-to-run arm swing, a
height offset, a guard pose, no view freeze on hits.

**[Risk] Comfort risks:**
- Forced motion:
  - the runner's road carry;
  - the Snowman Bridge rocket-punch knock-off;
  - the giant Fat Pumpkin stomp throwing you about 5 m;
  - the Big Snowball "launch";
  - the death-glass freeze-frame;
  - the 2.5–7° view flinch in boxing (`Common/ViewFlinch.cs`).

  Every one is unverified in a headset.
- Things that fly at the face: box bombs, slime bombers, face clingers, the web on the view (`WebOnView.cs`). These can
  cause flinching and real-world hits on walls. **Needs a playtest with a guardian check.**
- Fatigue:
  - Hot Hands rewards 7 strong punches in 3 s;
  - sparring is 3 × 28 s;
  - whack is 60 s with two mallets;
  - room fights are about 90 s.

  A full run is mostly arm work. There is **no seated mode** and no one-handed option.
- **Accessibility gaps:**
  - no smooth-turn toggle;
  - no subtitles for the Fairy's voiced ending (`StoryEnding.cs`: "voice only, no text");
  - no colour-blind check on the colour-coded splash and candy kinds;
  - no left-handed or controller-remap option (not found).

## 11. Opportunities for memorable, surprising interactions

These build on systems that already exist (no new big systems, in line with the user's 11-27 PLAN):
- **Make the runner pumpkin's 360 s glow a stated rule** ("catch it before it turns giant"). It is already a great
  tension mechanic.
- **The face-cling slap** is a signature VR moment. Give it a first-time slow-motion beat.
- **Chaos rebirth as a reward.** For example, the reborn mini boss drops better loot, so a clean kill pays off.
- **A short "Knight intro" on run 1** (gloves on, punch the board) would teach the core verb and fix the glove gap.
- **The tree defence as a climax.** It already scales with seed pieces from the bonus stages. Make the piece count
  visible as a "the tree is stronger because you did X" moment.

## 12. Design risks that need human playtesting (ranked)

1. A fresh save's run 1: does the player notice the Fairy's gloves on the floor and take them before the pumpkin fight?
2. A death after 20+ minutes: do players accept a full restart? Do they expect the checkpoint?
3. The last-enemy hunt at the end of each room: how long, and is it frustrating?
4. Chaos rebirth and rare bugs: read as fun surprises or as unfair?
5. Face-directed threats and forced motion: comfort, and real-world flinches.
6. Throws through small bugs, and grinding against big enemies: do hits feel missed?
7. The gesture level-up and the hold-to-open menus: are they discovered without tips?
8. Repeated gate finales: still fun on the third gate?
9. Christmas visuals: snow glare and white floors in warm rooms (TO DO §1).
10. Every item from 2026-12-05 onward has never been in a headset.

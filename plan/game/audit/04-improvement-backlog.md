> Reference copy • [Open current project source](../../../docs/audit/04-improvement-backlog.md). If the files differ, use the current source.

# 04 — Prioritized improvement backlog

## How to read this backlog

**Fields:**
- **Sev** is the player impact: Critical / High / Medium / Low.
- **Conf** is how sure the evidence is: High = verified in code or data; Medium = verified code, but the player effect
  is inferred; Low = suspected, needs measuring.
- **Effort** is S (under a day), M (1–3 days), L (more than 3 days).
- **Regr** is the regression risk.

**Order:**
- Player-facing items come first, within each priority tier.
- Items marked **[Q]** need a design decision from the developer before any build work. They are framed so the
  developer's existing intent ("hard on purpose", "feel good first", no big new systems) can win.

**House rules every fix must respect:**
- Change FSMs through re-runnable Tools > 429 Game menus.
- Test on the throwaway save profile, never the 3 real slots.
- Never edit `.cs` files during Play mode.
- No haptics outside damage dealt.
- Keep the Level Up gesture as it is.
- Never change candy looks, or models the user edited by hand.

---

## Tier 1: before any wider playtest or release

### FTUE-01 — BUILT 2026-12-22 (headset check left) — The first run has no gloves, so fists only tap
- **Problem:** a new save starts in First Meeting mode, where the Knight (who carries the gloves) is hidden. Without
  gloves a fist only taps for 1 damage, with no hard hits, no flying punches and no blasts. The first tutorial page asks
  the player to make a fist, and the whole first run stays bare-fisted.
  Correction (2026-12-22): that page is skipped for a player without gloves (`glovePages` 1), so run 1 didn't teach
  punching at all.
- **Evidence:**
  - `PlayMaker Custom Actions/Story/StoryStartMeeting.cs` `OnEnter`: `knightPoint.SetActive(mode != FirstMeeting)`.
  - `Story/StoryStart.cs:37-38`: First Meeting until `Story_Met_Fairy`.
  - `Combat/Fist.cs` Bare Fists (scene `bareFists: 1`): "only taps: 1 damage a hit".
  - `Resources/Glove Kinds.asset` `needGloves: 1`.
  - The only `GlovePickup` is on `Knight.prefab`; the notes' test shows 0 Knights on a fresh save's run 1
    (`NOTES_History.md:858`).
  - The `StartGamePumpkin` tutorial text.
- **Player impact:** the core verb feels weak for the whole first run, the run that decides reviews.
- **Sev / Conf:** High / High (code and the notes' test agree); how it feels needs a headset check.
- **Solution, pick one:**
  - (a) Give a starter pair on the first meeting: a glove pickup by the Fairy, using the existing `GlovePickup`.
  - (b) Let bare fists punch in full until the first gloves (`GloveKinds` already has that switch).
  - (c) Reword the page to "THROW STUFF AT IT!" only, and teach the fist on run 2.

  (a) keeps the design intact and reuses existing code.

  **Decided (user, 2026-12-22): (a), the Fairy leaves a pair.** First meeting only: when the Fairy flashes away, a glove
  pair (a random kind, the same as the Knight's) lies where she stood, and touching it gloves both hands. There is still
  no Knight on run 1, and from run 2 on the Knight brings the pair as before.

  **Built 2026-12-22, Editor-tested (hidden batch run, `_claude_test`, 0 errors); not in the headset.**
  - `StoryFairyActs.LeaveGloves` makes `Prefabs/Story/Gloves_From_Fairy.prefab` 1.3 m from the pumpkin's middle, on the
    player's side (`Resources/Story Fairy Settings`: Gloves Prefab, Gloves Aside). `GlovePickup` has a new Lie Down.
  - Menu: Tools > 429 Game > Story > Set Up Fairy Gloves (re-runnable, already run). No scene or FSM change. To switch it
    off, empty Gloves Prefab.
  - New save: 0 Knights, the pair lies there as she flashes away, picked up from 0.35 m, both hands gloved, the GLOVES!
    page shows.
  - The same save loaded again: no Fairy gloves, 1 Knight.
  - Left alone: the purple hole eats them on the way out of the rooftop.
  - Not tested: a real punch with them, and how easily they are noticed in the headset.
- **Effort:** S. **Regr:** Low (first-run path only).
- **Acceptance:** on a fresh `_claude_bot` slot, the player has gloves on before the start pumpkin, and a hard punch does a
  hard hit.
- **Verify:** a fresh-slot run with PC controls in the Editor, then the headset; extend the bot to start from a new save
  and log the first fist hit.

### DEATH-01 — BUILT 2026-12-22 (headset check left) — Death means a full new run, but the UI promises "saves at every checkpoint"
- **Problem:**
  - A death with no revive left restarts at the start rooftop.
  - Checkpoints only serve quit and resume.
  - The base run has 1 revive coin at 50% odds.
  - The loading screen says the game "saves at every checkpoint".
- **Evidence:** `Save/Checkpoints.cs` `Die()` lines 184-195; `RevivesPerRun`/`BaseRevives = 1`; `Menus/SaveNotice` text;
  `Combat/ReviveCoins.cs` (scene cloverChance 0.5).
- **Player impact:** losing 20–30 minutes reads as a lost save. This is the largest single source of quitting risk.
- **Sev / Conf:** High / High (behaviour); the player reaction needs a playtest.
- **Solution:** the developer decides.
  - (A) Keep the roguelite loop. Say so in the death screen ("New run! You keep: level, items. You lose: Wraps, gloves,
    armor") and change the save wording to "saves your spot when you quit".
  - (B) After the coins run out, respawn at the last checkpoint with a penalty (lose Wraps), and keep the full restart for
    a "hard" choice.
- **Decided (user, 2026-12-22): back to the last checkpoint.**
  - A game over sends the player to the last checkpoint room, and the revive coins refill.
  - Wraps, gloves, armor and Seed Power are still lost; level, EXP, items and seeds are kept.
  - Full restarts come only from Re-Dream or beating the game.
  - The plan is to reuse GAMESTAGES' existing `Checkpoint?` (after dying) path. Today it always starts over, because
    `Checkpoints.Die()` clears `Current`.
  - Settled the same day:
    - A game over during the tree defence or the boss goes back to **CP Rooftop**, so barrels 6 and 7, the seal, the
      tree and the boss are played again. Quitting during the boss stays a Re-Dream, as before (`NoResume`).
    - A game over inside a gate or its bonus stage goes back to the **start rooftop**, with the gate still bought.
- **Built 2026-12-22:** `Checkpoints.GameOver()`/`Die()`, `Save/RunSeedPieces.cs`. Editor test on a throwaway save: 11
  deaths (6 checkpoints, tree twice, start, Re-Dream, gate 1) all came back to the right place in about 11.5 s, with the
  save on disk agreeing. Not tested: a headset, gates 2 and 3, a death in the final boss fight itself (same checkpoint as
  the tree's).
- **Effort:** A = S, B = M. **Regr:** B touches the GAMESTAGES death chain (Medium).
- **Acceptance:** a playtester can say what happens on death before dying a second time.
- **Verify:** a death-path bot run (see TEST-01); 3+ human first-timers asked after their first game over.

### HEAD-01 — 17 days of features never in a headset
- **Problem:** nothing built since 2026-12-05 has been in VR. That covers all the Christmas content, the gates, the
  bonus stages, the 12-17 list and rare bugs.
- **Evidence:** `Assets/NOTES_Next_Time.md` TO DO §1; `Exports/HEADSET_CHECKLIST.md` (all unticked).
- **Player impact:** unknown; that is the risk.
- **Sev / Conf:** High / High.
- **Solution:** a single structured headset pass using `HEADSET_CHECKLIST.md` plus TO DO §1, recorded with OBS.
  Capture `SlowFrameLog` output on Quest at the same time (PERF-01).
- **Effort:** M. **Regr:** none.
- **Acceptance:** every checklist line is ticked or has a one-line note.
- **Verify:** the checklist itself.

### STEAM-01 — Steam stats and achievements don't exist on Steamworks
- **Problem:** 53 achievements and 29 stats are coded but not created or published. The code has never run with Steam
  open.
- **Evidence:** `Steam/Achievements.cs`; bot console: 12 × "There's no stat called …"
  (`Exports/Tests/PlayThroughBot_2026-12-17_0936.md`); TO DO §0.
- **Player impact:** achievements silently fail at launch.
- **Sev / Conf:** High (for release) / High.
- **Solution:** follow `Exports/Achievements/ACHIEVEMENTS_PLAN_2026-12-15.md` (create, upload icons, publish). Do one
  Steam-on test, then run Reset My Achievements And Stats.
- **Effort:** S (developer, on the Steamworks site). **Regr:** none.
- **Acceptance:** an unlock shows in the Steam overlay; the bot log has no "no stat called" lines.
- **Verify:** the Steam-on Editor test, then a Windows build.

### COMF-01 — No smooth-turn option in the shipping game
- **Problem:** turning is snap 45° only. The smooth-turn toggle exists only in the non-shipping `1 Start Scene`.
- **Evidence:** `Assets/Scripts/SetTurnTypeFromPlayerPref.cs` (scene) reads `UseSnapTurn`; only `SetOptionFromUI.cs`
  (used by `1 Start Scene`) writes it; `Menus/PauseMenu.cs` has no turn entry.
- **Player impact:** a standard comfort option is missing. Reviewers check for it.
- **Sev / Conf:** High / High.
- **Solution:** add a Turn row (Snap 30/45/Smooth) to the pause menu, writing the same pref.
  `SetTurnTypeFromPlayerPref` already applies it. Also check that `CarryHeldThings` handles smooth turn (it should,
  since it is built for both).
- **Effort:** S. **Regr:** Low (held-weapon damage while turning; HeldSwingLimit covers it).
- **Acceptance:** the toggle persists across launches; smooth turning while holding a bat deals no damage.
- **Verify:** Editor, then headset; bot turns smoothly with a held weapon next to an enemy and logs no hit.

### FLOW-01 — BUILT 2026-12-22 — A room's grown laughing pumpkin, once killed, can trigger the game's ending
- **Problem:**
  - Each room's runner pumpkin becomes a real `pumpkin_boss_Z` after 300–360 s.
  - `PumpkinBossBrain.Gone()` sends the global `Win` with no check on the current stage.
  - `Win` → `wait` → the ending.
- **Evidence:**
  - `Enemies/PumpkinBossBrain.cs:2998-3016`, `gameStagesEvent = "Win"` (:668).
  - The playmaker skill: "Killing any real Pumpkin_Boss_Z sends the global Win: the run is won".
  - `NOTES_History.md:579`: "gate 1 ended at the ending once".
- **Player impact:** either a hidden "speed-kill" ending (fun if it is intended and signalled) or a confusing skip of most
  of the game.
- **Sev / Conf:** High / Medium (code verified; the in-room path was not replayed).
- **Solution:** the developer decides.
  - If intended: show a card ("You beat the Pumpkin King early!").
  - If not: give the room-grown copy a different `gameStagesEvent` (e.g. empty, plus room-clear flags).
- **Decided (user, 2026-12-22): a secret early win.**
  - Killing a grown room boss still jumps to the Fairy ending, the Thank You chest and the Boss Seed. The next boss is
    +20%.
  - It must be announced, with a card such as "YOU BEAT THE PUMPKIN KING EARLY!", so it reads as a secret shortcut and
    not a bug.
  - The Doom boss keeps its Win off.
  - Settled the same day: gate 1's grown junk-pile `Pumpkin_1`/`Pumpkin_2` work the same way, with the card and the
    ending. One rule applies everywhere.
- **Built 2026-12-22:** `Story/EarlyWin.cs`, words in Story Ending Settings ("SECRET WIN!"). Tested: the bedroom's grown
  pumpkin shows it, the real boss fight doesn't.
- **Effort:** S. **Regr:** Medium (the boss flow).
- **Acceptance:** killing a grown room boss produces the outcome the developer chose, every time.
- **Verify:** a scripted Editor test that forces the 360 s timer in the bedroom, kills the boss, and logs the GAMESTAGES
  state.

---

## Tier 2: high player value

### CLAR-01 — Players can't see what they keep or lose
- **Problem:** there are 12+ currencies and states, split between "kept" and "lost on death" (Wraps, gloves, armor,
  boongs and Seed Power are lost).
- **Evidence:** the PlayerDeath FSM `InventoryRemoveAll`; `Checkpoints.StartNewRun()` (gloves, armor);
  `Combat/SeedPower.cs`.
- **Sev / Conf:** Medium / High. **Effort:** S. **Regr:** Low.
- **Solution:** a two-line "kept / lost" panel on the game-over hold (`Menus/GameOverHold.cs` already owns that screen).
- **Acceptance:** shown on every game over and readable from where the player stands.
- **Verify:** force a death on the bot profile and take a picture.

### CLAR-02 — No "enemies left" cue; the last bug is hard to find
- **Problem:** rooms end when every enemy is dead. Roaches hide in pumpkins and runners hide.
- **Evidence:**
  - Bot: 4 room stages plus `Whack 6/7` ended by "SHORTCUT: killed the enemies left" after 75–95 s
    (`PlayThroughBot_2026-12-17_0936.md`).
  - `SpiderBrain.StartHide`.
  - No counter UI was found.
- **Sev / Conf:** Medium / Low (the bot is a poor player). **Effort:** S–M. **Regr:** Low.
- **Solution:** after N seconds with 1–2 enemies left, give them a soft sound ping or a hiss, or point the Fairy's green
  dust at them. `EnemyLimit.AliveCount` already exists.
- **Acceptance:** median time-to-clear for the last 2 enemies is under 20 s in a playtest.
- **Verify:** add a "time with ≤2 left" column to the bot report.

### CLAR-03 — The bonus-round rule is invisible
- **Problem:** "kill everything before taking the seed" is taught only by a tip.
- **Evidence:** `PlayMaker Custom Actions/Bonus/WatchBonusRound.cs`; tip 34.
- **Sev / Conf:** Medium / High. **Effort:** S. **Regr:** Low.
- **Solution:** when the seed chest opens with enemies alive, show a small line: "Kill them all first for a BONUS ROUND!"
  (use the `ShowOnce` key per slot).
- **Acceptance:** shown once per slot; never shown when the bonus is earned.
- **Verify:** Editor on the bot profile, both paths.

### COMBAT-01 — Throws can pass through small bugs and thin walls
- **Problem:** 218 of 283 grabbable rigidbodies are Discrete, and bugs are kinematic Discrete.
- **Evidence:** prefab YAML counts; `PlayerLevel.maxThrowScale` tooltip; `LostOutOfRoom.cs`.
- **Sev / Conf:** Medium / Medium.
- **Solution:** set `ContinuousDynamic` **only while the object is thrown** (from release for about 1.5 s, then back to
  Discrete). Hook it on the existing throw path (`HeldThings.ThrownSeconds`). Do not change it on every prefab.
- **Effort:** S–M. **Regr:** Low–Medium (physics cost during throws only).
- **Acceptance:** 20 hard throws at a small spider from 3 m register at least 19 hits.
- **Verify:** an Editor test that fires a bottle at a fixed speed through a spider, logs `EnemyHitDamage` hits, and
  repeats at Throw Power 0 and 10.

### COMBAT-02 — A held weapon resting in a body doesn't re-hit
- **Problem:** after `HeldPassThrough` sinks the weapon into a body, a follow-up swing that starts in contact makes no new
  `OnCollisionEnter`.
- **Evidence:** the contact-modification design; hits fire only on `OnCollisionEnter`.
- **Sev / Conf:** Medium / Low (needs feel testing).
- **Solution:** in `EnemyHitDamage`, also judge `OnCollisionStay` once the hitter's cooldown has passed **and** its
  speed rises above `minHitPower`. Reuse the same `Evaluate` path.
- **Effort:** M. **Regr:** Medium (a risk of double hits; the 0.3 s cooldown already guards against it).
- **Acceptance:** grinding against the boss gives one hit per real swing and none while resting.
- **Verify:** an Editor test with a scripted bat pressed against the boss, then a swing; count the hits.

### ACC-01 — The Fairy's ending is voice-only
- **Problem:** there are no subtitles for the story's voiced lines.
- **Evidence:** `Story/StoryEnding.cs` ("voice only, no text").
- **Sev / Conf:** Medium / High. **Effort:** S. **Regr:** Low.
- **Solution:** an optional caption line under the Fairy (pause-menu toggle, default on), using the Socake font.
- **Acceptance:** each voiced line has a caption that matches the audio.
- **Verify:** an Editor run of the ending; headset readability at 2 m.

### COMF-02 — Forced motion and face-directed threats were never comfort-checked
- **Problem:** several things move the player or fly at their face, and none has had a headset comfort check:
  - the runner's road carry;
  - the rocket-punch knock-off;
  - the giant stomp throw (about 5 m);
  - the Big Snowball launch;
  - the death-glass freeze;
  - the boxing view flinch (2.5–7°);
  - box bombs and slime bombers at the eyes;
  - the face cling;
  - the web on the view.
- **Evidence:** `Common/ViewFlinch.cs`, `Combat/PlayerLaunch.cs`, `Menus/DeathGlass.cs`, `Enemies/BoxBomb.cs`,
  `VFX/WebOnView.cs`; notes TO DO §1.
- **Sev / Conf:** High (comfort) / Low (unmeasured).
- **Solution:** a headset pass first. Then add a single "Gentle motion" pause option that scales launches, knock-offs and
  view flinch to 0–30% (some of these have scripted-move vignettes already).
- **Effort:** M. **Regr:** Low.
- **Acceptance:** 3 testers, at least one motion-sensitive, finish a full run without discomfort, with the option on.
- **Verify:** headset sessions.

### FTUE-02 — Long time before the first verb, and no comfort setup on first launch
- **Problem:** the first launch runs health warning → 30 s cutscene → hold-2 s slot → dark walk, before any action. There
  is no height, turn or vignette prompt, and the tip board (with "High Recommended") is absent on run 1.
- **Evidence:** `Menus/HealthWarning.cs`, `OpeningCutscene.cs`, `SaveSlotMenu.cs`, `StoryDarkWalk`; `StoryStartMeeting`
  (no Knight).
- **Sev / Conf:** Medium / Medium. **Effort:** S–M. **Regr:** Low.
- **Solution:** a one-page first-launch comfort card (height ±, turn style, vignette), shown once per install with the
  existing `OncePerInstall`, while the slot menu is up.
- **Acceptance:** a new player can set height and turn style before the cutscene ends.
- **Verify:** delete PlayerPrefs on the test machine and launch.

### ENEMY-01 — BUILT 2026-12-22 — Chaos rebirth punishes a clean mini-boss kill
- **Problem:** killing a mini boss without taking damage gives a 75% chance of it returning with ×2 health and ×1.5
  damage. A fast kill leaves it at 1 HP, then 66% chaos.
- **Evidence:** `Enemies/MiniBossChaos.cs`; `SpiderBrain.OnEnemyDied` (:5344), `SpareTooFastKill` (:5382);
  `Resources/Mini Boss Chaos.asset`.
- **Sev / Conf:** Medium / High (rule) / Low (feel).
- **Solution, if the developer agrees:** keep the rebirth, but make it a *reward*. For example, the chaos version drops
  ×2.5 EXP (already true) **plus** a visible prize such as a legendary roll or extra candy, and the card says so. That
  needs no rule change.
- **Decided (user, 2026-12-22): add a card and keep the rule.**
  - The numbers stay as they are: 75% chance, fast kill under 3 s / 66%, ×2 health, ×1.5 damage, ×2.5 EXP.
  - When the mini boss comes back, a short card says why and what it's worth, e.g. "CLEAN KILL! IT'S BACK... ×2.5 EXP".
  - No extra prize.
- **Built 2026-12-22:** `MiniBossChaos.ShowCard`. A fast kill says "TOO FAST!" instead, as the player may have been hurt.
- **Effort:** S. **Regr:** Low.
- **Acceptance:** playtesters describe the chaos rebirth as a bonus, not a punishment.
- **Verify:** a playtest question.

### PERF-01 — Quest GPU budget (HDR + MSAA 4× + post + point-light shadows + snow)
- **Problem:** the most expensive mix of settings is on, and nothing has been measured since the Christmas content went
  in.
- **Evidence:**
  - `Assets/Settings/URP-Performant.asset` (MSAA 4, HDR on, additional-light shadows on).
  - Volume profiles `_Horror`, `_DEAD`, `_Chaos`.
  - 46 realtime point lights in prefabs.
  - `Resources/Themes/Xmas_Snowfall.prefab` (1,400 + 200 particles, everywhere).
  - 43k triangles of snow caps.
- **Sev / Conf:** High (if over budget) / Low.
- **Solution:**
  1. Measure first: an OVR Metrics or RenderDoc capture in the bedroom and the boss fight.
  2. Then try, in order: HDR off (the tonemapping look can be kept with an LUT), additional-light shadows off on Quest,
     a fixed foveation level, and a smaller snow count indoors.
- **Effort:** M. **Regr:** Medium (the look). Get the developer's sign-off on pictures.
- **Acceptance:** a stable 72/90 Hz in the worst room plus the boss fight on Quest 3, with no reprojection.
- **Verify:** OVR Metrics overlay and `SlowFrameLog` counts.

### PERF-02 — Physics rate vs display rate; no interpolation
- **Problem:** the fixed step is 1/90. The display refresh rate is never set (Quest's default is 72 Hz). 91% of
  rigidbodies are not interpolated. The maximum allowed timestep is 0.333 s.
- **Evidence:** `TimeManager.asset`; no `displayFrequency`/`targetFrameRate`/`fixedDeltaTime` in the code; prefab counts.
- **Sev / Conf:** Medium / Low.
- **Solution:**
  - On start, request the headset's refresh rate (OpenXR display refresh, 90 on Quest 3, 72 on Quest 2), and set
    `fixedDeltaTime` to match. Or keep 90 and turn on interpolation for grabbables only.
  - Lower the maximum allowed timestep to about 0.05 s.
- **Effort:** S–M. **Regr:** Medium (all tuned physics, hit speeds and throws).
- **Acceptance:** held and thrown props show no visible judder; hit grades are unchanged in the bot's damage table.
- **Verify:** headset at 72 and 90 Hz; compare bot damage totals before and after.

### AUDIO-01 — Hit sounds may be culled in busy fights
- **Problem:** there are 32 real voices against hundreds of one-shot sources and constant loops. Most have no priority or
  mixer group.
- **Evidence:** `ProjectSettings/AudioManager.asset`; 133 `PlayClipAtPoint` and 95 `AddComponent<AudioSource>` sites;
  `outputAudioMixerGroup` set in only 9 files.
- **Sev / Conf:** Medium / Low. **Effort:** M. **Regr:** Low.
- **Solution:** give hit, damage-taken and boss-telegraph sounds a high priority (a low number). Give ambient loops,
  wing buzz and laughs a low one. Optionally raise real voices to 48 on PC.
- **Acceptance:** in a forced 20-bug + boss scene, every hit sound plays (log the culled voices).
- **Verify:** an Editor test with `AudioSettings` voice stats; headset listen.

### CLEAN-01 — Room clean-up leaves objects behind
- **Problem:** the bot measured leftovers after each room. Room 6 left Fat Pumpkins, growing pumpkins and the tree.
  Weapons and Magic Bows sat at the scene root, outside `CurrentlySpawnedStuffs`.
- **Evidence:** `PlayThroughBot_2026-12-17_0936.md` (Rooms 1, 5, 6, end); `_1029.md` (2 × Magic_Bow).
- **Sev / Conf:** Medium / High (measured) / unknown (which leftovers are intended).
- **Solution:**
  1. The developer marks which leftovers are intended.
  2. For the rest, parent them to `CurrentlySpawnedStuffs` at spawn (e.g. the Magic Bow give, wood weapon drops, tree
     pumpkins).
  3. Add a leftover budget to the bot report as a pass/fail.
- **Effort:** S–M. **Regr:** Low–Medium (carried items).
- **Acceptance:** the bot report's "still there" lists contain only intended objects, over 3 full loops.
- **Verify:** the bot, 3 loops back to back.

### TEST-01 — The bot can't see deaths, resumes, the shortcut or the demo
- **Problem:** coverage is 71 of 123 states. The death/revive/game-over path, the `CP …` resume states, `Door Shortcut`
  and the demo branch are never exercised.
- **Evidence:** the GAMESTAGES coverage section of `PlayThroughBot_2026-12-17_0936.md`.
- **Sev / Conf:** Medium / High. **Effort:** M. **Regr:** none (test code only).
- **Solution:** add bot modes:
  - **Die Once** (god mode off at a chosen state, confirm the revive coin path, then the game over → `Walk Tuttorial`);
  - **Resume** (save at each CP, reload the slot, confirm the state);
  - **Shortcut Door**.

  Add a batch-mode `-executeMethod` entry so it can run unattended overnight.
- **Acceptance:** coverage is at least 110/123, with the rest documented as unreachable.
- **Verify:** the bot report.

---

## Tier 3: medium value, low risk

### SAVE-01 — A `.bak` recovery overwrites the good backup with the damaged file
- **Evidence:** `Save/SaveManager.cs` `Load()` :551-575 (no `.damaged` copy when `.bak` succeeds) plus `ReadSlot`
  `SaveNow()` :528 plus `WriteReplacing` `File.Replace(temp, path, .bak)` :639.
- **Sev / Conf:** Low / High. **Effort:** S. **Regr:** Low.
- **Solution:** when main fails and `.bak` succeeds, copy the main file to `.damaged` first (the same as the both-fail
  path), and log it.
- **Acceptance:** a corrupted `slot1.json` with a good `.bak` leaves a good `slot1.json`, a good `slot1.json.bak`, and a
  `slot1.json.damaged`.
- **Verify:** an Editor test on the `_claude_bot` profile with hand-corrupted files. Never use the real slots.

### SAVE-02 — Choosing a "Damaged" slot starts fresh silently
- **Evidence:** `SaveSlotMenu.cs:288`; `SaveManager.Load()` :568-574.
- **Sev / Conf:** Low / High. **Effort:** S. **Regr:** Low.
- **Solution:** a confirm step ("This save is damaged. Start a new game here? A copy is kept.").
- **Acceptance:** you can't wipe a damaged slot without confirming.
- **Verify:** the `_claude_bot` profile.

### SAVE-03 — No save migration path
- **Evidence:** `SaveManager.CurrentVersion = 1`; `JsonUtility` drops unknown or renamed fields.
- **Sev / Conf:** Medium (post-launch) / High. **Effort:** S. **Regr:** Low.
- **Solution:** add a `Migrate(SaveData, fromVersion)` stub and a rule: "never rename a SaveData field; add a new one and
  copy it in Migrate". Only the rule is needed now.
- **Acceptance:** a v1 test file loads under v2 with every field intact.
- **Verify:** a fixture file in `Exports/Tests/`.

### SAVE-04 — SaveManager leaks two static subscriptions per scene reload
- **Evidence:** `SaveManager.cs:544-545` subscribed; `OnDestroy` :376-388 lacks `BonusScores.Changed -=` and
  `WhackScores.Changed -=`.
- **Sev / Conf:** Low / High. **Effort:** S. **Regr:** Very low.
- **Solution:** add the two `-=` lines.
- **Acceptance:** after 5 Re-Dreams, `BonusScores.Changed` has 1 subscriber.
- **Verify:** an Editor log of the invocation list.

### XR-01 — No tracking-loss handling for the fists and held weapons
- **Evidence:** 0 uses of `isTracked`, `TrackingState` or `InputDevices`; `Fist.cs:1512` `handVelocity` not clamped.
- **Sev / Conf:** Medium / Low. **Effort:** S–M. **Regr:** Low.
- **Solution:** while an XR controller reports lost tracking, hide or freeze the fist ball and zero `handVelocity`; ignore
  the hits of a held weapon for 0.2 s after tracking returns.
- **Acceptance:** covering a controller's tracking and uncovering it next to an enemy causes no hit.
- **Verify:** headset (hold the controller behind your back next to a bug).

### PERF-03 — Enemy spawn bursts aren't pooled
- **Evidence:** every spawn is an `Instantiate` (`KeepSpawning.cs:202`, `WaveRush.cs:156`, `WallPortal.cs:349`,
  `BugMerge.cs:374`, PBB minions); notes measured 10–17 ms bursts in the Editor; `SpiderPool` is unused.
- **Sev / Conf:** Medium / Low (Editor numbers). **Effort:** L. **Regr:** High (bug state reset across 6k lines of
  `SpiderBrain`).
- **Solution:** **only if** Quest profiling shows spawn spikes over 11 ms. Start with `StaggeredSpawn` (already proven
  for furniture) to spread wave spawns over frames. A real pool is the last resort.
- **Acceptance:** no frame over 14 ms during a wave start on Quest.
- **Verify:** `SlowFrameLog` on device.

### PERF-04 — Small per-frame and allocation hot spots
- **Evidence:**
  - `CauldronDefence.IngredientAbout` (:714) every frame;
  - `RunAwayPumpkin.RefreshCrowd` (:1398, the main run);
  - `EffectPool.Play` (:82) `GetComponentsInChildren` per play;
  - `GateRun.LineNow` (:435-459) and `BallValleyGate` (:1140-1157) HUD strings every frame;
  - `DarumaStage` (:974).
- **Sev / Conf:** Low / High (code) / Low (impact). **Effort:** S. **Regr:** Low.
- **Solution:**
  - Throttle `IngredientAbout` to 0.5 s.
  - Cache each `EffectPool` copy's root particle systems once at `Make()`.
  - Update the HUD text only when the shown second changes.
  - Use `name` only after a cheap component check in `RefreshCrowd`.
- **Acceptance:** zero GC allocation per frame in those Updates (Profiler GC Alloc column).
- **Verify:** an Editor deep profile of gate 1 and a room fight.

### PERF-05 — Unbounded growth over long sessions
- **Evidence:** `EffectPool` never shrinks; runtime `new Material` with no `Destroy` (`PicturePuzzle.cs:979,1208,1389,1475`,
  `PumpkinBossBrain.cs:3850,3901`, `SeedLoss.cs:122,131`, `RandomPuzzlePicture.cs:145`); no `UnloadUnusedAssets`; the
  restart loop stays in one scene.
- **Sev / Conf:** Low–Medium / Medium. **Effort:** S. **Regr:** Low.
- **Solution:** destroy the created materials in `OnDestroy`; cap the EffectPool copies per prefab (e.g. 12, then recycle
  the oldest); call `Resources.UnloadUnusedAssets` in `Restart Loop`.
- **Acceptance:** memory after loop 3 is within 5% of loop 1.
- **Verify:** Memory Profiler snapshots on a bot running 3 loops.

### PM-01 — PlayMaker name links fail silently
- **Evidence:** about 300 string links (state, event, variable and FSM names); `Weapons/Blast.cs:130`
  `GetFsmFloat("health")`; `Menus/GameOverHold.cs:67-68` state names.
- **Sev / Conf:** Medium / Medium. **Effort:** M. **Regr:** none (an Editor tool).
- **Solution:**
  - Add a Tools > 429 Game > Check > PlayMaker Names menu. It scans the serialized string fields and known literals
    against the scene's and prefabs' FSMs and lists the misses.
  - Change `Blast.cs` to `FindFsmFloat`.
- **Acceptance:** the menu reports 0 misses on the current project, and it catches a deliberately renamed test state.
- **Verify:** run the menu.

### PACE-01 [Q] — Walks and waits stack up on repeat runs
- **Problem:** the run has a green-path walk of at least 36 m per room (`Resources/Green Path Settings.asset` minWalk 36, hallway 36: user 11-29), a dark walk, boss-escape cuts and tutorial pauses.
  The roguelite loop makes the player repeat them.
- **Evidence:** `Story/GreenPath.cs`; bot stage times of 11–21 s per path; the PLAN note "too much moving around".
- **Sev / Conf:** Medium / Medium. **Effort:** S. **Regr:** Low.
- **Solution:** on runs after the first, make the green path faster (the carry speed-up already exists) or offer a
  "hold A to skip the walk".
- **Decided (user, 2026-12-22): leave the walk as it is.** The full 36 m walk stays on every run; it is part of the mood.
  No change is planned, and this item is closed.
- **Acceptance:** run 2+ saves at least 60 s.
- **Verify:** compare bot timings.

### GATE-01 — Modes that were never played for real
- **Problem:** these were never played in their real flow:
  - Gate 1 Shooting Slimes (its real flow);
  - bowling real throws;
  - the Totem's new 20 s clock;
  - the whack-stool teleport;
  - the sparring ring against Playroom furniture;
  - the bowling "Round 3 won" log after time-up.
- **Evidence:** notes TO DO §1–2; the bonus-modes survey.
- **Sev / Conf:** Medium / High. **Effort:** M. **Regr:** none.
- **Solution:** one focused Editor session plus a headset session; fix only what breaks.
- **Acceptance:** each is played start to finish by a human, and the notes are ticked.
- **Verify:** recorded runs.

### ACC-02 — Accessibility gaps
- **Problem:** there is no seated or one-handed play, no colour-blind check on colour-coded candy kinds and splashes, and
  no controller remap.
- **Evidence:** none of these were found in `Locomotion/`, `Menus/PauseMenu.cs` or the candy data.
- **Sev / Conf:** Medium / Medium. **Effort:** M (seated height offset is S). **Regr:** Low.
- **Solution, starting with the cheapest:**
  1. A "seated" height preset, which reuses `PlayerHeight`.
  2. Shape or icon cues on candy kinds. These must stay within the candy-look rule: leave the candies' look alone and
     add only HUD icons, after asking the developer.
- **Acceptance:** a seated tester can reach the floor items and the whack holes.
- **Verify:** a seated headset run.

---

## Tier 4: tidy-ups (only when convenient)

### DEAD-01 — Unused code and unreachable modes
- **Evidence:** 41 runtime MonoBehaviours with no reference (list in `01-game-overview.md` §10); unreachable modes (§3).
- **Sev / Conf:** Low / High. **Effort:** S–M. **Regr:** Low (but the scan can miss string or `AddComponent`
  references).
- **Solution:** move them into an `Assets/_Legacy` folder excluded from builds, or a git branch. **Ask before deleting
  anything.** Keep Paint Bees and Special Stage 3 as user assets.
- **Acceptance:** the project compiles, and the bot full run is unchanged.
- **Verify:** offline compile check plus the bot.

### DOC-01 — The project docs have drifted from the build
- **Evidence:**
  - `TIPS_TO_EDIT.md` says 33 tips, but the board has 34.
  - `SPECIAL_STAGES_2026-12-10.md` and `GATES_PLAN.md` describe an old gate 2 and old runner timings.
  - The playmaker skill's `fairy reward` step is unreachable.
  - The memory note "Assets/Scripts is legacy" is stale.
- **Sev / Conf:** Low / High. **Effort:** S. **Regr:** none.
- **Solution:** update the four docs; point them to `docs/audit/01-game-overview.md` as the current map.

### LOG-01 — 380 Debug.Log calls ship in builds
- **Evidence:** 380 `Debug.Log*` lines in 106 files; `SpiderBrain.cs:5525,5535` interpolated strings;
  `m_StackTraceTypes` decoding unresolved.
- **Sev / Conf:** Low / Medium. **Effort:** S. **Regr:** Low.
- **Solution:** a `[Conditional("UNITY_EDITOR")]` wrapper for chatty logs. Keep the warnings and errors.
- **Acceptance:** a release build's player log has fewer than 50 lines per run.

### WORK-01 — BUILT 2026-12-22 (the developer runs the menu and saves the scene) — The "WORKING SITE / can't guarantee the fun" notice in paid gates
- **Evidence:** the `Path N ON` notice (the flow survey; the user chose to keep it).
- **Sev / Conf:** Low–Medium (it reads as "unfinished" in reviews) / High. **Effort:** S.
- **Solution:** the developer decides: keep it, reword it as a playful "Bonus zone!", or remove it for release.
- **Decided (user, 2026-12-22): reword it playfully.**
  - Keep a card on every gate visit, but as a tease, not a warning.
  - The working text is "BONUS ZONE! / Extra hard. Extra weird. Good luck!"; confirm the exact words with the user when
    building.
  - The change goes through the existing re-runnable menu, `Menus/Editor/PlayGroundNoticeSetup.cs` (Title/Body).
- **Built 2026-12-22:** "BONUS ZONE! / Extra hard. Extra weird. / Good luck! Love u!" (the user's pick). The menu, now
  "Gates: Bonus Zone Notice", rewords the old notice in place. The scene isn't saved yet.

### PHYS-01 — Convex-mesh and tween warnings
- **Evidence:** bot console: convex hulls above 256 polygons on `pumpkin_0`, `pumpkin_ev`, `Skull_3`, `pumpkin_mu` and
  `Giant_Skul`; `TweenPosition` destroyed-before-end on `Gate.000-003_Trigger`.
- **Sev / Conf:** Low / High. **Effort:** S. **Regr:** Low.
- **Solution:** give those meshes simple collider proxies (sphere or capsule; this also helps CPU), and stop the gate
  tweens before their objects are destroyed.
- **Acceptance:** 0 such warnings in the bot log.

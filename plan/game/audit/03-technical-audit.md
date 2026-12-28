> Reference copy • [Open current project source](../../../docs/audit/03-technical-audit.md). If the files differ, use the current source.

# 03 — Technical audit

**No profiler data was available.** `ProfilerCaptures/` is empty, and no headset or device capture was taken for this
audit. Every timing number below is quoted from the project's own notes or bot reports (Editor numbers), and is marked
that way.

Labels:
- **MEASURED**: read directly from settings, counted in code, or reported by `PlayThroughBot`.
- **SUSPECTED**: an inference that needs profiling or a playtest.

Counts cover the 507 runtime `.cs` files in `Assets/Scripts` (150,468 lines, `*/Editor/*` excluded). They do not
include `Assets/PlayMaker Custom Actions`.

## 1. Settings that matter (MEASURED)

| Area | Setting | Value | File |
|---|---|---|---|
| Physics step | Fixed timestep | **1/90 s** (1568000/141120000) | `ProjectSettings/TimeManager.asset` |
| | Maximum allowed timestep | **0.333 s** | same |
| | Solver iterations / velocity iterations | **12 / 3** (Unity default 6 / 1) | `DynamicsManager.asset` |
| | Auto sync transforms | off (code calls `Physics.SyncTransforms()` 38 times) | same |
| | Reuse collision callbacks | on | same |
| Display | `targetFrameRate`, `fixedDeltaTime`, display refresh rate | **never set in code** | grep |
| Rendering | Quality index for Standalone + Android | 0, "Performant" | `QualitySettings.asset` |
| | URP-Performant | **MSAA 4×, HDR on**, render scale 1, SRP Batcher on, main shadows 1024, **additional-light shadows on (atlas 2048)**, shadow distance 50, 1 cascade, 4 lights per object, Adaptive Performance on | `Assets/Settings/URP-Performant.asset` |
| | Post-processing | Vignette, Tonemapping, ColorAdjustments, ShadowsMidtonesHighlights (+Bloom in `_DEAD`); one scene camera has post-processing on (not confirmed to be the XR camera) | volume profiles |
| | XR render mode | single-pass instanced; Android Vulkan only; Foveated Rendering feature on, **no script sets a foveation level** | OpenXR settings |
| Scripting | GC | incremental on | `ProjectSettings.asset` |
| | Android backend | IL2CPP (Standalone defaults to Mono) | same |
| | Log stack traces | `m_StackTraceTypes` = `01 01 00 01 01` (Error, Assert, Warning, Log, Exception). My decoding: Warning = none, Log = script-only. The tech sweep read it as both off. **Unresolved; check in the Player settings UI.** | same |
| Audio | Real / virtual voices | **32 / 512** | `AudioManager.asset` |
| | DSP buffer | 1024 (higher latency, lower CPU) | same |
| Editor | Enter Play Mode Options | off (a domain reload runs on every Play) | `EditorSettings.asset` |
| Enemy cap | `EnemyLimit` | maxOnPC 20, maxOnQuest 12 | scene |

## 2. CPU, per-frame work and garbage

**MEASURED counts:**

| What | Count |
|---|---|
| `Update` / `LateUpdate` / `FixedUpdate` | 216 / 83 / 38 |
| `FindObjectsOfType` / `FindObjectsByType` | 83 lines in 54 files |
| `FindFirst/AnyObjectByType` | 133 lines |
| `GameObject.Find` / `FindWithTag` | 14 lines |
| `GetComponent` | 857 lines |
| `GetComponents…InChildren` / `InParent` | 670 lines |
| Allocating physics queries vs `NonAlloc` | 20 vs 65 |
| LINQ | 7 files |
| `new List<` | 264 |

**Verdict (MEASURED by reading):** the code is mostly allocation-aware.
- Most searches are cached or throttled: `KnightArmorHider` 1 s, `SlimeKit.Fists` 2 s, `GlovePickup` 1 s,
  `StoryEnding` 0.25 s.
- The bug brain uses NonAlloc buffers (`SpiderBrain.cs:1189-1219`).

**Hot spots (MEASURED in code, impact SUSPECTED):**
1. `PlayGround/CauldronDefence.cs:698,714`: `IngredientAbout()` runs `FindObjectsByType<CookingIngredient>` **every
   frame** while a recipe is missing a pumpkin (gate 1 only).
2. `PlayGround/LaughingPumpkin.cs:353 → Grounded():1043-1049`: `Physics.RaycastAll` every frame when slow.
   `LaughingPumpkin` is switched off while `CauldronDefence` runs (`CauldronDefence.cs:48`), so this is probably cold in
   the current build.
3. `PlayGround/RunAwayPumpkin.cs:1398 RefreshCrowd`: runs about once a second and costs `FindObjectsByType<Rigidbody>`,
   plus a `name` string allocation for every rigidbody, plus an allocating `OverlapSphere` (1421). It runs on the
   **main-run** stage pumpkins (Pumpkin_0/1/2/4/6) while they flee.
4. `Common/EffectPool.cs:82`: every `Play()` allocates through `GetComponentsInChildren<ParticleSystem>()`. There are
   214 call sites. That is small per call, but it happens on every hit splash and smoke puff.
5. `Gates/GateRun.cs:435-459` and `BallValley/BallValleyGate.cs:1140-1157`: they build the HUD string with
   `string.Format` every `LateUpdate`. `Bonus/DarumaStage.cs:974` does `ToString()` every frame.
6. `SpiderBrain.cs:4890 ScanThreats`: about 30 Hz per bug, an OverlapSphereNonAlloc with radius 4 on all layers, plus
   a `GetComponent<NavMeshAgent>` for each rigidbody it finds. With 20 bugs that is about 600 queries a second. The
   shared 48-slot buffer can truncate in cluttered rooms. That only costs dodge accuracy, not correctness.
7. Whole-scene `FindObjectsByType<Transform/MonoBehaviour/Renderer/Light>` and `Resources.FindObjectsOfTypeAll` scans
   at stage and story transitions:
   - `DarumaStage.cs:1141,1685,1725`
   - `ShootingSlimesStage.cs:711`
   - `CauldronDefence.cs:1277`
   - `GreenPathRun.cs:209,574`
   - `StoryDarkWalk.cs:161-177`

   **SUSPECTED** frame spikes at those moments, which is when the view is often moving (a teleport or fade).

**Spawn hitches (Editor numbers from the notes):**
- Room furniture sets took 97–162 ms; they were fixed with `StaggeredSpawn` (mini room 162 → 32 ms, bedroom 103 → 7 ms).
- Enemy and piece bursts take 10–17 ms; pooling was suggested and never done.
- One 879 ms arena-spawn frame was logged (`NOTES_Next_Time.md:587`).
- The pumpkin tree spawn takes 42–70 ms.

A hitch over about 11 ms drops a frame at 90 Hz. A 40 ms+ spike in VR is a visible judder.

## 3. GPU (SUSPECTED, measure first)

- **HDR + MSAA 4× + post-processing** on Quest forces an intermediate target and a resolve/blit. This is probably the
  largest single GPU cost.
- **Additional-light shadows:**
  - Point-light shadows cost 6 faces each.
  - The scene has 4 Mixed point lights with hard shadows.
  - Prefabs hold at least 101 lights, 46 of them realtime points and 12 shadowed.
  - Code adds 14 more lights with `AddComponent<Light>`.
- **Christmas content** (from the notes):
  - 326 snow caps, about 43k triangles.
  - Up to 1,400 snowflakes plus 200 glints **in every room** (`Resources/Themes/Xmas_Snowfall.prefab`;
    `ThemeSnowfall.everywhere = true` is a user decision).
  - The roadside adds 27,460 triangles and 25 draw calls.
  - These are transparent particles near the face; their max size of 0.05 limits the overdraw.
- **The foveation level is never set.** The OpenXR feature is on, but its level is unverified.

## 4. Physics: tunnelling, missed and duplicate hits

**MEASURED:**
- 1,521 prefab rigidbodies are Discrete, 154 Continuous, 30 ContinuousDynamic and 33 ContinuousSpeculative.
- Interpolation is off on 1,579 and on for 159.
- 175 prefabs have an `XRGrabInteractable`: 145 VelocityTracking, 179 throw-on-detach.
  - Their rigidbodies are mostly Discrete (218 of 283).
- Melee weapons are Speculative.
- The fist ball is Speculative and the flying fist ContinuousDynamic.
- Arrows, air blades and Skull Gun bullets are ContinuousDynamic.
- Bugs are kinematic and Discrete.

**Hit pipeline:**
- Hits come from `OnCollisionEnter` (`EnemyHitDamage`, `Fist.Punch`, `WeaponWear`, `HitRumble`).
- Velocity sampling is used only in `FairHits` and `SwordAirBlade`.
- Duplicates are prevented by a per-hitter 0.3 s cooldown dictionary (`EnemyHitDamage.cs:47,396,617-630`), plus a
  0.5 s repeat guard in `FairHits` and a `dead` flag.

**Risks:**

| ID | Risk | Type | Why |
|---|---|---|---|
| P1 | Thrown Discrete objects tunnel through small kinematic Discrete bugs or thin walls | SUSPECTED, acknowledged in code | `PlayerLevel.maxThrowScale` tooltip; 187 "stuck"/"never stuck" safety-net comments, e.g. `Locomotion/LostOutOfRoom.cs` |
| P2 | A held weapon sunk into a body (`HeldPassThrough`) gets no new `OnCollisionEnter`, so the follow-up swing misses | SUSPECTED | contact-modification design |
| P3 | 90 Hz physics on a 72 Hz Quest (the default when nothing sets the refresh rate) or a 120 Hz PC headset: 1 or 2 steps per frame, or 0. With 91% of bodies not interpolated, props and held items may judder | SUSPECTED | settings above |
| P4 | Max allowed timestep 0.333 s: after a 100 ms spawn hitch, physics runs about 9 steps in one frame, which lengthens the hitch (spiral) | SUSPECTED | settings above |
| P5 | Solver 12/3 costs about 2–3× per contact pair. It helps stacks (Jenga, debris) but costs CPU on Quest with debris piles | SUSPECTED | `DynamicsManager.asset` |
| P6 | The fist's `handVelocity` is estimated from pose deltas and not clamped (`Fist.cs:1512`). A tracking glitch could spike one punch. Mitigated by `min(relativeVelocity, handVelocity)` (`:1049`) and the `MaxSpeed = 25` clamp | SUSPECTED, low | code |

## 5. Object lifecycle, pooling and room cleanup

**Churn (MEASURED):**
- 281 `Instantiate`, 647 `Destroy`, 281 `new GameObject`.
- 133 `AudioSource.PlayClipAtPoint` calls and 95 `AddComponent<AudioSource>` lines. The many `PlayAt` helpers each make
  a GameObject per sound.
- **Enemies are never pooled.** `KeepSpawning`, `SpawnRandomCount`, `SpawnFromBarrels`, `WaveRush`, `WallPortal`,
  `BugMerge`, minions, chaos rebirths and web balls all `Instantiate`.
- The only bug pool, `Enemies/SpiderPool.cs`, is unused.

**`EffectPool`** is the one runtime pool. It warms shaders and caps particle size. It **has no upper bound** and never
shrinks: a burst adds copies for good, until the scene reloads.

**Cleanup:** spawned objects are parented to the PlayMaker global `CurrentlySpawnedStuffs` (85 references in 56 files),
which the GAMESTAGES clean-up states clear.

**Leftovers the bot measured** (`Exports/Tests/PlayThroughBot_2026-12-17_0936.md`, `_1029.md`):
- Room 6 (`clean it`): 9 `pumpkin_growing`, 2 `Fat_Pumpkin_Enemy`, `Pumpkin_Tree`, `Pumpkin_On_Tree`, and
  `Pumpkin_Tree - Keep Out` were still present. A `Weapon_Wooden_Sword` and a `Hammer_Broom` sat at the **scene root**.
  68 more objects were marked as kept on purpose.
- Room 5: `Block_Gate_Pack` ×2, `Block_Gate_Pack_2` ×2, `Jenga_Block`, `Lair_Jar_Huddle`, and `Boss_Ground_Blast`
  (Effect Pool).
- Scene root at the end of the run: `Player Buffs`, `Candy Helmet`, `Story_Seed_Voice`, `Story Ending`, plus 5
  Green Path objects. Several of these may be meant to persist (buff and story singletons). **Not verified which are
  intended.**
- Gates run: 2 × `Magic_Bow` and a `Cooking Rewards Notice` at the scene root, which no clean-up removes.
- Web balls are Instantiated with no parent (`SpiderBrain.cs:4641,4721`), but they destroy themselves after 4 s.

**Coroutines:** 232 starts against 43 stops. None is started on another object, so they die with their owner.

**DontDestroyOnLoad:** 19 calls. The scene reload for Re-Dream and reset (`PauseMenu.cs:362,410`) keeps these.

## 6. Event subscriptions and statics

**MEASURED:**
- 92 `static event` declarations and 116 static collections.
- 142 `SubsystemRegistration` static resets.
- Domain reload is on in the Editor, but **builds reload the scene at runtime**, so a static event that keeps an
  instance subscriber leaks in builds.
- Of 112 `+=` and `-=` pairs, 13 are unmatched:
  - 9 are in `Steam/Achievements.cs:142-162`: static-to-static, guarded by `hooked`. This is by design.
  - **The real leak is in `Save/SaveManager.cs:544-545`:** `BonusScores.Changed` and `WhackScores.Changed` are added in
    `Subscribe()` but are missing from `OnDestroy()` (lines 376-388). Each scene reload keeps a dead SaveManager (and
    what it references) reachable, and its `MarkChanged` keeps firing. The impact is small, and it grows by one per
    restart.
  - `Gates/GateBossFinale.cs:67`: `Boss.Broken += OnBroken` has no `-=`. It is instance-to-instance, and the script is
    effectively unused.
- UnityEvent `AddListener` against `RemoveListener` is 97 to 45. XRI select-entered/exited listeners are 25/23 added
  against 19/17 removed. Most are on the owner's own components; I did not audit each one.
- **Enemy code:** all static subscriptions are balanced. `SpiderBrain` subscribes 3 static events per bug, so every hit
  runs an O(N) filter across all live bugs. N ≤ 20, so this is fine.

## 7. Save/load: corruption and progression blockers

**MEASURED, solid overall:**
- Writes are atomic (`.tmp` + `File.Replace` with a `.bak`; `SaveManager.cs:625-647`).
- Reads fall back to `.bak`, and an unreadable file is kept as `.damaged`.
- `SaveNow` refuses to write before anything has loaded.
- Saves are debounced, retried after 5 s, and written on focus loss, pause and quit.
- There is one empty catch, around the `.damaged` copy (`:572`).
- Play tests use their own profile (`_test_bot` / `_claude_bot`).

**Risks:**

| ID | Risk | Type |
|---|---|---|
| S1 | When the main file is damaged and `.bak` is good: the `.bak` loads, then `ReadSlot` calls `SaveNow()` at once (`:528`), and `File.Replace` turns the **damaged** main file into the new `.bak`. One good copy is left, with no `.damaged` kept | MEASURED logic, low likelihood |
| S2 | When both copies are damaged: the menu shows "Damaged" (`SaveSlotMenu.cs:288`), but picking the slot starts fresh at once, with only the main file kept as `.damaged` | MEASURED |
| S3 | No migration. `version = 1`, and a newer version only warns. `JsonUtility` silently drops renamed fields, so a rename in `SaveData` loses progress | MEASURED (design) |
| S4 | JSON that parses but is empty (`{}`) loads as defaults with no warning | SUSPECTED |
| S5 | **Progression:** a death with no revive started a new run (changed 2026-12-22: back to the last checkpoint). A quit at CP Boss, or in any gate, loses that progress (`NoResume`; gates set no checkpoint). These are design facts, not corruption, but players may report them as "lost save" | MEASURED |
| S6 | Possible sequence skip: a room runner that grows into `pumpkin_boss_Z` and dies sends the global `Win` with no state check (`PumpkinBossBrain.Gone()` 2998-3016). The history notes record "gate 1 ended at the ending once" | MEASURED code, intent unknown |
| S7 | `Thank For Playing` waits on `GAMEOVER`, which only punching the end chest sets. There is no timeout | MEASURED, low |
| S8 | GAMESTAGES has unreachable states: `fairy reward`, `Gate 3 Pick`, `Tween PlayGroundZ To Boss` → `Boss PG`. They are dead, but harmless | MEASURED (flow survey) |

## 8. XR tracking and interaction edge cases

- **There is no tracking-loss handling** (MEASURED): 0 references to `isTracked`, `TrackingState` or `InputDevices`.
  When a controller loses tracking, its fist ball, held weapon and `handVelocity` keep acting on stale or jumping poses
  (SUSPECTED).
- **Gesture input:**
  - The level-up opens only by the arms-wide → fists-bump-twice gesture (`FistBump.cs`), a user rule.
  - The guard shield is the fists-up pose.
  - The two-palm Fairy beam needs both palms (a user rule).
  - These can collide with normal combat motions. The notes claim the level-up has a "never by accident" guard; this
    needs a headset check.
- **Grab stack:** XRI VelocityTracking, plus `CarryHeldThings` (order −200), plus `HeldSwingLimit` (order 50), plus
  `GentleFarGrab`, plus `HeldPassThrough`. Edge cases to test: a grab during teleport or snap turn, grabs while webbed,
  a scripted launch while holding, and a two-handed grab with the hands swapping.
- **Height:** an offset only. There is no floor calibration or seated mode, and no first-run prompt.
- **Turning:** snap only in the shipping game (`SetTurnTypeFromPlayerPref.cs` reads a pref that only the non-shipping
  `1 Start Scene` writes).
- **PC controls** are `#if UNITY_EDITOR` (MEASURED), so they cannot leak into builds.

## 9. PlayMaker ↔ C# synchronization

**MEASURED exposure:**
- 198 `PlayMakerFSM` references in 99 files.
- 79 `FsmVariables.GlobalVariables` lines and 70 `Find/GetFsm*` lines, 72 of them with string literals.
- 46 `SendEvent`, 45 `ActiveStateName` and 49 `FsmName ==` comparisons.
- 150 serialized string fields hold FSM, state or event names.
- About 624 FSMs live in the scene, and about 2,848 across 477 prefabs.

**Mitigations already in place:**
- `Common/GameStages.cs` centralises GAMESTAGES access with `Find` and a warning.
- `EnemyHitDamage` finds health by `FsmName.EndsWith("Health")` and warns when it is missing.

**Risks:**
- `Weapons/Blast.cs:130` uses `GetFsmFloat("health")`, which **creates** a dummy variable if the name is missing. That
  is a silent failure.
- Literal state names are hard-coded in `Menus/GameOverHold.cs:67-68` ("Game Over", "Recreate", "Checkpoint?",
  "Walk Tuttorial", `StartsWith("CP ")`). Renaming a state breaks the game-over fade silently.
- `ActiveStateName` comparisons and `SendEvent` to a missing event fail **silently**.
- No automated validator checks that the referenced names exist. The bot catches some of them indirectly.
- The project skill warns that PlayMaker edits are lost to serialization traps unless they are made through
  re-runnable menus. That is a process risk for every FSM change.

## 10. Audio and visual feedback conflicts

**MEASURED:** 32 real voices. There are 133 `PlayClipAtPoint` and 95 `AddComponent<AudioSource>` sites. Only 9 files set
an `outputAudioMixerGroup`. Loops add to the load: non-stop boss laughs, bug wing buzz (`WingBuzz`), `FightMusic`, the
music playlist (`Audio/PlaylistPlayer.cs`), and the low-health heartbeat.

**SUSPECTED:**
- In a 20-bug room with a boss, a wave rush, explosions and music, hit sounds can lose voice priority and get culled.
  The most important feedback ("I hit it") goes quiet at the busiest moment.
- Most one-shots have no priority or mixer group set, so Unity's default priority decides.
- A DSP buffer of 1024 adds about 21 ms of output latency on top of the frame latency for impact sounds.

**Visual (SUSPECTED):**
- Hit splash, damage numbers, stun stars, smoke, red blink, chaos aura, rare-bug purple puffs, snow glints and
  fireworks can all overlap at the same spot.
- The notes already cut smoke size and the white break flash. A headset check is needed for clutter in boss and
  room-rush moments.

**Haptics (MEASURED):** `HitBuzz.OnlyDamage = true` silences every non-damage buzz. This is the user's rule. The side
effect is that the shop's legendary buzz and the Skull Gun overheat warning buzz never play, so the overheat warning
relies on `HitBlink` and sound alone.

## 11. Automated testing and PlayThroughBot coverage

**MEASURED:**
- There are **no** `[Test]` or `[UnityTest]` tests and no test asmdef. `com.unity.test-framework` is installed but
  unused.
- There is no CI configuration.
- `Assets/Scripts/Testing/Editor/PlayThroughBot.cs` (1,447 lines) is menu-driven only. Its modes are Start,
  Gates Only and Main Game Only.
  - How it plays: god mode, its own save profile (deleted afterwards), punches at player strength, never dodges, and
    takes stall shortcuts after 150 s.
  - What it reports: the stage log, per-room leftovers, and Console warnings and errors.
  - It has **no batch-mode entry point**.
- There are 20 reports from 2026-11-26 to 12-17. The latest full run covered **71 of 123 GAMESTAGES states**.
  - Not seen: `Game Over`, the death/revive path, the checkpoint resume states (`CP …`), `Door Shortcut`, the demo
    states, gate exits, and several Chaos/Smoke variants.
  - The gates are covered mostly through shortcuts.
  - Gate 1 Shooting Slimes was never reached in its real flow.
- Console findings in that run:
  - 12 missing Steam stats (the Steamworks side isn't set up yet).
  - 4 convex-mesh 256-polygon warnings (`pumpkin_0`, `pumpkin_ev`, `Skull_3`, `pumpkin_mu`, plus `Giant_Skul` in the
    gates run).
  - 4 PlayMaker `TweenPosition` "object destroyed before tween ended" warnings on `Gate.000-003_Trigger`.
- `Common/SlowFrameLog.cs` is created in builds and logs slow frames and GC collections. It is the right tool for real
  numbers, but **no captured on-device output was found**.

## 12. Long play sessions

**Things that grow until the scene reloads (MEASURED):**
- `EffectPool` copies.
- Runtime `new Material` instances with no `Destroy`:
  - `Rooms/PicturePuzzle.cs:979,1208,1389,1475`
  - `Enemies/PumpkinBossBrain.cs:3850,3901`
  - `Combat/SeedLoss.cs:122,131`
  - `Rooms/RandomPuzzlePicture.cs:145`
  - `StoryLight`, `GreenPathDarkness`, `StoryDarkWalk`
- The `SaveManager` subscription leak.
- `Resources.UnloadUnusedAssets` is never called.

**Bounded (MEASURED):**
- `DamageNumbers`, which is pooled and capped.
- `EnemyHitDamage.nextHitBy`, which is pruned once it passes 16 entries. The prune itself allocates.
- `Resources.Load`, which only loads cached settings.

**The restart loop:** the ending goes to `Restart Loop` inside the same scene, not a scene reload. A player doing several
runs in one sitting keeps everything that run-to-run cleanup misses (the leftovers in section 5) and everything that
grows (above). **SUSPECTED; needs a 60–90 min session with `SlowFrameLog` and the Memory Profiler.**

**Logging (MEASURED):** 380 `Debug.Log*` lines in 106 files, none `[Conditional]`. All of them run in builds. Most are
rare events; `SpiderBrain.cs:5525,5535` logs interpolated strings on every courage change.

## 13. Other observations

- **Unused code (MEASURED by GUID scan):** 41 runtime MonoBehaviours have no scene, prefab or code reference, including
  the whole legacy `ShadowMonster`/`MonsterManager`/`*State.cs` cluster and the old jam-template scripts. Built but
  unreachable modes are listed in `01-game-overview.md` §3. They cost compile time and reading time, and can confuse
  future work. Some of them log heavily (`Items/Weapon.cs`, `DoorLock.cs`).
- **Doc drift (MEASURED):**
  - `TIPS_TO_EDIT.md` says 33 tips; there are 34.
  - `Exports/Special_Stages/SPECIAL_STAGES_2026-12-10.md` and `Exports/Gates/GATES_PLAN.md` describe old gate 2 and
    runner timings.
  - The playmaker skill says `wait` → `fairy reward` (sends Win), but `fairy reward` is unreachable on disk.
- **Steam:** 53 achievements and 29 stats are coded. **None is created on Steamworks yet**, and the code has never been
  run with Steam open.
- **Security housekeeping (outside scope):** `HORIZON_BUILD.md` says the Android release keystore password is stored in
  plain text at `Builds/Signing/password.txt`. `Builds/` is git-ignored, but the file is not encrypted. Back it up and
  keep it private.
- **Working tree at the time of this audit:** uncommitted changes to
  `Assets/PlayMaker/Editor/Resources/EditorStartupPrefs.asset` and
  `.claude/skills/blender-429r/references/past-jobs.md` (both made outside this audit). The notes say the 12-17 work
  is "NOT committed". This audit did not commit anything.

## 14. What I could not verify

- Real frame times, GPU cost, memory growth and GC spikes, on any device.
- The Quest display refresh rate at runtime, the actual foveation level, and which camera has post-processing on.
- Whether the bot's leftover objects are intended to persist.
- The exact EnemyManager wave sizes and stop conditions inside their FSMs.
- Whether EM4 "Bee Swarm" keeps spawning onto the rooftop after gates 2 and 3.
- Whether `Rooftop_Base_Z`'s old `Cockroach.prefab` reference and `Web_Ball_On_FleaBig`'s Flea are live.
- Any behaviour that only shows up in a built player (as opposed to the Editor).

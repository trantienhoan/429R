# 429 | Overnight implementation • Hide and Seek and Snowball War

**28 December 2026 • Approved direction. Claude Code, implement and test in the project tonight.** Snowball War replaces Return to Sender in the Living Room. This file takes precedence over the old duel and Pillow Fort instructions in [the balance brief](429-Hunt-and-Balance.md). Keep the existing [playtest evidence](429-Playtest-2026-12-28-for-GPT.md) and [layout diagrams](429-Hunt-Layouts.html) for reference. Proposed numbers below are initial playtest values.

## Overnight queue

1. Inspect current changes, active Unity scene, running work and console. Continue any partial implementation. Preserve other edits, open scenes and save slots. Use one Unity Editor session. Do not launch another copy, close another worker’s session or overwrite unsaved user changes. Work on independent code and tests while the Editor is busy.
2. Prioritize **a playable Snowball War** in the existing furnished Living Room. Get one opponent, a throwable book, cover destruction and the objective handoff working before scaling to waves. Then finish the hat choice and Midnight Reading prototype. Compile and run focused tests after each change.
3. Start the Step 4A skull models at the first Unity wait or immediately after Snowball War. This work is independent of the Bedroom checkpoint. Continue through boxing, seasonal pictures and testable challenge tuning. Prepare the new portrait as a preview and test its binding separately until the owner sees it. Keep the other seven layouts at measurement and validation stage pending the Bedroom playtest.
4. If a change fails, isolate it behind its own setting and continue the remaining safe work. Avoid global scene rewrites, unrelated upgrades, destructive resets, external publishing and player builds. Use disposable test data. The owner makes builds. Record what actually ran.
5. Before stopping, write **plan/game/429-Morning-Report.md** with features enabled, files changed, exact Editor menu paths to force each test, logs, screenshots, measured results, untested cases, rollback per feature and blockers. Include the short headset route at the bottom of this file. No fabricated results.

## The steps

| Step | What changes | How we know it worked |
|---|---|---|
| **1. Make hide and seek worth picking** | One of the two hats is always hide and seek. It pays like the challenges. The same challenge never comes twice in a row | The owner picks it at least sometimes |
| **2. One great hide-and-seek room** | One new Bedroom layout. He must be found 2 times on a first run and 3 times after a win, and he laughs and escapes in between | **The owner plays it in the headset before any other layout is built** |
| **3. Snowball War and boxing** | Replace the seal challenge with a furniture fight. Tune Living Room Expert separately | Defeat the throwers using any ordinary attack. Expert boxing aims for 55 to 75 s |
| **4. Skull remodel and seasonal pictures** | Build and integrate the Castle skull family, starting with the two hat reveals. Update both Storage pictures | Mesh and prefab checklist, before and after views, interaction checks |
| **5. The other layouts** | Seven more, two new ones per room in total | Only once step 2 feels good |
| **6. Bigger challenges and the rooftop** | GPT's numbers per level, and more bugs going for the tree | Three runs on Defence I, measured |

Each step can be switched off on its own.

## Starting targets for testing

| Question | GPT's answer, used in this plan |
|---|---|
| How long should a room last? | First run 30 to 45 s, Defence I 45 to 65 s, without a clock |
| May a run get longer? | Yes, by about 2 minutes |
| The pumpkin king's picture? | New at Christmas only. Halloween keeps it |
| Boxing on which levels? | Easy stays, Hard a little tougher, Expert clearly tougher |
| 300 to 500 health? | Stays. Measure the rooftop first |

## Where the brief doesn't fit the game

### 1. The player does not walk in through a door

GPT's drawings have an entry at the bottom. In the game the player already stands near the middle, at the hat table (0.1 m left, 1.7 m back from the centre), and the room appears around them. So:

- **Four layouts put furniture almost on top of the player.** The nearest piece is 0.35 to 0.65 m away in Dinner Party, Reading Nook, Midnight Reading and Moving Day. Those middle pieces must move.
- **23 of the 24 hiding places are on the same side of the room.** After one run, players would know where to look. Half of the layouts should be turned round.

### 2. Some hiding places don't hide him

Claude measured the real furniture where the project has it, and guessed the heights of crates, blocks, pillows and toys. Then he was checked from the player's spot with two eye heights: 1.0 m (how the owner plays) and 1.6 m (a standing player).

| Layout | Well hidden at 1.0 m | Well hidden at 1.6 m |
|---|---|---|
| Storage, Book Lanes | 3 of 3 | 3 of 3 |
| Storage, Moving Day | 2 of 3 | 1 of 3 |
| Bedroom, Pillow Fort | 1 of 3 | **0 of 3** |
| Bedroom, Midnight Reading | 3 of 3 | 1 of 3 |
| Living Room, Dinner Party | 3 of 3 | 2 of 3 |
| Living Room, Reading Nook | 3 of 3 | 3 of 3 |
| Playroom, Twin Forts | 2 of 3 | 2 of 3 |
| Playroom, Crooked Castle | 2 of 3 | 1 of 3 |

"Well hidden" means at least three quarters of him is covered.

**So step 2 starts with Midnight Reading, not Pillow Fort.** GPT wanted Pillow Fort first, but it is the weakest one: he can be seen from the start. Pillow Fort comes later with a taller fort. In Midnight Reading the desk leaves the middle and the bed's side gets something taller.

### 3. Some gaps are too narrow

GPT asks for 1.2 m walkways, but its own drawings have gaps of 0.2 m (desk and barrels in Moving Day, bed and pillows in Pillow Fort) and 0.35 m (shelf and crates in Book Lanes). Every gap must be either a real path or clearly closed.

### 4. Boxing: tougher numbers alone won't do it

GPT's x1.30 would turn a 24-second K.O. into about 31 seconds, not 55 to 75. The likely bigger cause is in `PumpkinBoxer.cs`: a hit to the head counts **double** whenever he is open, taunting, winding up, throwing, stepping in, recovering, or holding his guard low. So a lot of good hits count double.

On Expert, only a hit during his wind-up or throw, or right after a parry, should count double. Then measure, and only then raise the numbers. This is for the living-room match only.

### 5. Things that are simpler than the brief says

- **Pay:** the sign and the payment already use the same number. The plain Bedroom and Living Room go from 10 to 20 Wraps (23 on Defence I, with 3 candies).
- **The hats:** the first hat is always a challenge today. The second one simply becomes hide and seek.
- **His hiding:** he already looks for a spot the player can't see, wherever the furniture stands. So a new layout works without fixed hiding points. Only the "found, laughs, escapes" part is new.
- **The first visit to the Storage** is already the plain room, as GPT asks.

### 6. Extra bugs stay small, on purpose

GPT adds only one bug after a challenge on Defence I, and none in the Bedroom. That is right: the owner fell to 0 in the Bedroom twice, and in run 1 lost about 345 health in the Living Room and 385 in the Playroom. The fights bite. What needs work is the part before them.

## Step 2 in detail: one great room

1. The room appears. He is not in sight. A laugh comes from behind something.
2. The player looks round, moves things, and finds small surprises in wrong places: a wrapped sweet, a tiny skull, a stunned spider. They give a laugh, not extra power.
3. **Found:** a hit or a grab cracks him. He laughs, puffs away and hides somewhere else, with a different face each time.
4. **Last find:** he is the real one, with his normal health. When he breaks, the room goes on as it does today.
5. **Stuck?** After 8 seconds he laughs, after 16 he peeks longer, after 25 he moves closer. No clock, nothing to lose.

Must stay true: a lost head comes back at the same stage. An escape never pays, never drops the seed and never ends the room. If all the furniture is smashed, he stops escaping. The normal and Chaos layouts stay as they are.

## Step 3A • Snowball War

**Hat title — SNOWBALL WAR.** One line underneath, “Knock out the snowmen. Throw anything!” Halloween uses **PUMPKIN WAR** and “Knock out the pumpkins. Throw anything!” Keep the Knight board, existing hat colours and existing payout. Show remaining enemies with the existing progress display. No floating seals, plant to guard, purple diamonds, mandatory parries or loose-ball objectives.

### The first ten seconds

A snowman peeks over the sofa in front of the player, waves a snowball, laughs, winds up and throws. Telegraph the first throw for at least 1.2 s and aim it at nearby cover for a harmless introduction. Leave him exposed long enough for an easy answer. A book and a light throwable should already be in reach on either side. The first clean hit knocks his hat askew, he tumbles out and the counter changes. A second face peeks over a different piece of furniture. Teach this entirely through play. No forced camera turn or tutorial pause.

### Rules and initial tuning

| Level | Opponents in total | Maximum active | Global minimum seconds between launches | Normal wind-up / flight in seconds | Expected active time |
|---|---:|---:|---:|---|---|
| First run | 3 | 2 | 2.4 | 1.2 / 1.5 | 18–30 s |
| Defence I | 5 | 2 | 1.9 | 1.0 / 1.35 | 25–40 s |
| Defence II | 7 | 3 | 1.55 | 0.9 / 1.2 | 35–50 s |
| Defence III | 9 | 3 | 1.3 | 0.85 / 1.1 | 40–60 s |

- Start with one visible opponent. Fill vacancies from a queue after a short stagger. No more than three active opponents or two airborne hostile balls. Use one shared launch scheduler. The table sets pacing goals, never minimum durations. Do not slow down a skilled player.
- A deliberate fist, melee strike, weapon shot, thrown prop or redirected projectile can score. Small opponents fall in one solid hit. On Defence II and III only, trial one visibly armoured two-hit opponent per encounter. A caught and returned ball removes both hits or breaks through to the enemy behind light cover. Keep catching optional. No return combo, bonus currency or compulsory technique. Respect normal powerful weapon hits.
- Validate ownership, speed and collision using the existing weapon and throwable rules. Deduplicate one impact across child colliders and callbacks. Room construction, stationary contact, unowned falling debris and out-of-bounds despawns never award a defeat. Allow a deliberately thrown chair to sweep multiple distinct targets once each. A ball held by the player immediately becomes safe. No damage from a spent ball on the ground. If it hits scenery it crumbles. A deliberately thrown captured ball still works.
- Use existing light enemy projectile damage as baseline. Start at half that damage on the first run and normal damage on Defence I+. Apply the existing Defence multiplier once. No camera shove, new haptics, forced crouching or hits from behind. Allow a short recovery after taking damage. Slow the next volley if the player struggles. Do not scale to current HP.
- After a throw, expose the face for at least 1 s before ducking. Recover, peek, aim, throw, react, optionally move to new cover. On Defence I introduce one move after missing. On II use harmless feints and alternate sides. On III allow one clearly telegraphed oversized snowball per encounter with a slower arc, no simultaneous throws and no instant kill. Never dodge every well-aimed throw.
- Choose valid cover from the current layout after props settle. Check sightlines at tracked eye height and an unobstructed path from release point. Start in the forward field of view. Use current tracked head and upper torso at release, with a bounded aim offset. Lock the trajectory at release. Do not track a moving player mid-flight or aim at the rig origin. Handle seated play at 1.0 m and standing at 1.6 m.
- Breaking or grabbing cover immediately exposes that enemy for about 1.5 s. He freezes in embarrassment, then seeks real cover. If no cover remains, stand in the open and keep fighting. If a hiding spot becomes inaccessible, relocate that same opponent with remaining health. Never count a relocation as a kill. Ensure a reachable light throwable or catchable incoming shot remains available when the room is wrecked. Reuse pooled items and cap debris.
- Add personality after core tests pass. One optional gag per encounter. Try a snowman hiding behind a tiny book first. Other options are a pillow shield or a friendly-fire argument. Friendly fire can stun briefly but cannot finish the wave for the player. A fake surrender must still show the normal wind-up. Skip gags if animation support is missing.

### Unity integration

1. Inspect Assets/Scripts/Adventure/Encounter.cs. Preserve serialized EncounterKind.Return and the existing variant key “return” for saves and content references. Route that slot to a dedicated SnowballWar encounter. Keep a reversible switch for rollback. If disabled, remove the new choice from random rotation or use a valid existing challenge. Keep the old duel out of normal play. No enum reordering or global rename.
2. Inspect EncountersGreenMore.cs, EncountersGreen.cs, EncounterProps.cs (SlowBall), HitTarget.cs, ProtectSettings.cs, ProtectMenu.cs and Assets/Resources/Adventure Settings.asset. Prefer the existing Encounter.Play lifecycle if GreenEncounter forces a planter. Reuse appropriate components without changing Take Cover or other users. Check actual prefab hit receivers and grab layers first. The old SlowBall is planter-oriented. Test redirection and ownership before sharing it.
3. Update both runtime data and Editor generators, force-play menu, hat title, rules, tips, win text, localization, test bot and progress display. Check for references to seals, OpenSeal, AnySeal and HasCover. Re-run the generator only when safe and confirm it cannot restore stale instructions or modify unrelated content. Preserve saved rewards and existing run references.
4. Set Goal to the opponent total. Increment Done once per confirmed defeat. Keep separate counts for waiting, active and defeated. On the last real knockout, cancel queued throws, clear hostile projectiles and hand back to the existing objective release once. The laughing head is a separate objective. Preserve its seed, reward and room transition, StagePumpkinRescue, normal bug wave and existing stage completion. No extra full hunt or duplicated rewards. Keep furniture until the normal stage transition.
5. Check the existing Encounter.Update timeout and GiveUp path against the longest tier. Preserve the project failsafe and avoid a premature timeout during normal play. Death, quit, reload, room clear, restart and interrupted spawns must cancel work and release pooled references. A lost or stuck enemy can return with its remaining state. No free win, duplicate pays or skipped seed.
6. Reuse project snow and pumpkin models, effects, sounds, shared materials and pooled projectiles. Never add snow to tables. Use the equivalent existing throwable for Halloween. Keep hats, candies, clover, player upgrades and final boss unchanged. Keep Back Road out of all public tips, footage and marketing.

### Acceptance tests

- Force both themes and all four levels. Assert 3/5/7/9 distinct KOs, scheduled concurrency limits, correct remaining count, zero seal UI and one objective handoff. Test with books alone, melee alone and intercepted shots. A first-time player should immediately understand that hitting a snowman counts.
- Exercise a dual-collider hit, simultaneous final hits, friendly fire, stolen cover, all furniture destroyed, enemy behind a wall, player moving in room scale, both hands occupied, projectile held across cleanup, quit/reload and a lost laughing head. Check normal and interrupted rewards separately.
- Compare CPU/GPU frame time and allocations with the same furnished room. Budget 11.1 ms per frame for 90 Hz PC VR. No per-frame scene searches, unlimited particles or new dynamic lights. Report actual Editor data separately from headset performance.

## Step 3B • Living Room bonus boxing

Use the counter-window change in section 4 above before adjusting thresholds. Scope it to the Living Room bonus, leaving Gate 2, the custom-face boxer and Easy alone. Hard gets a readable guard after repeated head shots. Expert can feint after the first knockdown and counter a repeated swing after the second. Preserve genuine parry rewards, body openings and early skill KOs. Check one physical punch cannot count twice. Compare damage, counter fraction, time to first knockdown, round reached and candy totals over five simulated bouts where possible. Do not enforce time gates or double-apply Defence scaling. Flag headset timing as pending.

## Step 4A • Required Blender remodel and Unity integration

Open [Skull-Family.png](../art/Skulls/Skull-Family.png) and follow [the six Castle skull passes](../art/Skulls/README.md). Use the existing inventory, meshes and usage CSVs in that folder. Check current bindings before editing. Preserve completed artwork and any newer changes. The concept is ready. Build actual geometry, save editable Blender sources, export meshes and bind them in Unity. A concept, recolour or loose export alone leaves this task open.

- [ ] First deliver both magic hat reveals. Give Skull_Stuffs square sockets and a flush blue diamond. Give Skull_Chaos uneven sockets and a jagged purple inlay. Remove the old horn from these two visuals. Keep the hats, clover, seasonal Skull_Pumpkin variants, reveal animation, triggers and rewards intact.
- [ ] Build Chip and Grump for the loose breakable props. Check shelves, random spawns, pickup, throw and break.
- [ ] Fit the candle skull under the existing flame and check both Jenga variants.
- [ ] Fit the enemy masks at each existing mount and check spider skulls. Verify faces in both moods and themes.
- [ ] Compare existing giant and mini playground meshes with the concept. Reuse matching work. Keep the giant collider and ghost spawn unchanged.
- [ ] Match the five break fragments and check shared consumers. Preserve existing weapon paint and door artwork.

Report each checkbox separately in the morning report. Include source and export paths, changed prefab bindings, triangle counts, before and after views and tests actually run. Capture the two hat reveals in Play Mode first. If Blender or Unity is blocked, record the precise blocker and next unfinished binding, then continue independent work. Leave incomplete passes open.

## Step 4B • Seasonal pictures

- **Picture:** GPT's idea is a crowned snowman holding the Fairy's glowing jar, with a shadow shaped like the pumpkin king's crown. The owner sees it before it goes in.
- **Four heads over the shelves:** a winter version, a spider growing snowy armour.

## Rules that stay

First-time players keep a gentle game. Strong upgrades, unlimited health and the last boss stay as they are. Halloween must still work. No made-up sounds, no effect words, no new vibration. No snow on tables. His corner spots are not moved. The owner makes the builds.

## Morning headset route • about 10 minutes

1. Force Snowball War on Defence I. Try the first minute without reading instructions. Hit someone with a book, smash the sofa or other breakable cover and try catching a ball. Check whether finding the actual laughing head afterward feels natural.
2. Force Midnight Reading. Check visibility from seated height and whether the second escape is funny or frustrating. Confirm the final catch advances exactly once.
3. Try one Living Room Expert bout. Count clean counters and note fatigue. Check both hat skulls and the intact Storage painting preview.
4. Replay Snowball War at Defence III. Check threats are readable and the fight remains fair after all cover is gone. Report skipped checks and observations before expanding the other layouts.

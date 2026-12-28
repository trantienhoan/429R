# 429 | Back Road • Riddle Gates

Claude Code implementation brief • 26 December 2026 • Quest and PC VR

Build this in the existing endless Back Road. A castle wall presents one easy visual question above three doors. The player runs into the answer lane. A correct door splinters and releases candies. A wrong one goes BONK, buckles and clears while the player briefly stumbles. A player can keep running with empty hands. Preserve the relaxed start and distance-based difficulty.

## 1. Scope and baseline

Read CLAUDE.md, inspect the working tree and preserve concurrent edits. Start with the standalone endless run in the Chasing phase under distance pacing. Leave Adventure doors, bonus gates, other trials, practice, legacy pacing, progression and save formats alone. Add one reversible serialized switch and tuning in the existing pacing configuration. Default missing configuration to off. Enable for the intended mode after automated and Editor checks. Keep test forcing Editor-only.

| Current project location | Integration work |
|---|---|
| Assets/Scripts/Runner/RunnerRows.cs | PlanTo calls Next and Trail. Plan puzzle windows before either can commit conflicting rows or candy trails. Use road metres and RunnerRows.Lanes, currently −1.6, 0, +1.6. |
| Assets/Resources/Back Road Pacing.asset and RunnerPacing.cs | Preserve 15 m of clear candy road after each 100 m, 250 m initial catch protection, 50 m blend, warning and blast rules. Keep settings through editor rebuilds. |
| Assets/Scripts/Runner/RunnerRoad.cs | Integrate with Tick, FillPlanned, Clear, tile pooling and the blast planner. Four 12 m tiles ahead are configured on the rooftop prefabs. Verify real visibility through tile boundaries and scenery. |
| Assets/Scripts/Runner/BackRoadRunner.cs and BackRoadRunner.Solo.cs | Use the existing tracked head, road-local transform, pause, carry, bump, HUD, results and exit paths. Score currently equals metres plus picked candies × 5. Candy also influences speed. |
| Assets/Scripts/Runner/RunnerExtras.cs, RunnerScores.cs and Assets/Resources/Special Stage Trials.asset | Random pickups are off in the inspected asset. Extras can be null. Share existing shield, magnet and assisted-score behavior without turning random pickups on. |
| Assets/Scripts/Runner/Editor/BackRoadPacingMenu.cs | Extend Tools → 429 Game → Runner → Test The Back Road Pacing. It references Rooftop_Base_Z. Also exercise the actual active kit and runtime settings in 2 Game Scene. |

Before editing capture a seeded run with the feature off. Record the first rows and candies, the 100 m clear stretch, bump slowdown, shield handling, score and exit. Inspect current solo eligibility, stage trial toggles, HUD and power-up timing. Confirm actual references if the project changed.

## 2. Puzzle rules

Use only numerals, mathematical symbols and familiar existing game icons on the gate and its feedback. No words, spoken instructions, flags, text tutorials or platform emoji fonts. Keep existing unrelated menus unchanged. A player should understand the first gate by sight.

| Wall distance | Eligible content | Minimum readable approach |
|---|---|---|
| 0–100 m | No puzzles | — |
| 100–299 m | Count 1–5 icons or add two positive numbers with sum ≤ 10 | 6 s |
| 300–599 m | Add subtraction, sums to 20, picture addition and repeating shape patterns | 5.5 s |
| 600–999 m | Add small multiplication with factors 2–5 and product ≤ 20 | 5 s |
| 1,000 m onward | Add exact division and simple number sequences. Keep earlier types | 4.5 s, floor 4 s even on very long runs |

First wall around 150 m, preferably 2 + 3 = ? or three stars. Use the easiest pool for a player's first actual gate even if earlier slots were skipped. After all types unlock, target 60% arithmetic, 30% pictures and 10% patterns. Renormalize eligible weights earlier. Keep multiplication and division occasional. Avoid repeating the previous prompt. Increase distance pressure through the existing game. Never raise the numeric limit or introduce multi-step expressions.

- Arithmetic examples include 7 − 2 = ?, 3 × 4 = ? and 12 ÷ 3 = ?. Use 1–20 for operands and all numeric choices. Keep results positive. Construct division from divisor × quotient. No remainders or division by zero.
- Pictures use identical, spaced candy, clover, pumpkin or star silhouettes. One wrapped candy is one item. Cap at five visible icons total. For addition use two clearly separated groups with a plus sign. No moving icons, overlapping piles or counting by colour.
- Use A B A B ? with two distinct silhouettes and a third plausible answer icon. Number sequences use a fixed +1 or +2 with four visible terms. Show only the missing final item. No trick questions, ambiguous colour-only patterns or written directions.
- Each gate has exactly three distinct answers of the same type. Pick two nearby wrong values within bounds, excluding duplicates. Generate bounded candidates then sample without replacement. Fall back to a verified simple question if generation fails. For 2 + 3 show, for example, 4 / 5 / 6. Shuffle across gates. Avoid putting the correct answer in the middle by always sorting.
- Use a deterministic puzzle stream keyed by run seed and gate index, independent of road and loot randomness. Balance answer positions over many gates with a shuffled bag, e.g. two per lane per six gates, avoiding three identical correct lanes in a row. Skip invalid slots before committing a question. Never expose the answer through lighting, placement or the next road pattern.

## 3. Give the player time to think

Treat the wall as a special event with three valid paths through it. Never represent it as a barrel row with all three bits shut or one secret free lane. Both would conflict with reachability tests and guidance. Suggested new pure C# data types are RunnerPuzzle and RunnerPuzzleWindow. Keep one owner per gate with a unique run and gate ID.

1. Schedule by distance. Target 120–180 m between walls, roughly one puzzle per several obstacle groups. Spacing and readability take priority over a percentage quota. After a conflict, move to the next safe slot or skip. Never bunch missed walls together.
2. Reserve the approach and exit before generating barrels, candies, pickup cards, blast targets or bug trajectories. Use the greater of planned maximum speed and current forward speed. Current nominal upper bound is 2.2 + 2 + 1.1 = 5.3 m/s. Six seconds needs 31.8 m of readable approach. Allow about 0.5 s extra to settle after a previous obstacle and at least max(2.4 s, configured farJumpSeconds) after the wall before the next hazard. Make the next row reachable from all three exits. If the planning horizon is too short, plan further in data only.
3. Example at 5.3 m/s with a wall at 150 m. Keep hazards clear from about 115.5 m to 162.8 m. Begin the readable question by 118.2 m. Keep 100–115 m for the existing candy break. Check actual generated spacing, adjacent rows and all tile offsets. Never count a tiny distant sign as readable time.
4. End the ordinary candy trail before the question appears. Do not let Trail interpolate toward the correct lane, a safe path hint or a pickup. Hide all guidance that leaks the answer. Resume with symmetric or neutral placement past the reward segment. Keep clear-section candy guarantees intact. Suppress any pickup or gag that would obscure the prompt. Preserve existing shield and magnet timers.
5. Exclude incoming bugs from earlier blasts, face bugs and shake effects that obscure numbers. If a face bug is attached, a new catch warning covers the question, visibility is lost or there is insufficient time for a fair choice, bypass the gate before commitment. Fade the wall harmlessly with no reward, penalty or streak change. Do not disable the giant, alter catch thresholds or slow the camera. If a run ends, clear the gate immediately.

## 4. Build a lightweight Knight-style wall

Use [Castle-Doors.png](../art/Doors/Castle-Doors.png) and [Door-Damage.png](../art/Doors/Door-Damage.png) for the wood, slate and brass finish. Build a dedicated pooled runner prop. Do not instantiate the Adventure doors, locks, Health FSMs, secret-room triggers, physical debris or coin toss logic.

- Three identical honey-oak leaves, slate posts, gold rivets, emerald answer shields and ivory digits. Fit the existing road width. Centre each shield on the lane coordinate. Put one large, stable equation panel above all three. Keep a clear sightline for seated and standing players. Match both seasonal environments without snow covering digits.
- At approach distance verify the actual headset can distinguish the operators and answers. If not, add a nearer synchronized world-space preview showing the question and the same left-to-right three choices. Hold its scale and orientation steady in road space relative to the runner, avoid head-locked motion and remove the preview as the wall becomes readable. No duplicate prompts near the face.
- Use the existing Knight font and sprite atlas where possible. Verify 0–9, +, −, ×, ÷, =, ?, ✓ and ✕ in the build. Use sprite fallback for unavailable glyphs. No thin outlines or busy texture behind the question. Highlight only the selected door with a gold border and small pointer. Give every lane exactly the same selection treatment.
- For the first approach, animate the selected lane pointer once. No hand prompt or button is necessary. Never telegraph the right answer before resolution.

## 5. Resolve by tracked lane once

Run the following from the same chase update that samples road-local head position. Use the headset, not the XR origin, hand or gaze direction. Avoid adding solid colliders or an extra player hitbox. The door hit is a visual and audio gag.

1. Convert the tracked head with road.transform.InverseTransformPoint. Select nearest lane by local X. Boundaries are currently −0.8 m and +0.8 m. Stabilize the displayed selection with about 5 cm hysteresis. In an exact tie keep the displayed lane. Use one shared function for display and evaluation.
2. Detect a forward crossing of the decision plane using previous and current road-local Z. Interpolate X to the crossing on fast frames. Position the decision plane just ahead of the artwork so the leaf can clear before reaching the eyes. Start with 0.6 m lead and increase if testing shows clipping. Never commit on first sight, a hand strike or an ordinary overlap.
3. Atomically mark the run and gate ID resolved before playing effects. Never trigger twice when leaning back, crossing a tile seam, recentering, pausing or reversing. Rebase previous samples after a tracking discontinuity. Skip a gate crossed by teleport or tracking loss. If presentation fails, fail open with no penalty.
4. Correct lane → burst the selected leaf outward and sideways, play a bright bell, a check and a few gold stars. Keep speed. Fade the other two leaves before the camera arrives. Put the result cue a short distance down the road so it remains visible after passing.
5. Wrong lane → bend the selected leaf away, a single comic wooden bonk, cross, small world-space dizzy stars and the correct answer with a check for about 0.8 s. Keep it readable beyond the wall. Clear all three leaves immediately. No camera shake, blackout, forced head motion, health damage, sticky collision or repeated slowdown.
6. Reuse BackRoadRunner's bump accounting and Stumble() once. Preserve the first gentle bump and distance curve. If RunnerExtras.Shielded, follow the existing Took path for a live shield and respect its grace period. A protected wrong answer still resets the streak and gives no reward. Never call BreakBumped on a puzzle or smash a stale barrel. Suppress duplicate impact sounds and avoid a second bump from another hazard that frame.

## 6. Reward and score rules

Track consecutive correct answers per run only. Display a small flame sprite × number after success. A wrong answer resets it. An unrelated barrel bump does not. Pause preserves it. Retry or leaving clears it.

| Consecutive correct | Reward for this gate |
|---|---|
| 1, 2, 4, 6–9 | 18 collectible bonus candies |
| 3 | 22 collectible bonus candies |
| 5 | Fairy Shield, 18 candies and normal success feedback |
| 10 | Candy Magnet, 18 candies and a short gold celebration |

(Changed on the owner's word, 2026-12-26: "put more candies behind the right doors". It was 3 and 5, and none at 5 and 10. A wall keeps about 16 candies off the road.)

Repeat the tier schedule every ten correct answers while the visible counter continues. Each tier replaces the base reward. The first shield and magnet appear late because gates are spaced far apart. Test these directly with Editor-only streak setup as well as an uninterrupted run.

- Place a compact candy trail in the winning lane after resolution, about 2–8 m past the gate and before the next hazard. Use the road's existing pool, tile ownership and normal Pick path. Shower scatters across random lanes, so add a lane-specific helper. Award score and carry speed only on actual collection. Never add points twice, bank coins, permanent inventory or extra experience directly. Keep ordinary pickups clear of bonus slots.
- Factor RunnerExtras.Take into shared effect activation plus card-only cleanup. A streak grant must work without a card and without random pickups. Ensure Begin can initialize only the needed systems when puzzles are active. Check Update, SetActive, HUD, shield interception, magnet reach, expiry and cleanup for dependencies on trial.pickups. Do not turn on other trials globally or call a test helper in production.
- Use configured durations, currently 20 s shield and 6 s magnet. Refresh the same effect without stacking charges. Respect existing assisted-score classification and record power-up activation through the same accounting as a normal pickup. Show icon and timer for puzzle rewards. Do not add English labels to the puzzle. If power-up resources are unavailable, substitute five collectible candies and report the missing binding.
- Magnet timing matters. On tier 10 ensure existing ordinary candy opportunities begin within its duration even at slow speed. If necessary start the timer at the first reachable trail after the feedback. Preserve the regular score formula, finalization once, best lists and existing Clover Coin payouts. Compare scores per 1,000 m and catch rates before shipping.

## 7. Build in passes and prove it

1. **Planner and generator.** Add tests to the existing pacing suite. Run at least 10,000 prompts across all bands. Recalculate answers independently. Assert exactly one match, positive bounds, icon counts, symbol availability, answer distribution and repeatability. Generate hundreds of seeded roads out to at least 3,000 m. Test short and long PlanTo calls, every tile seam, all lane entries and exits, protected stretches, blast paths, timing and absence of candy clues. Feature off must reproduce the baseline.
2. **One pooled wall.** Force one eligible 2 + 3 wall. Verify three lanes, changing lanes at the last moment, headset offset, seated height, ties and fast crossing. Correct, wrong and protected wrong each resolve once. Record a short capture of each. Ensure the wall never blocks the rig. Test a bug attached at approach and a skipped gate.
3. **Full content.** Enable all bands and streaks. Test partial candy collection, pickup switches off and on, shield grace, no card, magnet expiry, score category, game over mid-gate, pause, retry, return to rooftop, room reload and repeated long runs. Confirm normal gameplay and other game modes still work.
4. **Performance.** Prewarm wall, glyphs, icons, loose planks, feedback and audio before chasing. Reset pooled transforms, labels, state and pending events on reuse. No Instantiate/Destroy, per-frame text formatting, mesh generation, physics shards or new realtime lights in the chase. Profile normal and puzzle frames on PC VR and Quest. Check stereo legibility, frame time, GC and near-eye clipping. Where hardware is unavailable report it as pending.
5. **Playtest.** Log aggregate shown, skipped and reason, time readable, selected lane, correct lane, shield saves, stumbles, streaks, candies collected and catches within three seconds. If early players struggle, first increase readable size or lead time, then simplify questions. Do not increase arithmetic difficulty for expert runs. Keep the switch available for rollback.

Return changed paths, actual active prefab and settings, test counts and failures, captures, performance measurements, and any outstanding headset checks. Do not claim a live headset result from the Editor.

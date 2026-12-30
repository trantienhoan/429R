# 429 | Second grip and Fairy pass
30 December 2026 · Claude Code brief for K:\Repository\429R

Save this note in plan/game. Read CLAUDE.md, the first report 429-Intro-Fairy-Grips-for-GPT.md, 429-grips.tsv and the bow handoff. Compare current changes with the reported main d5aef00f plus uncommitted edits. Preserve unrelated work, including the falling lantern. No blanket grip setup menu. Scope each change separately so it can be reversed. The owner handles builds and headset checks.

## Decisions from the evidence

- Accept the intro-only 7% lower ball enlargement. The wide base meets the floor in standing frames and reads grounded in the clap comparison. No extra legs or scaling. Check a longer idle sample and the Halloween opening once. Do not correct intentional hops and dives.
- Retain 85% chance, 85% recovery, 35% bonus for seven gameplay seconds from restored control, existing coin priority and two seconds of protection. Resolve small-hit rounding below.
- Keep the current legendary pair as controls, including close-only sword grab. Do not change the 212 intentional free-grip entries. Preserve physical reach first. The four adjusted items are provisional. The audit counts 252 reachable grab rows, not 252 weapons. Eighteen fixed entries were not posed and the generated Infinity Hammer has no measured pose.
- Prioritize a convincing closed hand that follows a handle without moving the tracking origin. A perfect numeric alignment can still hide fingers or stretch a wrist. No new tips or effects. Keep private content out of public media.

## 1. Bow and melee in separate trials

**Magic_Bow first.** Reproduce the 79 mm gap using the rendered fist, not just the controller pivot. Place a visual palm target on the exposed grip below the gem. Adapt HandOnHandle for the bow hand only, in both handed configurations. Keep the string hand independent. Preserve the bow world pose, XR attach, string, 46 mm side offset, arrow length, rest, launch vector, charge and physics. Do not apply a second 79 mm correction on top of the visual alignment. Compare identical recorded controller poses before and after at idle, half draw, full draw, tilt, release, switch and drop. Overlay the actual knuckles and shaft. Any launch origin or direction drift beyond measurement noise blocks promotion. Test near targets and both gate modes. Report unrelated aiming errors separately.

**Bat, pan and wooden sword.** Promote the HandOnHandle trial per weapon after testing. Compare A current offset, B same offset with visual alignment, C original physical attach with visual alignment if B shortens useful reach or worsens lag. Prefer C when it restores reach and the wrist still looks natural. Never shift the controller, collider or XR rig to disguise a hand issue. Use the visible grip axis and intended palm contact, not the object's root axis. Aim for <=10 mm and <=5 degrees at rest. Confirm the fingers surround the shaft, knuckles remain visible, and wrist connects to the arm. Restore original visual parenting, transforms and animation on deselect, swaps, pooling, disable and scene exit.

**Motion regression.** In the original fast cut the bat's peak angular lag grew from 8 to 38 degrees and wooden shield from 9 to 32. Repeat five identical normal and fast cuts per hand. Record median and peak angle, response time and physical tip reach separately from visual alignment. At fixed controller poses verify contact against markers near maximum reach. Reject a new regression in physical behavior even if the visual hand now follows the lagging weapon. Avoid global physics changes. Test the second hand grabbing and the first releasing. Record any 25–30 degree kick separately from initial pickup. Compare the legendary sword as a control before changing shared transfer logic.

## 2. Close the remaining grip gaps

| Item | Next action | Acceptance |
|---|---|---|
| Whack mallet, 65 mm | Pose the visible hand around the existing thin grip. Preserve mallet world path, impact point and velocity. | Both hands reach all 13 holes. Repeat scripted taps and swings with identical scoring, timing and one pulse per damaging contact. Check seated reach in headset. |
| Tool hammer, 64 mm, and broom, 69–70 mm | Trial a localized wrapped grip with diameter measured against the actual fist, starting around 4–5 cm. Keep ends chunky. | Hand closes without clipping. Preserve mesh silhouette away from handle, strike geometry, mass, pickup and throw behavior. |
| Infinity Hammer | Inspect generated ready, held, flying and respawned copies separately. Pose both hands in runtime. | No double correction, visible snap or change to launch direction or speed. Check tower copy separately. |
| Wooden shield, 53 mm residual | Replace flush strap with a raised rear grip using the legendary bar as reference. Fit a closed fist plus about 1 cm clearance from board. Use bar alone for alignment. | No knuckles in wood, no forearm clipping, same front face and block collisions. Compare motion with original shield. |
| Skull gun | Align the fist lower on the actual column, clear of the jaw. Preserve current muzzle direction. | Both hands can see the barrel and projectiles leave it on axis. |
| Bus and Elon | Keep existing authored 15 degrees in baseline. Create reversible 0-degree comparison aligned to the same measured hand-forward axis. Rotate visual weapon and muzzle together if needed. | Test from both hands at 3 and 6 m. Compare sight line, actual shot and hand direction. No aim assist. Ship a new default only after owner preference. |
| Candy cane | Keep the 10 cm silhouette until a separate narrow grip prototype is compared. | No buried fist. Avoid a thin waist that spoils the candy shape. |
| Pillow and other free props | Preserve current end hold or free grab as applicable. | No forced central grips. |

For the six toy entries and eighteen unposed rows, match nested instances to source prefabs. Inspect real overrides and any reachable tool used like a weapon. Log unique remaining issues separately without widening this patch.

## 3. Give small hits their share of Fairy power

The Editor measured bare fist and air blade at 1 / 1 / 1. Inspect EnemyHitDamage, Blast and FairyBoost. Trace raw damage, toughness, minimum clamps, rounding, accepted damage and actual HP delta first. Verify these are real damage events rather than counters. Preserve existing 1.35 multiplication for larger hits and all upgrades. Do not multiply a second time.

For eligible damage that would resolve to exactly 1 both before and after the current multiplier, use a small encounter-local accumulator for the rescued player against the giant. Proposed rule treats the guaranteed one point as the effective baseline. Confirm this balance decision if raw damage was below the minimum. Add 35 integer hundredths per qualifying hit, pay one extra point at 100 and subtract 100. Share across qualifying fists and air blades for that player and target. Never credit misses, immune or blocked contacts, duplicate callbacks, non-player sources, zero damage, props or hit-count mechanics. Calculate once on the authoritative accepted hit path. Avoid synthetic extra hits, extra stun, sound, lifesteal or proc events. Drop residue at expiry, exit, death or pool reset. No saving, RNG or new indicators.

Check 3 accepted one-point hits total 4, 10 total 13, 20 total 27. Larger hits should retain the report's 9→12, 6→8 and 67→90 for the same test inputs. Recheck 6.99 s and 7.00 s, pause, ordinary clover, second death and simultaneous boss defeat. Use an isolated test slot. No other boss tuning.

## 4. Return evidence before more tuning

Write plan/game/429-Grips-Fairy-Pass-2-for-GPT.md with a delta TSV and labelled comparisons from both hands. Include actual test count, each item kept or reverted, before/after axis and palm error, sweep lag, target reach, projectile angles, small-hit sequences, compile status, untested cases and rollback steps. Keep tests and prefabs free of forced rescue settings. Leave ambiguous variants available only for comparison.

Owner headset order: bow at full draw with each hand, fast bat and pan swings, shield handoff, all outer Whack holes, vehicle aim comparison. Ask which feels displaced or loose before showing the numbers.

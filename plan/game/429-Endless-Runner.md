> Reference copy • [Open current project source](../../docs/429-Endless-Runner.md). If the files differ, use the current source.

# 429 | The Back Road

## Brief for Claude Code

Let a new Knight choose the endless runner on the first playable rooftop, before freeing the Fairy. Give players time to collect candy, steer lazily and see the scenery. Around 250 m, let the chase become real. Beyond 1 km, give skilled players a reason to beat their best. All numbers below are starting values for headset testing.

## 1. Verify access first

- Inspect the current diff and preserve concurrent work. Both Rooftop_Base_Kit and Rooftop_Base_Z already list the exact FSM state `Walk Tuttorial` for spawning and running. BackRoadRunner.Start samples this once. In Waiting, the player walks down the rear path past local Z −20 inside the entrance width. The wall sinks, the existing first-run notice appears and the giant drops at the end. No gate win is required for this route.
- A new `Back Road Entrance` sign now uses the board art near Z −9. Keep the shared best-runs board hidden until a score exists. Check the sign from the actual spawn with both empty and populated global scores. Check for scenery overlap, readable lettering and a clear path on both roofs. If the player faces away, add a small directional arrow on the existing start board toward the rear path. Keep the adventure route equally clear. No forced popup.
- Test a brand-new slot in the PC build before moving toward the Fairy. Log the actual FSM state at Start and the first controllable frame, spawnedOk, active roof, local head position and phase. If Start races the FSM, defer initialization on the verified starting roof until its first valid tutorial state. Initialize the board and deferred EXP only once. Never rearm a torn-down runner or enable a combat rooftop. Retain death, practice and intro guards.
- Gate 3 Free Play is a separate route. FreePlay.WhyNot currently accepts Move to Fairy and Stage 1 - The Start. Keep its existing restrictions and the demo rules. Avoid widening IdleStates globally. Preserve Stage Trials and Gate 3 challenges. If the entrance needs a menu shortcut, scope it to the road activity on a loaded, controllable, idle starting roof and verify restoration of the tutorial before shipping.

## 2. Remove the early race against time

Read Assets/Scripts/Runner/{BackRoadRunner,RunnerGiant,RunnerRoad,RunnerExtras,RunnerScores}. Check actual serialized values and any setup tools that rewrite them.

- RunnerGiant.SpeedWanted starts at 2.4 m/s and adds 0.05 m/s every second, before follow and catch-up adjustments. At 60 seconds it requests at least 5.4 m/s. Base carry reaches only 2.2 m/s before candy and player input. Slow players lose ground even on a clean line.
- BackRoadRunner drives road difficulty to full at 90 seconds and enables barrel blasts at 60 seconds. Row spacing already uses distance. A player averaging 2 m/s encounters the blast threshold near 120 m and a player averaging 5 m/s near 300 m.
- Reuse the existing maximum forward distance, bestS, for chase pressure. Use each generated row's road coordinate for advance generation. Never use elapsed time, score, candy count, head bob or sideways travel to promote difficulty. Retain clocks for audiovisual timing, cooldowns and temporary powers.

## 3. Build one distance curve

| Metres | Player experience | Row design | Giant and bugs |
| --- | --- | --- | --- |
| 0–100 | Follow a curling candy trail. Hear the giant trip behind you. | Keep the first 24 m clear. Then one blocked lane at most, about 18 m apart. | Maintain a safe gap. No catches or blasts. |
| 100–250 | Reach the forest and choose easy candy or a bonus arc. | About 16 m. Two open lanes. No forced cross-road moves. | Let him approach after bumps, then fall back. No catches or blasts. |
| 250–500 | Candy village. Start the actual chase. | 15→13 m. Introduce single openings gradually. | Ease into catches with an audible warning and room to recover. No blasts. |
| 500–1,000 | Clouds. Dodge or punch an occasional bug. | 13→10 m. Follow a tricky pattern with a simple one. | Telegraph one ground bug at a time. Start near 15% of eligible rows, at least 12 seconds apart. |
| 1,000+ | Giant pumpkins and a personal-best chase. | 10→8 m by 1,600 m. Alternate tough runs with easy candy stretches. | Increase blast chance toward 35%, cooldown floor 7 seconds. Cap pressure. |

Implementation order

1. Put editable thresholds in one shared runner tuning definition. Interpolate between points. Preserve existing serialized fields or explicitly migrate both prefabs and setup tooling. Add a development toggle for comparing old and new pacing.
2. In RunnerGiant, target a following gap behind the player along the road. Start around 14 m and ease toward 9 m at 250 m. Limit each hop landing to stay behind the player by at least body radius plus catch reach plus 3 m during protection. Check the landing catch and body push too. Keep the giant hopping and eating barrels. Prevent overlap even when carry stalls. After 250 m, blend out protection over 50 m, with at least 3 seconds of warning before the first lethal landing. Base pursuit on smoothed forward progress and gap. Let clean running rebuild space after a stumble. Beyond 1 km, shorten recovery windows gradually. Remove unlimited time acceleration.
3. In RunnerRoad, retain the speed-based MinGap and far lane-change time as hard lower bounds after jitter. Give every row a reachable route, including the next row and any active bug. Skip a blast if it would occupy the only escape. Never rewrite a visible row. Keep carry predictable, stick steering viable and arm swing optional. Avoid forced head shaking, camera jolts and face bugs in the relaxed portion. Prefer ground bugs throughout.
4. Make the first hit funny. Play a snow puff and wobble the barrel. Retain at least 80% carry for a short 0.3 s stumble early, then ease toward existing penalties. Deduplicate repeat contacts. After every 100 m marker, give roughly 15 m of clear candy road, without pausing or asking to rest.
5. Reuse RunnerExtras scenery milestones, giant stumble gag, existing fireworks, magnet and shield. Verify feature switches in the PC build. Alternate a straight candy ribbon, a gentle slalom and a bonus crescent that rejoins the safe lane. Keep total candy density close to baseline because candies also boost speed and score. Keep pickups optional and preserve assisted score separation. Pool effects and avoid new per-frame allocations.

## 4. Make replay painless

Keep the ordinary catch sequence, no-loss death and return to the first tutorial rooftop without replaying completed tips. Preserve deferred EXP once for the correct slot. In Free Play, retain the existing retry and home flow with no adventure rewards. Show distance, best distance and the next scenery target on results when available. Keep historical records. Review medal thresholds and XP earned per minute after testing, since longer runs will inflate scores.

## 5. Acceptance tests

- Fresh slot, returning slot, shared scores from another slot, tutorial skipped, death and restart. Reach the road before the Fairy, then verify ordinary adventure, Gate 3 and Stage Trials independently. Check locomotion, sky, HUD and teleport restoration after exit and three retries.
- Compare scripted 2 and 5 m/s runs at 99/100, 249/250, 499/500 and 999/1,000 m. Wait 90 seconds at short distance. No early blasts, lethal contact or promotion by time. Backtracking cannot farm milestones. Include a slow run with zero candy and repeated collisions.
- Test a seeded set of 100 roads through 2 km at maximum supported speed. Verify reachable lanes, clearance after milestones, blast cooldown and no blocked escape. Log first stumble, first catch, distance, pickup count and elapsed time. Compare frame time and allocations against the same PC VR scene.
- Playtest target for five newcomers: at least four find the entrance unaided and reach 250 m without strenuous swinging. Ask whether they wanted another run and where they first felt pressured. Tune the curve before adding content.

Report modified files, actual prefab values, compile results, PC headset checks and remaining risks. Keep untested items clearly marked.

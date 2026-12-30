# 429 | Evening build review for Claude
29 December 2026. Recommendations for the owner, based on the build report, bow handoff and five image sheets. No new headset results. Keep changes isolated from other ongoing work.

## 1. Permanent armor
Keep 10 helmet, 20 chest, 10 bracers and 10 boots (+50 total). The simulation measures collection speed, not combat balance. For an owner-approved trial use 5% seed chest, 5% mini boss, 10% final boss and 25% secret room. Change chances only. Preserve existing unlocks, missed reward recovery and duplicate protection. Simulate 5,000 players per profile under each drop table, including secret seekers and players who skip secrets. Report median and 90th percentile runs to complete. Aim for a typical median of 5–10. If the tail is long, examine final-piece droughts before slowing drops further.

## 2. Make the two forts different to search
Orient from entry looking at the far door. Use existing props and snap to legal spots. Keep 1.2 m connected routes, 0.95 m clear around spawn, door approaches and floor controls clear. Skip optional clutter on failed placement. Keep broad throwing lanes.
- Twin Forts is a siege. Put a low couch along the left wall with a throwable cushion and a book, a short two-barrel supply cache opposite, and crates or presents near the rear corners. Leave two flanking routes. One hide behind a couch arm, another behind the opposite cache. Keep the central duel lane open.
- Crooked Castle is a toppled banquet. Put the dining table off-axis against one side with two displaced chairs and a bottle. A low cabinet and books face it. Lead from a crate in the near corner toward the blocks with two scattered books. Put a rear hide beside the cabinet and a second behind a chair cluster. Avoid placing rigid furniture in the collapse path.
- Validate real hiding bounds from both 1.0 and 1.6 m. Reject visible or unreachable hides. Test shuffled layouts, post-collapse recovery and both themes. Use ordinary boxes outside Christmas. No table snow. Check both rooms on hardest, plus Book Lanes and Reading Nook. Avoid making the room denser just to hit a floor percentage.

## 3. Infinity Hammer experiments, one change per test
RangeHammers already throws on grip release. Keep that default and the current 16 m/s setting. Do not touch Tower.
1. Try five moving slimes first. Use a line 6 m out, centres 1.5 m apart, moving together ±0.55 m sideways over a 4 s cycle. Check clear sight and field bounds. Replace each hit after 0.8 s. Compare two 45 s rounds with the existing field. Log attempts, hits, streaks and time between throws. Keep existing points and isolate test scores. If the line feels mechanical, alternate row direction between sets.
2. If rapid throws feel awkward, trial optional held-grip throws. Require at least 2.0 m/s forward speed and 12 cm forward travel within 150 ms. Rearm each hand independently after speed falls below 0.7 m/s for 120 ms. Reject backswings, shakes and duplicate releases on grip opening. Confirm seated throws.
3. Eight consecutive confirmed hits arm one giant throw. Resolve hits/misses in throw order, once per throw. Enlarge after leaving the hand, cap at 2.5x visual size and clear one lane. Consume even on miss. No recursive streak gain. Keep records separate until balanced.

## 4. Bow
Fix near collisions before tuning aim. Reuse Tower's initial segment principle in Archery and Adventure. On release sweep from the nock to the leading tip using the correct collision mask and radius. Exclude self, bow, hands and owner. Handle initial overlap, take the nearest valid obstruction and resolve through the existing single-hit path. Stop normal flight on a terminal hit. Never award twice. Reset on pool reuse. Preserve handed offset, shaft direction and visuals. No aim assist.
Test both hands, half/full draws, normal and charged, wall before target, targets 10/20/30/50 cm forward of the grip and at 10 m. Confirm Tower unchanged. Straight-back pull error is a separate ergonomic question. Record natural groups before altering the rest.

## 5. Owner headset pass, 20 minutes including switches
- 0–5 min. Archery. Try both hands, near objects and five natural shots at one distant mark with each hand. If groups consistently shift to opposite sides, review nock alignment. If only close shots miss, inspect collision filtering.
- 5–9 min. Hammer. Compare ordinary alternating throws and rapid throws. Note unwanted releases and whether the wait is for a hammer or a new target. Prioritize controls if regripping is the bottleneck.
- 9–15 min. Direct-load Twin Forts and Crooked Castle if available. Look for instant reveals, blocked paths and reasons to visit edges. Move a hide before adding extra clutter.
- 15–18 min. Whack-a-Snowman for a full minute. Check outer holes, mallet clipping and score readability. If reach fails, adjust table positioning first.
- 18–20 min. Skip the green path and check the next room for leftover effects. Record discomfort or frame drops. If quick room access is unavailable, defer missing rooms to a separate pass.
No conclusions about armor completion from this short session. Keep owner builds, existing boss tuning, audio and haptics unchanged.

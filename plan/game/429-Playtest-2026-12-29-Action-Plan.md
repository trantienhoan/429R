# 429 | Let the Knight discover it

[Playtest and timestamps](429-Playtest-2026-12-29-for-GPT.md) · [Bomb, candle and lantern reference](../art/429-Whack-and-Rooftop.png)

Claude implementation brief. Proposed tuning, pending playtest. Keep combat, upgrades, boss damage, health and difficulty unchanged. Preserve both themes, save slots, authored corner hides and existing player work. No new sounds, effect words, camera shake or forced turns. Buzz only for damage dealt. Keep hidden areas out of public copy.

## 1. Remove narration first

19 dark cards in 16 minutes, including five in 27 seconds during The Imposter. Target zero floating commentary during searches and fights. Check Adventure/Encounter.Say and callers, PlayBonusRound, LevelUpNotice and individual room boards. Classify the caller rather than matching English strings. Keep unrelated warnings, required instructions and interaction events. Removing a card must not skip rewards, stall a coroutine or change encounter timing.

| Moment | Decision and exact copy |
|---|---|
| Wrong head, real head, spotted, escaped, final find, bees, giant, returning mini boss | No text. Keep pop, bug, laugh, stars and attack tells. |
| Room entry | First encounter per save only, use the existing local sign for 1.5 s. “Moving Day”, “The Imposter”, “Snowball War”, “Twin Forts” or the room's existing short name. No black overlay or pause. Skip if no suitable sign. |
| Candy selection, bonus entry, room cleared | Remove follow-up cards and ROOM CLEARED. Keep flying Wraps, exit and earned rewards. |
| First new power | Once per newly acquired power per slot, use its real name at the pickup, e.g. “Flying Punch”. No generic NEW POWER card. |
| Level chest and guide | “Level Up” on chest only. Show existing guide choices on approach within 1.5 m or deliberate selection. Hide beyond 2 m. |
| Decisions | Keep all ten interactive choices. “Choose a path”, “Pick a candy”, “Bonus round”, “Pick a hat”, “Plant the seed”. Keep real costs, actual effects and prize amounts. Hat cards need only name and prize. Remove trap spoilers. |
| Results | Keep one score board at the machine with “Score”, “Best” and real numbers. Remove MISS and OOPS feedback. Preserve actual penalties. |

## 2. Fix the stool and place the furniture

Whack_Round.prefab and WhackRound.MakeStool / AddStool: test 0.60 × 0.25 × 0.45 m XYZ. Retain step-height clamp. At minimum table distance 0.20 m, half-depth 0.225 m plus 0.05 m clearance requires 0.075 m setback. Start 0.08 m toward the player, then measure against the actual curved front and feet. Move mesh, collider, teleport area and standing mark together. Check approach, both edges, step down, seated reach and all 13 holes. Do not solve overlap by putting the far row out of reach.

Edit Adventure/Editor/HuntRooms.cs and corresponding saved layouts in HuntSettings. Check generator output before applying it to avoid overwriting custom work. Orient from the room entrance. Fit to actual walls, preserving doors, artwork, spawn, secret entrances and owner hides. Use back faces within 0.1 m of wall trim, fronts inward. Leave 1.2 m continuous routes and 0.95 m spawn clearance.

| Layout | Perimeter | Search route |
|---|---|---|
| Moving Day | One wardrobe each on left and right rear walls | Stagger two low box groups around a packing bench. Let the head slip under it. |
| Book Lanes | Keep the room. Two shelves per side wall | Two short staggered rows of low book crates with a crossover. If spacing fails, shorten a row. |
| Midnight Reading | One shelf beside bed against wall, others along opposing wall clear of doors | Bed foot, reading stool and low trunk form a triangle. |
| Pillow Fort | Lone shelf in rear corner | Keep a crawl gap behind the pillow line. Player can reach from either end. |
| Reading Nook | Two shelves on back wall and one on adjacent side | Angle the sofa inward. Use the armchair and low table to break sightlines. |
| Dinner Party | Both shelves on dining wall beside the ends of the table | Offset two chairs for a route under the table and behind the sideboard. |

Test the subsequent bug fight with the same props. Check the stray wardrobe visible at 3:56 for cleanup or ownership errors. Preserve hand interaction. Provide at least three durable sight breaks using existing architecture, door recesses and furniture that survives ordinary play. Do not make breakable props invincible.

## 3. Make a clever runner, not a longer chore

The moment to build is catching the tip of a hat sliding behind a sofa as the player glances back. Prototype Moving Day and Twin Forts first. Keep current required finds, payouts and final-break rules. Moving Day already took about 85 s. Judge success by interceptions, not extra minutes.

| Tier | Notice / hear a nearby smash | Player looking away before sneaking | Sneaks per find | Run speed ceiling | First clue / stronger clue |
|---|---|---|---|---|---|
| First run or introductory tier | 2.2 / 2.5 m | 1.1 s | 1 | 1.4 m/s | 22 / 36 s |
| Defence I | 3 / 3.5 m | 0.8 s | 1 | 1.7 m/s | 28 / 42 s |
| Defence II | 3.5 / 4 m | 0.65 s | 2 | 1.9 m/s | 32 / 46 s |
| Defence III | 4 / 4.5 m | 0.55 s | 2 | 2.1 m/s | 35 / 50 s |

1. In Adventure/HideAndSeek.cs reuse PlayGround/RunAwayPumpkin visibility, routes and fatigue with a single movement owner. Scope changes to hunts. At 5 Hz sample tracked headset position and forward, terrain occlusion and nearby player-caused breaks. Ignore own movement and unrelated debris. Use existing pooled queries. No eye tracker required.
2. Watch quietly when near. Only sneak when threatened, the head is occluded or outside a roughly 110° horizontal view for the table interval, and a reachable hidden destination exists. Never snap across open space. Once moving, finish the visible dash even if the player turns. Leave one small tell such as a nudged book. A voluntary move never counts as a find. Minimum 6 s between voluntary moves.
3. On valid player contact, grab or hit, count once. Replace the puff escape with a short physical dash to another legal hide. Release grabs through XR safely. Prevent duplicate hits during the initial 0.3 s. Allow a deliberate new hit to intercept after that. Re-arm only on a separate input or projectile. Never invalidate a clean final strike. No free progress from scenery, off-room breaks, despawn or route failures. Reward only the final confirmed break.
4. Replace automatic 8/16/25 s help. First clue is one nearby prop wobble or peek. Second is an existing directional laugh and longer peek. Timer measures active search since last valid find, unaffected by sneaking. Stop voluntary moves at second clue. At 60 s expose a reachable shot and stay catchable. If cover is gone or path fails, stay in bounds, tire and become catchable immediately. No automatic clear.
5. Once movement passes tests, try eyes shut among decoys in The Imposter with a brief peek after 1.2 s of scrutiny. Keep its own correct-head logic. Defer false noises until real cues are understood. At most one on Defence III, never after assistance starts.

**Snowball War stays a fight.** Keep the five throwers and the short change of pace. Count it as combat when selecting rooms. Avoid replacing the only genuine hunt in a run. No extra hidden enemy or compulsory search after combat.

## 4. Whack contact and hazard

WhackHead.TryWhack and WhackRound.Shatter: latch hit and score immediately once per target. Disable further scoring contacts, keep a visual copy for squash. Compress to 65% height and widen to 115% over 45–65 ms, then burst. Never delay tracked controllers, freeze the simulation or jolt the camera. Add a tiny mallet visual recoil only if headset tests still lack impact.

- Scale feedback from relative impact speed, e.g. 0.8–3.0 m/s, without raising the minimum for valid taps. Use 5–9 pooled chunks at 1.5–3.2 m/s, outward/sideways below eye level, recycle within 0.45 s. Use existing hit sound on contact. Optional 30–50 ms pulse on striking hand for confirmed damage only, respecting settings. No buzz for gifts or penalties. Avoid moving adjacent hitboxes.
- Christmas coal becomes the black iron ball on the art sheet. Show two thirds of the body, plain brass band, thick curved rope and amber spark above a red rim. Fuse is decorative. Keep gameplay hit volume aligned to body. No clover, gifts or score icon. Preserve Halloween skull and penalty timing. Reuse existing beep only if it adds clarity without constant noise.
- Verify two mallets striking together, successive fast taps, final tick, pooled reuse and a full 60 s round. Watch for late visual callbacks on a freshly spawned head.

## 5. Fairy's last chance

Keep the first boss victory unaided. After permanent Fairy rescue in this slot, offer **one 75% roll per final boss encounter** on the first otherwise terminal death. A win restores **50% of current max HP**, rounded up. No roll before the coin result. A clover uses the ordinary revive and preserves the chance. All skulls consume the coins as usual before the roll. No extra coin or Wrap loss on rescue. Failure or subsequent death follows ordinary game over.

- Inspect Assets/PlayMaker Custom Actions/Player/ReviveActions.cs. Intercept the common terminal branch before Checkpoints.GameOver commits loss. OnUpdate currently calls Finish before resolving the flip. Restructure that state if waiting for a rescue animation. Preserve DeathWithoutLoss, normal achievements, buff cleanup and coin cancellation. Exclude practice, gates, simultaneous boss victory and all other fights.
- Bind the spent flag and outcome to the save and boss encounter before revealing it. Persist through reload during the same fight, including failed rolls. No reroll after quit, phase transition or component recreation. Reset on a genuinely new fight. Verify the save checkpoint used by coin logic before coding. Do not write an unrelated global preference.
- Reuse green light and Fairy appearance for about 1 s in real time. She reaches toward the chest from in front, then departs. Use the normal revive path with correct HP fraction. Hold hostile damage while down, cancel the current damaging hit window, give 2 s total safe recovery from regaining control including existing immunity. Giant recoils in place for about 1 s. Preserve boss HP, phase, arena position, minions and attack cadence afterward. No giant teleport, permanent stun or text.
- Force pass/fail in Editor. Test clover then rescue, skulls then rescue, no coins, first-ever fight, second lethal hit, quit mid-flip and mid-rescue, slot switch and missing visual assets. Never strand player in paused death state.

## 6. Rooftop artwork and sign-off

Use the sheet for shapes. Replace the four Candle_Fat visuals with ivory wax, three drips and navy dish with a gold rim. Remove rock-floor material references from candle renderers only. For Rooftop_Pole_Light keep existing post height and sockets, use emerald clover lantern at Christmas and pumpkin at Halloween. Retain existing lights and flames. Leave water-converting fire bowls, triggers and locations untouched. Shared opaque materials, low-poly meshes, no new realtime lights.

Test after each section. Capture a seated and standing view, a hunt interception, a broken-cover fallback, a slow and fast whack and both rescue outcomes. Compare against the same PC VR setup near 90 fps and profile Quest separately. Report actual checks and untested cases. Keep public footage free of hidden content.

# 429 | Candy chase snow heads — catch, hit or trick them

Claude Code implementation brief • 30 December 2026 • PC VR and Quest

Work relative to the active 429R checkout. Review current changes, project instructions, seasonal bindings and PlayMaker overrides before editing. Findings below are from MLP at 26c69bc1. No gameplay changes were made by this review. Preserve unrelated work, use disposable slots and keep the damage and bonus features separately reversible.

## Goal

The player can chase a cheeky jumping head for its trail, punch it, throw a book across the room, shoot it, or burst it with a power. All legitimate player damage types work, including on the first hop and in midair. The original walk-up chase remains possible with empty hands. Reward a clever quick finish as well as a longer chase. Never force extra laps to collect a basic reward. An accidental fall must never advance a room.

## 1. Confirm the target before editing

In Assets/Prefabs/Items/Breakable the three good chase prefabs have these serialized defaults. Check live Health.health after initialization, difficulty scaling and variant overrides. Preserve HP in the first pass.

| Prefab | Health FSM | Proximity sphere radius | CandyTrail spacing | Existing cap |
|---|---:|---:|---:|---:|
| Pumpkin_3 | 4 | 2.6 | 1.7 m | 35 |
| Pumpkin_5 | 3 | 2.6 | 1.9 m | 35 |
| Pumpkin_7 | 5 | 2.6 | 1.5 m | 35 |

- These pumpkins appear as snow heads in Christmas. Preserve themed visuals and interaction parity with their Everyday forms. Trace active GAMESTAGES references and capture a short baseline of each, including final drops, how long loot remains available and how the next room starts.
- Combat/TouchOnlyDamage.cs presents a block effect for physical hits. Weapons/Blast.cs consults Blocks for damage. Their PlayMaker Damage FSM currently handles player approach. Removing the guard alone does not provide the missing physical damage path.
- Enemies/PumpkinCoinFlip.cs can substitute Bad_Pumpkin_3/5/7 at Start. All three have a serialized 0.5 chance. Do not copy the reward or vulnerability change to these spider traps. Preserve their existing rules. Never grant anything for the removed original.
- Do not globally change CandyTrail or every snowball. Pumpkin_0/1/2/4/6 use RunAwayPumpkin and have other objectives. Pumpkin_8/9/10 use PlayGround/LaughingPumpkin, a different stamina and cauldron game. Leave them, nesting puzzles, boxing heads, ammo, bosses and secret-room objectives unchanged. If footage points to a different set, report the active prefab and its controlling state before extending scope.

## 2. Damage first

1. Add a target-specific component or mode to the three good heads only. Keep the root, rigidbody, GUIDs, hierarchy, Health FSM and existing break path. Retain TouchOnlyDamage as a marker for now because Rooms/StagePumpkinRescue.Clear, Combat/Fist.ShowsOwnHit, Weapons/BreakOnThrownHit, Testing/Editor/PlayThroughBot and Combat/Editor/WholeNumberDamageMenu inspect its presence. Give the guard an explicit opt-in bypass for these heads in both Blocks and OnCollisionEnter. Disabling the component alone leaves GetComponent lookups intact. Verify the actual routing with the feature off as well.
2. Use the visible body's solid collider for hits. The 2.6 m trigger only handles approach. Check aim queries, explosion overlaps, raycasts and beams against the real head shape. Do not let the large trigger block a shot, inflate splash range or intercept a projectile aimed past the head. Compute area falloff against a valid solid collider. Verify from multiple angles.
3. Centralize positive player damage into one TryDamage path. Keep Health.health as the only HP store. Inspect both FSMs in the Editor, document the damage event, hurt reaction and terminal transitions. Route proximity through the same accounting where feasible. Preserve the old one-point approach and hop. Do not also let an old trigger and a new collision deduct damage for the same punch. Do not add an unconditional second EnemyHitDamage component or enable unrelated enemy AI.
4. For physical impacts reuse Combat/EnemyHitDamage.Judge and verified player ownership, including fist, real swing, thrown prop and player-thrown snowball. Validate the actual XR fist collider even if kinematic. Ignore idle overlaps. Use the project's resolved damage once. No arbitrary one-point ceiling, no mandatory second hit and no HP floor. A legitimate powerful blow may finish it instantly.
5. For ranged and area attacks inspect Weapons/Blast.OwnerOf, Damage and Hurt, Combat/FairyBeam, Weapons/AirBlade, SwordAirBlade, LightArrow, weapon projectiles, abilities and shield bash. Blast.Hurt already prioritizes IHittable and takes only player blasts there. A scoped IHittable adapter is an option if it preserves the source's amount, falloff and deduplication. Otherwise route via a scoped call before the generic fallback. Never let both routes pay. Beam ticks use Blast.Damage. Retain their normal tick cadence.
6. Test any direct enemy-only damage paths separately, including Chain Zap, explosions, fire and ongoing ticks where available. Let a valid damaging effect that reaches the head hurt it. Avoid turning heads into compulsory auto-aim targets that steal shots from bugs. If a skill only searches SpiderBrain, add eligible chase targets as a fallback or for a direct area intersection, with no recursive proc. Do not silently grant damage to purely cosmetic, healing or zero-charge effects.
7. Deduplicate by target root plus source action and tick. One swing crossing multiple colliders counts once. Retain distinct legitimate hits from both hands and independent projectiles. Respect authored direct-plus-splash rules. Give only the approach a rearm condition, such as exit and re-entry of the tracked player body after the hop. A proximity event must not erase a simultaneous stronger weapon hit. Test the same frame and different orderings.
8. Keep natural landings, walls, furniture at rest, enemy attacks, ambient hazards, old unowned debris, cleanup and falls harmless to objectives. Player-caused indirect damage counts when source ownership is proven. If the player punches it into a wall, count the original strike only unless a separate existing skill legitimately deals collision damage. No damage from its own candy or debris.
9. At zero health latch defeat immediately, suppress new hops, release any pending callbacks, let the existing Health FSM crack, drop and complete exactly once. Never independently set GAMESTAGES flags or destroy the object early. Verify simultaneous proximity, final projectile, out-of-room recovery and cleanup. Use a single reward claim per logical spawn, never per collider, pooled clone or OnDestroy.

## 3. Personality and feedback

- Idle — retain the laugh and hiding place. A nearby player gets a cheeky sideways look. Show a small candy glint so the good head reads as a prize. Avoid adding a new board, health bar or forced stop.
- Approach — preserve the current hop. Alternate a short sidestep or backward hop when a safe landing exists. Avoid blind jumps through walls and new jumps into the headset. Keep the existing hide-and-seek pacing. Do not auto-reveal a hidden head through scenery.
- Landed hit — stop playing the metallic block. Use one localized snow puff, squish, surprised face and a short squeak. A surviving head can recoil for about 0.15 s, then hop to cover. No extra invulnerability. Respect the current face atlas and do not fight Jiggle or existing animation owners.
- Last HP — optional nervous wiggle and visible crack on the shell. When a clean player attack finishes an airborne head, briefly show a dizzy face and arc the bonus sweets outward. Read airborne from actual hop and ground state, excluding teleport, recovery and growth.
- Keep seasonal sounds and fragments consistent. Reuse pooled effects. No camera shake, player launch, glare, new per-frame searches or expensive fragments. Keep first-person VR readability at 3 m.

## 4. Reward both styles without flooding the room

Start with ordinary stat candies only. Keep Candy Thief, Magic Candy pity, skill choices, armor, XP, seed pieces, Clover Coins and shop payouts under their existing owners. Do not add direct Wrap grants. Eating a physical sweet should still use the existing stat, Wrap and dominant palm-colour rules exactly once.

| Event | Proposed payout |
|---|---|
| Valid chase travel | Existing spacing for that prefab, initially preserve the authored cap |
| Early one-shot | Guarantee at least 3 total real sweets, including native break loot |
| Normal finish | Guarantee at least 1 sweet in the final burst, even after a long chase |
| Skill finish | +1 for an airborne kill OR a direct projectile/throw from at least 4 m |
| Perfect catch | +1 for a midair finish with an ordinary thrown room prop such as a book or cup |

Bonuses are optional and limited to two per head. A thrown book in midair can earn both. One current-example payout if native break loot is zero — early grounded punch gives 3, early long shot gives 4, early book hit in midair gives 5. A chase with four trail sweets and a normal finish gives 5 total. Existing native rewards are never duplicated.

1. Measure native final loot before implementing a top-up. Let T count successfully spawned eligible trail sweets, B count actual native final sweets and S count skill bonuses. Add max(0, 3 - T - B, 1 - B) + S extra sweets, respecting the shared safety budget. Do not guess B from a prefab comment. If random drops resolve later, integrate at the final drop callback. If the stage clears immediately, pay into the next safe existing spawn container once. Never stall room progression for a pickup.
2. Keep a single cap for trail and new rewards. Reserve up to three places for the finish within the current 35-candy budget, accounting for actual native drops. Do not suppress unrelated native loot. The 35 limit is a safety ceiling, not a target. Log typical counts before lowering it. Roll from CandyKinds active IDs only. Prefer two different colours in a burst when possible.
3. Inventory/CandyTrail.cs currently measures horizontal movement and instantiates drops under CurrentlySpawnedStuffs. Add an opt-in scoped counter and reset-distance hook. Ignore spawn placement, rescue teleports, forced relocation, held dragging and cleanup. Keep total count across recovery. Do not reset the budget when it returns. Prevent very fast physics steps from producing an unbounded same-frame burst.
4. Inventory/CrushCandy.cs can destroy a trail candy under a settled head. Give its own fresh trail a brief grace period or choose clear spawn points offset from the landing path. Emit final rewards onto reachable floor in a shallow fan, away from walls, holes and the player's face. Protect them from the finishing blast. Preserve normal grabbing, eating and cleanup. Do not auto-consume.
5. Never pay good-head loot for a bad twin, room unload, lost-object rescue or an object disabled before spawn completes. No reward duplication on save/resume. Track per logical encounter using existing settlement keys if stage replay can regenerate a cleared head.

## 5. Regression and delivery

- Force each good variant and its bad twin with the existing test override on disposable saves. Restore PumpkinCoinFlip.TestChance to -1 in finally. Confirm correct distribution once testing overrides are removed. Test Christmas and Everyday and at least one real stage transition per good variant.
- Capture before/after HP, number of hits, actual spawned sweets, activation source, kill credit and stage completion count. Cover walking close without a weapon, fists, bat, hammer, sword, book, cup, snowball, bottle, bow, gun, air slash, shield, beam, blast, nearby skill damage, full-power one-shot and air kill. List unavailable sources explicitly. Verify repeated beams, overlapping colliders, simultaneous last hits and near misses inside the wide proximity trigger.
- Push a live head outside, drop it below the floor and test rescue with low HP. Require the same HP, no progress, no recovery candy trail and a landing outside player approach range. Verify StagePumpkinRescue.Clear still sees the chase marker. A genuine defeat must complete once even during rescue. Keep player attacks possible on a rescued head.
- Verify a non-damaging floor collision, an attack during a hop, a fresh spawn near furniture, a room with no safe landing, interrupted transition and reload. Exercise other runner families, cauldron, bomb twins and hide-and-seek. Check 20 spawn/finish cycles for leaked effects, candy buildup and frame spikes.
- First deliver working hits and normal chase on the three good heads. Then add bonuses and reactions with independent toggles. Keep rollback local to those prefabs. Document changed files, setup menu changes and actual enabled modes. Separate Editor test results from PC VR and standalone Quest results.
- Save plan/game/429-Candy-Chase-Snow-Heads-for-GPT.md plus evidence ZIP with short clips of a chase, book trick shot, beam kill, out-of-room rescue and bad twin, and a table of rewards by variant. Do not publish.

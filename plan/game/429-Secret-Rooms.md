# 429 | Secret rooms for Claude Code

**Implementation brief · 27 December 2026 · Ready to build**

Build and wire three optional encounters behind the existing Bedroom and Living Room secret doors. Prioritize Barrel Labyrinth. Give the Knight a reason to listen, investigate, smash through a shortcut and recover a piece of the Green Seed. Aim for 15–40 seconds of voluntary play. The player can leave immediately, even with bugs alive. No timer, forced fight, extra stage, menu, rest prompt or additional unlock.

Read CLAUDE.md, docs/429-Story.md, plan/art/Doors/README.md and plan/game/429-Spider-Barrels.md. Protect concurrent work. The findings below come from source and prefab inspection. Confirm scene overrides, active themes, pickups and event order in Play Mode. Treat tuning numbers as starting values.

## 1. Preserve the existing door and room

| Existing project path | Keep or extend |
|---|---|
| Assets/Prefabs/Bases/Bedroom_Kit_Base.prefab | Big set, north entrance, local +Z, inside trigger about 7.3 m square |
| Assets/Prefabs/Bases/Livingroom_Kit_Base.prefab | Living set, east entrance, local +X, inside trigger about 8.8 m square |
| Assets/Scripts/Rooms/SecretRoom.cs | Own opening, smoke, floor, teleport, doorway obstacle, fall edges, entry light, achievement and folding |
| Assets/Scripts/Rooms/Editor/SecretRoomSetupMenu.cs and SecretSeedChestMenu.cs | Trace kit rebuilds. Preserve references and settings through regeneration |
| Assets/Scripts/Adventure/AdventureRun.cs and RoomPlan.cs | Use the existing run seed and stable Roll helper |
| Assets/Scripts/Combat/KnightArmorHider.cs | Preserve the existing secret-room armor opportunity and carry-over |
| Assets/Scripts/Adventure/SpiderBarrelDirector.cs and Assets/Scripts/Enemies/SpiderBarrelCharge.cs | Share charge, collision, stun, player targeting and cancellation behavior |

Record one normal opening, reward and fold in both hosts before editing. Confirm the exact two linked door objects. Leave all other doors, shortcuts, drop-offs and existing knock clues alone. The inside trigger is a head-entry detector. Measure the real floor, collision footprint and door opening before placing props.

Keep SecretRoom as the single lifecycle owner. Add a serialized settings reference and a master switch. Disabled, missing settings or invalid configuration must run the original pumpkin path. Select one content provider in Open where PumpkinWhenUp currently starts. Leave the pumpkin coroutine and WatchPumpkin behavior intact for Classic. New content waits for a stable floor, valid host and secret set. Never populate over an early entrant. Reserve the doorway and the player's tracked position, then use an alternate valid layout if needed.

Keep LightOn and its SecretRoomFound milestone tied to entry once. Do not spawn another pumpkin, raise another achievement or write a second GAMESTAGES progression path. On Fold, disable or run change, invalidate delayed work before the room disappears. Section 7 covers cleanup.

## 2. Choose different rooms without changing the main run

Launch targets per host are **40% Giant Mystery Pumpkin, 40% Barrel Labyrinth, 20% Treasure Vault**. Assign both hosts together, even when the player opens only one. This avoids the bias of rolling a second time after excluding the first result.

| First seeded roll | Pair |
|---|---|
| Below 0.60 | Pumpkin + Labyrinth |
| 0.60 to below 0.80 | Pumpkin + Vault |
| 0.80 and above | Labyrinth + Vault |

Use an independent 50/50 roll to swap Bedroom and Living Room. This yields the requested shares for each host and never repeats a type across the two. For configurable weights summing to 1, each pair weight is 1 minus twice the omitted type's weight. Reject values above 0.5 when enforcing distinct pairs. Allow explicit Editor overrides for individual tests.

Use RoomPlan.Roll(AdventureRun.Seed, stableKey) with versioned keys such as secret.v1.pair, secret.v1.swap and secret.v1.bedroom.layout. Use distinct keys for mirror, content shuffle, cues and vault rewards. Keep selection independent of discovery order, frame time, Unity's global random state and other room picks. Do not use GetHashCode or instance IDs. Same run and checkpoint replay should reproduce the arrangement. A new run may differ. If a legacy mode has no valid run context, keep Classic there. Do not create a save migration just for room selection.

## 3. Barrel Labyrinth — build this first

### First ten seconds

1. Smoke clears to reveal an intentional silhouette. Leave a sightline from the threshold to a recognizable center. The lamp turns on when the Knight enters.
2. A short green pulse travels through one aisle toward the hidden piece. A soft chime ends near it. Avoid a permanent waypoint.
3. The first reachable barrel offers a satisfying safe smash or throw. One suspect barrel knocks twice. The Knight can walk the aisle, throw a barrel through a wall of barrels or listen for the Seed.
4. After about 12 seconds inside without finding the piece, repeat the clue more clearly. After 22 seconds, pulse the target's seams every few seconds. These are hints only. Keep the room open until the normal host transition.

### Four authored layouts

Build local-space anchor sets with entrance at the near edge. Author small and large fits, reusing a normalized pattern where practical. Align forward to the host's actual doorway. Mirror across the entrance axis. Only permit rotations with a valid entrance and exit. Shuffle contents independently of geometry.

| Layout | Arrangement | Shortcut and visual focus |
|---|---|---|
| Spiral | Two staggered L-shaped rows curl around an open center. Offset the second opening by one turn. | Smash the inside elbow for a direct route. Keep a visible opening toward the exit. |
| Clover | Four rounded clusters surround a small central clearing. Leave a cross-shaped aisle. | One barrel removed connects two lobes. Use the existing clover motif at the center. |
| Warehouse | Three staggered rows with alternating end gaps and one broad cross aisle. | A throwable book or barrel can punch through the middle row. Give the far corners clear sightlines. |
| Fortress | Two low front towers flank an open gate. A broken U of barrels surrounds the rear court. | Break either shoulder of the U. Keep the back court large enough to turn and throw. |

Use existing Wood_Barrel variants after checking actual sizes, XR grab, Health FSM, break drops and theme selection. Use alternating bands, heights and small angle offsets for rhythm. Keep the base layer grounded and stable. Start single-height. Allow a second barrel only on validated stable supports away from the entrance. The target and living barrels always sit on the floor. No hidden solid walls. Every barrel can break.

Reserve roughly 1.5 m clear at entry and 1.3–1.5 m aisles where floor dimensions permit. Validate with the actual locomotion capsule, teleport landing clearance, hand reach, walls and fall edges. Every target candidate must be reachable from a clear adjacent standing position without smashing other barrels. Exclude the first safe barrel, inaccessible corners and doorway. Draw Editor gizmos for footprints, paths, eligible targets and wake lanes. If it is too dense, use the smaller preset. Never shrink props or the player's clearance to hit a count.

### Contents per room

Each barrel gets one stable slot ID and exactly one primary outcome. Shuffle a fixed bag into eligible anchors. Choose the unique Seed first, then living barrels with safe lanes, then fill remaining slots. Reserve the safe first smash for a book or candy.

| Primary outcome | Full | Compact | Behavior |
|---|---:|---:|---|
| Secret Seed chest | 1 | 1 | Green seam pulse and chime. Guaranteed one recoverable piece |
| Candy | 6 | 4 | One ordinary candy each, occasional second within a room budget of eight. Rattle when shaken |
| Books and throwable props | 5 | 4 | One existing usable object each. Favor books, pillows and small toys |
| Healing | 2 | 1 | One modest existing heal each. No new stat type |
| Ordinary bugs | 3 | 2 | One small enemy per trigger, subject to threat cap. Scratching clue |
| Living Spider Barrels | 2 | 2 | Distinct from loose bug drops. Twitch, knock, unfold, charge |
| Weapon | 1 | 1 | One existing ordinary weapon with a metallic clink. Exclude legendary and progression items |
| Plain wood | 4 | 3 | Splinters and satisfying impact only |
| **Total** | **24** | **18** | Armor is handled independently once per room |

Use the actual break/death event, with a per-slot consumed guard set before spawning. Handle fast simultaneous breaks, thrown barrels and chain reactions. Despawn, pool release and room collapse never count as a successful hit. Disable duplicate default loot only on these instances. Preserve normal hit sounds, break art and grabbing. No barrel should pay twice because both a charge and Health FSM reported the impact.

If the Seed barrel is thrown away, falls through the floor or is removed by a non-break cleanup while the room is still valid, move that same unresolved reward to a reachable vacant anchor. If the player breaks it outside, drop its chest at the nearest safe interior anchor. Reuse a single reward identity. Never reroll or recreate a collected piece. Keep loot clear of faces and floor edges. A pickup must never require reaching through another collider.

## 4. Spider Barrels before combat

The normal director waits for a fight. A secret room folds when its host leaves. Use a local encounter controller that wakes on entry, with shared charge behavior. Do not fake a wave start, call the director's normal Enter, consume its run quota or let it discover these special barrels as ordinary candidates.

- Start with no active threats. Allow at most two live or reserved threats total, including loose bugs, charging barrels and stunned spiders. Only one charge at a time. Space wake attempts by at least four seconds. When capped, defer a dormant wake. For excess ordinary bug breaks, use a harmless escaping bug effect instead of a delayed swarm.
- First candidate wakes after the player has entered, had at least three seconds to look around and disturbed a nearby barrel. Second may wake about 1.5 seconds after revealing the chest, only if safe. Never require either one to activate. If the player breaks a dormant living barrel, release its single stunned spider if capacity permits. Do not also start a charge.
- Require an untouched, grounded, unheld candidate with a clear visible path, safe floor and at least 2.5 m separation as a starting threshold. Take aim from the tracked player position. Give two knocks, eyes and legs, then at least one second of readable warning. Lock direction before rushing. Cancel if grabbed, target exits, path becomes unsafe or the player is interacting with the chest. Never charge someone from behind or through the doorway.
- On first impact, break once and release a single dizzy spider at the last safe valid floor point. Reuse the existing recovery behavior and tuning. Transfer its threat slot atomically. Verify the NavMesh supports the aisles and the spider can leave its spawn. If no valid point exists, use a harmless pop. Do not force a spawn in the player's body.
- Respect the existing spider feature switch. When disabled, use ordinary prop outcomes. Keep all secret bugs out of wave counts, bonus objectives, Seed payouts and host combat. End pursuit at the room boundary. Never block the exit.

## 5. Treasure Vault — one deliberate choice

Place three chests in a shallow arc, lids facing the doorway. Use the existing chest art and distinct raised icons readable from 3 m. Preserve the Knight palette, gold edging and glow. Color is a secondary cue.

| Chest | Symbol | First-pass payout |
|---|---|---|
| Red | Crossed swords | One ordinary offensive weapon and one attack candy |
| Blue | Shield | One defensive item and one heal. Substitute a defensive candy when no eligible item exists |
| Green | Leaf | 25% secret Seed chest, otherwise two existing magic or skill candies. Show a small spark or Seed silhouette before selection so the player knows the offer |

Use a deliberate direct handle grab or lid lift. Mere hover, stray throws and spawned debris must not make the choice. First valid interaction claims a shared room latch before starting any animation. Disable both losing handles immediately and dissolve those chests over roughly 0.4 seconds. Keep the chosen reward within reach. No fee, lockout of progression, permanent equipment grant or mandatory fight. Skip mimic attacks for the launch version.

Inspect Reward_Chest_Look.prefab for reusable art. Adventure/RewardChest.cs is a room-win presentation with its own candy behavior. Keep Vault payout independent of room completion, Wraps and Clover Coins. For a green Seed offer, use the real secret chest exactly once, avoiding a second visible chest nested inside the first.

## 6. Classic, rewards and armor

Keep the existing giant pumpkin and themed presentation, including test overrides. The inspected prefabs roll 25% Seed first, then 50% giant bug among the remaining outcomes. That gives 25% Seed, 37.5% giant bug and 37.5% fountain of 33 candies. Bedroom uses Giant Spider and Living Room uses Giant Cockroach. Preserve this branch as the fallback.

Extract or reuse the existing secret chest spawn and cleanup from SecretRoom.Broke and TakeAwaySeed. Use Assets/Prefabs/Items/Chest/Treasure_Chest_and_Seed_Secret.prefab and Seed_Secret. Never set a normal room gear flag, grant a piece at reveal or call an extra bonus grant alongside the pickup. Track the actual chest and spawned piece by owner, including when carried across the threshold. Remove an unclaimed piece before the next wave can count it as a normal objective. Respect current pickup and checkpoint semantics. Test both consumed and held-but-unclaimed states.

Preserve KnightArmorHider's single secret-room opportunity, glint, permanent ownership checks and carry-over. Reuse its Up/Broke/Gone lifecycle or add generic wrappers retaining current callers. Key it to the SecretRoom instance once. Use one designated non-living, non-Seed barrel for the Labyrinth and a shared central crest for the Vault. Any confirmed Vault choice reveals its reserved armor. If unopened or lost, release the reservation once. Do not roll for every barrel or chest. Keep armor glints visually distinct from the Seed clue.

**Balance warning.** With equal discovery and full searches, each host offers 0.40 × 0.25 + 0.40 × 1.00 = 0.50 expected Seed pieces before Vault. Green choices can add up to 0.05 more on average. Across two fully explored rooms this is 1.0–1.1 expected pieces versus 0.5 before. These are opportunities, not guaranteed pickups. Keep the Labyrinth guarantee. Measure rooftop tree health, Seed Power use, bonus triggers and boss time with and without both secrets. If too generous, tune the Vault reward or Labyrinth appearance rate first. Leave the main game difficulty and Classic payout intact in this task.

## 7. Cleanup, VR performance and rollback

Maintain a content root and a registry of spawned objects that can detach. On fold, death, slot switch, reload, disable or abandoned build, close the payout latch, stop new spawns and cancel timers, charge damage, projectiles and audio. Release armor reservations and unclaimed Seed rewards before host combat. Return room-owned enemies, dormant barrels and debris to their appropriate pools. Respect existing XR ownership for legitimately taken weapons or props. Never destroy an object in a hand without the normal safe release path. Verify teleport, fall edges, doorway obstacle and room light follow the original lifecycle. Leave the original floor teardown running.

Sleep stationary rigidbodies. Reuse materials and pooled effects. Avoid per-barrel Update loops, dynamic lights, repeated scene-wide searches and all-at-once expensive physics activation. Check 18 and 24 barrels on device with chain breaks. Profile against Classic at the same refresh rate, including CPU/GPU frame times, allocations, awake bodies and burst debris. Prefer compact layouts and fewer fragments if needed. Keep cues and rewards identical in meaning. Do not report Quest performance based on the Editor.

## 8. Build and test in order

1. **Baseline and selector.** Add settings, a feature switch, forced room/layout/target controls for development only and seed logging. Simulate 10,000 seeds. Assert distinct host types, stable reloads, correct marginal frequencies within two percentage points, and unchanged main room selections. Preserve ForceSpider and ForceSeedChest tests by forcing Classic for those tests.
2. **First playable.** Force Bedroom Spiral with compact contents. Check the safe first smash, guaranteed reachable chest, throw outside, armor and exit. Test fold during setup. Repeat in Living Room before expanding.
3. **Labyrinth.** Add all layouts and validated mirrors, then bugs and both living barrels. Automate bag totals, one target, path clearance and stable assignments. Test grabbing a suspect, simultaneous hits, interrupted charge, disabled spider setting, lost target and rapid destruction. Capture a short first-person clip for review.
4. **Vault.** Force each offer, both green outcomes, two hands selecting on the same frame, accidental hits, leaving unchosen and folding mid-animation. Assert one payout and zero added normal room rewards.
5. **Integration.** Wire both production kit prefabs and their rebuild paths. Verify actual GAMESTAGES spawning in both themes, pre- and post-first victory. Test opening only the second door, skipping both, repeating after death, checkpoint resume, save-slot change, and a normal fight immediately after folding. Run ten open/fold cycles. Verify no duplicate events, stranded enemies, lost armor, leftover colliders or hidden Seed grants.
6. **Deliver.** Enable the tested set for normal play after Editor checks. Retain the one-switch rollback. Report changed files, any failures, tuning locations, forced-test steps, seed logs, headset checks still pending and before/after captures. Record implementation status in docs and link from plan/README.md. Keep going through independent work if the headset is unavailable.

## Later content

Keep the same room interface for Forgotten Toy Room (break Jenga structures), Spider Nursery (open web cocoons) and Fairy's Sanctuary (a quiet healing garden). Leave them out of the first release and its selection table. Revisit weights and the no-repeat algorithm when expanding beyond three.

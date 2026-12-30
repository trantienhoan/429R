# 429 | The giant snowman's ice attacks

Claude Code implementation brief • Gate-independent Adventure finale • PC VR and Quest

Save this file under K:\Repository\429R\plan\game. Check local instructions, HEAD, working changes, Unity version, active Christmas prefab and scene overrides first. The reference below is the GitHub default branch reviewed for this brief. The working PC may have newer changes. Keep unrelated work and player saves intact. Use a disposable slot.

## What the fight should feel like

The Knight hears the ice split, sees the exact path, makes one quick decision, then sees the giant advance through his own shattered ice. A hit buys the giant time to approach. A successful dodge buys the Knight a clean shot. The giant's avalanche gives the Knight ammunition. Keep the fight funny and readable at the same time.

Build and test these in order. Ship no defaults without an in-headset check.

| Milestone | Implement | Exit check |
|---|---|---|
| A | Baseline, shared ice effects, Frost Fissure and approach | A marked line can be dodged, a hit slows once, the giant closes distance |
| B | Snowball Avalanche and Frozen Ring | Catch-up ammunition survives and players can reach a gap |
| C | Snow Breath, Falling Icicles, Ice Prison | Test each separately with an opt-in switch after A and B work |
| D | The Last Laugh and difficulty variants | No overlapping old combo or lost boss progression |

Keep one switch per attack and a master off switch that restores legacy selection. Stop for a first headset playtest after B if the later attacks have not yet been validated. Do not make all seven moves part of every random rotation.

## 1. Inspect the real integration points

Under Assets/Scripts inspect the following. Names for new files and controls in this brief are suggestions.

- Enemies/PumpkinBossBrain.cs owns Phase, Act, ChooseAttack, LockAim, PlayerFloor, the main Update, hit dispatch and cleanup. Trace the actual Snowman_Boss_Z instance and theme binding. Restrict the feature to the Christmas final encounter in mobile Phase.True, after transformation. Exclude intro, practice copies, Halloween, cutscenes, death, stationary or broken movement states where the approach cannot work. Use an explicit encounter/variant flag. Do not infer eligibility from object name alone.
- Enemies/PumpkinBossBrain.Challenge.cs owns KeepStand, SecondOwed, ComboVolley, NewAfterSpin and existing low-health obligations. Stand uses below 65% and below 30% only with byTable. Outside that path derive local ice bands from HealthShare. Never force Challenge or mutate Stand to unlock attacks on a first run.
- Inspect SnowBossBody, SnowBossFace, SnowBossGem, actual Animator clips, hand markers and the existing floor effects. Preserve the grounded lower snowball, independent face and hat, sockets, hit spheres, weak spots, scale and current health. No replacement rig.
- Trace StartClapWave and UpdateClapWave for floor projection, direction, effects and one-hit logic. Give ice its own cast state and timing. Never fire a clap, old ground blast damage, projectile rain, or slam hit event from a reused animation by accident.
- Inspect HitPlayer, PlayerDamageShare, the PlayerHealth FSM, armor, Bubble, guard shield, PlayerRevive, Checkpoints, Locomotion/PlayerSlow.cs, PlayerWeb and ordinary hurt slowdown. Record how a real successful hit, absorbed hit and block are distinguished.
- Inspect UpdateFriendly, RecycleFriendly, held-object checks, BossArenaPresents and the throwable snowball prefab. Record maximum loose supply and which events refill it. Reuse existing ownership and cleanup.
- Record current encounter behavior with ice off. Capture attack mix, arena bounds and floor height, normal movement speed, punch reach, time to reach the Knight, player HP, armor, damage and frame times. Measure first run and Defence III. Do not tune base HP, damage or weapon power in this change.

## 2. Structure and decision rules

Keep the brain in charge. Put the new logic in a separate partial PumpkinBossBrain.Ice.cs if the current class is partial. Otherwise use a local encounter component with narrow callbacks. Keep tunables in a small serialized settings block or project-standard asset. If adding an Act, append it and audit every switch, exit, animation event, timeout and test. Do not renumber existing serialized entries.

Each cast has a monotonically increasing ID, owner, attack type, lock point, floor origin, phase start, next impact, consumed flags and tracked pooled effects. Use the existing scaled encounter clock. Freeze timers on pause. Invalidate the ID before cleanup so no late callback can damage anyone. Keep one attack controller and one source of damage per cast.

1. Preserve required actions and close-range counters. In ChooseAttack, evaluate optional Fissure at an ordinary ranged decision, after mandatory challenge actions, forced recovery, cyclone, owed summons, required slam and close punch. Replace an eligible ranged choice on that turn. Never enqueue a second attack on the same frame. Keep the old choice available if no ice attack is valid.
2. Start with a 5 s grace after mobile form begins. First eligible long-range opportunity can show Fissure. Later use a seeded 35% roll once per eligible attack decision. No rolls every frame. Suggested family cooldown 5 s after recovery plus individual cooldowns from cast start. Require one ordinary action between ice casts. Prevent consecutive copies. Do not starve the signature slam, ammunition supply, charge or old challenge mechanics.
3. No new ice windup during active damaging clap, rain, pending second slam, volley, scripted supply landing that hides the cue, revive or existing hard control. Defer if a safe direction is unavailable. Use a brief fallback to ordinary chase, never wait forever. During ice recovery allow normal player damage, stun rules and victory.
4. Show only one major warning at a time. After a damaging ice hit, prevent a new boss impact for at least 1.0 s. A follow-up punch always has its usual visible windup. If the player dodges, the boss remains committed to the marked path and gives a 0.75 s punish window before choosing again.
5. Cancel on boss death, despawn, room change, player down, rescue, interruption before impact or reset. Clear warning geometry, pending hit flags and frost from this encounter only. Existing earned snowball ammo uses normal cleanup. Restore normal AI and animation when appropriate. Never delay victory for a queued attack.

## 3. Frost Fissure • first playable slice

| Setting | Starting value |
|---|---|
| Trigger | Beyond current punch reach plus a small buffer, inside the clipped 10 m lane |
| Warning | 1.0 s minimum after the line becomes readable |
| Lane | 10 m maximum, 1.4 m total damaging width |
| Movement | Wave front 12 m/s, one hit across the entire cast |
| Visuals | 0.8–1.6 m high, about 0.8 m between clusters |
| Hit | 5% current maximum HP before normal defenses, no launch |
| Frost | 60% movement speed for 2.2 s including final 0.5 s ease-out |
| Cooldown | 10 s, also subject to family cooldown |

### Choreography

- At commitment, raise one fist and flash the underside icy blue. Use a short mischievous laugh and a rising glassy crack. Lay two thin blue-edged dark cracks and a luminous centre seam along the entire danger lane. Keep the edges visible against snow. Do not rely on colour alone.
- Snapshot the tracked PlayerFloor XZ and flatten direction from the fist's expected floor contact. Verify room-scale offset. Lock it as soon as the warning appears. Never track after lock. Abort if direction is degenerate or the actual arena surface cannot support a fair lane. Draw the same clipped shape used to hit.
- At the contact marker, play one heavy crunch and snow puff. If the chosen clip lands later than 1 s, lengthen the warning to match it. Avoid global animation speed changes. Raise uneven wedge-like crystals in order from the giant to the end. Sample the last segment even on a long frame. A 10 m lane takes about 0.83 s after impact.
- Grow each cluster in about 0.10 s, hold roughly 0.25 s and shatter or sink over 0.25 s. Use shorter fragments at the headset, no shards through the eyes. Leave no collider, navigation obstacle, teleport exclusion or hidden damage trail. When the boss crosses the remnants, break them early with a small side spray.
- On hit, move toward the Knight immediately when the impact animation permits. Use normal pathing and FormSpeed for up to 1.35 s, stopping at ordinary punch range. No teleport, bonus lunge, instant auto-hit or extra charge. Preserve steering and boundary rules. Check whether the travel actually closes the gap before increasing slow.

### Reliable hit test

Use XZ. Derive the tested lateral width directly from the preview. A centre-based lane has half-width 0.70 m. Do not silently add the clap's extra player padding. If using a body radius, include it in the preview and safe-space calculation. Clamp the front to the lane end. Test the swept interval from previous to current front before retiring it. For moving players, interpolate player position at the crossing of the moving front, with a small visible thickness. Distinguish teleport from walking so an instantaneous blink across the lane never creates a phantom collision. Test the destination against the current front. Ignore a player already airborne under the encounter's normal ground-hit rule.

Mark the cast consumed on first valid contact including a block. Multiple columns, hands or colliders can never hit twice. For V and fan patterns use a shared consumed flag. Damage only the active front. Test centre, just inside, just outside, final frame, player crossing, teleport, block and a forced frame hitch.

### Damage, protection and frost

The stock HitPlayer helper may apply PlayerSlow with noTeleport=true and can launch the player. A zero launch vector alone does not solve that. Keep the ordinary attacks unchanged. Add a narrow ice hit option or route through the common health pipeline with explicit control over secondary reactions.

- Determine actual maximum HP using the live stat system. Compute the target pre-mitigation amount once. The share argument of HitPlayer scales an existing event and is not a percentage of max HP. Inspect base event damage, rounding and chaos modifiers. Avoid scaling twice. Example at 100 max HP with no defenses is 5 damage, at 200 it is 10. Preserve armor, toughness, Bubble, hit immunity, death, BlowsLanded, feedback, and any temporary damage-share cleanup even if the hit is rejected.
- A valid frontal shield guard or Bubble negates the hit and frost. Consume Bubble only through its normal rule. Ignore immune and reviving players. Treat a completely absorbed hit as protected for frost. Never apply frost on a lethal hit. Do not bypass health logic by writing the player's HP directly.
- PlayerSlow currently combines the minimum speed share with the latest expiry. A direct Apply call can extend a stronger web. Prefer a separate frost share and expiry composed by minimum with existing movement factors. Preserve existing web, hurt and teleport timers. Do not call EndWebSlow to cancel ice. Never multiply slows or refresh frost while active. Add 1 s frost immunity after expiry. Preserve current speed upgrades when restoring movement.
- Keep turning, physical head/hand tracking, aiming, grabbing and teleporting available. A web can still independently restrict teleporting. No forced camera translation, roll, shake or artificial head motion. Sell the quake with optional haptics, prop motion, sound and floor particles. Test vibration with accessibility settings off.

## 4. Snowball Avalanche • the giant supplies ammunition

Use when the player is outside melee range and the arena has space. Weight it higher when the Knight has few loose snowballs. Cooldown 15 s. Reuse a scoop or throw pose. Show raised shoulders, snow gathering between hands and projected paths for at least 1.1 s. No extra projectiles from the original clip.

- Start with three rolling snowballs, about 0.9 m in diameter, at 3.5–5 m/s. Release 0.35 s apart on locked, spreading paths. Try four or five only in higher tiers after validating a safe corridor. Clip to arena bounds and stop at walls. Maintain a reachable corridor at least 1.5 m clear after ball radii. If geometry is cramped, reduce count.
- Make hostile balls distinct with a dark blue cracked shell, snow wake and rolling sound. They can be dodged, blocked or broken by a deliberate strike. Suggested direct hit 5% max HP, no frost or forced launch. One player damage event per entire barrage. Others can still be smashed.
- Use simple simulated rolling and swept sphere tests. Break only approved expendable props through their usual break path. Protect collectible fruit, armor, rewards, fire sources, held props and progression objects. No chain of uncontrolled physics explosions.
- First two player-broken balls each yield up to two ordinary grabbable throwable snowballs within the existing supply cap. Reuse the friendly system and avoid double credit. Blocked or expired projectiles cannot farm unlimited ammo. Spawn on reachable ground away from hands and walls. No new currency, loot rolls or enemies. The resulting ammo must behave exactly like existing boss ammunition.
- Verify arrows, thrown objects, melee and shield interactions. A player who dodges everything must still get the ordinary resupply. Test an arena already full of pickups and an empty one.

## 5. Frozen Ring • move through a gap or guard

Use at medium range below 65% HP. Cooldown 14 s. Both fists light up and strike together. Telegraph safe sectors at the player's distance for at least 1.2 s. Grow a circular front from the giant at about 4 m/s, 0.45 m thick. Stop at the arena boundary. First pass has three fixed gaps. Test two on higher Defence levels only if reachable.

Show violet-blue teeth on dangerous arcs and clean openings bordered by bright green chevrons. Keep the gaps stationary in angle throughout the cast. Use the same angular mask for rendering and collision, including wraparound at 0 degrees. Check radial crossing between frames. One hit per cast, 6% max HP, 30% movement reduction for 2 s, no launch. A frontal shield blocks the pulse.

Before committing, verify an opening is reachable from the player's current position at current effective speed with a reaction allowance of at least 0.35 s. Allow body clearance and obstacles. Widen or rotate the gaps before lock, slow the front or skip the attack if necessary. Never require jumping, crouching, physical sprinting or owning a shield. Test the wall, corners, minimum cast distance, seated play, slow builds and a webbed player.

## 6. Optional moves after the first headset pass

| Move | Telegraph and action | Counterplay and limits |
|---|---|---|
| Giant Snow Breath | Below 65%. 1.4 s exaggerated inhale, cheeks puff and a ridiculous sneeze. Mark a fixed 60° cone out to 6 m. Exhale for 0.8 s, then wobble for 1.2 s. Cooldown 18 s. | Step sideways or block. One hit, 3% max HP, 30% slow for 1.5 s. Push a few unheld lightweight props or ordinary bugs visually. No player suction, headset fog, ragdoll swarm or gameplay-critical displacement. |
| Falling Icicles | Below 65%. Stomp, then mark three 0.6 m radius circles with at least 1.2 s warning each. Space impacts by 0.4 s, one near the locked player and the rest nearby. Cooldown 16 s. | Ground markers provide the complete warning. Leave an exit. One 4% hit across the set. No frost. Pool the falling visuals. One optional small blunt ice pickup uses existing throwable logic and supply cap. Skip until an approved pickup exists. |
| Ice Prison | Below 30% on higher Defence after testing. Lock a broken circle about 2.2 m from the player's floor position. Warn 1.3 s. Raise five short columns, leaving one obvious 2 m opening toward playable space. Fade after 3 s. Cooldown 22 s. | Any deliberate hit breaks a column. Passing through an intact one costs 3% HP and 25% slow for 1.2 s, once total. No solid cage or blocked teleport. Skip near walls or other hazards. A later slam must have its own full warning and allow escape. Never guarantee the combo. |

Reuse existing animation clips or secondary visual children. Never scale a gameplay root, head tracker, hat anchor or hit collider to make a joke. Keep each new attack visually distinct. Give priority to the fist cue over background snow.

## 7. The Last Laugh • one late-fight sequence

Use only after individual attacks have passed. At the first crossing below 30% HP in mobile form mark one pending opportunity. If the threshold was skipped during transformation, evaluate once when mobile. If the boss dies, victory wins immediately. No health gate, invulnerability, healing, stun immunity or forced delay.

KeepStand already queues rageOwed or comboOwed at low health. Choose one finale per encounter. Start with the new sequence disabled wherever a required old combo is due. For an experimental replacement, route the original low-health decision explicitly to one branch, preserving all other challenge rules. Never trigger the old finale immediately before or after the new one. If an old scripted combo has started, keep it and skip Last Laugh this fight.

| Earliest beat | Action |
|---|---|
| 0 s | The giant laughs, both fists charge, sky tints slightly darker. Use existing music controller and preserve floor contrast. |
| 1–2 s | Preview and strike one centre Fissure. |
| 3–4 s | Preview and release two diagonal lanes with a safe wedge. |
| 4.8–6 s | Preview the Ring with three generous openings, then expand. |
| 8 s or later | Once the ring has cleared, start the existing fully telegraphed jumping slam. Never force landing at a fixed timestamp. |
| After landing | About 3 s of visible exhausted recovery with ordinary incoming damage. Return to standard AI. |

These are earliest times. Advance on actual completion and safety checks. Do not let the ordinary slam scheduler add a second slam or volley to the finale. The timeline owns cooldowns during this sequence. Use one shared frost application for the whole sequence. If a player is hit, delay or drop the next pattern until there is a clear dodge. Skip unsafe beats. Cancel on normal stun, rescue, phase exit or death and do not restart an already begun sequence. Restore sky and audio on every exit. No extra BGM source.

## 8. Difficulty and art budget

| Difficulty | Fissure pattern | Warning |
|---|---|---|
| First adventure | One line at 12 m/s | 1.0 s |
| Defence I | One line at 14 m/s | 1.0 s |
| Defence II | V pair at 12 m/s with a clear wedge | 1.2 s |
| Defence III | Three lines at 12 m/s, 0.25 s apart, all marked before the first | 1.35 s |

These values are playtest defaults. Keep damage and slow equal across tiers initially. Never increase both lane count and damage automatically. Use a single line when geometry or slowdown eliminates the escape route. The first encounter with any pattern should favor readability.

- Build three chunky faceted ice-cluster meshes with dark navy bases, cyan faces and pale tips. Shared opaque material or current atlas, bright edge accent and small pooled snow puffs. No glass refraction, heavy transparency, dynamic shadows, unique material clones or real-time lights.
- Start with a hard visual budget of 24 visible clusters, 12 short-lived chip effects and five hostile balls. Recycle behind the front. Lower decoration density first. Never hide active danger lanes, gap borders or warning cues if a pool is exhausted. If a warning cannot render, suppress its damage.
- Keep inactive objects asleep. No Rigidbody per shard, collider per spike, full-scene searches, per-frame LINQ, repeated audio source creation or continuous spawning. Pool through existing project systems. Group directional cracks by wave. Limit haptics to a light impact cue and stronger confirmed-hit cue. Avoid stacking the same impact sound across columns.
- Profile a dense arena with bugs, presents, existing snowball supply, Tree fruits and the three-lane version. Compare CPU/GPU frame times, draw calls, GC allocations and active object counts against the same scene with ice off. Aim for zero recurring allocations in ice simulation. Confirm actual Quest and PC VR performance before final tuning.

## 9. Tests and report

Provide Editor-only controls to force each attack, choose a pattern, inspect ground geometry and replay a seeded fight. Ensure no force flags or helper objects ship. Log cast ID, tier, trigger reason, warning duration, locked point, actual contact, block reason, HP and armor changes, frost start/end, closest follow-up distance and cancellation reason.

- Run baseline and new tests at ordinary and low simulation rates. Sweep front from just before to beyond the endpoint in one frame. Test no repeated hit, crossing after the front, moving sideways, tracking offset and safe sectors. Verify visual and damaging edges match.
- Test 100 and 200 max HP, armor, Bubble, shield facing and turned away, hurt slow, stronger web before and after frost, player speed buff, teleport, Fairy rescue and pause. A web expiring during frost must return to the remaining frost strength, then normal speed. Frost never extends teleport lock. Check death during every beat.
- Test first adventure and Defence I–III, skips across HP bands, interruption, fast legendary sword kill, late Tree fruit arrival, weak spots, old combos, bug summons, player death/retry, untouched Halloween and ten arena reloads. Check no late VFX, sound, damage, supply duplication or save changes.
- Headset check in five minutes — dodge left and right using controls, step slightly off the tracking origin, block, take one controlled hit, escape the follow-up, break an avalanche ball and throw the ammo back, then cross a ring gap. Repeat seated. Capture what felt unfair before tuning.
- If Fissure rarely closes distance, measure cast recovery and chase start first. If hits lead to unavoidable punches, increase the gap before the next attack. If Ring is confusing, widen the openings. If visuals obscure the boss, lower the crest or shorten the hold before adding effects.

Write plan/game/429-Snowman-Ice-Attacks-for-GPT.md and an evidence ZIP with changed paths, switches, tested revision, rates of cast/hit/block/dodge, damage and slow traces, before/after frame timing, short first-person footage of each counter and failures. Report separately what was implemented, what is enabled, what ran only in Editor and what was verified on a headset. Include rollback steps. Do not claim a build or device test without running it.


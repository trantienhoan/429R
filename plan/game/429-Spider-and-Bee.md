> Reference copy • [Open current project source](../../docs/429-Spider-and-Bee.md). If the files differ, use the current source.

# 429 | Spider and bee personality pass

Claude Code, implement this in the current Unity project. Start with the spider encounter, verify it, then do the bees. Keep the Knight's first fight playful. Make the hardest minion reward a player who reads its attack, knocks it down and remembers to finish it.

## What the player should remember

| Enemy | Personality | Player's winning move |
|---|---|---|
| Spider | Brave with friends, easily startled alone | Swat the web to scare the pair, then smack the shooter |
| Cockroach | Persistent ground pressure | Keep the existing cockroach pass intact |
| Bee | A confident aerial duelist with a terrible temper | Sidestep the dive, knock it down, bait the angry last sting |

Keep health, damage, drops, population, difficulty multipliers and run length unchanged for the first pass. All new timings below are starting values in gameplay seconds. Expose them through the project's existing tuning pattern. Ship each species behind its own reversible switch.

## 1. Reconcile the live project first

Check git status and the current diff. Another pass touches SpiderBrain.cs, BugMerge.cs, WaveRush.cs, SpiderBrain.Roach.cs and AdventureRoaches.cs. Preserve that work and read docs/429-Cockroach-Upgrade.md. Keep new behavior in separate partials with small integration points. Avoid broad prefab saves or rerunning setup menus over unrelated edits.

Inspect resolved prefab variants in Assets/Prefabs/Enemies/Enemies_Smarter and the active room settings. These are the baseline values observed before implementation, subject to runtime scaling and merges.

| Variant | HP | Speed | Existing behavior to keep |
|---|---|---|---|
| Spider_Small | 6–10 | 1 | Melee only, despite the web prefab reference |
| Spider_Normal | 10–16 | 1.15 | Web shooter, 1 s windup |
| Spider_Fat | 10–16 | 0.7 | Slower shooter, 1.2 s windup |
| Bee_Small | 6–10 | 1.1 | Airborne poison shot, 4.5–7.5 s cooldown |
| Bee_Normal | 10–16 | 1 | Airborne poison shot, 3.5–6 s cooldown |
| Bee_Fat | 10–16 | 0.7 | Same shot interval, preserve its own special attack settings |

- In Assets/Scripts/Enemies inspect SpiderBrain.cs, SpiderBrain.Rare.cs and WebBall.cs. Follow TryStartWebShot, StartMakingWeb, DoWebShot, LaunchWeb, StartDive, DiveIn and BaseDamageTaken. Trace actual hit events, melee turn reservations, webShootersNow release and death/disable paths before adding state.
- Normal and Fat spiders already have a 3–5 s shot cooldown, speed 9 and a two-shooter setting. Spider_Web_Ball adds 20% white web. Assets/Scripts/Locomotion/PlayerWeb.cs already slows locomotion and suppresses teleport at full web. Keep the existing fist and held-weapon swat in the WebBall.cs collision branch that checks IsHeldOrFist.
- All three ordinary bees reference Bee_Poison_Sting_Small. It adds 30% web and poison at 1 damage per second for 4 s. Small and Normal already have feints, conditional kamikaze behavior, aim locking and homing settings. Check which settings apply to each attack. Ground Sting already slows for 1.5 s. Preserve existing status rules.
- Surviving bees can lose wings at or below 40% HP. Existing wingless toughness is 2, damage taken multiplier 1 and ground speed 0.8. They walk and melee. TryStartWebShot already excludes grounded flyers. Keep that guard and cancel any pending airborne release on wing loss.

### Confirm which rooms actually spawn them

1. Follow Editor/SpiderWaveSetupMenu.cs under Enemies and inspect the live -EnemyManager 0 and 1 wave entries. Record the first small-only and first mixed encounter if present. Leave the first wave composition alone.
2. In Assets/Scripts/Adventure/EncountersHouse.cs the barrel encounter calls Enemy(Set.bee, ...) when Done * 2 >= Goal. Check living.barrels in Assets/Resources/Adventure Settings.asset and Adventure/Editor/AdventureMenu.cs. Expect three Bee_Small at halfway with wave size five. Confirm the selected route reaches it and inspect the instance before enabling the feature.
3. AdventureFlow can skip Whack 6/7. Check the legacy -EnemyManager 4 bee setup separately. Keep skipped stages skipped. Exclude paint-game hover bees in EncountersPlay.cs, PumpkinBossBrain roar summons, other boss summons, tutorial, gates, trials, free play and rare/chaos overrides. If an ordinary Adventure route never rolls bees, report that separately and use a controlled test encounter for coverage.
4. Follow the current AdventureRoaches.RoleFor and TakeAdventureRole approach where applicable. Trace EnemyWave.Add, PlayMaker AddEnemyToWave, WaveRush and the direct Adventure Enemy spawn path. Assign eligibility per spawned instance and encounter, default off. Do not infer it from a prefab name or scene alone. Verify the role is present before the first decision and cleared on reuse. A merge must invalidate old pairings and recompute eligibility for the result.

## 2. Spiders | Brave in a crowd

**First wave.** Let the little spiders act like a gang trying to look scary. As they approach, the first one lifts its front feet and two nearby friends copy it 0.12 s apart. Use a 0.25 s visual beat during movement, once per encounter. On the first nearby sibling death, up to two idle small spiders hop sideways in surprise, then resume chasing. Limit displacement to 0.25 m along valid ground. Skip it when blocked, committed, stunned or down to the last enemy. Never delay the room clear.

**Mixed wave.** Pair one shooter with one visibly eager helper.

1. On an already approved ordinary white web windup, reserve the closest eligible idle Small within 2.5 m in the same encounter. Require a valid path and visible frontal approach. The shooter raises its forelegs and the helper wiggles in place. Give Fat a larger, slower squash within its existing windup. Solo shooters still work normally.
2. Only one pair can perform this routine per encounter at once. Start a 5 s group cooldown at release. Respect existing shot caps, line of sight, attack turns and personal cooldowns. No bonus shots. Allow ordinary actions for unpaired spiders.
3. **Swatted.** A fist or held weapon batting the white ball makes the shooter flinch for 0.55 s and the helper recoil for 0.35 s. Give the Knight an opening. Use a brief visual recoil and delay the next voluntary attack. No reflected damage, stun meter change, reward or interruption of a different committed attack.
4. **Missed.** On confirmed scenery impact or clean player dodge, the helper scuttles up to 0.45 m sideways, then may request a normal melee turn after 0.65 s. Preserve the full normal windup and range check. If denied, return to ordinary pursuit. The player should be able to hit the helper during its approach.
5. **Hit the Knight.** The helper celebrates with a foot tap and returns to its normal queue. Suppress the coordinated rush while the Knight is web-slowed. Never add extra web, root or teleport suppression.
6. **Cancelled or unknown.** Death, disable, merge, invalid target, pool return or timeout releases the pairing without a rush. Use a per-launch generation token and a single terminal outcome on WebBall. Reset before reuse. Handle swat before generic impact. Expire stale pair state after projectile lifetime plus a small margin. Keep webShootersNow accounting independent and release it exactly once through existing code. Exclude giant webs and bee shots.

Implement the visual reaction first. Add the paired rush only after swat, hit, miss and cancellation can be distinguished reliably. If a dodge cannot be identified, use confirmed scenery hits only.

## 3. Bees | Proud in flight, furious on foot

**Air.** Make the three-bee barrel ambush read like pilots taking turns. One bee dips its nose and raises its abdomen. The others bank visibly to the sides while it dives. A missed dive leaves the attacker hovering close enough for a satisfying swat.

1. Reuse the existing swarm dive selection. For eligible bees allow one committed dive per group. Rotate to a different ready bee when possible. Hold the next dive until at least 1.25 s after the previous pass ends. Waiting bees may reposition. Prevent poison release during the active dive and for 0.5 s after it. Recheck at release and avoid storing a burst of deferred shots.
2. Give the diver at least 0.65 s of visible anticipation within its windup. Use existing wing animation and spatial buzz if available. Alternate left and right approaches where clear. Start in view, aim from the tracked player's current torso position, and freeze the attack line at commitment. Verify lockAimAtWindUp and homingSting against the actual movement and hit code. A physical lean after commitment must work. Preserve unrelated projectile behavior.
3. On a miss or verified block, bank away from the headset and pause in reach for 0.7 s before rejoining. Use existing collision checks, stop at walls and avoid crossing the camera. No instant U-turn or second damage event. If a block cannot be identified, apply the opening on a confirmed miss only.
4. Make the first eligible dive straightforward. Later feints or kamikaze actions may use existing selection rules as exclusive alternatives. Never layer an extra lunge onto those actions. Maintain existing special-case cleanup. A lethal hit always wins over a transition.

**Ground.** Make wing loss a punchline and a warning. A surviving bee tumbles, shakes itself off, stomps forward and points its stinger like a tiny angry knight.

1. Trigger once on the existing wing-loss transition. Release flight reservations, pending shots and dive hit windows. Reuse the existing landing and ground navigation logic. Play a brief wobble on the visual child after safe landing. Keep it hittable and allow at least 0.6 s before its first ground attack windup. No free heal, invulnerability or forced survival.
2. For the first valid Ground Sting, lift the abdomen during the existing windup, lock direction, then take a short straight step of at most 0.35 m toward the target over 0.18 s. Stay inside the existing attack envelope. Clamp at obstacles, edges and the player collider. Skip the step if locomotion or animation ownership is unclear. Use the existing single damage event and recheck contact.
3. On a miss, leave the stinger comically stuck in the floor for 0.85 s. The bee wriggles, exposed to a thrown book, box or weapon. Resume ordinary walking and stinging. Allow another special step no sooner than 5 s later. No new poison, ranged fire, compulsory crouching or repeated floor strikes.

## 4. Integration and acceptance

Keep death, despawn, merge, wing loss, stun and existing forced movement above personality actions. Respect retreat and attack reservations. Release local ownership on all exits including interrupted animation, disabled object and room restart. Never move the XR rig. Animate a visual child or existing bones without accumulating offsets or changing hurtboxes. Prefer cached encounter members, existing effects and existing movement helpers. Avoid per-frame scene searches, LINQ, fresh materials, physics bodies for cosmetic tumbles and extra lights.

| Test | Pass condition |
|---|---|
| First spider wave, then one survivor | Copycat feet once, bounded startle, no Small webs, last enemy keeps approaching |
| Mixed spiders, fist and weapon swats | Correct pair recoils exactly once. Other shooters continue. Poison and giant shots unaffected |
| Web hit, wall miss, interrupted shot, shooter killed mid-flight | Only the confirmed miss permits one approach. No stale callbacks, extra damage or stuck shooter slots |
| Three bees at barrel midpoint | One readable dive at a time, no simultaneous poison release, no stalled barrel progression |
| Lean after lock, stationary block, wall and seated VR | Committed line stays fixed, one hit at most, clear opening after miss, no camera intrusion |
| Lethal blow vs surviving wing loss during shot or dive | Death resolves once or grounded state resolves once. No airborne attacks after landing. Ground miss leaves a punish window |
| Reuse, merge, restart, mixed cockroaches, bosses and minigames | No leaked behavior, lost rewards, changed wave counts or broken room completion |

Run repeatable tests for terminal outcomes and reservation cleanup, then play the actual rooms with switches off and on. Compare the same room seed and gear over five runs per setting. Record clear time, incoming hits, time webbed, successful swats, dives dodged and grounded stings attempted. If first-room time increases more than 10%, cut reaction delays first. If bees become easier than cockroaches, shorten the missed-dive recovery in 0.1 s steps before touching damage. Profile peak swarms for frame time and steady-state allocations on PC VR.

Return the changed files, tuning locations, switch-off instructions, actual spawn routes, test results and any untested headset cases. Capture one web swat with pair recoil and one dive through wing loss and missed ground sting if recording is available. Leave unrelated work untouched.

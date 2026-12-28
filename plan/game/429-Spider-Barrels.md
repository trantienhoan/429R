# 429 | Spider Barrels

Claude Code implementation brief • 26 December 2026 • PC VR and Quest

## Player experience

An ordinary wooden barrel knocks twice. Eight little feet unfold under the bottom hoop, two eyes peek out and the barrel leans back. It commits to a straight rush. Step aside, block, throw a book or smack it. The first solid hit bursts the wood and exposes one dizzy spider. Hit it while the stars circle or it gets up and chases you. A clean dodge should feel as clever as a direct hit.

The requested rules are occasional activation, legs, charge, break on impact, stunned spider and pursuit. The numbers, room choices, early grab and miss rules below are proposed first-playtest defaults. Keep them adjustable. No new tutorial, currency, objective, extra wave, boss or permanent save field.

## 1. Check the live project before editing

Read project instructions, check local changes and trace current prefab references in Unity. Preserve other work. These findings come from the serialized assets and source. Confirm runtime ownership and event order in Play Mode before wiring anything.

| Project location | What matters |
|---|---|
| Assets/Prefabs/BedRoom/Wood_Barrel.prefab and Wood_Barrel2.prefab | Ordinary candidates. Serialized rigidbody masses differ dramatically (710 and 6). Both have weapon behavior, Health and Damage FSMs and a Wood_Barrel_Drop_Pos child. Inspect grab, break, loot and damage paths on each. Start with the first. Do not normalize masses or patch every copy. |
| Assets/Prefabs/BedRoom/Wood_Barrel_1.prefab through Wood_Barrel_9.prefab | Separate scripted variants. Exclude all nine even if they look identical. Never use a name prefix or the Weapon tag to select candidates. |
| Assets/Prefabs/Items/Broken_Stuffs/ | Trace Wood_Barrel_Drop and Wood_Barrel2_Drop through the existing death route. Exclude Jack barrels and broken pieces. |
| Assets/PlayMaker Custom Actions/Enemies/SpawnFromBarrels.cs and Assets/Scripts/Enemies/BarrelBossCaller.cs | Reserved barrels can schedule enemies and a boss on Dead or on action exit. Leave these references and callbacks alone. |
| Assets/Scripts/Adventure/RoomSets.cs, RoomPlan.cs, Encounter.cs, EncountersHouse.cs and Editor/AdventureMenu.cs | SetUp selects the variant. PumpkinBroke ends the search phase. Cleared handles room cleanup. PopUpBarrels already runs BARREL SURPRISE and BARREL AMBUSH. Keep both separate. Check the actual settings asset against editor defaults. |
| Assets/Scripts/Common/PlayerAim.cs | Use Game.PlayerAim.PositionOf with the real PlayMaker player for tracked horizontal aim. Resolve floor height separately. |
| Assets/Prefabs/Enemies/Enemies_Smarter/Spider_Normal.prefab and Assets/Scripts/Enemies/SpiderBrain.cs | Reuse the normal spider, its seasonal appearance, health, damage and locomotion. Inspect Start, Update, ComeAtOnce, HoldOff, TryStun and OnDisable. |
| Assets/Scripts/Combat/EnemyHitDamage.cs and Assets/Scripts/VFX/StunStars.cs | Check kill attribution and existing Game.VFX.StunStars.Show effect. RoomSets.OnDied counts player kills with CountsAsKill. Protect bonus eligibility. |

First record one normal grab, throw and break per candidate. Log which FSM receives Dead, what fires before disable, what drops, and which manager counts the spider. Trace GAMESTAGES and the active enemy manager's end condition, including tag searches and global death listeners. Record baseline wave count and rewards. Do not assume any loose barrel is safe just because its prefab matches.

## 2. Select one safe barrel

- Add a small room-owned SpiderBarrelDirector under Assets/Scripts/Adventure and an instance-only SpiderBarrelCharge under Assets/Scripts/Enemies, or follow equivalent existing patterns. Keep references in existing Adventure settings with a master switch, prefab allowlist, normal spider reference, leg visual and tuning. Preserve settings through editor rebuilds. No scene-wide per-frame search.
- Pilot in THE BEDROOM and THE LIVING ROOM, the ordinary furniture variants keyed by room plus stuffs in AdventureMenu. After one completed adventure room only. Consider THE STORAGE classic later if reached after that point. Exclude all other variants initially, especially chaos, barrel encounters, boss calls, scripted puzzle props, secrets, Whack, tutorial, all gates, Back Road and rest areas.
- During SetUp reset previous state even if it returns early for a standard room. Capture eligible instances from the actual furniture spawn process, including delayed spawns. Validate exact source references and room ownership. Exclude required props, hidden objectives, spawners, stacks, containers holding other content, props already grabbed, moved or damaged, and anything with another owner. If no usable barrel exists in the pilot rooms, add an optional ordinary barrel at one checked floor anchor per approved layout on selected rolls only. Verify clearance and normal interaction. Never replace an objective or fill a deliberate leaveOut slot.
- Use a separate deterministic RoomPlan.Roll key from run seed, room slot and variant. Roll once per eligible room, 30% total regardless of barrel count. Cache the result across re-entry in that run. One attempt per room, one active at a time, at most two reveals per run, skip the room immediately after a reveal. Count reveals only. Do not consume the main room random sequence.
- Arm only after PumpkinBroke(true) AND confirmed active combat with a living wave enemy. Wait 1 second, then allow up to 5 seconds for a safe tell. Cancel on clear, transition, last wave enemy dying, player death or loss of room ownership. No wake-up during search, seed pickup or exit. If the chosen barrel is grabbed or broken while dormant, keep its ordinary behavior and cancel the attempt. No reroll.
- Require a settled upright barrel with foot clearance, a walkable route and a valid spider landing point. Require 3–6 m horizontal separation, clear line of sight and within 50 degrees either side of headset forward. Skip if the player is already under an immediate melee attack. If these checks fail throughout the window, leave it alone.

## 3. State machine and first tuning pass

| State | Action | Exit |
|---|---|---|
| Dormant | Ordinary prop with all existing interactions. No spider AI running inside. | Safe opportunity or cancel. |
| Tell | Recheck XR selection immediately before taking control. Two wooden knocks, eyes, feet unfold, body lifts about 8 cm and dips. Face the tracked player for 0.65 s. | Lock heading for the last 0.30 s of the 0.95 s tell. A deliberate damaging strike once revealed cracks it early and releases the stunned spider. |
| Charge | Straight horizontal dash at 4.5 m/s with a short foot patter. Keep the locked heading even if the player moves. | First blocking impact or 5.5 m travel or 1.3 s, whichever comes first. A miss trips and breaks in place with zero player damage. |
| Crash | Stop at contact. Hide legs, play the ordinary barrel break once, reveal one normal spider at the safe side of the impact. | Hand off to the room owner before the shell disables. |
| Dizzy | Spider is stationary, vulnerable, with circling stars and a short wobble for 1.8 s of gameplay time. | Death ends it immediately. Otherwise recover once. |
| Pursue | Face the live player and close distance using normal spider navigation. | Resume normal choices after the first approach or 1.25 s. Honor normal attack windup and range. |

Use scaled gameplay time and respect any separate game pause mechanism. No camera shake, forced player motion, homing after lock, repeated charges or second spider. At 3 m the dash reaches the player quickly. Increase warning time first if players cannot react.

## 4. Motion, interaction and damage

1. Let a simultaneous grab win before reveal. Never forcibly release a held object. Once committed, suspend new grabs, outgoing WeaponPower and other automatic weapon/contact damage for this instance. Preserve incoming damage and the normal break path. Cache and restore every changed property on cancellation or reuse. Verify disabling a component does not itself fire Dead or release loot.
2. Use one movement authority. Prefer a kinematic shell with a swept query in FixedUpdate and a non-pushing collision configuration. Keep the original mesh and hit reception aligned. Never launch the heavy dynamic rigidbody at the XR rig. Animate only the visual child. Check starting overlaps and sweep the actual scaled, oriented collider from its world center over each intended displacement plus skin. Use a reusable buffer and select the nearest valid hit, independent of query order. If the buffer fills, stop safely and resolve before moving.
3. Ignore the shell hierarchy, visual legs, sensors, particles and ordinary supporting ground contact. Filter floor by foot height and upward normal so a wall sharing its layer or mesh still works. Include solid doors, walls, furniture, other barrels, enemies, shields, weapons, thrown objects and valid player hurtboxes. Handle trigger-based combat hurtboxes explicitly. Ignore XR tracking probes. Test fast incoming items through the item hit callback as well as the sweep. Reject ledges and invalid floor before leaving the room.
4. A shield or weapon intercept wins a near-tie with the body. Break without player damage. A body hit requests one standard light enemy hit through the project's existing player damage and immunity rules. A blocked or invulnerable hit still breaks the shell. No direct health writes. Other contacts simply break it. Prevent fragment hits, friendly fire chains and automatic double hits from the old weapon FSM. No extra area damage.
5. Route sweep hits, valid collision callbacks, lethal shell damage and timeout through one TryCrash operation. Set the resolved flag before any callback. Capture room generation, contact point, last safe pose and cause. If Health is already dying, observe that death without sending Dead again. Otherwise use the verified ordinary lethal route once. Do not spawn from OnDisable or OnDestroy. Cleanup takes priority over any queued crash.

## 5. Reveal exactly one real spider

- Track the last valid floor sample throughout the dash. Place the spider a body radius plus clearance back from contact on the approach side. Validate inside the current room, same floor level, clear of walls, shards and the tracked player, with a path to the player. Use the actual spider navigation system. If using NavMesh, validate the sampled point and path. A nearby point through a wall is invalid.
- Try the last safe point and a small pair of lateral offsets if blocked. If all fail, cancel the spawn, log room and cause once in development builds and never stall progression. Treat any such failure in normal test layouts as a bug to fix. Do not spawn at world origin or inside the headset.
- Use the verified normal spawn path. Only use SpiderPool.GetSpider if its assigned prefab, initialization and reset are correct. Own the spider separately from the dying barrel. Configure the crash state before the first AI tick or spawn registration that can assign a role. Preserve normal Start initialization. Prevent duplicate visible spiders by hiding the leg shell on the handoff frame.
- SpiderBrain.TryStun is a permission and bookkeeping check. HoldOff can end on a hit. Neither guarantees the requested opening alone. Inspect RunPowers and HitFreeze.Freeze for reuse. If they introduce ice, cancel on hit or leave attacks active, implement an opt-in BeginBarrelCrashStun(seconds) in SpiderBrain for this spawn only. Keep death, incoming hits and housekeeping running. Stop path motion, web shots, melee contact, windups, summons, merging and gang assignments during the timer. Clear pending attacks. Do not disable the whole brain or reset HP on recovery.
- Show the existing stun stars anchored above the spider for the same timer. Start the full timer at grounded reveal. A nonlethal smack never ends it early. On expiry respect other active freezes, then call ComeAtOnce and check that the spider actually approaches before switching to web or group tactics. Reacquire the tracked player. No instant bite. Clear flags, target, stars and timers on death, disable, pool return and reactivation. Leave ordinary spawns and boss stun protections untouched.

## 6. Keep the adventure intact

Treat this spider as an optional hazard. Do not increase waveSize, advance kill objectives, release a pumpkin, award a room bonus, count a seed piece or pay extra coins. Preserve normal barrel drops once. A genuine spider kill may use normal combat feedback once. Cleanup never awards a kill or loot.

Verify all manager counters, global listeners and room waiting conditions before enabling. Use a scoped spawn marker checked at registration and death if needed. If a manager counts every tagged enemy, explicitly exclude only marked ambush spiders from that count. Preserve combat targeting. Do not adjust global totals or fake death events. Compare the same room with the switch off and on, including the case where the player kills only this spider.

On RoomSets.Cleared, Forget, disable, run reset, player death or transition, invalidate the room token first, cancel callbacks, remove the visual and retire any surviving optional spider through a silent despawn. Restore untouched furniture to its previous state. Remove director-owned temporary props. Never respawn a broken shell. Do not rely solely on Encounter.Current because the pilot variants can run without a custom encounter.

## 7. Art and Quest budget

[Barrel designs, six animation poses and seasonal notes](../art/Furniture/Barrels/README.md)

Keep the existing chunky wood, hoops, UVs and names. Fold four mirrored pairs of short tapered legs under the lower hoop. Bend knees outward so the silhouette reads from 3 m. Use two alternating groups of four feet, with a tiny body bob and a quick inward fold at impact. Match the released spider's seasonal colors. Dark joints against snow, bright eyes in shadow. Reuse the spider palette and shared materials. No extra lights, real leg physics, new particle systems or full hidden spider. Reuse wood impacts, spider footsteps and pooled stars. Only the chosen prop needs live checks. Target zero recurring managed allocations in the dash.

## 8. Build and verify in small passes

1. Add a default-off switch, editor-only force-next-eligible option, state logging and gizmos for the heading, sweep and landing point. Forcing bypasses randomness only. Demonstrate a valid room and an excluded scripted barrel.
2. Implement tell and charge with the existing shell. Verify ordinary grab before reveal, grab race, step aside after lock, shield, thrown book, melee, wall, other enemy, door, stairs, floor seams, empty lane and direct player hit. Test low frame rate and a moving player offset from the XR origin. Check one crash and zero or one player hit.
3. Wire break and spider. Race lethal damage against collision in the same frame. Assert one break, one ordinary drop sequence and one spider. Kill it during stun, hit without killing, let it recover, then recycle it as an ordinary spider. Check no attack before 1.8 s, no leftover stars and actual pursuit.
4. Compare seeded runs with the feature off and on. Verify no rerolls, unchanged room choices, unchanged wave totals and rewards, no stuck exit. Test last wave kill during tell, charge and stun. Test pause, death, save reload and room change in each state. Check both seasonal skins and all exclusions, especially SpawnFromBarrels boss timing and PopUpBarrels.
5. Profile repeated forced crashes in the Editor and PC VR, then Quest. Check physics spikes, allocations and readability from seated and standing height. Test 20 forced activations across runs with no duplicate spiders or leaked objects. Restore natural odds and disable debug forcing. Keep the feature toggle available for rollback.

Report changed paths, actual eligible layouts and prefab references, the verified break and damage events, spawn ownership, measured stun time, wave and reward comparisons, and any untested hardware. Include one short clip of a dodge into a wall and one shield block if capture is available. Do not mark headset testing complete from Editor results alone.

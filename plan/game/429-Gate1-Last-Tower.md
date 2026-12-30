# 429 | Gate 1 • The Last Tower

[Standing tower concept](../art/429-One-Storey-Tower.png) and [model and collision notes](../art/429-Last-Tower.md)
Claude Code design and implementation brief • 28 December 2026

**The promise** — Pick your favourite weapon. Defend the tower beneath your feet against endless waves. When it falls, the monsters come for you. Every enemy still alive at that instant is a problem you created upstairs.

Owner requirements are a real elevated position, deliberate attacks against the structure, severe personal danger after collapse, and crowd merging with summed remaining health. Values below are prototype settings. Keep current tests undisturbed. Save a baseline before implementation.

## 1. What a round feels like

A dune shivers. Two glowing eyes peek through a crack. A sneeze sends powder flying and Hoppers tumble down the snow. They batter the nearest support. Two waves later a muffled giggle comes from the right. A gold trail sweeps around the deck toward a different dune. Turn and catch the next pack before it breaks through.

A purple Ram flattens like a pancake and springs at the marked sector. Shoot its face to stop it or clear the Hoppers already bouncing beside it. Later five wounded Hoppers wobble together into one enormous Jelly Stack. If the tower falls, that same wounded Stack is now right in front of you.

Make the structure itself the objective. The Knight is protecting their own footing. Keep this independent of the Adventure tree, planting, gate unlocks and story.

## 2. Project integration

- Start with Assets/Scripts/Adventure/FreeGame.cs, GateGamesList.cs, GatePicker.cs, FreePlay.cs, FreeYard.cs, FreeGamesField.cs, WinterField.cs, RangeHammers.cs, FieldArsenalGame.cs, Arsenal.cs and GameHud.cs. Inspect the active prefabs and generators before modifying them. Use the existing yard for decoration and weapons, and a dedicated wave controller for the new rules.
- Register a new Gate 1 activity range.tower with a new unused enum value, a reversible feature flag and a separate settings asset. Preserve all existing enum values, activity IDs, score keys and menu choices. Do not revive retired Defend the Pot or alter the 60-second slime games. Verify the Gate 1 board with the Arsenal crest locked and unlocked. If four cards crowd the board use a wide Tower button below the existing choices, with a separate row from the crest.
- FreePlay restores campaign health and holds original gear. Track 100 Knight HP locally, following the Gate 2 Arena pattern. Route tower-mode hits through local damage handling only. Do not trigger PlayerHealth, campaign death, skulls, revives, checkpoints or saved upgrades. Restore the exact pre-game state on any exit.
- Slimes only for The Last Tower. Reuse the Gate 1 silhouettes, facial cues, hit spheres and squash timing from RangeSlime. Give the tower controller sole authority over movement, HP, status, attacks and rewards. See [Skills and hordes](429-Tower-Skills-and-Hordes.md) for the crowd budget, XP and evolutions. Leave other modes untouched.
- Card copy “THE LAST TOWER” / “Hold the tower. Survive the fall.” / “ENDLESS”. Start from Gate 1 with no new progression requirement. Let players practise freely and strike the existing bell or ring to commit their loadout. Results offer Again, Switch Weapon, Other Games and Home. Remember the last legal choice per slot.

## 3. Pick a weapon before the first wave

| Equipment | Why take it | Prototype check |
|---|---|---|
| Archery | Pick off distant targets and interrupt siege attacks with weak-point hits | Infinite supply. A clean arrow kills an ordinary Hopper. No automatic aim lock. |
| Infinity Hammer | Both hands always have a new hammer on grab. Great against clusters and charging Rams | Direct hits do full damage. Small splash with falloff, one damage application per target per throw. Pool spent hammers. |
| Knight's Arsenal | Use air slashes down a lane and convert blocked shots into a bash | Only when Arsenal.Open is true for the slot. Keep trigger timing, grip positions and charge costs. Provide occasional blockable shots so the shield works. |

No mid-wave swapping in the first pass. Existing range weapons may be built around popping marks. Add a small shared hit interface for tower targets. Test projectiles, real melee and shield responses against the same local HP. A sweep or projectile gets one hit per enemy per attack ID. Preserve the owner's close-grab sword. Do not weaken existing Gate 1 weapons outside this mode.

## 4. Tower and battlefield

- Open 360 degrees. Round watchtower with one row of windows. Prototype 2.9 m high and keep the 3.6 m open deck on a level courtyard. No rails, raised rim, posts, fixed board or decorative collision above deck level anywhere. Keep the virtual position centred with free head movement and controller turns. No forced rotation, camera shove or physical step.
- Owner revision. One medium-height round shaft, no legs, ramps, stairs or projecting feet. Support means a health sector of the wall. Preserve the three sectors at 0, 120 and 240 degrees. Test invisible wind-up points 6.8 m out at the proposed height and visible attacks that reach the wall. See the [snow dune sequence](../art/429-Snow-Dune-Sequence.png) and updated modeling notes. Dunes stay at radius 11.5 m and +/-25 degrees per sector.
- Check seated and standing sightlines at 1.0 and 1.6 m. Test weapon clearance at every sector and after recentering. See art notes for occlusion.
- Three supports each start at 100 HP. Enemies physically need to reach an attack socket. Two melee attackers maximum per support, with spare enemies queuing, changing lane or gathering. Each strike has a visible wind-up, a contact frame, and recovery. Interrupting or killing before contact cancels damage. No remote damage ticks.
- A support cracks at half health. At zero it visibly breaks and the attackers reroute. No instant damage transfer to another support. The tower survives on the last support. Small matching clover shields inlaid in the deck communicate which side is under attack. No harmful camera tilt. Use existing VFX and audio. The final support breaking triggers collapse exactly once.
- Trial one optional repair interaction. Every third cleared wave, offer one glowing bolt on a temporary between-wave stand. Throw it at a damaged clover for 20 HP, capped at its original maximum. No stacking or reviving destroyed supports. Ignore it without penalty. Leave this out of the first prototype if it complicates the loop.

### Where the next wave comes from

- Trial waves 1-5 use sectors A, A, B, B, B with the Slime King on wave 5. Mirror B to C on alternate seeds. Alternate nearby dunes or use both within the sector. Keep the roster and XP below.
- Later change sector every 2-3 waves. Give one deliberate 120-degree turn followed by time to enjoy that direction. Alternate turn direction when possible for cable users. Do not chase head movement with spawns. Keep bosses in the established sector. Avoid simultaneous attacks from opposite sides.
- After Ready, give four seconds of warning before spawning in a changed sector. Play a spatial crunch and giggle at the selected dune. A peripheral gold chevron points along the shortest turn from tracked view. Sweep matching light around the rim toward the shaking mound. Fade the arrow when in view. Never move the camera. Repeat sector gets a short 1.5 s rumble.
- At zero the cap pops and the pack spills out. Allow at least three more seconds before first possible damage after a turn, including Flyers. Warn only when the lane and spawn budget are available. No false alarms.
- If a support breaks, keep survivors, signal the new lane and route them around the drum. Pause admissions until that turn is cued. With one support left vary its two dunes. On collapse cancel tower cues, preserve wave accounting and warn again before new ground spawns.
- Test seated with snap turn, standing with physical turn, muted, recentered and facing away. Check for blind damage, repeated rewards and stalled queues. Tune on headset.

## 5. Give the enemies jobs

| Enemy | Intent and response | Starting values |
|---|---|---|
| Hopper | Rush the least crowded approach, spring toward the wall and headbutt it. Easy to kill, bad to ignore. | 20 HP, 4 tower damage every 1.6 s |
| Ram | Lower its head, show a line toward one wall sector and ram it. Hit the exposed face or stagger it with a heavy throw. | 55 HP, 18 per ram, minimum 4 s between rams |
| Flyer | Fly to a visible high anchor and drop a snow bomb onto a support. Intercept the Flyer or the bomb. Keep shots blockable. | 20 HP, 8 per bomb, minimum 3 s apart |
| Gift Hopper | A present covers its eyes. Knock the box off to leave it dizzy for one second. A precise low shot hits the body directly. | One removable shell, 20 body HP. Same attack and rewards as Hopper. |
| Slime King | One large threat with a clearly glowing strike point. Break its wind-up to interrupt the slam. | 120 HP, 30 per slam, 2 s tell and 6 s recovery |

Start with Hoppers, Rams and Flyers. Introduce Gift Hoppers in pairs after wave 5 by replacing ordinary Hoppers. Each shell shares its owner ID and never spawns an extra actor. Special attacks must point at the threatened section. Keep the Knight protected while any support stands.

## 6. Endless waves and pacing

| Wave | Composition | Lesson |
|---|---|---|
| 1 | 8 Hoppers in two groups | Learn where the first support takes damage |
| 2 | 12 Hoppers and 2 Rams | Stop a telegraphed ram |
| 3 | 14 Hoppers and 4 Flyers | Switch between air and ground |
| 4 | 20 Hoppers and 2 Rams | Teach crowded lane clearing. Force a merge only in debug tests |
| 5 | 15 Hoppers and 1 Slime King | First major milestone |
| 6 onward | Shuffle Gift Hopper pairs, split lanes and Flyer escorts | Keep making new priority decisions |

Use seeded entrances. Each new block of five adds one small group and slightly shortens spawn spacing to a readable minimum. Keep every fifth wave memorable. Limit simultaneous specials. Never silently increase all damage and health without limit. Let a player who clears quickly advance with a short 3-second gap when no upgrade is pending. No fixed survival clock, forced rest or random empty waiting. Spawn queues must drain at bounded cost. Do not overlap major attacks without fair reaction time.

## 7. Crowds and HP-preserving merges

Use the remaining HP rule from Assets/Scripts/Enemies/BugMerge.cs as a reference only. Never register slimes with campaign systems.

Use tower-only groups. Start with 24 visible slimes on Quest and 40 on PC including all specials. Profile on device. Count reserved participants within that budget. Use the same lightweight controller for all variants.

1. At cap with enemies waiting, pause admissions. Twice per second check for 4 to 6 ordinary Hoppers together in one rear lane. Exclude specials, stunned units, attached attackers and committed attacks. Keep merges away from the Knight.
2. Reserve a group once. Show them bouncing together for about 0.6 s. They remain vulnerable. Keep original targets active until the merge commits. Killing a participant still scores exactly once and reduces the sum. Cancel cleanly if fewer than two survive or the new actor cannot be placed. No shield or healing during conversion.
3. At commit sum the surviving current HP precisely. Five damaged Hoppers at 20, 14, 9, 6 and 1 HP become one 50 HP Jelly Stack. If the 9 HP Hopper dies before commit the result has 41 HP. No health multiplier, refill or minimum HP bonus. Retain constituent IDs and original score weights. Transfer target, wave and accounting atomically. Return donor actors to the pool without death, EXP or loot. Do not exceed the active cap even for one frame.
4. Use a broad, wobbling Hopper silhouette with multiple sets of eyes, enlarged weak spot and slow heavy attack. Damage should be dangerous yet interruptible. Start at twice one normal hit, capped at three times, never sum all attacks. No splitting back into many bodies. One Jelly Stack per lane initially. Prevent filler spawns from restoring the entire crowd immediately. Admit a maximum of two new actors after a merge, then wait for spacing or kills.
5. No valid group means queued enemies wait. Never delete enemies or force a bad merge. Keep a blocked-route recovery check. A wave ends only when pending spawns, live representatives, uncommitted groups and pending hit resolutions are all resolved. Five enemies merging into one is zero kills. Killing the merged survivor awards the five remaining identities exactly once. Apply a single explosion to each target identity at most once across the merge frame.
6. On collapse cancel in-progress merges before retargeting survivors. Keep completed merged health and remaining hit points. Never lose a queued monster or duplicate one. No new rush of queued enemies during the landing transition.

## 8. When the tower falls

**The fall changes the fight. It does not automatically end the run.**

- Stop admissions and pending attack contacts. A clover snaps, the deck cracks and the shell collapses outward. Use a brief comfort fade with the play origin moved to a verified clear ground pad under cover of the fade. Preserve yaw and actual headset offset. Keep a stable floor at all times. No physical drop, launch, camera roll or debris across the eyes.
- Keep all living monsters, HP and unspawned wave budget. Clear or redirect tower projectiles. Keep the chosen weapon and unlimited supplies. Give about 1.5 s to orient and ensure a clear area around the player before the first new telegraph. Do not teleport monsters into striking range.
- Now route enemy intent to the tracked Knight. Use 100 local HP. Ordinary attacks deal 50 and a telegraphed heavy ram or Slime King slam deals 100. Keep a brief shared hit guard so two ordinary contacts on one frame cannot kill a full-health player. Blocks, parries and sidesteps must work. No silent off-camera instant kills. A player who clears the wave stays on foot for later waves.
- On defeat show highest fully cleared wave, points, tower survival record and kills after collapse. No effect on Adventure progress. Clean up enemies, effects, borrowed gear and tower on retry, quit, slot change, player death and scene unload. Restore the last world, audio and player pose through FreePlay's normal path.

## 9. Score, rewards and repeat play

Use the existing Clover UI. Show wave and points on a low temporary board facing the player between waves. The three flush deck clovers show support integrity. Replace them with Knight HP on foot. Give a visible marker when approaching a personal best.

- Award 10 points per Hopper or Flyer, 25 per Ram and 100 per Slime King. A Gift Hopper pays once for its body. A Jelly Stack pays its constituent totals only. Add 100 per cleared wave and 25 per standing section on wave clear. This keeps it worthwhile to protect the tower. No per-hit farming or bonus for allowing a merge.
- Local records by loadout in FreePlayBests. Keep highest cleared wave and highest score distinct. Follow Gate 3's local TOP 3 pattern using point ranking for each loadout. Do not insert this game into the Arsenal unlock requirements.
- Prototype Clover Coins at 2 for wave 3, 5 for wave 5, 9 for wave 10 and 14 for wave 15. Pay only the highest reached tier once per eligible attempt using the existing claim system. Review earnings per minute. Provide an explicit cash-out between waves so endless play does not require intentional death. Quits before a confirmed result and test bots pay nothing.

## 10. Build order and acceptance

1. Isolated greybox. Bow, one Hopper type, three supports, collapse, genuine on-foot danger, defeat and retry. Force a collapse to test seated and standing comfort before art work.
2. Add Infinity Hammer and unlocked Arsenal. Check sightlines near the supports, hand poses, replenishment, projectile ownership and damage across all loadouts.
3. Add capped queues, merge adapter and deterministic tests. Prove 50 HP, 41 HP, cancellation, same-frame splash, no legal merge, no duplicate reward, and no stuck wave. Test a 100-monster budget without 100 active actors.
4. Add Rams, Flyers, Gift Hopper pairs and fifth-wave Slime King. Then seed variations, scoring, rewards, Knight UI and both theme passes. Start with no repairs, then test one limited repair if warranted.
5. Test standing and seated from both edges of the tracked play area. Verify Archer, Hammer and Arsenal can hit every damage socket and still defend on foot. Check pause, retry, quit, cash-out, slot isolation, locked Arsenal, previous medals, old activity cards and both themes.
6. Compare CPU/GPU frame cost, peak actors, active rigidbodies, particles and allocations at cap. Reuse materials, pool projectiles and fragments, limit ragdolls and keep collapse cosmetic. Measure PC VR at 90 Hz and the target Quest budget separately. Log actual headset checks still pending. Owner makes builds.

Deliver an Editor shortcut to start any wave, break a chosen support, force crowd pressure and inspect merge health. Provide one minute of tower defence and one complete collapse-to-defeat clip for review. Keep independent switches and document rollback.

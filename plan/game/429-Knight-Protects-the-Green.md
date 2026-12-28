# 429 | The Knight protects the Green

Claude Code implementation brief • 26 December 2026 • main Adventure • Quest and PC VR

**The moment to build around** — In the Bedroom a shadow bolt is about to strike a small green shoot. The Knight catches it on a pillow. The shoot straightens, turns toward the Knight and opens its leaves. On the roof, the giant swings. The tree makes that same movement, this time putting itself between the blow and the Knight.

The player should recognize what the tree just did because they did it first.

## 1. Direction and boundaries

Read CLAUDE.md, docs/429-Story.md and the current progress notes first. This brief supersedes the earlier brainstorm about adding 16 activities, stacking random curses and introducing another progression currency. The current story is authoritative. The shoots, gestures and replay rules below are proposed gameplay and visual treatments. They introduce no new species, collectibles or lore. Keep proposals separate from owner-confirmed canon.

- Keep the four room slots in their current order. Start on the rooftop, recover the scattered Green through Storage, Bedroom, Living Room and Playroom, plant the seed by choice, defend the tree and face the giant. Preserve Green Paths, existing hats, magic candy choices, optional bonuses, healing, shortcuts and both endings. No extra mandatory stop, victory menu, rest question, tutorial replay or compulsory gate.
- Before the first win the Knight follows signs of the missing Fairy. After a win she stays free. Show her pointing to threatened Green at the existing path choice. When the Knight acts, her light answers. Never restore the prison, jar, distress calls or 'Please find me' after victory. Never imply a second kidnapping. The repeat fight protects what the player saved.
- Keep the laughing target as holder of the real piece. Use a small leaf or shoot as a visual sign of nearby Green. It gives no seed, health pool or inventory item. The laugh, target break, fleeing mini boss, real fight and actual seed pickup retain their existing meanings. Preserve the secret early victory.
- Protecting something has an immediate benefit. A mistake leads to another playable action. Never erase a completed step or demand a perfect streak. The player may fail an optional reward and still finish a run.
- Use the existing theme system. Christmas uses snowmen, snowballs and bug minions. Everyday uses pumpkins and the same layouts. Preserve the Knight, clover and existing rewards. The gates, Back Road and Dreamland stay independent.

## 2. Baseline and first playable slice

Inspect the active branch and local edits before changing anything. Work on scoped changes. Current inspection found 15 enabled variants in Assets/Resources/Adventure Settings.asset, with Adventure enabled for Everyone. GAMESTAGES in Assets/Scenes/2 Game Scene.unity is patched at runtime by Assets/Scripts/Adventure/AdventureFlow.cs. Inspect both. Keep the FSM route intact. Never rebuild or save unrelated scenes.

1. Capture a baseline with features off. Record run seed, chosen variants, health, boss wins, effective wave sizes, time per encounter and fight, room rewards, seed count, roof behavior and ending. Check tree interception on the active Rooftop_Base_Kit before adding effects. Verify the early-win and normal victory paths both reach the current victory recorder.
2. Build **Bedroom / Take Cover** first. Force it in a disposable Editor run and prove that a single gesture protects a shoot, a miss is recoverable, and exactly one real target appears. Pair its leaf motion with the existing rooftop interception. Test that pair before producing other variants.
3. Add the other three first-pass variants, then the first-win changes, then balance. Ship each path behind its own reversible setting. Expand to the second set only if the first four play distinctly in a headset.

## 3. One new encounter in each existing room

Prototype values below are tuning defaults. Use existing room coordinates and sample valid floor positions. Never put an objective on a secret door, outside the room, under furniture, across the Green Path or against the headset. Use existing short Knight-style cards and one readable icon per objective. The motion should teach the action without narration.

| Stable ID | Player verb | Effort | Target time | Base ordinary wave setting | Candy offer |
|---|---|---:|---:|---:|---:|
| storage.uncover | Lift and free | 1 | 20–30 s | 3 | 10 |
| bedroom.cover | Catch or block | 1 | 20–35 s | 5 | 15 |
| living.return | Redirect | 2 | 25–40 s | 4 | 20 |
| playroom.bridge | Repair | 1 | 20–30 s | 4 | 15 |

### Storage • Under the Crates

- Two leaf tips bend under two loose crates. The nearest crate rocks, the leaf taps on the wood and a green pulse escapes. The remaining stack is ordinary breakable clutter.
- Lift, pull, throw aside or smash either marked crate. The leaf uncurls and points to the second location. Count each distinct release once. If a crate is lost to physics before player contact, replace it safely. A real player throw followed by a delayed break is still one valid action.
- After both recover, their leaves point at the laugh. Use the normal encounter reveal. Keep the opening physically light. No timer visible and no extra attackers.
- After victory, one crate starts sliding back toward the second shoot with a slow warning. Stop it or move it aside. An impact leaves the shoot bent and recoverable. Never crush the player or reset the first rescue.

### Bedroom • Take Cover

- A small shoot at waist height sits behind a low open area. Two pillows rise within reach. A wide shadow arc shows where a slow projectile is going. Start the first shot only when the player can see the setup. Aim at the shoot, away from the headset.
- Intercept three shots with a held or thrown pillow, shield, hand or large loose prop. The hit softens, the leaf opens toward the player and one of three leaf marks lights. Accept either hand and stationary blocks. No velocity requirement, overhead reaching or compulsory two-hand grip.
- On a miss, show a bent leaf. A gentle touch raises it and earns that step, or the next shot offers another interception. No lost progress. Respawn a reachable pillow when none is usable. Keep one projectile in flight with a 1.5–2 s readable approach.
- After victory, alternate two clearly signaled incoming angles. The Fairy highlights the next direction with a brief green sweep. A single shield remains sufficient. Do not shorten the warning.

### Living Room • Return to Sender

- A pair of shadow seals on furniture are draining colour from a planter. A snowman throws slow snowballs toward it. Each seal carries a distinct large shape. A matching mark appears on the incoming snowball. Return one to each seal. A book, cushion or any ordinary thrown object can also break a seal. Allow a direct close hit for accessibility.
- Missed throws leave grabbable ammunition on the near side. Keep two usable throws available within comfortable reach and cap loose replacements. Cracking each seal restores half the planter. Preserve progress after missed catches. Projectiles are encounter props, never counted enemies.
- After victory, a small bug briefly covers one seal and uncovers the other. Telegraph the swap. A hit knocks the cover aside and reveals the seal for a generous window. No second required kill or permanent immunity. Use visual-only bugs for this role.
- Credit the active defence in the following wave budget. Do not add a full second dodgeball round.

### Playroom • Build It Back

- Start with a toy bridge that has two short gaps. A small green glow tries to cross, stops and looks back by pulsing. Place or gently toss two large blocks into matching recessed shapes. Broad snap volumes accept either orientation. One piece is always reachable from either side.
- With every repair, light travels one span. After the second, it runs across and outlines the hiding place. The player never walks on this miniature bridge. No precision stacking, real player fall or Jenga tower reset.
- Return a lost piece to a reachable tray. After two misses widen the snap area. After victory the glow stops at a fork and flashes the next socket. Choose the matching route using silhouette and light. Keep two placements total.
- This gives Playroom a second light option alongside Paint Panic, addressing the current repetition when the earlier rooms had no light activity.

## 4. More variety after the first four work

These four are a second production pass. Give each its own stable ID and include it in the same tests. Reuse the first pass's leaf, feedback, reset and recovery behavior. Keep every encounter under 40 s in ordinary successful play.

| Variant | Unique action and result | Effort / wave / candy |
|---|---|---|
| storage.divert | A spider barrel rushes a shoot. Angle a loose crate or shield to intercept it twice. Reuse one reserved shell at a time with no live creature payout. A miss permits lifting the shell off the shoot. No stacking with SpiderBarrelDirector. | 2 / 3 / 15 |
| bedroom.lantern | Three lamps dim in a short sequence. Carry one light between two dark lamps, or point the glow at them. Each restored lamp stays on and reveals more of the laughing shadow. Replay the clue freely. | 1 / 5 / 15 |
| living.grip | A giant hand reaches through a window for a green planter. Tap the two glowing knuckles or wedge furniture under its fingers to force release. The hand never grabs the player. Retract on timeout without moving the room. | 2 / 4 / 20 |
| playroom.domino | A line of tumbling blocks threatens a sprout. Pull one marked block out, turn it into a deflector, then tap the first domino. Redirect the chain toward the shadow seal. Reset only the moving line on a miss. | 1 / 4 / 15 |

No new forced activities between rooms. The target is 19 selectable variants after pass one and 23 after pass two, still four per standard adventure.

## 5. Tell the story across rooms

- **Before a win.** Use the existing laugh and green glow. First a leaf bends away from danger. Then it opens toward the hand that helped. When the genuine seed is collected, briefly echo the same opening motion. No new dialogue, title cards, objective counters on the HUD or second Fairy model.
- **On the roof.** Keep manual planting and the existing seed-piece calculation. Use the existing leaves to echo the motion before the giant's smash. When a living tree actually intercepts, accent the impact with the same soft response as the pillow block, played once with the existing sound mix. If the tree has fallen, do not fake a save. Preserve the outcome and opportunity to fight. Keep the 120 s configured defence ceiling, gate timings and BOSSPUNCH. Verify effects are synchronized to events, never to a guessed timer or song length.
- **After winning.** The free Fairy at the existing board turns toward the threatened path. A small leaf emblem beside The Path shows the selected challenge. On the first successful rescue per room, answer with a flicker of her light in the direction of the laugh. No tracking beam, repeated rescue voices or added reward item. Preserve her ending spiral, departure before the chest, and the existing thank-you dance.
- **After falling.** Retain the current revive coin and game-over decisions. On a genuine restart, the first time the player raises a hand near the path, a flattened leaf stands upright alongside them. Let normal movement trigger it too. No button, prompt, waiting, free revive, tutorial replay or checkpoint resurrection. Only play this after an actual defeat. If the restart reason is unavailable, omit the effect rather than guessing from run count.

## 6. Repeat victories and challenge selection

Use the current slot's BossWinPower.Wins, Boss_Win_N unlocks and StoryStart.BossBeaten. Existing saves with only Story_Boss_Beaten count as one. AdventureRun.FirstRun counts starts, not victories. Never use it to decide whether the Fairy is captive. Do not create a second win counter or raise PlayerEvents.BossBeaten again. Check StoryRemember → Thank For Playing and the EarlyWin route. Keep total wins available for achievements even when the difficulty cap is reached.

| Wins | Default for next new run | What changes |
|---:|---|---|
| 0 | Rescue | Standard current encounters plus new base variants after first-run protections. Keep the first Storage and Playroom fallback preference where eligible. |
| 1 | Defence I | Guarantee one clearly changed protective encounter on the first return. Default to storage.uncover with the sliding crate unless a saved choice already exists. Add one readable boss follow-up. |
| 2 | Defence II | Two changed encounters, preferably one early and one late. Use the new Bedroom angle or Living Room seal cover if chosen. The boss alternates a normal punch and a catchable volley. |
| 3+ | Defence III | Cap at two changed encounters plus one changed boss pattern. Rotate which rooms and attacks appear. No endless stat increase. |

For the first Defence I return only, commit storage.uncover before generating its encounter. Mark an introductory encounter as seen in that slot when the player enters it, even if they later fall. A resume uses the committed pick. A fresh run after death can rotate again. Do not force the same Storage activity after every death. On later returns rotate eligible tasks, prefer unseen IDs and preserve a player's hat choice. If two enhanced choices cannot fit, apply fewer. Never take away the secret shortcut or inject a surprise activity after a hat pick. Existing saves with two or more wins skip the introductory override.

On the existing free Fairy Path card, show a compact leaf selector for unlocked challenge levels including a relaxed baseline. Default to the latest unlocked level on first unlock, then honor an explicit lower selection. No separate screen or confirmation. Choosing baseline after victory still means **defence with the Fairy free**. Keep earned unlocks, armor, health upgrades and coins. No difficulty bonus currency in this pass.

Snapshot effective challenge and enhanced room IDs at run creation or commitment. A checkpoint resume must retain them. Do not count a death, restart, gate victory or room miniboss as an unlock. Guard against slot changes, duplicate ending callbacks and stale static data. Preserve old saves with absent fields and do not silently alter in-progress runs.

## 7. Balance around decisions and recovery

Current Boss Win Power.asset adds 10% size, 15% push and 20% health per win for up to five wins. Successful punches or slams can release 1–5 bugs after the first win. PumpkinBossBrain reads this for multiple boss appearances. **Never stack the new curve on top of the old one.**

For the new system, replace that scaling for eligible real final bosses with the following absolute multipliers over base, applied once. Keep pre-existing difficulty logic separate. Verify the secret early final boss also qualifies. Do not infer eligibility merely from the mesh name. Exclude unrelated mini bosses, gate games, scripted cameos and non-final transformations from the new scaling. Audit their old scaling separately and document any changes. Switch off restores original behavior.

| Challenge | HP | Size / player push | Special move | Summons after a damaging hit |
|---|---:|---:|---|---|
| Baseline | 100% | 100% / 100% | Original moves | None from win scaling |
| I | 105% | 100% / 100% | One delayed second slam on every third eligible slam | 1 maximum |
| II | 110% | 100% / 100% | Replace a normal attack with a catchable two-ball volley | 1 maximum |
| III | 115% | 100% / 100% | Alternate volley and delayed follow-up | 1–2 maximum |

- Keep a clear 1.2 s warning for the second impact and a safe route. Track the first impact position and leave an obvious safe side. No late homing. Allow the player to stop the follow-up by hitting the glowing fist. Keep one punish window after the sequence. Respect all boss stun and recovery guards.
- Start with a 12 s summon cooldown, maximum two active win-spawned bugs, existing EnemyLimit and navigation checks. One trigger per attack sequence. No bugs from shield blocks, misses, invulnerable contacts or a follow-up slam. Never volley, summon and double slam together. If a move lacks valid cues or a safe spawn, choose an existing move.
- Keep at least two accessible throwable snowballs during recovery where the live spawner allows it. Reuse the current pool and refill a shortfall only. No escalating push, forced camera movement or additions to the physical stage length.
- For new rooms, a successful goal with a genuine target break trims **one** ordinary attacker from the table setting. Skip this reduction on timeout. Never stack a perfect bonus or reward speed over persistence. Preserve all required enemies and the actual seed drop. Validate whether each manager counts its boss in waveSize before changing it. RoomSets.Wave treats zero as restore-default. Clamp to a legal minimum and adjust before the manager snapshots its count. If unsafe, use the listed fixed reduced wave with no further adjustment.
- Existing reports show late fights can dominate a bot run. They do not establish human fatigue. Compare against current headset runs. Target a median 13–19 min full route excluding optional detours, with no increase over baseline active arm time. If baseline exceeds that target, first reduce repetitive ordinary enemies. Never add a second mandatory wave.

## 8. Unity implementation map

1. Add serialized options in AdventureSettings.cs for room additions, defence selection, boss curve and presentation, all reversible. Update Adventure/Editor/AdventureMenu.cs and the live settings asset. Append EncounterKind values without shifting serialized numbers. Reuse existing card look assets initially. Ensure repeated setup is idempotent.
2. In RoomPlan.cs keep deterministic selection with the run seed, room slot, variant ID and challenge. Preserve recent weights 0.2 and 0.6, the two distinct Bedroom and Living Room hats, no consecutive heavy rooms, no duplicate barrel encounters and at least one light activity. Check the fallback branch in Offer which can pull from the unrestricted list. Filter every fallback through the same safety rules. Prefer an eligible light choice over an unsafe fallback. Simulate the first-run Tower preference against that rule. Avoid showing a repeat as a new encounter just because the difficulty changed.
3. In AdventureRun.cs extend Saved in a backward-compatible way. Inspect its fresh-run, copy, save and reload paths. Store per-slot preferences outside temporary run fields using existing save conventions. Do not write on every hit. Persist committed routes and room choices through existing APIs. Pass challenge state through RoomPlan.Run, Live and Copy so simulations and reloaded offers use the same inputs. No cross-slot state or changing an offer on reload.
4. Add four Encounter subclasses alongside EncountersHouse.cs and EncountersPlay.cs. Register in Encounter.Begin. Keep positive Goal and Done. End Play only on success. Let the base Run make the normal target exactly once. On missing setup or prolonged inactivity stop the local routine and take the existing GiveUp path. Never fall through to Won. StageOver and RoomReward.Pay already own encounter payout on a real break. Do not call Pay again from the new classes. Protect RoomSets.RoomWon and the current reward ledger.
5. Keep global mostSeconds at its current 150 s for existing content. For new encounters cue a relevant object after 6 s without progress, offer easier recovery after 12 s and expose the normal target after 45 s without a solution. Use scaled active time, pause-aware. On timeout remove the extra task, grant no encounter bonus and still require the real break. Do not emit FINISHED, fake a kill, auto-grant a piece or bypass StagePumpkinRescue. Preserve normal early-win eligibility once the genuine laughing target exists.
6. In RoomSets.SetUp, PumpkinBroke, Cleared and Forget ensure any altered wave is reset correctly. Keep SpiderBarrelDirector limited to its own existing allowed variants. No side activity counts toward the manager's enemy tally. Clean up in StepAside, Clear, disable, reload, death and early victory. Release held objective items via existing XR lifecycle. Never yank a player's own weapon. Cancel delayed callbacks using the active room instance.
7. Share a small pooled shoot and cue across rooms. Reuse current props, materials, collision rules, sounds and pooled effects. No new per-frame world scans, real-time lights, second full room, permanent HUD or new BGM. Avoid blocking the existing laugh, combat warnings or music transitions. Confine cue sounds to their room and stop on teardown.
8. Read StoryStart, StoryFairyBoard, StoryFairyJar, StorySeedSettings, StoryEnding, StoryRemember, EarlyWin, BossWinPower, PumpkinBossBrain, SeedTreeHealth, SeedTreeLeaves and AdventureFlow.TreeTime before editing. Verify live scene bindings against source. Preserve the original victory record, GAMESTAGES and controller timing. Update docs/429-Story.md implemented-events and history only after verified implementation. Keep any unresolved visual proposal out of canon.

## 9. Acceptance and release

- **Editor simulation.** Run 1,000 deterministic seeds per challenge and both first-run flags, including all hat combinations where feasible. Assert legal IDs, distinct hats, eligibility, fatigue rules, variety, committed reload parity and no surprise rerolls. Test legacy saves, isolated slots at 0, 1, 2, 3 and 5 wins, selection downgrade, repeated deaths and both final victories. Reset BossWinPower.TestWins to −1 after tests. Do not use a real save slot.
- **Each encounter.** Force base and defence, complete normally, deliberately miss twice then recover, destroy props early, lose one outside the room, pause mid-action, timeout, die, reload and return. Verify one laughing target, normal escape, correct wave size, normal mini boss, one piece and one payout. Also test the valid early win where that route skips later stages. No stray colliders or duplicate rewards.
- **Story.** Capture the first meeting, retry before victory, first rescue, first defence, tree alive versus lost, victory after a lower challenge selection, and a return after death. Confirm the free Fairy is never captive again. Verify the intentional early win counts exactly once. Test the boss encounter through the normal ending, including the known risk of a bot stall in BOSS. Report stalls and shortcuts separately from passes.
- **Headset.** Test seated and standing, left and right hand, shoulder-height limits, room-scale headset offset, low-light readability, no audio and both themes. Check Quest and PC frame time, active bodies, allocations, wave duration, misses, assists and discomfort. No forced ducking, rapid head turns, repeated high swings or real-world dodging. Mark any hardware not available as pending.
- **The deciding playtest.** Show someone the Bedroom and rooftop without explaining them. Ask what they protected, who saved them on the roof and why they are going back after victory. If the answers are unclear, improve the visible cause and effect before adding dialogue or more activities.

Deliver the changed paths, migration and rollback notes, before/after stage timings, deterministic test report, captured proof and outstanding issues. Do not claim a passed ending from a skipped or stalled run. Leave independent switches available and preserve unrelated work.

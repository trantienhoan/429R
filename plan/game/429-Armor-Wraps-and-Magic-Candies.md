# 429 | Walk over armor, spend Wraps, grow stronger during a short run

Claude Code implementation brief • 30 December 2026

Work in K:\Repository\429R. Save this brief under plan\game. The references below come from the GitHub default branch. Check the working copy, instructions, active Unity version, uncommitted changes and current save lifecycle first. Preserve local work and use disposable save slots. Keep each phase independently reversible. Do not publish builds.

## Delivery order

1. Equip permanent armor by walking over it. Lose all unused Candy Wraps on final Adventure death. Test these two changes first.
2. Apply the six Adventure Magic Candy buffs, starting with Chain Zap. Keep each existing skill ID.
3. Add rank-aware reward logic before enabling new reward sources. Treat ranks, drop rates and special enemies as proposed tuning behind switches. No extra rooms or mandatory combat interruptions.
4. Leave the Gates, The Last Tower skills, hidden modes, current respawn destination, shop prices and unrelated permanent progression alone.

## 1. Armor should equip on approach

All four prefabs under Assets/Prefabs/Items/Knight_Armor/Knight_Armor_<ID>.prefab serialize touchTag as Mouth. KnightArmorPickup.cs defaults to Player, but the saved prefab overrides win. Combat/Editor/KnightArmorMenu.cs writes Mouth again when rebuilding pickups. The inspected Helmet collider is solid. Verify that the player and pickup actually form a trigger pair.

| ID | Armor capacity | Permanent stat points from Knight Armor Settings |
|---|---:|---|
| Helmet | 10 | +1 Toughness |
| Chest | 20 | +1 MaxHealth |
| Bracers | 10 | +1 FistSize |
| Boots | 10 | +2 MoveSpeed |

Preserve 50 total capacity, PlayerLevel stat conversion, existing damage and repair, armor hunt, pity, unlocks, achievements and save-slot rules. Never roll an owned piece again. Do not grant these stat points separately.

### Implementation

- Inspect Assets/Scripts/Combat/KnightArmorPickup.cs, KnightArmor.cs, KnightArmorSettings.cs, KnightArmorHunt.cs, hider, chest, Editor setup/tests and Assets/Resources/Knight Armor Settings.asset. Classify real equipment by settings lookup. Exclude Mend IDs, keepsakes and unknown pickups. Keep existing repair crystal behavior, including rejection at full armor. Sweets and Magic Candies are still eaten.
- Add a body pickup mode for just those pieces. Update the four serialized prefabs, nested overrides and relevant generator branch. Rename outdated Grab And Eat menu copy, update comments and tip generators. Run setup twice on a test copy to prove the rule survives regeneration. Suggested tip — “Walk over armor to equip it forever.”
- Prefer the existing tracked player capsule if it follows both joystick movement and real room-scale motion. Verify tags and layers. Hands alone, mouth, thrown weapons and remote targeting rays must not count as walking over a piece. Simply switching every tag to Player risks collecting with hands.
- If necessary use one local collector checking only registered active armor. For a starting radius use 0.45 m horizontally from tracked head XZ projected onto the walkable floor. Measure actual bob height and support both floating and fallen pieces. Reject other floors, closed walls and unreachable shelves. Check obstruction only for nearby candidates. No scene-wide per-frame searches. Ensure the solid prop cannot be pushed away before collection.
- Handle already standing on a drop, sitting, both hands full, quick crossings, off-centre tracking and temporary rejection during transitions. Keep hand grab as a fallback. Bringing the piece to the torso may equip it. If adding a trigger exclude it from XR grab colliders. End a held selection safely on successful pickup. Never require face contact.
- Route all pickup paths through existing KnightArmorPickup.Take() and KnightArmor.Equip(pieceId, place). Preserve taken guard, slot turn, source, retry logic, lost-item handling, sound, green puff and HUD. Grant and save once. Never consume a still-eligible missing piece after a rejected grant.
- Verify each ID, repeated overlap, standing at spawn, hand sweep, wall separation, fast movement, changing slots with a loose item, death, reload, new run, older save, set completion and missing pieces. Test with both themes. Confirm existing Mend and keepsake rules.

## 2. Spend Wraps before you fall

The existing integer half-loss rule keeps the odd Wrap. Replace it with 100% loss of the current unspent Adventure shop balance. Interpret “drop all” as forfeiture. No recoverable pile. Optional feedback is a brief burst of at most six pooled noncollectible wrappers.

1. In Assets/Scripts/Save/WrapLoss.cs change the shared helper to the following.

    public static int LossOf(int balance) => Mathf.Max(0, balance);

2. Preserve Checkpoints.GameOver as the existing settlement point. WrapLoss.Charge removes actual inventory and records Lost/Kept. SaveManager calls WrapLoss.TakeFrom on the copy saved while revival is pending. Review the alternate new-run-while-dying path. Do not add deductions in health, game-over UI, load or new-run setup.
3. Preserve the current anti-quit behavior during unresolved death. A successful Clover or Fairy rescue keeps the full live balance. Verify that the surviving save replaces the provisional zero-balance copy immediately after rescue. Ordinary quit while alive, victory, simultaneous KO resolved as victory, slot switching while alive, practice and gate losses cost nothing.
4. Inspect Adventure/WrapPay.cs and AdventureRun.owed. Test partial credits, pending payouts, delayed pickups and auto-retry on load. Do not let a dead run's stale payments refill the next run. Scope any settlement change to that run and its provisional save. Preserve live claims on rescue and normal paid-key protections.
5. Confirm the item ID matches the Candy Shop currency. Never wipe the entire inventory or decrement lifetime earnings. Keep Clover Coins, permanent equipment, unlocks, other items and other slots. Never zero an existing balance merely on update. If inventory or currency is unavailable, use the existing safe save/retry path and report the failure.
6. Update Menus/GameOverHold.cs, tips, Editor generators, translations, tests, stale half-loss descriptions and comments. Show “Lost 18 Wraps”, singular for one, no line for zero. Shop hint — “Spend your Wraps before you fall.” Use actual counts.
7. Test balances 0, 1, 2, 15, 100 and a large valid value. For 15 expect 15 lost and 0 kept. Spend 12 of 15, die, lose only 3. Check repeated game-over callbacks, restart, immediate reload, quit while reviving and rescue at 15. Confirm fresh rewards work afterward.

## 3. Quick Magic Candy tuning

Use Assets/Scripts/Adventure/RunPowers.cs, AdventureSettings.cs, PowerSigns.cs, Editor/AdventureMenu.cs, Assets/Resources/Adventure Settings.asset and Combat/EnemyHitDamage.cs. Keep serialized values, defaults, generator and Knight-style card text synchronized. Preserve current special-stage and practice suppression.

| Skill ID | Current | Proposed rank 1 |
|---|---|---|
| chain | 1 fixed damage, 3 m, 0.7 s | 33%, one other bug, 3.5 m, 0.5 s |
| freeze | 3 hits in 1.6 s, 1.4 s frozen | 3 hits in 1.6 s, 1.8 s frozen |
| push | 1.8×, 3 m cap | 2.2×, 4 m cap |
| bubble | 25 s recharge | 20 s recharge |
| magnet | 2.2 m, 3 m/s, max 6 | 3.5 m, 5 m/s, max 6 |
| heal | 1.5× | 1.75×, capped at max HP |

### Chain Zap

Pass resolved positive hit.Damage to Jump from both OnAnyHit branches. Use the hit after player bonuses and primary target mitigation, before clamping to remaining HP. This keeps a strong killing blow useful. Reject zero or rejected hits before rounding. For whole damage use ceiling division with a wide intermediate, e.g. (int)(((long)damage * percent + 99L) / 100L). For fractional inputs use ceiling on the actual fractional damage. Minimum 1 on a positive hit.

Test direct hits 1, 3, 6, 10, 20, 50 and 100 for zaps of 1, 1, 2, 4, 7, 17 and 33. Keep existing TakeBlast toughness compensation exactly once. Measure actual target HP deltas on high-health dummies of different toughness. Respect enemy immunity, remaining HP and boss rules. No double application of player buffs. Preserve busy guard, no knockback, restoration in finally and player-source checks. Spend cooldown only with a valid secondary target. No chaining back, recursion or duplicate collider hits. Reuse pooled effects and live bug registry.

Keep stun caps, 5 s Freeze rest and Bubble exceptions. Keep shoved enemies inside the room. Magnet must not steal skill offers or armor. Verify healing rounding on small sweets.

## 4. Upgrade existing skills before adding more drops

AdventureRun.AddPower currently rejects duplicate IDs. CandyChoice in RunPowers.cs filters owned powers and settles its key before adding. Fix both. Keep existing unique IDs for HasPower callers. Add serializable rank records. Existing owned IDs without rank load as rank 1, missing IDs as 0. Clamp to 3. Ranks stay within one run and slot, survive successful revival and reset with existing run powers on final death.

| Skill | Rank 2 | Rank 3 |
|---|---|---|
| Chain Zap | 45% each, 2 different bugs | 60% each, 3 different bugs |
| Deep Freeze | Freeze after 2 quick hits | Next direct hit breaks ice for +50% once |
| Big Shove | First secondary collision deals 33% | Small impact burst, one damage event per victim |
| Bubble | Recharge in 15 s | Pop pushes small bugs within 2.5 m |
| Candy Magnet | 5 m reach | Occasional room-wide pulse with 6-item limit |
| Sweet Heart | Double healing | Excess healing grants temporary absorption up to 10% max HP, separate from armor |

- These are proposed trials. Cap offers at the highest implemented rank. Keep all advanced effects independently reversible. Defer combinations and cursed Thieves until pacing is tested.
- Rank 3 Zap can add 180% across a group before rounding. Pick distinct bugs within the original radius, exclude the original target, use the same direct damage for each arc and one shared cooldown. Prevent secondary damage loops, repeated collision charges and extra stun chains.
- Show current and next rank and exact benefit in Knight UI. Offer a new skill and an upgrade when both exist. Never offer a maxed skill or duplicate choice. Show fewer choices when needed. When all capped, issue an ordinary consumable or skip without blocking progression.
- Use one validated grant path for boards and physical drops. Validate eligibility before settlement. Save rank, source key, pity, budget and pending removal together using existing save batching. Rejected grants remain recoverable. Preserve existing offer keys. Revalidate pending choices on load. Do not refill Bubble on unrelated upgrades.

## 5. More rewards without more rooms

AdventureFlow.cs already inserts three Magic Candy stops on the standard route. Trace branches, demo, skipped rooms and resume. Count existing offers first. Reuse the first as the first combat reward. Never add a duplicate board at that point.

Target 6–8 total acquisitions including upgrades in a full successful adventure. Hard cap 10 including scheduled stops. Example budget — 3 existing picks + 1 mini-boss + 1 caught Thief + 1 surviving Tree + 0–2 optional finds. Reserve space for guaranteed picks. A short or failed run may earn fewer.

| Source | Initial proposed rule | Delivery |
|---|---|---|
| Existing stops | Up to three on full route | Existing three-choice board |
| Regular bug | 2% per eligible kill | Random physical candy |
| Fat Snowman or seasonal equivalent | 15% | Random physical candy |
| Spider barrel | 5% once, on released spider death | Random physical candy |
| Candy Thief | 100% if defeated | Choice after combat |
| Mini-boss | First qualifying win per run | Choice after combat |
| Secret room | 50% on first successful clear, once per run | Random physical candy |
| Tree defense | Tree survives to final protection | One safe reward before boss |

### Candy Thief

Use an existing spider, cockroach or bee with an oversized wrapped candy, gold eyes, short laugh and sparse sparkles. Replace one eligible ordinary spawn in a random middle combat room. Start with 1.5× normal HP and 10 active seconds before trying to escape. Pause timer during menus. On escape release wave counts correctly, pay nothing and leave no blocked objective. Never attach seed pieces, keys or progression. Allow a rare second on a longer route with room in the budget. No normal roll on the same kill.

### Reward rules

- One source per enemy. Exclude tutorial farming, endless summons, duplicate deaths, pool returns, cleanup, practice and post-boss spawns. Require player-earned kills. Use stable run, encounter and spawn keys. Save random outcomes so reloading cannot reroll or duplicate loot. Keep armor and ordinary candy rolls independent.
- Start with one random kill drop per room and two per run. Count a pending reward once. Never exceed the budget. One board per transition. If rewards collide, deliver the second physically or defer to the next safe moment.
- After two eligible combat rooms with no claimed power, guarantee one drop on the next eligible encounter without an existing scheduled or pending reward. Reset on acquisition. Never stack pity with another roll. Preserve the same unclaimed drop at a safe exit instead of generating more.
- Physical Magic Candies retain grab-and-eat. Show the familiar wrapper, skill icon and brief next-rank preview. Land on reachable ground outside walls and hazards. No mid-fight board, automatic consumption or mandatory detour.
- Preserve the Tree's music, barrier, fruit payout and grounded transition. If there is no safe board window, award an eligible random upgrade with the existing hand effect before the boss. Never interrupt the giant attack.

## 6. Evidence and release checks

1. Capture armor walk-over with hands full, confirmed death with zero Wraps, successful rescue and immediate reload. Report before/after inventory, stat points, slot isolation and generator rerun.
2. Measure actual skill HP deltas, simultaneous attacks, low and zero damage, killing blows, multiple targets, toughness and cooldown. Confirm Tower and Gate rules unchanged.
3. Simulate at least 100 seeded full routes per Defence tier with actual enemy counts, some missed Thieves and optional rooms. Report acquisitions by room, median, range, share reaching 6–8, cap hits, pity and added menu time. Tune optional frequency first. Test resumed offers, pending drops, death during delayed payment, both themes, older saves and new slots.
4. Check dense combat for pooled VFX, CPU time and allocations. Label Editor, PC build, headset and standalone Quest tests separately. Mark untested items honestly.
5. Return plan/game/429-Armor-Wraps-and-Magic-Candies-for-GPT.md plus evidence ZIP. Include revision, exact changed files, enabled defaults versus trials, failures, rollback steps and short headset checklist. Keep phases 1 and 2 independently usable while later rewards are tuned.


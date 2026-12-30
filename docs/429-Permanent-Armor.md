# 429 | Permanent Knight armor

Claude Code, implement and test this change in the current Unity project. Follow the project instructions, review the working tree for concurrent edits and preserve unrelated work. Start with slot isolation and save migration. Then implement balance, drops, repairs, feedback and tests. Keep the existing armor art and the Clover Knight menu. No publishing or testing on real player saves.

## Player promise

Once a player equips a piece in Adventure, that save slot owns it permanently. It appears on the Knight and grants its stat even at zero durability. It can never drop for that slot again. Damage spends a shared armor pool before health. A genuine new Adventure refills the pool. A revive, room transition, ordinary reload or slot switch preserves the remaining amount. Reset Progress or deletion clears ownership for that slot. Keep the existing death destination at the first tutorial rooftop and respect completed tutorial flags.

**Since 30 December 2026 the four pieces go on by walking over them** (or by bringing them to the chest), not by eating them: the owner's brief `plan/game/429-Armor-Wraps-and-Magic-Candies.md`, part 1. Repair crystals are still eaten. Before that: keep the current grab-and-bring-to-mouth interaction. A grab by itself is reversible. Use the successful equip as the single point of ownership. A missed piece can reappear. Practice, Free Play, demo previews, UI models and test spawns outside an authorized Adventure must never grant persistent gear, consume its durability or advance protection against bad luck. Preserve existing equalized special-stage rules.

## 1. Balance and stat calculation

Update Assets/Resources/Knight Armor Settings.asset and check Assets/Scripts/Combat/Editor/KnightArmorMenu.cs and KnightArmorSettings.cs for settings regeneration. Use the existing IDs and stat enum.

| ID | Slot unlock | Armor before → after | Stat before → after |
| --- | --- | --- | --- |
| Helmet | Armor_Helmet | 15 → 10 | Toughness 2 → 1 |
| Chest | Armor_Chest | 25 → 20 | MaxHealth 2 → 1 |
| Bracers | Armor_Bracers | 15 → 10 | FistSize 2 → 1 |
| Boots | Armor_Boots | 15 → 10 | MoveSpeed 2 → 2 |

Full set gives 50 armor and five points. Keep values editable. Do not award spendable level points. In Assets/Scripts/Level/PlayerLevel.cs remove armor from RunPoints and include it once in effective Worth outside the candy/glove cap, behind the existing StatsDown guard. Keep OwnWorth, last-point multipliers, skill unlock thresholds, glove unlocks and permanent XP unchanged. Preserve current damage order in Assets/PlayMaker Custom Actions/Math/FloatSubtractRandom.cs.

Baseline check in the current game scene with no other bonuses or caps reached: +15 maximum health, +5 percentage points of candy healing, −4 percentage points each of incoming damage and push, +12% flying fist size, +1 flying jab damage and +4% speed. Verify at zero durability, with a full candy stack and after removing gloves. Regular punch damage may cross its existing threshold. Do not grant extra damage separately.

## 2. Ownership and durability

Work in Assets/Scripts/Combat/KnightArmor.cs, KnightArmorPickup.cs, KnightArmorHider.cs and Assets/Scripts/Save/{Unlocks,SaveManager,Checkpoints}.cs. Keep the existing save format readable.

1. Use the existing per-slot Unlocks collection as the authority for the four Armor_* keys. Derive worn IDs, armor maximum and stat contributions from known settings. Preserve KnightArmor.Has, Found, PointsFor, Changed, Equipped and RunSet for existing consumers. Keep Keepsake:* entries on their original run lifecycle. Count only the four valid armor IDs. Do not persist a second independent permanent equipment list.
2. Validate the current slot, load readiness, mode, piece ID and ownership before mutating anything. Unlocks.Add can silently refuse a practice grant. Confirm the key was added before applying benefits. Reject duplicate callbacks, stale pooled pickups and delayed events from a previous slot. Disable the pickup once accepted. Serialize the grant, newly remaining durability, counter reset and any completion flag in one coherent save. Use the existing safe save path and handle failed writes. Never let double contact add armor or fire achievements twice.
3. First equip adds the new piece's capacity to both maximum and remaining durability, preserving prior damage. Example: 3/10 plus Chest becomes 23/30. First completion alone refills the entire set to 50/50. Loading a saved set must not heal. Recalculate health, speed and fists through the current refresh path. Allow the existing health-cap gain once on real pickup. No healing during load.
4. Split transient clearing, slot teardown, restoration and true new-run initialization. Checkpoints.StartOver, GameOver, StartNewRun, LoadSaveData, ForgetLoaded and Reset currently share some clearing behavior. A slot teardown must clear all runtime caches before reading the next slot. Reinitialize from that slot's keys only. Keep max and stats when Armor reaches zero. Never clear ownership in Broke or NewRun.
5. Save remaining armor in the checkpoint. Zero is valid. KnightArmor.Absorb currently raises Changed without explicitly calling Checkpoints.RunChanged. Mark durability changes dirty through the existing debounced save system and flush on normal safe exits and slot switches. Never force synchronous disk writes on every hit. Apply the same dirty handling to repairs. Preserve the death snapshot rule in Checkpoints.ToSaveData while IsDying. A confirmed game over starts fresh with owned pieces. A successful revive keeps the damaged pool. Verify closing during the revive decision cannot erase permanent gear.

### Load order and migration

SaveManager currently loads PlayerLevel, Checkpoints and AdventureRun before Unlocks. Checkpoints.LoadSaveData also handles leaving a boss fight as a fresh Re-Dream run. Stage armor restoration until the current slot's unlocks and checkpoint are both available. Avoid a global load reorder that changes other systems. Do not spawn loot, calculate benefits from the previous slot or trigger milestone rewards during hydration.

- Migrate valid IDs from legacy checkpoint.armor before a boss reset or checkpoint rewrite discards them. Union with existing permanent keys. Use the existing ID parser. Ignore duplicates, unknown IDs, keepsakes and weapon IDs for ownership. Preserve unrelated unlocks. Add a per-slot schema version so stale checkpoint strings cannot resurrect deleted gear. Save once after complete hydration and repeat safely on interrupted migration.
- For an ordinary old save preserve the fraction of durability using the old per-piece maxima above. Example: Helmet + Chest at 20/40 becomes 15/30. Keep zero broken. Clamp invalid values. A missing or negative legacy sentinel means fresh durability. On subsequent loads restore absolute remaining durability, clamped to the current maximum. Re-Dream is an intentional new run and gets a full pool. Never infer a new run solely from an empty checkpoint name.
- Previously lost armor absent from old save data cannot be recovered reliably. Do not infer per-slot ownership from account-wide achievements. Existing full sets should display correctly without replaying the completion celebration.

## 3. Missing-piece drops

In KnightArmorHider, coordinate furniture, seed chests, secret pumpkins and enemy rewards through one missing-piece selection path. Keep KnightArmorChest, Rooms/SecretRoom.cs and the existing glint, green aura, sounds and delivery behavior. Preserve legendary weapon rolls, story keepsakes, seed pieces and ordinary enemy loot.

| Source | Base chance | Trigger |
| --- | ---: | --- |
| Eligible furniture | 8% | Existing eligible room batch, minimum four surviving objects |
| Seed treasure chest | 10% | Reserve on appearance, release on Open_Chest |
| Secret room | 50% | Its giant pumpkin, separate room allowance |
| Mini-boss | 10% | Once per real Adventure mini-boss defeat |
| Fat Snowman | 3% | Once per eligible death, including seasonal FatPumpkin implementation |
| Final boss | 25% | Once per completed Adventure victory before scene cleanup |

**Since 29 December 2026, on trial:** seed chest 5%, mini-boss 5%, final boss 10%, secret room 25%. Everything else in this plan stays. Results: [progress](429-permanent-armor-progress.md).

- Trace actual death and victory callbacks for both themes. Classify by components or configured references. Use the highest applicable category once if roles overlap. Ignore despawn, transformations, respawned copies and duplicate hit events. Protect victory rewards from cleanup. If pickup time is too short, persist a pending offer and present it on the next safe rooftop.
- Keep one ordinary armor opportunity per logical room across furniture, chests, carry-over and enemy rolls. Treat the secret room as separate and final victory as a distinct reward. Use stable room identity. Check WatchRoom resets against GAMESTAGES cleanup, checkpoint and set swaps. Do not reroll on menu opening, reload or returning from practice.
- Exclude owned and already reserved IDs from selection. Recheck ownership before hiding, delayed reveal and equip. Remove stale reservations, hidden loot and carry-over on equip or slot change. Requeue a missed item once while still missing. A missed piece must remain obtainable. When all four are owned, stop selecting armor IDs entirely.
- Existing scans run about once a second and wait 2.5 seconds after the last new object. Verify fast smashers still get a fair opportunity. Prefer existing room-ready hooks for initial registration where available. Avoid per-frame world scans. Preserve the eligible furniture filters.

## 4. Protection against bad luck

Persist a slot-level count of completed main rooms without a new equip, an idempotent completion marker and any pending guarantee. Preserve across death and runs. Cap at 10. Reset on successful acquisition, full collection or explicit progression reset. Skip the acquisition room when its completion follows the pickup.

| Completed dry rooms | Next eligible opportunity |
| --- | --- |
| 0–5 | Base chances |
| 6–9 | Furniture 16%, seed chest 20%, all other rates unchanged |
| 10 | Guarantee one missing piece at the next eligible reward |

Count each genuine main Adventure room completion once. Inspect both Adventure/Encounter.cs and Adventure/RoomSets.cs plus the shipping GAMESTAGES path. RoomReward.Pay skips zero-candy rooms and AdventureRun.Settle can outlive a death. Use a dedicated per-attempt completion marker. No counter ticks for reloads, trial rooms, gate games, secret rooms or duplicate callbacks.

For a guarantee, prioritize a visible, reachable pickup at the clear reward or exit. If a piece is already reserved, reveal that one rather than creating a second one. Hold the guarantee until actual acquisition, even after a missed pickup, reload or game over. Persist its ID if already chosen. Keep a single outstanding guaranteed offer.

## 5. Repairs after full collection

Continue rolling the corresponding reward opportunities after completion, with the same source limits. Replace successful armor rolls with repair rewards. Never spawn another owned piece. Proposed source mapping for the first playtest:

| Reward source | Repair |
| --- | ---: |
| Furniture, Fat Snowman | +5 |
| Seed chest, mini-boss, final boss | +15 |
| Secret room | +25 |

Use small and large green crystal pickups and a distinctive secret-room crystal. Reuse existing grab, mouth and feedback logic. Clamp to MaxArmor. At full durability substitute a normal candy through the existing reward path. Recheck on consumption to handle simultaneous pickups. Repairs never increase stats, rediscover equipment or grant a second completion bonus. Keep repairs separate from permanent armor IDs.

## 6. Knight UI and completion

Update Assets/Clover429/CloverKnight.cs, CloverPause.cs and Combat/KnightArmorHUD.cs. Reuse existing equipment meshes, plate styling, fonts and cues. Show 0/4 through 4/4 and current/max durability. Missing pieces have muted silhouettes in the equipment view. Owned parts remain on the Knight. Inspect a piece to see its permanent bonus without disrupting model rotation or helmet and sword gestures.

There is one shared durability pool. Show damage across the suit, with a subtle crack treatment below half and dimmed cracks at zero. Restore the clean look on full repair. Use shared materials or existing renderer properties. Avoid additional cameras or per-frame allocations. Keep the HUD readable at zero.

On the first 3→4 transition, show a short Guardian of the Green celebration, Fairy reaction and gold trim in the equipment view. Use existing effects and respect reduced motion. Keep Steam/Achievements.cs CheckArmor and FullArmor working. No new revive, extra combat passive, forced rest or blocking modal.

## 7. Verification and delivery

Use disposable test slots and deterministic rolls. Check compile, save round trips, Play Mode and a PC VR build where available. Record expected versus observed results.

- Fresh A gets Helmet, takes damage, revives, reloads at zero, dies and starts again with 10/10. Fresh B stays bare. Switch A→B→A, delete B, reset A and confirm no cross-slot or stale pending loot.
- Migrate partial, broken, full and boss-exit legacy saves. Repeat load twice. No free healing, point duplication, lost keys or repeated celebration. Confirm saves during death, immediate exit after equip, and a slot change during delayed reveal.
- Force each reward source with 0, 1, 3 and 4 owned pieces. Test multiple eligible enemies, unopened chests, simultaneous pickups, abandoned rewards, secret room plus host, both seasonal skins and the final victory transition. Verify legendary drops remain unchanged.
- Test counters at 5→6, 9→10, zero-candy rooms, missed guarantee, reload and actual pickup. Verify short and legacy Adventure flows, practice, gates, runner and special-stage restrictions. Check repairs at 0, 49 and 50 durability.
- Simulate at least 1,000 seeded campaigns using actual room and encounter counts. Report median and 90th-percentile adventures to full set with and without secret rooms, plus assumptions about finding hidden pieces. The tuning target is roughly 5–10 typical adventures, not a promised outcome. Flag outliers before increasing any bonuses.
- Deliver changed files, migration notes, before/after UI captures, simulation results, remaining risks and a rollback procedure using untouched test backups. Mark unperformed tests explicitly.

# 429 | Visible room rewards and fair Wrap losses

Claude Code, implement this in the current Unity project. Read the project instructions, inspect the working tree and preserve concurrent UI, candy, armor and Adventure edits. Start with accurate payouts and save behavior, then add VR feedback and physical bonuses. Use disposable saves. Do not publish.

## What the player should experience

Choose Pillow Fight under a hat marked **+15 WRAPS** and **2 edible candies**. Clear the objective. A small chest pops open at a safe spot, green Wraps fly toward the wrist and two real candies land within easy reach. A Clover Knight banner briefly reads **ROOM CLEARED** with **+15 WRAPS** and **Balance 42** if the previous balance was 27. The Candy Shop and wrist inventory already show 42. Picking a magic power remains a separate decision. No confirmation, rest prompt or delay before moving on.

Three different rewards need distinct language and behavior.

| Display | Meaning | Interaction |
| --- | --- | --- |
| Wraps | Wallet currency, internal item ID Candy | Credited immediately and spent in Candy Shop |
| Edible candies | Existing six physical stat candies | Grab and eat for normal effects, including any normal Wrap gained from eating |
| Magic candy | One run power for both hands | Pick on the existing choice board. No wallet charge or room payout |

## 1. Make payment reliable

The last PC log recorded bedroom.pillows won 15 of 15 candies. Assets/Resources/Adventure Settings.asset offers.candy and Assets/Data/Shop/Candy Shop.asset currency point to the same Assets/Data/Inventory/Items/Candy.asset, displayed as Wrap. Keep its GUID, ID, unlimited stack, prices and save data. Never create a second currency.

- Audit Assets/Scripts/Adventure/Encounter.cs (StageOver, RoomReward.Pay), RoomSets.cs (RoomWon, HatOffer), AdventureFlow.cs (Won), AdventureRun.cs (Settle, IsSettled, SaveNow) and BonusOffer.cs. There are two room payout routes. Preserve encounter success plus the broken goal and the existing non-encounter seed completion path. Check every paid variant against the kills > 0 guard. If a valid objective can finish without a player kill, use its authoritative success event. Never reward a timeout fallback, cleanup, quit or death as a win.
- Today RoomReward.Pay settles before validating inventory and shows the advertised amount even if Add returns zero. BonusOffer also settles its take-reward branch before paying. Introduce one idempotent Wrap payout helper for those two routes. Preserve bonus play, skip, heal and choice logic. Only main room wins get the physical candy bonus and chest.
- Keep existing room.<room> and bonus keys, their current save lifetime and already-claimed records. Keep candy.<after> independent. Reject Practice, Free Play and invalid slot/run contexts before any mutation. Validate loaded inventory, matching currency, amount, capacity and settlement eligibility. Guard reentry per slot, Adventure identity and key before calling Add because inventory events are synchronous.
- Commit the actual credited amount and claim together in one coherent save. Avoid a save between inventory mutation and claim. If the inventory is unavailable, retain a pending earned reward for that slot and Adventure and retry on readiness, including after reload. Do not reuse the existing pending bonus-choice field. A zero credit must never consume the claim or show success. For partial credit persist the remainder and retry only that amount. Handle a refused settlement without leaving a repeatable credit. Never refund by buying or spending. Retry failed saves without calling Add again. Clear in-flight state on slot teardown and reject old callbacks.
- Log room ID, key, source, requested, credited, balance before and after, and status. Announce the actual credit and read the balance from PlayerInventory.GetCount. Make failed or deferred delivery diagnosable. No duplicate notifications on guarded calls.

## 2. Preserve the existing currency economy

Keep variant.candies as the serialized Wrap amount. Use one editable tier table for the bonus counts. Both the preview and the payout must resolve from the same data. Avoid guessing difficulty from a room name.

| Wraps | Edible bonus | Current variants |
| ---: | ---: | --- |
| 0 | 0 | storage.classic, playroom.jenga |
| 10 | 1 | storage.boxes, storage.barrels, bedroom.stuffs, living.stuffs |
| 15 | 2 | bedroom.pumpkins, bedroom.pillows, playroom.fortress, playroom.paint |
| 20 | 3 | bedroom.imposter, living.barrels |
| 25 | 4 | bedroom.chaos, living.chaos, living.giant |

- Verify live values and any editor setup defaults. Zero or already-paid rooms must hide both rewards. Keep all six candy types available through Inventory/CandyKinds.cs and retain the project's existing spawn weights if available. Exclude retired IDs 3 and 6. Preserve current wrapped visuals, colors, colliders, mouth behavior and stat caps.
- Treat edible bonuses as optional physical pickups, not another automatic payout. If both Pillow Fight candies each give a Wrap when eaten, the example 42 balance becomes 44 only after eating both. Never simulate eating to award the advertised Wraps. Leave uncollected sweets behind on departure. Never respawn a claimed batch on reload or repeated completion.

## 3. Update the Clover Knight UI

- Update both legacy and Clover hat-card builders in RoomSets.cs. Replace +15 CANDIES with +15 WRAPS and show a separate line or compact icon label for 2 edible candies. Keep objective and risk readable. Test narrow and wide layouts, single saved options and long titles. Keep lifting the hat as the only selection action.
- In BonusOffer.cs, use TAKE 10 WRAPS with the configured amount and an accurate wallet message. Replace misleading edible-candy imagery for currency choices with the shop's green wrapped currency symbol. Search other player-facing reward strings. Change only those that actually grant currency. Keep the underlying inventory item and singular display name Wrap compatible.
- Use the current CloverLook, CloverFrame and CloverIcon.Kind.Candy. Gold title, deep green face, ivory balance and leaf-green credit. Keep visible for about 2–3 seconds on unscaled time. Prefer a small, non-blocking receipt near the wrist or HUD. No raycast targets, added camera, screen shake or forced head movement. Respect reduced motion. Never cover the hands or the next choice.
- RoomReward currently calls Encounter.Say through LevelUpNotice.ShowTitleCard. Avoid losing the receipt when the magic candy board, a level-up or another notice appears. Queue or reposition the short receipt and avoid duplicate title cards. Confirm RunPowers.CandyChoice still grants exactly one power and never spends Wraps. Keep all original select, save and duration rules.

## 4. Make the reward visible in VR

1. On successful commit, trigger one short celebration. Spawn a compact visual chest in front of the player on a clear surface within seated reach. Prefer a reachable tray near the exit when floor space is poor. Reuse existing art without the seed chest FSM, armor rolls, loot scripts, colliders or navigation blockers. No extra chest purchase or manual opening.
2. Open the lid, play the existing paidSound once and send a small capped burst of green Wrap visuals toward the inventory wrist. Use an unobtrusive fallback near the HUD if tracking is missing. These are pooled decoration only, with no physics, pickups, inventory events or XP. The displayed number is authoritative. Skipping the visual must never change payment.
3. Spawn the real 1–4 sweets separately. Inspect Assets/Scripts/Bonus/CandyFountain.cs before reusing it. It parents sweets to CurrentlySpawnedStuffs, which can disappear during room cleanup. If the transition is immediate, deliver the physical bonus at the next safe playable point before the next fight. Spawn once, keep it reachable through the choice board, avoid auto-eating near the face and never send it through the floor or into a purple hole. Bind any deferred spawn to the correct slot/run and discard stale callbacks.
4. Allow the player to leave immediately. Cancel visual effects safely on death, scene unload and slot changes. Reduced motion uses a stationary open chest, short fade and the same payout. No runtime model rendering for the UI and no extra real-time lights.

## 5. Keep Wraps through revives

**Changed on 30 December 2026 (the owner's brief `plan/game/429-Armor-Wraps-and-Magic-Candies.md`, part 2): a game over takes every Wrap that wasn't spent, not half.** Everything else here stays: a revive, a victory, quitting while alive, practice and the gates cost nothing, and the loss is settled once.

| Outcome | Balance retained |
| --- | ---: |
| Successful coin or direct revive | 100% |
| Confirmed ordinary game over | 0% (until 30 December 2026: 50%, rounded up for the player) |
| Adventure victory, normal quit, resume or new run without defeat | 100% |
| Back Road no-loss catch, Practice and Free Play | 100% |

Since 30 December 2026: loss = balance, and the game over says **Lost 15 Wraps** (nothing at 0). Before: integer loss = balance / 2, so 15 retained 8, and the summary said **7 Wraps lost · 8 kept**. Do not add an extra stop.

- Inspect the PlayerDeath FSM in Assets/Scenes/2 Game Scene.unity, Assets/PlayMaker Custom Actions/Inventory/InventoryRemoveAll.cs, Player/ReviveActions.cs, Assets/Scripts/Save/Checkpoints.cs, SaveManager.cs and Combat/DeathWithoutLoss.cs. Remove or bypass only the early Wrap wipe on this death path. Preserve other RemoveAll uses, inventory entries, revives, checkpoints, stats and current death destination. Check whether the FSM consumes storeRemoved and whether editor setup regenerates the action.
- Resolve the loss exactly once on confirmed ordinary defeat, before the final game-over save. Use PlayerInventory.TakeAway for the lost amount. Never count it as a shop purchase or inflate lifetime collections. Do not charge from a generic death event, StartOver, StopDying, slot change, victory or checkpoint reload. DeathWithoutLoss.End runs before dispatching its game-over event, so preserve the outcome explicitly through that route.
- Checkpoints.StartDying immediately saves a provisional game-over checkpoint while coins are airborne. Maintain that anti-quit policy. During unresolved normal coin flips, serialize the half-retained balance in a detached inventory snapshot alongside that provisional checkpoint. Never mutate the live wallet for this provisional save. Successful StopDying saves the full live balance. Failure deducts once from the original live balance, clears pending state and writes the final result without halving again. Closing mid-flip and reopening must restore exactly the provisional half once. Verify cancellation, no-coins and direct-revive paths separately.

## 6. Verification and handoff

Use temporary slots. Compile runtime and Editor assemblies. Test the enabled PC flow and inspect the actual build flags. Avoid changing unrelated settings to make tests pass.

- Reproduce Pillow Fight with 27 Wraps. Verify 42 before eating, two reachable sweets, agreement between wrist, shop and receipt, and no change when selecting magic. Test eating both and spending at the shop. Reload after payout and confirm no duplicate reward.
- Cover all 15 variants, both payment paths, zero rewards, genuine wins, timeout fallback, room cleanup, rapid callbacks and a retry after missing inventory. Trigger a bonus take and a bonus play. Check failed and partial grants, duplicate settlement, saved selection, early exit and cross-slot isolation.
- Verify balances 0, 1, 15 and 42 after a successful flip, direct revive, failed flip, no revives, quit during flip, repeated reload, victory, runner catch and practice. Confirm no double loss and unchanged shop spending statistics.
- Verify seated and standing reach, both hands, immediate transitions, pause, reduced motion, no HUD overlap, no hidden input blockers, no extra armor or seed drops, and stable frame time during bursts.
- Deliver changed files, before/after screenshots, observed wallet logs and any remaining risks. Distinguish Editor, PC build and headset results. Mark untested cases explicitly. Keep changes local.

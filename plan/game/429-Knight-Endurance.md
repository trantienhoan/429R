# 429 | Knight’s Endurance

**Claude Code implementation brief · 27 December 2026 · Internal only**

Implement this in the live game, wire the results UI and verify the save and movement behavior. Preserve concurrent changes. Read CLAUDE.md and docs/429-Story.md first. Keep Back Road secret. No hints in public tips, store copy, achievement descriptions, trailers, screenshots, loading screens or undiscovered menus. No new main-story requirement.

## 1. Player contract

Every 1,000 accumulated **active metres** in the hidden solo runner permanently adds **one percentage point of base maximum movement speed** to that Knight. Cap at **+25% after 25,000 m**. Award whole kilometres, keep all leftover metres. Use the same participation rule as runner coins. Never make the player cover a kilometre in one attempt.

- Count caught and manual Finish the Run. Include normal runs and runs with pick-ups. Respect their separate scoreboards.
- Leave the Run, returning before committing to the chase, practice, idle sections, debug simulations against real saves and interrupted attempts without a valid finish give nothing. Preserve existing EXP, scores, normal coins and run rules.
- Scope to the current profile and save-slot identity. Keep across death, checkpoints, Re-Dream, adventure resets, defeating the boss, closing the game and updates. Switching slots switches bonuses. Deleting and recreating a slot starts fresh.
- Apply in normal Adventure only. Exclude the runner itself, other scored games, practice, stat-suppressed stages and scripted movement. A zero-bonus player must still be able to finish the game.
- Keep accumulating distance after the cap. Put the proposed extra Clover Coin per further full kilometre behind a separate setting, **off for the first balance test**. No extra currency is required for the speed feature.

## 2. Existing implementation to extend

| Path under Assets/Scripts | What matters |
|---|---|
| Runner/BackRoadRunner.cs | Metres uses furthest progress. Score includes candy points. The solo route calls SoloCaught after the practice check. Inspect TakeLocomotion and all exits. |
| Runner/BackRoadRunner.Solo.cs | Earned sums played road sections, bounded by Metres. The run opens a CoinDesk ticket. SoloCaught settles CoinClaim.Road(Metres, Earned, true) before SoloResults. |
| Runner/RunnerScores.cs | Top ten, shared across slots, separate helped list. Keep untouched. It cannot reconstruct lifetime activity. |
| Coins/CoinClaim.cs, CoinDesk.cs, CloverWallet.cs, CoinBook.cs | Reuse the existing per-attempt transaction, slot validation, receipts, retry handling and verified save writes. |
| Level/PlayerLevel.cs | SpeedScale and ApplySpeed calculate continuous movement from cached base values. Preserve PlayerSlow, PlayerBuffs and StatsDown behavior. |
| Coins/Editor/CoinTests.cs | Extend these tests or add adjacent tests with isolated profiles. Never edit a real player's saves. |

These findings are from source inspection. Recheck current scene overrides and any parallel edits. The inspected 2 Game Scene has speedPerPoint = 0.02, maxPointsPerStat = 10, lastPointWorth = 1 and candyMaxPoints = 10. Do not substitute the 0.04 script initializer or alter those values.

## 3. First implement distance and payout as one transaction

**Single source of truth.** Add a nonnegative 64-bit lifetime active metre counter to the slot's CoinBook data. Derive levels and remainder on demand. Never use a global preference, the adventure run seed or the latest high score. Avoid per-frame save writes.

Use a pure calculation that accepts the committed total and the validated Road claim. Example logic for eligible claims only:

```csharp
long delta = Math.Min(Math.Max(0, claim.count), Math.Max(0, claim.earned));
long after = before + Math.Min(delta, long.MaxValue - before);
int oldLevel = (int)Math.Min(25L, before / 1000L);
int level = (int)Math.Min(25L, after / 1000L);
int gained = level - oldLevel;
int progress = (int)(after % 1000L);
float speedBonus = level * 0.01f;
```

Validate before >= 0, game == Road, finished, eligible solo attempt, valid end mode and the existing ticket. Keep game-specific eligibility separate from coin thresholds. Use the values captured at settlement, before retry resets runner state.

1. Extend the existing receipt or add a small Endurance payload for credited metres, old and new total, levels gained and attempt identity. Persist the lifetime counter independently of the 64-receipt history. Older slots start at zero with no retroactive estimates. Preserve balances, first-win history, existing receipts, revision, slot ID, backup recovery and old-ticket protection. Check the current file version and integrity checks. Test loading an actual isolated v1 fixture before writing the new schema.
2. In CloverWallet.SettleIn the current early return for pay.Total <= 0 would discard legitimate short runs. Permit a **distance-only settlement** when eligible metres are positive. Store the same attempt receipt but award zero coins, skip first-win payment and leave the first-win flag available. CoinBook currently adds the game to firsts on payment, so guard that mutation too. CoinBook.earned is currency, never distance. A zero-metre zero-pay attempt should still do nothing.
3. Keep the Endurance toggle independent of payRoad. Check the earlier coin settings gate in Settle as well. With coin payouts explicitly disabled, a valid distance-only claim can still commit without issuing coins or first wins. Never bypass invalid ticket, slot, duplicate, practice or locked-file protections. Do not change other games' payouts.
4. Update the counter, receipt and any coins in **one verified write**. On failure leave live totals and speed unchanged. Recompute against the latest committed total when retrying the same ticket. Queue once, follow existing pending behavior, then refresh the correct slot after PaidLate. Never re-add metres in event listeners, results UI, Retry or Home. Duplicate and expired tickets cannot pay a second time. Do not advertise pending progress as permanent.
5. CoinDesk.Settled can fire on Pending and Nothing. Derive the active bonus only from the committed slot book. Handle Already as an existing receipt, with no repeated celebration. Keep coin-only UI quiet on distance-only writes. Test that any listener using Total or Status still behaves correctly.
6. If testing post-cap coins later, use the difference between floor(max(0, total − 25000) / 1000) after and before the attempt. First bonus at 26,000 m. Include it in the same transaction, preserve wallet limits, never pay for historic distance when toggled on and never raise movement past level 25.

## 4. Movement integration

Add one read-only source of committed Endurance and one explicit eligibility check. In PlayerLevel's existing movement computation use the equivalent of:

```csharp
float scale = existingMoveSpeedScale + (eligibleAdventure ? speedBonus : 0f);
float speed = cachedBaseSpeed * scale * PlayerBuffs.SpeedScale;
```

Use the project's actual method and field names. Add the bonus once. Keep any reporting property consistent without counting twice. Leave MoveSpeed stat points, level cap, candy values, high duration, attack speed, throw physics, teleport range, turning, tracking, acceleration and arm swing effort thresholds unchanged. Do not modify time scale or XR tracking space. All existing debuffs and comfort limits continue to apply. Never multiply an already boosted provider speed.

Recalculate from the cached unmodified provider baselines on slot load/change, relevant mode transitions, committed level changes, restart and stat refresh. Preserve the existing slowed-player SetNormalSpeed path so webs expire to the correct value. Clear old-slot cached bonuses before exposing a replacement slot. Avoid per-frame disk reads and repeated subscriptions.

**Leaderboard safeguard.** Disable the Endurance contribution before the first controllable runner frame, including its approach if it affects speed, and retain suppression through results and Retry. Check both stick and ArmSwingMoveProvider. The runner measures player-added movement, so leaving the road's conveyor speed unchanged alone is insufficient. TakeLocomotion(false) currently runs before settlement. Do not use that flag alone as the return-to-Adventure signal. Restore the bonus on actual return to eligible play. Cover abandon, death, scene unload, slot switch and late payouts during a retry. Keep other minigames and scripted paths at their original pace.

| Test build | Expected top speed relative to normal base before slows |
|---|---:|
| Fresh Knight | 100% |
| Endurance only, 7 km | 107% |
| Endurance only, 25 km | 125% |
| Max Move Speed points and max eligible run points before Endurance | 140% |
| Same build plus capped Endurance | 165% |
| Same build with an active 0.70 multiplier | 115.5% |

For a provider with 1.5 m/s base, the full example is 2.475 m/s before slows. Treat this as a test expectation under the inspected tuning. Measure each actual provider and verify existing comfort settings on device.

## 5. Private results presentation

Reuse the existing Knight-style SoloResults board. Add a compact row beneath run rewards, leaving Retry and Home clearly selectable. Show the credited distance separately from raw road distance so an idle stretch never looks like a save error. No new modal or mid-run interruption.

Example after earning 480 m with 650 m saved:

> **Knight’s Endurance · Lv. 1**  
> +480 active m · +1% permanent move speed  
> 130 / 1,000 m to next level

On level gain, use a small gold winged boot or an existing speed icon, a brief green glint and one quiet existing reward cue. For multiple levels, show one combined gain and the new total. At cap show **MAX · +25%** and lifetime distance instead of another speed progress bar. If a write is pending, show **Saving progress…** with the last confirmed total. Refresh on a successful matching retry without stealing focus. Never show a different attempt's celebration. Use the project's normal text/localization path.

Keep this row within discovered runner results. No public-facing reference to the hidden game. Internal QA captures stay in the project test folder, outside promotional exports.

## 6. Verification and delivery order

1. **Arithmetic first.** Check 0, 999, 1,000, 1,001, 24,999, 25,000 and 26,000. Check 650 + 480 → level 1 with 130 m left. Check 950 + 2,200 → level 3 with 150 m left. Check 24,950 + 2,100 → level 25 with no speed overflow. Confirm raw distance 1,600 and Earned 700 credits only 700.
2. **Wallet.** Start at 960 m and finish with 40 eligible metres below the first coin threshold. Confirm level 1, unchanged balance and intact first-win eligibility. Test duplicated settlement, forced write failure, retry after another attempt, restart after success, receipt pruning past 64 attempts, old saves, independent slots and delete/recreate. Test coin payouts off and Endurance off separately. Existing gate rewards and normal Road payouts must pass unchanged.
3. **Lifecycle.** Play caught, Finish, Leave, idle, practice, assisted, Retry, Home and a run outside the top ten. Verify no change to score, EXP, coin math or assisted-board separation. Verify retention after death, boss victory, new adventure and relaunch. Check repeated scene changes and hot slot switching for stale speed or duplicate callbacks.
4. **Movement.** Compare identical inputs at level 0 and level 25 for stick and arm swing. Measure normal Adventure, runner, gate games, stat-suppressed stages and scripted movement. Test webs, other slows, candy gain/expiry and restoration. Repeat ApplySpeed 100 times and verify zero compounding. Confirm equal runner progress under matched inputs. Playtest on PC VR and Quest when available. Report any discomfort, missed collision or excessive kiting at +25% before changing the cap.
5. **Ship and report.** Wire the feature into the production solo route and enable Endurance by default. Keep a rollback toggle that suppresses the effect without erasing earned data. Do not enable post-cap coins by default. Report changed files, settings, isolated test results, old-save migration outcome, observed provider speeds and remaining device checks. Update the internal progress note and plan index. Never mark untested hardware as passed.

> Reference copy • [Open current project source](../../docs/429-UI-Slots-Boxing.md). If the files differ, use the current source.

# 429 • Pause UI, save slots and Snowman Boxing

Claude Code implementation plan • 23 December 2026

Make switching players possible without quitting the application. Make Hard and Expert boxing opponents last longer. Keep changes in three separately testable commits. Review local modifications first. Do not rebuild unrelated menus or overwrite the current PC build. Values below are trial settings. Verify active assets and overrides in Unity before editing.

## 1. Boxing durability • quick first change

### What currently ends a fight

- Assets/Scripts/Bonus/PumpkinBoxer.cs accumulates daze. A head strike adds 0.8–1.4, a counter head strike twice that, a body strike 0.4–0.7. The knockdown check compares daze with KnockdownDaze, which already includes DazeTimes. The gate's visible bar reads stamina, the opponent's remaining ability to throw punches. Glove guard HP is separate again.
- Assets/Prefabs/Bonus/Sparring/Pumpkin_Man.prefab contains the three round thresholds. Easy 5/6/6, Hard 6/7/8, Expert 7/8/9. Expert is internally Devil. Hard glove HP is 90/100/110, Expert 60/60/70. Preserve the lighter, evasive Expert guard initially.
- Assets/Prefabs/Gates/Boxing_Gate.prefab and Assets/Scripts/Gates/BoxingGate.cs use mixed lineups. Hard starts with two Easy opponents. Expert starts with one. Each regular opponent needs one knockdown. The final Super opponent uses round 3 of the selected difficulty, a 1.5× multiplier and three knockdowns. Sparring uses a separate KO rule. Free Play calls SparringRound.

### Trial A

Add one shared, serialized difficulty table to the boxer prefab, e.g. a Vector3 (1.0, 1.4, 1.8) with explicit Easy, Hard, Expert tooltip. Keep KnockdownDaze as the single authoritative threshold. Implement one selector that maps the player's chosen difficulty to a factor. Apply it exactly once by setting DazeTimes on spawn. Do not also multiply knockdownAt. Preserve unrelated boxer uses at 1× unless explicitly opted in.

| Selection | Existing gate lineup | Current regular thresholds | Proposed regular thresholds | Super per down, old → trial |
| --- | --- | --- | --- | --- |
| Easy | E1 E1 E2 E2 E3 | 5, 5, 6, 6, 6 | unchanged | 9 → 9 |
| Hard | E2 E3 H1 H2 H3 | 6, 6, 6, 7, 8 | 8.4, 8.4, 8.4, 9.8, 11.2 | 12 → 16.8 |
| Expert | E3 H2 H3 D2 D3 | 6, 7, 8, 8, 9 | 10.8, 12.6, 14.4, 14.4, 16.2 | 13.5 → 24.3 |

1. In BoxingGate.Fight use the gate's Picked index, even when spec.level is Easy. Set man.DazeTimes = factor × (super ? superDaze : 1) before Begin. Replace the current super-only assignment. Do the same on replacement after a ring loss. Do not change the selected AI styles.
2. In Assets/Scripts/Bonus/SparringRound.cs use the chosen Level for the timed bout before man.Begin. Assets/Scripts/Adventure/FreeGamesBoxing.cs passes custom terms to SparringRound. Avoid applying the multiplier twice. Keep workout duration and no-KO rules. Test score comparability and time left at KO. Check other consumers such as Face Workshop before sharing any default. The Christmas boxer uses the same logic as the pumpkin. Default recommendation is consistent rules for both themes, with no art changes.
3. In PumpkinBoxer use KnockdownDaze × tiredAtDaze for the tired expression so it agrees with the actual threshold. Keep stamina, guard recovery, punch damage, dodge rates, counter bonus, number of rounds, rewards and the existing three Super downs. Update the asset and relevant setup path, including editor regeneration, without bulk resetting the prefab.
4. Add a compact ring-side meter labeled **KO** using Clamp01(Daze / KnockdownDaze). Fill toward knockdown. Label the existing stamina bar **STAMINA**. Keep knockdowns as a separate count, e.g. “DOWN 1/3”. Update on change, avoid new per-frame string allocations. Clear between opponents and after knockdown. Never display glove armor as body health.
5. Instrument a repeatable hit sequence. With 1.0 daze per valid head hit the first gate opponent takes 5/9/11 hits respectively. Confirm counters still feel rewarding. Check one real punch does not score multiple contacts via physical fist, flying echo, glove and head. If duplicate credit exists, deduplicate only demonstrated duplicates. Verify the opponent is actually knocked down, not disappearing through cleanup or a ring hazard.

**Fatigue check.** Eighty percent more daze does not guarantee eighty percent more time. Expert already evades and Super gets up twice. Compare the original and trial times, clean hits, KO rate before timeout, effort from 1–5 and candy/EXP per minute. If Super becomes a chore, trial a reduced difficulty bonus just for Super, e.g. 1 + 0.5 × (factor − 1), before changing the whole ladder. If timed sparring loses attainable KOs, tune that mode separately. Keep existing leaderboards intact and flag score comparability for review.

## 2. Switch save slots from Pause

**Player flow.** Pause → Switch Slot → Save & Choose → existing three-slot picker → select another slot or return to the previous one. No process exit. Use the active game's existing fade, loading and XR input handling. A scene reload is expected.

### Player-facing text

- Pause header “Slot 2 · Level 8” with the actual saved checkpoint name below.
- Confirmation “Save Slot 2 and choose another game?” followed by “You’ll return to [checkpoint] when you load this slot. Progress since that checkpoint may be lost.” Show the true start destination for a fresh run. Use dynamic values.
- Actions **Save & Choose** and **Stay Here**. Default focus to Stay Here. Cancel leaves the current pause and world intact. If saving fails, show “Couldn’t save Slot 2. You’re still here.” Offer Retry and Back.
- Once the scene has reloaded, mark the source card “Last played”. Back at this point must explicitly reload the source checkpoint, never promise the exact paused frame. Empty cards read “New Game”. Unreadable cards show a recovery message with no silent replacement.

### Implementation

1. Read Assets/Scripts/Menus/PauseMenu.cs, SaveSlotMenu.cs and their Editor setup scripts, Assets/Scripts/Save/SaveManager.cs, Checkpoints.cs, Adventure/AdventureRun.cs and the active scene. The existing SaveManager.ChooseSlot refuses a second read in a loaded scene. Do not remove that guard. CurrentSlot is one-based and 0 means no slot selected. Check index conversion in SaveSlotMenu.StartSlot. Use SaveManager.SlotCount and SlotSummary.
2. Add a distinct Switch Slot action next to the current slot summary. Reuse the pause menu confirmation panel pattern. Exclude Reset Progress, Delete Save and Re-Dream from the switch flow. Do not call ResetProgress, StartNewRun, ToTheStart, Quit or GetARest. GetARest closes the process.
3. Disable switching with a short reason during no active slot, startup, loading, saves held by Practice, active Free Play with temporary state, death, pending revive coins, active boss checkpoints that force a new run, ending or transition. Keep pause and ordinary quitting available. Show “Finish this fight to switch slots” in the boss fight. Use actual state flags. Recheck after confirmation. Never save a borrowed loadout or temporary bonus-stage health into a campaign.
4. Use one guarded transition. Preflight the active scene reload, source slot, menu availability and healthy save manager. Record current HP like GetARest using a temporary snapshot or a transactional save path. Save the source with its existing checkpoint rules and current HP. Preserve any previous RestHealth on failure. SaveManager.SaveNow returns bool and Gather can fail before the write. On false or exception, keep CurrentSlot, checkpoint, world, input, pause and health intact. Restore pending autosave behavior. Do not touch any other slot file. Block second presses and focus-loss races.
5. Only after a successful write, release pause/time-scale and input holds through the existing scene transition path. Use SaveManager.ForgetSlot(), remember the previous slot for display only, and reload the active game scene once. Guard autosave and unload callbacks. Clear stale input before enabling the picker. Add a one-shot explicit-picker flag so SaveSlotMenu.WaitToOpen bypasses editorStartSlot for this return only. Protect against SaveManager.Start silently falling back to slot 1 if the menu is missing. If transition fails, restore the source selection safely on the existing manager. Do not read a second slot into the old world.
6. Let the ordinary slot selection load the chosen campaign. Restore only that slot's contents. Audit static or persistent state including SeedPower, PlayerBuffs, PlayerLevel, AdventureRun, Gloves, KnightArmor, Checkpoints, ShowOnce, inventory, unlocks and pending rewards. Preserve global audio, height and comfort preferences. Avoid double grants, stale scene references and slot-to-slot stat leakage. Follow 429-Power-Audit.md for any separately approved change to Seed Power persistence.
7. Ship both scene/prefab wiring and the matching setup-menu changes. Preserve unrelated local edits. Check existing setup buttons and listeners after running the setup twice.

### Save safety tests

Use an isolated test profile. Never delete or overwrite actual player saves. Record slot file hashes and summaries before and after each test. Try populated A → populated B → A, A → empty C, same-slot reselect, damaged file and backup, cancel before save, double input, write failure, loss of focus, forced reload failure and pause during a pending reward. Verify source HP, checkpoint and inventory after a process restart. Confirm all nonselected files are unchanged until explicitly played. Verify final death still returns to the first stage with seen tutorial flags preserved. Repeat in standalone Windows with both controllers.

## 3. UI polish after the functional changes

- Keep the Clover Knight visual language. Use the existing emerald, warm gold and cream theme. Shield icon for protection, coin for revival, open book for slots. Reserve red for destructive actions and danger. Use icons with text.
- Pause hierarchy: Resume is the largest action. Slot summary and Switch Slot sit together. Comfort and audio remain easy to reach. Keep restart and quit separated below. Do not add another unsolicited rest popup.
- Slot cards: large slot number, checkpoint, level, last played in local time, then one clear action. Replace the existing red play-progress fill with gold. Preserve the intentional hold-to-start input and show its progress. Keep Delete in the normal management path with confirmation, outside quick switching.
- Level Up: use the current next-unlock calculation, distinguish permanent points from gloves and candy effects, and give the bonus tab a visible unspent count. Avoid a permanent face HUD. Show run powers and Bubble readiness on demand.
- VR checks: one board at a time, stable world-space placement while pointing, seated and standing reach, legible at actual headset distance, comfortable spacing, no competing raycasts, no input carried through the fade. Test fast and slow users, left and right hands, and inspect frame time.

Return before/after captures, test results, changed files, remaining headset checks and final tuning values. Do not mark headset tests passed from automated runs alone.

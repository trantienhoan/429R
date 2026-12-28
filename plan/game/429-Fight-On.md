> Reference copy • [Open current project source](../../docs/429-Fight-On.md). If the files differ, use the current source.

# 429 • Fight on

Claude Code implementation plan for Adventure and the final giant

## Play experience

Keep the Knight moving. Let players lower their arms in safety without asking them to quit. Give them a reliable way to fight back from a comfortable stance. Make the following two changes independently so each can be tested or reverted. Check current worktree changes first and preserve other work. Leave art, boss rig, story, existing PC builds and Steam files alone.

## 1. Remove unsolicited exits

| Moment | Target behavior |
| --- | --- |
| Bedroom with an earned bonus | Keep both existing bonus choices and rewards. Add a small HEAL only if useful. Never open a second board afterward. |
| Bedroom without a bonus | When injured and the heal is unused, show HEAL and FIGHT ON. Either choice advances immediately. At full health or with no heal left, continue automatically. |
| Last Seed | Show tree strength, PLANT THE SEED and a small HEAL if still available. No exit offer or second confirmation. Heal stays on the board so the player chooses when to plant. |
| Player opens Pause → Quit | Keep the existing voluntary save-and-quit and Re-Dream choices and their actual checkpoint rules. |

Use **one full heal shared between Bedroom and rooftop per run** for the first test. An unused heal travels with the player, including a gate route that bypasses Bedroom. Make this a tuning decision after testing. The rooftop is still safe and untimed. No automatic planting, countdown, forced posture or extra dialog. Keep the tree defense and boss transition. Suggested rooftop copy is “{pieces} seed pieces · Tree HP {hp} ({percent}%)” and “Plant to start the defense.” Keep the plant target fixed when HEAL disappears. Consume one deliberate selection and guard against a held trigger planting on the next frame.

### Implementation order

1. Inspect Assets/Scripts/Adventure/BonusOffer.cs, especially RestBoard.Begin, AddTo, Do, Passed and BonusOffer.Picked. Remove the rest choice and its GetARest branch. Preserve pending bonus, resume, skip and settlement logic. HEAL on the combined board must never choose a bonus or erase it. Consume Passed even when skipping a full-health stop. Confirm AdventureActions.RestStop finishes cleanly when Begin returns null.
2. Use a shared CanHeal and TryHeal method. Keep RestBoard.HealKey ("rest.heal") and AdventureRun settlement across save/load. Check current HP against the actual upgraded cap. Add a read-only helper beside PlayerBoosts.TryGetHealth if necessary. HealToFull assigns the cap directly, so **never reduce overhealth**. On missing health, failed heal, duplicate input or refused settlement, do not spend a charge or grant a repeatable heal. Validate state before mutation, commit both changes together, save once and play existing feedback once. Respect any practice or reward restrictions. A failed prompt must never block progression.
3. In Assets/Scripts/Adventure/RooftopRest.cs Ask and Picked remove the rest card, NO REST AFTER THIS tag, SURE? and pause-menu call. Build choices dynamically. Only an explicit plant ID may start Plant. Reject stray IDs and repeated plant events. Preserve Ready, checkpoint CP Rooftop, the pedestal and all seed counts. Test ChoiceBoard with one primary choice and optional secondary choice.
4. Replace REST STOP and its instruction in Assets/Resources/Adventure Settings.asset and corresponding defaults, setup tools, tooltips and localized text. Use “FIGHT ON” as the continue label and keep existing IDs where possible. Leave saved keys, FSM names and serialized fields compatible. Keep quiet rooftop enabled. Disabling it can restore barrel fights. Leave boxing round breaks, Free Play, manual pause, checkpoint saves, Clover revives, final death → Stage 1 and tutorial memory alone.

## 2. Make the final giant fair to fight at range

In Assets/Scripts/Enemies/PumpkinBossBrain.cs inspect UpdateSupply, DropPumpkin, UpdateRain, ClearRainPumpkins and the crush filter. The base pumpkin_boss_Z prefab sets 1–3 every 6–10 seconds, radius 1.2–3 m and a threshold of six. All non-null drops and rainAround count, including remote objects and supplies still falling. Friendly supply shares hostile rain cleanup. Damage drops spawn around the giant and can fill five slots. Verify active prefab overrides and encounter routing before changing anything.

### Proposed first playtest values

| Setting | Initial target |
| --- | --- |
| Entry | When Upper combat starts, provide up to 3 useful balls if short. Check again on entry to True. |
| Normal | Check every 4–6 s. If fewer than 3 are usable nearby, top up to 3. |
| Empty rescue | Check every 0.5 s. After 1 s empty, send 2, with a 3 s minimum gap between rescue launches. Count pending arrivals once. Retry failed placement promptly. |
| Landing | Prefer 0.9–1.6 m in front and to either side, separated by at least 0.5 m. Tune against actual grab reach. |
| Budget | At most 6 live friendly sky supplies, including pending ones. Keep damage drops and hostile rain independently bounded. Profile the combined peak. |

1. Scope the tuning to the final Christmas giant. Confirm how the real encounter is distinguished from room bosses, Doom, practice and Halloween. Use serialized settings and update the prefab and any setup generator that rewrites them. Editing C# defaults alone will miss serialized values. Reuse the current pumpkinDrop, Pumpkin_On_Tree with its seasonal swap, grab interaction and thrown damage. No new weapon or attack.
2. Track harmless supplies separately from rainAround and rainLanded. Only count available grabbable balls on reachable floor within about 2 m of the player. Exclude inactive, broken, obstructed, held, recently thrown, fast rolling and distant objects. Count existing damage drops and harmless landed rain if actually usable. Pending friendly balls reserve slots until they land or time out. Use HeldThings.InUse and XR selection checks. Avoid per-frame searches, LINQ allocations or per-ball Update methods.
3. Use the player's horizontal facing and floor origin. Recheck the actual NavMesh sample for distance, height, line of access, hazards, edges, landing clearance, marked enemy rain and the boss body. Avoid head and foot space. Try a bounded number of candidates. If no safe point exists retry next check. Give friendly drops a short soft landing cue, no damage or hostile marker. Reduce bounce and rolling only during delivery. Restore normal throwable behavior on pickup. Protect new supplies from boss crushing during delivery.
4. At the cap, recycle the oldest distant, stationary, unheld friendly supply if needed. Never remove a held, recently thrown or incoming ball. Keep hostile warning, damage, cooldown and cleanup unchanged. Clear supply timers and references on defeat, death, restart, disable and encounter reuse. No spawning while paused, transforming, dying or outside the intended fight.
5. Verify a real grabbed and thrown ball damages the giant. Log thrown hits by zone, HP lost and armor crack progress in development tests. The armored lower section takes one fifth of direct damage but counts full crack progress in true form. Give armor hits a distinct crack response and normal hits a clear flash using existing effects if needed. Keep HP, attack power and damage multipliers unchanged for this test. If successful throws still feel weak, compare damage and hit registration before changing balance.

## Acceptance and handoff

- Test full, overhealed, injured, previously healed and missing-health states. Test bonus earned and skipped, direct gate return, CP Rooftop reload before and after healing, and quick double selection. No unsolicited quit prompts, double heal, lost bonus, replayed tutorial or duplicate planting. Manual save and quit still works under existing rules.
- Reproduce six far-away balls, five drops behind the giant, a held ball during cleanup, a missed throw, simultaneous hostile rain, arena edge, transformation, player death and a second run. Confirm no extra hazards and no deletion from hands. Test existing normal and alternate bosses for unintended changes.
- In headset, measure time until the first reachable ball, longest empty interval with safe floor, throws landed and HP removed in 30 seconds, boss duration, effort from 1–5, peak rigidbodies and frame time. Aim for a reachable ball within 3 seconds of going empty on safe ground with no cooldown pending. Check standing and seated play. If bending is the main problem, test existing distance grab before increasing the cap.
- Provide changed files, settings, short headset footage of both boards and one low-ammo recovery, and before/after results. Flag untested cases. Keep the existing PC build intact and use a separate test build.

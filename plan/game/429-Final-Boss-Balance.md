# 429 | Let the giant fight back

Claude Code implementation brief · 26 December 2026 · proposed experiments, no gameplay edits yet

**Design goal.** A legendary Knight can end the fight quickly by reading a slam, dodging and punishing the opening. Even a fully upgraded player should see the giant change tactics and have a reason to defend. A wounded Knight with a basic sword should have a readable first dodge and a chance to recover. Keep the fight short enough for tired VR players.

## Evidence and targets

See the [private playtest](429-Playtest-2026-12-26-for-GPT.md). Use the owner's recording privately for timing. Keep the hidden route and all its clues out of trailers, store material, screenshots, tips and player-facing copy. Never copy raw log paths or identifiers into deliverables.

- Win, 32:22–32:50. First hit about 32:38.6, defeat about 32:48.5. The log confirms 729 HP. The player finished with 285/420. Repeated 39s and 26s fit a one-hand base of 3 with +10. Confirm the actual bonus, two-hand state, damage zones and other sources in an instrumented replay. The apparent early daze needs verification against the current action state.
- Loss, 41:42–41:56. Challenge 1, 765 HP, wooden sword hits around 6, player already at 38 HP. One blow can kill this player. This is a wounded shortcut case, a poor baseline for a healthy beginner. The two recordings differ in multiple variables.
- At equal +10, even a wooden smash scores 36 today. Sword power also makes high-tier hits easier. Preserve that feel. Increasing HP or raising incoming damage across the board would punish the weaker run.

Measure from first accepted hit to lethal damage, excluding shop, waiting and death animation. For timed auto-wake log first hostile action separately. Use these as median playtest targets for ordinary, non-chaos wins, never as enforced timers.

| Build at encounter | Target | What a good fight looks like |
|---|---|---|
| Healthy beginner, basic gear and modest upgrades | 45–75 s | Clear openings, reachable snowballs, time to learn a dodge |
| Typical equipped Knight | 30–50 s | Both forms matter, attacking between moves pays off |
| Strong +10 legendary | 20–30 s | At least two distinct dodgeable attack releases, including one in true form |
| Wounded shortcut | Survival test | A clean dodge can avoid the first blow. A missed dodge can still kill |

Count actual attack releases separately from hits taken. A perfect no-damage win is valid. Never guarantee a hit on the player.

## Pass 0 | Reproduce before tuning

Use a disposable Editor test save and a fixed non-chaos seed. Capture the current prefabs and overrides before editing. Run the recorded loadouts plus equal-bonus wooden and legendary cases. Record time, phase, current act, attack windup/release, daze source, guard, weapon, hand count, active boost, effective bonuses, tier, hitter identity, hit zone, damage before and after modifiers, actual HP delta and player HP. Use development-only buffered events. No floating words.

Check these implementation details first.

- In Assets/Scripts/Enemies/PumpkinBossBrain.cs, EnterUpper clears daze and begins a 2.75 s slam. TrackHealth only starts damage daze in Upper while idle. Check TryAnswerSpam, self-dizziness, freeze and animation timing before assuming the stars in the recording came from damage. Damage during the rise may still consume HP. Record HP at EnterUpper, StartTransform and first true-form release.
- In Assets/Scripts/Combat/EnemyHitDamage.cs the 0.30 s cooldown is keyed by hitter. Verify a single swing across several colliders counts correctly and two hands do not double-count the same weapon. Test two independent weapons separately. Fix duplicate contacts if proven before changing timing.
- Compare actual HP deltas with the damage numbers, including secondary effects. Confirm that sword growth, off-hand guns or armor hits do not generate unintended duplicate damage.

## Pass 1 | Change one calculation

Start with the final giant only, both themes and challenge levels. Use an explicit reversible boss setting on EnemyHitDamage, default off elsewhere. Keep ordinary rooms and mini-bosses as controls. If a global change is desired later, review those encounters separately.

For a selected hand-held melee weapon, apply the swing multiplier to its base and add the run's held bonuses once. Keep the existing two-hand boost and rounding. No new multiplier on throws. Example with boost 1 and a normal damage zone:

| Weapon | Bonus | Ordinary before → after | Hard before → after | Smash before → after | Smashes for 729 HP before → after |
|---|---:|---:|---:|---:|---:|
| Knight Sword | 10 | 13 → 13 | 26 → 16 | 39 → 19 | 19 → 39 |
| Wooden Sword | 10 | 12 → 12 | 24 → 14 | 36 → 16 | 21 → 46 |
| Knight Sword | 0 | 3 → 3 | 6 → 6 | 9 → 9 | 81 → 81 |
| Wooden Sword | 0 | 2 → 2 | 4 → 4 | 6 → 6 | 122 → 122 |

At the recorded pace, 39 hits instead of 19 suggests roughly 20 seconds. This is an estimate. With perfect 0.30 s spacing, 38 intervals still take only 11.4 seconds. Test rapid play and two-hand boosting before judging success.

1. In Assets/Scripts/Combat/WeaponPower.cs expose a held-only flat contribution using the same source and grip checks as DamageOf. Include WeaponDamageBonus and WeaponMasterBonus once. Calculate the difference between the current rounded boosted total and the rounded boosted base, clamped to [0, total − 1]. This preserves ordinary damage even at a 1.5 grip boost. Exclude fists, flying jabs, shots, loose items and thrown objects.
2. In EnemyHitDamage.cs feed that contribution into the existing flat parameter of HitSettings.Evaluate for eligible giant hits. Retain ThrowBonusOf on the thrown branch. Check the secondary evaluation path and everyHitCounts fallback for consistency. Keep armor, zones, critical effects and displayed damage downstream. Do not change Assets/Data/Combat/Hit Settings.asset or the sword base stats.
3. Test exact integers in the table, plus sub-threshold contacts, mixed bonuses, releasing mid-swing, two hands, throws, punches, snowballs, blasts, gun hits and non-boss enemies. Verify the sword lasts long enough for a normal win and dropped backups remain reachable.

## Pass 2 | Give each form a chance to act

Test pass 1 first. Add only the adjustments supported by traces, one at a time. In Assets/Prefabs/Enemies/pumpkin_boss_Z.prefab use these trial values.

| Field | Current → trial | Apply when |
|---|---|---|
| dizzyAfterDamage | 0.06 → 0.11 | Upper still loses its first exchange to damage daze. At 729 HP this moves the threshold from about 44 to 81 damage, roughly five 19s before decay |
| dizzySeconds | 2 → 1.5 s | Free hits during a damage stun still dominate. Keep stunShortest at 1.5, guard at 17 s and earned armor breaks intact |
| trueFormBelow | 0.40 → 0.45 | True form consistently starts too late. This requests transformation around 328 HP instead of 292 at 729, once idle |

Keep 729/765 HP, toughness 1.5, hit cooldown 0.30, four-hit response within 2 s and its 6 s cooldown, player damage taken, Chaos settings, legendary price and availability unchanged for the first test. Preserve the existing challenge moves in PumpkinBossBrain.Challenge.cs. Do not add ongoing HP growth, stat matching, damage caps or long invulnerability.

If attacks still disappear, inspect the exact interruption. Protect the opening slam from being replaced by the rapid-hit response until its impact event, then discard stale queued hits. Only do this if traces show replacement. If true form idles too long, schedule an existing short, clearly telegraphed move when transformation ends, using normal range checks and recovery. Allow HP loss and lethal hits throughout. Preserve intentional wall and armor counters. Never force movement of the headset.

In the win, the giant's body and effects fill much of the view. Check the warning from sword reach, seated and standing. If unreadable, bring the existing ground cue and audio forward to give about 0.8 s before the first impact. Use the tracked player position and leave a real escape direction. Preserve the mean expression and existing snowball supply. No extra tutorial or rest prompt.

## Separate change | Close pickup only

In Assets/Prefabs/Items/Pie_Knight_Sword_Legendary.prefab check the inherited XR Grab Interactable and any setup scripts. Test the existing Game.PlayGround.NearGrabOnly filter with its 0.25 m starting reach on this variant only. Verify that distance is measured from the real controller. A ray attach point can sit on the target even from afar. If necessary reject distant selection using the physical hand or the project's near-interactor check. Ensure any remote pull is blocked before movement begins.

Keep direct pickup in either hand, normal hilt alignment, hand transfer, nearby second hand, two-hand boost and wear, growth, dropping and throwing. Check the grown blade cannot be remotely pulled by pointing at its tip. Test shop spawn and re-grab, both hands at 0.1 m, far attempts at 1 and 3 m, and ordinary swords as controls. Verify a setup-menu rerun retains the restriction. Commit separately from damage.

## Release decision

- Compare baseline, formula alone and each necessary timing change with identical inputs. Run at least five trials per core build, track median and range, and record losses separately. Verify both themes, Chaos, challenge 1, simultaneous weapons, death/reset and an encounter started by timeout.
- If strong wins still fall under 15 s, check extra damage sources and interrupted moves first. If healthy beginners exceed 75 s or tire, test existing snowball access and punish windows before increasing any difficulty. If only two-handed play is extreme, evaluate that boost separately.
- Confirm in headset that the player can see and evade the opening attack from close range. Require a true-form release in at least four of five representative strong runs, without forcing a minimum duration. Report any skipped forms and how often players can win by simply swinging in place.
- Return a small results table with build, phase entry times, kill time, accepted hits, releases by form, stun seconds, damage taken, weapon breaks and outcome. List untested hardware explicitly. Ship the smallest change meeting the targets. Keep test saves and raw logs private.

# 429 | Make each victory change the next Adventure

Claude Code implementation brief · 27 December 2026

Implement this in the project. The owner approved a stronger post-victory curve. Give enemies time to act against a powerful Knight. Keep player upgrades valuable and allow exceptional play to win with zero level points. Keep Calm accessible. The Knight protects the Green, the rescued Fairy stays free and the Underworld learns from defeat.

Read CLAUDE.md, docs/429-Story.md, docs/429-knight-protects-progress.md and docs/429-final-boss-balance-progress.md first. Check concurrent changes. Preserve successful fixes, the four-room route, optional healing, ordinary death restart without repeated tutorials, permanent armor, shop, saves, seasonal parity and all unrelated modes. No new mandatory rooms or rest prompts. No public hints about hidden content.

## 1. Use the existing difficulty system

Start in Assets/Scripts/Adventure/GreenChallenge.cs, AdventureRun.cs, ProtectSettings.cs, LeafPicker.cs and Assets/Resources/Protect The Green.asset. Use GreenChallenge.Now throughout a run. Keep the existing per-slot BossWinPower win record, highest newly unlocked leaf by default, lower leaf choice, run snapshot and legacy save handling. Ensure victory increments once through the existing path. Never stack the legacy BossWinPower combat scaling. Never inspect player level to secretly adjust difficulty mid-fight.

Add a reversible Defence tuning profile to ProtectSettings with independent switches for stats, tactics, room changes, boss changes and payouts. Give the live asset the approved settings. Old or missing data falls back to existing behavior. Turning these additions off must restore the previous Defence system with its 5% boss increase, without switching off GreenChallenge itself.

| Starting values | Calm | Defence I | Defence II | Defence III |
|---|---:|---:|---:|---:|
| Wins to unlock | 0 | 1 | 2 | 3 |
| Ordinary enemy HP | 1.00 | 1.10 | 1.20 | 1.35 |
| Ordinary and mini-boss attack frequency | 1.00 | 1.10 | 1.20 | 1.30 |
| Ordinary and mini-boss damage to Knight | 1.00 | 1.05 | 1.10 | 1.15 |
| Mini-boss HP | 1.00 | 1.15 | 1.25 | 1.40 |
| Final boss HP multiplier | 1.00 | 1.15 | 1.30 | 1.50 |
| Final boss HP at base 729 | 729 | 838 | 948 | 1094 |
| Harder main rooms in full route | 0 | 2 | 3 | 4 |
| Main room Wraps | 1.00 | 1.15 | 1.30 | 1.50 |

Use whole damage and HP. For positive scaled values use floor(value + 0.5), once at the final calculation boundary. Example for replay tests with 100 base HP, 20 base damage and a 3 s recovery, Defence III gives 135 ordinary HP or 140 mini-boss HP, 23 damage before existing defenses and 2.31 s recovery. Divide the recovery by frequency. Keep warning, animation, hit frames, projectile speed, movement and player comfort timing intact. The scheduled frequency is a target subject to existing safety windows.

Apply only to hostile Adventure combatants. Include standard spawns on the rooftop. Keep objective HP, damage to the tree, scripted penalties, puzzles, anomaly one-hit kills, friendly targets, props, practice, tutorials, bonus rounds and gate sports unchanged. Final giant uses its own row and patterns, with current outgoing damage. Audit shared FSM damage paths so a single attack never gets scaled twice.

## 2. First playable pass

1. Log an untouched baseline for each tier using test saves. Trace SpiderBrain.cs including ChooseSize, RollSize, explicit startWithHealth, rare and room modifiers, startHealth, hit UI and Health FSM. Trace fat enemies and non-insect mini-bosses separately. Identify actual damage writers for melee, shots and splash. Log any class still outside the new rules.
2. Resolve the tier from the Adventure spawn context. Scale from the final unmodified spawn roll, after existing subtype/size modifiers and before proportional thresholds are cached. Pick exactly one HP category. Preserve existing rare modifiers. Reset to source values on pooled reuse, keep the correct maximum for revivals and never refill health on phase changes, loading or re-enabling. Do not edit shared settings at runtime.
3. Apply attack cadence at the existing recovery scheduler and outgoing damage once before armor, Toughness and blocking. Preserve blocked zero damage, minimum valid damage, existing stun guards and real damage numbers. Test spider and mini-boss first, then cover all ordinary combatants.
4. Keep the recent bonus, projectile, off-hand, grip and close-pickup fixes. In PlayerLevel.cs, Worth combines owned stats, buffs and run points. The scene's candy cap of 10 applies to run points. Zero points spent can still include armor, gloves, candies or buffs. At 10 effective Toughness the current 4% per point cut leaves 60% damage. At 10 Weapon Efficiency, wear drops by 50%. Log effective values alongside spent points. Don't presume the last headset win was a naked loadout.
5. In PumpkinBossBrain.Challenge.cs replace the linear HP calculation inside ApplyChallenge with the table lookup when enabled. Keep its real-boss check, legacy fallback and matching maxHealth. Confirm old and new multipliers never combine. Keep Chaos separate. A 1.5× Chaos roll on Defence III gives about 1,640 HP, so measure that pairing independently before release.

Stop here for the first Editor comparison, then continue into tactics. Preserve a before/after row for each added feature.

## 3. Make the difference visible in the first room

GreenChallenge.Rooms currently allows 1/2/2, and Defends only recognizes protection encounters. RoomPlan's 2.5 weight does not guarantee them. Implement a separate deterministic room schedule for the four main rooms. I changes Storage and Playroom, II adds Living Room, III adds Bedroom. Preserve the first-return Under The Crates introduction. Shortcuts get only scheduled rooms actually visited. Keep room choices, puzzle times, variety, route length and reward eligibility.

Use the existing advanced version when a scheduled room selects a protection variant. Otherwise apply one equivalent tactical encounter to its normal combat wave. Keep puzzle-only sections peaceful. Do not double up on both changes. Use the run's recorded room identity, not the number of visits. Re-entering, loading or dying must not rotate the selection or generate another reward. Do not count a skipped objective as a win.

| Room | Combat alternative when the protection variant is absent |
|---|---|
| Storage | A spider signals with raised legs, webs first and releases a visible partner to approach after the web. Teach the counter with nearby throwable cover. |
| Bedroom | A flanker telegraphs from beside furniture. Pillows can block it. Keep one approach open. |
| Living Room | A roach tries a side route while a front enemy holds attention. Breaking furniture removes cover. |
| Playroom | A bee marks its dive, then a ground unit advances during its recovery. Preserve the Jenga objective and safe throwing space. |

Use the room's valid roster and existing wave quota. Substitute the closest eligible actor if a species is missing. Never delay clear for an optional tactic. Preserve the active actor cap. Prefer staging encounters over adding bodies.

## 4. Enemy tactics

Extend SpiderBrain.Gang.cs, SpiderBrain.Duel.cs, SpiderBrain.Roach.cs and FatPumpkin.cs where appropriate. Check current behavior first, especially existing web helpers, roach fake death, grounded bee stings and low-health specials. Reuse the current group scheduler. Do not add a second AI controller.

| Enemy | Defence I | Defence II | Defence III |
|---|---|---|---|
| Spider | Favor web openings | Coordinate a web and partner approach | Follow a missed web with a delayed charge from another spider |
| Cockroach | Use its existing dodge more often | Seek a visible side lane | One readable fake-death ambush, with a twitch before rising |
| Bee | Change direction before committing | Alternate dive angles | Pair dives in sequence, then leave a grounded punish window |
| Fat snowman or pumpkin | Choose a throw sooner | Release a bug from the wave budget | Telegraph a charge after a throw, then recover on impact |
| Mini-boss | Shorter recovery | Add one alternate existing attack | Below 30% HP combine two tells, then give a clean punish window |

Start with at most two committed attackers near the player. Separate damaging impacts by at least 0.55 s for coordinated moves. Let the player block each attack with a single available hand. Never schedule an unavoidable charge during hard immobilization. Avoid silent rear hits, tracking through the dodge, instant attacks after spawning, forced camera motion and extra global speed. Use existing audio, body language and floor cues. Test seated, standing and after real-world lateral movement.

## 5. Final fight

Keep the current Calm fight as the control. Apply these tactical phases on Defence I–III only, using health share and advancing once across each threshold. Respect committed attacks, lethal hits, armor breaks, dizziness and its immunity. A large hit can cross thresholds without queuing several attacks at once. No mandatory invulnerability, healing, timers or damage floors.

| HP | Intent | Action |
|---|---|---|
| 100–65% | The Challenge | Preserve the protected opening slam and 0.8 s tell. Introduce the tier's special early enough for a strong player to see it. |
| 65–30% | The Resistance | Use current anti-spam logic and limited summons. Preserve the physical true-form transition at 40%. |
| Below 30% | The Last Stand | Mean expression, a deliberate two-move sequence and recovery. Reuse the existing music owner. No second track or restart. |

The existing implementation selects either second slam at I or volley at II. Make tactics cumulative. I should schedule its first echo on the first eligible slam after the opener, then every third eligible slam. Preserve the 1.2 s ring and glowing-fist cancellation. II retains that response and gains the catchable two-ball volley. III alternates both, with a late combo of an echo followed by a volley after the dodge window. Never overlap the warning rings and volley impact. Do not double-trigger through rage, cyclone, stun recovery or an interrupted action. If a fist cancels the echo, reward the counter and skip the immediate combo follow-up.

Reuse the current six-second initial volley delay, ten-second repeat, 2.2 s punish opening, 12 s summon cooldown and two-active-bug cap initially. Check the existing ChallengeHit gate, which requires a damaging boss blow. In Resistance, if the Knight has avoided every hit, allow one clearly announced summon on the next safe recovery, sharing that cooldown and cap. Avoid extra bugs while a combo is active. Keep friendly snowballs in reach. No increased direct boss damage in this pass.

## 6. Pay the Knight fairly

Centralize scaling in the RoomReward path in Assets/Scripts/Adventure/Encounter.cs. Both the hat preview and actual payment currently read rewards.Of separately. Route both through the same calculation. Only eligible main Adventure room Wraps get the multiplier. For base 15, expect 15 / 17 / 20 / 23. Route the scaled total through the same WrapPay key and receipt. Keep the original credited amount for partial retries. Check RewardShow, RewardChest, once-per-room rules, damage/death penalties and save reload. No extra stat candies, Clover Coins, XP or gate payouts. No payout for timeout or failed protection.

Keep Defence I–III names and leaf selection. Optional subtitles on the existing Fairy card, if there is space, are The Shadows Return, The Darkness Adapts and The Underworld Strikes Back. No new combat popups.

## 7. Acceptance and tuning

- Use isolated test slots. Check 0→1→2→3→fourth win, selecting Calm after three wins, newly unlocked default, switching slots, old saves, game over, reload, checkpoint, shortcut and practice. Verify the active tier and next tier independently. Never edit the owner's slots.
- Run RoomPlan.Simulate or extend its validation for 1,000 seeds per tier. Count actual altered encounters, including the combat alternatives, rather than counting protection cards offered. Check all room choices can finish and reward once.
- Compare scripted builds on the same seeds. Include zero spent with no bonuses, zero spent with inherited armor and drops, wooden +4, legendary +10 one-handed, legendary two-handed, dual wooden swords, shield, fists and throws. Run at least five paired boss trials per tier for the zero, ordinary and strongest builds. Include Chaos and both themes as separate checks. Use mortal runs for win rates. Immortal runs measure exposure only.
- Development log per trial should include slot alias, tier, build, first and final HP, accepted damage, times to 65/40/30%, actual attack releases, stuns, summons, blocked hits, damage taken, weapon breaks, clear time and payout. Record both successes and defeats. Flag any multiplier applied twice.
- Initial strong-build non-Chaos median targets are 20–30 s Calm, 25–40 s I, 30–45 s II and 35–55 s III. These are tuning signals. In four of five typical upgraded Defence runs, the boss should release a tier move and a true-form attack if alive. Track reckless stationary swinging versus skilled blocking and dodging. A skilled zero-spend win is valid. A reliable win by standing still warrants investigation.
- If combat feels trivial, inspect missed hits, queued actions, knockback and permanent bonuses before adding HP. If a normal equipped run takes over 20% longer than its matched baseline, reduce durability on repeated targets first. Keep tactical pressure. Profile the busiest Playroom and boss combo on PC VR and Quest. Verify no new sustained frame drops or per-frame allocations.
- Report each pass in docs/429-defence-rebalance-progress.md with exact changed assets, observed results, fallback switches and pending headset cases. Preserve unrelated work. Deliver a playable build only through the project's existing authorized build workflow.

> Reference copy • [Open current project source](../../docs/429-Boss-Stun.md). If the files differ, use the current source.

# 429 boss stun and recovery

Give the player a short opening, then let the boss attack again. Damage, killing blows and armor cracking always work during protection. Preserve dodging, normal attack warnings, health, damage, snowball supply, face fixes and non-boss behavior. Inspect concurrent changes before editing.

## First playtest settings

| Enemy | Maximum time stopped per hit | Protected time after recovery |
| --- | --- | --- |
| Spider, Bee, Cockroach Boss | 1.0 s | 4 s |
| Their Boss_PumpkinButt variants | 1.0 s | 6 s |
| Giant damage or cyclone | 2 s | 17 s |
| Giant wall impact | 1.5 s | 17 s |
| Giant armor break outside guard | 2.5 s | 17 s |

These are proposed starting values. Preserve shorter effects. Use scaled gameplay time. Leave the ball gate's scripted vulnerability, boxing, slimes, small enemies and ordinary object reactions unchanged. Audit which variants inherit the same brains. Scope tuning to the six bug variants and the giant. Keep the timing fields editable.

## Mini-bosses

1. Check the serialized overrides on all six prefabs, including Bee. Existing guards are 0.5 s on the regular bosses and 2 s on the armored ones. Update the actual prefabs and any editor recipes that assign or regenerate those values, including BossAndWhiteBugSetupMenu. Check variant creation in SmarterBeeSetupMenu. Avoid editing the shared Smarter defaults.
2. Trace SpiderBrain.TryStun, OnHit, OnWeakHit, KnockedFlying, Combat/EnemyHitDamage, Knockback, HitFreeze and Adventure/RunPowers. The existing timer predicts recovery from requested seconds. Knockback.Hold can delay movement and some paths apply a different duration. Count flight, hold, flinch and freeze together. Cap actual durations at the source, including stars. Avoid ending an airborne throw midair. Shorten its ground hold first.
3. Merge same-hit callbacks into one stop. During an active stun do not restart or extend it on later hits. Start full protection on actual recovery when all relevant effects finish. A resisted hit should retain the existing low-HP resistance rules. Clear state on a genuine new spawn or pool reuse. Block new stun, knockback, forced freeze, flinch and stun buildup while protected. Preserve HP loss, hit sound, flash, player haptics, death and scripted transitions. Audit the direct KnockedFlying path which enters Flinch without TryStun. Ensure ordinary repeated hit freezes and the smoke escape hit counter cannot keep interrupting a guarded attack. Keep the smoke escape as a fallback.

## Giant

1. In PumpkinBossBrain.TrackHealth the upper form triggers damage dizziness between moves at 6% of max HP after decay. TrackHealth already excludes dizziness and protected time from buildup. Keep the threshold, 17 s guard, repeat shortening and low-health resistance for the first test. Change serialized dizzySeconds and cycloneDizzySeconds from 3 to 2, bonkDizzySeconds from 2.5 to 1.5 and breakDizzySeconds from 5 to 2.5. Check prefab overrides, setup scripts and defaults.
2. Inspect TryStun, StartDizzy and the move-end code. A ButtBreak currently bypasses the guard. When already dizzy or guarded, still break the armor immediately and preserve the burst, collider removal, landing, combo cleanup and permanent form change. Do not call StartDizzy again, refresh stars or queue another stun. Preserve any remaining protection. If the form change ends dizziness early, start protection exactly once. Explicitly return the boss to a valid attack-ready state after landing. Simply removing the exception risks leaving a canceled move active.
3. Guarded wall impacts currently enter a 0.5 s stagger. End the charge safely and retain collision feedback without a fresh disabling state. Ensure repeated hits cannot freeze the animator through the guard or leave it out of sync with damage timing. Inspect HitFreeze before changing it. Avoid global changes to Hit Settings.

## Verify before shipping

- Record enemy, source, effective stun start/end, protection expiry, HP, daze and next attack. Run rapid punches, hammer, headshots, thrown splash, power freeze and mixed hits through at least two recovery windows per variant. Test a resisted hit, pause/resume and death while protected.
- Break the giant's armor during dizziness, during protection, outside protection and on a killing hit. Test wall impacts and cyclone during protection. Check for stuck animations, lingering stars, instant re-stun and missing armor damage. Verify uninterrupted bosses can start and finish an attack when in range.
- Compare with a regular bug and gate ball boss. Report observed timings, deviations and any untested cases. Keep changes reversible and preserve the existing trailer build.

> Reference copy • [Open current project source](../../docs/429-Power-Audit.md). If the files differ, use the current source.

# 429 • Skills and powers

Claude Code handoff • 23 December 2026 • PC VR

The Knight should get stronger in ways the player can feel without needing to swing harder. Start with the interactions below. Keep the existing controls, short Adventure, voluntary pause, first-stage restart after game over and previously seen tutorial flags. No extra stops, forced tutorial, new currency, global enemy HP change or new art pass.

This is a source and serialized settings audit. Recheck the working tree before implementing. Other changes are in progress, particularly boss stun and Adventure. Record the test build, theme, scene overrides and settings first. Do not overwrite the trailer build. Do one section per reviewable change. The numbers labeled trial are proposals.

## Current progression

Source of truth for the values below is the PlayerLevel component in Assets/Scenes/2 Game Scene.unity and the named Resources assets. Some C# defaults and older comments differ. Code paths below are relative to Assets/Scripts unless otherwise stated.

| Investment | What changes | What to improve |
| --- | --- | --- |
| Max Health | +15 cap and +5% candy healing per point before other modifiers | Show HP gained on the next purchase, including the effect of a high current HP total. |
| Toughness | 4% damage and push reduction per point before caps and rounding. Guard gets +2 capacity per effective point. | Preview the actual rounded result and shield strength. Small hits have a minimum. |
| Weapon Efficiency | Damage and 5% lower wear per point. Impact tiers 1/4/7, Weapon Master at 10. | Show a weapon hitting a book into a bug. Direct strikes unlock blasts only at mastery. |
| Fist Size | Damage, reach and flying fist size. Jab 1, Swing 3, Uppercut 5, Swollen Hand 6, Double Punch 10. | Label as Fist Power in UI only if useful. Separate moves granted by gear from permanent purchases. |
| Throw Power | +3% throw and +3.5% pull per point before limits. Hard-throw requirement falls. Explosive Objects 1/4/7, Bomber Man at 10. | Let players test a short toss. Distinguish an ordinary impact, first blast and delayed second blast. |
| Move Speed | +2% per point before other effects | Show the actual walk speed change. Preserve comfort options and avoid forced acceleration. |
| Explosive Fist | Bonus punch blasts and faster flying punches | Show the cooldown benefit. Check stacked blasts with Elon and Hot Hands. |
| Strong Grip | Bonus held damage +1/+1/+2 and reduced blocking wear 20/30/40% | Rank 2 adds no damage. Show wear reduction explicitly before spending. |
| Extra Revive | +1 lucky coin and +50 HP cap per point | Call it a coin, not a guaranteed resurrection. A clover heals 50% of cap, all skulls end the run. |

The scene gives two normal points per level, ten per normal stat maximum. From zero, levels 5, 10, 20 and 21 cost 350, 2,080, 13,270 and 15,280 cumulative EXP. The level cap gives 42 regular points before gifts against 60 possible. Bonus points arrive at 10, 20 and 21. Preserve the saved Stat order, retired BonusMaxHealth slot, Triple internal ID and existing unlock keys. Cooking rewards, extra coins and boss-seed health can grant progress outside ordinary leveling. Keep these separate in previews and migration tests.

## P0 • Fix power interactions first

1. **Reward deliberate guarding.** In Assets/PlayMaker Custom Actions/Math/FloatSubtractRandom.cs the player damage path currently resolves reduction, rounding, Bubble, GuardShield, KnightArmor, HP. Trial order is reduction, GuardShield, Bubble on positive overflow, armor, HP. With ten guard and Bubble ready, an eight-point hit should leave two guard and Bubble. The next five-point hit breaks guard, Bubble absorbs the remaining three, armor and HP are unchanged. Confirm a failed guard still allows Bubble. Preserve minimum damage, damage share consumption, invulnerability and existing damage events. Audit poison, falls and scripted health assignments separately. Do not make Bubble absorb bypass damage by accident.
2. **Keep two earned powers usable together.** Adventure/RunPowers.cs Chill sets Struck.restUntil through the freeze plus the target's five-second cooldown. Shove checks that same value. Separate frozenUntil from nextFreezeAt. Block Shove only while immobilized, then honor normal stun protection. For the existing 1.4 s freeze, hits at 0.5 s should not displace the target. An otherwise eligible hit at 2 s can shove but cannot freeze again. At 6.4 s the next combo can start. Use the real capped freeze duration, not a second timer with a different length. Keep boss exclusions. Verify freeze counts valid hits rather than redundant contacts from one swing. Replace the whole-table clear above 24 entries with pruning of expired/dead entries so an active cooldown cannot disappear during a swarm.
3. **Avoid accidental cooldown resets.** AdventureRun.AddPower raises Reloaded. RunPowers.Again clears target tracking and makes an owned Bubble ready, including when another candy was selected. Separate adding a power from restoring a run. Give a newly acquired Bubble its first charge once. Buying a different power must not refill it. Decide explicitly whether an actual resume refreshes Bubble. Preserve the existing resume policy for the initial patch. Test collecting a second power five seconds after Bubble pops.
4. **Keep earned magic through a voluntary break.** Combat/SeedPower.cs counts PlayerInventory.Added, clears on single-scene loads and has no saved counter. Save/RunSeedPieces restores stage flags and tree pieces separately. This was intentional previously. Proposed change for approval before save-schema work: persist collected magic in the same Adventure checkpoint snapshot. Keep across successful Clover revives and ordinary slot resume. Clear on real new run, game over, Re-Dream and reset. Never derive it from currently held pieces, tree HP or the final bonus seed. Spending pieces must not reduce magic. Existing saves without this field should keep the previous fallback and load safely. Restore silently, without granting duplicate pieces or pickup FX. Test four collected pieces, save, exit process, load, compare beam and shape with uninterrupted play. Verify zero after game over and no leakage between slots. Keep ordinary candy stats and timed buffs on their current rules unless separately approved.

## P1 • Make the existing moves more satisfying

### Three ways to play, changeable during the run

| Approach | Example combination | Player payoff |
| --- | --- | --- |
| Boxer | Boxing gloves, Hot Hands, Chain Zap, Bubble | A committed punch sparks into the crowd. A raised guard protects the backup Bubble. |
| Thrower | Throwing gloves, Explosive Objects, Big Shove, Candy Magnet | Grab a loose book or snowball, clear space, recover without walking across the room. |
| Armed Knight | Soldier gloves, Impact, Deep Freeze, Sweet Heart | Freeze one bug and bat a nearby box into it. Weapon durability supports longer exchanges. |

These are examples using existing mechanics. Do not introduce classes or guarantee a combination. Preserve the Knight's random nonrepeating glove pickup. If missed, let the Knight visibly offer it once at the next safe transition, using the same rolled pair and no modal. Check Gloves.CanPunch before presenting an immediately usable punch. Keep boxing loan/return rules.

### Six Adventure magic candies

After rooms 1–3 CandyChoice offers three unowned options using a seeded draw and stores the offer. Keep the three selections and existing IDs. Use distinct color plus symbol and one line of useful copy. All six currently share the same card color. Keep controller input, two-hand pickup feedback and short hand previews. Show acquired icons on the existing wrist or pause UI only while inspected. Use existing notifications instead of another screen.

| Power | Current tuning | Trial card text or feedback |
| --- | --- | --- |
| Chain Zap | Nearest other bug inside 3 m, 1 configured damage, 0.7 s cooldown | “Spark hits one nearby bug.” Confirm that striking the giant can chain to a minion. Never recurse. |
| Deep Freeze | 3 quick hits, 1.6 s between qualifying hits, 1.4 s freeze, 5 s recovery | “Hit a bug 3 times quickly to freeze it.” Two frost marks before the freeze. |
| Big Shove | 1.8× distance, maximum 3 m | “Knock small bugs farther away.” Verify it does not overwrite a stronger existing knockback. |
| Bubble | Blocks one qualifying hit and regrows in 25 s | “Blocks a hit. Recharges in 25s.” A small returning pip on the wrist. |
| Candy Magnet | 2.2 m, speed 3, up to 6 at once | “Pull nearby sweets to you.” Keep hands, held items and debris excluded. Avoid face obstruction. |
| Sweet Heart | 1.5× candy healing before final modifiers | “Candy heals 50% more.” Show actual HP restored after overheal adjustments. |

Freeze and Shove exclude bosses. Chain needs another target. Before a final encounter, their value is mainly against adds. Trial one utility/defense option and one attack option whenever both pools are available, with a seeded wildcard. Never replace a saved unresolved choice or duplicate an owned ID. Measure selection rates before changing the draw. Test the case where only one category remains.

### Lower exertion without raising every damage number

- Combat/HotHands.cs and the scene currently require seven qualifying hits at 2.5 m/s within three seconds, counted across both hands. Hot lasts three seconds and hits can refresh it. Trial five hits in 3.5 s with the same speed and duration. Show heat building on the existing glove tint, preserve single-punch deduplication and test sustained uptime. No forced left/right alternation. If five is always on, try six before lowering damage. Do not increase arm speed requirements.
- Combat/FistBump.cs uses two deliberate open-and-bump gestures. Preserve that shortcut. Offer the same level-up view via an optional seated-friendly pause action only if no equivalent already exists. No extra prompt after fights. Respect menus already open, pause state and pending choices.
- Combat/GuardShield.cs uses a two-fist pose for 0.35 s, strength 10 plus Toughness. Keep it distinct from a fist bump. Confirm it works when the hands are already up and that a broken guard requires a fresh pose. Test with and without gloves.
- Combat/FairyHand, FairyShape and FairyBeam. Grip-only drawing and punch launch, two empty trigger-only hands near each other to charge, release both to fire. The single-palm charge option is OFF. Keep the beam a secret. At six Seed Power the configured full-charge beam changes from 15 to 21 m, 3 to 4.5 s and 1 to 4 raw damage per 0.2 s tick. Let the existing rings communicate charge. Test brief tracking loss, asymmetric releases and arm-swing walking. Avoid adding another mandatory gesture.
- Weapons/BlastSkills, WeaponSkills and Grenade. Base hard throw is 3.5 m/s before scaling. Bomber Man has a lower toss threshold and second blast after 0.5 s. Verify seated book/box/snowball throws, small tosses and dropping an object at the feet. Preserve special grenade behavior and the configured blast budget. One physical impact should not inadvertently trigger duplicate copies of the same blast.

## P2 • Gear, rewards and progression

- Level/PlayerLevel already computes the next threshold. Reuse it in LevelUpMenu. Show owned points, glove contribution and the next action, e.g. “Throw Power 1 + 3 gloves → Explosive II this run.” Use real ApplyUnlocks rules including Boxing's forced moves. Armor and normal candy points contribute to effective values but do not grant move unlocks. Candy, gloves and armor share a ten-point temporary stat cap. If capped, flash the actual benefit received instead of promising a full increase.
- Normal candies map 1 Health, 2 Weapon, 4 Move, 5 Toughness, 7 Throw and 8 Fist. Distinguish these small stat gains from the six named magic candies. Current regular candy gains taper after five points. Verify a full-health pickup still explains its stat gain.
- Armor pieces give Helmet 15 armor and +2 Toughness, Chest 25 and +2 Health stat, Bracers 15 and +2 Fist, Boots 15 and +2 Move. Reuse current armor HUD. Check armor/health behavior on break and resume. Keep armor separate from Guard and Bubble.
- Timed effects in Level/PlayerBuffs include Elon punch reach/damage/blast, Bone toughness, Green height and fist range, Bus speed and Candy Helmet auto-eat. The shared High state raises incoming damage and healing to 1.5× and normally slows movement to 70%. Bus overrides the walk penalty. Expired boong bonuses can leave 15% effects until death, including a revived death. Communicate risk before use. Test a comfort option to suppress Green's 0.5 m viewpoint lift while preserving offensive benefits. Avoid stacking automatic camera motion.
- Check triggered hammer growth, two-hand damage versus wear, legendary sword wave and shield interception, magic bow draw, gun overheat and thrown grenades. Prefer short existing sound or glow cues over numeric UI. Verify the effects on the equipped prefab before presenting them as unlocked.
- The long gap between bonus levels 10 and 20 deserves measurement. Collect time to first bonus and median level at first boss. Trial 10/15/21 only if the second choice arrives too late. Migrate already earned and spent points without duplicate grants. No retuning the EXP curve in the initial patch.
- Boss Win Power adds 20% HP, 15% push and 10% size per win up to five wins. At cap that is 2× base HP before other modifiers. Track time and exertion for a throw build and a punch build on fresh and returning slots before increasing difficulty. Respect the stun guard and nearby snowball supply changes.
- SpecialStageStats suppresses normal level effects in participating stages. RunPowers also sleeps in practice and special stages. Timed bonuses and lucky coins have separate rules. Show one unobtrusive dimmed indicator on the existing panel. Confirm effects return after win, loss, restart, gate loan, Free Play exit and scene reload. Preserve leaderboard fairness.

## Completion criteria

Run a repeatable check with fixed offers and a throwaway save. Test the three example approaches, no gloves, old slots, new slot, checkpoint resume, successful revive, final death, gates and one special stage. Include both themes. Compare a standing and seated headset session. Record time to first meaningful unlock, ability activations, accidental inputs, Hot Hands uptime, boss duration, player effort 1–5 and frame time against baseline. Use development-only counters and existing effects. Avoid per-frame allocations or new physics searches for feedback. Report tested paths, untouched paths and rollback settings. No claims of headset verification based only on automation.

# 429 | Knight's Arsenal - first balance pass

For Claude Code. Scope Gate 1 range.arsenal only. Compare against 429-Knights-Arsenal-for-GPT.md. These are tuning proposals, not measurements. Preserve current work. Do not touch Adventure weapon behaviour, Archery, Hammer, slot unlocks, achievements, coin rates or the other gates. Use the existing two slime models and existing sounds. Remain stationary, front-facing and harmless. No camera effects, damage, extra haptics or text overlays.

## Why this pass

A steady bot scored 625 with sword alone and 630 with both, one round each. That is a warning, not an estimate of relative power. Shield-only got three pops. A sword wave can remove an incoming ball and continue into a group (Meets). Cutting a thrower before release can also prevent a shot. Don't punish either skill. Give the shield a clearer payoff.

## 1. Let players see the return

- In FieldArsenalGame.Lent, configure only the borrowed shield instance. Trial a roughly 0.50 x 0.61 m plate at rest (65 percent linear). Limit grown plate to roughly 0.72 x 0.88 m (1.45 times the new base). Keep the clover, handle, attach point, palm size and original wrist angle. Scale the plate artwork and collision together about the grip. Check LegendaryGear.Plate still selects the correct box. If a combined mesh prevents preserving the handle, use a dedicated Arsenal variant. Don't fight XR grab scale every frame or edit the shared asset. Keep current growth duration.
- Check identical grip and hit locations left/right, seated/standing and after a respawn. Verify a relaxed chest-level block works and an edge-on or low shield misses. Measure from each eye. The player must still see the thrower's face and the approach above the rim without craning. If still blind, try lowering the plate relative to the grip by 5 cm before adding transparency.
- Guard currently uses plate center velocity for bash. Test holding perfectly still and triggering growth. If it causes a bash, measure forward velocity at the tracked hand or grip instead, ignoring scale and rotation. No free bash from spawning, grabbing or expanding.

## 2. Alternate cutting and returning

Keep 60 s. Change the Arsenal-specific settings in Assets/Resources/Winter Range Settings.asset and the scheduling in Assets/Scripts/Adventure/FieldArsenalGame.cs. Leave shared defaults alone.

- 0-8 s: one row, then a tower. Reset lots, sameKind and lastTower on Began so practice and rematches cannot skip this opening.
- 8-40 s: start the first thrower at 8 s instead of 20. Trial ballGap 0.9 s instead of 2.2, swellSeconds 1.2 and flight 2.1 unchanged. First throw alone, then three thrower rows, then alternate single and row. Aim for five normal releases if left alone. Measure releases, not spawn attempts. Groups currently waits for Front and starts the gap after Back exits. Allow a thrower when Front is empty, choose a clear side, and keep the next front group from covering it. During the final 0.8 s of an incoming throw defer NEW front spawns, then resume. Never despawn a live target to force a block.
- 40-60 s: keep giant and flyer. Before the giant's first throw, flash the trigger on a tiny controller glyph beside the giant and pulse a big shield/sword silhouette once. Keep all cues in world space. Preserve the option to defeat the giant before release. No second ball while the first is active. Do not start a throw too late to resolve.
- Teach without a menu. At the first row throw, a small gold shield next to the thrower nudges forward twice with short chevrons. The row leans in. On a successful bash use the current faster return and stagger the three existing pop sounds by about 60 ms, without delaying score or adding buzzes. Stop showing the cue after success. Mirror for actual shield hand. If players don't discover the push after two rows, try a ghosted shield motion in practice.
- Test if a shield-only player can enter the timed round unassisted from practice. If not, permit a deliberate shield tap on the same start ring. Keep accidental starts impossible. Verify through the actual gate, not a bot shortcut.

## 3. Pay off the bash, keep medals honest

- Knock currently pays 25 for the thrower and 10 or 15 for a neighbour. A clean three-small-slime bash totals 50 or 55 depending on hit order, not 75. A regular three-cut pays 40. In Knock pay 25 for each distinct small slime actually hit by a bashed return, including the thrower. Preserve giant and flyer rules, ordinary blocks and sword scoring. Use Ball.Hit and the existing Kill path. No extra medal credit or double payouts. Verify 25 / 50 / 75 on one, two, three small hits in either order. A missed ball still costs nothing.
- Keep bashSpeed 1 m/s initially. If short deliberate pushes repeatedly fail in headset, try 0.8 after the stationary guard test. Keep shields optional. A row bash should feel easier on the arm than three cuts.
- Keep Bronze/Silver/Gold at 10/20/32 actual pops for now. Five normal releases including three rows allow 11 pops with good bashes before the giant. This is a test target, not guaranteed by the timers. Aim for Bronze with one shield, Gold possible with sword alone, highest points for skilled mixed play. If fewer than three rows are routinely available, fix scheduling before lowering medals or adding a currency bonus.

## Validate and report

Use at least 10 matched seeds per loadout with the same reaction delay and error settings. Compare sword only, shield only, both with passive guard and both with deliberate bashes. Log actual throws, prevented throws, bash opportunities, successful returns, multi-pops, score, medals, peak active count and frame spikes. Confirm one ball at a time, no stuck groups, no duplicate rewards after restart, no free score in practice, no slots leaking. Repeat the existing lock, coin and grip checks and both seasonal skins. Smoke-test leaving hands full. Separate bot results from headset feedback.

In headset try one blind first round, one shield-only and one mixed. Record whether the player sees the giant, discovers bash and growth unaided, earns Bronze shield-only and wants another round without arm fatigue. Don't call it VR verified before this.

## Later, only if the first pass works

Try a split pair (two slimes at the same height with a clear center gap inside one blade span), a tall duo (short downward cut), then a three-step diagonal staircase (test assisted diagonal aim first). Rotate one of these into the middle phase per replay. Skip compulsory shield enemies, longer rounds, new shops, combo meters and punishments. Keep the current unlock and one-minute promise.

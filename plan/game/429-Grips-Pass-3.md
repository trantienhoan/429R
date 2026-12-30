# 429 | Pass 3 — Keep the weapon steady when hands change

Work in `K:\Repository\429R`. Save this note under `plan\game`. Read the Pass 2 report and delta first. Record the current revision and working changes. Keep existing work intact. Use disposable saves. Split the fixes below so each can be reverted separately.

## 1. Fix the handover first

Pass 2 found these jumps when the primary hand released after the other hand moved 80 mm sideways. The steering while both hands hold is intentional.

| Item | Displacement | Turn |
|---|---:|---:|
| Legendary Knight Sword | 282 mm | 30° |
| Wooden shield | 220 mm | 0° |
| Frying pan | 174 mm | 26° |
| Bat and wooden sword controls | 0 mm | 0° |

1. Reproduce in both hand orders. Record which point the earlier test measured. Trace select exit, hand promotion, dynamic attach, grab transformers, custom scripts and PlayMaker callbacks. Sample weapon root, tip, surviving grip and controller before release, on release, through the next five physics steps and at 0.5 s. Check for a later snap.
2. Identify the first system that changes the target pose. Reuse the working bat or wooden sword path if it fits. Otherwise opt in only affected items. At transfer preserve the current weapon pose relative to the remaining controller. In a unit-scale pose frame the offset is inverse(remaining controller) × weapon world pose. Use that offset once in the active grab solver. Keep it for the hold when valid. Check grip placement and reach throughout. Clear on final drop, disable, pooling or fresh grab.
3. Keep physics, hitboxes and visible weapon together. Avoid synthetic throw speed, damage or sword air slashes from a grip change. Keep real swings responsive. Preserve close-only legendary sword, two-hand steering, shield blocking and bash. Avoid global XR or smoothing changes.
4. Proposed target with stationary surviving hand is ≤10 mm and ≤2° unintended change at the grip and root over the transfer, with no delayed correction or tip strike. Repeat five times per hand order, then release during a swing, release secondary first, drop both, regrab and swap repeatedly. Log peak deltas and any damage events. Compare moving tests against controller motion. Keep controls unchanged.

## 2. Close two interaction gaps

- **Infinity Hammer** — Reproduce exiting range and tower while holding one or both hammers and while a throw is airborne. Stop spawning first. Cancel pending replacements, end selections safely, return only session-owned objects to their pool or existing disposal path. Handle repeated exit, restart and gate change. Check three cycles per mode with grab held. Expect no orphan, duplicate, delayed hit, stuck hand or missing next hammer. Retain current thick handle and throw path.
- **Legendary shield** — Test existing far pull with either hand, cancel midway, then complete, drop and regrab. Watch for the earlier flying glove bug. Only if reproduced, reuse the controller-distance guard from Pass 2. Keep glove near controller until pickup and verify normal block, bash and release. Do not add far grab to the sword.

## 3. Art and grip decisions

| Item | Direction | Acceptance |
|---|---|---|
| Skull gun | Slim only the grasp section below the jaw. Keep chunky skull, flared base, muzzle and original firing axis. Preserve pivot and sockets. | Fingers visible curling around the far side in both hands. Compare against current 44 mm burial and the sword's roughly 20 mm reference. Verify jaw clearance and same shot path. |
| Tool hammer | Use the slim trial on a reversible test variant. Carry the green wrap across the grip and bevel both transitions. | Fist centered, thick ends retained, no abrupt pinch. |
| Broom | Use the trial with a gentler taper into the wooden shaft. Keep the head and gold bands. | Shaft reads as continuous from the side. |
| Metal work chair | Keep normal free pickup. Trial visual hand alignment only near real rails when reachable. Leave other contact points free. | No snap across the seat or through open space. Both hands can lift, transfer, strike and throw. Skip if the existing system cannot do this locally. |

Use existing materials and low-poly shapes. Keep mass, colliders, hit behavior, object names and attachment data stable for cosmetic edits. Capture both hands from first-person and side views. Check released props too. Leave the other free-grab items alone. Track pumpkin bag and bat candle holder as lower priority only.

## 4. Short headset check before changing defaults

Use the existing Tools > 429 Game > Weapons > Grip Trials controls. Confirm the selected test mode reaches the headset session. Keep trial settings out of release assets. Record device, hand, build and the player's first impression before showing measurements.

- 2 min — Swap sword, shield and pan both ways. Try a fast cut and a block. Watch for a jump, accidental damage or a hand pulling away.
- 2 min — Draw the bow fully with each hand, then swing the bat. Keep Pass 2 bow geometry, arrow offset and melee C reach. Log persistent aim bias separately.
- 2 min — Inspect gun, hammer and broom close up. Check chair pickup at a rail and seat. Try the furthest Whack holes seated.
- 3 min — Compare Bus and Elon car at 3 and 6 m, current versus Shoots Straight, alternating order and hands. Use natural pointing, then sight along the model. Record sideways miss separately from drop and ask which feels natural. Straight is the leading candidate because the current shot is about 1.6 m sideways at 6 m relative to hand forward. Keep defaults pending headset evidence.

## 5. Preserve completed work and report back

Keep the intro's +7% lower snowball. Compare idle and attack contact only if affected. Preserve Fairy rescue at 85% chance, 85% max HP and +35% attack for seven active seconds after control returns. Preserve small-hit carry, pause, expiry and clover rules. Regression check 20 eligible one-point hits within the buff deal 27, versus 20 outside it. No new gameplay tuning.

Run available Unity checks and compile PC and Quest targets. Distinguish compilation, actual builds, Editor tests and headset results. If no headset is connected, finish the automated work and mark feel tests pending. Save `plan\game\429-Grips-Pass-3-for-GPT.md` with before/after measurements, affected files, remaining issues, rollback switches and a small evidence ZIP. Include a short handover recording or sequential frames, both-hand grip comparisons and hammer cleanup counts. Keep each unverified change reversible.

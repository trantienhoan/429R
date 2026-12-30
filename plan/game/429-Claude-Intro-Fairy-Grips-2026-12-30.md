# 429 | Claude Code implementation and evidence request
30 December 2026

Work directly in K:\Repository\429R. Save this note in plan/game. Read project instructions, CLAUDE.md, plan/game/INDEX.md, the latest playtest progress and the bow handoff if present. Confirm the Unity project root, branch, current edits and source of truth first. Preserve concurrent work. No previous ZIP or helper is required.

The owner authorizes implementation and Editor testing of the three tasks below. New values supersede all older Fairy tuning. Capture a baseline before editing. If work is already complete, verify it rather than duplicating it. Use disposable saves. Do not publish, make a player build or alter unrelated balance. The owner handles builds and headset testing. Check compilation and test after each section. If Unity is busy, continue independent work and record any checks still pending.

## Fairy first
- In Edit Mode inspect and update Assets/Resources/Fairy Last Chance.asset manually. Confirm chance and healthShare are both 0.85. Update defaults, generators and tests that restore old values. Check actual HP after the revive animation. Recover to 85% of current maximum, rounded with the existing rule.
- Preserve the rescued-slot requirement, terminal death after coins, one chance per final encounter, two seconds safe and one second boss recoil. In Assets/PlayMaker Custom Actions/Player/ReviveActions.cs trace TryRevive through PlayerRevive and RevivePlayer. Mark a successful Fairy rescue only, never ordinary coin success. Consume that mark once when input returns. Do not wait for immunity to end. No buff on a failed roll or boss victory.
- If there is no common timed modifier, implement a small encounter-owned timed modifier, initially inactive, with a one-shot activation guard and an explicit cancel method. Call OnFairyControlReturned(now) at the event above. Use the same scaled gameplay clock for MultiplierAt(now), frozen during pause. Multiply outgoing player attack damage once by this value before final rounding and after normal stats. Apply at damage resolution, including melee, fists, throws, arrows, air slash, shield bash and player skills. Trace PlayMaker damage too. Prevent double scaling of derived blasts, damage over time and pooled projectiles. Never change enemy damage, attack speed, healing, permanent stats or saves. Cancel on subsequent death, exit, slot change or victory. Discard the instance at encounter end. No new tip.
- Test max 600 gives 510 HP. Base 100 gives 135 at control return and 6.99 s, 100 at 7.00 s. Pause midway, test stacked upgrades, clover only, repeated callbacks and quitting. Test roll inputs just below and above 0.85 using a disposable slot. Do not ship forced success.

## Intro snowman
- Trace the opening cutscene to the actual Christmas instance and active animation. Inspect both legs at planted keyframes from floor level and headset height. Measure the lowest visible vertices against rooftop contact points, not the collider or the bottom of an effect. Distinguish animated lift from persistent clearance.
- Begin with 5% uniform growth on each lower snowball visual only. For a centered sphere of radius r and measured positive gap g, a fixed-center factor is 1 + g/r. Aim for contact within 5 mm. If more than 8% is needed, use a small local downward visual offset for the remainder after checking the pivot. Apply via intro variant or visual child so animated scales cannot overwrite it. Do not multiply scale each frame. Never scale the parent rig, collider or battle boss. Restore pooled instances. Verify landing, idle, turn, exit and Halloween. Supply before/after same-camera stills and measured gap.

## All grabbable weapons
- Use an existing audit or create a read-only Unity Editor scan. Use AssetDatabase.FindAssets for all prefabs, include inherited and inactive XRGrabInteractable components, log missing scripts, primary/secondary transforms, local pose relative to grab root, scale, dynamic flags and variants to plan/game/429-grips.tsv. Rows include diagnostics, ordinary props and nested duplicates. Resolve load errors. Review every weapon, including unflagged transforms. Inspect scene overrides, dynamic/secondary attach, custom hand parenting, PlayMaker actions, runtime-spawned and pooled gate weapons separately. A missing explicit anchor may be intentional.
- Start with legendary sword and shield. Close grab only on legendary sword. Align the palm around the grip behind the guard. Shield hand belongs behind its handle, face outward and clear of forearm. Check muzzle alignment on guns, head clearance on hammers, handles on bat/pan/cane, long grips on broom, and left/right variants. Preserve the bow rest, handed release offset and arrow length unless a measured fault warrants a separate fix.
- For each item capture left/right neutral pose, strike or aim, trigger, hand swap, drop and regrab. Overlay the active interactor attach and handle in Scene view. Record grip error in mm and direction error in degrees against the intended handle axis. Investigate offsets over 10 mm or 5 degrees as trial thresholds. For intended fixed grips correct the local attach child only. Preserve free grabs on throwable objects. Never globally rotate controllers or bulk overwrite every anchor. Check shared base and variant overrides before editing.
- Return one row per reachable weapon and mode with source path, runtime pose owner, observed problem, before/after transforms, both hands and remaining headset checks. Keep project edits isolated from ongoing work.

## Required handoff back to GPT

Write K:\Repository\429R\plan\game\429-Intro-Fairy-Grips-for-GPT.md and the inventory plan/game/429-grips.tsv. Save supporting images beside the report in a folder named 429-Intro-Fairy-Grips-Evidence. Use relative links. Include a compact summary directly in the report so it can be reviewed on another PC without opening the links.

1. State branch, tested revision plus working changes, Unity version, actual tests run, failed tests and unresolved dependencies. Separate source inspection, automated Editor checks and human headset observations. Never infer headset comfort from a bot.
2. Intro table with observed cause, actual object path, affected frames, left and right gap in mm before and after, final scales and offsets. Show matching camera frames. Verify the combat boss still uses its original scale.
3. Fairy table with chance, restored HP and duration observed, damage by source before/during/after, timed boundary, coin-only control, cleanup and pause tests. Include the actual damage entry points and any uncovered attacks.
4. Weapon coverage totals and a row per weapon/mode. Distinguish confirmed fixes, intentional free grips, missing or untested paths and subjective poses awaiting headset review. Include labelled before/after views for changed grips and the three most questionable poses. Do not apply guessed offsets to ambiguous grips.
5. List files changed, rollback scope, remaining risks and up to five short owner headset checks. Flag any decision that needs GPT or the owner. Keep surprises out of public materials.

Stop after reporting this pass. Leave further tuning, redesign and optional improvements for review of the evidence.

## Older candidate list
This is a December 25 path snapshot, not verified live inventory. Filter out projectiles, visual proxies and effects. Add newer weapons from the live scan.
- Assets/Prefabs/Bonus/Slime_Field/Range_Hammer.prefab
- Assets/Prefabs/Bonus/Slime_Field/Range_Hammer_Outline.prefab
- Assets/Prefabs/Bonus/Whack/Whack_Hammer.prefab
- Assets/Prefabs/Items/Pie_Knight_Shield_On_Hand.prefab
- Assets/Prefabs/Items/Pie_Knight_Sword_On_Hand.prefab
- Assets/Prefabs/Weapon/Boong_Gun.prefab
- Assets/Prefabs/Weapon/Boong_Skull_Bullet.prefab
- Assets/Prefabs/Weapon/Bus_Boong.prefab
- Assets/Prefabs/Weapon/Bus_Boong_Bullet.prefab
- Assets/Prefabs/Weapon/Elon_Boong.prefab
- Assets/Prefabs/Weapon/Elon_Bullet.prefab
- Assets/Prefabs/Weapon/Flip_Flop2_L.prefab
- Assets/Prefabs/Weapon/Flip_Flop2_R.prefab
- Assets/Prefabs/Weapon/Flip_Flop_L.prefab
- Assets/Prefabs/Weapon/Flip_Flop_R.prefab
- Assets/Prefabs/Weapon/Hammer_Boong 2ND.prefab
- Assets/Prefabs/Weapon/Hammer_Boong.prefab
- Assets/Prefabs/Weapon/Hammer_Boong_Bone.prefab
- Assets/Prefabs/Weapon/Hammer_Broom.prefab
- Assets/Prefabs/Weapon/Hammer_Pillow.prefab
- Assets/Prefabs/Weapon/Hammer_Tool.prefab
- Assets/Prefabs/Weapon/Light_Arrow.prefab
- Assets/Prefabs/Weapon/Light_Arrow_Hit.prefab
- Assets/Prefabs/Weapon/Magic_Bow.prefab
- Assets/Prefabs/Weapon/Weapon_Baseball_Bat.prefab
- Assets/Prefabs/Weapon/Weapon_Candy_Cane.prefab
- Assets/Prefabs/Weapon/Weapon_Frying_Pan.prefab
- Assets/Prefabs/Weapon/Weapon_Wooden_Shield.prefab
- Assets/Prefabs/Weapon/Weapon_Wooden_Sword.prefab

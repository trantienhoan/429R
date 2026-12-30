# 429 | Bow grip and arrow handoff
28 December 2026 | Code and prefabs changed by Codex. Remaining work is headset validation.

The owner corrected the request after sending the archer photo. Shoot above the gripping hand, past the side of the riser. The earlier proposal to put the hand 22-27 cm down the limb and shoot through the gem is superseded. Do not reapply it. Leave concurrent edits intact.

## Current implementation

- Assets/Prefabs/Weapon/Magic_Bow.prefab has fixed XR Attach at Y -0.060 m, rest and idle string at +0.070 m. Height difference 13 cm. String Z stays -0.15. The nocked mesh uses Z scale 1.2 with growth 0.8 to 1.0. The tip particle inherits that scale.
- Assets/Scripts/Weapons/MagicBow.cs sets a contact offset at string pickup. Right hand draws on the left of the riser, left hand draws on the right. The base rest transform stays centred. Do not also offset the prefab. At runtime inspect the rest position plus transform.right times signed 0.046 m. The nock and aim used for the drawn shaft also drive release. Keep the tail pivot. Speed, max draw, charge and damage stay unchanged.
- Assets/Prefabs/Weapon/Light_Arrow.prefab uses the same New_Weapons mesh. Only Body scales along Z. The mesh runs from -0.032 to +0.800 m before scaling. Full length is now 0.9984 m. Collider centre Z 0.91, radius 0.045, trail 0.48, sparkles 0.288. Do not scale the projectile root again.
- Assets/Scripts/Weapons/Editor/MagicBowModelMenu.cs retains the revised grip and rest if consulted. Do not rerun the legacy setup or model swap menus. The active prefabs use New_Weapons.fbx.
- World Archery coaching reference [arrow rest placement](https://extranet.worldarchery.sport/documents/index.php/documents/?doc=4658#page=43). Numeric offsets are game-specific starting points for the stylized mesh.

## Verify in play before further edits

1. In Gate 1 Archery and The Last Tower grab with each hand. Inspect from both the headset and a side camera. Check the hand wraps the handle, string stays easy to take, and the shaft clears the glove and gem. Check straight and canted shots.
2. Hold partial, full and Fairy-charged draws. Confirm the glow stays on the tip, the hand and bow stay steady, and the projectile follows the preview. Test short cancelled draws, hand swaps, dropping the bow and rapid pooled reuse.
3. Test near targets, distant targets and a slime beside cover. Check single scoring and no self-hit. Record lateral error left versus right. If shots feel biased, inspect the tracked draw pose and the existing aim clamp before changing lateral clearance. Do not add aim assist or alter unrelated weapons.
4. Runtime and Editor C# compilation passed. Headset fit and collisions remain unverified. Record findings here before a further tuning pass.

## Findings, 29 December 2026 (Editor only, no headset)

Checked by a script in Play, in Archery and in The Last Tower. Nothing about the bow was changed.

**Good**
- Each hand, straight and tilted 30 degrees: the hand sits on the grip (0 mm off) and the bow doesn't move while the string is drawn.
- The shaft goes by the left of the riser with the bow in the left hand and by the right in the right hand, 4.6 cm from the middle. In the pictures it lies just above the gem.
- The arrow is 0.96 m long at full draw and stands 25 cm out in front of the bow.
- The arrow leaves exactly along the drawn shaft (0.00 degrees off, 0 mm from the nock): 32.6 m/s at half draw, 50 m/s at full.
- The glow stays on the tip (0 mm off), also fully charged. A charged arrow does three times the damage and flies straight. The next one starts from nothing.
- A short pull (under a tenth) shoots nothing. A bow let go with the string drawn shoots nothing and leaves no arrow on it (four drops, changing hands).
- 48 quick shots with 9 arrows used again and again: 48 hits, each once, nothing left over from the flight before.
- A target behind the edge of a wall: passing by 6 cm it hits the target, by 2 cm the wall. Same on both sides.
- Live slimes in Archery: 32 of 40 hit at 2.5 to 6 m and 10 of 12 further off, none counted twice. In the tower 8 of 9.

**To look at in the headset, before anyone tunes it**
- **Sideways error.** A hand that pulls straight back from the bow shoots a little to the side, the same amount for both hands: 5.8 degrees at half draw, 3.5 at full (left hand to the left, right hand to the right). At 10 m that is about 60 cm. The arrow still goes exactly where the shaft points, so a player who looks along the shaft corrects it without thinking. Only a headset can say if it feels wrong. Don't add aim assist for it.
- **Very near targets: fixed later that day,** see below.
- How the glove looks round the handle, and whether the shaft clears it, could not be seen: without a headset the gloves don't follow the test's hands.

## The hand on the grip, 30 December 2026 (Editor only, no headset)

From [GPT's second grip plan](429-Grips-Fairy-Pass-2.md), numbers in the [results](429-Grips-Fairy-Pass-2-for-GPT.md), part 2. The glove that is seen was 79 mm behind the grip. Now it is drawn on the grip under the gem, in both hands (0 mm). Only the drawn glove moves: bow, attach point, string, offset, rest, arrow and aim are the same (0.00 mm, 0.00 degrees). The shaft clears the hand by 87 to 88 mm, measured to its middle. Off: Tools > 429 Game > Weapons > Grip Trials > Hand On The Grip > Magic Bow.

## Picking it up, 30 December 2026 (Editor only, no headset)

From [GPT's fourth grip plan](429-Grips-Pass-4.md), numbers in the [results](429-Grips-Pass-4-for-GPT.md), part 2. Taken from 15 to 38 cm away the bow hung in the air, 12 to 35 cm from the hand. From behind, at 15 to 22 cm, a squeeze took nothing. Now it comes into the hand from every distance up to 38 cm, 30 of 30.

- The prefab's far attach mode is Near, as on the shields. Off: Grip Trials > Comes All The Way In > Magic Bow.
- `MagicBow.cs`: the string can only be taken while the bow is held (`OnBowTaken`, `OnBowLetGo`). Before, a hand behind the bow found the string first.
- Attach, rest, string, offset, nock, aim, draw, speed and arrow are the same: 61 readings before and after.

## Near targets fixed, 29 December 2026 (Editor only, no headset)

From [GPT's review](429-Evening-Build-Review-2026-12-29.md), part 4. In Archery and the Adventure the arrow now checks the way from the string to its tip before it flies, as The Last Tower does. If something is there, the arrow starts a little further back on its own line, so the normal hit counts it, once. No aim assist. The bow's grip, the offset, the shaft's direction and the arrow's look are unchanged.

| | Before | Now |
|---|---|---|
| Right result in 36 cases: both hands, half and full draw, normal and charged, a target 10, 20, 30 and 50 cm in front of the grip and at 10 m, a wall in front of the target | 20 | **36** |

- Every hit counted once. A wall behind the player stops nothing. A reused arrow is visible and has its trail.
- 48 quick shots: 48 hits. Live slimes in Archery: 42 of 52, none counted twice.
- The Last Tower is as before, with its own check (8 of 8 slimes, same numbers). Its bow has the new check switched off.
- **Still open, only written down:** the sideways error of a straight pull, 5.8 degrees at half draw and 3.5 at full. See it in the headset first: five natural shots with each hand at one mark.
- Code: `LightArrow.InTheWay`, switch `MagicBow.NearHits`.

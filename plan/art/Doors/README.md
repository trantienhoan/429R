# 429 | Castle doors

Claude Code production brief • 26 December 2026 • Blender → Unity • Quest and PC VR

**Status 2026-12-26:** built and in the game, tested in the Unity Editor, not in a headset yet. What was built and measured: [progress note](../../../docs/429-castle-doors-progress.md).

Build the six main room doors and restyle the separate four-frame assembly. Preserve the adventure rules. Give each door a clue you can see from 3 m and a second clue you can discover by gently knocking. Ship the art independently of the optional new interactions.

![Six front elevations](Castle-Doors.png)

## 1. Match each design to the right object

The main scene is `Assets/Scenes/2 Game Scene.unity`. It references both kit bases under `Assets/Prefabs/Bases/`. Match by kit, set and exact leaf. Names can be misleading. Bedroom Secret_Door is the lucky shortcut. Chained_Door opens the actual hidden room.

| Sheet | Kit and set | Unity leaf → Blender mesh | Keep this outcome | Design and response to a light tap |
|---|---|---|---|---|
| 01 | Bedroom_Kit_Base / Mini, Storage | Secret_Door → BR_Kit_Door_Secret | Coin toss | Honey planks, green straps, horseshoe with two-sided coin, ring pull. Coin turns and rings. No chain. |
| 02 | Bedroom_Kit_Base / Big, north | Chained_Door → BR_Kit_Door_Chained | Bedroom secret room | Chestnut, twin leaf carvings, steel chain, brass padlock and warm hairline seams. Two muffled answering taps and a brief amber pulse. |
| 03 | Bedroom_Kit_Base / Big, west | Locked_Door → BR_Kit_Door_Locked | Exposed fall edge | Crooked W/C sign, crescent recess, small paper roll, rusty chain and low double chevron. A drip and hollow wind. Comedic flush on actual break. |
| 04 | Livingroom_Kit_Base / Living, south | Shortcut_Door → LR_Kit_Leaf_Horseshoe | Coin toss | Share 01 artwork and cue. The sheet shows the reverse face of the same coin. |
| 05 | Livingroom_Kit_Base / Living, east | Double_Door → LR_Kit_Leaf_Double | Living room secret room | Walnut double leaf, mirrored steel straps, twin rings, central leaf shield lock. Deep answering knocks and warm seam. Keep a single break event. |
| 06 | Livingroom_Kit_Base / Living, north | X_Door → LR_Kit_Leaf_X | Exposed fall edge | Cherry boards, near-black X, violet fracture, tilted padlock and paired down chevrons. Gust and receding pebble sound. |

Both Lucky doors must show both faces over time. Use the existing clover and skull art. Start edge-on or at the same neutral angle. A knock plays a deterministic ornamental flip. Do not pre-roll the outcome, spend coins, call TossCoin or imply that one room guarantees luck. Leave CLOVER → DOOR_SHORTCUT and SKULL → HurryPumpkinBoss to the current FSM.

Secret doors promise a hidden space only. Give the same response regardless of the eventual seed chest, candies or giant bug. Preserve the bedroom spider and living room cockroach. Keep SecretRoom's current darkness until entry and its teardown when combat starts. The bright furnished interior in the damage illustration is for composition only.

The two danger doors share a permanent **double downward chevron**. Repeat it on the fixed jamb near hand height so it survives the break. Contrast it with the surface. Keep the crooked W/C styling inside a square frame. After the break, a brief downward dust or pebble cue can reveal the drop. Breaking the door itself must never damage or shove the player. Keep FallEdge and FallOutOfWorld in charge of stepping over, health cost and return. No automatic kill, new teleport target, fake floor or extra collision barrier.

## 2. Establish the baseline before changing meshes

1. Read CLAUDE.md and docs/429-Story.md. Check working changes and Unity ownership. Preserve concurrent work. Record HEAD, scene, kit revisions and target. Work in copies of the authoring files. Keep backups outside Assets. Avoid global reimports and unrelated scene saves.
2. In a disposable test scene inspect all six instances, then verify actual adventure spawns. Save front, side, seated eye height and oblique screenshots. Record opening dimensions, pivot, local scale, renderer bounds, material slots, layer, collider and NavMesh settings, health maximum, Health and Damage FSMs, child paths, damage receiver, wobble, break events, fragment counts, lifetime, audio and rewards. Check for scene overrides.
3. Trace the original and generated geometry through Exports/Remodel/tools/bedroom_kit.py, livingroom_kit.py and their export scripts. Check the live .blend files and current edits before running any generator. The source scripts can reconstruct old leaves. Preserve hand edits. Confirm that the actual export includes each intended leaf and no unrelated kit changes.
4. Review Assets/Scripts/Rooms/Editor/BedroomKitSetupMenu.cs, LivingroomKitSetupMenu.cs and KitDoorFitMenu.cs. The builders copy legacy logic from old bases. Preserve that behavior and make visual assignments repeatable across a rebuild. RoomKit.cs owns room motion. SecretRoom.cs observes the door's active state. Never switch the gameplay root off to show damage.
5. Inspect Assets/PlayMaker Custom Actions/Player/TossCoin.cs, the two kit shortcuts and GAMESTAGES. Record both coin branches and room clearing. Check the actual fist contact path through EnemyHitDamage and the project's hand damage actions. Use current runtime values wherever an old setup comment disagrees.

## 3. Blender production

Start with 02 and 01 in the same room kit. Prove the chain, chain-free debris, coin and room trigger before duplicating work. Then complete 03, reuse the Lucky art for 04 and finish 05 and 06. Preserve the source mesh names above, import scale, local origin, forward axis, underside, existing UVs, skin weights and material order. Keep rectangular openings, the original hinge side and handedness, even where the art is mirrored. Do not mirror readable W/C text.

| Surface | Suggested sRGB |
|---|---|
| Honey / chestnut / walnut | #E9A353 / #A55830 / #60351F |
| Blue slate / iron shadow | #29384F / #171D2B |
| Brass / emerald | #F4BF52 / #126349 |
| Cherry / violet fracture | #801E25 / #8639D6 |
| Ivory / amber light | #FFF0C9 / #FFB649 |

- Match [the barrel finish](../Furniture/Barrels/Castle-Barrels.png). Broad planes, clean bevel highlights, slightly rounded gold studs and bold silhouettes. No grain, grunge, thin filigree or holiday clutter. Same door art for Everyday and Christmas. No new snow caps.
- Use relative dimensions as a starting point. Aim for five to seven broad boards per single leaf, a horseshoe about 40% of leaf width, chain sag around 12% of leaf height and a padlock about 20% of single-leaf width. Fit the shield across the double seam. Keep hardware clear of the walkable opening and adjacent props. Verify the model's dimensions in Unity before approving.
- Model silhouette features such as rings, lock, horseshoe and paper roll. Paint small studs, screw heads, shadow gaps and seam highlights. Bake the crescent as a dark recess. Use opaque surfaces even in cracks. Never open a sightline through an unopened door. Simulate glow with the existing shared shader and atlas masks. No new point lights or bloom dependency.
- Reuse existing slots and project palette where possible. If necessary isolate a shared door atlas with compatible UV mapping. Avoid editing global wood or metal materials. Reuse geometry for Lucky leaves where fit permits. Keep the steel frame on the wall side and moving hardware on the leaf side. Handle movement with child pivots or existing rig channels. Avoid one renderer or rigidbody per link.
- Prefer replacement render meshes in a dedicated door-only FBX if regenerating Bedroom_Kit.fbx or Livingroom_Kit.fbx would overwrite other work. Preserve the original prefab GUIDs and base meshes. Bind replacements by exact authored reference in a repeatable editor pass. Never replace a whole kit to change one door.

## 4. Integrate in Unity

Keep gameplay roots, existing Jiggle and Door_Mesh transforms where present, Door_Break_Drop_Pos, animation paths, existing collider extents and secret door references. Swap render data only. Any added animated detail belongs under the appropriate visual child. Keep fixed frame detail on the existing frame. Since BR_Kit_Door_Wide is shared, scope warnings to the correct frame instance. Never paint a danger symbol onto every doorway.

Wire a small serialized visual profile per role with mesh, hardware pivot, surface cues, local audio and break appearance. Resolve it during prefab assembly. Avoid runtime name searches. Add an idempotent binding step at the end of the kit builders or an equivalent narrow reapply tool. Re-running must not add duplicate clips, handlers, colliders or children. Keep optional knock and debris features independently switchable.

Check the existing Tools → 429 Game → Rooms → Fit Kit Room Doors behavior on copies. The bedroom doors have specific inset rules. Keep the existing jamb overlap, floor gap and shortcut stop. Test the room rising, settling, breaking and leaving with the viewer pressed near either jamb. Confirm no z-fighting, holes, floating locks or geometry protruding through walls. Preserve the Living room's round-dependent fall edges. No new doors in Play, Rooftop, secret interiors or the three bonus gates.

## 5. Damage and destruction

![Visual response through the break](Door-Damage.png)

Drive visuals from the existing authoritative remaining health divided by initialized maximum. Subscribe to accepted damage or the existing FSM update. Never write health from the visual system. Reset the presentation when a fresh door is initialized. Preserve partial health if the room restores it. On a large hit go directly to the correct state.

| Remaining | Visual response |
|---|---|
| Above 75% | Clean leaf, existing impact wobble and brief rattle. |
| 51–75% | One short split and a pale freshly exposed edge. |
| 26–50% | Second split. Tilt the lock or ring about 10 degrees. |
| Above zero through 25% | Deep painted fractures. Sag the chain or angle one Lucky strap. Keep all collision and the opening intact. This is a visual warning, never a guaranteed one-hit kill. |
| Existing death event | Cancel taps, hide moving decoration, play the current drop and smoke sequence once. The frame remains. Let the original handler reveal the outcome. |

Use exact normalized boundaries 0.75, 0.50 and 0.25. Prefer a single stepped mask, existing material animation or simple child pose changes. Keep the W/C sign, chevrons and coin readable through every stage. Avoid cloning materials or polling all doors. Reset pending sound, hardware and damage state on reuse without triggering death.

Trace the actual drop assets under Assets/Prefabs/Items/Broken_Stuffs. The four related prefabs are Door_Break_Drop, Door_Break_Drop_No_Chain, Bedroom_Door_Break_Drop and Bedroom_Door_Break_Drop_No_Chain. Several inherit overrides. The base serializes 13 rigidbodies and 13 Drop and Gone FSMs. Record actual live counts per variant. Preserve inactive-looking pieces used for pumpkin conversion on the chain-free branch. Do not enable their renderers, delete them or change their payout.

Match splinters and lock metal to the source via scoped renderer assignments. Keep the original spawn event, direction, lifetime and one set of drops. Never eject debris toward the face. The sheet illustrates available shapes. Do not add extra dynamic links or make the permanent frame collapse.

**Optional throwable pass** after drop parity. Reuse one broad plank and one visible hardware piece from the existing debris, with the project's current grab and throw setup. Use a single rigid chain segment. Preserve progression and conversion counts. Check for an existing expiry or conversion while held. If the routes conflict, leave original behavior in place and report the conflict. No duplicate pickups, attack rewards, infinite debris or forced hand motion.

## 6. Knock to investigate

Implement on the door side using existing hands and contact data. A new light tap is eligible only for a free player's fist moving toward the leaf, when the normal combat system rejects it as below damaging speed. Record actual speed thresholds first. Try a lower bound of 0.15 m/s and the existing damage cutoff as the upper limit. If no clean split exists, leave the optional feature disabled pending tuning. Never block a valid punch, weapon hit, projectile or thrown object.

1. Group contacts per hand and door. Accept one inward tap, require separation before rearming and apply a shared 0.8 s door cooldown. Ignore resting hands, held props, arms brushing sideways, enemy contacts, room assembly, pauses and broken leaves. Suppress a pending tap if damage wins that contact.
2. At contact, use one quiet wood tick and optional light haptic on the contacting hand. After about 0.2 s play the role response from the table at the door. Limit the reply to about 0.7 s. Use a pooled spatial source and existing licensed clips. Do not stack the normal impact and a tap reply. Cancel the reply on break, disable, teardown or transition.
3. With sound muted, give each clue a readable motion. Coin turns, leaf catches warm light, danger chevrons brighten downward. The W/C roll may twitch. Keep these deterministic. No rewards, early outcome selection, UI prompts, camera shake or persistent proximity loops.

## 7. Four skull-and-candle frames

![Frame module and candle detail](Skull-Candle.png)

Treat Assets/Prefabs/Player/Door_1-4_Set.prefab separately. The main scene's Doors_Pos creates this assembly. Trace Door_1_Frame.fbx, the four frame instances, Skull_And_Candle, circles, Info and animation bindings. The illustration shows one representative module. Preserve all four placements, their actual handedness, scale, VFX attachment points, gameplay symbols and animation. Keep openings clear with no new threshold. A socketed ivory skull and amber flame sit on a small brass shelf. Retain the live fixture position if the image conflicts. Use the existing flame effect. Scope changes to this assembly so other skulls and candles stay untouched. Do not add knock, damage, loot or coin logic to these frames.

## 8. Test, compare and deliver

| Check | Acceptance condition |
|---|---|
| 01 and 04 | Exercise both coin results on each using test-only controls. One toss, one outcome, correct cleanup. No phantom visible chains or changed pumpkin count. |
| 02 and 05 | One hidden room forms on the correct side. Lamp waits for entry. Check chest, candy and correct giant enemy branches. Combat tears it down and restores the fall boundary. No guaranteed loot or new objective. |
| 03 and 06 | Breaking from a distance causes no player damage. Warning survives on the jamb. Lean, reach, throw a prop, then test stepping over in a controlled session. Verify existing health loss and safe return or ordinary death. |
| Damage | Gentle taps cause zero damage. Hard punches and weapons still damage once. Test one-shot break, simultaneous contacts, partial damage, scene reset, next run, exit mid-reply and destruction during room teardown. |
| Assembly | Four open frames appear and animate in their own sequence. No changed trigger, flame count, blocking collider or global skull edits. |
| Rebuild | Run the relevant builder twice on a copy. Compare hierarchy, mesh references, FSMs, GUIDs, component counts, collider bounds, art and material slots. Reopen the scene and verify persistence. |
| VR | Check both themes at arm's length and 3 m, seated and standing, with sound off. Compare matched baseline frames on PC VR and Quest for CPU, GPU, batches, triangles, allocation and debris spikes. Target zero steady-state allocations from the new system, no additional realtime lights and no increase in active debris bodies. |

Deliver the Blender source, scoped Unity changes, before and after captures of all six plus frames, a short tap-to-break clip for each role where possible, actual measured performance and a list of hardware checks still pending. Review the diff for unrelated changes. Keep old render bindings recoverable, and make rollback possible by reverting only this work. If hardware is unavailable, complete Editor checks and report the headset work explicitly.
